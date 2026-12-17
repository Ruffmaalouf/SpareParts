<#
.SYNOPSIS
    Replaces every row of dbo.Parts with the real manufacturer parts of the named cars
    (dbo.UsedCarCatalogParts) and points the parts that were already sold at their new rows.

.DESCRIPTION
    One new part is created per car and part number. Everything runs in one transaction:
      1. the new parts are inserted (no price yet, pricing status NeedsExpectedPrice);
      2. sold invoice lines, their stock row and their stock history move to the new part named in
         -SoldLinksFile. Invoice quantities, prices and accounting entries are not touched;
      3. all old parts are deleted, with their stock, stock history, photos and enrichment rows;
      4. opening stock and an opening stock movement are written for the new parts.
    Any failed check rolls everything back.

    Without -Apply it is a rehearsal: the work is done, checked, reported and rolled back.
    With -Apply a verified backup is taken first, then the work is committed.
    With -AddOnly nothing is deleted or relinked: only missing parts of the named cars are added.
    Use that for cars whose catalog finishes later.

    Connects with the current Windows login; no password is used or stored.

.EXAMPLE
    pwsh scripts/catalog/replace-parts-with-catalog.ps1 -CarIds 1,2,3 -SoldLinksFile D:\links.csv -Database SparePartsDb_Rehearsal
#>
param(
    [Parameter(Mandatory)] [int[]] $CarIds,
    [string] $SoldLinksFile,
    [string] $Server = 'localhost',
    [string] $Database = 'SparePartsDb',
    [int] $WarehouseId = 1,
    [switch] $AddOnly,
    [switch] $Apply
)

$ErrorActionPreference = 'Stop'
if (-not $AddOnly -and -not $SoldLinksFile) { throw 'Give -SoldLinksFile, or -AddOnly to only add parts.' }

$keepUpper = [System.Collections.Generic.HashSet[string]]::new([string[]] @(
    'ABS', 'A/C', 'AC', 'ECU', 'LED', 'USB', 'GPS', 'DSC', 'DXC', 'CD', 'DVD', 'TV', 'LH', 'RH', 'OBD', 'SRS',
    'EGR', 'ESP', 'ASR', 'CVT', 'AWD', '4WD', '2WD', 'RDC', 'PDC', 'TPMS', 'HVAC', 'EPS', 'MAF', 'PCV', 'VIN', 'DX', 'EX', 'LX'))

# Same rule as PartsCatalogText.TidyName on the Parts Catalog screens.
function Format-CatalogName([string] $value) {
    $text = "$value".Trim()
    if ($text.Length -eq 0 -or $text -cne $text.ToUpperInvariant() -or $text -cnotmatch '[A-Z]{4,}') { return $text }
    $state = @{ First = $true }
    return [regex]::Replace($text, '[A-Z0-9/]+', {
        param($match)
        $token = $match.Value
        if ($keepUpper.Contains($token) -or $token -match '\d') { $state.First = $false; return $token }
        $lower = $token.ToLowerInvariant()
        $result = if ($state.First) { $lower.Substring(0, 1).ToUpperInvariant() + $lower.Substring(1) } else { $lower }
        $state.First = $false
        return $result
    })
}

