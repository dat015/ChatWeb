<#
.SYNOPSIS
  Khôi phục một bản backup (.dump) vào database đích.

.EXAMPLE
  # Khôi phục vào DB thử nghiệm để kiểm tra backup có dùng được không (nên làm định kỳ)
  .\restore.ps1 -File D:\backups\chatweb\daily\chatweb_20261205_020000.dump -Database chatweb_restore_test

  # Khôi phục đè lên DB thật (dừng backend trước!)
  .\restore.ps1 -File <file.dump> -Database chatweb -Force
#>
param(
    [Parameter(Mandatory)] [string]$File,
    [string]$Database = "chatweb_restore_test",
    [string]$DbHost   = "localhost",
    [int]   $Port     = 5432,
    [string]$User     = "postgres",
    [string]$Owner    = "chatweb_app",
    [string]$PgBin    = "",
    [switch]$Force
)

$ErrorActionPreference = "Stop"

if (-not $PgBin -and -not (Get-Command pg_restore -ErrorAction SilentlyContinue)) {
    $PgBin = Get-ChildItem 'C:\Program Files\PostgreSQL\*\bin' -Directory -ErrorAction SilentlyContinue |
        Where-Object { $_.Parent.Name -match '^\d+$' } |
        Sort-Object { [int]$_.Parent.Name } -Descending |
        Select-Object -First 1 -ExpandProperty FullName
}
$bin ={ param($n) if ($PgBin) { Join-Path $PgBin "$n.exe" } else { $n } }

if (-not (Test-Path $File)) { throw "Không thấy file $File" }
if ($Database -eq "chatweb" -and -not $Force) {
    throw "Đang khôi phục đè DB thật 'chatweb'. Thêm -Force nếu chắc chắn."
}

# Tạo lại DB đích (xóa nếu đã có)
& (& $bin "dropdb")   -h $DbHost -p $Port -U $User --if-exists --force $Database
& (& $bin "createdb") -h $DbHost -p $Port -U $User -O $Owner $Database

& (& $bin "pg_restore") -h $DbHost -p $Port -U $User -d $Database --no-owner --role=$Owner --exit-on-error $File
if ($LASTEXITCODE -ne 0) { throw "pg_restore lỗi (exit $LASTEXITCODE)" }

# Kiểm tra nhanh
& (& $bin "psql") -h $DbHost -p $Port -U $User -d $Database -c "SELECT (SELECT count(*) FROM users) AS users, (SELECT count(*) FROM conversations) AS conversations, (SELECT count(*) FROM messages) AS messages;"
Write-Host "Khôi phục xong vào '$Database'."
