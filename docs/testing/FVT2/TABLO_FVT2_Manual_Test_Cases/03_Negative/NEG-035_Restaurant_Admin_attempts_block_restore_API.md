# TABLO Manual Frontend QA Test Case

## Test Case
- **ID:** NEG-035
- **Scenario:** Negative
- **Area:** PLATFORM
- **Title:** Restaurant Admin attempts block/restore API

## Objective
Verify platform authorization.

## TABLO Context
Derived from the current TABLO project context and the verified SA-9, SA-10, and FVT-1 architecture/results. Execute this case against the current running application one-by-one.

## Preconditions
Restaurant Admin logged in.

## Test Steps
1. Call block endpoint directly.
2. Call restore endpoint directly.

## Expected Result
Both operations are denied.

## Evidence To Capture
HTTP status evidence.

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
