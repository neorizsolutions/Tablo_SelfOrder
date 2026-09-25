# TABLO Manual Frontend QA Test Case

## Test Case
- **ID:** NEG-026
- **Scenario:** Negative
- **Area:** SCANNER
- **Title:** Unpaid order scanned

## Objective
Verify scanner only processes eligible paid orders.

## TABLO Context
Derived from the current TABLO project context and the verified SA-9, SA-10, and FVT-1 architecture/results. Execute this case against the current running application one-by-one.

## Preconditions
Unpaid order exists in test environment.

## Test Steps
1. Scan unpaid order token.

## Expected Result
Order is not eligible for bill processing; no bill is processed.

## Evidence To Capture
Scanner response.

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
