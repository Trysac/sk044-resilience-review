---
name: resilience-review
description: "Audit remote-call resilience in .NET, Java and Go: timeouts, retries with backoff and jitter, circuit breakers, bulkheads, retry amplification and idempotency of retried calls."
---

# Resilience Review (Pro Skill)

## When to Use

Use this Pro skill whenever reviewing, designing, or troubleshooting service-to-service communication in .NET, Java/Kotlin, or Go:
- Auditing `HttpClient`, `RestTemplate`, `WebClient`, or `http.Client` for missing per-attempt and overall timeouts (`SK044-R01`).
- Replacing fixed sleeps or naive retries with exponential backoff and decorrelated jitter (`SK044-R02`).
- Preventing duplicate side effects on retried `POST` and mutation calls (`SK044-R03`).
- Eliminating multi-layer retry amplification (`SK044-R04`) and unbounded retry loops (`SK044-R05`).
- Protecting critical dependencies with circuit breakers (`SK044-R06`) and isolating slow dependencies with bulkheads (`SK044-R07`).
- Filtering out non-transient `4xx` responses from retry predicates (`SK044-R08`).

## Complete 7-Step Agent Workflow

1. **Inventory Outbound Dependencies**: Map every remote client, HTTP call site, and resilience decorator across `.cs`, `.java`, `.kt`, and `.go` files.
2. **Run the Full Pro Scanner**:
   ```sh
   sh pro/resilience-review/scripts/scan-resilience-pro.sh <path>
   ```
3. **Compute Time Budget & Amplification**:
   - Total attempts across $L$ layers: $\prod_{i=1}^{L} (1 + R_i)$.
   - Worst-case latency budget: $\sum_{a=1}^{1+R} T_{\text{attempt}} + \sum_{a=1}^{R} D_{\text{backoff}}(a)$.
   - Follow `flows/time-budget-calculation.md`.
4. **Verify Idempotency of Retried Operations**: Inspect every retried `POST`/`PATCH` for a deterministic `Idempotency-Key` header.
5. **Select Library Policy Recipes**: Apply the production configurations from `references/full-rules-reference.md` and `examples/`.
6. **Verify Bulkhead & Circuit Breaker Isolation**: Ensure slow dependencies cannot drain shared pools and critical paths fail fast when unhealthy.
7. **Generate the Audit Report**: Populate `templates/report.md` with findings, amplification math, and concrete code remediations.
