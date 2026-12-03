using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;

namespace Trysac.ResilienceReview;

/// <summary>
/// Deterministic static analyzer for remote-call resilience in .NET, Java/Kotlin, and Go.
/// </summary>
public static class ResilienceAnalyzer
{
    /// <summary>
    /// Maximum allowed characters per source file to prevent memory exhaustion on untrusted input.
    /// </summary>
    public const int MaxSourceLength = 1_048_576;

    /// <summary>
    /// Maximum directory recursion depth when scanning a directory tree.
    /// </summary>
    public const int MaxDirectoryDepth = 32;

    /// <summary>
    /// Maximum number of files analyzed in a single scan.
    /// </summary>
    public const int MaxScannedFiles = 2_000;

    private static readonly Regex RetryCountRegex = new(
        @"(?:WaitAndRetry(?:Async)?\s*\(\s*(?<count>\d+)|maxAttempts\s*[(:=]\s*(?<count>\d+)|MaxRetries\s*[:=]\s*(?<count>\d+)|(?<!\w)for\s*\([^;]*;\s*\w+\s*(?<op><=|!=|<)\s*(?<count>\d+))",
        RegexOptions.Compiled | RegexOptions.CultureInvariant);

    /// <summary>
    /// Analyzes a file or directory path for remote-call resilience issues.
    /// </summary>
    /// <param name="targetPath">File or directory path to inspect.</param>
    /// <param name="language">Target language filter.</param>
    /// <returns>A deterministic <see cref="ReviewReport"/>.</returns>
    /// <exception cref="ResilienceReviewException">Thrown when the path is invalid, missing, or exceeds size limits.</exception>
    public static ReviewReport AnalyzePath(string targetPath, TargetLanguage language = TargetLanguage.Auto)
    {
        ArgumentNullException.ThrowIfNull(targetPath);
        if (string.IsNullOrWhiteSpace(targetPath))
        {
            throw new ResilienceReviewException("ERR_EMPTY_PATH", "Target path cannot be blank.");
        }

        if (File.Exists(targetPath))
        {
            var lang = ResolveFileLanguage(targetPath, language);
            if (lang is null)
            {
                return new ReviewReport(0, 1, Array.Empty<Finding>());
            }

            var content = ReadSafeFile(targetPath);
            var displayPath = Path.GetFileName(targetPath);
            var findings = AnalyzeSource(content, displayPath, lang);
            var maxAmp = findings.Count == 0 ? 1 : findings.Max(f => f.EstimatedAmplification);
            return new ReviewReport(1, maxAmp, findings);
        }

        if (Directory.Exists(targetPath))
        {
            var rootFull = Path.GetFullPath(targetPath);
            var files = CollectFiles(rootFull, 0)
                .OrderBy(f => f, StringComparer.Ordinal)
                .ToList();

            if (files.Count > MaxScannedFiles)
            {
                throw new ResilienceReviewException(
                    "ERR_TOO_MANY_FILES",
                    $"Directory exceeds maximum scanned file limit of {MaxScannedFiles}.");
            }

            var allFindings = new List<Finding>();
            var scanned = 0;
            var fileRetryFactors = new List<(string File, int Line, string Lang, int Factor, bool IsClientLayer, bool IsServiceLayer)>();

            foreach (var file in files)
            {
                var lang = ResolveFileLanguage(file, language);
                if (lang is null)
                {
                    continue;
                }

                scanned++;
                var content = ReadSafeFile(file);
                var relPath = NormalizeRelativePath(rootFull, file);
                var fileFindings = AnalyzeSource(content, relPath, lang);
                allFindings.AddRange(fileFindings);

                var factor = ExtractLayerRetryFactor(content, out var isClient, out var isService);
                if (factor > 1 && (isClient || isService))
                {
                    fileRetryFactors.Add((relPath, FindFirstRetryLine(content), lang, factor, isClient, isService));
                }
            }

            // Cross-file nested retry amplification check if not already triggered inside a single file
            var hasClientRetries = fileRetryFactors.Where(x => x.IsClientLayer).ToList();
            var hasServiceRetries = fileRetryFactors.Where(x => x.IsServiceLayer).ToList();
            if (hasClientRetries.Count > 0 && hasServiceRetries.Count > 0)
            {
                var clientEntry = hasClientRetries[0];
                var serviceEntry = hasServiceRetries[0];
                if (!string.Equals(clientEntry.File, serviceEntry.File, StringComparison.Ordinal)
                    && !allFindings.Any(f => f.RuleId == "SK044-R04"))
                {
                    var combinedAmp = clientEntry.Factor * serviceEntry.Factor;
                    allFindings.Add(new Finding(
                        "SK044-R04",
                        "error",
                        clientEntry.File,
                        clientEntry.Line,
                        clientEntry.Lang,
                        $"Nested retries across client ({clientEntry.File}) and service ({serviceEntry.File}) amplify load to {combinedAmp}x total attempts.",
                        "Retry only at the innermost idempotent boundary or propagate a deadline budget; disable outer layer retries.",
                        combinedAmp));
                }
            }

            var ordered = allFindings
                .OrderBy(f => f.File, StringComparer.Ordinal)
                .ThenBy(f => f.Line)
                .ThenBy(f => f.RuleId, StringComparer.Ordinal)
                .ToList();

            var maxAmp = ordered.Count == 0 ? 1 : Math.Max(1, ordered.Max(f => f.EstimatedAmplification));
            return new ReviewReport(scanned, maxAmp, ordered);
        }

        throw new ResilienceReviewException("ERR_PATH_NOT_FOUND", $"Path does not exist: {targetPath}");
    }

