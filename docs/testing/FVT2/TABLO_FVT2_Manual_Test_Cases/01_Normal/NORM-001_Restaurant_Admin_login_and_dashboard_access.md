# TABLO Manual Frontend QA Test Case

## Test Case
- **ID:** NORM-001
- **Scenario:** Normal
- **Area:** AUTH
- **Title:** Restaurant Admin login and dashboard access

## Objective
Verify a valid Restaurant Admin can log in and reach the correct dashboard.

## TABLO Context
Derived from the current TABLO project context and the verified SA-9, SA-10, and FVT-1 architecture/results. Execute this case against the current running application one-by-one.

## Preconditions
Seeded/valid Restaurant Admin credentials; restaurant is Active and AccessStatus=Active.

## Test Steps
1. Open the TABLO frontend login page.
2. Enter valid Restaurant Admin credentials.
3. Submit the login form.
4. Wait for navigation to complete.
5. Confirm the Restaurant Admin dashboard is displayed.

## Expected Result
Login succeeds once; the user is routed to the Restaurant Admin area; only that restaurant's operational data is visible.

## Evidence To Capture
Screenshot of dashboard and browser URL; note login/navigation result.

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
