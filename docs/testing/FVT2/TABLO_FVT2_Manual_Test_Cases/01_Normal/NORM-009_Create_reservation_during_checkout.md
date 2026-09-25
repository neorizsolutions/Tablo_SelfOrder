# TABLO Manual Frontend QA Test Case

## Test Case
- **ID:** NORM-009
- **Scenario:** Normal
- **Area:** CHECKOUT
- **Title:** Create reservation during checkout

## Objective
Verify normal inventory reservation.

## TABLO Context
Derived from the current TABLO project context and the verified SA-9, SA-10, and FVT-1 architecture/results. Execute this case against the current running application one-by-one.

## Preconditions
Stock-tracked item has enough available inventory.

## Test Steps
1. Add the item.
2. Proceed through checkout.
3. Observe reservation/countdown if displayed.

## Expected Result
Reservation is created; available stock reflects the reservation; expiry countdown is shown where applicable.

## Evidence To Capture
Screenshot of reservation/countdown.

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
