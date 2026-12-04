using FsCheck;
using FsCheck.Fluent;
using FsCheck.Xunit;

namespace Trysac.ResilienceReview.Tests;

/// <summary>Property-based tests for <see cref="Text"/> and <see cref="ResilienceAnalyzer"/>.</summary>
public class TextPropertiesTests
{
    [Property]
    public Property NormalizedTextIsTrimmedAndLowercase(NonNull<string> raw)
    {
        var input = raw.Get;
        if (string.IsNullOrWhiteSpace(input))
        {
            return Prop.ToProperty(true);
        }

        var normalized = Text.Normalize(input);
        return Prop.ToProperty(
            normalized == normalized.Trim() &&
            string.Equals(normalized, normalized.ToLowerInvariant(), StringComparison.Ordinal));
    }

    [Property]
    public Property AnalyzerIsDeterministicOnArbitrarySnippets(NonNull<string> raw)
    {
        var snippet = raw.Get;
        if (snippet.Length > 4096)
        {
            snippet = snippet[..4096];
        }

        var first = ResilienceAnalyzer.AnalyzeContent(snippet, "Sample.cs", TargetLanguage.DotNet);
        var second = ResilienceAnalyzer.AnalyzeContent(snippet, "Sample.cs", TargetLanguage.DotNet);
        return Prop.ToProperty(first.Count == second.Count);
    }
}
