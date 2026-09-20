# TABLO Manual Frontend QA Test Case

## Test Case
- **ID:** POS-001
- **Scenario:** Positive
- **Area:** AUTH
- **Title:** Valid Platform Admin authorization

## Objective
Verify privileged platform access is granted correctly.

## TABLO Context
Derived from the current TABLO project context and the verified SA-9, SA-10, and FVT-1 architecture/results. Execute this case against the current running application one-by-one.

## Preconditions
Valid Platform Admin.

## Test Steps
1. Login.
2. Open /platform/dashboard.
3. Open Restaurants, Orders, and Audit Logs.

## Expected Result
All intended Platform Admin routes load successfully.

## Evidence To Capture
Route screenshots.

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
