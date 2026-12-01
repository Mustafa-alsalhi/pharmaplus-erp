param(
    [string]$ServerInstance = "localhost",
    [string]$DatabaseName = "PharmaPlusDb",
    [string]$BackupDir = "C:\Backups\PharmaPlus"
)

New-Item -ItemType Directory -Force -Path $BackupDir | Out-Null
$timestamp = Get-Date -Format "yyyyMMdd_HHmmss"
$backupFile = Join-Path $BackupDir "${DatabaseName}_${timestamp}.bak"

$query = "BACKUP DATABASE [$DatabaseName] TO DISK = N'$backupFile' WITH COMPRESSION, INIT, STATS = 10;"
sqlcmd -S $ServerInstance -E -Q $query

Write-Host "Backup completed: $backupFile"

