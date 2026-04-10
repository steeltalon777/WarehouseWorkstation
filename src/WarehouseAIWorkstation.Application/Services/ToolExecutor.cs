using Microsoft.Extensions.Logging;
using WarehouseAIWorkstation.Application.Contracts;
using WarehouseAIWorkstation.Domain.Tools;
using WarehouseAIWorkstation.Shared.Results;

namespace WarehouseAIWorkstation.Application.Services;

public sealed class ToolExecutor : IToolExecutor
{
    private readonly IToolRegistry _toolRegistry;
    private readonly IReadOnlyDirectoryToolService _directoryToolService;
    private readonly ILogger<ToolExecutor> _logger;

    public ToolExecutor(
        IToolRegistry toolRegistry,
        IReadOnlyDirectoryToolService directoryToolService,
        ILogger<ToolExecutor> logger)
    {
        _toolRegistry = toolRegistry;
        _directoryToolService = directoryToolService;
        _logger = logger;
    }

    public async Task<Result<ToolInvocationResult>> ExecuteAsync(ToolInvocationRequest request, CancellationToken ct = default)
    {
        _logger.LogInformation(
            "ToolExecutor.ExecuteAsync started. ToolName={ToolName}, RequestedAt={RequestedAt}, Arguments={Arguments}",
            request.ToolName,
            request.RequestedAt,
            FormatArguments(request.Arguments));

        var definition = _toolRegistry.GetByName(request.ToolName);
        if (definition is null)
        {
            return Result<ToolInvocationResult>.Success(
                new ToolInvocationResult
                {
                    ToolName = request.ToolName,
                    Status = ToolInvocationStatus.NotFound,
                    Summary = $"Tool {request.ToolName} not found.",
                    ErrorMessage = $"Unknown tool: {request.ToolName}"
                });
        }

        var validation = ValidateRequest(request);
        if (!validation.IsSuccess)
        {
            return Result<ToolInvocationResult>.Success(
                new ToolInvocationResult
                {
                    ToolName = request.ToolName,
                    Status = ToolInvocationStatus.ValidationError,
                    Summary = $"Validation failed for {request.ToolName}.",
                    ErrorMessage = validation.Error
                });
        }

        return request.ToolName switch
        {
            "get_auth_context" => await _directoryToolService.GetAuthContextAsync(ct),
            "search_items" => await _directoryToolService.SearchItemsAsync(
                GetRequiredString(request.Arguments, "search"),
                GetOptionalInt(request.Arguments, "category_id"),
                GetOptionalInt(request.Arguments, "page") ?? 1,
                GetOptionalInt(request.Arguments, "page_size") ?? 20,
                GetOptionalInt(request.Arguments, "site_id"),
                ct),
            "search_categories" => await _directoryToolService.SearchCategoriesAsync(
                GetRequiredString(request.Arguments, "search"),
                GetOptionalInt(request.Arguments, "parent_id"),
                GetOptionalInt(request.Arguments, "page") ?? 1,
                GetOptionalInt(request.Arguments, "page_size") ?? 20,
                GetOptionalInt(request.Arguments, "site_id"),
                ct),
            "get_category_items" => await _directoryToolService.GetCategoryItemsAsync(
                GetRequiredInt(request.Arguments, "category_id"),
                GetOptionalString(request.Arguments, "search"),
                GetOptionalInt(request.Arguments, "page") ?? 1,
                GetOptionalInt(request.Arguments, "page_size") ?? 20,
                GetOptionalInt(request.Arguments, "site_id"),
                ct),
            "get_category_children" => await _directoryToolService.GetCategoryChildrenAsync(
                GetRequiredInt(request.Arguments, "category_id"),
                GetOptionalInt(request.Arguments, "page") ?? 1,
                GetOptionalInt(request.Arguments, "page_size") ?? 20,
                GetOptionalInt(request.Arguments, "site_id"),
                ct),
            "get_category_parent_chain" => await _directoryToolService.GetCategoryParentChainAsync(
                GetRequiredInt(request.Arguments, "category_id"),
                GetOptionalInt(request.Arguments, "site_id"),
                ct),
            "list_units" => await _directoryToolService.ListUnitsAsync(
                GetOptionalString(request.Arguments, "updated_after"),
                GetOptionalInt(request.Arguments, "limit"),
                GetOptionalInt(request.Arguments, "site_id"),
                ct),
            "list_sites" => await _directoryToolService.ListSitesAsync(
                GetOptionalBool(request.Arguments, "is_active"),
                ct),
            _ => Result<ToolInvocationResult>.Success(
                new ToolInvocationResult
                {
                    ToolName = request.ToolName,
                    Status = ToolInvocationStatus.NotFound,
                    Summary = $"Tool {request.ToolName} not implemented.",
                    ErrorMessage = $"Tool {request.ToolName} is not implemented."
                })
        };
    }

