param(
    [Parameter(Mandatory=$true)][string]$BackupFile,
    [string]$ServerInstance = "localhost",
    [string]$DatabaseName = "PharmaPlusDb"
)

if (-not (Test-Path $BackupFile)) {
    throw "Backup file not found: $BackupFile"
}

$query = @"
ALTER DATABASE [$DatabaseName] SET SINGLE_USER WITH ROLLBACK IMMEDIATE;
RESTORE DATABASE [$DatabaseName] FROM DISK = N'$BackupFile' WITH REPLACE, STATS = 10;
ALTER DATABASE [$DatabaseName] SET MULTI_USER;
"@

sqlcmd -S $ServerInstance -E -Q $query
Write-Host "Database restored successfully from $BackupFile"

