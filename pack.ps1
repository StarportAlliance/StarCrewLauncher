param(
    [Parameter(Mandatory = $true, Position = 0)][string]$Version,
    [Parameter(Position = 1)][string]$Rid = "win-x64",
    [Parameter(Position = 2)][string]$Certificate = ".certs/StarCrewLauncher.pfx"
)

$ErrorActionPreference = "Stop"
Set-Location $PSScriptRoot

if ($Rid -notin @("win-x64", "win-arm64")) {
    throw "不支持的 rid：$Rid。"
}

$arch = if ($Rid -eq "win-arm64") { "ARM64" } else { "x64" }
$archName = if ($Rid -eq "win-arm64") { "arm64" } else { "x64" }

if ($Version -notmatch '^\d+\.\d+\.\d+(\.\d+)?$') {
    throw "版本号无效：$Version，请使用 x.y.z 或 x.y.z.w 格式。"
}
$appxVersion = if ($Version.Split('.').Count -eq 3) { "$Version.0" } else { $Version }

$certPath = if ([System.IO.Path]::IsPathRooted($Certificate)) {
    $Certificate
} else {
    Join-Path $PSScriptRoot $Certificate
}
$certPath = [System.IO.Path]::GetFullPath($certPath)
if (-not (Test-Path $certPath)) {
    throw "找不到签名证书：$certPath"
}

$password = $env:SCL_CERT_PASSWORD
if (-not $password) {
    $secure = Read-Host "PFX 密码" -AsSecureString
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
if ($LASTEXITCODE -ne 0) { throw "dotnet restore 失败。" }

$publishDir = Join-Path $PSScriptRoot "publish\$Rid"
$appPackagesDir = Join-Path $publishDir "AppPackages"
dotnet publish "StarportAlliance.StarCrewLauncher\StarportAlliance.StarCrewLauncher.csproj" `
    -c Release --nologo -r $Rid --self-contained -p:Platform=$arch -p:Version=$appxVersion `
    -p:SclAppxManifestPath="$manifestPath" `
    -p:PublishAppxPackage=true -p:AppxBundle=Never `
    -p:AppxPackageSigningEnabled=true -p:PackageCertificateKeyFile="$certPath" `
    -p:PackageCertificatePassword="$password" -p:AppxPackageDir="$appPackagesDir"
if ($LASTEXITCODE -ne 0) { throw "dotnet publish 失败。" }

$msix = Get-ChildItem $appPackagesDir -Recurse -Filter "*.msix" |
    Sort-Object LastWriteTime -Descending |
    Select-Object -First 1
if (-not $msix) { throw "$appPackagesDir 下未生成 .msix 文件。" }

$releaseDir = Join-Path $PSScriptRoot "Releases\$Rid"
New-Item -ItemType Directory -Force -Path $releaseDir | Out-Null
Copy-Item $msix.FullName (Join-Path $releaseDir "StarCrewLauncher-$Rid.msix") -Force

$appInstallerBase = "https://asset.stcrew.app/launcher/msix"
$packageBase = "https://github.com/StarportAlliance/StarCrewLauncher/releases/latest/download"
$appInstaller = @"
<?xml version="1.0" encoding="utf-8"?>
<s3:AppInstaller Uri="$appInstallerBase/$archName.appinstaller" Version="$appxVersion" xmlns="http://schemas.microsoft.com/appx/appinstaller/2018">
  <s3:MainPackage Name="StarportAlliance.StarCrewLauncher" Version="$appxVersion" Publisher="CN=Starport Alliance" ProcessorArchitecture="$archName" Uri="$packageBase/StarCrewLauncher-$Rid.msix" />
  <s3:UpdateSettings>
    <s3:OnLaunch ShowPrompt="true" HoursBetweenUpdateChecks="12" />
  </s3:UpdateSettings>
</s3:AppInstaller>
"@
Set-Content -Path (Join-Path $releaseDir "$archName.appinstaller") -Value $appInstaller -Encoding utf8

Write-Host "[OK] $($msix.Name) -> Releases\$Rid\StarCrewLauncher-$Rid.msix"
Write-Host "[OK] appinstaller -> Releases\$Rid\$archName.appinstaller"
