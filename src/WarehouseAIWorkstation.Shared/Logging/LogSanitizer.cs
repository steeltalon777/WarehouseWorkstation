using System.Text.RegularExpressions;

namespace WarehouseAIWorkstation.Shared.Logging;

public static class LogSanitizer
{
    private static readonly Regex WhitespaceRegex = new(@"\s+", RegexOptions.Compiled);

    public static string Preview(string? value, int maxLength)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return string.Empty;
        }

        var normalized = WhitespaceRegex.Replace(value.Trim(), " ");
        return normalized.Length <= maxLength
            ? normalized
            : $"{normalized[..maxLength]}...";
    }

    public static string SecretPresence(string? secret)
    {
        return $"present={!string.IsNullOrWhiteSpace(secret)} length={secret?.Length ?? 0}";
    }

    public static string MaskSecret(string? secret, int visiblePrefixLength = 3)
    {
        if (string.IsNullOrWhiteSpace(secret))
        {
            return "not-set";
        }

        var sanitized = secret.Trim();
        var prefixLength = Math.Min(Math.Max(0, visiblePrefixLength), sanitized.Length);
        var prefix = sanitized[..prefixLength];
        return $"{prefix}***";
    }
}
