# TABLO Manual Frontend QA Test Case

## Test Case
- **ID:** NEG-001
- **Scenario:** Negative
- **Area:** AUTH
- **Title:** Invalid login password

## Objective
Verify incorrect password is rejected.

## TABLO Context
Derived from the current TABLO project context and the verified SA-9, SA-10, and FVT-1 architecture/results. Execute this case against the current running application one-by-one.

## Preconditions
Valid account exists.

## Test Steps
1. Enter valid email and incorrect password.
2. Submit.

## Expected Result
Login fails; no protected page is shown; safe error is displayed.

## Evidence To Capture
Screenshot of safe error.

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
