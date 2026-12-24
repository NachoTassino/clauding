# runs the self-test of what is built, with no window, in five copies at once, each with some of its sections
param([string]$show = "xx", [int]$most = 110, [string[]]$parts = @("Materials", "Weapons,Projectiles,Matter,Pour,Body,Fire,Chemistry,Wood,Objects", "Everywhere", "Chaos,Range", "Meeting,Alike,Drawn,Tools,Barrels,Speed"))
Set-Location (Split-Path $PSScriptRoot)
Remove-Item Logs\part*.json -ErrorAction SilentlyContinue
$ps = for ($i = 0; $i -lt $parts.Count; $i++) { $p = Start-Process Build\Core.exe -ArgumentList "-batchmode -screen-width 860 -screen-height 490 -screen-fullscreen 0 -logFile Logs\part$i.log --self-test Logs\part$i.json --sections $($parts[$i])" -PassThru; $null = $p.Handle; $p }
$end = (Get-Date).AddSeconds($most)
foreach ($p in $ps) { $left = [math]::Max(1, ($end - (Get-Date)).TotalMilliseconds); if (-not $p.WaitForExit([int]$left)) { Stop-Process -Id $p.Id; "TIMEOUT $($p.Id)" } }
$good = 0; $all = 0
for ($i = 0; $i -lt $parts.Count; $i++) {
  if (-not (Test-Path Logs\part$i.json)) { "NO REPORT: $($parts[$i])"; continue }
  $c = (Get-Content Logs\part$i.json -Raw -Encoding UTF8 | ConvertFrom-Json).checks; $all += $c.Count; $good += @($c | Where-Object passed).Count
  "part $i exceptions: $(@(Select-String -Path Logs\part$i.log -Pattern Exception).Count)"
  $c | Where-Object { -not $_.passed -or $_.name -match "seconds each|$show" } | ForEach-Object { "$($_.passed) $($_.name): $($_.detail)" }
}
"$good of $all passed"
