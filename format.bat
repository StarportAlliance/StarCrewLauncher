@chcp 65001 >nul
@echo off
cd /d %~dp0
echo === 代码格式化 ===
echo.
echo [1/4] 还原本地工具...
dotnet tool restore || exit /b 1
echo.
echo [2/4] 还原 NuGet 包...
dotnet restore StarportAlliance.StarCrewLauncher.slnx || exit /b 1
echo.
echo [3/4] 格式化...
dotnet csharpier format . || exit /b 1
echo.
echo [4/4] 修正代码风格...
dotnet format style StarportAlliance.StarCrewLauncher.slnx --no-restore || exit /b 1
echo.
echo [OK] 格式化完成。
