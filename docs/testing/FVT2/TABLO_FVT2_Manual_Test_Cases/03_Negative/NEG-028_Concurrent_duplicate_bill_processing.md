# TABLO Manual Frontend QA Test Case

## Test Case
- **ID:** NEG-028
- **Scenario:** Negative
- **Area:** BILL
- **Title:** Concurrent duplicate bill processing

## Objective
Verify race-condition protection.

## TABLO Context
Derived from the current TABLO project context and the verified SA-9, SA-10, and FVT-1 architecture/results. Execute this case against the current running application one-by-one.

## Preconditions
Paid unprocessed order; concurrent request tooling.

## Test Steps
1. Send multiple simultaneous process-bill requests.

## Expected Result
Only one succeeds; others conflict; final state indicates one processing.

## Evidence To Capture
Concurrent test output.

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
