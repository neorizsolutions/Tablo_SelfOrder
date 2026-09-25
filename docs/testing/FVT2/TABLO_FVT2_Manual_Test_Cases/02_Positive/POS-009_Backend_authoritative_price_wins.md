# TABLO Manual Frontend QA Test Case

## Test Case
- **ID:** POS-009
- **Scenario:** Positive
- **Area:** ORDER
- **Title:** Backend authoritative price wins

## Objective
Verify normal customer flow uses server price.

## TABLO Context
Derived from the current TABLO project context and the verified SA-9, SA-10, and FVT-1 architecture/results. Execute this case against the current running application one-by-one.

## Preconditions
Item has known backend price.

## Test Steps
1. Open item and note displayed price.
2. Proceed to checkout without manipulating request.
3. Complete supported payment flow.

## Expected Result
Final order amount matches backend authoritative price.

## Evidence To Capture
Order/payment evidence.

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
