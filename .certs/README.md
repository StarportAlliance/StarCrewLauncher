# 生成发行签名

生成与清单 Publisher 一致的自签名证书，`pack.bat` 会在
`.certs\StarCrewLauncher.pfx` 读取，密码来自 `SCL_CERT_PASSWORD` 或交互输入。

```powershell
$cert = New-SelfSignedCertificate -Type CodeSigningCert -Subject "CN=Starport Alliance" -FriendlyName "StarCrewLauncher" -CertStoreLocation Cert:\CurrentUser\My -KeyExportPolicy Exportable -NotAfter (Get-Date).AddYears(1)
New-Item -ItemType Directory -Force .certs | Out-Null
Export-PfxCertificate -Cert $cert -FilePath .certs\StarCrewLauncher.pfx -Password (Read-Host -AsSecureString "PFX password")
Remove-Item "Cert:\CurrentUser\My\$($cert.Thumbprint)"
```