# Help and troubleshooting

Right-click the blue shield in the Windows notification area to open the [tray menu](README.md#system-tray-menu). If the shield is hidden, check the overflow menu beside the clock.

## Shut down or restart

Save your work first. Choose **Authorized Shut down** or **Authorized Restart**, enter the shutdown password you set in the guard, and confirm. The command runs immediately. The guard password is separate from your Windows sign-in password.

## Change settings or language

Open **Protection Settings**, enter your guard password, and review the checkboxes. Select a display language under **Language** and choose **Save & Apply**. Changing the Start menu policy may restart Windows Explorer.

The physical power button option also changes the sleep button and lid action on both AC and battery power. It disables automatic sleep and hibernation on AC power. Check these settings before closing a laptop lid.

## Change the password

Select **Change Password**, enter your current password, then enter and confirm the new password. The guard stores a salted PBKDF2 hash in `%ProgramData%\Win11ServerShutdownGuard\config.dat`. It cannot display a forgotten password.

## Check the log

Choose **View Interception Log** to open `%ProgramData%\Win11ServerShutdownGuard\guard.log`. An entry records an attempt to block a shutdown. Windows may still complete the shutdown.

## Common questions

**Why are power controls still hidden after I exit?**

**Exit Guard** stops background interception. The Windows policies and startup task can remain active. Reopen the app to change the settings, or follow the [removal instructions](INSTALL.md#uninstall).

**Can the guard stop a long press of the physical power button?**

No. A long press can cut power at the hardware level. The guard handles short presses through the Windows power plan.

**Why does setup fail to start?**

Extract the complete source archive before running `Setup.bat`. Check that both C# files are beside the script and that the .NET Framework 4.x compiler is available. The wizard also needs administrator approval. Locally built executables are unsigned. If Windows displays a warning, verify the source before proceeding.
