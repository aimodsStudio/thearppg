param([string]$GameDir = "Your_PPG_location")
$ErrorActionPreference = "Stop"
Set-Location $PSScriptRoot
dotnet build ExampleMod -c Release "-p:GameDir=$GameDir"
if ($LASTEXITCODE -ne 0) { throw "Сборка не удалась" }
New-Item -ItemType Directory -Force dist\ThearPPG, dist\mods | Out-Null
Copy-Item ThearPPG\bin\Release\net472\ThearPPG.dll dist\ThearPPG\
Copy-Item doorstop_config.ini dist\
Copy-Item assets\* dist\ThearPPG\
Compress-Archive -Force -Path ExampleMod\manifest.json, ExampleMod\bin\Release\net472\ExampleMod.dll -DestinationPath dist\mods\example.zip
Move-Item -Force dist\mods\example.zip dist\mods\example.tppg
Write-Host "Done! Copy the contents of dist and winhttp.dll into your game folder."
