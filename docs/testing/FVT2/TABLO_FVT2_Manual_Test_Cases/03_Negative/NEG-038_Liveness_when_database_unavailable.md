# TABLO Manual Frontend QA Test Case

## Test Case
- **ID:** NEG-038
- **Scenario:** Negative
- **Area:** HEALTH
- **Title:** Liveness when database unavailable

## Objective
Verify liveness independence.

## TABLO Context
Derived from the current TABLO project context and the verified SA-9, SA-10, and FVT-1 architecture/results. Execute this case against the current running application one-by-one.

## Preconditions
Controlled test environment; DB unavailable.

## Test Steps
1. Call /health/live.

## Expected Result
Liveness remains healthy according to the intended design and does not require DB.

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
