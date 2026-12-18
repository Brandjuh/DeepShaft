# BrandjuhNL
$ErrorActionPreference = 'Stop'
Set-Location $PSScriptRoot
$csc = "$env:WINDIR\Microsoft.NET\Framework64\v4.0.30319\csc.exe"
& $csc /nologo /codepage:65001 /target:winexe /optimize+ /r:System.IO.Compression.dll /out:DeepShaftManager.exe Manager.cs Updater.cs ModUpdates.cs
if ($LASTEXITCODE) {throw 'Build failed'}
& $csc /nologo /codepage:65001 /target:winexe /optimize+ /main:BrandjuhNL.Local.Manager /r:System.IO.Compression.dll /resource:catalog.tsv,catalog.tsv /resource:changes.tsv,changes.tsv /out:BrandjuhNL.ModLoader.exe Manager.cs Updater.cs ModUpdates.cs Classic.cs
if ($LASTEXITCODE) {throw 'Classic build failed'}
& $csc /nologo /codepage:65001 /target:exe /main:BrandjuhNL.Tests /r:System.IO.Compression.dll /out:Tests.exe Manager.cs Updater.cs ModUpdates.cs Tests.cs
if ($LASTEXITCODE) {throw 'Test build failed'}
Compress-Archive -Path DeepShaftManager.exe,README.md,Discord.md -DestinationPath DeepShaft-Mod-Manager.zip -Force
Compress-Archive -Path BrandjuhNL.ModLoader.exe -DestinationPath DeepShaft-Classic.zip -Force
$version = [Reflection.AssemblyName]::GetAssemblyName("$PSScriptRoot/DeepShaftManager.exe").Version.ToString(3)
if ($env:GITHUB_REF_TYPE -eq 'tag' -and $env:GITHUB_REF_NAME -ne "v$version") {throw 'Tag and assembly version must match'}
$main = (Get-FileHash DeepShaft-Mod-Manager.zip).Hash
$classic = (Get-FileHash DeepShaft-Classic.zip).Hash
@("v$version",$main,$classic) | Set-Content manager-update.txt -Encoding ascii
@("$main  DeepShaft-Mod-Manager.zip","$classic  DeepShaft-Classic.zip") | Set-Content SHA256.txt -Encoding ascii
& .\Tests.exe @args
if ($LASTEXITCODE) {throw 'Tests failed'}
