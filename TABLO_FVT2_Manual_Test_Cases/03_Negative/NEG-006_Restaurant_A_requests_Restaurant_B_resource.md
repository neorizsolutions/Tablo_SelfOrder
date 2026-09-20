# TABLO Manual Frontend QA Test Case

## Test Case
- **ID:** NEG-006
- **Scenario:** Negative
- **Area:** TENANT
- **Title:** Restaurant A requests Restaurant B resource

## Objective
Verify cross-tenant denial.

## TABLO Context
Derived from the current TABLO project context and the verified SA-9, SA-10, and FVT-1 architecture/results. Execute this case against the current running application one-by-one.

## Preconditions
Two restaurants; logged in as A.

## Test Steps
1. Change a resource ID/identifier in an API request from A to B.
2. Submit.

## Expected Result
Request is denied safely; B data is not returned.

## Evidence To Capture
HTTP response and UI evidence.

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
