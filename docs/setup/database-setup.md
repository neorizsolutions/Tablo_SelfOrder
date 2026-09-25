# Tablo Database Setup and Troubleshooting Guide

This guide explains how to set up the official PostgreSQL database for the **Tablo** platform and troubleshoot local connection issues in development and integration testing.

---

## 1. Database Configuration

Tablo is officially backed by **PostgreSQL**. The development and testing connection settings are configured in `src/Tablo.Api/appsettings.json` under `ConnectionStrings:DefaultConnection`.

### Connection String Schema
```json
"ConnectionStrings": {
  "DefaultConnection": "Host=localhost;Database=tablo;Username=postgres;Password=your_actual_password"
}
```

* **Target Database Name**: `tablo` (rebranded from `tablu_dev`)
* **Migration Strategy**: EF Core migrations are applied automatically at API startup in development environments.

---

## 2. PostgreSQL Password Troubleshooting

If you encounter the following error during database startup, migrations, or integration test runs:
```
FATAL: 28P01: password authentication failed for user "postgres"
```

This indicates the local PostgreSQL server (running as a Windows Service `postgresql-x64-17`) is rejecting the password provided in the connection string.

### To Resolve the Credentials Blocker:

1. **Verify or Change the postgres User Password**:
   Open PostgreSQL Command Line (SQL Shell) or pgAdmin, and change the password of the `postgres` role to match the configured password (or choose a custom one and update `appsettings.json`):
   ```sql
   ALTER USER postgres WITH PASSWORD 'postgres';
   ```

2. **Configure pg_hba.conf for Password Auth**:
   If you wish to allow local connections without a password (trust mode) for easy local development, locate your `pg_hba.conf` file (typically at `C:\Program Files\PostgreSQL\17\data\pg_hba.conf`) and update the local connections to `trust`:
   ```
   # TYPE  DATABASE        USER            ADDRESS                 METHOD
   host    all             all             127.0.0.1/32            trust
   host    all             all             ::1/128                 trust
   ```
   *Note: Restart the `postgresql-x64-17` Windows Service after making any changes to `pg_hba.conf`.*

---

## 3. Database Activation Commands

Once valid PostgreSQL credentials are configured, execute the following commands to create the database and apply the schema:

### A. Create the Database Safely
Run in psql or any PostgreSQL editor:
```sql
CREATE DATABASE tablo OWNER postgres;
```
*(Do NOT delete or drop `tablu_dev` if it contains historical development data. The new database `tablo` will run side-by-side).*

### B. Run Entity Framework Migrations
From the repository root directory, run:
```bash
dotnet ef database update --project src/Tablo.Infrastructure --startup-project src/Tablo.Api
```

This will apply all 23 historical migrations up to the current schema state, establishing the tables, foreign keys, indexes, and initial role seed data.
