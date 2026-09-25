# TABLO Manual Frontend QA Test Case

## Test Case
- **ID:** NEG-040
- **Scenario:** Negative
- **Area:** ERROR
- **Title:** Frontend API 500 handling

## Objective
Verify frontend failure state.

## TABLO Context
Derived from the current TABLO project context and the verified SA-9, SA-10, and FVT-1 architecture/results. Execute this case against the current running application one-by-one.

## Preconditions
Controlled API 500.

## Test Steps
1. Trigger request that returns 500.
2. Observe frontend.

## Expected Result
User sees safe error state; no infinite loading or raw exception is displayed.

## Evidence To Capture
Screenshot.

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
