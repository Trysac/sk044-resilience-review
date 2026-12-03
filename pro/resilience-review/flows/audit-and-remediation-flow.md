# Step-by-Step Audit and Remediation Flow

## Phase 1: Discovery

1. Run `sh pro/resilience-review/scripts/scan-resilience-pro.sh <repo-root>`.
2. Group all findings by service boundary and downstream dependency.

## Phase 2: Amplification and Budget Triage

1. Trace call chains from API Gateway -> BFF -> Domain Service -> Database/External API.
2. If more than one layer configures retries (`SK044-R04`), keep retries only at the innermost idempotent adapter.
3. Verify that caller timeout > callee worst-case retry budget.

## Phase 3: Policy Application

1. Apply per-attempt and overall timeouts (`SK044-R01`).
2. Replace fixed delays with exponential backoff + jitter (`SK044-R02`).
3. Add `Idempotency-Key` propagation for retried `POST` operations (`SK044-R03`).
4. Cap attempts at 3 (`SK044-R05`), wrap critical paths in a circuit breaker (`SK044-R06`), and isolate slow dependencies in a bulkhead (`SK044-R07`).
5. Restrict retry predicates to transient 5xx/429/408 errors (`SK044-R08`).
