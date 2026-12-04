# Process log: sk044

Written from the factory ledger; the last gate rounds were repaired by hand.

## Time

- Generation and fix rounds in the factory: 4576 s of model time
- Hand fix: 45 min

## Tokens

- Calls: 11
- input_tokens: 1705180
- output_tokens: 103220
- Cost: USD 3.5195

| Phase | Calls | Input | Output | USD |
|---|---|---|---|---|
| fix-1 | 2 | 451723 | 3853 | 0.4320 |
| fix-2 | 2 | 407860 | 2290 | 0.3996 |
| fix-3 | 2 | 469907 | 5987 | 0.4518 |
| fix-4 | 2 | 354837 | 1791 | 0.3667 |
| generation | 3 | 20853 | 89299 | 1.8694 |

## Errors, causes and fixes

- The factory ran out of its fix budget with the gates still failing.
- Hand fix cause: dotnet format failed because the .cs fixtures under tests/fixtures were compiled by the test project (missing Polly types); then CA1305/CA1861/CA1862 analyzer errors and a r02 negative fixture false positive
- Hand fix: Stored C# fixtures as .cs.txt and staged them under real names in tests; used InvariantCulture, a params helper and ordinal equals; treat new Random( as jitter

## Decisions

- See docs/decisions/.

## Verification

- The factory gate image ran scripts/check.sh to exit 0 after the hand fix.
