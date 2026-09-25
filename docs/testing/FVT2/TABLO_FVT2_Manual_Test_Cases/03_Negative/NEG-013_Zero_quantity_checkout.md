# TABLO Manual Frontend QA Test Case

## Test Case
- **ID:** NEG-013
- **Scenario:** Negative
- **Area:** CHECKOUT
- **Title:** Zero quantity checkout

## Objective
Verify invalid quantity.

## TABLO Context
Derived from the current TABLO project context and the verified SA-9, SA-10, and FVT-1 architecture/results. Execute this case against the current running application one-by-one.

## Preconditions
Cart/test request can be manipulated.

## Test Steps
1. Set quantity to zero through UI/API test mechanism.
2. Attempt checkout.

## Expected Result
Checkout/order creation is rejected; no reservation/payment is created.

## Evidence To Capture
Response and order-state evidence.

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
