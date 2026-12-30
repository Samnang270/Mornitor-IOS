# One-click launcher: enables Virtual Display, streams to iPhone, and disables Virtual Display on exit.
if (-not ([Security.Principal.WindowsPrincipal][Security.Principal.WindowsIdentity]::GetCurrent()).IsInRole([Security.Principal.WindowsBuiltInRole]::Administrator)) {
    Start-Process powershell.exe "-NoProfile -ExecutionPolicy Bypass -File `"$PSCommandPath`"" -Verb RunAs
    exit
}

$devices = pnputil /enum-devices /class Display | Out-String
$instanceId = $null
foreach ($block in ($devices -split "\r?\n\r?\n")) {
    if ($block -match "Virtual|MttVDD|Idd") {
        if ($block -match "Instance ID:\s*(.+)") {
            $instanceId = $matches[1].Trim()
            break
        }
    }
}

if ($instanceId) {
    Write-Host "Enabling Virtual Display ($instanceId)..." -ForegroundColor Cyan
    pnputil /enable-device "$instanceId" | Out-Null
    Start-Sleep -Seconds 2
} else {
    Write-Host "Virtual Display device not found; continuing with existing displays." -ForegroundColor Yellow
}

try {
    Set-Location $PSScriptRoot
    dotnet run -- 1
}
finally {
    if ($instanceId) {
        Write-Host "`nDisabling Virtual Display ($instanceId)..." -ForegroundColor Cyan
        pnputil /disable-device "$instanceId" | Out-Null
    }
}
