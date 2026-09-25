# TABLO Manual Frontend QA Test Case

## Test Case
- **ID:** NEG-030
- **Scenario:** Negative
- **Area:** AUDIT
- **Title:** Restaurant Admin attempts audit-log access

## Objective
Verify platform-only audit access.

## TABLO Context
Derived from the current TABLO project context and the verified SA-9, SA-10, and FVT-1 architecture/results. Execute this case against the current running application one-by-one.

## Preconditions
Logged in as Restaurant Admin.

## Test Steps
1. Directly open platform audit route/API.

## Expected Result
Access denied; audit records are not exposed.

## Evidence To Capture
Screenshot/status.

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
