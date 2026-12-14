param(
    [string]$UnityPath = "",
    [switch]$Build,
    [switch]$SkipPlayMode
)
$ErrorActionPreference = "Stop"
$projectPath = Split-Path -Parent $PSScriptRoot
if ([string]::IsNullOrWhiteSpace($UnityPath)) {
    $UnityPath = Join-Path ${env:ProgramFiles} "Unity\Hub\Editor\6000.5.10f1\Editor\Unity.exe"
}
if (-not (Test-Path -LiteralPath $UnityPath)) {
    throw "No se encontro Unity. Usa -UnityPath con la ruta de Unity.exe 6000.5.10f1."
}
$resultsPath = Join-Path $projectPath "TestResults"
New-Item -ItemType Directory -Path $resultsPath -Force | Out-Null
function Invoke-UnityStep([string[]]$stepArguments, [string]$logName) {
    $logPath = Join-Path $resultsPath $logName
    & $UnityPath -batchmode -nographics -projectPath $projectPath -logFile $logPath @stepArguments
    if ($LASTEXITCODE -ne 0) { throw "Unity fallo. Revisa $logPath" }
}
function Assert-TestResults([string]$xmlPath) {
    if (-not (Test-Path -LiteralPath $xmlPath)) { throw "Unity no genero resultados: $xmlPath" }
    [xml]$document = Get-Content -LiteralPath $xmlPath -Raw
    $run = $document.SelectSingleNode("/test-run")
    if ($null -eq $run -or $run.GetAttribute("result") -ne "Passed" -or [int]$run.GetAttribute("failed") -gt 0) {
        throw "Hay pruebas sin aprobar. Revisa $xmlPath"
    }
    $testCount = $run.GetAttribute("total")
    if ([string]::IsNullOrWhiteSpace($testCount)) { $testCount = $run.GetAttribute("testcasecount") }
    if ([string]::IsNullOrWhiteSpace($testCount) -or [int]$testCount -lt 1) {
        throw "No se descubrieron pruebas. Revisa los ensamblados de Test Runner y $xmlPath"
    }
}
Write-Host "Cierra este proyecto en Unity antes de usar el script."
Write-Host "1/3 Verificando escena, referencias y catalogos..."
Invoke-UnityStep -stepArguments @("-quit", "-executeMethod", "RobotSurvivor.EditorTools.ReleaseTools.ValidateBatch") -logName "01_Validacion.log"
Write-Host "2/3 Ejecutando EditMode..."
$editXml = Join-Path $resultsPath "EditMode.xml"
Invoke-UnityStep -stepArguments @("-runTests", "-testPlatform", "EditMode", "-testResults", $editXml) -logName "02_EditMode.log"
Assert-TestResults $editXml
if (-not $SkipPlayMode) {
    Write-Host "3/3 Ejecutando PlayMode: campana, derrota, XP, computadoras, paredes y presupuestos..."
    $playXml = Join-Path $resultsPath "PlayMode.xml"
    Invoke-UnityStep -stepArguments @("-runTests", "-testPlatform", "PlayMode", "-testResults", $playXml) -logName "03_PlayMode.log"
    Assert-TestResults $playXml
}
if ($Build) {
    if ($SkipPlayMode) { throw "Para entregar un ejecutable ejecuta tambien PlayMode; elimina -SkipPlayMode." }
    Write-Host "Generando Windows de 64 bits..."
    Invoke-UnityStep -stepArguments @("-quit", "-executeMethod", "RobotSurvivor.EditorTools.ReleaseTools.BuildWindows") -logName "04_BuildWindows.log"
    $windowsDir = Join-Path $projectPath "Builds\Windows"
    $archive = Join-Path $projectPath "Builds\RobotSurvivor_Windows.zip"
    Compress-Archive -Path (Join-Path $windowsDir "*") -DestinationPath $archive -Force
    Write-Host "Entrega completa: $archive"
}
Write-Host "Comprobaciones terminadas. Resultados: $resultsPath"
