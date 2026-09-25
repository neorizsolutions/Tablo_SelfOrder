# TABLO Manual Frontend QA Test Case

## Test Case
- **ID:** NEG-024
- **Scenario:** Negative
- **Area:** ORDER
- **Title:** Duplicate order submission

## Objective
Verify idempotency/deduplication where implemented.

## TABLO Context
Derived from the current TABLO project context and the verified SA-9, SA-10, and FVT-1 architecture/results. Execute this case against the current running application one-by-one.

## Preconditions
Checkout request with idempotency token if supported.

## Test Steps
1. Submit identical request twice rapidly.

## Expected Result
No unintended duplicate order/payment/reservation is created.

## Evidence To Capture
Order list/database evidence.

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
