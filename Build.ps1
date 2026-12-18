# BrandjuhNL
$ErrorActionPreference = 'Stop'
Set-Location $PSScriptRoot
$csc = "$env:WINDIR\Microsoft.NET\Framework64\v4.0.30319\csc.exe"
& $csc /nologo /target:winexe /optimize+ /r:System.IO.Compression.dll /out:DeepShaftManager.exe Manager.cs
if ($LASTEXITCODE) {throw 'Build failed'}
& $csc /nologo /target:exe /main:BrandjuhNL.Tests /r:System.IO.Compression.dll /out:Tests.exe Manager.cs Tests.cs
if ($LASTEXITCODE) {throw 'Test build failed'}
& .\Tests.exe @args
if ($LASTEXITCODE) {throw 'Tests failed'}
Compress-Archive -Path DeepShaftManager.exe,README.md,Discord.md -DestinationPath DeepShaft-Mod-Manager.zip -Force
