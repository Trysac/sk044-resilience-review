# Resilience Review Audit Report

## Executive Summary

- **Target Path**: `<path>`
- **Scanned Files**: `<count>`
- **Total Findings**: `<count>`
- **Max Estimated Retry Amplification**: `<factor>x`

## Findings Table

| Rule | Severity | Location | Language | Amplification | Issue | Recommended Fix |
|---|---|---|---|---|---|---|
| `SK044-R01` | `error` | `file:line` | `dotnet|java|go` | `1x` | Missing explicit timeout | Configure per-attempt and overall timeout |

## Time Budget & Amplification Analysis

- **Caller Timeout**: `<ms>`
- **Downstream Worst-Case Retry Budget**: `<ms>`
- **Budget Alignment**: `PASS | FAIL`

## Remediation Priorities

1. **Immediate (P0)**: Collapse nested retries (`SK044-R04`), cap unbounded loops (`SK044-R05`), and set explicit client timeouts (`SK044-R01`).
2. **High (P1)**: Add exponential backoff + jitter (`SK044-R02`), protect `POST` retries with `Idempotency-Key` (`SK044-R03`), and stop retrying `4xx` responses (`SK044-R08`).
3. **Architecture (P2)**: Add circuit breakers on critical dependencies (`SK044-R06`) and bulkheads on slow dependencies (`SK044-R07`).
