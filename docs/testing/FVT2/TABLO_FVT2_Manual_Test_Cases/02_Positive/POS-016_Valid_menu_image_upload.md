# TABLO Manual Frontend QA Test Case

## Test Case
- **ID:** POS-016
- **Scenario:** Positive
- **Area:** S3
- **Title:** Valid menu image upload

## Objective
Verify supported image upload.

## TABLO Context
Derived from the current TABLO project context and the verified SA-9, SA-10, and FVT-1 architecture/results. Execute this case against the current running application one-by-one.

## Preconditions
Restaurant Admin; valid JPG/PNG/WebP under configured limit.

## Test Steps
1. Open item image management.
2. Upload valid image.
3. Save/refresh item.

## Expected Result
Image uploads successfully and displays through configured storage path/presigned URL.

## Evidence To Capture
Upload/result screenshot.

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
