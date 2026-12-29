@chcp 65001 >nul
@echo off
cd /d %~dp0
echo === 本地质量门禁 ===
echo [1/5] 还原本地工具...
dotnet tool restore || exit /b 1
echo [2/5] 还原 NuGet 包...
dotnet restore StarportAlliance.StarCrewLauncher.slnx || exit /b 1
echo [3/5] 检查注释与排版...
pwsh -NoProfile -File "%~dp0check-comments.ps1" || exit /b 1
dotnet csharpier check . || exit /b 1
echo [4/5] 构建主项目（含架构分析器）...
dotnet build StarportAlliance.StarCrewLauncher\StarportAlliance.StarCrewLauncher.csproj -c ReleaseGate --nologo --no-restore -p:TreatWarningsAsErrors=true || exit /b 1
echo [5/5] 构建并运行单元测试...
dotnet build tests\StarCrewLauncher.Tests\StarCrewLauncher.Tests.csproj -c ReleaseGate --nologo --no-restore -p:TreatWarningsAsErrors=true || exit /b 1
set "DOTNET_CLI_TELEMETRY_OPTOUT=1"
set "TESTINGPLATFORM_TELEMETRY_OPTOUT=1"
"%~dp0tests\StarCrewLauncher.Tests\bin\ReleaseGate\net10.0-windows10.0.26100.0\StarCrewLauncher.Tests.exe" || exit /b 1
echo.
echo [OK] 全部门禁通过。
