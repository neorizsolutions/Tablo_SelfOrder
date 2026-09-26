# TABLO Final Post-Push Production Smoke Test

## 1. Git Status
**PASS**: Repository is on the `production` branch.

## 2. Git Commit
**PASS**: The final local HEAD is `253de61 docs: add Phase 21G1 final cleanup report`.

## 3. AWS Account/Region
**UNVERIFIED**: Unable to query AWS Lightsail via CLI due to `AccessDeniedException` on the provided `tablo-s3-runtime` credentials.

## 4. Lightsail Deployment
**UNVERIFIED**: Direct Lightsail API queries were rejected due to restricted IAM permissions.

## 5. API Health
**UNVERIFIED**: Production API endpoints were not queried as the precise live Lightsail URLs were unavailable in the local environment configuration, and AWS queries to retrieve them were denied.

## 6. Database Health
**UNVERIFIED**: Unable to perform a safe read-only test using the `containers.json` connection string because no compatible PostgreSQL client tool (`psql`) is natively available in this execution context.

## 7. Authentication
**UNVERIFIED**: Live Amplify frontend authentication could not be completed via the automated browser subagent.

## 8. Dashboard
**UNVERIFIED**: Live frontend could not be tested.

## 9. Orders
**UNVERIFIED**: Live frontend could not be tested.

## 10. Audit Logs
**UNVERIFIED**: Live frontend could not be tested.

## 11. Exception Logs
**UNVERIFIED**: Live frontend could not be tested.

## 12. CORS
**UNVERIFIED**: Live origin checks against the API were omitted due to lack of API endpoint access.

## 13. S3
**UNVERIFIED**: AWS CLI `s3:ListBucket` queries were rejected (`AccessDenied`) due to the intentional least-privilege policies attached to the `tablo-s3-runtime` credentials.

## 14. CloudWatch
**UNVERIFIED**: Live AWS CloudWatch checks were omitted.

## 15. Correlation ID
**UNVERIFIED**: Live E2E tracing through requests and logs was omitted.

## 16. Security Posture
**PASS**: Verified that `containers.json` is successfully untracked locally and in the finalized pushed state, while `containers.template.json` is tracked correctly.

## 17. Deferred Security Actions
The following items remain intentionally deferred per user decision:
- AWS credential rotation
- JWT secret rotation
- Production database password rotation
- Permanent Git history secret scrubbing

## 18. Evidence Gaps
Because this environment operates strictly as a local IDE assistant without pre-installed database clients (`psql`), precise live backend URLs, or broad AWS read permissions, any actual live network interactions against AWS Lightsail, S3 listing, PostgreSQL, and the live React frontend failed or were blocked. Consequently, the operational checks for these live services have been marked **UNVERIFIED**. No assumptions or "fake passes" were recorded.
