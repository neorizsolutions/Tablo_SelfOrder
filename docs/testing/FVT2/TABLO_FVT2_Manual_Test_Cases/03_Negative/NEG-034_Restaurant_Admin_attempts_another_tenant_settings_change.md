# TABLO Manual Frontend QA Test Case

## Test Case
- **ID:** NEG-034
- **Scenario:** Negative
- **Area:** SETTINGS
- **Title:** Restaurant Admin attempts another tenant settings change

## Objective
Verify settings isolation.

## TABLO Context
Derived from the current TABLO project context and the verified SA-9, SA-10, and FVT-1 architecture/results. Execute this case against the current running application one-by-one.

## Preconditions
Two restaurants; authenticated as A.

## Test Steps
1. Manipulate target restaurant ID and submit settings update.

## Expected Result
Update is rejected; B settings remain unchanged.

## Evidence To Capture
Response/database evidence.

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
