using System;
using System.Collections.Generic;
using System.IO;

namespace Trysac.ResilienceReview;

/// <summary>
/// Deterministic command-line interface runner for the <c>resilience-review</c> tool.
/// </summary>
public static class CliRunner
{
    /// <summary>
    /// Executes the CLI command and writes output or usage errors to the provided text writers.
    /// </summary>
    /// <param name="args">Command-line arguments.</param>
    /// <param name="stdout">Standard output writer.</param>
    /// <param name="stderr">Standard error writer.</param>
    /// <returns>Exit code: 0 if no findings, 1 if findings exist, 2 on usage or input error.</returns>
    public static int Run(IReadOnlyList<string> args, TextWriter stdout, TextWriter stderr)
    {
        ArgumentNullException.ThrowIfNull(args);
        ArgumentNullException.ThrowIfNull(stdout);
        ArgumentNullException.ThrowIfNull(stderr);

        if (args.Count == 0 || IsHelpFlag(args[0]))
        {
            if (args.Count > 0 && IsHelpFlag(args[0]))
            {
                WriteUsage(stdout);
                return 0;
            }

            WriteUsage(stderr);
            return 2;
        }

        if (!string.Equals(args[0], "check", StringComparison.Ordinal))
        {
            stderr.Write($"Error: unknown command '{args[0]}'. Expected 'check'.\n");
            WriteUsage(stderr);
            return 2;
        }

        string? targetPath = null;
        var language = TargetLanguage.Auto;
        var format = OutputFormat.Json;

        for (var i = 1; i < args.Count; i++)
        {
            var arg = args[i];
            if (IsHelpFlag(arg))
            {
                WriteUsage(stdout);
                return 0;
            }

            if (string.Equals(arg, "--lang", StringComparison.Ordinal))
            {
                if (i + 1 >= args.Count || !TryParseLanguage(args[++i], out language))
                {
                    stderr.Write("Error: invalid or missing value for --lang. Allowed: auto|dotnet|java|go.\n");
                    return 2;
                }
            }
            else if (string.Equals(arg, "--format", StringComparison.Ordinal))
            {
                if (i + 1 >= args.Count || !TryParseFormat(args[++i], out format))
                {
                    stderr.Write("Error: invalid or missing value for --format. Allowed: json|md.\n");
                    return 2;
                }
            }
            else if (arg.StartsWith("-", StringComparison.Ordinal))
            {
                stderr.Write($"Error: unknown flag '{arg}'.\n");
                return 2;
            }
            else if (targetPath is null)
            {
                targetPath = arg;
            }
            else
            {
                stderr.Write("Error: multiple target paths specified.\n");
                return 2;
            }
        }

        if (string.IsNullOrWhiteSpace(targetPath))
        {
            stderr.Write("Error: missing required <path> argument.\n");
            WriteUsage(stderr);
            return 2;
        }

        try
        {
            var report = ResilienceAnalyzer.AnalyzePath(targetPath, language);
            var output = ReportFormatter.Format(report, format);
            stdout.Write(output);
            return report.Findings.Count == 0 ? 0 : 1;
        }
        catch (ResilienceReviewException ex)
        {
            stderr.Write($"Error [{ex.Code}]: {ex.Message}\n");
            return 2;
        }
    }

    private static bool IsHelpFlag(string arg) =>
        string.Equals(arg, "-h", StringComparison.Ordinal) || string.Equals(arg, "--help", StringComparison.Ordinal);

    private static bool TryParseLanguage(string value, out TargetLanguage language)
    {
        switch (value)
        {
            case "auto":
                language = TargetLanguage.Auto;
                return true;
            case "dotnet":
                language = TargetLanguage.DotNet;
                return true;
            case "java":
                language = TargetLanguage.Java;
                return true;
            case "go":
                language = TargetLanguage.Go;
                return true;
            default:
                language = TargetLanguage.Auto;
                return false;
        }
    }

    private static bool TryParseFormat(string value, out OutputFormat format)
    {
        switch (value)
        {
            case "json":
                format = OutputFormat.Json;
                return true;
            case "md":
                format = OutputFormat.Markdown;
                return true;
            default:
                format = OutputFormat.Json;
                return false;
        }
    }

    private static void WriteUsage(TextWriter writer)
    {
        writer.Write("Usage: resilience-review check <path> [--lang auto|dotnet|java|go] [--format json|md]\n");
    }
}