    /// <summary>
    /// Analyzes a single source code string and returns all matching findings in deterministic order.
    /// </summary>
    /// <param name="sourceContent">The source text to inspect.</param>
    /// <param name="filePath">The file path used for reporting and language inference.</param>
    /// <param name="language">Target language filter.</param>
    /// <returns>Ordered list of findings.</returns>
    /// <exception cref="ResilienceReviewException">Thrown when input is null, empty path, or exceeds <see cref="MaxSourceLength"/>.</exception>
    public static IReadOnlyList<Finding> AnalyzeContent(
        string sourceContent,
        string filePath,
        TargetLanguage language = TargetLanguage.Auto)
    {
        ArgumentNullException.ThrowIfNull(sourceContent);
        ArgumentNullException.ThrowIfNull(filePath);

        if (string.IsNullOrWhiteSpace(filePath))
        {
            throw new ResilienceReviewException("ERR_EMPTY_PATH", "File path cannot be blank.");
        }

        if (sourceContent.Length > MaxSourceLength)
        {
            throw new ResilienceReviewException(
                "ERR_SOURCE_TOO_LARGE",
                $"Source content length {sourceContent.Length} exceeds limit of {MaxSourceLength} characters.");
        }

        var resolvedLang = ResolveFileLanguage(filePath, language);
        if (resolvedLang is null)
        {
            return Array.Empty<Finding>();
        }

        return AnalyzeSource(sourceContent, filePath.Replace('\\', '/'), resolvedLang);
    }

    private static List<Finding> AnalyzeSource(string content, string filePath, string lang)
    {
        var findings = new List<Finding>();
        var lines = SplitLines(content);

        CheckR01MissingTimeout(content, lines, filePath, lang, findings);
        CheckR02RetryWithoutBackoffOrJitter(content, lines, filePath, lang, findings);
        CheckR03NonIdempotentRetry(content, lines, filePath, lang, findings);
        CheckR04NestedRetriesAmplification(content, lines, filePath, lang, findings);
        CheckR05UnboundedRetry(content, lines, filePath, lang, findings);
        CheckR06CriticalWithoutCircuitBreaker(content, lines, filePath, lang, findings);
        CheckR07SharedPoolWithoutBulkhead(content, lines, filePath, lang, findings);
        CheckR08NonTransient4xxRetry(content, lines, filePath, lang, findings);

        return findings
            .OrderBy(f => f.File, StringComparer.Ordinal)
            .ThenBy(f => f.Line)
            .ThenBy(f => f.RuleId, StringComparer.Ordinal)
            .ToList();
    }

