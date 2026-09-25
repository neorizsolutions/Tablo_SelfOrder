# TABLO Manual Frontend QA Test Case

## Test Case
- **ID:** POS-015
- **Scenario:** Positive
- **Area:** PLATFORM
- **Title:** Restore action creates audit entry

## Objective
Verify successful restore audit.

## TABLO Context
Derived from the current TABLO project context and the verified SA-9, SA-10, and FVT-1 architecture/results. Execute this case against the current running application one-by-one.

## Preconditions
Restaurant currently blocked.

## Test Steps
1. Restore restaurant.
2. Open Audit Logs.
3. Filter by restore action/restaurant.

## Expected Result
Corresponding restore audit entry exists.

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
