# TABLO Manual Frontend QA Test Case

## Test Case
- **ID:** NEG-022
- **Scenario:** Negative
- **Area:** ORDER
- **Title:** Client manipulates item price

## Objective
Verify server-authoritative pricing.

## TABLO Context
Derived from the current TABLO project context and the verified SA-9, SA-10, and FVT-1 architecture/results. Execute this case against the current running application one-by-one.

## Preconditions
Known item price.

## Test Steps
1. Modify client/request to send a lower price.
2. Submit checkout/order request.

## Expected Result
Backend ignores/rejects manipulated price and does not create an underpriced order.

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
