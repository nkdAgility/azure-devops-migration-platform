# The real-system proof for Output Done: the shared end-to-end scenarios, run with this build against the test
# organisations. Needs `az login` (or AMT_TEST_PAT) as an identity with access to nkdagility-adomt-source and
# nkdagility-adomt-target.
#
# The harness and the scenarios live in https://github.com/nkdAgility/azure-devops-migration-e2e-scenarios and are
# loaded by scripts/Use-E2EScenarios.ps1 at its pinned version (or from a clone named by AMTE2E_SCENARIOS_PATH). Each
# scenario leases scratch projects from the pool, seeds them, migrates with this build, asserts, and gives them back.
#
# The build is AMTE2E_BUILD_OUTPUT when set (a folder holding CLI\, ControlPlane\ and MigrationAgent\); otherwise the
# CLI, control plane and agent are published from this checkout into a folder of this worktree's own under %TEMP%.
#   pwsh -NoProfile -File .specify/memory/proof.ps1 [-Only <scenario>[,<scenario>]] [-Item <n>]
param([string]$Item, [string[]]$Only, [string]$RunId)
$ErrorActionPreference = 'Stop'
$Only = @($Only | ForEach-Object { $_ -split ',' } | Where-Object { $_ })
if (-not $Item -and (Test-Path .specify/items/current.json)) { $Item = "$((Get-Content .specify/items/current.json -Raw | ConvertFrom-Json).number)" }
if (-not $Item) { Write-Error 'no item: pass -Item <issue number>, or run from an item worktree'; exit 1 }

. (Join-Path $PWD 'scripts/Use-E2EScenarios.ps1')
$runnable = @(Get-E2EScenario -Adapter admp | Where-Object Runnable | ForEach-Object Name)
if (-not $runnable) { Write-Error 'the scenarios package has no scenario ADMP can run'; exit 1 }
if ($Only) {
    $unknown = @($Only | Where-Object { $runnable -notcontains $_ })
    if ($unknown) { Write-Error "-Only names scenarios ADMP cannot run: $($unknown -join ', '). Runnable: $($runnable -join ', ')"; exit 1 }
}

# The workflow's own untracked files, as pr-ready.ps1 lists them: they never reach the build or main. Every other change
# counts, so an untracked source file still stops the proof.
$local = '^\?\? "?\.specify/(items/|reviews/|bugs/|workflows/runs/|step-setup\.json|step-baseline\.json)'
function Get-Uncommitted {
    $lines = @(git status --porcelain --untracked-files=all)
    if ($LASTEXITCODE -ne 0) { throw 'git status failed' }
    @($lines | Where-Object { $_ -notmatch $local })
}

# The proof is recorded against the commit that was built and run: the checkout must be clean now and still on it at the end.
$dirty = @(Get-Uncommitted)
if ($dirty) { Write-Error "the checkout has uncommitted changes: commit them, then run the proof`n$($dirty -join "`n")"; exit 1 }
$tested = "$(git rev-parse HEAD)".Trim()

$build = $env:AMTE2E_BUILD_OUTPUT
if (-not $build) {
    $key = [BitConverter]::ToString([Security.Cryptography.SHA256]::HashData([Text.Encoding]::UTF8.GetBytes($PWD.Path.ToLowerInvariant()))).Replace('-', '').Substring(0, 12)
    $build = Join-Path ([IO.Path]::GetTempPath()) "admp-e2e-install-$key"
    "== publishing this build to $build"
    foreach ($p in @(@('CLI.Migration', 'CLI'), @('ControlPlaneHost', 'ControlPlane'), @('MigrationAgent', 'MigrationAgent'))) {
        dotnet publish "src/DevOpsMigrationPlatform.$($p[0])/DevOpsMigrationPlatform.$($p[0]).csproj" -c Release -o (Join-Path $build $p[1]) -nologo -v q
        if ($LASTEXITCODE -ne 0) { Write-Error "publishing $($p[0]) failed"; exit 1 }
    }
}

$run = @{ Adapter = 'admp'; BuildOutput = $build; Item = $Item }
if ($RunId) { $run.RunId = $RunId }
if ($Only) { $run.Scenario = $Only } else { $run.All = $true }
$ran = if ($Only) { $Only } else { $runnable }
"== running on ADMP: $($ran -join ', ')"
$out = [Collections.Generic.List[string]]::new()
try { Invoke-E2EScenario @run *>&1 | ForEach-Object { $line = "$_"; $out.Add($line); $line } }
catch { Write-Error "end-to-end proof failed: $($_.Exception.Message)"; exit 1 }

if ("$(git rev-parse HEAD)".Trim() -ne $tested -or @(Get-Uncommitted)) { Write-Error "the checkout changed during the proof (it ran on $tested): run the proof again"; exit 1 }
$results = ($out | Select-String -Pattern 'results in (.+)$' | Select-Object -Last 1).Matches.Groups[1].Value
# Recorded against the commit it ran on: the move to In review, pr-ready.ps1 and merge.ps1 need it for the head.
& pwsh -NoProfile -File .specify/extensions/workflow-gates/scripts/record-proof.ps1 -Id $Item -Summary "passed: $($ran -join ', '); results in $results"
if ($LASTEXITCODE -ne 0) { Write-Error "the proof passed but could not be recorded"; exit 1 }
exit 0
