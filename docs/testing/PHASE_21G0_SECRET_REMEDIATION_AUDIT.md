# Phase 21G-0 — Tracked Secret / Credential Remediation Audit

## 1. Previous HEAD
`5404a0f chore: clean obsolete repository artifacts`

## 2. Current Branch
`production`

## 3. Files Audited
- `containers.json` (Tracked, Clean, present in HEAD)
- `containers.template.json` (Tracked, Clean, present in HEAD)
- `src/Tablo.Api/appsettings.Production.json` (Tracked, Clean, present in HEAD)

## 4. Security Findings & Classification

### `containers.json`
- `AWS_ACCESS_KEY_ID`: AWS credential — value redacted
- `AWS_SECRET_ACCESS_KEY`: AWS credential — value redacted
- `AWS_LOG_READER_ACCESS_KEY_ID`: AWS credential — value redacted
- `AWS_LOG_READER_SECRET_ACCESS_KEY`: AWS credential — value redacted
- `AWS_LOG_WRITER_ACCESS_KEY_ID`: AWS credential — value redacted
- `AWS_LOG_WRITER_SECRET_ACCESS_KEY`: AWS credential — value redacted
- `ConnectionStrings__DefaultConnection`: PostgreSQL connection string — value redacted
- `JwtSettings__Secret`: JWT secret — value redacted

### `containers.template.json`
- `ConnectionStrings__DefaultConnection`: Placeholder/example
- `JwtSettings__Secret`: Placeholder/example

### `appsettings.Production.json`
- No secrets found. (Non-secret keyword / false positive).

## 5. Current vs Historical Determination
The credentials in `containers.json` represent the **current active production** state. They were explicitly restored during the production backend source synchronization (Phase 21D) because they represent the exact AWS Lightsail configuration powering the live application.

## 6. Git History Exposure Determination
- `containers.json` secrets exist in the current working tree, the current HEAD, and the local commits starting from Phase 21D (`508f06a`, `34c056d`, `5404a0f`).
- They are also present in historical commits prior to the cleanup phases (e.g., `4beb980`). 
- **Remediation Required**: YES.

## 7. AWS Credential Identity/Purpose
Based on the keys and Phase 20C configurations:
- `AWS_ACCESS_KEY_ID` / `AWS_SECRET_ACCESS_KEY`: S3 runtime credentials.
- `AWS_LOG_READER_*`: CloudWatch reader credentials.
- `AWS_LOG_WRITER_*`: CloudWatch writer credentials.

## 8. JWT Exposure Determination
Because `containers.json` reflects the active live deployment, the tracked JWT secret is the active post-rotation token signing key.
- **Classification**: CRITICAL — ACTIVE PRODUCTION SECRET TRACKED

## 9. `.gitignore` Assessment
- `.env` is ignored.
- `*.pem` is ignored.
- `*.key` is ignored.
- `*.zip` is ignored.
- `scratch/` is ignored.
- `containers.json` **is** listed in `.gitignore`, but the file is currently tracked by Git because it was explicitly staged via `git add` during earlier sync phases, overriding the ignore rule.

## 10. `containers.json` Dependency Assessment
- `containers.json` is required by the AWS Lightsail deployment tooling.
- It is redundant with `containers.template.json`.
- Safest future remediation: Dynamically populate `containers.template.json` with secure environment variables during deployment (e.g., GitHub Actions Secrets or AWS Secrets Manager) instead of committing raw values in `containers.json`.

## 11. Remediation Plan
- **A. MUST ROTATE**: 
  - All three IAM AWS access key pairs.
  - The active JWT secret.
  - The RDS database password.
- **B. MUST REMOVE FROM CURRENT TRACKED FILES**: 
  - Untrack `containers.json` (e.g., `git rm --cached containers.json`).
- **C. MUST REMOVE FROM FUTURE COMMITS**: 
  - Ensure `.gitignore` continues to block `containers.json`.
- **D. HISTORICAL ONLY — REQUIRES HISTORY CLEANUP**: 
  - Because no `git push` has occurred for the recent commits, history can be safely rewritten. **Requires a separate controlled Git history remediation phase** (e.g., using `git rebase -i` or `git filter-repo`) before any pushes to remote.
- **E. SAFE / FALSE POSITIVE**: 
  - `containers.template.json` and `appsettings.Production.json`.

## 12. Confirmations
- **Confirmed**: No application code was modified.
- **Confirmed**: No AWS configuration or credentials were rotated or changed.
- **Confirmed**: No DB schema or data modifications occurred.
- **Confirmed**: No `git commit` occurred.
- **Confirmed**: No `git push` occurred.

## FINAL CLASSIFICATION
**SECURITY AUDIT COMPLETE — READY FOR CONTROLLED REMEDIATION**
