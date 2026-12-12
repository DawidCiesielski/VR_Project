$ErrorActionPreference = 'Stop'
$unity = 'C:\Program Files\Unity\Hub\Editor\6000.6.2f1\Editor\Unity.exe'
$proj = 'C:\Users\dawid\My project (2)'
$stamp = Get-Date -Format 'HHmmss'
$slog = Join-Path $env:TEMP "runner_setup_$stamp.log"
$plog = Join-Path $env:TEMP "runner_play_$stamp.log"

function Quote-Arg([string]$value) {
    if ($value -match '\s') { return '"' + $value + '"' }
    return $value
}

function Invoke-Unity([string[]]$unityArgs, [string]$logPath, [int]$timeoutMs) {
    $argLine = ($unityArgs | ForEach-Object { Quote-Arg $_ }) -join ' '
    Write-Host "ARGS: $argLine"
    $psi = New-Object System.Diagnostics.ProcessStartInfo
    $psi.FileName = $unity
    $psi.Arguments = $argLine
    $psi.UseShellExecute = $false
    $psi.CreateNoWindow = $true
    $p = [System.Diagnostics.Process]::Start($psi)
    if (-not $p.WaitForExit($timeoutMs)) {
        try { $p.Kill() } catch {}
        throw "Unity timed out after $($timeoutMs / 1000)s"
    }
    return $p.ExitCode
}

Get-Process | Where-Object { $_.ProcessName -eq 'Unity' -or $_.ProcessName -eq 'unity' } |
    Stop-Process -Force -ErrorAction SilentlyContinue
Start-Sleep -Seconds 2
Remove-Item (Join-Path $proj 'Temp\UnityLockfile') -Force -ErrorAction SilentlyContinue
Remove-Item (Join-Path $env:TEMP 'RunnerPlaytest\*') -Force -ErrorAction SilentlyContinue

Write-Host '=== SETUP ==='
$setupCode = Invoke-Unity @(
    '-batchmode', '-quit',
    '-projectPath', $proj,
    '-executeMethod', 'EndlessRunner.EditorTools.RunnerSetup.SetupRunnerScene',
    '-logFile', $slog
) $slog 600000
Write-Host "Setup exit: $setupCode"
Select-String -Path $slog -Pattern 'Endless Runner|Scene ready|error CS|Exception|Couldn' | ForEach-Object { $_.Line }
if ($setupCode -ne 0) { Get-Content $slog -Tail 40; exit $setupCode }

Write-Host '=== SMOKE PLAYTEST ==='
$playCode = Invoke-Unity @(
    '-batchmode',
    '-projectPath', $proj,
    '-executeMethod', 'EndlessRunner.EditorTools.Playtest.RunnerPlaytest.Run',
    '-logFile', $plog
) $plog 300000
Write-Host "Playtest exit: $playCode"

$report = Join-Path $env:TEMP 'RunnerPlaytest\report.txt'
if (Test-Path $report) {
    Get-Content $report
} elseif (Test-Path $plog) {
    Write-Host 'No report — log tail:'
    Get-Content $plog -Tail 80
}
exit $playCode
