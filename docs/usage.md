# CLI and Library Usage

## Command Syntax

```text
resilience-review check <path> [--lang auto|dotnet|java|go] [--format json|md]
```

## Arguments and Flags

- `<path>`: Path to a single source file (`.cs`, `.java`, `.kt`, `.go`) or directory tree to scan.
- `--lang auto|dotnet|java|go`: Filter analyzed files by ecosystem (`auto` by default).
- `--format json|md`: Output report format (`json` by default, or `md` for Markdown tables).
- `-h`, `--help`: Print usage summary and exit with code `0`.

## Exit Codes

- `0`: No resilience findings were detected.
- `1`: One or more resilience findings (`error` severity) were detected.
- `2`: Invalid CLI arguments, unknown flags, missing target path, or input size/depth limit exceeded.

## Deterministic Guarantees

- No network calls, no environment variable reads, and no execution of analyzed code.
- Files and findings are sorted lexicographically by normalized relative path, 1-based line number, and rule ID.
- Running the tool twice on the same directory tree produces byte-identical JSON and Markdown output.