    private static void CheckR01MissingTimeout(
        string content,
        string[] lines,
        string filePath,
        string lang,
        List<Finding> findings)
    {
        var hasTimeout = content.Contains("Timeout", StringComparison.OrdinalIgnoreCase)
            || content.Contains("WithTimeout", StringComparison.OrdinalIgnoreCase)
            || content.Contains("ConnectTimeout", StringComparison.OrdinalIgnoreCase)
            || content.Contains("ReadTimeout", StringComparison.OrdinalIgnoreCase)
            || content.Contains("Duration.of", StringComparison.Ordinal)
            || content.Contains("TimeSpan.From", StringComparison.Ordinal)
            || content.Contains("CancellationTokenSource(", StringComparison.Ordinal);

        if (hasTimeout)
        {
            return;
        }

        for (var i = 0; i < lines.Length; i++)
        {
            var line = lines[i];
            if (IsCommentLine(line))
            {
                continue;
            }

            var matched = false;
            if (lang == "dotnet" && (line.Contains("new HttpClient(", StringComparison.Ordinal)
                || line.Contains("AddHttpClient(", StringComparison.Ordinal)))
            {
                matched = true;
            }
            else if (lang == "java" && (line.Contains("new RestTemplate(", StringComparison.Ordinal)
                || line.Contains("WebClient.create(", StringComparison.Ordinal)
                || line.Contains("WebClient.builder()", StringComparison.Ordinal)
                || line.Contains("HttpClient.newHttpClient(", StringComparison.Ordinal)))
            {
                matched = true;
            }
            else if (lang == "go" && (line.Contains("http.Client{", StringComparison.Ordinal)
                || line.Contains("&http.Client{", StringComparison.Ordinal)
                || line.Contains("http.Get(", StringComparison.Ordinal)
                || line.Contains("http.Post(", StringComparison.Ordinal)
                || line.Contains("http.DefaultClient", StringComparison.Ordinal)))
            {
                matched = true;
            }

            if (matched)
            {
                findings.Add(new Finding(
                    "SK044-R01",
                    "error",
                    filePath,
                    i + 1,
                    lang,
                    "Remote HTTP client or call has no explicit timeout configured.",
                    GetTimeoutPolicySuggestion(lang)));
                break;
            }
        }
    }

    private static void CheckR02RetryWithoutBackoffOrJitter(
        string content,
        string[] lines,
        string filePath,
        string lang,
        List<Finding> findings)
    {
        var hasJitter = content.Contains("jitter", StringComparison.OrdinalIgnoreCase)
            || content.Contains("DecorrelatedJitter", StringComparison.OrdinalIgnoreCase)
            || content.Contains("UseJitter", StringComparison.OrdinalIgnoreCase)
            || content.Contains("ofExponentialRandomBackoff", StringComparison.OrdinalIgnoreCase)
            || content.Contains("rand.Intn", StringComparison.Ordinal)
            || content.Contains("rand.Float", StringComparison.Ordinal)
            || content.Contains("Random.Shared", StringComparison.Ordinal)
            || content.Contains("ThreadLocalRandom", StringComparison.Ordinal);

        var hasExponential = content.Contains("Math.Pow", StringComparison.OrdinalIgnoreCase)
            || content.Contains("math.Pow", StringComparison.Ordinal)
            || content.Contains("Exponential", StringComparison.OrdinalIgnoreCase)
            || content.Contains("Backoff", StringComparison.OrdinalIgnoreCase)
            || content.Contains("<<", StringComparison.Ordinal);

        if (hasJitter && hasExponential)
        {
            return;
        }

        for (var i = 0; i < lines.Length; i++)
        {
            var line = lines[i];
            if (IsCommentLine(line))
            {
                continue;
            }

            var isPollyRetryWithoutJitter = line.Contains(".Retry(", StringComparison.Ordinal)
                || line.Contains(".RetryAsync(", StringComparison.Ordinal)
                || (line.Contains("WaitAndRetry", StringComparison.Ordinal) && !hasJitter);

            var isResilience4jWithoutRandom = (line.Contains("RetryConfig.custom()", StringComparison.Ordinal)
                || line.Contains("waitDuration(", StringComparison.Ordinal)) && !hasJitter;

            var isManualLoopWithFixedSleep = (line.Contains("for (", StringComparison.Ordinal)
                || line.Contains("for ", StringComparison.Ordinal))
                && HasSleepInWindow(lines, i, 8)
                && !hasJitter;

            if (isPollyRetryWithoutJitter || isResilience4jWithoutRandom || isManualLoopWithFixedSleep)
            {
                findings.Add(new Finding(
                    "SK044-R02",
                    "error",
                    filePath,
                    i + 1,
                    lang,
                    "Retry policy or loop lacks exponential backoff with random jitter, risking synchronized retry storms.",
                    GetBackoffPolicySuggestion(lang)));
                break;
            }
        }
    }

