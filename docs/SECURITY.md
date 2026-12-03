# Security and Threat Model

## Threat Model

`Trysac.ResilienceReview` analyzes untrusted source code repositories locally.

### Mitigations

- **No Code Execution**: Analyzed `.cs`, `.java`, `.kt`, and `.go` files are read strictly as plain text; no build tools, compilers, or plugins are invoked.
- **No Network or Environment Access**: Neither the C# library nor the POSIX skill scripts perform network requests or read environment variables.
- **Resource Caps**:
  - `MaxSourceLength` = 1,048,576 bytes per file.
  - `MaxDirectoryDepth` = 32 nested directories.
  - `MaxScannedFiles` = 2,000 files per invocation.
- **Safe Error Reporting**: `ResilienceReviewException` truncates messages at 200 characters and exposes a stable `Code` property (`ERR_*`).
