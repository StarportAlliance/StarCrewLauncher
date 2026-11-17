param(
    [Parameter(Mandatory = $true, Position = 0)][string]$Version,
    [Parameter(Position = 1)][string]$Rid = "win-x64",
    [Parameter(Position = 2)][string]$Certificate = ".certs/StarCrewLauncher.pfx"
)

$ErrorActionPreference = "Stop"
Set-Location $PSScriptRoot

if ($Rid -notin @("win-x64", "win-arm64")) {
    throw "Unsupported rid '$Rid'. Use win-x64 or win-arm64."
}

$arch = if ($Rid -eq "win-arm64") { "ARM64" } else { "x64" }
$archName = if ($Rid -eq "win-arm64") { "arm64" } else { "x64" }

if ($Version -notmatch '^\d+\.\d+\.\d+(\.\d+)?$') {
    throw "Invalid version '$Version'. Use x.y.z or x.y.z.w."
}
$appxVersion = if ($Version.Split('.').Count -eq 3) { "$Version.0" } else { $Version }

$certPath = if ([System.IO.Path]::IsPathRooted($Certificate)) {
    $Certificate
} else {
    Join-Path $PSScriptRoot $Certificate
}
$certPath = [System.IO.Path]::GetFullPath($certPath)
if (-not (Test-Path $certPath)) {
    throw "Signing certificate not found: $certPath"
}

$password = $env:SCL_CERT_PASSWORD
if (-not $password) {
    $secure = Read-Host "PFX password" -AsSecureString
    $password = [System.Net.NetworkCredential]::new("", $secure).Password
}

$manifestDir = Join-Path $PSScriptRoot "obj\packaging\$archName"
New-Item -ItemType Directory -Force -Path $manifestDir | Out-Null
$manifestPath = Join-Path $manifestDir "Package.appxmanifest"
$manifestSource = Join-Path $PSScriptRoot "StarportAlliance.StarCrewLauncher\Package.appxmanifest"
$manifest = Get-Content $manifestSource -Raw
$manifest = [regex]::Replace($manifest, '(<Identity\b[^>]*\bVersion=")[^"]+"', {
        param($match)
        $match.Groups[1].Value + $appxVersion + '"'
    })
Set-Content -Path $manifestPath -Value $manifest -NoNewline -Encoding utf8

dotnet restore StarportAlliance.StarCrewLauncher.slnx
if ($LASTEXITCODE -ne 0) { throw "dotnet restore failed." }

$publishDir = Join-Path $PSScriptRoot "publish\$Rid"
$appPackagesDir = Join-Path $publishDir "AppPackages"
dotnet publish "StarportAlliance.StarCrewLauncher\StarportAlliance.StarCrewLauncher.csproj" `
    -c Release --nologo -r $Rid --self-contained -p:Platform=$arch -p:Version=$appxVersion `
    -p:WindowsPackageType=MSIX -p:SclAppxManifestPath="$manifestPath" `
    -p:PublishAppxPackage=true -p:AppxBundle=Never `
    -p:AppxPackageSigningEnabled=true -p:PackageCertificateKeyFile="$certPath" `
    -p:PackageCertificatePassword="$password" -p:AppxPackageDir="$appPackagesDir"
if ($LASTEXITCODE -ne 0) { throw "dotnet publish failed." }

$msix = Get-ChildItem $appPackagesDir -Recurse -Filter "*.msix" |
    Sort-Object LastWriteTime -Descending |
    Select-Object -First 1
if (-not $msix) { throw "No .msix produced under $appPackagesDir." }

$releaseDir = Join-Path $PSScriptRoot "Releases\$Rid"
New-Item -ItemType Directory -Force -Path $releaseDir | Out-Null
Copy-Item $msix.FullName (Join-Path $releaseDir "StarCrewLauncher-$Rid.msix") -Force

$appInstallerBase = "https://asset.stcrew.app/launcher/msix"
$packageBase = "https://github.com/StarportAlliance/StarCrewLauncher/releases/latest/download"
$appInstaller = @"
<?xml version="1.0" encoding="utf-8"?>
<AppInstaller Uri="$appInstallerBase/$archName.appinstaller" Version="$appxVersion" xmlns="http://schemas.microsoft.com/appx/appinstaller/2017/2">
  <MainPackage Name="StarportAlliance.StarCrewLauncher" Version="$appxVersion" Publisher="CN=Starport Alliance" ProcessorArchitecture="$archName" Uri="$packageBase/StarCrewLauncher-$Rid.msix" />
  <UpdateSettings>
    <OnLaunch HoursBetweenUpdateChecks="0" />
    <AutomaticBackgroundTask />
  </UpdateSettings>
</AppInstaller>
"@
Set-Content -Path (Join-Path $releaseDir "$archName.appinstaller") -Value $appInstaller -Encoding utf8

Write-Host "[OK] $($msix.Name) -> Releases\$Rid\StarCrewLauncher-$Rid.msix"
Write-Host "[OK] appinstaller -> Releases\$Rid\$archName.appinstaller"
