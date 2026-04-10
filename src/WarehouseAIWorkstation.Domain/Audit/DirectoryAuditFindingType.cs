namespace WarehouseAIWorkstation.Domain.Audit;

public enum DirectoryAuditFindingType
{
    PossibleDuplicateItem,
    PossibleDuplicateCategory,
    PossibleDuplicateUnit,
    WeakCategoryStructure,
    PoorItemNaming,
    MissingCategoryAssignment,
    SuspiciousSku,
    GeneralCatalogIssue
}
