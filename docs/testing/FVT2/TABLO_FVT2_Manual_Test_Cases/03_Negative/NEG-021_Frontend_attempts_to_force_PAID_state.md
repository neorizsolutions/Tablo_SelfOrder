# TABLO Manual Frontend QA Test Case

## Test Case
- **ID:** NEG-021
- **Scenario:** Negative
- **Area:** PAYMENT
- **Title:** Frontend attempts to force PAID state

## Objective
Verify server authority.

## TABLO Context
Derived from the current TABLO project context and the verified SA-9, SA-10, and FVT-1 architecture/results. Execute this case against the current running application one-by-one.

## Preconditions
Browser devtools/API test tooling.

## Test Steps
1. Modify client-side payment/order state or request payload to indicate success without valid verification.
2. Submit/refresh.

## Expected Result
Backend does not accept the manipulated state; order remains unverified/unpaid.

## Evidence To Capture
Network/state evidence.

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
