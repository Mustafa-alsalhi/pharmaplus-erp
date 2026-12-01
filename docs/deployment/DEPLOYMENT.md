# PharmaPlus — Deployment & Operations Guide

## Deployment Modes
1. **Cloud SaaS**: Docker Compose (`deployment/docker/docker-compose.yml`) or Kubernetes with SQL Server, HTTPS reverse proxy, and environment-injected `Jwt__SigningKey` and `ConnectionStrings__DefaultConnection`.
2. **Local On-Premise**: Windows/Linux host with ASP.NET Core 10 Runtime + SQL Server Express + Angular static build.
3. **Hybrid Branch + Central**: Local Branch Server runs the API + SQL Server Express on LAN and synchronizes with Cloud Central via `/api/v1/sync/push`.

## Database Backup & Restore
- Backup: `deployment/scripts/backup-db.ps1`
- Restore: `deployment/scripts/restore-db.ps1 -BackupFile <path>`

