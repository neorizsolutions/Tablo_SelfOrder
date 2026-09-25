# TABLO Manual Frontend QA Test Case

## Test Case
- **ID:** POS-011
- **Scenario:** Positive
- **Area:** BILL
- **Title:** Concurrent bill processing allows one success

## Objective
Verify positive exactly-once boundary.

## TABLO Context
Derived from the current TABLO project context and the verified SA-9, SA-10, and FVT-1 architecture/results. Execute this case against the current running application one-by-one.

## Preconditions
Test environment with a paid unprocessed order and concurrent request tooling available.

## Test Steps
1. Submit two or more bill-processing requests as close together as possible.
2. Collect responses.

## Expected Result
Exactly one request succeeds; competing request(s) return conflict/safe failure; database state remains processed once.

## Evidence To Capture
API/test output and database evidence.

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
