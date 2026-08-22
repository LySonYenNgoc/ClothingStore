# Database Migration Workflow

This document standardizes the process of deploying Entity Framework Core database changes to the Production SQL Server environment safely.

## Workflow

### 1. Generate Migration Script (CI Phase)
During the Continuous Integration (CI) build, the pipeline will generate an idempotent SQL script instead of running `dotnet ef database update` directly.
```bash
dotnet ef migrations script --output migrations.sql --idempotent --project ClothingStore.csproj --context StoreDbContext
```
This script acts as a reproducible artifact.

### 2. Pre-Migration Backup (DBA Phase)
Before applying the migration to production, a Full Backup or a Differential Backup MUST be taken.
- **RPO (Recovery Point Objective):** 5 Minutes.
- Ensure Transaction Logs are backed up immediately prior to migration.

### 3. DBA Review
The DBA or Lead Engineer reviews the `migrations.sql` artifact to identify:
- Destructive operations (e.g., `DROP TABLE`, `DROP COLUMN`).
- Table locks or heavy index recreations that could cause downtime.

### 4. Apply Migration
Apply the script against the production database during a low-traffic window (or during Blue-Green switch if schema is compatible).

### 5. Smoke Test
Once applied, the `/health/ready` endpoint is queried to confirm the Application can successfully connect and read from the updated schema.
Check Serilog and Application Insights for EF Core exceptions.

### 6. Rollback Strategy
If the schema migration causes critical application failures:
1. Revert to the database's Point-In-Time Restore (PITR) taken in Step 2.
2. Rollback the Docker Container to the previous image SHA.
*(Note: Always prefer forward-only additive migrations to avoid the need for database state restoration).*
