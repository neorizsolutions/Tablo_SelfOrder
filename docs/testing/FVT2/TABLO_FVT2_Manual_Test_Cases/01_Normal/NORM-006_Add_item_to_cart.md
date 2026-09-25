# TABLO Manual Frontend QA Test Case

## Test Case
- **ID:** NORM-006
- **Scenario:** Normal
- **Area:** MENU
- **Title:** Add item to cart

## Objective
Verify normal cart addition.

## TABLO Context
Derived from the current TABLO project context and the verified SA-9, SA-10, and FVT-1 architecture/results. Execute this case against the current running application one-by-one.

## Preconditions
Public menu contains an available item with stock.

## Test Steps
1. Open an available item.
2. Set quantity to 1.
3. Add it to cart.
4. Open cart.

## Expected Result
Item appears once with correct quantity, price, and subtotal.

## Evidence To Capture
Cart screenshot.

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
