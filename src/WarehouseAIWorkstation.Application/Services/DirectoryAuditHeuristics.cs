using System.Globalization;
using System.Text;
using WarehouseAIWorkstation.Application.Contracts;
using WarehouseAIWorkstation.Application.Models;
using WarehouseAIWorkstation.Domain.Audit;
using WarehouseAIWorkstation.Domain.AuditResults;
using WarehouseAIWorkstation.Domain.ToolResults;
using WarehouseAIWorkstation.Shared.Results;

namespace WarehouseAIWorkstation.Application.Services;

public sealed class DirectoryAuditHeuristics : IDirectoryAuditHeuristics
{
    private static readonly HashSet<string> JunkNames = new(StringComparer.OrdinalIgnoreCase)
    {
        "test",
        "tmp",
        "item",
        "new",
        "товар",
        "позиция",
        "123",
        "1"
    };

    private static readonly HashSet<string> GenericCategoryNames = new(StringComparer.OrdinalIgnoreCase)
    {
        "прочее",
        "разное",
        "общее",
        "другое",
        "misc",
        "other",
        "test"
    };

    private static readonly Dictionary<string, string> UnitAliases = new(StringComparer.OrdinalIgnoreCase)
    {
        ["шт"] = "piece",
        ["штука"] = "piece",
        ["штук"] = "piece",
        ["pcs"] = "piece",
        ["pc"] = "piece",
        ["piece"] = "piece",
        ["pieces"] = "piece"
    };

    public Task<Result<IReadOnlyList<DirectoryAuditFinding>>> AnalyzeAsync(DirectoryAuditDataBundle bundle, CancellationToken ct = default)
    {
        var findings = new List<DirectoryAuditFinding>();

        findings.AddRange(FindDuplicateItems(bundle.Items));
        findings.AddRange(FindWeakItems(bundle.Items));
        findings.AddRange(FindDuplicateCategories(bundle.Categories));
        findings.AddRange(FindWeakCategories(bundle.Categories));
        findings.AddRange(FindDuplicateUnits(bundle.Units));

        if (bundle.Items.Count == 0 && bundle.Categories.Count == 0 && bundle.Units.Count == 0)
        {
            findings.Add(
                CreateFinding(
                    DirectoryAuditFindingType.GeneralCatalogIssue,
                    DirectoryAuditSeverity.Medium,
                    DirectoryAuditConfidence.NeedsManualReview,
                    "Недостаточно данных для полного аудита",
                    "Read-only tools не вернули item/category/unit данные, поэтому аудит ограничен.",
                    ["Выборка пустая или слишком узкая для аудита."],
                    [],
                    ["Повторите аудит с поисковой подсказкой или выбранной категорией."]));
        }

        var ordered = findings
            .OrderByDescending(finding => finding.Severity)
            .ThenByDescending(finding => finding.Confidence)
            .ThenBy(finding => finding.Title, StringComparer.CurrentCulture)
            .ToArray();

        return Task.FromResult(Result<IReadOnlyList<DirectoryAuditFinding>>.Success(ordered));
    }

