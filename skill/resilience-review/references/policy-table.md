# Resilience Policy Reference Table (Lite)

## Recommended Defaults by Language

| Control | .NET (Polly v8 / HttpClient) | Java (Resilience4j / Spring) | Go (`net/http` + `gobreaker`) |
|---|---|---|---|
| **Per-attempt timeout (SK044-R01)** | `TimeoutStrategyOptions { Timeout = TimeSpan.FromSeconds(2) }` | `TimeLimiterConfig.custom().timeoutDuration(Duration.ofSeconds(2))` | `ctx, cancel := context.WithTimeout(ctx, 2*time.Second)` |
| **Overall client timeout (SK044-R01)** | `httpClient.Timeout = TimeSpan.FromSeconds(10)` | `connectTimeout(Duration.ofSeconds(2))`, `readTimeout(Duration.ofSeconds(10))` | `&http.Client{Timeout: 10 * time.Second}` |
| **Retry with backoff + jitter (SK044-R02)** | `DelayBackoffType.Exponential`, `UseJitter = true`, `MaxRetryAttempts = 3`, base `200ms` | `IntervalFunction.ofExponentialRandomBackoff(200ms, 2.0, 0.5)`, `maxAttempts(3)` | `delay := base * (1 << attempt) + time.Duration(rand.Int63n(100)) * time.Millisecond` |
| **Idempotency (SK044-R03)** | Send `Idempotency-Key` header on retried `POST` | Send `Idempotency-Key` header on retried `POST` | Set `req.Header.Set("Idempotency-Key", key)` |
| **Layer budget (SK044-R04)** | Retry only at innermost client; disable outer retries | Single `@Retry` at outbound adapter only | Retry only in leaf client wrapper |

## Lite Checklist

- [ ] Every `HttpClient`, `RestTemplate`, `WebClient`, and `http.Client` defines an explicit timeout.
- [ ] Every retry policy uses exponential backoff with random jitter.
- [ ] Retries are capped at 3 attempts.
- [ ] Non-idempotent `POST` requests are never retried without an `Idempotency-Key`.
