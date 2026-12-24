# Copyright (c) 2026 Kayser. Licensed under the MIT License.
#Requires -Version 7.2
# Test the receipt using small dummy ZIPs under ignored output. No live mod or report is changed.
$ErrorActionPreference = 'Stop'
Set-StrictMode -Version Latest
. "$PSScriptRoot/../build/CoI.ReleasePackage.ps1"

function Assert-Rejected([scriptblock]$Action, [string]$Expected) {
    try { & $Action }
    catch {
        if ($_.Exception.Message -like "$Expected*") { return }
        throw
    }
    throw "Expected rejection: $Expected"
}

$testRoot = Join-Path $PSScriptRoot "../artifacts/package-tests/$([guid]::NewGuid())"
foreach ($id in 'AutoTerrainDesignations','DesignerToolkit') {
    $root = Join-Path $testRoot $id
    $null = New-Item -ItemType Directory -Path "$root/artifacts/regression" -Force
    $manifest = @{ id = $id; version = '1.2.3' } | ConvertTo-Json
    $manifest | Set-Content -LiteralPath "$root/manifest.json" -Encoding utf8
    $path = Join-Path $root "$id-1.2.3.zip"
    $hash = 'A' * 64
    Assert-Rejected { Assert-CoIReleasePackage $root $hash $path } 'No verified release ZIP'
    $stream = [IO.MemoryStream]::new()
    try {
        $zip = [IO.Compression.ZipArchive]::new($stream, 'Create', $true)
        try {
            $entry = $zip.CreateEntry("$id/manifest.json")
            $writer = [IO.StreamWriter]::new($entry.Open())
            try { $writer.WriteLine($manifest) } finally { $writer.Dispose() }
        } finally { $zip.Dispose() }
        Save-CoIReleasePackage $stream $root $id '1.2.3' $hash
        Assert-CoIReleasePackage $root $hash $path
        $failure = 'ZIP does not match'
        Assert-Rejected { Assert-CoIReleasePackage $root ('B' * 64) $path } $failure
        Copy-Item -LiteralPath $path -Destination "$root/other.zip"
        Assert-Rejected { Assert-CoIReleasePackage $root $hash "$root/other.zip" } $failure
        Add-Content -LiteralPath $path -Value 'changed'
        Assert-Rejected { Assert-CoIReleasePackage $root $hash $path } $failure
        Save-CoIReleasePackage $stream $root $id '1.2.3' $hash
        Assert-CoIReleasePackage $root $hash $path
        Assert-Rejected { Assert-CoIReleasePackage $root $hash "$root/archive/$id-1.2.3.zip" } $failure
        Write-Host "PASS $id verified, missing, stale, renamed, altered and archived package checks."
    } finally { $stream.Dispose() }
}
