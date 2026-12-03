# resilience-review

Audit remote-call resilience in .NET, Java and Go: timeouts, retries with backoff and jitter, circuit breakers, bulkheads, retry amplification and idempotency of retried calls.

## Install

```bash
dotnet add package Trysac.ResilienceReview
```

Or run the Lite POSIX scanner directly without compiling:

```bash
sh skill/resilience-review/scripts/scan-resilience.sh ./src
```

## Usage

```bash
resilience-review check ./src --lang auto --format md
```

Example output:

```markdown
# Resilience Review Report

- **Scanned files**: 2
- **Findings**: 2
- **Estimated max retry amplification**: 1x

| Rule | Severity | Location | Language | Amplification | Message | Suggested Policy |
|---|---|---|---|---|---|---|
| SK044-R01 | error | `CatalogClient.cs:7` | dotnet | 1x | Remote HTTP client or call has no explicit timeout configured. | Set HttpClient.Timeout = TimeSpan.FromSeconds(5) or add a Polly TimeoutStrategy per attempt (e.g. 2s). |
| SK044-R02 | error | `OrderSender.java:5` | java | 1x | Retry policy or loop lacks exponential backoff with random jitter, risking synchronized retry storms. | Use Resilience4j IntervalFunction.ofExponentialRandomBackoff(Duration.ofMillis(200), 2.0, 0.5) with maxAttempts(3). |
```

Programmatic API:

```csharp
using Trysac.ResilienceReview;

var report = ResilienceAnalyzer.AnalyzePath("./src", TargetLanguage.Auto);
var markdown = ReportFormatter.Format(report, OutputFormat.Markdown);
```

## Exit codes

| Code | Meaning |
|---|---|
| `0` | Scan completed with zero resilience findings. |
| `1` | Scan completed with one or more resilience findings (`error` severity). |
| `2` | Usage error, invalid flag, missing path or input size limit exceeded. |
