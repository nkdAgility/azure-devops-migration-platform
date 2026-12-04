#requires -Version 7
# Checks docs/specs for the spec format rules. Usage: pwsh spec-check.ps1 -Repo <repo root>
param([string]$Repo = (Get-Location).Path)
$ErrorActionPreference = 'Stop'
$specs = Join-Path $Repo 'docs/specs'
$issues = [System.Collections.Generic.List[string]]::new()
function Add-Issue($m) { $issues.Add($m) }
$prefixes = 'PKG','CP','AGT','CNX','CLI','PLT','ALL','CON'
$files = @(Get-ChildItem $specs -Recurse -File -Filter *.md) + @(Get-Item (Join-Path $Repo '.specify/memory/constitution.md'))
$rel = { param($f) [IO.Path]::GetRelativePath($specs, $f.FullName) -replace '\\','/' }

# Source index for test and path checks
$csFiles = Get-ChildItem (Join-Path $Repo 'tests') -Recurse -File -Filter *.cs | ? { $_.FullName -notmatch '\\(bin|obj)\\' }
$allRepoFiles = Get-ChildItem (Join-Path $Repo 'src'),(Join-Path $Repo 'tests') -Recurse -File | ? { $_.FullName -notmatch '\\(bin|obj)\\' } |
  % { [IO.Path]::GetRelativePath($Repo, $_.FullName) -replace '\\','/' }
$allRepoDirs = Get-ChildItem (Join-Path $Repo 'src'),(Join-Path $Repo 'tests') -Recurse -Directory | ? { $_.FullName -notmatch '\\(bin|obj)\\' } |
  % { ([IO.Path]::GetRelativePath($Repo, $_.FullName) -replace '\\','/') + '/' }
$allRepoDirs = @('src/', 'tests/') + @($allRepoDirs)

# Pass 1: headings, front matter, limits
$headings = @{}     # id -> list of file
$guarantees = @{}   # S id -> count of numbered guarantees
foreach ($f in $files) {
  $r = & $rel $f
  $lines = @(Get-Content $f.FullName)
  if ($lines.Count -lt 1 -or $lines[0] -ne '---') { Add-Issue "$r : front matter missing" }
  else {
    $end = [Array]::IndexOf($lines, '---', 1)
    $fm = if ($end -gt 0) { $lines[1..($end-1)] } else { @() }
    foreach ($k in 'kind','system','prefix') { if (-not ($fm -match "^${k}:\s*\S")) { Add-Issue "$r : front matter lacks '$k'" } }
  }
  $entries = 0; $current = $null
  foreach ($ln in $lines) {
    if ($ln -match '^### ') {
      $entries++
      if ($ln -match '^### ([RSB])-([A-Z]+)-(\d{3}): \S') {
        $id = "$($Matches[1])-$($Matches[2])-$($Matches[3])"
        if ($prefixes -notcontains $Matches[2]) { Add-Issue "$r : bad prefix in '$ln'" }
        if (-not $headings[$id]) { $headings[$id] = @() }
        $headings[$id] += $r; $current = $id; $guarantees[$id] = 0
      } else { Add-Issue "$r : malformed entry heading '$ln'"; $current = $null }
    } elseif ($current -and $current.StartsWith('S-') -and $ln -match '^\s+(\d+)\.\s') {
      $guarantees[$current] = [Math]::Max($guarantees[$current], [int]$Matches[1])
    }
  }
  $isReadme = $f.Name -ieq 'README.md'
  if ($isReadme -and $lines.Count -gt 60) { Add-Issue "$r : README has $($lines.Count) lines (limit 60)" }
  if (-not $isReadme -and $lines.Count -gt 300) { Add-Issue "$r : $($lines.Count) lines (limit 300)" }
  if ($entries -gt 40) { Add-Issue "$r : $entries entries (limit 40)" }
}
foreach ($id in $headings.Keys) { if ($headings[$id].Count -gt 1) { Add-Issue "duplicate heading $id in $($headings[$id] -join ', ')" } }

# Pass 2: references, tests, paths
$testCache = @{}
foreach ($f in $files) {
  $r = & $rel $f
  $text = Get-Content $f.FullName -Raw
  foreach ($m in [regex]::Matches($text, '\b([RSB])-([A-Z]{2,4})-(\d{3})(?:/G(\d+))?\b')) {
    $id = "$($m.Groups[1].Value)-$($m.Groups[2].Value)-$($m.Groups[3].Value)"
    if (-not $headings[$id]) { Add-Issue "$r : unresolved reference $($m.Value)" ; continue }
    if ($m.Groups[4].Success) {
      $g = [int]$m.Groups[4].Value
      if (-not $id.StartsWith('S-') -or $g -lt 1 -or $g -gt $guarantees[$id]) { Add-Issue "$r : unresolved guarantee $($m.Value)" }
    }
  }
  foreach ($m in [regex]::Matches($text, 'test:([A-Za-z_][\w]*)\.([A-Za-z_][\w]*)')) {
    $cls = $m.Groups[1].Value; $meth = $m.Groups[2].Value; $key = "$cls.$meth"
    if (-not $testCache.ContainsKey($key)) {
      $cands = $csFiles | ? { $_.BaseName -eq $cls -or $_.BaseName -like "$cls.*" }
      if (-not $cands) { $cands = $csFiles | ? { Select-String -Path $_.FullName -Pattern "class\s+$cls\b" -Quiet } }
      $testCache[$key] = [bool]($cands | ? { Select-String -Path $_.FullName -Pattern "\b$meth\b" -Quiet })
    }
    if (-not $testCache[$key]) { Add-Issue "$r : test not found $key" }
  }
  foreach ($m in [regex]::Matches($text, '`((?:src|tests)/[^`\s]*)`')) {
    $p = $m.Groups[1].Value
    $ok = $false
    if ($p -match '[\*\?\{]') {
      $rx = '^' + ([regex]::Escape($p) -replace '\\\*\\\*/', '(?:.*/)?' -replace '\\\*\\\*', '.*' -replace '\\\*', '[^/]*' -replace '\\\?', '[^/]') + '$'
      $ok = [bool](($allRepoFiles + $allRepoDirs) | ? { $_ -match $rx } | select -First 1)
    } elseif ($p.EndsWith('/')) { $ok = $allRepoDirs -contains $p }
    else { $ok = Test-Path (Join-Path $Repo $p) }
    if (-not $ok) { Add-Issue "$r : path matches nothing $p" }
  }
}

if ($issues.Count -eq 0) { "CLEAN: $($files.Count) files, $($headings.Count) entries" } else { $issues | Sort-Object -Unique; "ISSUES: $($issues.Count)"; exit 1 }
