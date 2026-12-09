$ErrorActionPreference = "Stop"
$root = Join-Path $PSScriptRoot ".."
$integration = Join-Path $root "Integration"
$source = (Get-ChildItem $integration -Filter "*.cs" -Recurse | ForEach-Object { Get-Content $_.FullName -Raw }) -join "`n"

$forbidden = @("TargetFingerprint", "Unaudited assembly", "MetadataToken", "SHA256.HashData", "RimPactsSha256", "GameSha256")
foreach ($needle in $forbidden) {
    if ($source.Contains($needle)) { throw "Retired fingerprint gate token remains in integration source: $needle" }
}
if (-not $source.Contains("TargetResolver.Resolve(rimPacts)")) {
    throw "Structural TargetResolver is not wired into PatchInstaller."
}
if (-not $source.Contains("GetMethods(All)")) {
    throw "TargetResolver must discover current methods structurally."
}
if (-not $source.Contains("GetMethodBody()")) {
    throw "TargetResolver must reject non-managed methods without method bodies."
}
Write-Host "PASS: no assembly/hash/metadata-token fingerprint gate; structural method resolution is wired."
