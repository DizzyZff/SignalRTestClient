@echo off
echo ==========================================
echo Building SignalR Test Client MSI
echo ==========================================
echo.

REM Check if WiX is installed
where candle.exe >nul 2>&1
if %errorlevel% neq 0 (
    echo ERROR: WiX Toolset is not installed or not in PATH
    echo.
    echo Please install WiX Toolset from: https://wixtoolset.org/releases/
    echo.
    pause
    exit /b 1
)

echo Building TestClient project...
msbuild TestClient\TestClient.csproj /p:Configuration=Release /p:Platform=AnyCPU
if %errorlevel% neq 0 (
    echo ERROR: Failed to build TestClient project
    pause
    exit /b 1
)

echo.
echo Building MSI installer...
msbuild TestClient.Installer\TestClient.Installer.wixproj /p:Configuration=Release /p:Platform=x86
if %errorlevel% neq 0 (
    echo ERROR: Failed to build installer
    pause
    exit /b 1
)

echo.
echo ==========================================
echo Build completed successfully!
echo MSI location: TestClient.Installer\bin\Release\SignalRTestClient.msi
echo ==========================================
echo.
pause
