# Packs already-published UWPHook builds with Velopack (vpk) and gathers the release assets.
# Used by release.yml (tag builds) and by ci.yml (every push, so packing never breaks silently
# between releases and the installers can be tested from a branch).
#
#   pwsh .github/scripts/pack-release.ps1 -Version 2.15.0 [-PublishRoot publish] [-OutputRoot releases]
#
# Expects <PublishRoot>/<rid>/UWPHook.exe for each runtime (dotnet publish -r <rid> -o publish/<rid>).
# Writes each runtime's vpk output to <OutputRoot>/<rid>, then copies the files to upload into
# <OutputRoot>/upload together with SHA256SUMS.txt.
param(
    [Parameter(Mandatory)][string]$Version,
    [string]$PublishRoot = 'publish',
    [string]$OutputRoot = 'releases',
    [string[]]$Rids = @('win-x64', 'win-arm64')
)

$ErrorActionPreference = 'Stop'

# The runtime most people need. Its installer and portable zip get the names that sort to the top.
$PrimaryRid = 'win-x64'

# What a visitor should read instead of a runtime identifier.
$ArchNames = @{ 'win-x64' = 'Windows-x64'; 'win-arm64' = 'Windows-ARM64' }

function Get-UploadName {
    <#
    .SYNOPSIS
    The name a release asset is uploaded under.

    .DESCRIPTION
    GitHub lists a release's assets sorted by name, case-insensitively, whatever order they were uploaded in, so
    the names alone decide what a visitor sees first. The primary runtime's installer and portable zip are named
    so they sort above everything else ("I" then "P", ahead of "releases.*", "SHA256SUMS" and "UWPHook-*"); the
    other runtime's keep the UWPHook prefix and sort below them. Velopack's own names are left alone for the
    update feed and the packages it lists, because the updater fetches those by name.
    #>
    param([Parameter(Mandatory)][string]$Name, [Parameter(Mandatory)][string]$Rid)

    $arch = $ArchNames[$Rid]
    if (-not $arch) { return $Name }

    $leads = $Rid -eq $PrimaryRid
    switch -Wildcard ($Name) {
        '*Setup.exe'    { if ($leads) { "Install-UWPHook-$Version-$arch.exe" }  else { "UWPHook-$Version-$arch-Installer.exe" } }
        '*Portable.zip' { if ($leads) { "Portable-UWPHook-$Version-$arch.zip" } else { "UWPHook-$Version-$arch-Portable.zip" } }
        default         { $Name }
    }
}

$upload = Join-Path $OutputRoot 'upload'
New-Item -ItemType Directory -Force -Path $upload | Out-Null

foreach ($rid in $Rids) {
    $out = Join-Path $OutputRoot $rid
    # One channel per runtime: Velopack needs a distinct channel for every os/arch it ships,
    # and an installed app only looks for updates in the channel it was packed with.
    vpk pack `
        --packId UWPHook `
        --packVersion $Version `
        --packTitle UWPHook `
        --packAuthors 'Brian Lima' `
        --packDir (Join-Path $PublishRoot $rid) `
        --mainExe UWPHook.exe `
        --icon UWPHook/Resources/hook2.ico `
        --runtime $rid `
        --channel $rid `
        --outputDir $out | Out-Host
    if ($LASTEXITCODE -ne 0) { throw "vpk pack failed for $rid (exit code $LASTEXITCODE)" }

    # Upload the installer, the portable zip, the packages and the releases.<channel>.json feed.
    # Skip the legacy RELEASES file (only for apps migrating from Squirrel, which UWPHook never used)
    # and assets.<channel>.json (vpk's local list of build outputs).
    # (-cnotmatch: case-sensitive, so the releases.<channel>.json feed is kept.)
    $assets = Get-ChildItem $out -File | Where-Object { $_.Name -cnotmatch '^RELEASES' -and $_.Name -notlike 'assets.*.json' }
    if (-not ($assets | Where-Object Name -eq "releases.$rid.json")) { throw "vpk produced no releases.$rid.json feed for $rid." }
    foreach ($file in $assets) {
        $name = Get-UploadName -Name $file.Name -Rid $rid
        $target = Join-Path $upload $name
        if (Test-Path $target) { throw "Two runtimes produced $name; their release assets would overwrite each other." }
        Copy-Item $file.FullName $target
    }
}

$sums = Get-ChildItem $upload -File | Where-Object Name -ne 'SHA256SUMS.txt' | Sort-Object Name | ForEach-Object {
    "$((Get-FileHash $_.FullName -Algorithm SHA256).Hash.ToLowerInvariant())  $($_.Name)"
}
Set-Content -Path (Join-Path $upload 'SHA256SUMS.txt') -Value $sums -Encoding ascii

Get-ChildItem $upload -File | ForEach-Object { "$($_.Name) ($([math]::Round($_.Length / 1MB, 1)) MB)" }