    private static IReadOnlyList<DirectoryAuditFinding> FindDuplicateItems(IReadOnlyList<NormalizedItemResult> items)
    {
        var findings = new List<DirectoryAuditFinding>();

        foreach (var group in items
                     .Where(item => !string.IsNullOrWhiteSpace(item.Sku))
                     .GroupBy(item => Normalize(item.Sku!))
                     .Where(group => group.Key.Length >= 3 && group.Count() > 1))
        {
            var groupedItems = group.ToArray();
            findings.Add(
                CreateFinding(
                    DirectoryAuditFindingType.PossibleDuplicateItem,
                    DirectoryAuditSeverity.High,
                    DirectoryAuditConfidence.High,
                    $"Повторяющийся SKU: {groupedItems[0].Sku}",
                    "Несколько ТМЦ используют один и тот же SKU.",
                    groupedItems.Select(item => $"{item.Name} | SKU={item.Sku} | category={item.CategoryName ?? "-"} | unit={item.UnitName ?? "-"}").ToArray(),
                    groupedItems.Select(item => item.Id).ToArray(),
                    ["Проверьте, это один и тот же товар или ошибочно продублированные карточки."]));
        }

        var candidates = items
            .Select(item => new { Item = item, NormalizedName = Normalize(item.Name) })
            .Where(entry => entry.NormalizedName.Length >= 4)
            .ToArray();

        for (var i = 0; i < candidates.Length; i++)
        {
            for (var j = i + 1; j < candidates.Length; j++)
            {
                var left = candidates[i];
                var right = candidates[j];
                if (!AreNearDuplicate(left.NormalizedName, right.NormalizedName))
                {
                    continue;
                }

                var sameName = left.NormalizedName == right.NormalizedName;
                var differentStructure =
                    !string.Equals(left.Item.CategoryName, right.Item.CategoryName, StringComparison.OrdinalIgnoreCase) ||
                    !string.Equals(left.Item.UnitName, right.Item.UnitName, StringComparison.OrdinalIgnoreCase);

                findings.Add(
                    CreateFinding(
                        DirectoryAuditFindingType.PossibleDuplicateItem,
                        differentStructure ? DirectoryAuditSeverity.High : DirectoryAuditSeverity.Medium,
                        sameName ? DirectoryAuditConfidence.High : DirectoryAuditConfidence.NeedsManualReview,
                        $"Похожее наименование ТМЦ: {left.Item.Name} / {right.Item.Name}",
                        "Найдены позиции с одинаковым или почти одинаковым названием.",
                        [
                            $"{left.Item.Name} | SKU={left.Item.Sku ?? "-"} | category={left.Item.CategoryName ?? "-"} | unit={left.Item.UnitName ?? "-"}",
                            $"{right.Item.Name} | SKU={right.Item.Sku ?? "-"} | category={right.Item.CategoryName ?? "-"} | unit={right.Item.UnitName ?? "-"}"
                        ],
                        [left.Item.Id, right.Item.Id],
                        [
                            "Сверьте карточки вручную и решите, это дубль или разные варианты одной номенклатуры.",
                            "Если различие только в категории или единице, проверьте корректность классификации."
                        ]));
            }
        }

        return DeduplicateFindings(findings);
    }

    private static IReadOnlyList<DirectoryAuditFinding> FindWeakItems(IReadOnlyList<NormalizedItemResult> items)
    {
        var findings = new List<DirectoryAuditFinding>();

        foreach (var item in items)
        {
            var normalizedName = Normalize(item.Name);
            if (string.IsNullOrWhiteSpace(item.CategoryName))
            {
                findings.Add(
                    CreateFinding(
                        DirectoryAuditFindingType.MissingCategoryAssignment,
                        DirectoryAuditSeverity.High,
                        DirectoryAuditConfidence.High,
                        $"ТМЦ без категории: {item.Name}",
                        "Позиция заведена без понятной category assignment.",
                        [$"{item.Name} | SKU={item.Sku ?? "-"} | unit={item.UnitName ?? "-"}"],
                        [item.Id],
                        ["Назначьте категории для этой позиции перед дальнейшей аналитикой и операциями."]));
            }

            if (normalizedName.Length < 4 || JunkNames.Contains(normalizedName) || IsMostlyDigits(normalizedName))
            {
                findings.Add(
                    CreateFinding(
                        DirectoryAuditFindingType.PoorItemNaming,
                        DirectoryAuditSeverity.Medium,
                        DirectoryAuditConfidence.High,
                        $"Слабое наименование ТМЦ: {item.Name}",
                        "Название слишком короткое, мусорное или плохо описывает номенклатуру.",
                        [$"{item.Name} | SKU={item.Sku ?? "-"} | category={item.CategoryName ?? "-"}"],
                        [item.Id],
                        ["Приведите наименование к шаблону: тип + ключевые характеристики + размер/вариант."]));
            }

            var normalizedSku = Normalize(item.Sku);
            if (string.IsNullOrWhiteSpace(item.Sku) ||
                normalizedSku.Length < 3 ||
                JunkNames.Contains(normalizedSku) ||
                IsMostlyDigits(normalizedSku))
            {
                findings.Add(
                    CreateFinding(
                        DirectoryAuditFindingType.SuspiciousSku,
                        DirectoryAuditSeverity.Medium,
                        DirectoryAuditConfidence.High,
                        $"Подозрительный SKU у ТМЦ: {item.Name}",
                        "SKU пустой, слишком короткий или выглядит как техническая заглушка.",
                        [$"{item.Name} | SKU={item.Sku ?? "-"} | category={item.CategoryName ?? "-"}"],
                        [item.Id],
                        ["Перепроверьте SKU и приведите его к устойчивому формату."]));
            }
        }

        return DeduplicateFindings(findings);
    }

