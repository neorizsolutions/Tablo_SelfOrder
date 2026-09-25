# TABLO Manual Frontend QA Test Case

## Test Case
- **ID:** NEG-009
- **Scenario:** Negative
- **Area:** MENU
- **Title:** Blocked restaurant public menu

## Objective
Verify blocked public ordering.

## TABLO Context
Derived from the current TABLO project context and the verified SA-9, SA-10, and FVT-1 architecture/results. Execute this case against the current running application one-by-one.

## Preconditions
Restaurant AccessStatus=Blocked.

## Test Steps
1. Open the existing restaurant QR/menu URL.
2. Try to browse/order.

## Expected Result
Safe 'Ordering Currently Unavailable' state; menu/order creation is unavailable; internal block details are hidden.

## Evidence To Capture
Screenshot.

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
