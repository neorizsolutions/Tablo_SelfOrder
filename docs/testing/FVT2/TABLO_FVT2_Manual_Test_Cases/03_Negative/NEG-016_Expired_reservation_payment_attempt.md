# TABLO Manual Frontend QA Test Case

## Test Case
- **ID:** NEG-016
- **Scenario:** Negative
- **Area:** CHECKOUT
- **Title:** Expired reservation payment attempt

## Objective
Verify expired reservation cannot become paid.

## TABLO Context
Derived from the current TABLO project context and the verified SA-9, SA-10, and FVT-1 architecture/results. Execute this case against the current running application one-by-one.

## Preconditions
Reservation is expired.

## Test Steps
1. Attempt payment verification for expired reservation.

## Expected Result
Payment/order transition is rejected; order does not become falsely paid.

## Evidence To Capture
Response/order evidence.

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
