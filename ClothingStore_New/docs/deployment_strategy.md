# Deployment Strategy

This document outlines the deployment strategy for the E-Commerce platform to transition safely from Development to Production.

## Staging Environment

The **Staging Environment** is a mirror of the Production environment. It is used to run integration tests, security scans, and user acceptance testing (UAT).
- **Configuration:** Relies on `appsettings.Staging.json` and staging-specific environment variables.
- **Database:** An isolated staging SQL Server instance.
- **Payment Providers:** Sandbox mode is enforced (e.g., VNPay sandbox, Momo test endpoints).
- **Shipping:** Sandbox GHN tokens and mock intervals.

## Production Environment

The **Production Environment** is the live customer-facing environment.
- **Configuration:** Uses strictly injected Environment Variables and Azure Key Vault. `appsettings.Production.json` provides default safe configurations but contains NO secrets.
- **Payment Providers:** Live endpoints.
- **Shipping:** Live GHN integration.

## Blue-Green Deployment Architecture

To ensure zero downtime, the platform is structured for a Blue-Green deployment model:
1. **Blue (Active):** Currently handling all customer traffic.
2. **Green (Idle):** The new version is deployed here. It shares the same database but runs the updated application container.
3. **Switch:** Once Green passes the `/health` and `/health/ready` checks, the Reverse Proxy / Load Balancer (Nginx / App Gateway) routes 100% of traffic to Green.
4. **Validation:** Monitor Serilog and AppInsights for 5 minutes.
5. **Completion:** Blue is scaled down.

## Rollback Procedure

If severe errors occur immediately after deploying the Green environment:
1. **Immediate Reversal:** Switch the Load Balancer back to Blue instantly (Zero Downtime Rollback).
2. **Docker Image Rollback:** If Blue was already torn down, restart it by pulling the specific previous Git SHA tag from the Docker Registry (e.g., `docker pull yourdockerhub/clothingstore:previous-sha`).
3. **Database Constraints:** See `migration-workflow.md`. Code changes must always be backward-compatible with the database schema to allow application rollbacks without database rollbacks.
