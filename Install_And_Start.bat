@echo off
cd /d "%~dp0"
if not exist "install.ps1" (
    echo [ERROR] install.ps1 not found! Please extract all files from the ZIP first.
    echo [ERROR] Please extract the ZIP archive before running this file!
    pause
    exit /b 1
)
powershell -NoLogo -NoProfile -ExecutionPolicy Bypass -File ".\install.ps1"
if %errorlevel% neq 0 (
    echo.
    echo Installer failed with error code %errorlevel%.
    pause
)
