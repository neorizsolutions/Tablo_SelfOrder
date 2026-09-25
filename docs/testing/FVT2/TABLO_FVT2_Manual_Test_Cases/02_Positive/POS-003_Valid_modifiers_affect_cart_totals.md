# TABLO Manual Frontend QA Test Case

## Test Case
- **ID:** POS-003
- **Scenario:** Positive
- **Area:** MENU
- **Title:** Valid modifiers affect cart totals

## Objective
Verify modifier pricing is calculated correctly.

## TABLO Context
Derived from the current TABLO project context and the verified SA-9, SA-10, and FVT-1 architecture/results. Execute this case against the current running application one-by-one.

## Preconditions
Menu item with priced modifier.

## Test Steps
1. Open item.
2. Select modifier.
3. Add to cart.
4. Review subtotal/total.

## Expected Result
Modifier selection changes total according to backend-authoritative pricing.

## Evidence To Capture
Item/cart screenshots.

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
