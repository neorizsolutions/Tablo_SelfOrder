# TABLO Manual Frontend QA Test Case

## Test Case
- **ID:** NEG-017
- **Scenario:** Negative
- **Area:** PAYMENT
- **Title:** Invalid Razorpay signature

## Objective
Verify signature rejection.

## TABLO Context
Derived from the current TABLO project context and the verified SA-9, SA-10, and FVT-1 architecture/results. Execute this case against the current running application one-by-one.

## Preconditions
Payment/webhook test fixture.

## Test Steps
1. Submit payload with invalid signature.

## Expected Result
Backend rejects it; no PAID transition occurs.

## Evidence To Capture
Test output.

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
