# makes the .zip that is given to a tester: what is published, tried, with its LEEME. Run it with everything committed, and raise Version in src/Game.cs and engine.csproj
# before each delivery, so that a report says which one it is of
Set-Location (Split-Path $PSScriptRoot)
if (git status --porcelain -- .) { "there is something not committed: commit it first, so that the version says what it is"; exit 1 }
if (Get-Process Corefall -ErrorAction SilentlyContinue | Where-Object { $_.Path -like "$((Get-Location).Path)\Release\*" }) { "the game is open: close it first"; exit 1 }
& Tools\publish.ps1 -quick; if ($LASTEXITCODE -ne 0) { exit 1 }
$version = [regex]::Match((Get-Content src\Game.cs -Raw), 'Version = "([^"]+)"').Groups[1].Value; $commit = git rev-parse --short=7 HEAD
$name = "Corefall-$version-windows-x64"; $at = "Release\$name"; $zip = "Release\$name.zip"
foreach ($old in $at, $zip) { if (Test-Path $old) { Remove-Item $old -Recurse -Force -Confirm:$false } }
Copy-Item Release\Corefall $at -Recurse; Remove-Item "$at\createdump.exe" -Confirm:$false
foreach ($t in "LEEME.txt", "README.txt") { $s = [IO.File]::ReadAllText("$PWD\Tools\tester\$t").Replace("@VERSION@", "$version ($commit)") -replace "`r?`n", "`r`n"; [IO.File]::WriteAllText("$PWD\$at\$t", $s, (New-Object Text.UTF8Encoding $true)) }
Add-Type -AssemblyName System.IO.Compression.FileSystem; [IO.Compression.ZipFile]::CreateFromDirectory("$PWD\$at", "$PWD\$zip", "Optimal", $true); Remove-Item $at -Recurse -Force -Confirm:$false
"$zip  $([math]::Round((Get-Item $zip).Length / 1MB, 1)) MB  sha256 $((Get-FileHash $zip -Algorithm SHA256).Hash.ToLower())"
