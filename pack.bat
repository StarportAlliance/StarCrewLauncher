@chcp 65001 >nul
@echo off
cd /d %~dp0
echo === 打包 MSIX ===
echo.
if "%~1"=="" (
  echo 用法：pack.bat ^<版本^> [rid] [cert.pfx]
  echo 示例：pack.bat 0.3.0
  echo 说明：rid 为 win-x64 或 win-arm64；证书默认取 .certs\StarCrewLauncher.pfx。
  exit /b 1
)
pwsh -NoProfile -ExecutionPolicy Bypass -File "%~dp0pack.ps1" %*
if errorlevel 1 exit /b 1
