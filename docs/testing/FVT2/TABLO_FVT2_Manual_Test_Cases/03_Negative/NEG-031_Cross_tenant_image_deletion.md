# TABLO Manual Frontend QA Test Case

## Test Case
- **ID:** NEG-031
- **Scenario:** Negative
- **Area:** S3
- **Title:** Cross-tenant image deletion

## Objective
Verify storage tenant boundary.

## TABLO Context
Derived from the current TABLO project context and the verified SA-9, SA-10, and FVT-1 architecture/results. Execute this case against the current running application one-by-one.

## Preconditions
Image belonging to Restaurant B; authenticated as A.

## Test Steps
1. Attempt to delete B image by changing item/resource ID.

## Expected Result
Deletion denied; B image remains available.

## Evidence To Capture
Response/storage evidence.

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
