# Creates a dated source backup beside the project. Close Unity before running.
$ErrorActionPreference = 'Stop'
$projectDirectory = Split-Path -Parent $PSScriptRoot
$destinationDirectory = Split-Path -Parent $projectDirectory
$backupName = 'RobotSurvivor_Respaldo_' + (Get-Date -Format 'yyyyMMdd_HHmmss_fff') + '.zip'
$backupPath = Join-Path $destinationDirectory $backupName
$includedItems = @('Assets', 'Packages', 'ProjectSettings', 'Docs', 'Tools', 'LEEME_PRIMERO.md', '.gitignore', '.gitattributes')
$sourcePaths = @()
foreach ($item in $includedItems) {
    $sourcePath = Join-Path $projectDirectory $item
    if (Test-Path -LiteralPath $sourcePath) {
        $sourcePaths += $sourcePath
    }
}
if ($sourcePaths.Count -eq 0) {
    throw 'No se encontraron los archivos del proyecto.'
}
Compress-Archive -LiteralPath $sourcePaths -DestinationPath $backupPath -CompressionLevel Optimal
Write-Host ('Respaldo creado: ' + $backupPath)
