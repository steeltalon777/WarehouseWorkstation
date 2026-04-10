using FluentValidation;
using WarehouseAIWorkstation.Domain.Settings;

namespace WarehouseAIWorkstation.Application.Services;

public sealed class AppSettingsValidator : AbstractValidator<AppSettings>
{
    public AppSettingsValidator()
    {
        RuleFor(x => x.SyncBaseUrl).NotEmpty().WithMessage("Укажите Sync base URL.");
        RuleFor(x => x.RequestTimeoutSeconds).GreaterThan(0).WithMessage("Таймаут Sync должен быть больше 0.");
        RuleFor(x => x.AiProviderType).NotEmpty().WithMessage("Укажите тип AI provider.");
        RuleFor(x => x.AiBaseUrl).NotEmpty().WithMessage("Укажите AI base URL.");
        RuleFor(x => x.AiModel).NotEmpty().WithMessage("Укажите модель.");
        RuleFor(x => x.AiMaxTokens).GreaterThan(0).WithMessage("Max tokens должен быть больше 0.");
        RuleFor(x => x.MaxToolCallsPerRequest).GreaterThan(0).WithMessage("Max tool calls должен быть больше 0.");
        RuleFor(x => x.MaxPagesToRead).GreaterThan(0).WithMessage("Max pages to read должен быть больше 0.");
        RuleFor(x => x.DefaultContextWindowTokens).GreaterThan(0).WithMessage("Context window должен быть больше 0.");
        RuleFor(x => x.ContextWarningThresholdPercent).InclusiveBetween(1, 100).WithMessage("Warning threshold должен быть в диапазоне 1..100.");
        RuleFor(x => x.ContextCriticalThresholdPercent).InclusiveBetween(1, 100).WithMessage("Critical threshold должен быть в диапазоне 1..100.");
        RuleFor(x => x.TimeZoneId).NotEmpty().WithMessage("Укажите timezone.");
        RuleFor(x => x.TimestampFormat).NotEmpty().WithMessage("Укажите timestamp format.");
        RuleFor(x => x.PreferredPdfHandlingMode).NotEmpty().WithMessage("Укажите preferred PDF mode.");
    }
}
