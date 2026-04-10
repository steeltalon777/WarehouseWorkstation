using System.Globalization;
using Microsoft.Extensions.Logging;
using WarehouseAIWorkstation.Application.Contracts;
using WarehouseAIWorkstation.Domain.Time;
using WarehouseAIWorkstation.Shared.Logging;

namespace WarehouseAIWorkstation.Application.Services;

public sealed class TimeContextService : ITimeContextService
{
    private static readonly CultureInfo RuCulture = new("ru-RU");
    private readonly ILogger<TimeContextService> _logger;

    public TimeContextService(ILogger<TimeContextService> logger)
    {
        _logger = logger;
    }

    public TimeContext GetCurrent()
    {
        var context = BuildContext(TimeZoneInfo.Local, "[dd.MM.yyyy | dddd | HH:mm]");
        _logger.LogDebug(
            "Time context refreshed. TimeZoneId={TimeZoneId}, Timestamp={Timestamp}",
            context.TimeZoneId,
            context.FormattedTimestamp);
        return context;
    }

    public TimeContext GetCurrent(string timeZoneId, string timestampFormat)
    {
        TimeZoneInfo timeZone;
        try
        {
            timeZone = TimeZoneInfo.FindSystemTimeZoneById(timeZoneId);
        }
        catch (TimeZoneNotFoundException)
        {
            _logger.LogWarning("Requested time zone not found. RequestedTimeZoneId={TimeZoneId}. Falling back to local zone.", timeZoneId);
            timeZone = TimeZoneInfo.Local;
        }
        catch (InvalidTimeZoneException)
        {
            _logger.LogWarning("Requested time zone is invalid. RequestedTimeZoneId={TimeZoneId}. Falling back to local zone.", timeZoneId);
            timeZone = TimeZoneInfo.Local;
        }

        var effectiveFormat = string.IsNullOrWhiteSpace(timestampFormat) ? "[dd.MM.yyyy | dddd | HH:mm]" : timestampFormat;
        var context = BuildContext(timeZone, effectiveFormat);
        _logger.LogDebug(
            "Time context refreshed. TimeZoneId={TimeZoneId}, Timestamp={Timestamp}, Format={Format}, PromptPreview={PromptPreview}",
            context.TimeZoneId,
            context.FormattedTimestamp,
            effectiveFormat,
            LogSanitizer.Preview(context.PromptBlock, 300));
        return context;
    }

    public string BuildPromptBlock()
    {
        return GetCurrent().PromptBlock;
    }

    public string BuildPromptBlock(string timeZoneId, string timestampFormat)
    {
        return GetCurrent(timeZoneId, timestampFormat).PromptBlock;
    }

    private static TimeContext BuildContext(TimeZoneInfo timeZone, string timestampFormat)
    {
        var localNow = TimeZoneInfo.ConvertTime(DateTime.Now, timeZone);
        var formattedTimestamp = localNow.ToString(timestampFormat, RuCulture);
        var formattedDate = localNow.ToString("dd.MM.yyyy", RuCulture);
        var dayOfWeekLabel = localNow.ToString("dddd", RuCulture);
        var promptBlock = string.Join(
            Environment.NewLine,
            $"Текущее локальное время пользователя: {formattedTimestamp}",
            $"Часовой пояс: {timeZone.Id}",
            $"Сегодняшняя дата: {formattedDate}");

        return new TimeContext
        {
            LocalNow = localNow,
            TimeZoneId = timeZone.Id,
            FormattedTimestamp = formattedTimestamp,
            FormattedDate = formattedDate,
            DayOfWeekLabel = dayOfWeekLabel,
            PromptBlock = promptBlock
        };
    }
}
