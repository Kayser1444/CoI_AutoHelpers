# Read only. No game, mod or Steam API initialization.
[CmdletBinding()]
param(
    [string]$SteamRoot = (Get-ItemProperty 'HKCU:\Software\Valve\Steam' -Name SteamPath).SteamPath
)
$ErrorActionPreference = 'Stop'
$name = 'ah-coi-preferences-poc-v1.json'
$files = @(Get-ChildItem -Path (Join-Path $SteamRoot "userdata\*\1594320\remote\$name") -File)
if ($files.Count -ne 1) {
    throw "Expected one local test file across Steam profiles, found $($files.Count). Check the account and Steam Cloud sync status."
}
$file = $files[0]
if ($file.Length -gt 200) { throw 'Unexpected file size.' }
$data = Get-Content -LiteralPath $file.FullName -Raw | ConvertFrom-Json
if ($data.poc -ne 1 -or $null -eq $data.DesignerToolkit.counter -or $null -eq $data.AutoForestryDesignations.counter) {
    throw 'Unexpected test data.'
}
[pscustomobject]@{
    File = $name
    BDT = $data.DesignerToolkit.counter
    AFD = $data.AutoForestryDesignations.counter
    Bytes = $file.Length
    SHA256 = (Get-FileHash -LiteralPath $file.FullName -Algorithm SHA256).Hash
}
