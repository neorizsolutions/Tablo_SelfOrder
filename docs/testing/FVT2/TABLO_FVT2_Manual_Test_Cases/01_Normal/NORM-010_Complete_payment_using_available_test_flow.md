# TABLO Manual Frontend QA Test Case

## Test Case
- **ID:** NORM-010
- **Scenario:** Normal
- **Area:** PAYMENT
- **Title:** Complete payment using available test flow

## Objective
Verify normal payment journey using configured Razorpay test/safe abstraction.

## TABLO Context
Derived from the current TABLO project context and the verified SA-9, SA-10, and FVT-1 architecture/results. Execute this case against the current running application one-by-one.

## Preconditions
Checkout ready; valid test payment configuration or the project's safe payment test flow is available.

## Test Steps
1. Proceed from checkout to payment.
2. Complete the supported test payment flow.
3. Return to TABLO after verification.

## Expected Result
Payment is accepted only after backend verification; order becomes PAID only through the backend flow.

## Evidence To Capture
Payment/order confirmation screenshot and test result.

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