# First match wins. Ids are the shop's existing dbo.Categories rows.
$categoryRules = @(
    @('intake and exhaust|engine suspension|engine and gearbox suspension|engine/trans', 1),
    @('seat ?belt|air ?bag|restraint', 28),
    @('brake|\babs\b|pedal', 3),
    @('exhaust|emission|catalytic', 23),
    @('fuel', 24),
    @('radiator|cooling|coolant|heat|air condition|a/c|ventilation', 20),
    @('steering', 29),
    @('wheel|tire|\brim\b', 30),
    @('lamp|light', 27),
    @('transmission|gearbox|gearshift|clutch|trans oil', 2),
    @('propeller|drive ?shaft|transfer|drive axle|differential|power train', 22),
    @('suspension|spring|axle|shock absorber', 4),
    @('glass|mirror|window|windshield|glazing', 25),
    @('door.*trim|trim.*door|seat|trim|interior|uphols|carpet|console|instrument panel|dash|lining|panelling|internal', 26),
    @('door', 21),
    @('electr|wiring|cable|battery|audio|navigation|communication|distance|instrument|alternator|radio|cruise', 5),
    @('engine|cylinder|air intake|air cleaner|vacuum|lubric', 1),
    @('aux\.materials', 8)
)
$mixedGroups = 'vehicle trim|bodywork|miscellaneous|steering,brake,suspension|electrical equipments,exhaust,heater|exhaust & cooling|seat & seat belt|body|chassis|accessories|equipment|inspection|service|literature|retrofitting|engine/trans'
$categoryCache = @{}
function Get-CategoryId([string] $group, [string] $diagram, [string] $partName) {
    if ($partName -match '\bfilter\b|^element, (air )?cleaner' -and
        $partName -notmatch 'housing|bracket|bolt|screw|cover|clamp|hose|pipe|cap|gasket|seal|nut|support|case|holder') { return 7 }
    $key = "$group|$diagram"
    if (-not $categoryCache.ContainsKey($key)) {
        $texts = if ($group -match $mixedGroups) { @($diagram, $group) } else { @($group, $diagram) }
        $found = 6
        :search foreach ($text in $texts) {
            foreach ($rule in $categoryRules) { if ($text -match $rule[0]) { $found = $rule[1]; break search } }
        }
        $categoryCache[$key] = $found
    }
    return $categoryCache[$key]
}

$connection = [System.Data.SqlClient.SqlConnection]::new(
    "Server=$Server;Database=$Database;Integrated Security=True;TrustServerCertificate=True")
$connection.Open()
$script:transaction = $null
function New-Command([string] $sql, [hashtable] $parameters = @{}) {
    $command = $connection.CreateCommand()
    $command.CommandText = $sql
    $command.CommandTimeout = 600
    if ($script:transaction) { $command.Transaction = $script:transaction }
    foreach ($name in $parameters.Keys) { [void] $command.Parameters.AddWithValue("@$name", $parameters[$name]) }
    return $command
}
function Get-Scalar([string] $sql, [hashtable] $parameters = @{}) { (New-Command $sql $parameters).ExecuteScalar() }
function Invoke-Sql([string] $sql, [hashtable] $parameters = @{}) { (New-Command $sql $parameters).ExecuteNonQuery() }
function Get-Rows([string] $sql, [hashtable] $parameters = @{}) {
    $table = [System.Data.DataTable]::new()
    [void] [System.Data.SqlClient.SqlDataAdapter]::new((New-Command $sql $parameters)).Fill($table)
    return , $table
}
function Assert-Zero([string] $what, [string] $sql) {
    $count = Get-Scalar $sql
    if ($count -ne 0) { throw "Check failed, nothing was changed: $count $what." }
}
function Write-BulkRows([System.Data.DataTable] $table, [string] $destination) {
    $bulk = [System.Data.SqlClient.SqlBulkCopy]::new($connection, [System.Data.SqlClient.SqlBulkCopyOptions]::Default, $script:transaction)
    $bulk.DestinationTableName = $destination
    $bulk.BulkCopyTimeout = 600
    foreach ($column in $table.Columns) { [void] $bulk.ColumnMappings.Add($column.ColumnName, $column.ColumnName) }
    $bulk.WriteToServer($table)
}

