# TABLO Manual Frontend QA Test Case

## Test Case
- **ID:** NEG-008
- **Scenario:** Negative
- **Area:** MENU
- **Title:** Invalid restaurant QR token

## Objective
Verify invalid public QR handling.

## TABLO Context
Derived from the current TABLO project context and the verified SA-9, SA-10, and FVT-1 architecture/results. Execute this case against the current running application one-by-one.

## Preconditions
Public menu route available.

## Test Steps
1. Open /menu/{random-invalid-token}.

## Expected Result
Safe unavailable/not-found response; no internal error or stack trace.

## Evidence To Capture
Screenshot of the safe error/unavailable state.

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
