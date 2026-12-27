# makes what is given to the players, in Release\Corefall: the game with its own .NET inside, so that nothing has to be installed, and
# compiled beforehand, so that it starts without hitches. Then it is tried from there: `-quick` leaves that out
param([switch]$quick)
Set-Location (Split-Path $PSScriptRoot)
$dotnet = if (Test-Path .dotnet\dotnet.exe) { ".dotnet\dotnet.exe" } else { "dotnet" }
$env:DOTNET_CLI_TELEMETRY_OPTOUT = 1; $env:DOTNET_NOLOGO = 1; $env:DOTNET_GENERATE_ASPNET_CERTIFICATE = "false"
$to = "Release\Corefall"
# never from under a game that is being played: then it is made beside it
$here = (Get-Location).Path; if (Get-Process Corefall -ErrorAction SilentlyContinue | Where-Object { $_.Path -like "$here\Release\Corefall\*" }) { $to = "Release\Corefall-nuevo"; "the game is open: made in $to instead" }
if (Test-Path $to) { Remove-Item $to -Recurse -Force -Confirm:$false -ErrorAction Stop }
# (which it is: the commit, and whether there was more on top of it)
$version = [regex]::Match((Get-Content src\Game.cs -Raw), 'Version = "([^"]+)"').Groups[1].Value; $commit = git rev-parse --short=7 HEAD; if (git status --porcelain -- .) { $commit += "-mas" }
& $dotnet publish engine.csproj -c Release -r win-x64 --self-contained -p:PublishReadyToRun=true "-p:InformationalVersion=$version+$commit" -o $to -v q -clp:ErrorsOnly
if ($LASTEXITCODE -ne 0) { "publish failed"; exit 1 }
$all = Get-ChildItem $to -Recurse -File; "$($all.Count) files, $([math]::Round(($all | Measure-Object Length -Sum).Sum / 1MB)) MB in $to"
if ($quick) { exit 0 }
# with no .NET to be found but its own, and a folder of its own
$own = "Logs\publish-" + (Get-Date -Format yyyyMMddHHmmss)
$env:DOTNET_ROOT = "C:\none"; $env:DOTNET_MULTILEVEL_LOOKUP = 0
$p = Start-Process "$to\Corefall.exe" -ArgumentList "--try-input -data `"$own`" -logFile Logs\publish.log" -PassThru; $null = $p.Handle
if (-not $p.WaitForExit(100000)) { Stop-Process -Id $p.Id; "TIMEOUT"; exit 1 }
Get-Content Logs\publish.log -Encoding UTF8 | Select-String "WRONG|Exception|frames|drawn"; "tried: exit $($p.ExitCode)"; exit $p.ExitCode
