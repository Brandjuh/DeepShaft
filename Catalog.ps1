# BrandjuhNL
$ErrorActionPreference = 'Stop'
Set-Location $PSScriptRoot
& python -B .github/check_packages.py
if ($LASTEXITCODE) {throw 'Package validation failed'}
$lines = foreach ($line in Get-Content mods.tsv -Encoding UTF8) {
    $id,$version,$title,$details = $line.Split([char]9)
    if ($id -cnotmatch '^[A-Za-z0-9]+$' -or !$title -or !$details -or !$version) {throw "Invalid entry $line"}
    $sha = (Get-FileHash "packages/BrandjuhNL.$id.dll" -Algorithm SHA256).Hash
    $line + [char]9 + $sha
}
$history = @(Get-Content versions.tsv -Encoding UTF8)
foreach ($line in $lines) {
    $id,$version,$title,$details,$sha = $line.Split([char]9)
    $key = "$id`t$version`t"
    $record = $key + $sha
    if ($history -ccontains $record) {continue}
    if ($history | Where-Object { $_.StartsWith($key) }) {throw "Bump the version before replacing $id $version"}
    $history += $record
}
[IO.File]::WriteAllLines("$PSScriptRoot/versions.tsv",[string[]]$history,[Text.UTF8Encoding]::new($false))
[IO.File]::WriteAllLines("$PSScriptRoot/catalog.tsv",[string[]]$lines,[Text.UTF8Encoding]::new($false))
