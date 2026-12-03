@chcp 65001 >nul
@echo off
cd /d %~dp0
echo === 本地质量门禁 ===
echo [1/4] 还原本地工具...
dotnet tool restore || exit /b 1
echo [2/4] 还原 NuGet 包...
dotnet restore StarportAlliance.StarCrewLauncher.slnx || exit /b 1
echo [3/4] 检查注释与排版...
pwsh -NoProfile -File "%~dp0check-comments.ps1" || exit /b 1
dotnet csharpier check . || exit /b 1
echo [4/4] 构建...
dotnet build StarportAlliance.StarCrewLauncher\StarportAlliance.StarCrewLauncher.csproj -c ReleaseGate --nologo --no-restore -p:TreatWarningsAsErrors=true || exit /b 1
echo.
echo [OK] 全部门禁通过。
