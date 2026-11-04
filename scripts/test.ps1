$ErrorActionPreference='Stop'
$repo=Split-Path $PSScriptRoot -Parent
$out=Join-Path $repo '.build\tests'
New-Item -ItemType Directory -Force $out | Out-Null
$compiler=Join-Path $env:WINDIR 'Microsoft.NET\Framework64\v4.0.30319\csc.exe'
$sources=@(Get-ChildItem -LiteralPath (Join-Path $repo 'src') -Filter '*.cs' | Select-Object -ExpandProperty FullName)+@(Join-Path $repo 'tests\TestRunner.cs')
& $compiler /nologo /optimize+ /target:exe /platform:x64 /main:TestRunner ('/out:'+(Join-Path $out 'Tests.exe')) /reference:System.Windows.Forms.dll /reference:System.Drawing.dll /reference:System.Runtime.Serialization.dll $sources
if($LASTEXITCODE -ne 0){throw 'Test compilation failed.'}
& (Join-Path $out 'Tests.exe')
if($LASTEXITCODE -ne 0){throw 'Tests failed.'}
