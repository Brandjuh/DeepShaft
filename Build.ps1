# BrandjuhNL
$ErrorActionPreference = 'Stop'
Set-Location $PSScriptRoot
$csc = "$env:WINDIR\Microsoft.NET\Framework64\v4.0.30319\csc.exe"
& $csc /nologo /codepage:65001 /target:winexe /optimize+ /r:System.IO.Compression.dll /out:DeepShaftManager.exe Manager.cs Updater.cs ModUpdates.cs
if ($LASTEXITCODE) {throw 'Build failed'}
& $csc /nologo /codepage:65001 /target:exe /main:BrandjuhNL.Tests /r:System.IO.Compression.dll /out:Tests.exe Manager.cs Updater.cs ModUpdates.cs Tests.cs
if ($LASTEXITCODE) {throw 'Test build failed'}
Compress-Archive -Path DeepShaftManager.exe,README.md,Discord.md -DestinationPath DeepShaft-Mod-Manager.zip -Force
$version = [Reflection.AssemblyName]::GetAssemblyName("$PSScriptRoot/DeepShaftManager.exe").Version.ToString(3)
if ($env:GITHUB_REF_TYPE -eq 'tag' -and $env:GITHUB_REF_NAME -ne "v$version") {throw 'Tag and assembly version must match'}
$main = (Get-FileHash DeepShaft-Mod-Manager.zip).Hash
# Older manager versions require three lines. Reserve the unused digest slot.
@("v$version",$main,('0' * 64)) | Set-Content manager-update.txt -Encoding ascii
"$main  DeepShaft-Mod-Manager.zip" | Set-Content SHA256.txt -Encoding ascii
& .\Tests.exe @args
if ($LASTEXITCODE) {throw 'Tests failed'}
