# TABLO FVT-2 Manual Frontend Test Pack

## Purpose
One Markdown file per manual test case, organized into Normal, Positive, and Negative scenarios.

## Execution Order
1. `01_Normal`
2. `02_Positive`
3. `03_Negative`

Execute each file one-by-one and record the result in that file.

## Counts
- Normal: 21
- Positive: 19
- Negative: 42
- Total: 82

## Result Rules
Use only: PASS, FAIL, BLOCKED, NOT TESTED.

Do not mark PASS without executing the case.

## Safety
Use only local/test/sandbox environments. Never record passwords, API keys, AWS credentials, Razorpay secrets, JWTs, or other sensitive tokens.

## Case Index
- [NORM-001 — Restaurant Admin login and dashboard access](./01_Normal/NORM-001_Restaurant_Admin_login_and_dashboard_access.md)
- [NORM-002 — Platform Admin login and dashboard access](./01_Normal/NORM-002_Platform_Admin_login_and_dashboard_access.md)
- [NORM-003 — Logout and protected-route recheck](./01_Normal/NORM-003_Logout_and_protected_route_recheck.md)
- [NORM-004 — Open restaurant menu through common QR](./01_Normal/NORM-004_Open_restaurant_menu_through_common_QR.md)
- [NORM-005 — Browse categories and items](./01_Normal/NORM-005_Browse_categories_and_items.md)
- [NORM-006 — Add item to cart](./01_Normal/NORM-006_Add_item_to_cart.md)
- [NORM-007 — Change cart quantity](./01_Normal/NORM-007_Change_cart_quantity.md)
- [NORM-008 — Enter customer details](./01_Normal/NORM-008_Enter_customer_details.md)
- [NORM-009 — Create reservation during checkout](./01_Normal/NORM-009_Create_reservation_during_checkout.md)
- [NORM-010 — Complete payment using available test flow](./01_Normal/NORM-010_Complete_payment_using_available_test_flow.md)
- [NORM-011 — View order confirmation and customer QR](./01_Normal/NORM-011_View_order_confirmation_and_customer_QR.md)
- [NORM-012 — Scan paid customer order](./01_Normal/NORM-012_Scan_paid_customer_order.md)
- [NORM-013 — Process paid bill once](./01_Normal/NORM-013_Process_paid_bill_once.md)
- [NORM-014 — Open reports normally](./01_Normal/NORM-014_Open_reports_normally.md)
- [NORM-015 — View stock availability](./01_Normal/NORM-015_View_stock_availability.md)
- [NORM-016 — Open restaurant settings](./01_Normal/NORM-016_Open_restaurant_settings.md)
- [NORM-017 — Platform restaurant list](./01_Normal/NORM-017_Platform_restaurant_list.md)
- [NORM-018 — Platform order search and pagination](./01_Normal/NORM-018_Platform_order_search_and_pagination.md)
- [NORM-019 — Audit log normal browsing](./01_Normal/NORM-019_Audit_log_normal_browsing.md)
- [NORM-020 — Block and restore normal lifecycle](./01_Normal/NORM-020_Block_and_restore_normal_lifecycle.md)
- [NORM-021 — Health endpoints normal](./01_Normal/NORM-021_Health_endpoints_normal.md)
- [POS-001 — Valid Platform Admin authorization](./02_Positive/POS-001_Valid_Platform_Admin_authorization.md)
- [POS-002 — Valid Restaurant Admin authorization](./02_Positive/POS-002_Valid_Restaurant_Admin_authorization.md)
- [POS-003 — Valid modifiers affect cart totals](./02_Positive/POS-003_Valid_modifiers_affect_cart_totals.md)
- [POS-004 — Inventory availability updates after reservation](./02_Positive/POS-004_Inventory_availability_updates_after_reservation.md)
- [POS-005 — Exact-stock reservation succeeds](./02_Positive/POS-005_Exact_stock_reservation_succeeds.md)
- [POS-006 — Reservation expires and availability returns](./02_Positive/POS-006_Reservation_expires_and_availability_returns.md)
- [POS-007 — Valid payment signature accepted](./02_Positive/POS-007_Valid_payment_signature_accepted.md)
- [POS-008 — Valid webhook updates order once](./02_Positive/POS-008_Valid_webhook_updates_order_once.md)
- [POS-009 — Backend authoritative price wins](./02_Positive/POS-009_Backend_authoritative_price_wins.md)
- [POS-010 — Secure PublicOrderToken lookup](./02_Positive/POS-010_Secure_PublicOrderToken_lookup.md)
- [POS-011 — Concurrent bill processing allows one success](./02_Positive/POS-011_Concurrent_bill_processing_allows_one_success.md)
- [POS-012 — Restaurant A remains isolated from Restaurant B](./02_Positive/POS-012_Restaurant_A_remains_isolated_from_Restaurant_B.md)
- [POS-013 — Restored restaurant resumes normal ordering](./02_Positive/POS-013_Restored_restaurant_resumes_normal_ordering.md)
- [POS-014 — Block action creates audit entry](./02_Positive/POS-014_Block_action_creates_audit_entry.md)
- [POS-015 — Restore action creates audit entry](./02_Positive/POS-015_Restore_action_creates_audit_entry.md)
- [POS-016 — Valid menu image upload](./02_Positive/POS-016_Valid_menu_image_upload.md)
- [POS-017 — Replace existing image](./02_Positive/POS-017_Replace_existing_image.md)
- [POS-018 — Mobile public menu flow](./02_Positive/POS-018_Mobile_public_menu_flow.md)
- [POS-019 — Keyboard navigation through core controls](./02_Positive/POS-019_Keyboard_navigation_through_core_controls.md)
- [NEG-001 — Invalid login password](./03_Negative/NEG-001_Invalid_login_password.md)
- [NEG-002 — Missing login credentials](./03_Negative/NEG-002_Missing_login_credentials.md)
- [NEG-003 — Expired authentication token](./03_Negative/NEG-003_Expired_authentication_token.md)
- [NEG-004 — Restaurant Admin attempts Platform route](./03_Negative/NEG-004_Restaurant_Admin_attempts_Platform_route.md)
- [NEG-005 — Anonymous protected-route access](./03_Negative/NEG-005_Anonymous_protected_route_access.md)
- [NEG-006 — Restaurant A requests Restaurant B resource](./03_Negative/NEG-006_Restaurant_A_requests_Restaurant_B_resource.md)
- [NEG-007 — Restaurant A attempts Restaurant B bill processing](./03_Negative/NEG-007_Restaurant_A_attempts_Restaurant_B_bill_processing.md)
- [NEG-008 — Invalid restaurant QR token](./03_Negative/NEG-008_Invalid_restaurant_QR_token.md)
- [NEG-009 — Blocked restaurant public menu](./03_Negative/NEG-009_Blocked_restaurant_public_menu.md)
- [NEG-010 — Unavailable item added from stale UI](./03_Negative/NEG-010_Unavailable_item_added_from_stale_UI.md)
- [NEG-011 — Unsupported image file upload](./03_Negative/NEG-011_Unsupported_image_file_upload.md)
- [NEG-012 — Oversized image upload](./03_Negative/NEG-012_Oversized_image_upload.md)
- [NEG-013 — Zero quantity checkout](./03_Negative/NEG-013_Zero_quantity_checkout.md)
- [NEG-014 — Negative quantity manipulation](./03_Negative/NEG-014_Negative_quantity_manipulation.md)
- [NEG-015 — Quantity greater than available stock](./03_Negative/NEG-015_Quantity_greater_than_available_stock.md)
- [NEG-016 — Expired reservation payment attempt](./03_Negative/NEG-016_Expired_reservation_payment_attempt.md)
- [NEG-017 — Invalid Razorpay signature](./03_Negative/NEG-017_Invalid_Razorpay_signature.md)
- [NEG-018 — Modified payment amount](./03_Negative/NEG-018_Modified_payment_amount.md)
- [NEG-019 — Modified payment order ID](./03_Negative/NEG-019_Modified_payment_order_ID.md)
- [NEG-020 — Duplicate webhook/replay](./03_Negative/NEG-020_Duplicate_webhook_replay.md)
- [NEG-021 — Frontend attempts to force PAID state](./03_Negative/NEG-021_Frontend_attempts_to_force_PAID_state.md)
- [NEG-022 — Client manipulates item price](./03_Negative/NEG-022_Client_manipulates_item_price.md)
- [NEG-023 — Client manipulates restaurant ID](./03_Negative/NEG-023_Client_manipulates_restaurant_ID.md)
- [NEG-024 — Duplicate order submission](./03_Negative/NEG-024_Duplicate_order_submission.md)
- [NEG-025 — Unknown customer order token](./03_Negative/NEG-025_Unknown_customer_order_token.md)
- [NEG-026 — Unpaid order scanned](./03_Negative/NEG-026_Unpaid_order_scanned.md)
- [NEG-027 — Process same bill twice](./03_Negative/NEG-027_Process_same_bill_twice.md)
- [NEG-028 — Concurrent duplicate bill processing](./03_Negative/NEG-028_Concurrent_duplicate_bill_processing.md)
- [NEG-029 — Attempt to edit audit log](./03_Negative/NEG-029_Attempt_to_edit_audit_log.md)
- [NEG-030 — Restaurant Admin attempts audit-log access](./03_Negative/NEG-030_Restaurant_Admin_attempts_audit_log_access.md)
- [NEG-031 — Cross-tenant image deletion](./03_Negative/NEG-031_Cross_tenant_image_deletion.md)
- [NEG-032 — Invalid image content disguised by extension](./03_Negative/NEG-032_Invalid_image_content_disguised_by_extension.md)
- [NEG-033 — Payment secret exposure check](./03_Negative/NEG-033_Payment_secret_exposure_check.md)
- [NEG-034 — Restaurant Admin attempts another tenant settings change](./03_Negative/NEG-034_Restaurant_Admin_attempts_another_tenant_settings_change.md)
- [NEG-035 — Restaurant Admin attempts block/restore API](./03_Negative/NEG-035_Restaurant_Admin_attempts_block_restore_API.md)
- [NEG-036 — Invalid restaurant ID for block/restore](./03_Negative/NEG-036_Invalid_restaurant_ID_for_block_restore.md)
- [NEG-037 — Readiness when database unavailable](./03_Negative/NEG-037_Readiness_when_database_unavailable.md)
- [NEG-038 — Liveness when database unavailable](./03_Negative/NEG-038_Liveness_when_database_unavailable.md)
- [NEG-039 — Unhandled API exception safety](./03_Negative/NEG-039_Unhandled_API_exception_safety.md)
- [NEG-040 — Frontend API 500 handling](./03_Negative/NEG-040_Frontend_API_500_handling.md)
- [NEG-041 — Expired auth during active admin session](./03_Negative/NEG-041_Expired_auth_during_active_admin_session.md)
- [NEG-042 — Mobile table overflow](./03_Negative/NEG-042_Mobile_table_overflow.md)
