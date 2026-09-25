# TABLO Manual Frontend QA Test Case

## Test Case
- **ID:** NORM-012
- **Scenario:** Normal
- **Area:** SCANNER
- **Title:** Scan paid customer order

## Objective
Verify normal restaurant counter lookup.

## TABLO Context
Derived from the current TABLO project context and the verified SA-9, SA-10, and FVT-1 architecture/results. Execute this case against the current running application one-by-one.

## Preconditions
Restaurant Admin logged in; a valid paid order QR exists for the same restaurant.

## Test Steps
1. Open Scanner.
2. Scan/use the valid customer order QR.
3. Open the returned order details.

## Expected Result
Correct paid order is returned for the authorized restaurant.

## Evidence To Capture
Screenshot of scanner result.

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
