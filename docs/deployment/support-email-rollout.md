# Support email rollout

This release adds email alerts for newly saved restaurant support messages. Support replies and existing history do not queue email. Alerts contain restaurant metadata and a private inbox link; chat text is not included. Sender: notifications@neorizsolutions.com. Recipient: neorizsolutions@gmail.com.

## Prepared configuration

The supplied Resend API key is stored only in ignored `.env.local` and `containers.json`, both excluded from the Docker build context. The local flag is disabled; the prepared container configuration enables alerts. Templates contain no key. Do not use frontend VITE variables for this credential.

## Production steps (approval required)

1. Verify target AWS account/service and record the active image and environment. Refresh the deployment configuration from the currently active deployment before injecting the prepared email values; preserve all other production settings.
2. Create and wait for an available database snapshot. Review pending migrations, including AddSupportEmailNotifications, which adds columns and an index to support_messages. This takes database locks; do not assume a zero-lock migration.
3. Build and upload the reviewed backend image, set its returned image reference, and deploy the backend with SUPPORT_EMAIL_ENABLED=true and the prepared RESEND_API_KEY, FROM_EMAIL, TO_EMAIL and SUPPORT_INBOX_URL values.
4. Verify migration success explicitly in startup logs and confirm live/ready health checks. Existing startup code logs migration failures without terminating the process, so health alone is insufficient evidence.
5. With explicit permission to send, create one synthetic support message in a designated restaurant account. Confirm one provider-accepted alert and check its delivery event in Resend. Repeating the same client message ID must not produce another email. Support replies must not queue alerts. Avoid real billing/payment transactions.

## Rollback and failure handling

Disable SUPPORT_EMAIL_ENABLED and redeploy, or restore the previous application image while retaining the additive columns. Do not drop columns or restore the database without separate approval. Completed notifications are recorded, transient failures retry up to six times, and automatic sends stop 23 hours after message creation to stay within Resend's 24-hour idempotency window. EmailNotificationStatus and attempts identify terminal failures for operator review. Do not blindly requeue an uncertain send outside that window. Provider acceptance does not prove delivery to Gmail.
