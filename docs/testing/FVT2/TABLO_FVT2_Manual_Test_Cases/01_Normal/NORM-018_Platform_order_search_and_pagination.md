# TABLO Manual Frontend QA Test Case

## Test Case
- **ID:** NORM-018
- **Scenario:** Normal
- **Area:** PLATFORM
- **Title:** Platform order search and pagination

## Objective
Verify normal server-side platform order browsing.

## TABLO Context
Derived from the current TABLO project context and the verified SA-9, SA-10, and FVT-1 architecture/results. Execute this case against the current running application one-by-one.

## Preconditions
Platform Admin logged in; enough orders exist for multiple pages.

## Test Steps
1. Open Platform Orders.
2. Enter a normal search term.
3. Apply a normal filter.
4. Move to the next page.

## Expected Result
Results update correctly; pagination works and results remain tenant-identified.

## Evidence To Capture
Search/filter/pagination screenshots.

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
