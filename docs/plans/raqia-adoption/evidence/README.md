# Assessment receipts

These logs were captured during the 2026-12-01 repository assessment, before any
implementation changes. [Baseline](../baseline.md) records revisions, commands,
environment failures and the limits of each successful check.

- [POC/V2 tests](mythicduel-tests.log): 77 plus seven passed; V2 CS8603 compile warning.
- [Incremental solution build](mythicduel-build.log): success, zero warnings/errors reported.
- [Raqia restore/build and failed executable launch](raqia-build.log): build passed;
  the first test launch could not find the user-installed .NET runtime.
- [Raqia corrected test invocation](raqia-tests.log): 353 passed, one Windows-only skip.

Paths in the logs identify the assessment environment, not portable dependency
locations. Future stories must produce evidence for their own tested revisions.