    private static void CheckR03NonIdempotentRetry(
        string content,
        string[] lines,
        string filePath,
        string lang,
        List<Finding> findings)
    {
        if (!HasAnyRetryConstruct(content))
        {
            return;
        }

        var hasIdempotencyKey = content.Contains("Idempotency-Key", StringComparison.OrdinalIgnoreCase)
            || content.Contains("IdempotencyKey", StringComparison.OrdinalIgnoreCase)
            || content.Contains("X-Idempotency-Key", StringComparison.OrdinalIgnoreCase)
            || content.Contains("idempotent", StringComparison.OrdinalIgnoreCase);

        if (hasIdempotencyKey)
        {
            return;
        }

        for (var i = 0; i < lines.Length; i++)
        {
            var line = lines[i];
            if (IsCommentLine(line))
            {
                continue;
            }

            if (line.Contains("PostAsync(", StringComparison.Ordinal)
                || line.Contains("PostAsJsonAsync(", StringComparison.Ordinal)
                || line.Contains("HttpMethod.Post", StringComparison.Ordinal)
                || line.Contains("postForObject(", StringComparison.Ordinal)
                || line.Contains("postForEntity(", StringComparison.Ordinal)
                || line.Contains(".post()", StringComparison.Ordinal)
                || line.Contains("http.Post(", StringComparison.Ordinal)
                || line.Contains("http.MethodPost", StringComparison.Ordinal)
                || line.Contains("\"POST\"", StringComparison.Ordinal))
            {
                findings.Add(new Finding(
                    "SK044-R03",
                    "error",
                    filePath,
                    i + 1,
                    lang,
                    "Retrying a non-idempotent POST or mutation without an Idempotency-Key header risks duplicate side effects.",
                    "Attach a deterministic Idempotency-Key header per logical operation or restrict retries to idempotent methods (GET, HEAD, PUT, DELETE)."));
                break;
            }
        }
    }

    private static void CheckR04NestedRetriesAmplification(
        string content,
        string[] lines,
        string filePath,
        string lang,
        List<Finding> findings)
    {
        var matches = RetryCountRegex.Matches(content);
        if (matches.Count < 2)
        {
            return;
        }

        var factors = new List<int>();
        foreach (Match match in matches)
        {
            if (int.TryParse(match.Groups["count"].Value, out var count) && count > 0)
            {
                var op = match.Groups["op"].Success ? match.Groups["op"].Value : string.Empty;
                var attempts = op == "<=" ? count + 1 : (op == "<" || op == "!=" ? count : count + 1);
                if (match.Value.Contains("maxAttempts", StringComparison.Ordinal))
                {
                    attempts = count;
                }

                factors.Add(Math.Max(2, attempts));
            }
        }

        if (factors.Count >= 2)
        {
            var totalAmplification = factors.Aggregate(1, (acc, val) => acc * val);
            var lineNum = FindFirstRetryLine(content);
            findings.Add(new Finding(
                "SK044-R04",
                "error",
                filePath,
                lineNum,
                lang,
                $"Nested retries across multiple layers multiply outbound load to {totalAmplification}x attempts per request.",
                "Consolidate retries into a single boundary layer and pass a shared per-request deadline to downstream calls.",
                totalAmplification));
        }
    }

