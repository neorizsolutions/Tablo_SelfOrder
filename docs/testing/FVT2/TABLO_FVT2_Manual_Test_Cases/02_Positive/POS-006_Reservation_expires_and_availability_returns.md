# TABLO Manual Frontend QA Test Case

## Test Case
- **ID:** POS-006
- **Scenario:** Positive
- **Area:** CHECKOUT
- **Title:** Reservation expires and availability returns

## Objective
Verify positive expiry recovery.

## TABLO Context
Derived from the current TABLO project context and the verified SA-9, SA-10, and FVT-1 architecture/results. Execute this case against the current running application one-by-one.

## Preconditions
Reservation countdown available; use test environment where expiry can be observed.

## Test Steps
1. Create reservation.
2. Wait until reservation expires or use the project's supported test-time mechanism.
3. Refresh/reconcile menu.

## Expected Result
Expired reservation is released and availability returns appropriately.

## Evidence To Capture
Before/after stock evidence.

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
