# TABLO Manual Frontend QA Test Case

## Test Case
- **ID:** POS-014
- **Scenario:** Positive
- **Area:** PLATFORM
- **Title:** Block action creates audit entry

## Objective
Verify successful administrative audit.

## TABLO Context
Derived from the current TABLO project context and the verified SA-9, SA-10, and FVT-1 architecture/results. Execute this case against the current running application one-by-one.

## Preconditions
Platform Admin; active restaurant.

## Test Steps
1. Block restaurant.
2. Open Audit Logs.
3. Filter by block action/restaurant.

## Expected Result
Corresponding audit entry exists with correct actor/action/time.

## Evidence To Capture
Audit screenshot.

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
