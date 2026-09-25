# TABLO Manual Frontend QA Test Case

## Test Case
- **ID:** NEG-004
- **Scenario:** Negative
- **Area:** AUTH
- **Title:** Restaurant Admin attempts Platform route

## Objective
Verify role boundary.

## TABLO Context
Derived from the current TABLO project context and the verified SA-9, SA-10, and FVT-1 architecture/results. Execute this case against the current running application one-by-one.

## Preconditions
Logged in as Restaurant Admin.

## Test Steps
1. Directly navigate to /platform/dashboard.
2. Try platform API route if test tooling permits.

## Expected Result
Access is denied; no platform data is rendered.

## Evidence To Capture
Status/network evidence.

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
