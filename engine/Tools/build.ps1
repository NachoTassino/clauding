# builds the engine and the game on it. For now with the .NET that comes with Unity, unless there is another
Set-Location (Split-Path $PSScriptRoot)
$dotnet = "C:\Program Files\Unity\Hub\Editor\6000.7.1f1\Editor\Data\DotNetSdk\dotnet.exe"
if (Get-Command dotnet -ErrorAction SilentlyContinue) { if (dotnet --list-sdks | Select-String "^10\.") { $dotnet = "dotnet" } }
$env:DOTNET_CLI_TELEMETRY_OPTOUT = 1
& $dotnet build -c Release --nologo -v q -clp:ErrorsOnly
if ($LASTEXITCODE -eq 0) { (Get-Item bin\Release\net10.0\Core.exe).LastWriteTime = Get-Date }      # what has not changed keeps its date: test.ps1 goes by it
"build exit $LASTEXITCODE"; exit $LASTEXITCODE
