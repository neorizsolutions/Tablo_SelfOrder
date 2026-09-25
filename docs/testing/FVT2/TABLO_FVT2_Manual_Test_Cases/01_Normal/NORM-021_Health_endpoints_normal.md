# TABLO Manual Frontend QA Test Case

## Test Case
- **ID:** NORM-021
- **Scenario:** Normal
- **Area:** HEALTH
- **Title:** Health endpoints normal

## Objective
Verify normal health responses.

## TABLO Context
Derived from the current TABLO project context and the verified SA-9, SA-10, and FVT-1 architecture/results. Execute this case against the current running application one-by-one.

## Preconditions
Backend running.

## Test Steps
1. Open /health/live.
2. Open /health/ready.

## Expected Result
Both return the expected healthy response when dependencies are available and expose no secrets.

## Evidence To Capture
Response screenshots/status evidence.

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
