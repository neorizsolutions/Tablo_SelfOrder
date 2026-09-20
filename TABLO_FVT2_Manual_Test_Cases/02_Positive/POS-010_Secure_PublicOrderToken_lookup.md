# TABLO Manual Frontend QA Test Case

## Test Case
- **ID:** POS-010
- **Scenario:** Positive
- **Area:** ORDER
- **Title:** Secure PublicOrderToken lookup

## Objective
Verify valid customer token returns the intended paid order.

## TABLO Context
Derived from the current TABLO project context and the verified SA-9, SA-10, and FVT-1 architecture/results. Execute this case against the current running application one-by-one.

## Preconditions
Valid paid order QR/token.

## Test Steps
1. Use Scanner with the valid token.
2. Review returned order.

## Expected Result
Only the intended paid order is returned.

## Evidence To Capture
Scanner screenshot.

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
