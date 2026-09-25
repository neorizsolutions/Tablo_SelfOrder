# TABLO Manual Frontend QA Test Case

## Test Case
- **ID:** NEG-027
- **Scenario:** Negative
- **Area:** BILL
- **Title:** Process same bill twice

## Objective
Verify duplicate processing rejection.

## TABLO Context
Derived from the current TABLO project context and the verified SA-9, SA-10, and FVT-1 architecture/results. Execute this case against the current running application one-by-one.

## Preconditions
Paid order already processed.

## Test Steps
1. Attempt Process Bill again.

## Expected Result
HTTP 409 Conflict or equivalent safe conflict response; no second processing.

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
