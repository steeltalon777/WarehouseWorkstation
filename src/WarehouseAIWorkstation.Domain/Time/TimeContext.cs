namespace WarehouseAIWorkstation.Domain.Time;

public sealed class TimeContext
{
    public DateTime LocalNow { get; set; }

    public string TimeZoneId { get; set; } = string.Empty;

    public string FormattedTimestamp { get; set; } = string.Empty;

    public string FormattedDate { get; set; } = string.Empty;

    public string DayOfWeekLabel { get; set; } = string.Empty;

    public string PromptBlock { get; set; } = string.Empty;
}
