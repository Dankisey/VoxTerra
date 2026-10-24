# Run from any directory: powershell -NoProfile -ExecutionPolicy Bypass -File Tools/ReplicationGenerator/build.ps1
# Reimport the DLL or restart the Editor if Unity still uses the old generator.
$ErrorActionPreference = 'Stop'

$toolRoot = $PSScriptRoot
$projectRoot = [System.IO.Path]::GetFullPath((Join-Path $toolRoot '../..'))
$generatorProject = Join-Path $toolRoot 'Generator/ReplicationGenerator.csproj'
$checksProject = Join-Path $toolRoot 'Checks/ReplicationGenerator.Checks.csproj'
$builtDll = Join-Path $toolRoot 'Generator/bin/Release/netstandard2.0/VoxTerra.ReplicationGenerator.dll'
$unityFolder = Join-Path $projectRoot 'Assets/_Project/Code/Shared/Net/Replication/Generator'

dotnet build $generatorProject -c Release --nologo
if ($LASTEXITCODE -ne 0) { throw 'Generator build failed.' }

dotnet run --project $checksProject -c Release
if ($LASTEXITCODE -ne 0) { throw 'Generator checks failed: the DLL was not copied into Unity.' }

New-Item -ItemType Directory -Force $unityFolder | Out-Null
Copy-Item $builtDll $unityFolder -Force
Write-Host "Generator copied to $unityFolder"
