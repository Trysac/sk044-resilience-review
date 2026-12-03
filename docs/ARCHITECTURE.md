# Architecture

## Overview

`Trysac.ResilienceReview` is a deterministic static analyzer and CLI for auditing remote-call resilience in `.cs`, `.java`, `.kt`, and `.go` source files.

## Components

1. **`ResilienceAnalyzer` (`src/ResilienceAnalyzer.cs`)**: Pure, side-effect-free inspection engine implementing rules `SK044-R01` through `SK044-R08`, cross-layer retry amplification estimation, and input size/depth guards.
2. **`ReportFormatter` (`src/ReportFormatter.cs`)**: Deterministic serializer producing byte-identical JSON and Markdown reports with LF line endings.
3. **`CliRunner` (`src/CliRunner.cs`)**: Parses `check <path> [--lang auto|dotnet|java|go] [--format json|md]` and maps results to exit codes `0`, `1`, and `2`.
4. **Lite Skill (`skill/resilience-review/`)**: Zero-dependency POSIX `sh`/`awk` scripts and policy tables for `SK044-R01` and `SK044-R02`.
