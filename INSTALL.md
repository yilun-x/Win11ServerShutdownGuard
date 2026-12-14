# Installation and removal

The current version uses a graphical setup wizard. For the original portable ZIP, see the [v1.0.0 guide](https://github.com/yilun-x/Win11ServerShutdownGuard/blob/v1.0.0/GUIDE.md).

## Before you start

- You need Windows 11, administrator access, and the .NET Framework 4.x compiler (`csc.exe`). Both installation methods compile the guard on the destination PC.
- Record your power button, sleep button, lid, timeout, and shutdown policy settings. The guard does not back them up.
- If you are upgrading, exit the old guard first. Setup stops running copies of `ServerShutdownGuard.exe`. Existing settings and the shutdown password may carry over.

## Install from the v2.0.0 release

Open the [v2.0.0 release](https://github.com/yilun-x/Win11ServerShutdownGuard/releases/tag/v2.0.0) and download `Win11ServerShutdownGuard_Setup.exe` under **Assets**. The installer is unsigned. Verify the download, open it, approve the administrator prompt, and follow steps 3 and 4 below.

## Install from source

1. [Download the source ZIP](https://github.com/yilun-x/Win11ServerShutdownGuard/archive/refs/heads/main.zip) and extract the entire archive.
2. Run `Setup.bat` from the folder containing `SetupWizard.cs` and `ServerShutdownGuard.cs`. The script compiles the wizard and opens it. Approve the Windows administrator prompt.
3. Choose the language, decide whether to create a desktop shortcut, and select **Install**. The wizard installs the app in `%ProgramFiles%\Win11ServerShutdownGuard` and adds Start menu shortcuts.
4. On first launch, enter and confirm a shutdown password of at least four characters. Review the options and select **Save & Enable Protection**. Windows Explorer may restart. If a saved configuration already exists, review it under **Protection Settings** in the tray menu.

The blue shield in the notification area indicates that the guard is running. See the [screenshots](README.md#screenshots) and [usage guide](HELP.md).

## Build a single-file installer

Run `Build_Release_Setup_EXE.bat` in the extracted source folder. It creates `Win11ServerShutdownGuard_Setup.exe` beside the script, embedding the guard source in the wizard. Open this executable on the target PC, approve the administrator prompt, and follow steps 3 and 4 above.

## Uninstall

Save any logs you need before removal. The uninstaller attempts to remove the entire installation folder and the configuration and logs in `%ProgramData%\Win11ServerShutdownGuard`. Keep unrelated files out of both folders.

Choose one of these options, enter the guard password if configured, and confirm removal.

- **Windows Settings → Apps → Installed apps → Win11 Server Shutdown Guard → Uninstall**
- **Start → Win11 Server Shutdown Guard → Uninstall Win11 Server Shutdown Guard**
- **Tray menu → Uninstall Software** or **Protection Settings → Restore Defaults & Uninstall**

The uninstaller removes the startup task and resets selected policies. Check Windows Power Options afterward. You may need to restore your original power button, sleep button, lid, and sleep or hibernation settings manually.
