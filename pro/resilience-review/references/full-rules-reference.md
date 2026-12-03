# Full Rules Reference & Library Recipes (SK044-R01 to SK044-R08)

## SK044-R01 — Explicit Timeouts

- **Rule**: Never rely on default client timeouts.
- **Formula**: `OverallTimeout >= (MaxAttempts * PerAttemptTimeout) + Sum(BackoffDelays)`.
- **Polly (.NET)**: Combine an outer `TimeoutStrategy` (10s) with an inner per-attempt `TimeoutStrategy` (2s).
- **Resilience4j (Java)**: Set `connectTimeout(Duration.ofSeconds(2))` and `responseTimeout(Duration.ofSeconds(2))` on `HttpClient`.
- **Go**: Use `&http.Client{Timeout: 10 * time.Second}` and per-attempt `context.WithTimeout(ctx, 2*time.Second)`.

## SK044-R02 — Exponential Backoff with Jitter

- **Rule**: Every retry delay must grow exponentially and add random jitter.
- **Why**: Spreads retry spikes evenly after a transient fault.

## SK044-R03 — Idempotency of Retried Mutations

- **Rule**: Never retry `POST` unless an `Idempotency-Key` header uniquely identifies the business intent.

## SK044-R04 — Retry Amplification Across Layers

- **Rule**: Retry at only one boundary layer. If gateway retries 3 times (4 tries) and service retries 3 times (4 tries), a single user click generates 16 backend requests.

## SK044-R05 — Bounded Attempts and Time Budget

- **Rule**: Never use `RetryForever` or `while (true)` without a hard attempt cap (`<= 3`) and a deadline (`CancellationTokenSource.CancelAfter`).

## SK044-R06 — Circuit Breaker on Critical Dependencies

- **Rule**: Wrap payment, auth, and checkout dependencies with a circuit breaker (50% failure threshold, minimum 10 calls, 30s break duration).

## SK044-R07 — Bulkhead Isolation for Slow Dependencies

- **Rule**: Cap maximum concurrent calls and queue depth per downstream host so slow reporting or export endpoints cannot exhaust the main worker pool.

## SK044-R08 — Do Not Retry Non-Transient 4xx Errors

- **Rule**: Retry only on network failures, HTTP `500`/`502`/`503`/`504`, `408`, and `429`. Never retry `400`, `401`, `403`, `404`, or `422`.
