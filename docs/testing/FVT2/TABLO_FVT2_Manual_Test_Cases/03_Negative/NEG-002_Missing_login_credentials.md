# TABLO Manual Frontend QA Test Case

## Test Case
- **ID:** NEG-002
- **Scenario:** Negative
- **Area:** AUTH
- **Title:** Missing login credentials

## Objective
Verify required authentication fields.

## TABLO Context
Derived from the current TABLO project context and the verified SA-9, SA-10, and FVT-1 architecture/results. Execute this case against the current running application one-by-one.

## Preconditions
Logged out or on login page.

## Test Steps
1. Leave email/password empty.
2. Submit.

## Expected Result
Validation prevents submission or API safely rejects it; no login occurs.

## Evidence To Capture
Screenshot of validation/error result.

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
