# Run as Administrator to install Virtual Display Driver (MttVDD)
$infPath = "C:\VirtualDisplayDriver\MttVDD.inf"

if (-not ([Security.Principal.WindowsPrincipal][Security.Principal.WindowsIdentity]::GetCurrent()).IsInRole([Security.Principal.WindowsBuiltInRole]::Administrator)) {
    Start-Process powershell.exe "-NoProfile -ExecutionPolicy Bypass -File `"$PSCommandPath`"" -Verb RunAs
    exit
}

if (-not (Test-Path $infPath)) {
    Write-Host "Error: $infPath not found." -ForegroundColor Red
    Pause
    exit 1
}

Write-Host "Installing MttVDD driver..." -ForegroundColor Cyan
pnputil /add-driver $infPath /install

Write-Host "`nDone! If Display 3 does not appear in Windows Display Settings," -ForegroundColor Green
Write-Host "open Device Manager -> Action -> Add legacy hardware -> Display adapters -> Have Disk -> $infPath" -ForegroundColor Yellow
Pause
