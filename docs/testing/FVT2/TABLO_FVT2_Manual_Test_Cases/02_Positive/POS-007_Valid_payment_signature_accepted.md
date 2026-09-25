# TABLO Manual Frontend QA Test Case

## Test Case
- **ID:** POS-007
- **Scenario:** Positive
- **Area:** PAYMENT
- **Title:** Valid payment signature accepted

## Objective
Verify valid Razorpay signature path.

## TABLO Context
Derived from the current TABLO project context and the verified SA-9, SA-10, and FVT-1 architecture/results. Execute this case against the current running application one-by-one.

## Preconditions
Configured safe payment test data.

## Test Steps
1. Execute the project's supported valid-signature test flow.
2. Verify order/payment result.

## Expected Result
Valid signature is accepted and payment transition proceeds.

## Evidence To Capture
Test output/log evidence without secrets.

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
