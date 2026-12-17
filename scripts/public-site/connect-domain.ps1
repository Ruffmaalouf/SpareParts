<#
.SYNOPSIS
    One-time step: links this PC to m3loufautoparts.com through a free Cloudflare Tunnel.
    Opens the browser so you can sign in to Cloudflare and choose the domain. Does not start the site.
#>
. "$PSScriptRoot\site-common.ps1"
$cloudflared = Get-CloudflaredPath
$home_ = Join-Path $HOME '.cloudflared'

if (-not (Test-Path (Join-Path $home_ 'cert.pem'))) {
    & $cloudflared tunnel login
    if ($LASTEXITCODE -ne 0) { throw 'Cloudflare sign-in did not finish.' }
}

function Get-TunnelId {
    $list = & $cloudflared tunnel list --name $TunnelName --output json | ConvertFrom-Json
    if ($list) { return @($list)[0].id }
}
$id = Get-TunnelId
if (-not $id) {
    & $cloudflared tunnel create $TunnelName
    if ($LASTEXITCODE -ne 0) { throw 'The tunnel could not be created.' }
    $id = Get-TunnelId
}
$credentials = Join-Path $home_ "$id.json"
if (-not (Test-Path $credentials)) { throw "The tunnel exists but its key file is not on this PC ($credentials)." }

# Never overwrites an existing DNS record: cloudflared refuses, and this script stops.
foreach ($name in "www.$Domain", $Domain) {
    & $cloudflared tunnel route dns $id $name
    if ($LASTEXITCODE -ne 0) { throw "Could not point $name at the tunnel." }
}

$rules = foreach ($name in "www.$Domain", $Domain) {
    "  - hostname: $name"
    "    path: ^/(api|hubs)/"
    "    service: http://127.0.0.1:$ApiPort"
    "  - hostname: $name"
    "    service: http://127.0.0.1:$WebPort"
}
@("tunnel: $id", "credentials-file: $credentials", 'ingress:') + $rules + '  - service: http_status:404' |
    Set-Content -Path $TunnelFile -Encoding utf8
& $cloudflared tunnel --config $TunnelFile ingress validate
if ($LASTEXITCODE -ne 0) { throw 'The tunnel settings are not valid.' }
Write-Output "Connected. Start the site with start-site.ps1."
