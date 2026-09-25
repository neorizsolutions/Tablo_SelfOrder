# TABLO Manual Frontend QA Test Case

## Test Case
- **ID:** NEG-012
- **Scenario:** Negative
- **Area:** MENU
- **Title:** Oversized image upload

## Objective
Verify size limit.

## TABLO Context
Derived from the current TABLO project context and the verified SA-9, SA-10, and FVT-1 architecture/results. Execute this case against the current running application one-by-one.

## Preconditions
File larger than configured 5 MB limit.

## Test Steps
1. Attempt upload.

## Expected Result
Upload rejected with safe size validation.

## Evidence To Capture
Screenshot.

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
