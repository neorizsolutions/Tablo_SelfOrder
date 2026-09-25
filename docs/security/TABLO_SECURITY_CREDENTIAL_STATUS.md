# TABLO Security Credential Status

## Current Status

### JWT Secret
- active production credential
- rotation deferred by user decision

### Production DB Password
- active production credential
- rotation deferred by user decision

### AWS S3 Runtime Credentials
- currently tracked credentials removed from Git tracking
- rotation deferred by user decision

### CloudWatch Writer Credentials
- currently tracked credentials removed from Git tracking
- rotation deferred by user decision

### CloudWatch Reader Credentials
- currently tracked credentials removed from Git tracking
- rotation deferred by user decision

Removing a credential from Git does not invalidate the credential.

## Recommended Future Actions
1. Rotate AWS credentials.
2. Rotate JWT secret.
3. Rotate production DB password.
4. Perform controlled Git history remediation if secrets exist in remote history.
5. Verify production after rotation.
