@echo off
cd /d "%~dp0"
set "CSC=%SystemRoot%\Microsoft.NET\Framework64\v4.0.30319\csc.exe"
if not exist "%CSC%" set "CSC=%SystemRoot%\Microsoft.NET\Framework\v4.0.30319\csc.exe"
if not exist "%CSC%" (
    echo [ERROR] .NET Framework 4.x compiler not found.
    pause
    exit /b 1
)
taskkill /F /IM Win11ServerShutdownGuard_Setup.exe >nul 2>&1
"%CSC%" /nologo /target:winexe /optimize+ /codepage:65001 /out:"Win11ServerShutdownGuard_Setup.exe" /resource:"ServerShutdownGuard.cs",ServerShutdownGuard.cs /r:System.dll /r:WPF\PresentationCore.dll /r:WPF\PresentationFramework.dll /r:WPF\WindowsBase.dll /r:System.Xaml.dll "SetupWizard.cs"
if %errorlevel% neq 0 (
    echo [ERROR] Build failed.
    pause
    exit /b 1
)
echo [SUCCESS] Built standalone installer: Win11ServerShutdownGuard_Setup.exe
pause