    private static IReadOnlyList<DirectoryAuditFinding> FindDuplicateCategories(IReadOnlyList<NormalizedCategoryResult> categories)
    {
        var findings = new List<DirectoryAuditFinding>();

        foreach (var group in categories
                     .Select(category => new { Category = category, NormalizedName = Normalize(category.Name) })
                     .Where(entry => entry.NormalizedName.Length >= 3)
                     .GroupBy(entry => entry.NormalizedName)
                     .Where(group => group.Count() > 1))
        {
            var groupedCategories = group.Select(entry => entry.Category).ToArray();
            findings.Add(
                CreateFinding(
                    DirectoryAuditFindingType.PossibleDuplicateCategory,
                    DirectoryAuditSeverity.High,
                    DirectoryAuditConfidence.NeedsManualReview,
                    $"Повторяющиеся категории: {groupedCategories[0].Name}",
                    "Одинаковое имя категории встречается более одного раза.",
                    groupedCategories.Select(category => $"{category.Name} | parent={category.ParentName ?? "-"}").ToArray(),
                    groupedCategories.Select(category => category.Id).ToArray(),
                    ["Проверьте, не дублируются ли ветки справочника и нет ли лишнего разветвления."]));
        }

        return DeduplicateFindings(findings);
    }

    private static IReadOnlyList<DirectoryAuditFinding> FindWeakCategories(IReadOnlyList<NormalizedCategoryResult> categories)
    {
        var findings = new List<DirectoryAuditFinding>();

        foreach (var category in categories)
        {
            var normalizedName = Normalize(category.Name);
            if (normalizedName.Length < 4 || GenericCategoryNames.Contains(normalizedName))
            {
                findings.Add(
                    CreateFinding(
                        DirectoryAuditFindingType.WeakCategoryStructure,
                        DirectoryAuditSeverity.Medium,
                        DirectoryAuditConfidence.High,
                        $"Слабая категория: {category.Name}",
                        "Категория выглядит слишком общей или технической.",
                        [$"{category.Name} | parent={category.ParentName ?? "-"}"],
                        [category.Id],
                        ["Уточните название категории или разбейте её на более предметные подкатегории."]));
            }
        }

        return DeduplicateFindings(findings);
    }

    private static IReadOnlyList<DirectoryAuditFinding> FindDuplicateUnits(IReadOnlyList<NormalizedUnitResult> units)
    {
        var findings = new List<DirectoryAuditFinding>();

        foreach (var group in units
                     .Where(unit => !string.IsNullOrWhiteSpace(unit.Symbol))
                     .GroupBy(unit => Normalize(unit.Symbol!))
                     .Where(group => group.Key.Length >= 1 && group.Count() > 1))
        {
            var groupedUnits = group.ToArray();
            findings.Add(
                CreateFinding(
                    DirectoryAuditFindingType.PossibleDuplicateUnit,
                    DirectoryAuditSeverity.Medium,
                    DirectoryAuditConfidence.NeedsManualReview,
                    $"Повторяющийся символ единицы: {groupedUnits[0].Symbol}",
                    "Несколько единиц используют один и тот же символ.",
                    groupedUnits.Select(unit => $"{unit.Name} | symbol={unit.Symbol ?? "-"}").ToArray(),
                    groupedUnits.Select(unit => unit.Id).ToArray(),
                    ["Проверьте, не заведены ли одинаковые единицы под разными названиями."]));
        }

        foreach (var group in units
                     .Select(unit => new { Unit = unit, Canonical = CanonicalizeUnit(unit) })
                     .Where(entry => !string.IsNullOrWhiteSpace(entry.Canonical))
                     .GroupBy(entry => entry.Canonical)
                     .Where(group => group.Count() > 1))
        {
            var groupedUnits = group.Select(entry => entry.Unit).ToArray();
            findings.Add(
                CreateFinding(
                    DirectoryAuditFindingType.PossibleDuplicateUnit,
                    DirectoryAuditSeverity.Low,
                    DirectoryAuditConfidence.NeedsManualReview,
                    $"Похожие по смыслу единицы: {string.Join(", ", groupedUnits.Select(unit => unit.Name))}",
                    "Единицы могут совпадать по смыслу, но требуют ручной проверки.",
                    groupedUnits.Select(unit => $"{unit.Name} | symbol={unit.Symbol ?? "-"}").ToArray(),
                    groupedUnits.Select(unit => unit.Id).ToArray(),
                    ["Согласуйте единую единицу измерения и пометьте альтернативные варианты как кандидат на чистку."]));
        }

        return DeduplicateFindings(findings);
    }

