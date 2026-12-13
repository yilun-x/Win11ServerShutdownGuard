try {
    $currentPrincipal = New-Object Security.Principal.WindowsPrincipal([Security.Principal.WindowsIdentity]::GetCurrent())
    if (-not $currentPrincipal.IsInRole([Security.Principal.WindowsBuiltInRole]::Administrator)) {
        Write-Host "Requesting administrator access. Select Yes in the Windows prompt." -ForegroundColor Cyan
        Start-Process -FilePath "powershell.exe" -ArgumentList @("-NoLogo", "-NoProfile", "-ExecutionPolicy", "Bypass", "-File", "`"$PSCommandPath`"") -Verb RunAs
        exit 0
    }

    Write-Host "==================================================" -ForegroundColor Cyan
    Write-Host "  Win11 Server Shutdown Guard - Setup" -ForegroundColor Cyan
    Write-Host "==================================================" -ForegroundColor Cyan
    Write-Host ""

    $scriptDir = Split-Path -Parent $PSCommandPath
    $srcFile = Join-Path $scriptDir "ServerShutdownGuard.cs"
    $installDir = Join-Path $env:ProgramFiles "Win11ServerShutdownGuard"
    $targetCs = Join-Path $installDir "ServerShutdownGuard.cs"
    $targetExe = Join-Path $installDir "ServerShutdownGuard.exe"

    if (-not (Test-Path $srcFile)) {
        Write-Host "[Error] Source file not found: $srcFile" -ForegroundColor Red
        Read-Host "Press Enter to exit"
        exit 1
    }

    if (-not (Test-Path $installDir)) {
        New-Item -ItemType Directory -Path $installDir -Force | Out-Null
    }

    Copy-Item -Path $srcFile -Destination $targetCs -Force

    $csc64 = Join-Path $env:SystemRoot "Microsoft.NET\Framework64\v4.0.30319\csc.exe"
    $csc32 = Join-Path $env:SystemRoot "Microsoft.NET\Framework\v4.0.30319\csc.exe"
    $cscPath = if (Test-Path $csc64) { $csc64 } elseif (Test-Path $csc32) { $csc32 } else { $null }

    if (-not $cscPath) {
        Write-Host "[Error] .NET Framework 4.x compiler (csc.exe) not found." -ForegroundColor Red
        Read-Host "Press Enter to exit"
        exit 1
    }

    Get-Process -Name "ServerShutdownGuard" -ErrorAction SilentlyContinue | Stop-Process -Force -ErrorAction SilentlyContinue
    Start-Sleep -Milliseconds 300

    Write-Host "Building ServerShutdownGuard.exe locally..." -ForegroundColor Yellow

    $outLog = Join-Path $env:TEMP "Win11Guard_compile_out.txt"
    $errLog = Join-Path $env:TEMP "Win11Guard_compile_err.txt"
    $cscArgs = @(
        "/nologo",
        "/target:winexe",
        "/optimize+",
        "/codepage:65001",
        "`"/out:$targetExe`"",
        "/r:System.dll",
        "/r:System.Drawing.dll",
        "/r:System.Windows.Forms.dll",
        "`"$targetCs`""
    )

    $proc = Start-Process -FilePath $cscPath -ArgumentList $cscArgs -Wait -NoNewWindow -PassThru -RedirectStandardOutput $outLog -RedirectStandardError $errLog
    if ($proc.ExitCode -ne 0) {
        Write-Host "[Error] Compilation failed (exit code $($proc.ExitCode))." -ForegroundColor Red
        if (Test-Path $outLog) { Get-Content $outLog | Write-Host -ForegroundColor Red }
        if (Test-Path $errLog) { Get-Content $errLog | Write-Host -ForegroundColor Red }
        Read-Host "Press Enter to exit"
        exit 1
    }

    Write-Host "[Success] Built $targetExe" -ForegroundColor Green
    Write-Host "Opening setup..." -ForegroundColor Green
    Start-Process -FilePath $targetExe -WorkingDirectory $installDir
    Write-Host ""
    Write-Host "If setup is not visible, check the taskbar and system tray." -ForegroundColor Cyan
    Read-Host "Press Enter to close setup"
}
catch {
    Write-Host ""
    Write-Host "[Error] $($_.Exception.Message)" -ForegroundColor Red
    Write-Host $_.ScriptStackTrace -ForegroundColor DarkRed
    Read-Host "Press Enter to exit"
    exit 1
}
