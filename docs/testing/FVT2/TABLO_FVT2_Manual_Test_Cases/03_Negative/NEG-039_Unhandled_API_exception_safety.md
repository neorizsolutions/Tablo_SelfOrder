# TABLO Manual Frontend QA Test Case

## Test Case
- **ID:** NEG-039
- **Scenario:** Negative
- **Area:** ERROR
- **Title:** Unhandled API exception safety

## Objective
Verify unexpected error response.

## TABLO Context
Derived from the current TABLO project context and the verified SA-9, SA-10, and FVT-1 architecture/results. Execute this case against the current running application one-by-one.

## Preconditions
Controlled test endpoint/scenario capable of triggering a safe server exception in test environment.

## Test Steps
1. Trigger the controlled failure.
2. Inspect response.

## Expected Result
No stack trace, SQL details, file paths, credentials, or internal secrets are exposed.

## Evidence To Capture
Redacted response.

## Actual Result
<!-- Fill after execution. -->

## Status
- [ ] PASS
- [ ] FAIL
- [ ] BLOCKED
- [ ] NOT TESTED

## Notes / Defect
<!-- If failed, record exact reproduction, route/page, relevant HTTP status if applicable, and screenshot filename. Never paste credentials or secrets. -->

## Severity If Failed
- [ ] P0 Critical
- [ ] P1 High
- [ ] P2 Medium
- [ ] P3 Low
