# TABLO Architecture

## 1. Product overview
TABLO is a multi-tenant restaurant management and ordering platform.

## 2. Backend architecture
The backend is built with ASP.NET Core, utilizing a clean architecture pattern with MediatR for CQRS, and EF Core for data access.

## 3. Frontend architecture
The frontend is a React Single Page Application (SPA) utilizing Vite, TypeScript, and React Router.

## 4. Database
PostgreSQL database hosted on AWS Lightsail, utilizing EF Core migrations.

## 5. Authentication
JWT-based authentication with role-based access control.

## 6. Tenant isolation
Tenant isolation is enforced through `RestaurantId` foreign keys and middleware/policy checks to ensure a user or customer only accesses resources belonging to their specific restaurant tenant.

## 7. Restaurant/platform admin model
Platform Admins have global oversight, while Restaurant Admins have access isolated to their specific restaurant.

## 8. Public QR menu flow
Customers scan a QR code mapped to a `PublicOrderToken` to securely access a restaurant's public menu without requiring authentication.

## 9. Customer ordering flow
Customers browse the menu, add items to the cart, provide their details, and proceed to checkout.

## 10. Payment flow
Integrated with Razorpay for secure payment processing. Webhooks handle payment verification and state changes.

## 11. Inventory/reservation system
Stock reservations are created during checkout to prevent overselling. Unpaid reservations expire and release stock.

## 12. S3 image storage
Restaurant menu images are stored in Amazon S3 and accessed via presigned URLs.

## 13. SignalR usage
SignalR is used for real-time order updates to the restaurant dashboard.

## 14. Audit logging
System actions are recorded in an audit log.

## 15. Exception logging
Unhandled exceptions are caught and logged to AWS CloudWatch for Platform Admin review.

## 16. Correlation IDs
Correlation IDs are attached to requests, logs, and audit entries to trace operations across the system.

## 17. Health checks
Configured health checks (`/health/live`, `/health/ready`) monitor API and Database readiness.

## 18. AWS deployment architecture
Deployed on AWS Lightsail containers, connecting to Lightsail PostgreSQL, S3, and CloudWatch.

## 19. Security boundaries
Strict boundaries enforce tenant isolation, admin authorization, and public token validation.

## 20. Testing architecture
Comprehensive Unit and Integration tests using xUnit, Moq, and Testcontainers.