    private static DirectoryAuditFinding CreateFinding(
        DirectoryAuditFindingType type,
        DirectoryAuditSeverity severity,
        DirectoryAuditConfidence confidence,
        string title,
        string description,
        IReadOnlyList<string> evidenceLines,
        IReadOnlyList<string> relatedEntityIds,
        IReadOnlyList<string> recommendations)
    {
        return new DirectoryAuditFinding
        {
            Id = Guid.NewGuid().ToString("N", CultureInfo.InvariantCulture),
            Type = type,
            Severity = severity,
            Confidence = confidence,
            Title = title,
            Description = description,
            EvidenceLines = evidenceLines,
            RelatedEntityIds = relatedEntityIds,
            Recommendations = recommendations
        };
    }

    private static IReadOnlyList<DirectoryAuditFinding> DeduplicateFindings(IEnumerable<DirectoryAuditFinding> findings)
    {
        return findings
            .GroupBy(finding => $"{finding.Type}|{string.Join("|", finding.RelatedEntityIds.OrderBy(id => id, StringComparer.Ordinal))}")
            .Select(group => group.First())
            .ToArray();
    }

    private static string? CanonicalizeUnit(NormalizedUnitResult unit)
    {
        var symbol = Normalize(unit.Symbol);
        if (UnitAliases.TryGetValue(symbol, out var canonicalSymbol))
        {
            return canonicalSymbol;
        }

        var name = Normalize(unit.Name);
        return UnitAliases.TryGetValue(name, out var canonicalName) ? canonicalName : null;
    }

    private static bool AreNearDuplicate(string left, string right)
    {
        if (left == right)
        {
            return true;
        }

        if (left.Length < 4 || right.Length < 4)
        {
            return false;
        }

        if (left.Contains(right, StringComparison.Ordinal) || right.Contains(left, StringComparison.Ordinal))
        {
            return true;
        }

        var maxLength = Math.Max(left.Length, right.Length);
        var distance = ComputeLevenshteinDistance(left, right);
        return distance <= 2 || 1d - (double)distance / maxLength >= 0.88d;
    }

    private static int ComputeLevenshteinDistance(string left, string right)
    {
        var matrix = new int[left.Length + 1, right.Length + 1];
        for (var i = 0; i <= left.Length; i++)
        {
            matrix[i, 0] = i;
        }

        for (var j = 0; j <= right.Length; j++)
        {
            matrix[0, j] = j;
        }

        for (var i = 1; i <= left.Length; i++)
        {
            for (var j = 1; j <= right.Length; j++)
            {
                var cost = left[i - 1] == right[j - 1] ? 0 : 1;
                matrix[i, j] = Math.Min(
                    Math.Min(matrix[i - 1, j] + 1, matrix[i, j - 1] + 1),
                    matrix[i - 1, j - 1] + cost);
            }
        }

        return matrix[left.Length, right.Length];
    }

    private static bool IsMostlyDigits(string value)
    {
        var lettersOrDigits = value.Where(char.IsLetterOrDigit).ToArray();
        if (lettersOrDigits.Length == 0)
        {
            return true;
        }

        var digitCount = lettersOrDigits.Count(char.IsDigit);
        return digitCount >= Math.Max(lettersOrDigits.Length - 1, 1);
    }

    private static string Normalize(string? value)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return string.Empty;
        }

        var builder = new StringBuilder(value.Length);
        foreach (var character in value.Trim().ToLowerInvariant())
        {
            var normalized = character == 'ё' ? 'е' : character;
            builder.Append(char.IsLetterOrDigit(normalized) ? normalized : ' ');
        }

        return string.Join(" ", builder.ToString().Split(' ', StringSplitOptions.RemoveEmptyEntries));
    }
}