    private static Result ValidateRequest(ToolInvocationRequest request)
    {
        return request.ToolName switch
        {
            "search_items" or "search_categories" => ValidateSearch(request),
            "get_category_items" or "get_category_children" or "get_category_parent_chain" => ValidateCategoryRequest(request),
            "list_units" => ValidatePositiveInt(request.Arguments, "limit"),
            "list_sites" or "get_auth_context" => Result.Success(),
            _ => Result.Success()
        };
    }

    private static Result ValidateSearch(ToolInvocationRequest request)
    {
        if (string.IsNullOrWhiteSpace(GetOptionalString(request.Arguments, "search")))
        {
            return Result.Failure("Argument 'search' is required.", "tool_validation_error");
        }

        var integerValidation = ValidateIntegerArguments(request.Arguments, "category_id", "page", "page_size", "site_id", "parent_id");
        if (!integerValidation.IsSuccess)
        {
            return integerValidation;
        }

        return ValidatePositivePaging(request.Arguments);
    }

    private static Result ValidateCategoryRequest(ToolInvocationRequest request)
    {
        var integerValidation = ValidateIntegerArguments(request.Arguments, "category_id", "page", "page_size", "site_id");
        if (!integerValidation.IsSuccess)
        {
            return integerValidation;
        }

        if (GetOptionalInt(request.Arguments, "category_id") is null)
        {
            return Result.Failure("Argument 'category_id' is required and must be an integer.", "tool_validation_error");
        }

        return ValidatePositivePaging(request.Arguments);
    }

    private static Result ValidatePositivePaging(IReadOnlyDictionary<string, object?> arguments)
    {
        var pageValidation = ValidatePositiveInt(arguments, "page");
        if (!pageValidation.IsSuccess)
        {
            return pageValidation;
        }

        return ValidatePositiveInt(arguments, "page_size");
    }

    private static Result ValidateIntegerArguments(IReadOnlyDictionary<string, object?> arguments, params string[] argumentNames)
    {
        foreach (var argumentName in argumentNames)
        {
            if (!arguments.TryGetValue(argumentName, out var value) || value is null)
            {
                continue;
            }

            if (value is int or long)
            {
                continue;
            }

            if (int.TryParse(value.ToString(), out _))
            {
                continue;
            }

            return Result.Failure($"Argument '{argumentName}' must be an integer.", "tool_validation_error");
        }

        return Result.Success();
    }

    private static Result ValidatePositiveInt(IReadOnlyDictionary<string, object?> arguments, string name)
    {
        var value = GetOptionalInt(arguments, name);
        if (value is null)
        {
            return Result.Success();
        }

        return value > 0
            ? Result.Success()
            : Result.Failure($"Argument '{name}' must be > 0.", "tool_validation_error");
    }

    private static string FormatArguments(IReadOnlyDictionary<string, object?> arguments)
    {
        return arguments.Count == 0
            ? "{}"
            : "{ " + string.Join(", ", arguments.Select(pair => $"{pair.Key}={pair.Value}")) + " }";
    }

    private static string GetRequiredString(IReadOnlyDictionary<string, object?> arguments, string name) =>
        GetOptionalString(arguments, name) ?? string.Empty;

    private static string? GetOptionalString(IReadOnlyDictionary<string, object?> arguments, string name)
    {
        return arguments.TryGetValue(name, out var value) ? value?.ToString() : null;
    }

    private static int GetRequiredInt(IReadOnlyDictionary<string, object?> arguments, string name) =>
        GetOptionalInt(arguments, name) ?? 0;

    private static int? GetOptionalInt(IReadOnlyDictionary<string, object?> arguments, string name)
    {
        if (!arguments.TryGetValue(name, out var value) || value is null)
        {
            return null;
        }

        return value switch
        {
            int integer => integer,
            long number => (int)number,
            _ when int.TryParse(value.ToString(), out var parsed) => parsed,
            _ => null
        };
    }

    private static bool? GetOptionalBool(IReadOnlyDictionary<string, object?> arguments, string name)
    {
        if (!arguments.TryGetValue(name, out var value) || value is null)
        {
            return null;
        }

        return value switch
        {
            bool boolean => boolean,
            _ when bool.TryParse(value.ToString(), out var parsed) => parsed,
            _ => null
        };
    }
}
