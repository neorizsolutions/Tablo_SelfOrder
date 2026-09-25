# TABLO Manual Frontend QA Test Case

## Test Case
- **ID:** POS-008
- **Scenario:** Positive
- **Area:** PAYMENT
- **Title:** Valid webhook updates order once

## Objective
Verify valid webhook behavior.

## TABLO Context
Derived from the current TABLO project context and the verified SA-9, SA-10, and FVT-1 architecture/results. Execute this case against the current running application one-by-one.

## Preconditions
Webhook test fixture/tool available.

## Test Steps
1. Submit valid webhook through the supported test mechanism.
2. Repeat only if duplicate behavior is part of the case.

## Expected Result
Valid event is accepted; order state transitions correctly; repeated identical event does not duplicate the state change.

## Evidence To Capture
Webhook test output.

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
