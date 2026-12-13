# Setup and removal

## Choose one setup method

- **Release ZIP** — Extract all files to a permanent, administrator-controlled folder and launch ServerShutdownGuard.exe. Keep the executable in place if you enable startup at sign-in.
- **Source ZIP** — Run Install_And_Start.bat to compile and install the program locally. This requires Windows PowerShell and the .NET Framework 4.x compiler.

Before enabling protection, note your current power plan, button actions, lid behavior, sleep timers, and any custom shutdown policies. The app does not back up these settings.

## Daily use

Right-click the shield in the notification area. Choose **Protection settings** to adjust the options or **Change password** to replace the shutdown password. This password is separate from your Windows password. Keep it somewhere safe.

**View log** opens guard.log. The log and config.dat are stored in `%ProgramData%\Win11ServerShutdownGuard`. The configuration stores a salted PBKDF2 password hash.

## Stop or remove the guard

**Exit guard** stops the running app. Policies and automatic startup can remain active.

1. Open **Protection settings**, enter your password, and choose **Reset policies and exit**. This requests removal of the startup task and resets selected power controls.
2. Check Windows Power Options. Restore your preferred button, lid, sleep, and hibernation settings manually. The reset does not restore every original value.
3. Remove the extracted app folder or the installed files in `%ProgramFiles%\Win11ServerShutdownGuard`. Remove the app's ProgramData folder only if you no longer need the saved configuration and logs.

Launching the app again with the saved configuration can reapply the policies.
