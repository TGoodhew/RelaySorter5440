<#
.SYNOPSIS
  Publishes RelaySorter5440 to .\artifacts\publish, signs its own binaries with Azure Artifact Signing, verifies the
  signatures and zips the result.

.PARAMETER SignScript
  Path to the local signing script (takes file paths; signs, timestamps and verifies).
  Defaults to $env:RELAYSORTER5440_SIGN_SCRIPT. Without it the build still works, unsigned, with a warning.
  The signing account, tools and metadata.json stay outside this repo.
#>
[CmdletBinding()]
param(
    [string]$Configuration = 'Release',
    [string]$Runtime = 'win-x64',
    [string]$SignScript = $env:RELAYSORTER5440_SIGN_SCRIPT
)
$ErrorActionPreference = 'Stop'
$root    = Split-Path $PSScriptRoot -Parent
$project = Join-Path $root 'src\RelaySorter5440\RelaySorter5440.csproj'
$outDir  = Join-Path $root 'artifacts\publish'
$zip     = Join-Path $root 'artifacts\RelaySorter5440.zip'

# Clear the previous build, but keep results\ in case the app was run from there.
if (Test-Path $outDir) {
    Get-ChildItem $outDir -Force | Where-Object Name -ne 'results' | Remove-Item -Recurse -Force
}
dotnet publish $project -c $Configuration -r $Runtime --self-contained false -o $outDir
if ($LASTEXITCODE -ne 0) { throw "dotnet publish failed ($LASTEXITCODE)" }
if (-not (Test-Path (Join-Path $outDir 'relays.json'))) { throw 'relays.json is missing from the publish folder' }

# Only our own binaries; NI / IVI / Spectre / Microsoft files are left alone.
$own = @('RelaySorter5440.exe', 'RelaySorter5440.dll') | ForEach-Object { Join-Path $outDir $_ }

if ($SignScript) {
    if (-not (Test-Path $SignScript)) { throw "Sign script not found: $SignScript" }
    $toSign = @($own | Where-Object { (Get-AuthenticodeSignature $_).Status -ne 'Valid' })
    if ($toSign.Count -gt 0) {
        & pwsh -NoProfile -ExecutionPolicy Bypass -File $SignScript @toSign
        if ($LASTEXITCODE -ne 0) { throw "Signing failed ($LASTEXITCODE)" }
    }
    foreach ($f in $own) {
        $sig = Get-AuthenticodeSignature $f
        if ($sig.Status -ne 'Valid') { throw "$f signature is $($sig.Status)" }
        Write-Host "Signed OK: $(Split-Path $f -Leaf)  ($($sig.SignerCertificate.Subject))"
    }
} else {
    Write-Warning 'No -SignScript (or RELAYSORTER5440_SIGN_SCRIPT) given: binaries are UNSIGNED.'
}

if (Test-Path $zip) { Remove-Item $zip -Force }
Compress-Archive -Path (Get-ChildItem $outDir -Force | Where-Object Name -ne 'results').FullName -DestinationPath $zip
Write-Host "Package: $zip"