    private static void CheckR05UnboundedRetry(
        string content,
        string[] lines,
        string filePath,
        string lang,
        List<Finding> findings)
    {
        for (var i = 0; i < lines.Length; i++)
        {
            var line = lines[i];
            if (IsCommentLine(line))
            {
                continue;
            }

            if (line.Contains("RetryForever", StringComparison.Ordinal)
                || line.Contains("WaitAndRetryForever", StringComparison.Ordinal)
                || line.Contains("while (true)", StringComparison.Ordinal)
                || line.Contains("while(true)", StringComparison.Ordinal)
                || line.Contains("Integer.MAX_VALUE", StringComparison.Ordinal)
                || line.Contains("int.MaxValue", StringComparison.Ordinal)
                || Regex.IsMatch(line, @"\bfor\s*\{"))
            {
                var hasDeadlineCap = content.Contains("CancelAfter(", StringComparison.Ordinal)
                    || content.Contains("WithTimeout(", StringComparison.Ordinal)
                    || content.Contains("TimeLimiter", StringComparison.Ordinal);

                if (!hasDeadlineCap)
                {
                    findings.Add(new Finding(
                        "SK044-R05",
                        "error",
                        filePath,
                        i + 1,
                        lang,
                        "Unbounded retry loop or policy without a maximum attempt cap or overall time budget.",
                        "Cap retries to at most 3 attempts and enforce an overall deadline budget across all attempts."));
                    break;
                }
            }
        }
    }

    private static void CheckR06CriticalWithoutCircuitBreaker(
        string content,
        string[] lines,
        string filePath,
        string lang,
        List<Finding> findings)
    {
        var hasCircuitBreaker = content.Contains("CircuitBreaker", StringComparison.OrdinalIgnoreCase)
            || content.Contains("gobreaker", StringComparison.OrdinalIgnoreCase)
            || content.Contains("AddStandardResilienceHandler", StringComparison.Ordinal);

        if (hasCircuitBreaker)
        {
            return;
        }

        for (var i = 0; i < lines.Length; i++)
        {
            var line = lines[i];
            if (IsCommentLine(line))
            {
                continue;
            }

            var isCriticalCall = line.Contains("Critical", StringComparison.OrdinalIgnoreCase)
                || line.Contains("Payment", StringComparison.OrdinalIgnoreCase)
                || line.Contains("Billing", StringComparison.OrdinalIgnoreCase)
                || line.Contains("Checkout", StringComparison.OrdinalIgnoreCase)
                || line.Contains("AuthService", StringComparison.OrdinalIgnoreCase);

            if (isCriticalCall && HasAnyRemoteOrRetryConstruct(content))
            {
                findings.Add(new Finding(
                    "SK044-R06",
                    "error",
                    filePath,
                    i + 1,
                    lang,
                    "Critical remote dependency is called without a circuit breaker to fast-fail during outages.",
                    GetCircuitBreakerSuggestion(lang)));
                break;
            }
        }
    }

