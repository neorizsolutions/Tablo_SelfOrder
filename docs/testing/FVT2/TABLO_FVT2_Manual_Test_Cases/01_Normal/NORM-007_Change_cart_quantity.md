# TABLO Manual Frontend QA Test Case

## Test Case
- **ID:** NORM-007
- **Scenario:** Normal
- **Area:** MENU
- **Title:** Change cart quantity

## Objective
Verify normal cart quantity controls.

## TABLO Context
Derived from the current TABLO project context and the verified SA-9, SA-10, and FVT-1 architecture/results. Execute this case against the current running application one-by-one.

## Preconditions
Cart contains an item with sufficient stock.

## Test Steps
1. Increase quantity once.
2. Decrease quantity once.
3. Observe totals after each action.

## Expected Result
Quantity and totals update correctly without duplicate items or incorrect arithmetic.

## Evidence To Capture
Before/after cart screenshots.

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
