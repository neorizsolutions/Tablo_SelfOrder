# TABLO Manual Frontend QA Test Case

## Test Case
- **ID:** NEG-003
- **Scenario:** Negative
- **Area:** AUTH
- **Title:** Expired authentication token

## Objective
Verify expired session is rejected.

## TABLO Context
Derived from the current TABLO project context and the verified SA-9, SA-10, and FVT-1 architecture/results. Execute this case against the current running application one-by-one.

## Preconditions
Use expired/test JWT or wait for supported expiration.

## Test Steps
1. Open protected route/API after expiration.
2. Refresh.

## Expected Result
User is redirected/re-authenticated safely; protected data is not exposed.

## Evidence To Capture
Screenshot/network evidence.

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