    private static void CheckR07SharedPoolWithoutBulkhead(
        string content,
        string[] lines,
        string filePath,
        string lang,
        List<Finding> findings)
    {
        var hasBulkhead = content.Contains("Bulkhead", StringComparison.OrdinalIgnoreCase)
            || content.Contains("SemaphoreSlim", StringComparison.Ordinal)
            || content.Contains("MaxConnectionsPerServer", StringComparison.Ordinal)
            || content.Contains("MaxConnsPerHost", StringComparison.Ordinal)
            || content.Contains("ConcurrencyLimiter", StringComparison.Ordinal);

        if (hasBulkhead)
        {
            return;
        }

        for (var i = 0; i < lines.Length; i++)
        {
            var line = lines[i];
            if (IsCommentLine(line))
            {
                continue;
            }

            if (line.Contains("SharedPool", StringComparison.OrdinalIgnoreCase)
                || line.Contains("SharedClient", StringComparison.OrdinalIgnoreCase)
                || line.Contains("SlowDependency", StringComparison.OrdinalIgnoreCase)
                || line.Contains("SlowService", StringComparison.OrdinalIgnoreCase)
                || line.Contains("ReportingService", StringComparison.OrdinalIgnoreCase)
                || line.Contains("Executors.newCachedThreadPool(", StringComparison.Ordinal))
            {
                findings.Add(new Finding(
                    "SK044-R07",
                    "error",
                    filePath,
                    i + 1,
                    lang,
                    "Shared client or unbounded thread pool calls a slow dependency without bulkhead isolation.",
                    GetBulkheadSuggestion(lang)));
                break;
            }
        }
    }

    private static void CheckR08NonTransient4xxRetry(
        string content,
        string[] lines,
        string filePath,
        string lang,
        List<Finding> findings)
    {
        if (!HasAnyRetryConstruct(content))
        {
            return;
        }

        var excludes4xx = content.Contains("!= 400", StringComparison.Ordinal)
            || content.Contains(">= 500", StringComparison.Ordinal)
            || content.Contains("Is5xx", StringComparison.OrdinalIgnoreCase)
            || content.Contains("HandleTransientHttpError", StringComparison.Ordinal)
            || content.Contains("ignoreExceptions", StringComparison.Ordinal);

        if (excludes4xx)
        {
            return;
        }

        for (var i = 0; i < lines.Length; i++)
        {
            var line = lines[i];
            if (IsCommentLine(line))
            {
                continue;
            }

            if (line.Contains("!response.IsSuccessStatusCode", StringComparison.Ordinal)
                || line.Contains("EnsureSuccessStatusCode(", StringComparison.Ordinal)
                || line.Contains("StatusCode >= 400", StringComparison.Ordinal)
                || line.Contains("statusCode() >= 400", StringComparison.Ordinal)
                || line.Contains("is4xxClientError(", StringComparison.Ordinal)
                || line.Contains("HttpStatusCode.BadRequest", StringComparison.Ordinal)
                || line.Contains("HttpStatusCode.NotFound", StringComparison.Ordinal)
                || line.Contains("HttpStatus.BAD_REQUEST", StringComparison.Ordinal)
                || line.Contains("http.StatusBadRequest", StringComparison.Ordinal))
            {
                findings.Add(new Finding(
                    "SK044-R08",
                    "error",
                    filePath,
                    i + 1,
                    lang,
                    "Retry predicate triggers on non-transient 4xx client errors (400/401/403/404/422) that will deterministically fail again.",
                    "Retry only on transient transport failures, HTTP 5xx, 408 Request Timeout, and 429 Too Many Requests."));
                break;
            }
        }
    }

    private static int ExtractLayerRetryFactor(string content, out bool isClientLayer, out bool isServiceLayer)
    {
        isClientLayer = content.Contains("Client", StringComparison.OrdinalIgnoreCase)
            || content.Contains("Gateway", StringComparison.OrdinalIgnoreCase)
            || content.Contains("Caller", StringComparison.OrdinalIgnoreCase);
        isServiceLayer = content.Contains("Service", StringComparison.OrdinalIgnoreCase)
            || content.Contains("Handler", StringComparison.OrdinalIgnoreCase)
            || content.Contains("Repository", StringComparison.OrdinalIgnoreCase);

        var match = RetryCountRegex.Match(content);
        if (!match.Success || !int.TryParse(match.Groups["count"].Value, out var count) || count <= 0)
        {
            return 1;
        }

        var op = match.Groups["op"].Success ? match.Groups["op"].Value : string.Empty;
        if (match.Value.Contains("maxAttempts", StringComparison.Ordinal))
        {
            return Math.Max(2, count);
        }

        return op == "<" || op == "!=" ? Math.Max(2, count) : Math.Max(2, count + 1);
    }

