using Microsoft.Extensions.Logging;
using WarehouseAIWorkstation.Application.Contracts;
using WarehouseAIWorkstation.Domain.AI;
using WarehouseAIWorkstation.Domain.Settings;

namespace WarehouseAIWorkstation.Application.Services;

public sealed class ModelProfileService : IModelProfileService
{
    private readonly ILogger<ModelProfileService> _logger;
    private readonly IReadOnlyList<ModelProfile> _profiles =
    [
        new()
        {
            ProfileName = "Local Qwen Vision 4B",
            ProviderType = "Local",
            ModelName = "qwen2.5-vl-4b",
            MaxContextTokens = 32768,
            RecommendedForDocumentAnalysis = true,
            RecommendedForHeavyReasoning = false,
            Capabilities = new ModelCapabilities
            {
                SupportsVision = true,
                SupportsToolCalling = false,
                SupportsLargeContext = false,
                SupportsSystemPrompt = true,
                SupportsImages = true,
                SupportsFileContext = true
            }
        },
        new()
        {
            ProfileName = "Local Qwen Vision 8B",
            ProviderType = "Local",
            ModelName = "qwen2.5-vl-8b",
            MaxContextTokens = 65536,
            RecommendedForDocumentAnalysis = true,
            RecommendedForHeavyReasoning = true,
            Capabilities = new ModelCapabilities
            {
                SupportsVision = true,
                SupportsToolCalling = true,
                SupportsLargeContext = true,
                SupportsSystemPrompt = true,
                SupportsImages = true,
                SupportsFileContext = true
            }
        },
        new()
        {
            ProfileName = "API Qwen 257B",
            ProviderType = "OpenAI-Compatible",
            ModelName = "qwen-257b",
            MaxContextTokens = 128000,
            RecommendedForDocumentAnalysis = true,
            RecommendedForHeavyReasoning = true,
            Capabilities = new ModelCapabilities
            {
                SupportsVision = true,
                SupportsToolCalling = true,
                SupportsLargeContext = true,
                SupportsSystemPrompt = true,
                SupportsImages = true,
                SupportsFileContext = true
            }
        },
        new()
        {
            ProfileName = "API DeepSeek Chat",
            ProviderType = "OpenAI-Compatible",
            ModelName = "deepseek-chat",
            MaxContextTokens = 128000,
            RecommendedForDocumentAnalysis = false,
            RecommendedForHeavyReasoning = true,
            Capabilities = new ModelCapabilities
            {
                SupportsVision = false,
                SupportsToolCalling = true,
                SupportsLargeContext = true,
                SupportsSystemPrompt = true,
                SupportsImages = false,
                SupportsFileContext = true
            }
        },
        new()
        {
            ProfileName = "API DeepSeek Reasoner",
            ProviderType = "OpenAI-Compatible",
            ModelName = "deepseek-reasoner",
            MaxContextTokens = 128000,
            RecommendedForDocumentAnalysis = false,
            RecommendedForHeavyReasoning = true,
            Capabilities = new ModelCapabilities
            {
                SupportsVision = false,
                SupportsToolCalling = true,
                SupportsLargeContext = true,
                SupportsSystemPrompt = true,
                SupportsImages = false,
                SupportsFileContext = true
            }
        }
    ];

    public ModelProfileService(ILogger<ModelProfileService> logger)
    {
        _logger = logger;
    }

    public IReadOnlyList<ModelProfile> GetBuiltInProfiles()
    {
        _logger.LogDebug("Built-in model profiles requested. Count={Count}", _profiles.Count);
        return _profiles;
    }

    public ModelProfile? GetByName(string profileName)
    {
        var profile = _profiles.FirstOrDefault(profile => string.Equals(profile.ProfileName, profileName, StringComparison.OrdinalIgnoreCase));
        _logger.LogDebug("Model profile lookup completed. ProfileName={ProfileName}, Found={Found}", profileName, profile is not null);
        return profile;
    }

    public ModelProfile BuildFromSettings(AppSettings settings)
    {
        var builtIn = _profiles.FirstOrDefault(profile =>
            string.Equals(profile.ProviderType, settings.AiProviderType, StringComparison.OrdinalIgnoreCase) &&
            string.Equals(profile.ModelName, settings.AiModel, StringComparison.OrdinalIgnoreCase));

        if (builtIn is not null)
        {
            _logger.LogInformation(
                "Model profile resolved from built-in catalog. Provider={Provider}, Model={Model}, ProfileName={ProfileName}",
                settings.AiProviderType,
                settings.AiModel,
                builtIn.ProfileName);
            return Clone(builtIn);
        }

        var derivedProfile = new ModelProfile
        {
            ProfileName = $"{settings.AiProviderType} / {settings.AiModel}",
            ProviderType = settings.AiProviderType,
            ModelName = settings.AiModel,
            MaxContextTokens = settings.DefaultContextWindowTokens,
            RecommendedForDocumentAnalysis = settings.EnableAttachments || settings.EnableImageAnalysis,
            RecommendedForHeavyReasoning = true,
            Capabilities = new ModelCapabilities
            {
                SupportsVision = settings.EnableVisionRouting && settings.EnableImageAnalysis,
                SupportsToolCalling = true,
                SupportsLargeContext = settings.DefaultContextWindowTokens >= 64000,
                SupportsSystemPrompt = true,
                SupportsImages = settings.EnableImageAnalysis,
                SupportsFileContext = settings.EnableAttachments
            }
        };

        _logger.LogInformation(
            "Model profile derived from settings. Provider={Provider}, Model={Model}, ContextWindowTokens={ContextWindowTokens}, SupportsVision={SupportsVision}, SupportsImages={SupportsImages}",
            derivedProfile.ProviderType,
            derivedProfile.ModelName,
            derivedProfile.MaxContextTokens,
            derivedProfile.Capabilities.SupportsVision,
            derivedProfile.Capabilities.SupportsImages);

        return derivedProfile;
    }

    private static ModelProfile Clone(ModelProfile profile)
    {
        return new ModelProfile
        {
            ProfileName = profile.ProfileName,
            ProviderType = profile.ProviderType,
            ModelName = profile.ModelName,
            MaxContextTokens = profile.MaxContextTokens,
            RecommendedForDocumentAnalysis = profile.RecommendedForDocumentAnalysis,
            RecommendedForHeavyReasoning = profile.RecommendedForHeavyReasoning,
            Capabilities = new ModelCapabilities
            {
                SupportsVision = profile.Capabilities.SupportsVision,
                SupportsToolCalling = profile.Capabilities.SupportsToolCalling,
                SupportsLargeContext = profile.Capabilities.SupportsLargeContext,
                SupportsSystemPrompt = profile.Capabilities.SupportsSystemPrompt,
                SupportsImages = profile.Capabilities.SupportsImages,
                SupportsFileContext = profile.Capabilities.SupportsFileContext
            }
        };
    }
}
