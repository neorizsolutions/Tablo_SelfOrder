# TABLO Manual Frontend QA Test Case

## Test Case
- **ID:** NORM-016
- **Scenario:** Normal
- **Area:** SETTINGS
- **Title:** Open restaurant settings

## Objective
Verify normal settings access.

## TABLO Context
Derived from the current TABLO project context and the verified SA-9, SA-10, and FVT-1 architecture/results. Execute this case against the current running application one-by-one.

## Preconditions
Restaurant Admin logged in.

## Test Steps
1. Open Settings.
2. Review available configuration sections.

## Expected Result
Settings load without exposing payment secrets or encrypted values.

## Evidence To Capture
Settings screenshot with secrets redacted.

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
