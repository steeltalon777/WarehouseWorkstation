namespace WarehouseAIWorkstation.Domain.Chat;

/// <summary>
/// AI workspace modes as defined in Stage 6 — AI Workspace + Governance.
/// Each mode has specific guardrails and allowed actions.
/// </summary>
public enum ChatMode
{
    /// <summary>
    /// Общий анализ вопроса пользователя, обзор данных, объяснение, problem list.
    /// Разрешено: читать context, attachments, строить recommendations и evidence.
    /// Не разрешено: запускать mutate, создавать request draft без явной команды.
    /// </summary>
    GeneralAnalysis,

    /// <summary>
    /// Анализ справочников, работа с directory recommendations, problem list по items/categories/units/tree.
    /// Разрешено: читать directory cache, читать existing recommendations, формировать новые,
    /// собирать batch-oriented request drafts.
    /// Не разрешено: silently применять batch, отправлять CRUD-mutate без approval path.
    /// </summary>
    DirectoryAudit,

    /// <summary>
    /// Проверка вложенного документа, извлечение замечаний, список несоответствий и evidence.
    /// Разрешено: читать attachment/document, строить structured findings,
    /// формировать request draft на исправление или уточнение.
    /// </summary>
    DocumentCheck,

    /// <summary>
    /// Подготовка черновика операции или запроса на операцию, объяснение предлагаемых действий.
    /// Разрешено: читать balances/reports/operation context, формировать request drafts, собирать evidence.
    /// Не разрешено: submit operation silently, bypass role restrictions.
    /// </summary>
    OperationSuggestion,

    /// <summary>
    /// Управляемый составной run: multi-step analysis, problem list, recommendations,
    /// request drafts, expanded tool log, explicit budget usage.
    /// Не разрешено: silent mutate, auto-approval, скрытый переход из analysis в apply.
    /// </summary>
    FullRun
}
