<#
.SYNOPSIS
    Starts the production API and website, then opens them to the internet at https://www.m3loufautoparts.com.
.PARAMETER LocalOnly
    Starts the API and website on this PC only, without the tunnel (for testing).
#>
param([switch] $LocalOnly)
. "$PSScriptRoot\site-common.ps1"

if (Test-Path $PidFile) { throw 'The site is already running. Run stop-site.ps1 first.' }
if (-not (Test-Path $SecretsFile)) { throw 'Run publish-site.ps1 first.' }

if (-not $LocalOnly) {
    if (-not (Test-Path $TunnelFile)) { throw 'Run connect-domain.ps1 first.' }
    $weak = Get-DefaultPasswordAccounts
    if ($weak.Count -gt 0) {
        throw "Not going online: these accounts still use the default password: $($weak -join ', '). Change each with set-password.ps1."
    }
}

$started = [ordered]@{}
function Start-Part([string] $Name, [string] $File, [string[]] $Arguments, [string] $Folder, [hashtable] $Variables) {
    $old = @{}
    foreach ($key in $Variables.Keys) { $old[$key] = [Environment]::GetEnvironmentVariable($key); [Environment]::SetEnvironmentVariable($key, $Variables[$key]) }
    try {
        $process = Start-Process -FilePath $File -ArgumentList $Arguments -WorkingDirectory $Folder -WindowStyle Hidden -PassThru `
            -RedirectStandardOutput (Join-Path $LogDir "$Name.log") -RedirectStandardError (Join-Path $LogDir "$Name.err.log")
    }
    finally { foreach ($key in $old.Keys) { [Environment]::SetEnvironmentVariable($key, $old[$key]) } }
    $started[$Name] = @{ Id = $process.Id; Started = $process.StartTime.ToString('o') }
    $started | ConvertTo-Json | Set-Content -Path $PidFile -Encoding utf8
}

try {
    $api = @{
        ASPNETCORE_ENVIRONMENT               = 'Production'
        Jwt__Secret                          = (Get-Content $SecretsFile -Raw | ConvertFrom-Json).JwtSecret
        ConnectionStrings__DefaultConnection = $ConnectionString
    }
    # Known fault: this background job fails for every car twice a minute (missing column IsActive) and
    # would add about 170 MB of log a day. Its warnings are left out here until the job is fixed.
    $api['Logging__LogLevel__SpareParts.Api.Notifications.IntakeTeardownAgentHostedService'] = 'Error'
    # appsettings.json lists seven localhost origins for development; replace every one of them.
    foreach ($i in 0..6) { $api["Cors__AllowedOrigins__$i"] = if ($i % 2) { "https://$Domain" } else { "https://www.$Domain" } }

    Start-Part 'api' (Join-Path $ApiDir 'SpareParts.Api.exe') @('--urls', "http://127.0.0.1:$ApiPort") $ApiDir $api
    Wait-Healthy "http://127.0.0.1:$ApiPort/api/health" 'The API'
    Start-Part 'web' (Join-Path $WebDir 'SpareParts.Web.React.exe') @('--urls', "http://127.0.0.1:$WebPort") $WebDir @{ ASPNETCORE_ENVIRONMENT = 'Production' }
    Wait-Healthy "http://127.0.0.1:$WebPort/health" 'The website'

    if ($LocalOnly) { Write-Output "Running on this PC only: API port $ApiPort, website port $WebPort."; return }
    Start-Part 'tunnel' (Get-CloudflaredPath) @('tunnel', '--config', "`"$TunnelFile`"", '--no-autoupdate', 'run') $LiveRoot @{}
    Wait-Healthy "https://www.$Domain/api/health" "https://www.$Domain"
    Write-Output "Online: https://www.$Domain"
}
catch {
    & "$PSScriptRoot\stop-site.ps1"
    throw
}
