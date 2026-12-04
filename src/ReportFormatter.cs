using System.Text;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace Trysac.ResilienceReview;

/// <summary>
/// Formats a <see cref="ReviewReport"/> deterministically as JSON or Markdown.
/// </summary>
public static class ReportFormatter
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        WriteIndented = true,
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
        DefaultIgnoreCondition = JsonIgnoreCondition.Never,
    };

    /// <summary>
    /// Renders the specified <see cref="ReviewReport"/> in the requested <see cref="OutputFormat"/>.
    /// </summary>
    /// <param name="report">The analysis report to format.</param>
    /// <param name="format">The desired output format.</param>
    /// <returns>Deterministic string representation with LF line endings.</returns>
    public static string Format(ReviewReport report, OutputFormat format)
    {
        ArgumentNullException.ThrowIfNull(report);

        return format switch
        {
            OutputFormat.Json => FormatJson(report),
            OutputFormat.Markdown => FormatMarkdown(report),
            _ => throw new ResilienceReviewException("ERR_INVALID_FORMAT", $"Unsupported output format: {format}"),
        };
    }

    private static string FormatJson(ReviewReport report)
    {
        var json = JsonSerializer.Serialize(report, JsonOptions);
        return json.Replace("\r\n", "\n", StringComparison.Ordinal) + "\n";
    }

    private static string FormatMarkdown(ReviewReport report)
    {
        var sb = new StringBuilder();
        sb.Append("# Resilience Review Report\n\n");
        sb.Append(System.Globalization.CultureInfo.InvariantCulture, $"- **Scanned files**: {report.ScannedFiles}\n");
        sb.Append(System.Globalization.CultureInfo.InvariantCulture, $"- **Findings**: {report.Findings.Count}\n");
        sb.Append(System.Globalization.CultureInfo.InvariantCulture, $"- **Estimated max retry amplification**: {report.EstimatedMaxAmplification}x\n\n");

        if (report.Findings.Count == 0)
        {
            sb.Append("No resilience issues found.\n");
            return sb.ToString();
        }

        sb.Append("| Rule | Severity | Location | Language | Amplification | Message | Suggested Policy |\n");
        sb.Append("|---|---|---|---|---|---|---|\n");
        foreach (var f in report.Findings)
        {
            sb.Append("| ").Append(f.RuleId)
              .Append(" | ").Append(f.Severity)
              .Append(" | `").Append(f.File).Append(':').Append(f.Line).Append("` |")
              .Append(' ').Append(f.Language)
              .Append(" | ").Append(f.EstimatedAmplification).Append("x |")
              .Append(' ').Append(EscapeMarkdown(f.Message))
              .Append(" | ").Append(EscapeMarkdown(f.SuggestedPolicy))
              .Append(" |\n");
        }

        return sb.ToString();
    }

    private static string EscapeMarkdown(string text)
    {
        return text.Replace("|", "\\|", StringComparison.Ordinal);
    }
}
