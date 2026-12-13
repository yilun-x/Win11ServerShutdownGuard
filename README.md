# Win11 Server Shutdown Guard

Keep a Windows 11 PC running when someone accidentally presses the power button or reaches for **Shut down** instead of **Sign out**. This system tray app is designed for shared workstations, home servers, and PCs running long jobs.

[Download the latest release](https://github.com/yilun-x/Win11ServerShutdownGuard/releases/latest) · [Setup and removal](GUIDE.md) · [MIT license](LICENSE)

## Quick start

1. Download **Win11ServerShutdownGuard.zip** from Releases. Extract it to a permanent folder that only administrators can modify.
2. Open **ServerShutdownGuard.exe** and approve the administrator prompt. The executable is unsigned.
3. Set a shutdown password of at least four characters. Review the power settings before selecting **Save and enable**. Windows Explorer may restart.
4. To shut down or restart, save your work, right-click the shield in the system tray, choose **Shut down** or **Restart**, and enter your password. The action starts immediately.

## What it does

- Hides common power controls in Start, the Alt+F4 dialog, and the lock and sign-in screens.
- Optionally ignores short power and sleep button presses and lid closure. This also disables automatic sleep and hibernation on AC power.
- Watches for Windows session-end requests and tries to cancel unexpected shutdowns while running.
- Can start with elevated privileges at sign-in. The tray menu includes password changes, policy settings, and an activity log.

**Limits:** This tool helps prevent mistakes. It cannot guarantee uptime or stop forced power loss, administrator actions, or every Windows restart. The password protects tray commands only. Check laptop cooling before changing lid behavior.

## Build from source

On Windows 11, extract the full source archive and run **Install_And_Start.bat**. The PowerShell installer requests administrator rights, builds the C# WinForms app with the .NET Framework compiler, and launches it from `C:\Program Files\Win11ServerShutdownGuard`. No third-party packages are required.

The release executable includes [an elevation manifest](app.manifest). To build it from a Developer Command Prompt with .NET Framework references, run

```bat
csc /target:winexe /optimize+ /win32manifest:app.manifest /r:System.Drawing.dll /r:System.Windows.Forms.dll ServerShutdownGuard.cs
```
