# TABLO Manual Frontend QA Test Case

## Test Case
- **ID:** POS-013
- **Scenario:** Positive
- **Area:** ACCESS
- **Title:** Restored restaurant resumes normal ordering

## Objective
Verify restoration fully re-enables intended flow.

## TABLO Context
Derived from the current TABLO project context and the verified SA-9, SA-10, and FVT-1 architecture/results. Execute this case against the current running application one-by-one.

## Preconditions
Restaurant was blocked and then restored.

## Test Steps
1. Open same QR.
2. Browse menu.
3. Add item.
4. Proceed through checkout.

## Expected Result
Normal ordering is available again without generating a new QR.

## Evidence To Capture
Restored menu/checkout evidence.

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
