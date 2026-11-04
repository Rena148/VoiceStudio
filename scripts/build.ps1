param([ValidateSet('Graphite')][string]$Design='Graphite',[string]$SdkRoot,[string]$VcVars)
$ErrorActionPreference='Stop'
$repo=Split-Path $PSScriptRoot -Parent
$cache=Join-Path $repo '.build'
$native=Join-Path $cache 'native'
$out=Join-Path $repo ('dist\'+$Design)
New-Item -ItemType Directory -Force $native,$out | Out-Null
if($SdkRoot){
 $SdkRoot=(Resolve-Path -LiteralPath $SdkRoot).Path
 if(-not $VcVars){$vswhere=Join-Path ${env:ProgramFiles(x86)} 'Microsoft Visual Studio\Installer\vswhere.exe';if(Test-Path -LiteralPath $vswhere){$installation=& $vswhere -latest -products '*' -requires Microsoft.VisualStudio.Component.VC.Tools.x86.x64 -property installationPath;$VcVars=Join-Path $installation 'VC\Auxiliary\Build\vcvars64.bat'}}
 if(-not(Test-Path -LiteralPath $VcVars)){throw 'Pass -VcVars with the path to Visual Studio vcvars64.bat.'}
 $runner=Join-Path $cache 'compile-native.cmd'
 @('@echo off',('call "'+$VcVars+'" >nul'),('call "'+(Join-Path $repo 'native\build.cmd')+'" "'+$SdkRoot+'" "'+$native+'"')) | Set-Content -LiteralPath $runner -Encoding ASCII
 & cmd.exe /d /c $runner
 if($LASTEXITCODE -ne 0){throw 'Native build failed.'}
}
$bridge=Join-Path $native 'VstBridge.dll'
if(-not(Test-Path -LiteralPath $bridge)){throw 'Native bridge missing. Run scripts/fetch-sdk.ps1, then build.ps1 -SdkRoot .vendor/vst3sdk.'}
$compiler=Join-Path $env:WINDIR 'Microsoft.NET\Framework64\v4.0.30319\csc.exe'
$sources=Get-ChildItem -LiteralPath (Join-Path $repo 'src') -Filter '*.cs' | Select-Object -ExpandProperty FullName
& $compiler /nologo /optimize+ /target:winexe /platform:x64 ('/define:'+$Design.ToUpperInvariant()) ('/out:'+(Join-Path $out 'VoiceStudio.exe')) /reference:System.Windows.Forms.dll /reference:System.Drawing.dll /reference:System.Runtime.Serialization.dll $sources
if($LASTEXITCODE -ne 0){throw 'Managed build failed.'}
Copy-Item -LiteralPath $bridge -Destination (Join-Path $out 'VstBridge.dll') -Force
foreach($name in @('LICENSE','THIRD-PARTY-NOTICES.md','QUICKSTART.md')){Copy-Item -LiteralPath (Join-Path $repo $name) -Destination $out -Force}
Copy-Item -LiteralPath (Join-Path $repo 'licenses\Steinberg-MIT.txt') -Destination $out -Force
Write-Output $out
