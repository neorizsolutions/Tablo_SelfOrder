# TABLO Manual Frontend QA Test Case

## Test Case
- **ID:** NEG-014
- **Scenario:** Negative
- **Area:** CHECKOUT
- **Title:** Negative quantity manipulation

## Objective
Verify backend rejects negative quantity.

## TABLO Context
Derived from the current TABLO project context and the verified SA-9, SA-10, and FVT-1 architecture/results. Execute this case against the current running application one-by-one.

## Preconditions
API test tooling.

## Test Steps
1. Submit order/reservation payload with negative quantity.

## Expected Result
Validation rejects request; database remains unchanged.

## Evidence To Capture
HTTP response.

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
