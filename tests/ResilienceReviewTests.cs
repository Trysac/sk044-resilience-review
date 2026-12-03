using System;
using System.IO;
using System.Linq;
using Xunit;

namespace Trysac.ResilienceReview.Tests;

/// <summary>
/// Unit and end-to-end tests for <see cref="ResilienceAnalyzer"/>, <see cref="ReportFormatter"/>, and <see cref="CliRunner"/>.
/// </summary>
public class ResilienceReviewTests
{
    private static string GetFixturePath(string fileName) =>
        Path.Combine(AppContext.BaseDirectory, "fixtures", fileName);

    [Theory]
    [InlineData("r01_positive_dotnet.cs", "SK044-R01", true)]
    [InlineData("r01_negative_go.go", "SK044-R01", false)]
    [InlineData("r02_positive_java.java", "SK044-R02", true)]
    [InlineData("r02_negative_dotnet.cs", "SK044-R02", false)]
    [InlineData("r03_positive_dotnet.cs", "SK044-R03", true)]
    [InlineData("r03_negative_dotnet.cs", "SK044-R03", false)]
    [InlineData("r04_positive_dotnet.cs", "SK044-R04", true)]
    [InlineData("r04_negative_dotnet.cs", "SK044-R04", false)]
    [InlineData("r05_positive_dotnet.cs", "SK044-R05", true)]
    [InlineData("r05_negative_dotnet.cs", "SK044-R05", false)]
    [InlineData("r06_positive_java.java", "SK044-R06", true)]
    [InlineData("r06_negative_java.java", "SK044-R06", false)]
    [InlineData("r07_positive_java.java", "SK044-R07", true)]
    [InlineData("r07_negative_java.java", "SK044-R07", false)]
    [InlineData("r08_positive_dotnet.cs", "SK044-R08", true)]
    [InlineData("r08_negative_dotnet.cs", "SK044-R08", false)]
    public void RuleFixturesProduceExpectedFindings(string fixtureFile, string expectedRule, bool shouldTrigger)
    {
        var path = GetFixturePath(fixtureFile);
        var report = ResilienceAnalyzer.AnalyzePath(path);

        if (shouldTrigger)
        {
            Assert.Contains(report.Findings, f => f.RuleId == expectedRule);
        }
        else
        {
            Assert.DoesNotContain(report.Findings, f => f.RuleId == expectedRule);
        }
    }

    [Fact]
    public void CliExitCodesMatchAcceptanceCriteria()
    {
        var cleanPath = GetFixturePath("r01_negative_go.go");
        var dirtyPath = GetFixturePath("r01_positive_dotnet.cs");

        using var out0 = new StringWriter();
        using var err0 = new StringWriter();
        var exit0 = CliRunner.Run(new[] { "check", cleanPath, "--format", "json" }, out0, err0);
        Assert.Equal(0, exit0);
        Assert.Empty(err0.ToString());

        using var out1 = new StringWriter();
        using var err1 = new StringWriter();
        var exit1 = CliRunner.Run(new[] { "check", dirtyPath, "--format", "md" }, out1, err1);
        Assert.Equal(1, exit1);
        Assert.Contains("SK044-R01", out1.ToString(), StringComparison.Ordinal);

        using var out2 = new StringWriter();
        using var err2 = new StringWriter();
        var exit2 = CliRunner.Run(new[] { "check", "--format", "invalid" }, out2, err2);
        Assert.Equal(2, exit2);
        Assert.NotEmpty(err2.ToString());
    }

    [Fact]
    public void OutputIsByteIdenticalAcrossTwoRuns()
    {
        var fixturesDir = Path.Combine(AppContext.BaseDirectory, "fixtures");

        using var outJson1 = new StringWriter();
        using var errJson1 = new StringWriter();
        var code1 = CliRunner.Run(new[] { "check", fixturesDir, "--format", "json" }, outJson1, errJson1);

        using var outJson2 = new StringWriter();
        using var errJson2 = new StringWriter();
        var code2 = CliRunner.Run(new[] { "check", fixturesDir, "--format", "json" }, outJson2, errJson2);

        Assert.Equal(1, code1);
        Assert.Equal(code1, code2);
        Assert.Equal(outJson1.ToString(), outJson2.ToString());

        using var outMd1 = new StringWriter();
        using var outMd2 = new StringWriter();
        CliRunner.Run(new[] { "check", fixturesDir, "--format", "md" }, outMd1, errJson1);
        CliRunner.Run(new[] { "check", fixturesDir, "--format", "md" }, outMd2, errJson2);
        Assert.Equal(outMd1.ToString(), outMd2.ToString());
    }

