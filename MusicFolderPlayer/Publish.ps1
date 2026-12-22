param([ValidateSet('win-x64','win-arm64')][string]$Runtime='win-x64')
$ErrorActionPreference='Stop'
$project=Join-Path $PSScriptRoot 'MusicFolderPlayer.csproj'
$releaseVersion=([xml](Get-Content -LiteralPath $project -Raw)).Project.PropertyGroup.Version
$destination=Join-Path $PSScriptRoot "artifacts\$Runtime-$releaseVersion"
dotnet publish $project -c Release -r $Runtime --self-contained true -p:PublishSingleFile=true -p:EnableCompressionInSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true -p:PublishTrimmed=false -p:DebugType=None -o $destination
if ($LASTEXITCODE -ne 0) { throw 'Publish failed.' }
Copy-Item -LiteralPath (Join-Path $PSScriptRoot 'README.md') -Destination $destination
Copy-Item -LiteralPath (Join-Path $PSScriptRoot 'THIRD-PARTY-NOTICES.md') -Destination $destination
Copy-Item -LiteralPath (Join-Path $PSScriptRoot 'Licenses') -Destination $destination -Recurse -Force
Copy-Item -LiteralPath (Join-Path $PSScriptRoot 'ThirdPartySources') -Destination $destination -Recurse -Force
Write-Host "Ready: $destination\MusicFolderPlayer.exe"
