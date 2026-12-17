<#
.SYNOPSIS
    Takes the site offline: stops only the programs that start-site.ps1 started.
#>
. "$PSScriptRoot\site-common.ps1"
if (-not (Test-Path $PidFile)) { Write-Output 'The site is not running.'; return }
$parts = Get-Content $PidFile -Raw | ConvertFrom-Json -AsHashtable -DateKind String
foreach ($name in 'tunnel', 'web', 'api') {
    if (-not $parts.ContainsKey($name)) { continue }
    $process = Get-Process -Id $parts[$name].Id -ErrorAction SilentlyContinue
    # Windows can reuse a process number, so the start time must match too.
    if ($process -and $process.StartTime.ToString('o') -eq $parts[$name].Started) {
        Stop-Process -Id $process.Id -Force -Confirm:$false
        $process.WaitForExit(10000) | Out-Null
        Write-Output "Stopped $name."
    }
}
Remove-Item -LiteralPath $PidFile -Force
