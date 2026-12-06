<#
.SYNOPSIS
  Backup database ChatWeb bằng pg_dump (định dạng custom, có nén), xóa bản cũ quá hạn.

.NOTES
  - Mật khẩu KHÔNG ghi trong script. Tạo file %APPDATA%\postgresql\pgpass.conf với 1 dòng:
        localhost:5432:chatweb:chatweb_app:<mat_khau>
  - Chạy tay:   powershell -ExecutionPolicy Bypass -File backup.ps1
  - Chạy tự động mỗi ngày 2h sáng (Task Scheduler), xem docs\DATABASE.md mục 4.
#>
param(
    [string]$DbHost       = "localhost",
    [int]   $Port         = 5432,
    [string]$Database     = "chatweb",
    [string]$User         = "chatweb_app",
    [string]$BackupDir    = "D:\backups\chatweb",
    [int]   $KeepDays     = 7,     # giữ bản daily trong 7 ngày
    [int]   $KeepWeeks    = 4,     # bản Chủ nhật được giữ thêm 4 tuần
    [string]$PgBin        = ""     # để trống nếu pg_dump đã có trong PATH
)

$ErrorActionPreference = "Stop"

# Không có pg_dump trong PATH thì tự lấy bản PostgreSQL mới nhất đã cài.
if (-not $PgBin -and -not (Get-Command pg_dump -ErrorAction SilentlyContinue)) {
    $PgBin = Get-ChildItem 'C:\Program Files\PostgreSQL\*\bin' -Directory -ErrorAction SilentlyContinue |
        Where-Object { $_.Parent.Name -match '^\d+$' } |
        Sort-Object { [int]$_.Parent.Name } -Descending |
        Select-Object -First 1 -ExpandProperty FullName
}
$pgDump = if ($PgBin) { Join-Path $PgBin "pg_dump.exe" } else { "pg_dump" }

New-Item -ItemType Directory -Force -Path "$BackupDir\daily", "$BackupDir\weekly" | Out-Null

$stamp = Get-Date -Format "yyyyMMdd_HHmmss"
$file  = Join-Path "$BackupDir\daily" "${Database}_$stamp.dump"
$log   = Join-Path $BackupDir "backup.log"

try {
    & $pgDump -h $DbHost -p $Port -U $User -d $Database -Fc -Z 6 --no-owner -w -f $file
    if ($LASTEXITCODE -ne 0) { throw "pg_dump exit code $LASTEXITCODE" }

    $sizeMb = [math]::Round((Get-Item $file).Length / 1MB, 2)
    Add-Content $log "$(Get-Date -Format s) OK   $file ($sizeMb MB)"

    # Chủ nhật: copy sang thư mục weekly
    if ((Get-Date).DayOfWeek -eq 'Sunday') { Copy-Item $file "$BackupDir\weekly\" }

    # Dọn bản cũ
    Get-ChildItem "$BackupDir\daily\*.dump"  | Where-Object LastWriteTime -lt (Get-Date).AddDays(-$KeepDays)       | Remove-Item
    Get-ChildItem "$BackupDir\weekly\*.dump" | Where-Object LastWriteTime -lt (Get-Date).AddDays(-7 * $KeepWeeks) | Remove-Item
}
catch {
    Add-Content $log "$(Get-Date -Format s) FAIL $($_.Exception.Message)"
    if (Test-Path $file) { Remove-Item $file }   # không để lại file hỏng
    exit 1
}
