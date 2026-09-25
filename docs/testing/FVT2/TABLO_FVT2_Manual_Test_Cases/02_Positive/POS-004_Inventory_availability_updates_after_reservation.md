# TABLO Manual Frontend QA Test Case

## Test Case
- **ID:** POS-004
- **Scenario:** Positive
- **Area:** MENU
- **Title:** Inventory availability updates after reservation

## Objective
Verify UI reacts to inventory change.

## TABLO Context
Derived from the current TABLO project context and the verified SA-9, SA-10, and FVT-1 architecture/results. Execute this case against the current running application one-by-one.

## Preconditions
Stock-tracked item with limited stock; SignalR configured.

## Test Steps
1. Open public menu in one browser.
2. Reserve/order the same item from another supported session.
3. Observe the first menu.

## Expected Result
Availability updates/reconciles and prevents adding more than available stock.

## Evidence To Capture
Before/after availability screenshots.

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
