# TABLO Manual Frontend QA Test Case

## Test Case
- **ID:** NEG-010
- **Scenario:** Negative
- **Area:** MENU
- **Title:** Unavailable item added from stale UI

## Objective
Verify backend availability enforcement.

## TABLO Context
Derived from the current TABLO project context and the verified SA-9, SA-10, and FVT-1 architecture/results. Execute this case against the current running application one-by-one.

## Preconditions
Item becomes unavailable after menu was loaded.

## Test Steps
1. Open item while available.
2. Make item unavailable/reserve stock from another session.
3. Attempt Add to Cart from stale session.

## Expected Result
Backend/UI prevents invalid addition or rejects safely; no oversell.

## Evidence To Capture
Two-session screenshots and response.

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
