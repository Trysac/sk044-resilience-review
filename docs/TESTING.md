# Testing Strategy

## Test Tiers

- **Fixture-based Unit and E2E Tests (`tests/ResilienceReviewTests.cs`)**: Every rule (`SK044-R01` through `SK044-R08`) has dedicated positive and negative fixtures under `tests/fixtures/` covering .NET, Java, and Go.
- **Determinism Verification**: Verifies byte-identical JSON and Markdown outputs across repeated CLI runs.
- **Property-based Tests (`tests/TextPropertiesTests.cs`)**: FsCheck properties validate normalization invariants and analyzer determinism on arbitrary inputs.
