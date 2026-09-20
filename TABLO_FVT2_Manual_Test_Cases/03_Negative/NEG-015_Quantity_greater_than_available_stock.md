# TABLO Manual Frontend QA Test Case

## Test Case
- **ID:** NEG-015
- **Scenario:** Negative
- **Area:** CHECKOUT
- **Title:** Quantity greater than available stock

## Objective
Verify oversell prevention.

## TABLO Context
Derived from the current TABLO project context and the verified SA-9, SA-10, and FVT-1 architecture/results. Execute this case against the current running application one-by-one.

## Preconditions
Known stock lower than requested quantity.

## Test Steps
1. Attempt to reserve more than available stock.

## Expected Result
Reservation fails safely; stock never becomes negative.

## Evidence To Capture
Response and stock evidence.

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
