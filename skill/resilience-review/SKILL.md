---
name: resilience-review
description: "Audit remote-call resilience in .NET, Java and Go: timeouts, retries with backoff and jitter, circuit breakers, bulkheads, retry amplification and idempotency of retried calls."
metadata:
  version: "1.0.0"
---

# Resilience Review (Lite Skill)

## When to Use

Activate this skill when the user asks to:
- Review retries, timeouts, circuit breakers, or bulkheads in .NET, Java/Kotlin, or Go services.
- Inspect `HttpClient`, `RestTemplate`, `WebClient`, or `http.Client` calls lacking explicit timeouts.
- Audit Polly, Resilience4j, or manual retry loops for missing backoff and jitter.
- Evaluate nested retries and retry amplification across service boundaries.

## When NOT to use

- Idempotency of message consumers and outbox delivery: use outbox-idempotency.
- In-process concurrency bugs: use concurrency-review.
- Error type design and wrapping: use error-handling-review.
- Chaos testing or load testing a live system: the audit is static.
- Languages other than .NET, Java and Go: the rules do not cover them.

## Agent Workflow

1. **Inventory outbound calls**: Locate all HTTP/RPC clients and resilience wrappers in `.cs`, `.java`, `.kt`, and `.go` files.
2. **Run the Lite scanner**: Execute the POSIX script below (no compilation required) to flag `SK044-R01` (missing timeouts) and `SK044-R02` (retries without backoff/jitter).
3. **Calculate timeout budget and amplification**: Multiply retry attempts across layers and verify that outer timeouts exceed inner attempts plus backoff.
4. **Check idempotency**: Confirm retried mutations (`POST`) carry an `Idempotency-Key`.
5. **Recommend language-specific policies**: Use `references/policy-table.md` to propose concrete Polly, Resilience4j, or Go configurations.

## Running the Lite Scanner

```sh
sh skill/resilience-review/scripts/scan-resilience.sh <path>
```

- Prints findings as `file:line: RULE message`.
- Exit codes: `0` no findings, `1` findings detected, `2` usage error.
