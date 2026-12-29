$ErrorActionPreference = 'Stop'
if (-not $env:RIMWORLD_MANAGED_DIR) { throw 'Set RIMWORLD_MANAGED_DIR to RimWorldWin64_Data/Managed.' }
if (-not $env:RIMWORLD_HARMONY_DLL) { throw 'Set RIMWORLD_HARMONY_DLL to the installed 0Harmony.dll.' }
if (-not (Test-Path (Join-Path $env:RIMWORLD_MANAGED_DIR 'Assembly-CSharp.dll'))) { throw 'Assembly-CSharp.dll not found in RIMWORLD_MANAGED_DIR.' }
if (-not (Test-Path $env:RIMWORLD_HARMONY_DLL)) { throw '0Harmony.dll not found at RIMWORLD_HARMONY_DLL.' }
dotnet build (Join-Path $PSScriptRoot 'Source/WaterMovementRealismPatch/WaterMovementRealismPatch.csproj') -c Release
