# TABLO Manual Frontend QA Test Case

## Test Case
- **ID:** NEG-032
- **Scenario:** Negative
- **Area:** S3
- **Title:** Invalid image content disguised by extension

## Objective
Verify upload validation beyond filename where implementation supports it.

## TABLO Context
Derived from the current TABLO project context and the verified SA-9, SA-10, and FVT-1 architecture/results. Execute this case against the current running application one-by-one.

## Preconditions
Test file with mismatched content.

## Test Steps
1. Upload a non-image file renamed to .jpg/.png.

## Expected Result
Upload is rejected if content validation is implemented; otherwise record the exact observed limitation without inventing a failure.

## Evidence To Capture
Upload response.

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
