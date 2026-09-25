# TABLO Manual Frontend QA Test Case

## Test Case
- **ID:** POS-017
- **Scenario:** Positive
- **Area:** S3
- **Title:** Replace existing image

## Objective
Verify normal image replacement.

## TABLO Context
Derived from the current TABLO project context and the verified SA-9, SA-10, and FVT-1 architecture/results. Execute this case against the current running application one-by-one.

## Preconditions
Item already has image.

## Test Steps
1. Upload a second valid image.
2. Refresh public/menu view.

## Expected Result
New image is displayed; old object is handled according to storage lifecycle.

## Evidence To Capture
Before/after image evidence.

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
