# TABLO Known Security Items

1. JWT rotation deferred.
2. Production database password rotation deferred.
3. AWS credential rotation status is deferred.
4. Historical Git secret exposure (secrets exist in Git history).
5. Need for future Git history remediation to permanently scrub secrets from historical commits.
