# Tablo QA handover and retest plan

The tester reports production readiness HTTP 200, Lightsail deployment 19, and 115 unit plus 80 integration tests passing. Automated coverage and source inspection support the release. Interactive production coverage is tracked below. Preserve Cafe Serenity data.

## Start here

1. Project owner approves Chai wala for testing or supplies a dedicated test restaurant.
2. Provision an owner, staff with order.create and order.view, staff without billing permission, and staff with reports.view. Share credentials securely. Provide test QR links and a second isolated restaurant for tenant checks.
3. Tester records the frontend deployment SHA, backend version, browser, role, and environment. Use staging for payment simulations, destructive tests, and date-boundary fixtures. Record and restore any temporary settings changed on the approved production test restaurant.

## Super Admin

| Module | Reported status | Next test and expected result |
| --- | --- | --- |
| Baseline and auth | Passed | Recheck homepage, direct login, readiness, and unauthenticated billing 401 on the next deployment. |
| Dashboard | Passed for current data | Record an approved test subscription payment in staging. Verify monthly collections update and configured annual fees remain a separate metric. |
| Restaurants and feature access | Directory passed. Staff refocus blocked. | Priority. Keep authorized staff signed in, toggle Counter Billing, and refocus their tab. Verify appearance and removal, direct-route enforcement, and denial for staff without order.create. Repeat with Online Ordering off. Test block, restore, and deletion against disposable staging data. |
| Needs Attention | Current issue displayed | Resolve a test setup issue and confirm it clears. Verify a Digital Menu-only restaurant is exempt from online payment setup. |
| Renewals | Page and links passed | Verify upcoming, due today, and overdue statuses using UTC fixtures. Check reminder recipient and date without sending, and verify billing opens with the correct restaurant selected. |
| Tablo Billing | Summary passed. Receipt inspected in source. | Record test payments by bank transfer, UPI, card, and cash. Reject a duplicate reference, verify renewal update, and save the A4 receipt as PDF. Check logo, amount, method, reference, and renewal date. |
| Business Reports | Page loaded | Reconcile monthly collection figures and CSV against known payment and signup records. Check an empty month. |
| Audit and Exception Logs | Audit rendered. Exception search unconfirmed. | Verify a known admin action appears, then inspect an existing exception and test correlation-ID search. |
| Support | Passed | Confirm Coming Soon on desktop and mobile after UI changes. Hidden Support Cases and Follow-ups are separate features. |

## Restaurant and customer

| Module | Reported status | Next test and expected result |
| --- | --- | --- |
| Sign-in and dashboard | Production blocked | Sign in as owner and staff, verify restaurant and permission-specific navigation, then compare dashboard totals and drill-downs with known data. |
| Menu Management and S3 | Existing objects loaded. Upload, edit, and expiry pending. | Priority. Upload a test item image, change the price, and reload staff and guest views. After the original URL expires, reopen the menu and confirm the same object loads via a fresh URL. Record HTTP status if it fails. Keep signed URLs out of evidence. |
| Digital Menu | Production browser blocked | Scan a test QR on mobile. Verify items, prices, images, and availability. Confirm the browse-only view has no checkout. |
| Self-ordering | Automated coverage reported | In staging, place Dine In and Takeaway orders with modifiers. Reconcile cart, payment, and receipt. Verify failed checkout releases its hold and successful payment deducts stock once. |
| Collection Scanner | Automated coverage reported | Scan an eligible paid order and confirm one collection update. Repeat the scan and try an invalid code. |
| Counter Billing and receipts | Automated coverage reported. Interactive production blocked. | Run a test ₹50 bill tendered with ₹100. Verify ₹50 change, one paid order, and one stock deduction. Check Dine In and Takeaway, insufficient tender, sold-out items, historical reprints, and 80 mm output if a printer is available. |
| Orders | Interactive check outstanding | Verify order search, filters, details, order type, and a single Paid label against known receipts. |
| Stock Availability | Automated coverage reported | Verify physical stock, reservations, available stock, low-stock and sold-out filters, and adjustment audit history using known quantities. |
| Sales and Revenue Reports | Rules and automated coverage passed | Reconcile cash and online sales in the UI and export. Check the UTC order/payment date split, cancellations or refunds, empty dates, and Reports with Online Ordering off. |
| Profile, Settings, and tenant isolation | Automated isolation passed | Save an allowed profile field. Check settings for Digital Menu-only users. Using two test tenants, verify direct order, receipt, report, and export access stays inside the current tenant. |
| Restaurant Support | Interactive check outstanding | Verify Coming Soon, the emergency email link, and reduced-motion behavior. |

## Release sign-off

Close staff Counter Billing access and S3 persistence first. For each remaining case, record the module, role, environment, expected and actual results, Pass / Fail / Blocked / Pending, and redacted evidence. For a failure, add reproduction steps and assign a fix owner. Track follow-up testing separately from implementation. No production functional failure was established by the supplied report.
