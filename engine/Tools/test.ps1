# runs the self-test of what is built, with no window, in a dozen copies at once, each with some of its sections
param([string]$show = "xx", [int]$most = 300, [string[]]$parts = @("Materials,Minerals", "Pairs:1/3", "Pairs:2/3", "Pairs:3/3", "Weapons,Projectiles,Matter,Pour,Body,Fire,Chemistry,Wood,Objects", "Everywhere:1/4", "Everywhere:2/4", "Everywhere:3/4", "Everywhere:4/4", "Chaos", "Alike:1/2", "Alike:2/2", "Range,Meeting,Drawn,Tools,Barrels,Speed,Release"))
Set-Location (Split-Path $PSScriptRoot); $null = New-Item -ItemType Directory -Force Logs
$newer = Get-ChildItem game, src -Recurse -File | Where-Object LastWriteTime -gt (Get-Item bin\Release\net10.0\Corefall.exe).LastWriteTime
if ($newer) { "BUILD OLDER THAN THE CODE, nothing tested: $($newer.Name -join ', ')"; exit 1 }
Remove-Item Logs\part*.json -ErrorAction SilentlyContinue
$ps = for ($i = 0; $i -lt $parts.Count; $i++) { $p = Start-Process bin\Release\net10.0\Corefall.exe -ArgumentList "-batchmode -screen-width 860 -screen-height 490 -logFile Logs\part$i.log --self-test Logs\part$i.json --sections $($parts[$i])" -PassThru; $null = $p.Handle; $p }
$end = (Get-Date).AddSeconds($most)
foreach ($p in $ps) { $left = [math]::Max(1, ($end - (Get-Date)).TotalMilliseconds); if (-not $p.WaitForExit([int]$left)) { Stop-Process -Id $p.Id; "TIMEOUT $($p.Id)" } }
$good = 0; $all = 0
for ($i = 0; $i -lt $parts.Count; $i++) {
  if (-not (Test-Path Logs\part$i.json)) { "NO REPORT: $($parts[$i])"; continue }
  $c = (Get-Content Logs\part$i.json -Raw -Encoding UTF8 | ConvertFrom-Json).checks; $all += $c.Count; $good += @($c | Where-Object passed).Count
  "part $i errors: $(@(Select-String -Path Logs\part$i.log -Pattern "Exception|invalid argument").Count)"
  $c | Where-Object { -not $_.passed -or $_.name -match "seconds each|$show" } | ForEach-Object { "$($_.passed) $($_.name): $($_.detail)" }
}
"$good of $all passed"
