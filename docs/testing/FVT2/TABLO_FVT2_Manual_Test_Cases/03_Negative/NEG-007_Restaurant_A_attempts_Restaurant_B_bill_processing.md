# TABLO Manual Frontend QA Test Case

## Test Case
- **ID:** NEG-007
- **Scenario:** Negative
- **Area:** TENANT
- **Title:** Restaurant A attempts Restaurant B bill processing

## Objective
Verify cross-tenant bill protection.

## TABLO Context
Derived from the current TABLO project context and the verified SA-9, SA-10, and FVT-1 architecture/results. Execute this case against the current running application one-by-one.

## Preconditions
Paid B order; A authenticated.

## Test Steps
1. Use B order/token in A scanner/process flow.
2. Attempt bill processing.

## Expected Result
Lookup/processing is denied; B bill is not modified.

## Evidence To Capture
Response/database evidence.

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
