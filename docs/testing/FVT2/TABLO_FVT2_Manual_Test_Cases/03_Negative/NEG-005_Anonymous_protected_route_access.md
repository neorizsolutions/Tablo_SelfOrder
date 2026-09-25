# TABLO Manual Frontend QA Test Case

## Test Case
- **ID:** NEG-005
- **Scenario:** Negative
- **Area:** AUTH
- **Title:** Anonymous protected-route access

## Objective
Verify unauthenticated direct access.

## TABLO Context
Derived from the current TABLO project context and the verified SA-9, SA-10, and FVT-1 architecture/results. Execute this case against the current running application one-by-one.

## Preconditions
Logged out.

## Test Steps
1. Directly open Restaurant Admin protected URL.
2. Directly open Platform Admin protected URL.

## Expected Result
Access is denied or redirected to login; no protected data flashes.

## Evidence To Capture
Screenshots.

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
