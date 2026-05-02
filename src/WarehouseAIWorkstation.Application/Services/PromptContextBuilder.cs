using WarehouseAIWorkstation.Application.Contracts;
using WarehouseAIWorkstation.Domain.AI;
using WarehouseAIWorkstation.Domain.Chat;
using WarehouseAIWorkstation.Domain.Time;

namespace WarehouseAIWorkstation.Application.Services;

public sealed class PromptContextBuilder : IPromptContextBuilder
{
    public string BuildSystemContext(ChatMode mode, ChatResponseStyle responseStyle, ModelProfile profile, TimeContext timeContext)
    {
        return string.Join(
            Environment.NewLine,
            "You are an analytical assistant in WarehouseAIWorkstation.",
            "Use only facts from the current chat context and the user message.",
            "Do not invent data. If data is missing, clearly state what is missing.",
            "Do not attempt tool calls yourself. If tool evidence is provided by the application, treat it as external evidence rather than something you executed directly.",
            "If attachments are provided only as metadata/summary, do not claim you fully read their contents.",
            "When full analysis is impossible, explicitly say what additional processing stage is required.",
            $"Chat mode: {mode}.",
            $"Response style: {ToResponseStyleLabel(responseStyle)}.",
            $"Model profile: {profile.ProfileName}.",
            $"Provider: {profile.ProviderType}. Model: {profile.ModelName}.",
            BuildResponseStyleInstruction(responseStyle),
            timeContext.PromptBlock);
    }

    public string BuildRuntimeContext(ChatSession session, ModelProfile profile, TimeContext timeContext, TokenEstimate tokenEstimate)
    {
        return string.Join(
            Environment.NewLine,
            $"Session: {session.Title}",
            $"Mode: {session.Mode}",
            $"Response style: {ToResponseStyleLabel(session.ResponseStyle)}",
            $"Model profile: {profile.ProfileName}",
            $"Model: {profile.ModelName}",
            $"Provider: {profile.ProviderType}",
            $"Context usage: {tokenEstimate.DisplayText}",
            $"Context health: {tokenEstimate.HealthLabel}",
            $"Time context: {timeContext.FormattedTimestamp}",
            BuildModeGuardrail(session.Mode),
            "Token estimate is approximate.");
    }

    private static string BuildResponseStyleInstruction(ChatResponseStyle responseStyle)
    {
        return responseStyle switch
        {
            ChatResponseStyle.ShortAnswer => "Answer style instructions: keep the answer short and direct. Lead with the conclusion and avoid long digressions.",
            ChatResponseStyle.DetailedAnalysis => "Answer style instructions: provide a structured analytical answer with reasoning, trade-offs, risks, and practical recommendations.",
            _ => "Answer style instructions: give a balanced answer with the main conclusion, key reasoning, and concise practical detail."
        };
    }

    private static string ToResponseStyleLabel(ChatResponseStyle responseStyle)
    {
        return responseStyle switch
        {
            ChatResponseStyle.ShortAnswer => "Short answer",
            ChatResponseStyle.DetailedAnalysis => "Detailed analysis",
            _ => "Standard"
        };
    }

    private static string BuildModeGuardrail(ChatMode mode)
    {
        return mode switch
        {
            ChatMode.GeneralAnalysis =>
                "GeneralAnalysis mode: analyze the user's question, explain findings, build a problem list. " +
                "You may read context, attachments, and build recommendations and evidence. " +
                "You MUST NOT initiate any mutate operations or create request drafts without explicit user command.",

            ChatMode.DirectoryAudit =>
                "DirectoryAudit mode: analyze directory data, identify problems with items/categories/units/tree. " +
                "You may read directory cache, existing recommendations, and build new recommendations. " +
                "You may build batch-oriented request drafts for user review. " +
                "You MUST NOT silently apply batches or send CRUD-mutate operations without approval path.",

            ChatMode.DocumentCheck =>
                "DocumentCheck mode: review the attached document, extract findings, build a list of inconsistencies and evidence. " +
                "You may read attachments/documents, build structured findings, and form request drafts for correction or clarification. " +
                "Describe what is known from attachment summaries, highlight missing data, and ask clarifying questions when needed.",

            ChatMode.OperationSuggestion =>
                "OperationSuggestion mode: prepare a draft operation or request, explain proposed actions. " +
                "You may read balances, reports, and operation context to form request drafts and gather evidence. " +
                "You MUST NOT submit operations silently or bypass role restrictions.",

            ChatMode.FullRun =>
                "FullRun mode: perform multi-step analysis, generate problem list, recommendations, and request drafts. " +
                "You have expanded tool log access and explicit budget usage tracking. " +
                "You MUST NOT perform silent mutate, auto-approval, or hidden transition from analysis to apply.",

            _ => "General mode: answer using only available chat context and explicit user input."
        };
    }
}
