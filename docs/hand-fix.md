# Hand fix

The factory exhausted its fix budget with the gates still failing; the code was repaired by hand on 2026-12-03.

- Cause: dotnet format failed because the .cs fixtures under tests/fixtures were compiled by the test project (missing Polly types); then CA1305/CA1861/CA1862 analyzer errors and a r02 negative fixture false positive
- Fix: Stored C# fixtures as .cs.txt and staged them under real names in tests; used InvariantCulture, a params helper and ordinal equals; treat new Random( as jitter
- Effort: about 45 minutes.
