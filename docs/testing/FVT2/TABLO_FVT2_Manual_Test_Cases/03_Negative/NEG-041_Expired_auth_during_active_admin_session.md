# TABLO Manual Frontend QA Test Case

## Test Case
- **ID:** NEG-041
- **Scenario:** Negative
- **Area:** ERROR
- **Title:** Expired auth during active admin session

## Objective
Verify interceptor/session recovery.

## TABLO Context
Derived from the current TABLO project context and the verified SA-9, SA-10, and FVT-1 architecture/results. Execute this case against the current running application one-by-one.

## Preconditions
Logged-in admin; test token can expire.

## Test Steps
1. Expire/invalidate session.
2. Perform an API action.

## Expected Result
Frontend handles 401 safely and routes through normal authentication flow.

## Evidence To Capture
Screen recording/screenshot.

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
