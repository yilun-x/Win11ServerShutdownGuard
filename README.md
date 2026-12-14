# Win11 Server Shutdown Guard v2.0.0

Keep a Windows 11 home server, shared workstation, or long-running job online when someone presses the power button by mistake. The guard hides common power controls and lets you shut down or restart from the system tray with a password.

[Download v2.0.0 installer](https://github.com/yilun-x/Win11ServerShutdownGuard/releases/download/v2.0.0/Win11ServerShutdownGuard_Setup.exe) · [Installation and removal](INSTALL.md) · [Help and troubleshooting](HELP.md) · [MIT license](LICENSE)

## Screenshots

### Protection settings

Choose which power controls to hide, how Windows handles the physical power button, and whether the guard starts at sign-in.

![Protection settings with the language selector and all four protection options enabled](screenshots/001.png)

### System tray menu

Right-click the blue shield to shut down or restart, change your password, or view the interception log.

![System tray menu showing password-protected actions and the interception log](screenshots/002.jpg)

## Quick start

1. On Windows 11, open `Win11ServerShutdownGuard_Setup.exe` and approve the administrator prompt. The installer is unsigned.
2. Choose a language and select **Install**. The wizard builds the app locally using the .NET Framework 4.x compiler.
3. On first use, set a shutdown password of at least four characters. Review the options and select **Save & Enable Protection**. Windows Explorer may restart.
4. To shut down or restart, save your work first. Right-click the shield, choose **Authorized Shut down** or **Authorized Restart**, and confirm with your shutdown password. The action starts immediately.

You can also [install from source](INSTALL.md#install-from-source) or [build the installer](INSTALL.md#build-a-single-file-installer). The [v1.0.0 release](https://github.com/yilun-x/Win11ServerShutdownGuard/releases/tag/v1.0.0) uses the older setup process.

## How protection works

- **Windows menus** – Hide power options in Start and the Alt+F4 dialog, and hide the power button on the lock and sign-in screens.
- **Buttons and sleep** – Ignore short power and sleep button presses and lid closure. This option also disables automatic sleep and hibernation on AC power.
- **Background protection** – The guard tries to cancel unexpected shutdown requests while running. It can start with administrator privileges at sign-in and records attempted shutdowns in a log.

The guard helps prevent accidents. It cannot stop a hardware power cut, administrator overrides, or every Windows restart. Record your current power settings before installation. Uninstalling may leave some power settings changed.

## Languages

The app detects the Windows display language. Open **Protection Settings → Language** to choose English, 简体中文, 繁體中文, 日本語, 한국어, Español, Français, or Deutsch. Some prompts use English as a fallback.
