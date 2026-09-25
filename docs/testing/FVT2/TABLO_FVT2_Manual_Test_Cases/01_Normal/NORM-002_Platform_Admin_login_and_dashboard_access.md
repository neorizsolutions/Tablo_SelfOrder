# TABLO Manual Frontend QA Test Case

## Test Case
- **ID:** NORM-002
- **Scenario:** Normal
- **Area:** AUTH
- **Title:** Platform Admin login and dashboard access

## Objective
Verify a valid Platform Admin can access platform administration.

## TABLO Context
Derived from the current TABLO project context and the verified SA-9, SA-10, and FVT-1 architecture/results. Execute this case against the current running application one-by-one.

## Preconditions
Valid Platform Admin credentials.

## Test Steps
1. Open login.
2. Enter valid Platform Admin credentials.
3. Submit.
4. Open the platform dashboard.

## Expected Result
Platform dashboard loads and shows platform-level navigation: Dashboard, Restaurants, Orders, Audit Logs.

## Evidence To Capture
Screenshot of platform sidebar and dashboard.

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
