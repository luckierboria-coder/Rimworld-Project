param([Parameter(Mandatory=$true)][string]$GameRoot,[switch]$Test)
$ErrorActionPreference='Stop'
$game=(Resolve-Path $GameRoot).Path
$dotnet=(Get-Command dotnet.exe).Source
$sdk=(& $dotnet --version).Trim()
$root=Split-Path $dotnet
$csc="$root\sdk\$sdk\Roslyn\bincore\csc.dll"
$pack=Get-ChildItem "$root\packs\Microsoft.NETCore.App.Ref" -Directory -Filter '10.*'|Sort-Object {[version]$_.Name} -Descending|Select-Object -First 1
$refs=@(Get-ChildItem "$($pack.FullName)\ref\net10.0\*.dll"|ForEach-Object {"/r:$($_.FullName)"})
foreach($r in 'Assembly-CSharp.dll','UnityStubs.dll','Waylith.dll','RimWorld.dll','Mods\Harmony\1.7\Assemblies\0Harmony.dll','Mods\3776015553\1.7\Assemblies\AsAboveSoBelow.dll'){
 $refs+='/r:'+(Resolve-Path "$game\$r").Path
}
Push-Location $PSScriptRoot
try{
 $out=Join-Path $PSScriptRoot 'dist'
 $null=New-Item -ItemType Directory -Path $out -Force
 $work=New-Item -ItemType Directory -Path (Join-Path $env:TEMP ([guid]::NewGuid().ToString()))
 foreach($name in 'AASBHeat','AASBPerf','TL2AASB','AASBMedievalLift'){
  $target=Join-Path $work.FullName $name
  Copy-Item $name $target -Recurse
  if($name -eq 'TL2AASB'){
   & "$env:WINDIR\Microsoft.NET\Framework64\v4.0.30319\csc.exe" /nologo /optimize+ /platform:x64 "/out:$target\TL2AASB.exe" "$target\Source\TL2AASB.cs"
   if($LASTEXITCODE){throw $name}
  }elseif($name -eq 'AASBMedievalLift'){
   if(!(Test-Path "$target\Textures\Things\Building\Allen_OakLift.png")){throw 'Lift art missing'}
  }else{
   $null=New-Item -Type Directory "$target\1.7\Assemblies" -Force
   $dll="$target\1.7\Assemblies\$name.dll"
   $src=@(Get-ChildItem "$target\Source\*.cs"|ForEach-Object FullName)
   & $dotnet $csc /nologo /target:library /optimize+ "/out:$dll" @refs @src
   if($LASTEXITCODE){throw $name}
   if($Test){
    $probe=Get-ChildItem "$target\Source\Tests\*.cs"|Select-Object -First 1
    $testDll=Join-Path $work.FullName ($probe.BaseName+'.dll')
    Copy-Item "$target\Source\Tests\*.runtimeconfig.json" $work.FullName
    & $dotnet $csc /nologo /target:exe /optimize+ "/out:$testDll" @refs "/r:$dll" $probe.FullName
    if($LASTEXITCODE){throw 'Probe build failed'}
    & $dotnet $testDll $game $dll
    if($LASTEXITCODE){throw 'Probe failed'}
   }
  }
  Get-ChildItem $target -Recurse -Filter *.xml|ForEach-Object {$null=[xml][IO.File]::ReadAllText($_.FullName)}
  if(Get-ChildItem $target -Recurse -File|Where-Object {$_.Extension -in '.rws','.log' -or ($_.Extension -in '.exe','.dll' -and $_.Name -notin 'TL2AASB.exe','AASBHeat.dll','AASBPerf.dll')}){throw 'Unexpected file in staging'}
  Compress-Archive -Path $target -DestinationPath "$out\$name.zip" -Force
 }
}finally{Pop-Location}
