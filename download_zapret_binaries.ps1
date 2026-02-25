$ErrorActionPreference = "Stop"

$repo = "bol-van/zapret"
$releaseUrl = "https://api.github.com/repos/$repo/releases/latest"

Write-Host "Fetching latest release info from $releaseUrl..."
$release = Invoke-RestMethod -Uri $releaseUrl

$asset = $release.assets | Where-Object { $_.name -like "zapret-win-bundle-*.zip" } | Select-Object -First 1

if ($asset -eq $null) {
    Write-Host "Warning: Could not find zip bundle in latest release. Trying to download binaries/windows-x86_64 from repo..."
    # As a fallback, maybe we should just instruct to use the cloned repo binaries
    Write-Host "Please copy binaries from the cloned zapret folder into the GUI project."
    exit 1
}

$downloadUrl = $asset.browser_download_url
$outputZip = "zapret_temp.zip"
$extractPath = "zapret_bin"

Write-Host "Downloading $downloadUrl..."
Invoke-WebRequest -Uri $downloadUrl -OutFile $outputZip

Write-Host "Extracting to $extractPath..."
if (Test-Path $extractPath) {
    Remove-Item -Recurse -Force $extractPath
}
Expand-Archive -Path $outputZip -DestinationPath $extractPath -Force

Write-Host "Cleaning up $outputZip..."
Remove-Item $outputZip

Write-Host "Done! Binaries are ready to be included in the project."
