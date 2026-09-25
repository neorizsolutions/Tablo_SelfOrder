# TABLO Manual Frontend QA Test Case

## Test Case
- **ID:** NEG-025
- **Scenario:** Negative
- **Area:** SCANNER
- **Title:** Unknown customer order token

## Objective
Verify scanner rejects unknown token.

## TABLO Context
Derived from the current TABLO project context and the verified SA-9, SA-10, and FVT-1 architecture/results. Execute this case against the current running application one-by-one.

## Preconditions
Restaurant Admin logged in.

## Test Steps
1. Scan/randomly enter invalid PublicOrderToken.

## Expected Result
Safe not-found/invalid result; no order data exposed.

## Evidence To Capture
Scanner screenshot.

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
