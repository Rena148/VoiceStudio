param([ValidateSet('Graphite')][string]$Design='Graphite')
$ErrorActionPreference='Stop'
$repo=Split-Path $PSScriptRoot -Parent
$out=Join-Path $repo 'artifacts'
New-Item -ItemType Directory -Force $out | Out-Null
$runtime=Join-Path $repo ('dist\'+$Design)
$files=@('VoiceStudio.exe','VstBridge.dll','LICENSE','THIRD-PARTY-NOTICES.md','QUICKSTART.md','Steinberg-MIT.txt')
$paths=@($files | ForEach-Object { $path=Join-Path $runtime $_; if(-not(Test-Path -LiteralPath $path -PathType Leaf)){throw "Missing runtime file: $_"}; $path })
# Explicit allowlist: never include Data, imported plugins, or compiler output.
$archive=Join-Path $out 'VoiceStudio-v1.1.0-win-x64.zip'
Compress-Archive -LiteralPath $paths -DestinationPath $archive -Force
Write-Output $archive
