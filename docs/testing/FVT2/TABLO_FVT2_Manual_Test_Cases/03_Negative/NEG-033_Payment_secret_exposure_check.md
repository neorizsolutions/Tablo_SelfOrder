# TABLO Manual Frontend QA Test Case

## Test Case
- **ID:** NEG-033
- **Scenario:** Negative
- **Area:** SETTINGS
- **Title:** Payment secret exposure check

## Objective
Verify settings response does not reveal secrets.

## TABLO Context
Derived from the current TABLO project context and the verified SA-9, SA-10, and FVT-1 architecture/results. Execute this case against the current running application one-by-one.

## Preconditions
Restaurant Admin; payment configuration exists.

## Test Steps
1. Open Settings and inspect visible fields.
2. Inspect API response in browser network tools.

## Expected Result
Secret/API secret/ciphertext/key material is not exposed to frontend.

## Evidence To Capture
Redacted network evidence.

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
