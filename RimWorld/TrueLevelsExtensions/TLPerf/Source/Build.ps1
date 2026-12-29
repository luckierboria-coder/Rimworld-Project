param([string]$game='D:\RimSort\Rimworld',[string]$dotnet='dotnet',[string]$tl="$game\Mods\3827919030",[string]$h="$game\Mods\Harmony\1.7\Assemblies\0Harmony.dll")
$ErrorActionPreference='Stop'
$sdk=(& $dotnet --list-sdks | Select-Object -Last 1)
if($sdk -notmatch '^(\S+) \[(.+)\]'){throw 'SDK required'}
$csc=Join-Path $Matches[2] "$($Matches[1])\Roslyn\bincore\csc.dll"
$refs=@('System.Private.CoreLib','System.Runtime','System.Collections','System.Linq','System.Threading','System.Xml.XDocument','System.Private.Xml.Linq','System.Xml.ReaderWriter','System.Private.Xml','System.IO.Compression','System.Text.RegularExpressions','System.Diagnostics.Process','System.Runtime.Extensions','System.ObjectModel','System.Memory','System.Console','System.Collections.Concurrent','System.Reflection.Emit','System.Reflection.Emit.ILGeneration','System.Reflection.Primitives','System.Numerics.Vectors','netstandard','Assembly-CSharp','UnityStubs','Waylith','mscorlib')|ForEach-Object {"-r:$game\$_.dll"}
$refs+=@("-r:$h","-r:$tl\1.7\Assemblies\TrueLevels.dll","-r:$tl\1.7\Assemblies\TrueLevels.Helpers.dll")
$files=@((Get-ChildItem "$PSScriptRoot\*.cs").FullName)
& $dotnet $csc -nologo -noconfig -nostdlib -target:library -optimize+ -deterministic "-out:$PSScriptRoot\..\1.7\Assemblies\TLPerf.dll" @refs @files
if($LASTEXITCODE){throw 'Build failed'}

