# TABLO Manual Frontend QA Test Case

## Test Case
- **ID:** POS-005
- **Scenario:** Positive
- **Area:** CHECKOUT
- **Title:** Exact-stock reservation succeeds

## Objective
Verify boundary success when requested quantity equals available stock.

## TABLO Context
Derived from the current TABLO project context and the verified SA-9, SA-10, and FVT-1 architecture/results. Execute this case against the current running application one-by-one.

## Preconditions
Item available stock exactly equals requested quantity.

## Test Steps
1. Add exactly the available quantity.
2. Proceed to checkout/reservation.

## Expected Result
Reservation succeeds and remaining available quantity becomes zero.

## Evidence To Capture
Stock/cart/reservation evidence.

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