try {
    $carList = ($CarIds | Sort-Object -Unique) -join ','

    # --- Build one new part per car and part number -------------------------------------------
    $lines = Get-Rows @"
SELECT Id, UsedCarId, GroupName, DiagramName, Position, PartName, PartNumber, Quantity, ProductionDate, Comment
FROM dbo.UsedCarCatalogParts WHERE UsedCarId IN ($carList) ORDER BY UsedCarId, Id;
"@
    # Part names start with the car, like every part the shop already had ("2004 Honda Civic DX ...").
    $carNames = @{}
    $cars = Get-Rows "SELECT uc.Id, CONCAT(uc.ModelYear, N' ', cb.Name, N' ', cm.Name) AS CarName FROM dbo.UsedCars uc INNER JOIN dbo.CarModels cm ON cm.Id = uc.CarModelId INNER JOIN dbo.CarBrands cb ON cb.Id = cm.CarBrandId WHERE uc.Id IN ($carList);"
    foreach ($car in $cars.Rows) { $carNames[[int] $car.Id] = "$($car.CarName)".Trim() }
    $groups = [System.Collections.Specialized.OrderedDictionary]::new([StringComparer]::OrdinalIgnoreCase)
    foreach ($line in $lines.Rows) {
        $key = "$($line.UsedCarId)|$($line.PartNumber)"
        if (-not $groups.Contains($key)) { $groups[$key] = [System.Collections.Generic.List[object]]::new() }
        $groups[$key].Add($line)
    }

    $new = [System.Data.DataTable]::new()
    foreach ($column in @(@('UsedCarId', [int]), @('PartNumber', [string]), @('InternalCode', [string]), @('Name', [string]),
            @('CategoryId', [int]), @('Notes', [string]), @('OpeningStock', [int]))) {
        [void] $new.Columns.Add($column[0], $column[1])
    }
    foreach ($key in $groups.Keys) {
        $places = $groups[$key]
        $first = $places[0]
        $carId = [int] $first.UsedCarId
        $group = Format-CatalogName "$($first.GroupName)".Replace("\'", "'")
        $diagram = Format-CatalogName "$($first.DiagramName)".Replace("\'", "'")
        $name = Format-CatalogName "$($places | ForEach-Object { "$($_.PartName)" } | Where-Object { $_ } | Select-Object -First 1)"
        if (-not $name) { $name = "$diagram part" }

        $segments = @($places | ForEach-Object { "$($_.Comment)" -split ';' } | ForEach-Object { $_.Trim() } | Where-Object { $_ } | Select-Object -Unique)
        $sides = @($segments | Where-Object { $_ -match '^(left|right)$' } | ForEach-Object { $_.ToLowerInvariant() } | Select-Object -Unique)
        if ($sides.Count -eq 1 -and $name -notmatch '\b(left|right)\b') { $name = "$name, $($sides[0])" }

        $name = "$($carNames[$carId]) $name".Trim()

        # An old number counts as stock only when the number that replaced it is not listed too.
        $opening = 1
        $numeric = 0
        foreach ($place in $places) { $q = 0; if ([int]::TryParse("$($place.Quantity)", [ref] $q) -and $q -gt $numeric) { $numeric = $q } }
        if ($numeric -ge 1 -and $numeric -le 50) { $opening = $numeric }
        $replacements = @($segments | Where-Object { $_ -match '^Replaced by\s+([A-Z]?\s?[\d ]{5,}\d)' } | ForEach-Object { ([regex]::Match($_, '^Replaced by\s+([A-Z]?\s?[\d ]{5,}\d)', 'IgnoreCase').Groups[1].Value) -replace ' ', '' })
        if ($replacements | Where-Object { $groups.Contains("$carId|$_") }) { $opening = 0 }

        $built = "$($first.ProductionDate)".Trim()
        if ($built -match '^-\s*\S') { $built = 'until ' + $built.Trim(' ', '-') }
        elseif ($built -match '\S\s*-$' ) { $built = 'from ' + $built.Trim(' ', '-') }
        else { $built = $built.Trim(' ', '-') }
        $notes = "Manufacturer catalog: $group > $diagram, position $($first.Position)."
        if ($places.Count -gt 1) { $notes += " Listed in $($places.Count) places." }
        if ($built) { $notes += " Built $built." }
        $details = @($segments | Where-Object { $_ -notmatch '^(left|right)$|^Footnotes' })
        if ($details.Count) { $notes += ' ' + ($details -join '; ') + '.' }

        $row = $new.NewRow()
        $row.UsedCarId = $carId
        $row.PartNumber = "$($first.PartNumber)"
        $row.InternalCode = 'UC{0:0000}-{1}' -f $carId, $first.PartNumber
        $row.Name = if ($name.Length -gt 200) { $name.Substring(0, 200) } else { $name }
        $row.CategoryId = Get-CategoryId "$($first.GroupName)" "$($first.DiagramName)" "$($first.PartName)"
        $row.Notes = if ($notes.Length -gt 450) { $notes.Substring(0, 447) + '...' } else { $notes }
        $row.OpeningStock = $opening
        $new.Rows.Add($row)
    }
    Write-Output "$($lines.Rows.Count) catalog lines -> $($new.Rows.Count) different parts for $(@($CarIds | Select-Object -Unique).Count) car(s)."
    foreach ($carId in ($CarIds | Sort-Object -Unique)) {
        if (-not ($new.Select("UsedCarId = $carId"))) { throw "UC-$carId has no catalog rows. Load its catalog first." }
    }

    # --- Backup before a real run -------------------------------------------------------------
    if ($Apply) {
        $folder = Get-Scalar "SELECT CAST(SERVERPROPERTY('InstanceDefaultBackupPath') AS nvarchar(400))"
        $backup = Join-Path $folder ('{0}_before_parts_switch_{1:yyyyMMdd_HHmmss}.bak' -f $Database, (Get-Date))
        [void] (Invoke-Sql "BACKUP DATABASE [$Database] TO DISK = @file WITH COPY_ONLY, COMPRESSION, CHECKSUM, INIT; RESTORE VERIFYONLY FROM DISK = @file WITH CHECKSUM;" @{ file = $backup })
        Write-Output "Backup taken and verified: $backup"
    }

    $script:transaction = $connection.BeginTransaction([System.Data.IsolationLevel]::Serializable)
    try {
        $invoiceCheck = "SELECT CONCAT(COUNT(*), '/', SUM(Quantity), '/', SUM(UnitPrice), '/', SUM(ISNULL(UnitCost, 0)), '/', SUM(ISNULL(LineTotal, 0))) FROM dbo.TransactionItems"
        $invoiceBefore = Get-Scalar $invoiceCheck
        $oldMaxId = Get-Scalar 'SELECT ISNULL(MAX(Id), 0) FROM dbo.Parts WITH (TABLOCKX, HOLDLOCK)'
        $oldCount = Get-Scalar 'SELECT COUNT(*) FROM dbo.Parts'

        [void] (Invoke-Sql @'
CREATE TABLE #New (UsedCarId int NOT NULL, PartNumber nvarchar(100) COLLATE DATABASE_DEFAULT NOT NULL, InternalCode nvarchar(60) COLLATE DATABASE_DEFAULT NOT NULL,
    Name nvarchar(200) COLLATE DATABASE_DEFAULT NOT NULL, CategoryId int NOT NULL, Notes nvarchar(450) COLLATE DATABASE_DEFAULT NULL, OpeningStock int NOT NULL);
CREATE TABLE #Link (OldPartId int NOT NULL PRIMARY KEY, UsedCarId int NOT NULL, NewPartNumber nvarchar(100) COLLATE DATABASE_DEFAULT NOT NULL,
    Certainty nvarchar(20) COLLATE DATABASE_DEFAULT NOT NULL, NewPartId int NULL);
'@)
        Write-BulkRows $new '#New'

        $added = Invoke-Sql @'
INSERT INTO dbo.Parts (InternalCode, Name, OEMNumber, Condition, CategoryId, CostPrice, SalePrice, Currency, MinStock, Notes, IsActive,
                       CreatedAt, CreatedByUserId, UsedCarID, PricingStatus, TenantId)
SELECT n.InternalCode, n.Name, n.PartNumber, 2, n.CategoryId, 0, 0, N'USD', 0, n.Notes, 1,
       SYSUTCDATETIME(), uc.CreatedByUserId, n.UsedCarId, N'NeedsExpectedPrice', uc.TenantId
FROM #New n
INNER JOIN dbo.UsedCars uc ON uc.Id = n.UsedCarId
WHERE NOT EXISTS (SELECT 1 FROM dbo.Parts p WHERE p.InternalCode = n.InternalCode);
'@
        Write-Output "Added $added new parts."
        if (-not $AddOnly -and $added -ne $new.Rows.Count) { throw "Expected $($new.Rows.Count) new parts but $added were added." }

        if (-not $AddOnly) {
            # --- Sold parts -> new parts ------------------------------------------------------
            $links = [System.Data.DataTable]::new()
            foreach ($column in @(@('OldPartId', [int]), @('UsedCarId', [int]), @('NewPartNumber', [string]), @('Certainty', [string]))) {
                [void] $links.Columns.Add($column[0], $column[1])
            }
            foreach ($link in (Import-Csv -Path $SoldLinksFile -Encoding UTF8)) {
                [void] $links.Rows.Add([int] $link.OldPartId, [int] $link.UsedCarId, $link.NewPartNumber, $link.Certainty)
            }
            Write-BulkRows $links '#Link'
            [void] (Invoke-Sql "UPDATE l SET NewPartId = p.Id FROM #Link l INNER JOIN dbo.Parts p ON p.UsedCarID = l.UsedCarId AND p.OEMNumber = l.NewPartNumber AND p.Id > $oldMaxId;")
            Assert-Zero 'link(s) name a part number that is not among the new parts' 'SELECT COUNT(*) FROM #Link WHERE NewPartId IS NULL'
            Assert-Zero 'link(s) share one new part' 'SELECT COUNT(*) - COUNT(DISTINCT NewPartId) FROM #Link'
            Assert-Zero 'link(s) point at another car than the sold part' 'SELECT COUNT(*) FROM #Link l LEFT JOIN dbo.Parts p ON p.Id = l.OldPartId WHERE p.Id IS NULL OR ISNULL(p.UsedCarID, -1) <> l.UsedCarId'
            Assert-Zero 'sold part(s) have no link' 'SELECT COUNT(DISTINCT ti.PartId) FROM dbo.TransactionItems ti WHERE ti.PartId IS NOT NULL AND NOT EXISTS (SELECT 1 FROM #Link l WHERE l.OldPartId = ti.PartId)'

            [void] (Invoke-Sql @'
UPDATE n
SET CostPrice = o.CostPrice,
    Notes = LEFT(CONCAT(N'Sold on ', sold.Numbers, N' as "', o.Name, N'".', CASE WHEN l.Certainty = N'Guess' THEN N' Match to be confirmed.' ELSE N'' END, N' ', n.Notes), 450)
FROM dbo.Parts n
INNER JOIN #Link l ON l.NewPartId = n.Id
INNER JOIN dbo.Parts o ON o.Id = l.OldPartId
CROSS APPLY (SELECT STRING_AGG(t.TransactionNumber, N', ') AS Numbers
             FROM dbo.TransactionItems ti INNER JOIN dbo.Transactions t ON t.Id = ti.TransactionId
             WHERE ti.PartId = l.OldPartId) sold;
'@)
            $relinked = Invoke-Sql 'UPDATE ti SET PartId = l.NewPartId FROM dbo.TransactionItems ti INNER JOIN #Link l ON l.OldPartId = ti.PartId;'
            $movedStock = Invoke-Sql 'UPDATE s SET PartId = l.NewPartId FROM dbo.Stock s INNER JOIN #Link l ON l.OldPartId = s.PartId;'
            $movedHistory = Invoke-Sql 'UPDATE m SET PartId = l.NewPartId FROM dbo.StockMovements m INNER JOIN #Link l ON l.OldPartId = m.PartId;'
            Write-Output "Linked $relinked sold invoice lines to new parts (with $movedStock stock rows and $movedHistory stock history rows)."

            # --- Delete the old parts and what belongs only to them ---------------------------
            foreach ($table in 'PartImageEnrichmentCandidates', 'PartImageEnrichment', 'PartOemEnrichment', 'PartPassportPhotos', 'Negotiations', 'StockMovements', 'Stock') {
                $deleted = Invoke-Sql "DELETE FROM dbo.$table WHERE PartId <= $oldMaxId;"
                Write-Output "Deleted $deleted rows from $table."
            }
            $deletedParts = Invoke-Sql "DELETE FROM dbo.Parts WHERE Id <= $oldMaxId;"
            Write-Output "Deleted $deletedParts old parts."
            if ($deletedParts -ne $oldCount) { throw "Expected to delete $oldCount old parts but $deletedParts were deleted." }
        }

        # --- Opening stock for the new parts --------------------------------------------------
        $stocked = Invoke-Sql @"
INSERT INTO dbo.Stock (PartId, WarehouseId, Quantity, ReservedQuantity, TenantId)
SELECT p.Id, @warehouse, n.OpeningStock, 0, p.TenantId
FROM dbo.Parts p INNER JOIN #New n ON n.InternalCode = p.InternalCode
WHERE p.Id > $oldMaxId AND NOT EXISTS (SELECT 1 FROM dbo.Stock s WHERE s.PartId = p.Id);
INSERT INTO dbo.StockMovements (PartId, WarehouseId, Quantity, MovementType, ReferenceType, ReferenceId, UnitCost, TenantId)
SELECT p.Id, @warehouse, s.Quantity, N'Adjust', N'UsedCar', p.UsedCarID, 0, p.TenantId
FROM dbo.Parts p INNER JOIN dbo.Stock s ON s.PartId = p.Id
WHERE p.Id > $oldMaxId AND s.Quantity > 0 AND NOT EXISTS (SELECT 1 FROM dbo.StockMovements m WHERE m.PartId = p.Id);
"@ @{ warehouse = $WarehouseId }
        Write-Output "Wrote $stocked opening stock and stock history rows."

        # --- Checks ---------------------------------------------------------------------------
        if ((Get-Scalar $invoiceCheck) -ne $invoiceBefore) { throw 'Invoice totals changed.' }
        Assert-Zero 'invoice line(s) point at a missing part' 'SELECT COUNT(*) FROM dbo.TransactionItems ti WHERE ti.PartId IS NOT NULL AND NOT EXISTS (SELECT 1 FROM dbo.Parts p WHERE p.Id = ti.PartId)'
        Assert-Zero 'new part(s) without exactly one stock row' "SELECT COUNT(*) FROM dbo.Parts p WHERE p.Id > $oldMaxId AND (SELECT COUNT(*) FROM dbo.Stock s WHERE s.PartId = p.Id) <> 1"
        # Sold parts are left out here: their old stock history is kept exactly as it was, gaps included.
        Assert-Zero 'new part(s) whose stock differs from their stock history' "SELECT COUNT(*) FROM dbo.Parts p WHERE p.Id > $oldMaxId AND NOT EXISTS (SELECT 1 FROM #Link l WHERE l.NewPartId = p.Id) AND (SELECT SUM(Quantity) FROM dbo.Stock s WHERE s.PartId = p.Id) <> ISNULL((SELECT SUM(Quantity) FROM dbo.StockMovements m WHERE m.PartId = p.Id), 0)"
        if (-not $AddOnly) {
            Assert-Zero 'sold part(s) still in stock' 'SELECT COUNT(*) FROM #Link l INNER JOIN dbo.Stock s ON s.PartId = l.NewPartId WHERE s.Quantity <> 0'
        }

        if ($Apply) {
            $script:transaction.Commit()
            Write-Output "DONE: $Database now has $((New-Object System.Data.SqlClient.SqlCommand('SELECT COUNT(*) FROM dbo.Parts', $connection)).ExecuteScalar()) parts."
        }
        else {
            $script:transaction.Rollback()
            Write-Output "REHEARSAL ONLY: every check passed and everything was undone. $Database is unchanged."
        }
    }
    catch {
        if ($script:transaction.Connection) { $script:transaction.Rollback() }
        throw
    }
}
finally {
    $connection.Dispose()
}