    private static int FindFirstRetryLine(string content)
    {
        var lines = SplitLines(content);
        for (var i = 0; i < lines.Length; i++)
        {
            if (lines[i].Contains("Retry", StringComparison.OrdinalIgnoreCase)
                || lines[i].Contains("maxAttempts", StringComparison.OrdinalIgnoreCase)
                || lines[i].Contains("for (", StringComparison.Ordinal)
                || lines[i].Contains("for ", StringComparison.Ordinal))
            {
                return i + 1;
            }
        }

        return 1;
    }

    private static bool HasSleepInWindow(string[] lines, int startLine, int window)
    {
        var end = Math.Min(lines.Length, startLine + window);
        for (var i = startLine; i < end; i++)
        {
            var l = lines[i];
            if (l.Contains("Thread.Sleep", StringComparison.Ordinal)
                || l.Contains("Task.Delay", StringComparison.Ordinal)
                || l.Contains("Thread.sleep", StringComparison.Ordinal)
                || l.Contains("time.Sleep", StringComparison.Ordinal))
            {
                return true;
            }
        }

        return false;
    }

    private static bool HasAnyRetryConstruct(string content)
    {
        return content.Contains("Retry", StringComparison.OrdinalIgnoreCase)
            || content.Contains("maxAttempts", StringComparison.OrdinalIgnoreCase)
            || content.Contains("Thread.Sleep", StringComparison.Ordinal)
            || content.Contains("Task.Delay", StringComparison.Ordinal)
            || content.Contains("Thread.sleep", StringComparison.Ordinal)
            || content.Contains("time.Sleep", StringComparison.Ordinal);
    }

    private static bool HasAnyRemoteOrRetryConstruct(string content)
    {
        return HasAnyRetryConstruct(content)
            || content.Contains("HttpClient", StringComparison.Ordinal)
            || content.Contains("RestTemplate", StringComparison.Ordinal)
            || content.Contains("WebClient", StringComparison.Ordinal)
            || content.Contains("http.Client", StringComparison.Ordinal)
            || content.Contains("http.Get", StringComparison.Ordinal)
            || content.Contains("http.Post", StringComparison.Ordinal);
    }

    private static string GetTimeoutPolicySuggestion(string lang) => lang switch
    {
        "dotnet" => "Set HttpClient.Timeout = TimeSpan.FromSeconds(5) or add a Polly TimeoutStrategy per attempt (e.g. 2s).",
        "java" => "Configure connectTimeout(Duration.ofSeconds(2)) and responseTimeout/readTimeout(Duration.ofSeconds(5)) on the client.",
        "go" => "Initialize &http.Client{Timeout: 5 * time.Second} and pass context.WithTimeout(ctx, 2*time.Second) per request.",
        _ => "Configure an explicit connection and per-request timeout on the HTTP client.",
    };

    private static string GetBackoffPolicySuggestion(string lang) => lang switch
    {
        "dotnet" => "Use Polly WaitAndRetryAsync with Backoff.DecorrelatedJitterBackoffV2(TimeSpan.FromMilliseconds(200), retryCount: 3) or DelayBackoffType.Exponential with UseJitter = true.",
        "java" => "Use Resilience4j IntervalFunction.ofExponentialRandomBackoff(Duration.ofMillis(200), 2.0, 0.5) with maxAttempts(3).",
        "go" => "Compute exponential delay base * (1 << attempt) plus random jitter rand.Int63n(jitterMax) before time.Sleep.",
        _ => "Use exponential backoff with random jitter and cap maximum attempts to 3.",
    };

