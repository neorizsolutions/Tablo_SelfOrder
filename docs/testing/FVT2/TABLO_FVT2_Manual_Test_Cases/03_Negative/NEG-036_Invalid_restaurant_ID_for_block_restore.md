# TABLO Manual Frontend QA Test Case

## Test Case
- **ID:** NEG-036
- **Scenario:** Negative
- **Area:** PLATFORM
- **Title:** Invalid restaurant ID for block/restore

## Objective
Verify safe platform validation.

## TABLO Context
Derived from the current TABLO project context and the verified SA-9, SA-10, and FVT-1 architecture/results. Execute this case against the current running application one-by-one.

## Preconditions
Platform Admin.

## Test Steps
1. Attempt block/restore with invalid/nonexistent ID.

## Expected Result
Safe not-found/validation response; no unrelated restaurant changes.

## Evidence To Capture
API response.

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
