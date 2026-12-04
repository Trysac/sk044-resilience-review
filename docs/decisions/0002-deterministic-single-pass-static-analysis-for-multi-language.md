# Deterministic single-pass static analysis for multi-language resilience rules

Status: accepted (generated, pending human review)

## Context

Teams operating services in .NET, Java/Kotlin, and Go need a deterministic way to audit remote calls for missing timeouts, naive retries without backoff or jitter, non-idempotent POST retries, cross-layer retry amplification, unbounded retry loops, missing circuit breakers, shared pools without bulkheads, and 4xx retry filters without executing untrusted code or accessing the network.

## Decision

Implement a pure C# static analyzer (ResilienceAnalyzer), formatter (ReportFormatter), and CLI runner (CliRunner) in the standard library alongside a zero-dependency POSIX sh/awk Lite scanner, enforcing input size and recursion depth limits and deterministic sorting by file, line, and rule ID.

## Consequences

The CLI and library produce byte-identical JSON and Markdown reports across runs with zero external runtime dependencies, and the Lite skill works out of the box on any POSIX environment without compiling the .NET project.