    private static string GetCircuitBreakerSuggestion(string lang) => lang switch
    {
        "dotnet" => "Wrap the dependency with Polly CircuitBreakerStrategy (FailureRatio = 0.5, MinimumThroughput = 10, BreakDuration = TimeSpan.FromSeconds(30)).",
        "java" => "Wrap the dependency with Resilience4j CircuitBreakerConfig (failureRateThreshold(50), minimumNumberOfCalls(10), waitDurationInOpenState(Duration.ofSeconds(30))).",
        "go" => "Wrap outbound calls with sony/gobreaker CircuitBreaker (MaxRequests: 3, Timeout: 30*time.Second, ReadyToTrip: failureRatio >= 0.5).",
        _ => "Protect the critical dependency with a circuit breaker that opens when failure rate exceeds 50%.",
    };

    private static string GetBulkheadSuggestion(string lang) => lang switch
    {
        "dotnet" => "Isolate the dependency with Polly BulkheadAsync(maxParallelization: 20, maxQueuingActions: 10) or dedicated SocketsHttpHandler.MaxConnectionsPerServer.",
        "java" => "Isolate the dependency with Resilience4j BulkheadConfig.custom().maxConcurrentCalls(20).maxWaitDuration(Duration.ofMillis(100)).build().",
        "go" => "Bound concurrency per dependency using a buffered channel semaphore make(chan struct{}, 20) and dedicated http.Transport{MaxConnsPerHost: 20}.",
        _ => "Isolate slow dependencies in a dedicated connection pool and concurrency bulkhead.",
    };

    private static bool IsCommentLine(string line)
    {
        var trimmed = line.AsSpan().TrimStart();
        return trimmed.StartsWith("//", StringComparison.Ordinal)
            || trimmed.StartsWith("/*", StringComparison.Ordinal)
            || trimmed.StartsWith("*", StringComparison.Ordinal);
    }

    private static string[] SplitLines(string content)
    {
        return content.Replace("\r\n", "\n", StringComparison.Ordinal)
            .Replace('\r', '\n')
            .Split('\n');
    }

    private static string? ResolveFileLanguage(string filePath, TargetLanguage filter)
    {
        var ext = Path.GetExtension(filePath).ToLowerInvariant();
        var detected = ext switch
        {
            ".cs" => "dotnet",
            ".java" or ".kt" => "java",
            ".go" => "go",
            _ => null,
        };

        if (detected is null)
        {
            return null;
        }

        return filter switch
        {
            TargetLanguage.Auto => detected,
            TargetLanguage.DotNet => detected == "dotnet" ? detected : null,
            TargetLanguage.Java => detected == "java" ? detected : null,
            TargetLanguage.Go => detected == "go" ? detected : null,
            _ => null,
        };
    }

    private static IEnumerable<string> CollectFiles(string directory, int depth)
    {
        if (depth > MaxDirectoryDepth)
        {
            throw new ResilienceReviewException(
                "ERR_MAX_DEPTH_EXCEEDED",
                $"Directory hierarchy exceeds maximum recursion depth of {MaxDirectoryDepth}.");
        }

        foreach (var file in Directory.EnumerateFiles(directory))
        {
            yield return file;
        }

        foreach (var subDir in Directory.EnumerateDirectories(directory).OrderBy(d => d, StringComparer.Ordinal))
        {
            var name = Path.GetFileName(subDir);
            if (name is "bin" or "obj" or "node_modules" or ".git")
            {
                continue;
            }

            foreach (var child in CollectFiles(subDir, depth + 1))
            {
                yield return child;
            }
        }
    }

    private static string ReadSafeFile(string path)
    {
        var info = new FileInfo(path);
        if (info.Length > MaxSourceLength)
        {
            throw new ResilienceReviewException(
                "ERR_FILE_TOO_LARGE",
                $"File '{Path.GetFileName(path)}' exceeds maximum size limit of {MaxSourceLength} bytes.");
        }

        return File.ReadAllText(path);
    }

    private static string NormalizeRelativePath(string rootFull, string fileFull)
    {
        var rel = Path.GetRelativePath(rootFull, fileFull);
        return rel.Replace('\\', '/');
    }
}
