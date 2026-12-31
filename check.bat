@chcp 65001 >nul
@echo off
setlocal
set "SCRIPT_DIR=%~dp0"
cd /d "%SCRIPT_DIR%"
set "SKIP_FORMAT=0"
set "ENABLE_AOT=0"
:parse_args
if "%~1"=="" goto args_done
if /i "%~1"=="--skip-format" (
  set "SKIP_FORMAT=1"
  shift
  goto parse_args
)
if /i "%~1"=="--aot" (
  set "ENABLE_AOT=1"
  shift
  goto parse_args
)
echo 未知参数：%~1
echo 用法：check.bat [--skip-format] [--aot]
exit /b 1
:args_done
echo === 本地质量门禁 ===
echo [1/5] 还原本地工具...
dotnet tool restore || exit /b 1
echo [2/5] 还原 NuGet 包...
dotnet restore StarCrewLauncher.slnx || exit /b 1
if "%SKIP_FORMAT%"=="1" goto check_only
echo [3/5] 格式化代码并检查注释...
dotnet csharpier format . || exit /b 1
dotnet format style StarCrewLauncher.slnx --no-restore || exit /b 1
pwsh -NoProfile -File "%SCRIPT_DIR%check-comments.ps1" || exit /b 1
goto after_style_check
:check_only
echo [3/5] 已跳过格式化，仅检查代码格式与风格...
dotnet csharpier check . || exit /b 1
dotnet format style StarCrewLauncher.slnx --verify-no-changes --no-restore || exit /b 1
pwsh -NoProfile -File "%SCRIPT_DIR%check-comments.ps1" || exit /b 1
:after_style_check
echo [4/5] 构建项目...
dotnet build StarCrewLauncher\StarCrewLauncher.csproj -c CI --nologo --no-restore -p:TreatWarningsAsErrors=true || exit /b 1
echo [5/5] 运行单元测试...
dotnet build tests\StarCrewLauncher.Tests\StarCrewLauncher.Tests.csproj -c CI --nologo --no-restore -p:TreatWarningsAsErrors=true || exit /b 1
set "DOTNET_CLI_TELEMETRY_OPTOUT=1"
set "TESTINGPLATFORM_TELEMETRY_OPTOUT=1"
"%SCRIPT_DIR%tests\StarCrewLauncher.Tests\bin\CI\net10.0-windows10.0.26100.0\StarCrewLauncher.Tests.exe" || exit /b 1
if "%ENABLE_AOT%"=="1" (
  echo === NativeAOT 打包验证 ===
  dotnet publish StarCrewLauncher\StarCrewLauncher.csproj -c Release --nologo -r win-x64 --self-contained -p:Platform=x64 -p:IncludePublishItemsOutputGroup=true -p:PublishAppxPackage=true -p:AppxBundle=Never -p:AppxPackageSigningEnabled=false -p:AppxPackageDir="%TEMP%\scl-check-aot" || exit /b 1
)
echo.
echo [OK] 全部门禁通过。
