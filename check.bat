@chcp 65001 >nul
@echo off
cd /d %~dp0
echo === 本地质量门禁 ===
echo [1/5] 还原本地工具...
dotnet tool restore || exit /b 1
echo [2/5] 还原 NuGet 包...
dotnet restore StarportAlliance.StarCrewLauncher.slnx || exit /b 1
echo [3/5] 检查注释...
pwsh -NoProfile -File "%~dp0check-comments.ps1" || exit /b 1
echo [4/5] 检查排版与代码风格...
dotnet csharpier check . || exit /b 1
dotnet format style StarportAlliance.StarCrewLauncher.slnx --verify-no-changes --no-restore || exit /b 1
echo [5/5] 构建...
dotnet build StarportAlliance.StarCrewLauncher\StarportAlliance.StarCrewLauncher.csproj -c ReleaseGate --nologo --no-restore -p:TreatWarningsAsErrors=true || exit /b 1
echo.
echo [OK] 全部门禁通过。
