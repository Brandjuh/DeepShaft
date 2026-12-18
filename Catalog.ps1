# BrandjuhNL
$ErrorActionPreference = 'Stop'
Set-Location $PSScriptRoot
$lines = foreach ($line in Get-Content mods.tsv) {
    $id,$version,$title,$details = $line.Split([char]9)
    if ($id -cnotmatch '^[A-Za-z0-9]+$' -or !$title -or !$details -or !$version) {throw "Invalid entry $line"}
    $sha = (Get-FileHash "packages/BrandjuhNL.$id.dll" -Algorithm SHA256).Hash
    $line + [char]9 + $sha
}
[IO.File]::WriteAllLines("$PSScriptRoot/catalog.tsv",[string[]]$lines,[Text.UTF8Encoding]::new($false))
