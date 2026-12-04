# Resilience Review Rules (SK044)

## SK044-R01 — Remote call without explicit timeout

- **What**: Detects `HttpClient`, `RestTemplate`, `WebClient`, or Go `http.Client`/`http.Get` instantiated or invoked without an explicit timeout.
- **Why**: Default HTTP timeouts range from 100 seconds (.NET) to infinity (Java and Go `http.DefaultClient`), causing thread and connection pool exhaustion when a dependency stalls.
- **Fix**: Set an explicit per-try timeout (`TimeSpan.FromSeconds(2)` in Polly, `Duration.ofSeconds(2)` in Java, or `&http.Client{Timeout: 5 * time.Second}` in Go).
- **Heuristic caveat**: Static analysis inspects the current file for timeout configuration; timeouts configured solely in external dependency injection modules may require suppression or co-located configuration.

## SK044-R02 — Retry without exponential backoff and jitter

- **What**: Detects retry loops (`for` + fixed `Sleep`/`Delay`) or retry policies (`Retry`, `WaitAndRetry`, `RetryConfig`) that lack exponential backoff and random jitter.
- **Why**: Immediate or fixed-interval retries synchronize across callers during partial outages, creating a thundering herd that prevents recovery.
- **Fix**: Use decorrelated jitter backoff in Polly (`Backoff.DecorrelatedJitterBackoffV2`), `IntervalFunction.ofExponentialRandomBackoff` in Resilience4j, or `base * (1 << attempt) + rand.Int63n(jitter)` in Go.
- **Heuristic caveat**: Custom jitter helper functions defined in separate files are not resolved across compilation units.

## SK044-R03 — Retry of non-idempotent POST or mutation

- **What**: Detects HTTP `POST` calls inside a file that configures retries without setting an `Idempotency-Key` header.
- **Why**: If a network timeout occurs after the server commits a mutation, retrying a non-idempotent POST duplicates charges, orders, or state transitions.
- **Fix**: Propagate a deterministic `Idempotency-Key` header per logical operation or restrict automatic retries to idempotent methods (`GET`, `HEAD`, `PUT`, `DELETE`).
- **Heuristic caveat**: Checks for idempotency headers in the same source file.

## SK044-R04 — Nested retries across layers (retry amplification)

- **What**: Detects multiple retry policies in a single call path or across client and service layers, calculating the multiplicative attempt factor.
- **Why**: Three attempts at the client, three at the service, and three at the data client multiply a single failure into `4 x 4 x 4 = 64` downstream calls.
- **Fix**: Retry at a single innermost idempotent boundary and pass a decreasing deadline budget across service hops.
- **Heuristic caveat**: Amplification factor is estimated from literal retry counts (`WaitAndRetry(N)`, `maxAttempts(N)`, `for` loop bounds).

## SK044-R05 — Unbounded retry attempts or missing total time budget

- **What**: Detects `RetryForever`, `WaitAndRetryForever`, `while (true)` or `for {}` retry loops without a maximum attempt cap or deadline (`CancelAfter`, `TimeLimiter`, `WithTimeout`).
- **Why**: Endless retries pin worker threads indefinitely and amplify outages.
- **Fix**: Cap retries at 3 attempts and wrap the entire operation in a total deadline budget.
- **Heuristic caveat**: Looks for explicit cancellation or time limiter tokens in the same file.

## SK044-R06 — Critical dependency without circuit breaker

- **What**: Detects remote calls to critical dependencies (`Payment`, `Billing`, `Checkout`, `AuthService`, `Critical`) that lack a circuit breaker.
- **Why**: Without a circuit breaker, callers continue waiting for timeouts against a dead dependency instead of failing fast.
- **Fix**: Wrap the dependency in a Polly `CircuitBreakerStrategy`, Resilience4j `CircuitBreaker`, or Go `gobreaker.CircuitBreaker`.
- **Heuristic caveat**: Criticality is inferred from class, method, or identifier naming conventions.

## SK044-R07 — Shared pool without bulkhead for slow dependencies

- **What**: Detects calls to slow or reporting dependencies (`SlowService`, `SlowDependency`, `ReportingService`, `SharedPool`, `Executors.newCachedThreadPool()`) without concurrency isolation.
- **Why**: A single slow downstream service can saturate a shared thread or connection pool and take down unrelated fast endpoints.
- **Fix**: Apply a Polly `BulkheadAsync` / `ConcurrencyLimiter`, Resilience4j `Bulkhead`, or bounded Go semaphore channel with `MaxConnsPerHost`.
- **Heuristic caveat**: Identifies shared pools and slow dependencies via type and member naming patterns.

## SK044-R08 — Retrying non-transient 4xx client errors

- **What**: Detects retry predicates that trigger on all non-2xx responses (`!response.IsSuccessStatusCode`, `statusCode >= 400`, `BadRequest`, `NotFound`) without excluding deterministic 4xx errors.
- **Why**: HTTP `400`, `401`, `403`, `404`, and `422` indicate invalid client requests that will fail identically on every retry, wasting quota and latency.
- **Fix**: Retry only on network exceptions, HTTP `5xx`, `408 Request Timeout`, and `429 Too Many Requests`.
- **Heuristic caveat**: Inspects status-code predicates in the retry policy definition.
