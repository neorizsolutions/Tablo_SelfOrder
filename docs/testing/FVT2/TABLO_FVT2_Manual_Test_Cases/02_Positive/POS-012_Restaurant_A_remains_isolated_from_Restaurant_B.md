# TABLO Manual Frontend QA Test Case

## Test Case
- **ID:** POS-012
- **Scenario:** Positive
- **Area:** SECURITY
- **Title:** Restaurant A remains isolated from Restaurant B

## Objective
Verify positive tenant security boundary.

## TABLO Context
Derived from the current TABLO project context and the verified SA-9, SA-10, and FVT-1 architecture/results. Execute this case against the current running application one-by-one.

## Preconditions
Two restaurants and users exist.

## Test Steps
1. Login as A.
2. Perform intended A operations.
3. Repeat intended B operations as B.
4. Compare visible data.

## Expected Result
Each tenant sees only its own operational data.

## Evidence To Capture
Screenshots of both sessions.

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
