<#
.SYNOPSIS
    Sets a new password for one account. You type it twice; it is never shown, logged or saved in clear text.
.EXAMPLE
    pwsh scripts/public-site/set-password.ps1 -Username admin
#>
param([Parameter(Mandatory)] [string] $Username)
. "$PSScriptRoot\site-common.ps1"
Import-BCrypt

$first  = ConvertFrom-SecureString (Read-Host "New password for $Username (12 characters or more)" -AsSecureString) -AsPlainText
$second = ConvertFrom-SecureString (Read-Host 'Type it again' -AsSecureString) -AsPlainText
if ($first -cne $second) { throw 'The two passwords are different. Nothing was changed.' }
if ($first.Length -lt 12) { throw 'Use at least 12 characters. Nothing was changed.' }
if ($first -cne $first.Trim()) { throw 'The password cannot start or end with a space. Nothing was changed.' }

$connection = [System.Data.SqlClient.SqlConnection]::new($ConnectionString)
$connection.Open()
try {
    $command = $connection.CreateCommand()
    $command.CommandText = 'UPDATE dbo.Users SET PasswordHash = @hash WHERE Username = @username'
    [void] $command.Parameters.AddWithValue('@hash', [BCrypt.Net.BCrypt]::HashPassword($first, 12))
    [void] $command.Parameters.AddWithValue('@username', $Username)
    if ($command.ExecuteNonQuery() -ne 1) { throw "No account named $Username. Nothing was changed." }
}
finally { $connection.Dispose() }
Write-Output "Password changed for $Username."
