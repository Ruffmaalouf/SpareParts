# Shared settings and helpers for the public website scripts (dot-sourced by the others).
$ErrorActionPreference = 'Stop'

$RepoRoot   = Split-Path -Parent (Split-Path -Parent $PSScriptRoot)
$Domain     = 'm3loufautoparts.com'
$TunnelName = 'm3loufautoparts'
$ApiPort    = 5110
$WebPort    = 5178

# Everything that runs lives outside the repository, so nothing secret can be committed.
$LiveRoot    = if ($env:SPAREPARTS_LIVE_ROOT) { $env:SPAREPARTS_LIVE_ROOT } else { 'D:\Ralph\SpareParts-live' }
$ApiDir      = Join-Path $LiveRoot 'api'
$WebDir      = Join-Path $LiveRoot 'web'
$LogDir      = Join-Path $LiveRoot 'logs'
$SecretsFile = Join-Path $LiveRoot 'secrets.json'
$PidFile     = Join-Path $LiveRoot 'running.json'
$TunnelFile  = Join-Path $LiveRoot 'tunnel.yml'

$ConnectionString = 'Server=localhost;Database=SparePartsDb;Trusted_Connection=True;TrustServerCertificate=True;'

function Get-CloudflaredPath {
    $command = Get-Command cloudflared -ErrorAction SilentlyContinue
    if ($command) { return $command.Source }
    foreach ($candidate in 'C:\Program Files\cloudflared\cloudflared.exe', 'C:\Program Files (x86)\cloudflared\cloudflared.exe') {
        if (Test-Path $candidate) { return $candidate }
    }
    throw 'cloudflared is not installed. Install it with: winget install --id Cloudflare.cloudflared -e'
}

function Import-BCrypt {
    $dll = Join-Path $ApiDir 'BCrypt.Net-Next.dll'
    if (-not (Test-Path $dll)) { throw 'The site is not published yet. Run publish-site.ps1 first.' }
    Add-Type -Path $dll
}

# Returns the active accounts that still use the default password written in database/schema.sql.
function Get-DefaultPasswordAccounts {
    Import-BCrypt
    $match = Select-String -Path (Join-Path $RepoRoot 'database\schema.sql') -Pattern 'BCrypt of "([^"]+)"' | Select-Object -First 1
    if (-not $match) { throw 'Could not find the default password in database\schema.sql, so accounts cannot be checked.' }
    $default = $match.Matches[0].Groups[1].Value

    $connection = [System.Data.SqlClient.SqlConnection]::new($ConnectionString)
    $connection.Open()
    try {
        $command = $connection.CreateCommand()
        $command.CommandText = 'SELECT Username, PasswordHash FROM dbo.Users WHERE IsActive = 1'
        $reader = $command.ExecuteReader()
        $weak = @()
        while ($reader.Read()) {
            if ($reader.IsDBNull(1)) { continue }
            $matches = $false
            try { $matches = [BCrypt.Net.BCrypt]::Verify($default, $reader.GetString(1)) } catch { $matches = $false }
            if ($matches) { $weak += $reader.GetString(0) }
        }
        return , $weak
    }
    finally { $connection.Dispose() }
}

function Wait-Healthy([string] $Url, [string] $Name) {
    for ($i = 0; $i -lt 60; $i++) {
        try { if ((Invoke-RestMethod -Uri $Url -TimeoutSec 5).status -eq 'ok') { return } } catch { }
        Start-Sleep -Seconds 1
    }
    throw "$Name did not become healthy. See the files in $LogDir."
}
