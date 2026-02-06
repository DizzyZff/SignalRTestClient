@echo off
echo ==========================================
echo Installing SignalR Test Client
echo ==========================================
echo.

set MSI_PATH=TestClient.Installer\bin\Release\SignalRTestClient.msi

if not exist "%MSI_PATH%" (
    echo ERROR: MSI file not found at %MSI_PATH%
    echo Please build the MSI first by running Build-MSI.bat
    echo.
    pause
    exit /b 1
)

echo Installing...
msiexec /i "%MSI_PATH%" /qb

if %errorlevel% equ 0 (
    echo.
    echo ==========================================
    echo Installation completed successfully!
    echo You can find "SignalR Test Client" in your Start Menu
    echo ==========================================
) else (
    echo.
    echo Installation failed or was cancelled.
)

echo.
pause
