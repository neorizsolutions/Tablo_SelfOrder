# TABLO Manual Frontend QA Test Case

## Test Case
- **ID:** NORM-004
- **Scenario:** Normal
- **Area:** MENU
- **Title:** Open restaurant menu through common QR

## Objective
Verify the normal customer entry point.

## TABLO Context
Derived from the current TABLO project context and the verified SA-9, SA-10, and FVT-1 architecture/results. Execute this case against the current running application one-by-one.

## Preconditions
Restaurant Active/Accessible and valid restaurant QrToken.

## Test Steps
1. Open /menu/{QrToken} using the restaurant QR/link.
2. Wait for the public menu to load.

## Expected Result
Correct restaurant name/logo/menu are displayed; no internal admin data is exposed.

## Evidence To Capture
Screenshot of public menu.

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
