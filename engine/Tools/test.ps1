# runs the self-test of what is built, with no window, in many copies, sixteen at a time, and the last ten, that mind the time, five, each with some of its sections
param([string]$show = "xx", [int]$most = 300, [string[]]$parts = @("Materials,Minerals,Alloys,Treasure", "Pairs:1/12", "Pairs:2/12", "Pairs:3/12", "Pairs:4/12", "Pairs:5/12", "Pairs:6/12", "Pairs:7/12", "Pairs:8/12", "Pairs:9/12", "Pairs:10/12", "Pairs:11/12", "Pairs:12/12", "Weapons,Projectiles,Matter,Pour,Body,Fire,Chemistry,Wood", "Everywhere:1/22", "Everywhere:2/22", "Everywhere:3/22", "Everywhere:4/22", "Everywhere:5/22", "Everywhere:6/22", "Everywhere:7/22", "Everywhere:8/22", "Everywhere:9/22", "Everywhere:10/22", "Everywhere:11/22", "Everywhere:12/22", "Everywhere:13/22", "Everywhere:14/22", "Everywhere:15/22", "Everywhere:16/22", "Everywhere:17/22", "Everywhere:18/22", "Everywhere:19/22", "Everywhere:20/22", "Everywhere:21/22", "Everywhere:22/22", "Chaos", "Alike:1/10", "Alike:2/10", "Alike:3/10", "Alike:4/10", "Alike:5/10", "Alike:6/10", "Alike:7/10", "Alike:8/10", "Alike:9/10", "Alike:10/10", "Twins,Lamps", "Actors,AtHand,Maps", "Hunt:1/4", "Hunt:2/4", "Hunt:3/4", "Hunt:4/4", "Pods,Mended,Twisted,Sheets,Perks,Stains,Vacuum,LetGo,Dressed", "Each:1/3", "Each:2/3", "Each:3/3", "Grounds,Looks,Shared", "Altars,Layers,Wave", "Manners", "Dead", "Sites", "Outlines", "Notes", "Volatile,Limbs,Gore", "Kinds", "Decor", "Encounters", "Clashes", "Blows", "Armoury,Range,Meeting,Drawn,Tools,Barrels,Release", "Together:1/8", "Together:2/8", "Together:3/8", "Together:4/8", "Together:5/8", "Together:6/8", "Together:7/8", "Together:8/8", "Levels", "Carriers:1/3", "Carriers:2/3", "Carriers:3/3", "Obelisk,Barrier", "Speed,Objects,Sight,Tall,Crowd"))
Set-Location (Split-Path $PSScriptRoot); $null = New-Item -ItemType Directory -Force Logs
$newer = Get-ChildItem game, src -Recurse -File | Where-Object LastWriteTime -gt (Get-Item bin\Release\net10.0\Corefall.exe).LastWriteTime
if ($newer) { "BUILD OLDER THAN THE CODE, nothing tested: $($newer.Name -join ', ')"; exit 1 }
Remove-Item Logs\part*.json -ErrorAction SilentlyContinue
# (the last of them measures time, and waits for the others to end)
$env:COREFALL_HANDS = 1
$ps = for ($i = 0; $i -lt $parts.Count; $i++) { if ($i -eq $parts.Count - 1) { $ps_ | ForEach-Object { $null = $_.WaitForExit($most * 1000) }; $env:COREFALL_HANDS = $null }; while (@($ps_ | Where-Object { $_ -and -not $_.HasExited }).Count -ge $(if ($i -lt $parts.Count - 10) { 16 } else { 5 })) { Start-Sleep -Milliseconds 200 }; $p = Start-Process bin\Release\net10.0\Corefall.exe -ArgumentList "-batchmode -screen-width 860 -screen-height 490 -logFile Logs\part$i.log --self-test Logs\part$i.json --sections $($parts[$i])" -PassThru; $null = $p.Handle; $ps_ += @($p); $p }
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
