# TABLO Manual Frontend QA Test Case

## Test Case
- **ID:** NORM-013
- **Scenario:** Normal
- **Area:** BILL
- **Title:** Process paid bill once

## Objective
Verify normal bill-processing flow.

## TABLO Context
Derived from the current TABLO project context and the verified SA-9, SA-10, and FVT-1 architecture/results. Execute this case against the current running application one-by-one.

## Preconditions
Valid paid order exists and BillProcessed=false.

## Test Steps
1. Open the paid order from Scanner.
2. Process the bill once.
3. Observe status/result.

## Expected Result
Bill is processed; BillProcessed becomes true; processing timestamp is recorded where exposed.

## Evidence To Capture
Before/after screenshots and result.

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
