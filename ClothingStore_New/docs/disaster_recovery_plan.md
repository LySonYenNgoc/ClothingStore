# Disaster Recovery Plan

This document ensures the E-Commerce platform can recover gracefully from critical infrastructure failures.

## Recovery Objectives
- **Recovery Point Objective (RPO):** 5 Minutes. Maximum acceptable data loss in the event of a catastrophic database failure.
- **Recovery Time Objective (RTO):** 1 Hour. Maximum acceptable time to restore the entire platform to an operational state.

## Database Backup Strategy
To satisfy the 5-minute RPO:
1. **Full Backup:** Executed daily at 02:00 AM UTC.
2. **Differential Backup:** Executed every 4 hours.
3. **Transaction Log Backup:** Executed every 5 minutes.

All backups must be encrypted and shipped off-site (e.g., Azure Blob Storage, AWS S3) immediately.

## Point-In-Time Restore (PITR)
In the event of database corruption or accidental deletion (e.g., operator mistake):
1. Identify the exact timestamp before the corruption occurred.
2. Restore the latest Full Backup.
3. Apply the latest Differential Backup.
4. Replay the Transaction Logs sequentially up to the specific minute before the incident.

## Disaster Simulation Procedure
To ensure operational readiness, perform a disaster simulation bi-annually:
1. Spin up an isolated staging infrastructure.
2. Simulate a database failure.
3. Execute the Restore Runbook and measure the RTO to verify it meets the 1-hour SLA.
4. Validate the recovered data integrity against the RPO metric.
