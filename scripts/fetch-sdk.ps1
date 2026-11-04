$ErrorActionPreference='Stop'
$repo=Split-Path $PSScriptRoot -Parent
$root=Join-Path $repo '.vendor\vst3sdk'
New-Item -ItemType Directory -Force $root | Out-Null
$dependencies=@(
 @{Name='pluginterfaces';Url='https://github.com/steinbergmedia/vst3_pluginterfaces.git';Commit='4f547e8e102b47de4a8b8aaf343c73b700786372'},
 @{Name='public.sdk';Url='https://github.com/steinbergmedia/vst3_public_sdk.git';Commit='586dc5e6c8012c3e4b01c79389375cbe96bdb1da'}
)
foreach($dependency in $dependencies){
 $target=Join-Path $root $dependency.Name
 if(Test-Path -LiteralPath $target){$head=& git -C $target rev-parse HEAD;if($LASTEXITCODE -ne 0 -or $head -ne $dependency.Commit){throw "Existing $target is not the pinned SDK revision. Use a separate clean SDK directory."};continue}
 & git clone --no-checkout --filter=blob:none $dependency.Url $target
 if($LASTEXITCODE -ne 0){throw 'SDK clone failed.'}
 & git -C $target fetch --depth=1 origin $dependency.Commit
 if($LASTEXITCODE -ne 0){throw 'SDK fetch failed.'}
 & git -C $target checkout --detach $dependency.Commit
 if($LASTEXITCODE -ne 0){throw 'SDK checkout failed.'}
}
Write-Output $root
