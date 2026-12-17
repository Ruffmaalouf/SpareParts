<#
.SYNOPSIS
    Loads finished per-car parts-catalog files (UC-<id>-<VIN>.csv, written by the catcar-*.js
    pullers) into dbo.UsedCarCatalogParts.

.DESCRIPTION
    Only the cars named in -CarIds are loaded, so name a car only once its pull has printed its
    FINISHED line (earlier files are partial trial samples).
    For each car the script checks that the car exists, that the VIN in the file name matches the
    VIN stored on the car, and that the car has no catalog rows yet. A car that already has rows is
    skipped, never replaced. Each car is loaded in its own transaction.

    The table is created by UsedCarCatalogPartsMigration when the API starts. Connects with the
    current Windows login; no password is used or stored.

.EXAMPLE
    pwsh scripts/catalog/load-catalog-parts.ps1 -Folder D:\Ralph\SpareParts-catalog -CarIds 1,2,3
#>
param(
    [Parameter(Mandatory)] [string] $Folder,
    [Parameter(Mandatory)] [int[]] $CarIds,
    [string] $Server = 'localhost',
    [string] $Database = 'SparePartsDb'
)

$ErrorActionPreference = 'Stop'

# CSV column -> table column
$columnMap = [ordered]@{
    UsedCarId       = 'UsedCarId'
    Brand           = 'Brand'
    Model           = 'CatalogModel'
    GroupCode       = 'GroupCode'
    GroupName       = 'GroupName'
    DiagramCode     = 'DiagramCode'
    DiagramName     = 'DiagramName'
    Position        = 'Position'
    PartName        = 'PartName'
    PartNumber      = 'PartNumber'
    Quantity        = 'Quantity'
    ProductionDate  = 'ProductionDate'
    Comment         = 'Comment'
    DiagramImageUrl = 'DiagramImageUrl'
}

$connection = [System.Data.SqlClient.SqlConnection]::new(
    "Server=$Server;Database=$Database;Integrated Security=True;TrustServerCertificate=True")
$connection.Open()
try {
    function Get-Scalar([string] $sql, [hashtable] $parameters, $transaction = $null) {
        $command = $connection.CreateCommand()
        $command.CommandText = $sql
        if ($transaction) { $command.Transaction = $transaction }
        foreach ($name in $parameters.Keys) { [void] $command.Parameters.AddWithValue("@$name", $parameters[$name]) }
        return $command.ExecuteScalar()
    }

    if ((Get-Scalar "SELECT OBJECT_ID('dbo.UsedCarCatalogParts', 'U')" @{}) -is [System.DBNull]) {
        throw 'dbo.UsedCarCatalogParts does not exist yet. Start the API once so UsedCarCatalogPartsMigration creates it.'
    }

    $loadedCars = 0
    $loadedRows = 0
    foreach ($carId in $CarIds) {
        $files = @(Get-ChildItem -Path $Folder -Filter "UC-$carId-*.csv")
        if ($files.Count -ne 1) {
            Write-Output "UC-${carId}: expected one file UC-$carId-<VIN>.csv in $Folder, found $($files.Count). Skipped."
            continue
        }
        $fileVin = $files[0].BaseName.Substring("UC-$carId-".Length)

        $storedVin = Get-Scalar 'SELECT VinNumber FROM dbo.UsedCars WHERE Id = @id' @{ id = $carId }
        if ($null -eq $storedVin) {
            Write-Output "UC-${carId}: no such used car. Skipped."
            continue
        }
        if ($storedVin -is [System.DBNull] -or $storedVin -ne $fileVin) {
            Write-Output "UC-${carId}: the file is for VIN $fileVin but the car's stored VIN differs. Skipped."
            continue
        }
        $existing = Get-Scalar 'SELECT COUNT(*) FROM dbo.UsedCarCatalogParts WHERE UsedCarId = @id' @{ id = $carId }
        if ($existing -gt 0) {
            Write-Output "UC-${carId}: already has $existing catalog rows. Skipped."
            continue
        }

        $rows = @(Import-Csv -Path $files[0].FullName -Encoding UTF8)
        $table = [System.Data.DataTable]::new()
        foreach ($csvColumn in $columnMap.Keys) {
            $type = if ($csvColumn -eq 'UsedCarId') { [int] } else { [string] }
            [void] $table.Columns.Add($columnMap[$csvColumn], $type)
        }
        foreach ($row in $rows) {
            if ([int] $row.UsedCarId -ne $carId -or $row.Vin -ne $fileVin) {
                throw "UC-${carId}: a row in $($files[0].Name) belongs to another car ($($row.UsedCarId) / $($row.Vin))."
            }
            $record = $table.NewRow()
            foreach ($csvColumn in $columnMap.Keys) {
                $value = $row.$csvColumn
                $record[$columnMap[$csvColumn]] = if ([string]::IsNullOrEmpty($value)) { [System.DBNull]::Value } else { $value }
            }
            $table.Rows.Add($record)
        }

        $transaction = $connection.BeginTransaction()
        try {
            $bulk = [System.Data.SqlClient.SqlBulkCopy]::new($connection, [System.Data.SqlClient.SqlBulkCopyOptions]::CheckConstraints, $transaction)
            $bulk.DestinationTableName = 'dbo.UsedCarCatalogParts'
            $bulk.BulkCopyTimeout = 300
            foreach ($column in $table.Columns) { [void] $bulk.ColumnMappings.Add($column.ColumnName, $column.ColumnName) }
            $bulk.WriteToServer($table)
            $inserted = Get-Scalar 'SELECT COUNT(*) FROM dbo.UsedCarCatalogParts WHERE UsedCarId = @id' @{ id = $carId } $transaction
            if ($inserted -ne $rows.Count) { throw "UC-${carId}: file has $($rows.Count) rows but $inserted were written." }
            $transaction.Commit()
        }
        catch {
            $transaction.Rollback()
            throw
        }
        $loadedCars++
        $loadedRows += $rows.Count
        Write-Output "UC-${carId}: loaded $($rows.Count) catalog rows from $($files[0].Name)."
    }
    Write-Output "Done: $loadedRows rows loaded for $loadedCars car(s)."
}
finally {
    $connection.Dispose()
}
