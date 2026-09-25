# TABLO Manual Frontend QA Test Case

## Test Case
- **ID:** NEG-023
- **Scenario:** Negative
- **Area:** ORDER
- **Title:** Client manipulates restaurant ID

## Objective
Verify tenant binding.

## TABLO Context
Derived from the current TABLO project context and the verified SA-9, SA-10, and FVT-1 architecture/results. Execute this case against the current running application one-by-one.

## Preconditions
Authenticated restaurant user.

## Test Steps
1. Change RestaurantId in request body/query.
2. Submit.

## Expected Result
Backend rejects or ignores unauthorized restaurant context.

## Evidence To Capture
HTTP response.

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
