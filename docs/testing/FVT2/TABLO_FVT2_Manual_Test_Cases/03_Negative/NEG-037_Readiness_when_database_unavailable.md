# TABLO Manual Frontend QA Test Case

## Test Case
- **ID:** NEG-037
- **Scenario:** Negative
- **Area:** HEALTH
- **Title:** Readiness when database unavailable

## Objective
Verify readiness failure behavior.

## TABLO Context
Derived from the current TABLO project context and the verified SA-9, SA-10, and FVT-1 architecture/results. Execute this case against the current running application one-by-one.

## Preconditions
Controlled test environment where DB can be safely unavailable.

## Test Steps
1. Stop/disconnect test DB.
2. Call /health/ready.

## Expected Result
Readiness reports unhealthy/503 without exposing connection secrets or stack traces.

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
