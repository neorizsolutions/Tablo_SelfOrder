# TABLO Manual Frontend QA Test Case

## Test Case
- **ID:** NEG-018
- **Scenario:** Negative
- **Area:** PAYMENT
- **Title:** Modified payment amount

## Objective
Verify amount tampering protection.

## TABLO Context
Derived from the current TABLO project context and the verified SA-9, SA-10, and FVT-1 architecture/results. Execute this case against the current running application one-by-one.

## Preconditions
Test payment request/order.

## Test Steps
1. Change amount in the client/request before verification.
2. Submit.

## Expected Result
Backend detects mismatch and rejects payment verification.

## Evidence To Capture
Request/response evidence.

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
