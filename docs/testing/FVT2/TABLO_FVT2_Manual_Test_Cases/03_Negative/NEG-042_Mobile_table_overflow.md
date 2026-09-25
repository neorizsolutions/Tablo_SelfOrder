# TABLO Manual Frontend QA Test Case

## Test Case
- **ID:** NEG-042
- **Scenario:** Negative
- **Area:** RESPONSIVE
- **Title:** Mobile table overflow

## Objective
Verify responsive failure resistance.

## TABLO Context
Derived from the current TABLO project context and the verified SA-9, SA-10, and FVT-1 architecture/results. Execute this case against the current running application one-by-one.

## Preconditions
Viewport ~390px.

## Test Steps
1. Open platform orders/audit logs.
2. Use filters and pagination.

## Expected Result
No critical controls become unreachable or unusable; note any actual overflow.

## Evidence To Capture
Mobile screenshots.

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
