@echo off
cd /d "%~dp0"
if not exist "ServerShutdownGuard.cs" (
    echo [ERROR] Please extract all files from the ZIP archive before running Setup.bat!
    pause
    exit /b 1
)
set "CSC=%SystemRoot%\Microsoft.NET\Framework64\v4.0.30319\csc.exe"
if not exist "%CSC%" set "CSC=%SystemRoot%\Microsoft.NET\Framework\v4.0.30319\csc.exe"
if not exist "%CSC%" (
    echo [ERROR] .NET Framework 4.x compiler not found.
    pause
    exit /b 1
)
taskkill /F /IM Win11ServerShutdownGuard_Setup.exe >nul 2>&1
set "OUT_EXE=%TEMP%\Win11ServerShutdownGuard_Setup.exe"
del /F /Q "%OUT_EXE%" >nul 2>&1
"%CSC%" /nologo /target:winexe /optimize+ /codepage:65001 /out:"%OUT_EXE%" /resource:"ServerShutdownGuard.cs",ServerShutdownGuard.cs /r:System.dll /r:WPF\PresentationCore.dll /r:WPF\PresentationFramework.dll /r:WPF\WindowsBase.dll /r:System.Xaml.dll "SetupWizard.cs"
if %errorlevel% neq 0 (
    echo [ERROR] Failed to launch installer wizard.
    pause
    exit /b 1
)
start "" "%OUT_EXE%"
