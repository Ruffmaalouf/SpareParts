<#
.SYNOPSIS
    Builds the production copy of the API and website into the live folder (D:\Ralph\SpareParts-live).
    Stop the site first (stop-site.ps1). Changes nothing in the repository or the database.
#>
. "$PSScriptRoot\site-common.ps1"

if (Test-Path $PidFile) { throw 'The site is running. Run stop-site.ps1 first.' }
New-Item -ItemType Directory -Force -Path $LiveRoot, $LogDir | Out-Null

foreach ($item in @(
        @{ Project = 'src\SpareParts.Api\SpareParts.Api.csproj'; Output = $ApiDir },
        @{ Project = 'src\SpareParts.Web.React\SpareParts.Web.React.csproj'; Output = $WebDir })) {
    & dotnet publish (Join-Path $RepoRoot $item.Project) -c Release -o $item.Output --nologo -v q
    if ($LASTEXITCODE -ne 0) { throw "Publishing $($item.Project) failed." }
}

# The website and API share one address, so the site always calls the address it was opened on.
Set-Content -Path (Join-Path $WebDir 'wwwroot\config.js') -Encoding utf8 -Value @'
window.SparePartsWebConfig = {
  defaultApiBaseUrl: window.location.origin,
  googleClientId: "",
  facebookAppId: ""
};
'@

# Sign-in tokens are signed with a random key that exists only on this PC.
if (-not (Test-Path $SecretsFile)) {
    $bytes = [System.Security.Cryptography.RandomNumberGenerator]::GetBytes(64)
    @{ JwtSecret = [Convert]::ToBase64String($bytes) } | ConvertTo-Json | Set-Content -Path $SecretsFile -Encoding utf8
    & icacls $SecretsFile /inheritance:r /grant:r "$([System.Security.Principal.WindowsIdentity]::GetCurrent().Name):F" | Out-Null
    if ($LASTEXITCODE -ne 0) { throw "Could not restrict access to $SecretsFile." }
}
Write-Output "Published to $LiveRoot."
