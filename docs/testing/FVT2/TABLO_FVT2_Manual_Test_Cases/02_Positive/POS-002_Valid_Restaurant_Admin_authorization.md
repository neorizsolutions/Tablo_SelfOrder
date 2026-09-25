# TABLO Manual Frontend QA Test Case

## Test Case
- **ID:** POS-002
- **Scenario:** Positive
- **Area:** AUTH
- **Title:** Valid Restaurant Admin authorization

## Objective
Verify tenant admin access is granted correctly.

## TABLO Context
Derived from the current TABLO project context and the verified SA-9, SA-10, and FVT-1 architecture/results. Execute this case against the current running application one-by-one.

## Preconditions
Valid Restaurant Admin for Restaurant A.

## Test Steps
1. Login.
2. Open dashboard, menu, stock, scanner, reports, settings.

## Expected Result
All intended Restaurant Admin modules load and are scoped to Restaurant A.

## Evidence To Capture
Module screenshots.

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
