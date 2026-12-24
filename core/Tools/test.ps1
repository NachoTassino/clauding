# runs the self-test of what is built, with no window, in six copies at once, each with some of its sections. With -engine, that of our own engine
param([string]$show = "xx", [int]$most = 300, [string[]]$parts = @("Materials", "Pairs", "Weapons,Projectiles,Matter,Pour,Body,Fire,Chemistry,Wood,Objects", "Everywhere", "Chaos", "Range,Meeting,Alike,Drawn,Tools,Barrels,Speed"), [switch]$engine)
Set-Location (Split-Path $PSScriptRoot)
$exe = "Build\Core.exe"; $logs = "Logs"; $code = @("Assets")
if ($engine) { $exe = "..\engine\bin\Release\net10.0\Core.exe"; $logs = "..\engine\Logs"; $code += "..\engine\src"; $null = New-Item -ItemType Directory -Force $logs; }
$newer = Get-ChildItem $code -Recurse -File -Exclude *.meta, *.unity | Where-Object LastWriteTime -gt (Get-Item $exe).LastWriteTime
if ($newer) { "BUILD OLDER THAN THE CODE, nothing tested: $($newer.Name -join ', ')"; exit 1 }
Remove-Item $logs\part*.json -ErrorAction SilentlyContinue
$ps = for ($i = 0; $i -lt $parts.Count; $i++) { $p = Start-Process $exe -ArgumentList "-batchmode -screen-width 860 -screen-height 490 -screen-fullscreen 0 -logFile $logs\part$i.log --self-test $logs\part$i.json --sections $($parts[$i])" -PassThru; $null = $p.Handle; $p }
$end = (Get-Date).AddSeconds($most)
foreach ($p in $ps) { $left = [math]::Max(1, ($end - (Get-Date)).TotalMilliseconds); if (-not $p.WaitForExit([int]$left)) { Stop-Process -Id $p.Id; "TIMEOUT $($p.Id)" } }
$good = 0; $all = 0
for ($i = 0; $i -lt $parts.Count; $i++) {
  if (-not (Test-Path $logs\part$i.json)) { "NO REPORT: $($parts[$i])"; continue }
  $c = (Get-Content $logs\part$i.json -Raw -Encoding UTF8 | ConvertFrom-Json).checks; $all += $c.Count; $good += @($c | Where-Object passed).Count
  "part $i errors: $(@(Select-String -Path $logs\part$i.log -Pattern "Exception|invalid argument").Count)"
  $c | Where-Object { -not $_.passed -or $_.name -match "seconds each|$show" } | ForEach-Object { "$($_.passed) $($_.name): $($_.detail)" }
}
"$good of $all passed"
