# Copyright (c) 2026 Kayser. Licensed under the MIT License.
# A release is tested before the preparation commit, then packaged from a normal Release build.
# Keep the SHA-256 of those exact ZIP bytes separate from the candidate's source fingerprint.
function Save-CoIReleasePackage {
    param(
        [IO.MemoryStream]$Stream,
        [string]$Root,
        [string]$PackageId,
        [string]$Version,
        [string]$Candidate
    )
    $name = "$PackageId-$Version.zip"
    $path = Join-Path $Root $name
    $archive = Join-Path $Root 'archive'
    $Stream.Position = 0
    $hash = (Get-FileHash -InputStream $Stream -Algorithm SHA256).Hash

    # Call only after checking the in-memory archive and rechecking the candidate.
    $null = New-Item -ItemType Directory -Path $archive -Force
    foreach ($oldZip in Get-ChildItem -LiteralPath $Root -Filter "$PackageId-*.zip" -File) {
        Move-Item -LiteralPath $oldZip.FullName -Destination (Join-Path $archive $oldZip.Name) -Force
        Write-Host "Archived: $($oldZip.Name)"
    }
    $output = [IO.File]::Open($path, [IO.FileMode]::CreateNew)
    try { $Stream.WriteTo($output) } finally { $output.Dispose() }
    if ((Get-FileHash -LiteralPath $path -Algorithm SHA256).Hash -ne $hash) {
        throw "Written ZIP differs from the verified archive: $path"
    }
    # Explicit local Debug packages never qualify for release.
    if ($Candidate) {
        $receipt = Join-Path $Root 'artifacts/regression/package.json'
        [ordered]@{ candidate = $Candidate; file = $name; sha256 = $hash } |
            ConvertTo-Json | Set-Content -LiteralPath $receipt -Encoding utf8
        Write-Host "Recorded SHA-256 $hash"
    }
    Write-Host "Created package: $path"
}

function Assert-CoIReleasePackage {
    param([string]$Root, [string]$Candidate, [string]$ZipPath)
    $receipt = Join-Path $Root 'artifacts/regression/package.json'
    if (!(Test-Path -LiteralPath $receipt -PathType Leaf)) { throw 'No verified release ZIP on record.' }
    $record = Get-Content -LiteralPath $receipt -Raw | ConvertFrom-Json
    $manifest = Get-Content -LiteralPath "$Root/manifest.json" -Raw | ConvertFrom-Json
    $name = "$($manifest.id)-$($manifest.version).zip"
    if (!$Candidate -or $record.candidate -cne $Candidate -or $record.file -cne $name -or
        (Split-Path -Leaf $ZipPath) -cne $name -or
        (Get-FileHash -LiteralPath $ZipPath -Algorithm SHA256).Hash -ne $record.sha256) {
        throw "ZIP does not match the verified release package for this candidate: $ZipPath"
    }
    Write-Host "Verified $name SHA-256 $($record.sha256)"
}
