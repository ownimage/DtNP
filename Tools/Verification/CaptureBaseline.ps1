param([Parameter(Mandatory=$true)][string]$OutputDirectory)
$ErrorActionPreference = 'Stop'
$projectRoot = [IO.Path]::GetFullPath((Join-Path $PSScriptRoot '../..'))
$outputRoot = [IO.Path]::GetFullPath($OutputDirectory)
New-Item -ItemType Directory -Force -Path $outputRoot | Out-Null
$release = Join-Path $projectRoot 'Builds/Windows-2026-12-19-Multiplayer'
if (-not (Test-Path -LiteralPath $release)) { throw 'Preserved multiplayer release is missing.' }
$sourceFiles = @(Get-ChildItem (Join-Path $projectRoot 'Assets/Scripts'),(Join-Path $projectRoot 'Assets/Editor'),(Join-Path $projectRoot 'Packages'),(Join-Path $projectRoot 'ProjectSettings') -File -Recurse)
$sourceFiles | ForEach-Object { [pscustomobject]@{Path=$_.FullName.Substring($projectRoot.Length+1);Bytes=$_.Length;SHA256=(Get-FileHash -LiteralPath $_.FullName -Algorithm SHA256).Hash} } | Export-Csv -NoTypeInformation -LiteralPath (Join-Path $outputRoot 'source.csv')
Get-ChildItem -LiteralPath $release -File -Recurse | ForEach-Object { [pscustomobject]@{Path=$_.FullName.Substring($projectRoot.Length+1);Bytes=$_.Length;SHA256=(Get-FileHash -LiteralPath $_.FullName -Algorithm SHA256).Hash} } | Export-Csv -NoTypeInformation -LiteralPath (Join-Path $outputRoot 'preserved-release.csv')
$zip = Join-Path $projectRoot 'Builds/DefendTheNorthPole-Multiplayer-Windows-2026-12-19.zip'
Get-FileHash -LiteralPath $zip -Algorithm SHA256 | ConvertTo-Json | Set-Content -LiteralPath (Join-Path $outputRoot 'preserved-zip.json')
git -C $projectRoot rev-parse HEAD | Set-Content -LiteralPath (Join-Path $outputRoot 'git-head.txt')
git -C $projectRoot status --porcelain=v1 | Set-Content -LiteralPath (Join-Path $outputRoot 'git-status.txt')
[pscustomobject]@{CapturedUtc=[DateTime]::UtcNow.ToString('o');Project=$projectRoot;Release=$release;SourceFiles=$sourceFiles.Count;ReportedDevice='Lenovo Yoga C930 touchscreen laptop';ReportedResolution='4K (verify actual display mode on device)';PhysicalTouchTest='Pending; simulated input is recorded separately'} | ConvertTo-Json | Set-Content -LiteralPath (Join-Path $outputRoot 'baseline.json')
Write-Output "BASELINE_CAPTURE_OK $outputRoot"
