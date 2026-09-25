# TABLO Manual Frontend QA Test Case

## Test Case
- **ID:** NEG-011
- **Scenario:** Negative
- **Area:** MENU
- **Title:** Unsupported image file upload

## Objective
Verify upload validation.

## TABLO Context
Derived from the current TABLO project context and the verified SA-9, SA-10, and FVT-1 architecture/results. Execute this case against the current running application one-by-one.

## Preconditions
Restaurant Admin.

## Test Steps
1. Attempt to upload an unsupported file type such as .exe/text renamed as image.

## Expected Result
Upload rejected; no object is created; safe validation error.

## Evidence To Capture
Validation screenshot.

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
