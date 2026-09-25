# TABLO Manual Frontend QA Test Case

## Test Case
- **ID:** NEG-020
- **Scenario:** Negative
- **Area:** PAYMENT
- **Title:** Duplicate webhook/replay

## Objective
Verify idempotent webhook handling.

## TABLO Context
Derived from the current TABLO project context and the verified SA-9, SA-10, and FVT-1 architecture/results. Execute this case against the current running application one-by-one.

## Preconditions
Valid webhook fixture already processed.

## Test Steps
1. Submit the same webhook again.

## Expected Result
No duplicate state transition, order, or payment record is created.

## Evidence To Capture
Before/after state evidence.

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
