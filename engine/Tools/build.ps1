# builds the game. With the .NET of .dotnet/, Microsoft's own unpacked there (not in git); without it, that of the computer
Set-Location (Split-Path $PSScriptRoot)
$dotnet = if (Test-Path .dotnet\dotnet.exe) { ".dotnet\dotnet.exe" } else { "dotnet" }
$env:DOTNET_CLI_TELEMETRY_OPTOUT = 1; $env:DOTNET_NOLOGO = 1; $env:DOTNET_GENERATE_ASPNET_CERTIFICATE = "false"
& $dotnet build -c Release --nologo -v q -clp:ErrorsOnly
if ($LASTEXITCODE -eq 0) { (Get-Item bin\Release\net10.0\Corefall.exe).LastWriteTime = Get-Date }      # what has not changed keeps its date: test.ps1 goes by it
"build exit $LASTEXITCODE"; exit $LASTEXITCODE
