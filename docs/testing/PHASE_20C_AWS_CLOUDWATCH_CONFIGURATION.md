# TABLO Phase 20C — AWS CloudWatch + IAM Controlled Configuration

## 1. AWS Account Verification
- **Expected Account ID:** 906950728569
- **Actual Account ID:** 906950728569 (Verified)
- **Status:** PASS

## 2. AWS Region
- **Expected Region:** ap-south-1
- **Actual Region:** ap-south-1 (Verified)
- **Status:** PASS

## 3. Log Group
- **Expected Log Group Name:** `/tablo/production/api`
- **Action Taken:** Created log group `/tablo/production/api` because it did not previously exist.

## 4. Log Group ARN
- **Log Group ARN:** `arn:aws:logs:ap-south-1:906950728569:log-group:/tablo/production/api:*`

## 5. Retention Policy
- **Configured Retention:** 30 Days
- **Reason:** A finite retention of 30 days is chosen to balance diagnostic availability (plenty of time for Super Admin debugging and correlation) and storage cost containment. Technical exception logs do not require indefinite retention.

## 6. Writer IAM Identity
- **IAM User:** `tablo-cw-writer`
- **Action:** Created because it did not previously exist.

## 7. Writer Policy Scope
- **Policy Attached:** `tablo-cw-writer-policy`
- **Permissions:** `logs:CreateLogStream`, `logs:PutLogEvents` strictly scoped to `arn:aws:logs:ap-south-1:906950728569:log-group:/tablo/production/api:log-stream:*`
- **Permissions:** `logs:DescribeLogStreams`, `logs:DescribeLogGroups` strictly scoped to `arn:aws:logs:ap-south-1:906950728569:log-group:*:*`
- **Note:** Strict adherence to least-privilege. No EC2, S3, RDS, IAM, or Lightsail permissions. CloudWatch Read access denied.

## 8. Reader IAM Identity
- **IAM User:** `tablo-cw-reader`
- **Action:** Created because it did not previously exist.

## 9. Reader Policy Scope
- **Policy Attached:** `tablo-cw-reader-policy`
- **Permissions:** `logs:StartQuery`, `logs:GetQueryResults`, `logs:DescribeLogGroups` strictly scoped to `arn:aws:logs:ap-south-1:906950728569:log-group:/tablo/production/api:*` (and `*:*` where AWS requires broader scopes for DescribeLogGroups).
- **Note:** Strict adherence to least-privilege. No EC2, S3, RDS, IAM, or Lightsail permissions. CloudWatch Write access denied.

## 10. Access Key Creation Status
- **Status:** Access keys created for both `tablo-cw-writer` and `tablo-cw-reader` locally into safe, temporary files excluded from the repository. Access keys were not printed and not committed.

## 11. Permission Verification Results
- **Writer Permissions:** Verified (Able to PutLogEvents).
- **Reader Permissions:** Verified (Able to StartQuery and GetQueryResults).
- **S3 Separation:** PASS (The existing `tablo-s3-runtime` is completely separate, its credentials were not modified, and the new IAM users have zero S3 access).

## 12. CloudWatch Test Event Result
- **Status:** PASS
- A synthetic test event (`TABLO_PHASE_20C_IAM_TEST`) was successfully injected into the log group `/tablo/production/api` by the Writer identity.

## 13. CloudWatch Query Result
- **Status:** PASS
- The Reader identity successfully queried the log group using CloudWatch Logs Insights (`StartQuery`) and retrieved the test event. The query properly limited results.

## 14. Application Configuration Compatibility
- **Status:** PASS
- The implemented Phase 20B application expects `AWS_LOG_WRITER_ACCESS_KEY_ID`, `AWS_LOG_WRITER_SECRET_ACCESS_KEY`, `AWS_LOG_READER_ACCESS_KEY_ID`, `AWS_LOG_READER_SECRET_ACCESS_KEY`, and a target log group of `/tablo/production/api`. All configured IAM roles and AWS resources exactly match these expectations.

## 15. Lightsail Configuration Status
- **Status:** Lightsail environment configuration requires a deployment version; production deployment intentionally not performed.

## 16. Whether Deployment Was Intentionally Not Performed
- **Status:** TRUE
- No deployment was performed. `tablo-api` remains on deployment version 9.

## 17. Remaining Steps
1. Add the generated writer and reader AWS access keys as environment variables to the Lightsail Container Service using an approved deployment tool or the AWS console.
2. Apply the pending production migration `20260924133332_AddAuditLogCorrelationId`.
3. Create the final Lightsail deployment to roll out Phase 20B application changes with the new environment variables.

## 18. Security Considerations
- Access keys have been strictly separated between reading and writing, mitigating blast radius.
- Existing hardcoded S3 credentials (`tablo-s3-runtime`) were intentionally ignored and preserved to prevent breaking the live application. (They should be rotated in a future dedicated phase).
- No secrets have been committed or exposed.
- Temporary files used to store credentials during configuration will be deleted.

## 19. Rollback Procedure
- If the IAM configuration is no longer needed, simply run `aws iam delete-user` for `tablo-cw-writer` and `tablo-cw-reader` (after detaching policies and deleting access keys) and `aws logs delete-log-group --log-group-name /tablo/production/api`. Because no deployment was performed, no application rollback is necessary.

---
**FINAL CLASSIFICATION: AWS CONFIGURATION VERIFIED — READY FOR DEPLOYMENT REVIEW**