    [Fact]
    public void CrossFileNestedRetriesCalculateAmplificationInTempDir()
    {
        var tempDir = Path.Combine(Path.GetTempPath(), "resilience_test_" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(tempDir);
        try
        {
            File.WriteAllText(
                Path.Combine(tempDir, "OrderClient.cs"),
                "using System; using Polly; public class OrderClient { public void Call() { var rng = new Random(1); Policy.Handle<Exception>().WaitAndRetry(3, i => TimeSpan.FromMilliseconds(Math.Pow(2, i) * 10 + rng.Next(1, 5))); } }");
            File.WriteAllText(
                Path.Combine(tempDir, "OrderService.java"),
                "package p; public class OrderService { public void handle() { int maxAttempts = 3; double jitter = Math.pow(2, 1) + java.util.concurrent.ThreadLocalRandom.current().nextInt(5); } }");

            var report = ResilienceAnalyzer.AnalyzePath(tempDir, TargetLanguage.Auto);
            var r04 = report.Findings.FirstOrDefault(f => f.RuleId == "SK044-R04");
            Assert.NotNull(r04);
            Assert.Equal(12, r04.EstimatedAmplification);
            Assert.Equal(12, report.EstimatedMaxAmplification);
        }
        finally
        {
            if (Directory.Exists(tempDir))
            {
                Directory.Delete(tempDir, recursive: true);
            }
        }
    }

    [Theory]
    [InlineData("dotnet", "SK044-R01")]
    [InlineData("java", "SK044-R02")]
    [InlineData("go", "SK044-R01")]
    public void CliLanguageFilterSelectsMatchingFiles(string langFlag, string ruleToVerify)
    {
        var fixturesDir = Path.Combine(AppContext.BaseDirectory, "fixtures");
        using var stdout = new StringWriter();
        using var stderr = new StringWriter();
        var code = CliRunner.Run(new[] { "check", fixturesDir, "--lang", langFlag, "--format", "json" }, stdout, stderr);

        if (langFlag == "go")
        {
            Assert.Equal(0, code);
            Assert.DoesNotContain(ruleToVerify, stdout.ToString(), StringComparison.Ordinal);
        }
        else
        {
            Assert.Equal(1, code);
            Assert.Contains(ruleToVerify, stdout.ToString(), StringComparison.Ordinal);
        }
    }

    [Fact]
    public void CliHandlesHelpAndInvalidUsages()
    {
        using var outHelp = new StringWriter();
        using var errHelp = new StringWriter();
        Assert.Equal(0, CliRunner.Run(new[] { "--help" }, outHelp, errHelp));
        Assert.Contains("resilience-review check <path>", outHelp.ToString(), StringComparison.Ordinal);

        Assert.Equal(0, CliRunner.Run(new[] { "check", "-h" }, outHelp, errHelp));
        Assert.Equal(2, CliRunner.Run(Array.Empty<string>(), outHelp, errHelp));
        Assert.Equal(2, CliRunner.Run(new[] { "unknown" }, outHelp, errHelp));
        Assert.Equal(2, CliRunner.Run(new[] { "check" }, outHelp, errHelp));
        Assert.Equal(2, CliRunner.Run(new[] { "check", "a", "b" }, outHelp, errHelp));
        Assert.Equal(2, CliRunner.Run(new[] { "check", "--unknown-flag" }, outHelp, errHelp));
        Assert.Equal(2, CliRunner.Run(new[] { "check", "--lang", "rust" }, outHelp, errHelp));
        Assert.Equal(2, CliRunner.Run(new[] { "check", "nonexistent_file.cs" }, outHelp, errHelp));
    }

    [Fact]
    public void EnforcesSizeLimitsAndExceptionTruncation()
    {
        var oversized = new string('a', ResilienceAnalyzer.MaxSourceLength + 10);
        var ex = Assert.Throws<ResilienceReviewException>(() =>
            ResilienceAnalyzer.AnalyzeContent(oversized, " Oversized.cs"));
        Assert.Equal("ERR_SOURCE_TOO_LARGE", ex.Code);

        var longMsg = new string('x', 300);
        var customEx = new ResilienceReviewException("ERR_TEST", longMsg);
        Assert.True(customEx.Message.Length <= 200);
        Assert.Equal("ERR_TEST", customEx.Code);

        var defaultEx = new ResilienceReviewException();
        Assert.Equal("ERR_INVALID_ARGUMENT", defaultEx.Code);

        var inner = new InvalidOperationException("inner");
        var wrappedEx = new ResilienceReviewException("wrapped", inner);
        Assert.Same(inner, wrappedEx.InnerException);

        Assert.Throws<ResilienceReviewException>(() => ResilienceAnalyzer.AnalyzeContent("code", "   "));
        Assert.Throws<ResilienceReviewException>(() => ResilienceAnalyzer.AnalyzePath("   "));
    }

    [Fact]
    public void IgnoresUnsupportedExtensionsGracefully()
    {
        var findings = ResilienceAnalyzer.AnalyzeContent("SELECT 1;", "query.sql");
        Assert.Empty(findings);
    }
}
