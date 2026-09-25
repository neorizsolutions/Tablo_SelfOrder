# TABLO Manual Frontend QA Test Case

## Test Case
- **ID:** NORM-020
- **Scenario:** Normal
- **Area:** ACCESS
- **Title:** Block and restore normal lifecycle

## Objective
Verify standard block/restore flow.

## TABLO Context
Derived from the current TABLO project context and the verified SA-9, SA-10, and FVT-1 architecture/results. Execute this case against the current running application one-by-one.

## Preconditions
Platform Admin logged in; target restaurant is Active/AccessStatus=Active.

## Test Steps
1. Record the restaurant QR token.
2. Block the restaurant.
3. Confirm blocked state.
4. Restore the restaurant.
5. Open the original QR again.

## Expected Result
Block succeeds; QR token remains unchanged; restore succeeds; same QR returns to normal menu.

## Evidence To Capture
Before/blocked/restored screenshots and token comparison.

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
