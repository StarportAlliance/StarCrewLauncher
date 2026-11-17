@echo off
cd /d %~dp0
echo === StarCrew Launcher: pack MSIX ===
echo.
if "%~1"=="" (
  echo Usage: pack.bat ^<version^> [rid] [cert.pfx]
  echo Example: pack.bat 0.3.0
  echo Note: rid is win-x64 or win-arm64; cert defaults to .certs\StarCrewLauncher.pfx.
  exit /b 1
)
pwsh -NoProfile -ExecutionPolicy Bypass -File "%~dp0pack.ps1" %*
if errorlevel 1 exit /b 1
