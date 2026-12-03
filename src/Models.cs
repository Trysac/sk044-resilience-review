using System;
using System.Collections.Generic;

namespace Trysac.ResilienceReview;

/// <summary>
/// Target language filter for scanning source files.
/// </summary>
public enum TargetLanguage
{
    /// <summary>Automatically detect language from file extensions.</summary>
    Auto,

    /// <summary>Scan only .NET C# files (.cs).</summary>
    DotNet,

    /// <summary>Scan only Java and Kotlin files (.java, .kt).</summary>
    Java,

    /// <summary>Scan only Go files (.go).</summary>
    Go,
}

/// <summary>
/// Output format for the CLI and report formatter.
/// </summary>
public enum OutputFormat
{
    /// <summary>JSON report format.</summary>
    Json,

    /// <summary>Markdown report format.</summary>
    Markdown,
}

/// <summary>
/// Represents an individual resilience finding in a source file.
/// </summary>
/// <param name="RuleId">The rule identifier (e.g. SK044-R01).</param>
/// <param name="Severity">The severity level (e.g. error).</param>
/// <param name="File">The normalized relative or file path.</param>
/// <param name="Line">The 1-based line number of the finding.</param>
/// <param name="Language">The language identifier (dotnet, java, go).</param>
/// <param name="Message">Description of the resilience issue found.</param>
/// <param name="SuggestedPolicy">Recommended resilience policy and parameters.</param>
/// <param name="EstimatedAmplification">Estimated total call attempts across layers when applicable.</param>
public sealed record Finding(
    string RuleId,
    string Severity,
    string File,
    int Line,
    string Language,
    string Message,
    string SuggestedPolicy,
    int EstimatedAmplification = 1);

/// <summary>
/// Summary metrics and findings produced by a resilience review scan.
/// </summary>
/// <param name="ScannedFiles">Number of source files analyzed.</param>
/// <param name="EstimatedMaxAmplification">Maximum call amplification factor detected across layers.</param>
/// <param name="Findings">Ordered list of resilience findings.</param>
public sealed record ReviewReport(
    int ScannedFiles,
    int EstimatedMaxAmplification,
    IReadOnlyList<Finding> Findings);
