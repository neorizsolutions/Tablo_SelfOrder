# TABLO Manual Frontend QA Test Case

## Test Case
- **ID:** NORM-003
- **Scenario:** Normal
- **Area:** AUTH
- **Title:** Logout and protected-route recheck

## Objective
Verify logout ends the authenticated session.

## TABLO Context
Derived from the current TABLO project context and the verified SA-9, SA-10, and FVT-1 architecture/results. Execute this case against the current running application one-by-one.

## Preconditions
Logged-in Restaurant Admin.

## Test Steps
1. Click Logout.
2. After logout, directly navigate to a protected Restaurant Admin URL.
3. Refresh the page.

## Expected Result
User is logged out and protected content is not accessible without authentication.

## Evidence To Capture
Screenshot of login/redirect result.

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
