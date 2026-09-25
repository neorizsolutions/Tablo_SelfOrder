# TABLO Manual Frontend QA Test Case

## Test Case
- **ID:** NORM-019
- **Scenario:** Normal
- **Area:** AUDIT
- **Title:** Audit log normal browsing

## Objective
Verify normal audit-log access.

## TABLO Context
Derived from the current TABLO project context and the verified SA-9, SA-10, and FVT-1 architecture/results. Execute this case against the current running application one-by-one.

## Preconditions
Platform Admin logged in; audit records exist.

## Test Steps
1. Open Audit Logs.
2. Browse records.
3. Apply a normal action filter.
4. Move between pages.

## Expected Result
Audit records, pagination, and filters work normally.

## Evidence To Capture
Audit screenshot.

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
