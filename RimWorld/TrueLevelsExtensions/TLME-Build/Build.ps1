param([string]$game='D:\RimSort\Rimworld',[string]$dotnet='')
$ErrorActionPreference='Stop'
Set-Location -LiteralPath $PSScriptRoot
if(!$dotnet){
 $dotnet="$HOME\WorkBuddy AI\spaces\2026_12_18_16-48-40\_mo_food_audit\tools\dotnet\dotnet.exe"
 if(!(Test-Path -LiteralPath $dotnet)){$dotnet=(Get-Command dotnet.exe).Source}
}
$tl="$game\Mods\3827919030"
$h="$game\Mods\Harmony\1.7\Assemblies\0Harmony.dll"
foreach($f in @("$game\Assembly-CSharp.dll","$tl\1.7\Assemblies\TrueLevels.dll",$h)){
 if(!(Test-Path -LiteralPath $f)){throw "Missing reference: $f"}
}
$env:DOTNET_CLI_HOME="$PSScriptRoot\.sdk"
& $dotnet run --project .\TLME\Source\Tests\Test.csproj -p:NuGetAudit=false
if($LASTEXITCODE){throw 'Tests failed'}
& .\TLME\Source\Build.ps1 -game $game -dotnet $dotnet -tl $tl -h $h
if(!(Test-Path TLME\1.7\Assemblies\TLME.dll)){throw 'Missing DLL'}
$out=New-Item -ItemType Directory -Path ("Output-"+[guid]::NewGuid().ToString('N')+"\TLME") -Force
foreach($name in @('1.7','About','Languages','Textures')){
 Copy-Item -LiteralPath ".\TLME\$name" -Destination $out.FullName -Recurse
}
Write-Host "Ready. Replace your old TLME folder with: $($out.FullName)"
