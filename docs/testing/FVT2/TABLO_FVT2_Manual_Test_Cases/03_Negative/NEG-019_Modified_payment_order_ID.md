# TABLO Manual Frontend QA Test Case

## Test Case
- **ID:** NEG-019
- **Scenario:** Negative
- **Area:** PAYMENT
- **Title:** Modified payment order ID

## Objective
Verify order/payment binding.

## TABLO Context
Derived from the current TABLO project context and the verified SA-9, SA-10, and FVT-1 architecture/results. Execute this case against the current running application one-by-one.

## Preconditions
Valid payment fixture.

## Test Steps
1. Replace order identifier with another order.
2. Submit verification.

## Expected Result
Verification fails; wrong order is not marked paid.

## Evidence To Capture
Response/database evidence.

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
