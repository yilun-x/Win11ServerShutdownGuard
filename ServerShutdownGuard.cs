using System;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.IO;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using System.Text;
using System.Threading;
using System.Windows.Forms;
using Microsoft.Win32;

namespace Win11ServerShutdownGuard
{
    internal static class NativeMethods
    {
        public const int WM_QUERYENDSESSION = 0x0011;
        public const int WM_ENDSESSION = 0x0016;

        [DllImport("user32.dll", SetLastError = true, CharSet = CharSet.Unicode)]
        public static extern bool ShutdownBlockReasonCreate(IntPtr hWnd, string pwszReason);

        [DllImport("user32.dll", SetLastError = true)]
        public static extern bool ShutdownBlockReasonDestroy(IntPtr hWnd);

        [DllImport("user32.dll")]
        public static extern bool SetProcessDPIAware();
    }

    internal class GuardConfig
    {
        public string SaltBase64 { get; set; }
        public string HashBase64 { get; set; }
        public bool HideStartMenuPower { get; set; }
        public bool HideLockScreenPower { get; set; }
        public bool DisablePhysicalPowerButton { get; set; }
        public bool AutoStartOnLogon { get; set; }

        public GuardConfig()
        {
            HideStartMenuPower = true;
            HideLockScreenPower = true;
            DisablePhysicalPowerButton = true;
            AutoStartOnLogon = true;
        }
    }

    internal static class ConfigManager
    {
        private static readonly string ConfigDir = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.CommonApplicationData),
            "Win11ServerShutdownGuard");

        private static readonly string ConfigPath = Path.Combine(ConfigDir, "config.dat");
        private static readonly string LogPath = Path.Combine(ConfigDir, "guard.log");

        public static bool Exists()
        {
            return File.Exists(ConfigPath);
        }

        public static void Log(string message)
        {
            try
            {
                Directory.CreateDirectory(ConfigDir);
                string line = string.Format("[{0}] {1}{2}",
                    DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss"),
                    message,
                    Environment.NewLine);
                File.AppendAllText(LogPath, line, Encoding.UTF8);
            }
            catch
            {
            }
        }

        public static string GetLogPath()
        {
            return LogPath;
        }

        public static void SetPassword(GuardConfig cfg, string password)
        {
            byte[] salt = new byte[16];
            using (RNGCryptoServiceProvider rng = new RNGCryptoServiceProvider())
            {
                rng.GetBytes(salt);
            }
            byte[] hash = DeriveKey(password, salt);
            cfg.SaltBase64 = Convert.ToBase64String(salt);
            cfg.HashBase64 = Convert.ToBase64String(hash);
        }

        public static bool VerifyPassword(GuardConfig cfg, string password)
        {
            if (cfg == null || string.IsNullOrEmpty(cfg.SaltBase64) || string.IsNullOrEmpty(cfg.HashBase64))
            {
                return false;
            }
            byte[] salt = Convert.FromBase64String(cfg.SaltBase64);
            byte[] expected = Convert.FromBase64String(cfg.HashBase64);
            byte[] actual = DeriveKey(password, salt);
            if (actual.Length != expected.Length)
            {
                return false;
            }
            int diff = 0;
            for (int i = 0; i < actual.Length; i++)
            {
                diff |= actual[i] ^ expected[i];
            }
            return diff == 0;
        }

        private static byte[] DeriveKey(string password, byte[] salt)
        {
            using (Rfc2898DeriveBytes pbkdf2 = new Rfc2898DeriveBytes(password, salt, 50000))
            {
                return pbkdf2.GetBytes(32);
            }
        }

        public static void Save(GuardConfig cfg)
        {
            Directory.CreateDirectory(ConfigDir);
            StringBuilder sb = new StringBuilder();
            sb.AppendLine("Salt=" + (cfg.SaltBase64 ?? ""));
            sb.AppendLine("Hash=" + (cfg.HashBase64 ?? ""));
            sb.AppendLine("HideStartMenuPower=" + cfg.HideStartMenuPower.ToString());
            sb.AppendLine("HideLockScreenPower=" + cfg.HideLockScreenPower.ToString());
            sb.AppendLine("DisablePhysicalPowerButton=" + cfg.DisablePhysicalPowerButton.ToString());
            sb.AppendLine("AutoStartOnLogon=" + cfg.AutoStartOnLogon.ToString());
            File.WriteAllText(ConfigPath, sb.ToString(), Encoding.UTF8);
        }

        public static GuardConfig Load()
        {
            GuardConfig cfg = new GuardConfig();
            if (!File.Exists(ConfigPath))
            {
                return cfg;
            }
            string[] lines = File.ReadAllLines(ConfigPath, Encoding.UTF8);
            foreach (string raw in lines)
            {
                int idx = raw.IndexOf('=');
                if (idx <= 0) continue;
                string key = raw.Substring(0, idx).Trim();
                string val = raw.Substring(idx + 1).Trim();
                bool tmp;
                if (key == "Salt") cfg.SaltBase64 = val;
                else if (key == "Hash") cfg.HashBase64 = val;
                else if (key == "HideStartMenuPower" && bool.TryParse(val, out tmp)) cfg.HideStartMenuPower = tmp;
                else if (key == "HideLockScreenPower" && bool.TryParse(val, out tmp)) cfg.HideLockScreenPower = tmp;
                else if (key == "DisablePhysicalPowerButton" && bool.TryParse(val, out tmp)) cfg.DisablePhysicalPowerButton = tmp;
                else if (key == "AutoStartOnLogon" && bool.TryParse(val, out tmp)) cfg.AutoStartOnLogon = tmp;
            }
            return cfg;
        }
    }

    internal static class SystemPolicyHelper
    {
        private const string TaskName = "Win11ServerShutdownGuard";

        public static void ApplyAll(GuardConfig cfg, bool restartExplorerIfNeeded)
        {
            bool explorerChanged = false;

            using (RegistryKey expKey = Registry.CurrentUser.CreateSubKey(
                @"Software\Microsoft\Windows\CurrentVersion\Policies\Explorer"))
            {
                if (expKey != null)
                {
                    object oldVal = expKey.GetValue("NoClose");
                    int target = cfg.HideStartMenuPower ? 1 : 0;
                    if (oldVal == null || Convert.ToInt32(oldVal) != target)
                    {
                        explorerChanged = true;
                    }
                    if (cfg.HideStartMenuPower)
                    {
                        expKey.SetValue("NoClose", 1, RegistryValueKind.DWord);
                    }
                    else
                    {
                        expKey.DeleteValue("NoClose", false);
                    }
                }
            }

            SetPolicyManagerStartValue("HideShutDown", cfg.HideStartMenuPower);
            SetPolicyManagerStartValue("HideRestart", cfg.HideStartMenuPower);
            SetPolicyManagerStartValue("HideSleep", cfg.HideStartMenuPower);
            SetPolicyManagerStartValue("HideHibernate", cfg.HideStartMenuPower);

            using (RegistryKey sysKey = Registry.LocalMachine.CreateSubKey(
                @"SOFTWARE\Microsoft\Windows\CurrentVersion\Policies\System"))
            {
                if (sysKey != null)
                {
                    sysKey.SetValue("shutdownwithoutlogon", cfg.HideLockScreenPower ? 0 : 1, RegistryValueKind.DWord);
                }
            }

            if (cfg.DisablePhysicalPowerButton)
            {
                RunHidden("powercfg.exe", "/setacvalueindex SCHEME_CURRENT SUB_BUTTONS PBUTTONACTION 0");
                RunHidden("powercfg.exe", "/setdcvalueindex SCHEME_CURRENT SUB_BUTTONS PBUTTONACTION 0");
                RunHidden("powercfg.exe", "/setacvalueindex SCHEME_CURRENT SUB_BUTTONS SBUTTONACTION 0");
                RunHidden("powercfg.exe", "/setdcvalueindex SCHEME_CURRENT SUB_BUTTONS SBUTTONACTION 0");
                RunHidden("powercfg.exe", "/setacvalueindex SCHEME_CURRENT SUB_BUTTONS LIDACTION 0");
                RunHidden("powercfg.exe", "/setdcvalueindex SCHEME_CURRENT SUB_BUTTONS LIDACTION 0");
                RunHidden("powercfg.exe", "/change standby-timeout-ac 0");
                RunHidden("powercfg.exe", "/change hibernate-timeout-ac 0");
                RunHidden("powercfg.exe", "/setactive SCHEME_CURRENT");
            }
            else
            {
                RunHidden("powercfg.exe", "/setacvalueindex SCHEME_CURRENT SUB_BUTTONS PBUTTONACTION 3");
                RunHidden("powercfg.exe", "/setdcvalueindex SCHEME_CURRENT SUB_BUTTONS PBUTTONACTION 3");
                RunHidden("powercfg.exe", "/setactive SCHEME_CURRENT");
            }

            if (cfg.AutoStartOnLogon)
            {
                string exePath = Application.ExecutablePath;
                string args = string.Format(
                    "/create /tn \"{0}\" /tr \"\\\"{1}\\\"\" /sc onlogon /rl highest /f",
                    TaskName, exePath);
                RunHidden("schtasks.exe", args);
            }
            else
            {
                RunHidden("schtasks.exe", string.Format("/delete /tn \"{0}\" /f", TaskName));
            }

            if (restartExplorerIfNeeded && explorerChanged)
            {
                RestartExplorer();
            }

            ConfigManager.Log(string.Format(
                "Policies applied: hide Start power options={0}, hide lock screen power button={1}, disable power button={2}, start at sign-in={3}",
                cfg.HideStartMenuPower, cfg.HideLockScreenPower,
                cfg.DisablePhysicalPowerButton, cfg.AutoStartOnLogon));
        }

        public static void RestoreAllDefaults()
        {
            GuardConfig reset = new GuardConfig();
            reset.HideStartMenuPower = false;
            reset.HideLockScreenPower = false;
            reset.DisablePhysicalPowerButton = false;
            reset.AutoStartOnLogon = false;
            ApplyAll(reset, true);
            ConfigManager.Log("Power policy reset requested.");
        }

        private static void SetPolicyManagerStartValue(string name, bool hide)
        {
            try
            {
                string subKey = @"SOFTWARE\Microsoft\PolicyManager\default\Start\" + name;
                using (RegistryKey key = Registry.LocalMachine.CreateSubKey(subKey))
                {
                    if (key != null)
                    {
                        key.SetValue("value", hide ? 1 : 0, RegistryValueKind.DWord);
                    }
                }
            }
            catch
            {
            }
        }

        private static void RestartExplorer()
        {
            try
            {
                Process[] procs = Process.GetProcessesByName("explorer");
                foreach (Process p in procs)
                {
                    try { p.Kill(); } catch { }
                }
                Thread.Sleep(400);
                Process.Start("explorer.exe");
            }
            catch
            {
            }
        }

        public static void RunHidden(string fileName, string arguments)
        {
            try
            {
                ProcessStartInfo psi = new ProcessStartInfo();
                psi.FileName = fileName;
                psi.Arguments = arguments;
                psi.CreateNoWindow = true;
                psi.UseShellExecute = false;
                psi.WindowStyle = ProcessWindowStyle.Hidden;
                using (Process p = Process.Start(psi))
                {
                    if (p != null)
                    {
                        p.WaitForExit(5000);
                    }
                }
            }
            catch
            {
            }
        }
    }

    internal class PasswordPromptForm : Form
    {
        private TextBox txtPassword;
        private Button btnOk;
        private Button btnCancel;

        public string EnteredPassword
        {
            get { return txtPassword.Text; }
        }

        public PasswordPromptForm(string title, string promptText, string confirmButtonText)
        {
            this.Text = title;
            this.FormBorderStyle = FormBorderStyle.FixedDialog;
            this.MaximizeBox = false;
            this.MinimizeBox = false;
            this.StartPosition = FormStartPosition.CenterScreen;
            this.TopMost = true;
            this.ClientSize = new Size(380, 165);
            this.Font = new Font("Microsoft YaHei UI", 9.5f);

            Label lbl = new Label();
            lbl.Text = promptText;
            lbl.Location = new Point(20, 18);
            lbl.Size = new Size(340, 42);
            this.Controls.Add(lbl);

            txtPassword = new TextBox();
            txtPassword.UseSystemPasswordChar = true;
            txtPassword.Location = new Point(20, 68);
            txtPassword.Size = new Size(340, 26);
            this.Controls.Add(txtPassword);

            btnOk = new Button();
            btnOk.Text = confirmButtonText;
            btnOk.DialogResult = DialogResult.OK;
            btnOk.Location = new Point(176, 112);
            btnOk.Size = new Size(92, 32);
            this.Controls.Add(btnOk);

            btnCancel = new Button();
            btnCancel.Text = "Cancel";
            btnCancel.DialogResult = DialogResult.Cancel;
            btnCancel.Location = new Point(276, 112);
            btnCancel.Size = new Size(84, 32);
            this.Controls.Add(btnCancel);

            this.AcceptButton = btnOk;
            this.CancelButton = btnCancel;
        }
    }

    internal class SetupOrSettingsForm : Form
    {
        private readonly bool isFirstRun;
        private readonly GuardConfig config;

        private TextBox txtPwd;
        private TextBox txtPwdConfirm;
        private CheckBox chkStartMenu;
        private CheckBox chkLockScreen;
        private CheckBox chkPowerBtn;
        private CheckBox chkAutoStart;
        private Button btnSave;
        private Button btnRestoreDefaults;

        public SetupOrSettingsForm(GuardConfig cfg, bool firstRun)
        {
            this.config = cfg;
            this.isFirstRun = firstRun;

            this.Text = firstRun ? "Win11 Shutdown Guard - Setup" : "Win11 Shutdown Guard - Settings";
            this.FormBorderStyle = FormBorderStyle.FixedDialog;
            this.MaximizeBox = false;
            this.MinimizeBox = false;
            this.StartPosition = FormStartPosition.CenterScreen;
            this.TopMost = true;
            this.Font = new Font("Microsoft YaHei UI", 9.5f);

            int y = 18;
            Label lblTitle = new Label();
            lblTitle.Text = firstRun
                ? "Set a shutdown password. The guard runs in the system tray."
                : "Save changes to apply these settings immediately.";
            lblTitle.Location = new Point(20, y);
            lblTitle.Size = new Size(420, 40);
            this.Controls.Add(lblTitle);
            y += 46;

            if (firstRun)
            {
                Label lblP1 = new Label();
                lblP1.Text = "Password:";
                lblP1.Location = new Point(20, y + 3);
                lblP1.Size = new Size(120, 24);
                this.Controls.Add(lblP1);

                txtPwd = new TextBox();
                txtPwd.UseSystemPasswordChar = true;
                txtPwd.Location = new Point(145, y);
                txtPwd.Size = new Size(290, 26);
                this.Controls.Add(txtPwd);
                y += 36;

                Label lblP2 = new Label();
                lblP2.Text = "Confirm:";
                lblP2.Location = new Point(20, y + 3);
                lblP2.Size = new Size(120, 24);
                this.Controls.Add(lblP2);

                txtPwdConfirm = new TextBox();
                txtPwdConfirm.UseSystemPasswordChar = true;
                txtPwdConfirm.Location = new Point(145, y);
                txtPwdConfirm.Size = new Size(290, 26);
                this.Controls.Add(txtPwdConfirm);
                y += 44;
            }

            chkStartMenu = new CheckBox();
            chkStartMenu.Text = "Hide power options in Start and Alt+F4";
            chkStartMenu.Checked = cfg.HideStartMenuPower;
            chkStartMenu.Location = new Point(20, y);
            chkStartMenu.Size = new Size(420, 24);
            this.Controls.Add(chkStartMenu);
            y += 30;

            chkLockScreen = new CheckBox();
            chkLockScreen.Text = "Hide the power button on lock and sign-in screens";
            chkLockScreen.Checked = cfg.HideLockScreenPower;
            chkLockScreen.Location = new Point(20, y);
            chkLockScreen.Size = new Size(420, 24);
            this.Controls.Add(chkLockScreen);
            y += 30;

            chkPowerBtn = new CheckBox();
            chkPowerBtn.Text = "Ignore power, sleep and lid actions. Keep awake on AC.";
            chkPowerBtn.Checked = cfg.DisablePhysicalPowerButton;
            chkPowerBtn.Location = new Point(20, y);
            chkPowerBtn.Size = new Size(420, 24);
            this.Controls.Add(chkPowerBtn);
            y += 30;

            chkAutoStart = new CheckBox();
            chkAutoStart.Text = "Start as administrator at sign-in";
            chkAutoStart.Checked = cfg.AutoStartOnLogon;
            chkAutoStart.Location = new Point(20, y);
            chkAutoStart.Size = new Size(420, 24);
            this.Controls.Add(chkAutoStart);
            y += 42;

            btnSave = new Button();
            btnSave.Text = firstRun ? "Save and enable" : "Apply settings";
            btnSave.Location = new Point(265, y);
            btnSave.Size = new Size(170, 34);
            btnSave.Click += OnSaveClick;
            this.Controls.Add(btnSave);

            if (!firstRun)
            {
                btnRestoreDefaults = new Button();
                btnRestoreDefaults.Text = "Reset policies and exit";
                btnRestoreDefaults.Location = new Point(20, y);
                btnRestoreDefaults.Size = new Size(210, 34);
                btnRestoreDefaults.Click += OnRestoreClick;
                this.Controls.Add(btnRestoreDefaults);
            }

            this.ClientSize = new Size(460, y + 54);
            this.AcceptButton = btnSave;
        }

        private void OnSaveClick(object sender, EventArgs e)
        {
            if (isFirstRun)
            {
                if (string.IsNullOrEmpty(txtPwd.Text) || txtPwd.Text.Length < 4)
                {
                    MessageBox.Show("Use at least four characters for your shutdown password.", "Password too short",
                        MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    return;
                }
                if (txtPwd.Text != txtPwdConfirm.Text)
                {
                    MessageBox.Show("The passwords do not match. Please try again.", "Check passwords",
                        MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    return;
                }
                ConfigManager.SetPassword(config, txtPwd.Text);
            }

            config.HideStartMenuPower = chkStartMenu.Checked;
            config.HideLockScreenPower = chkLockScreen.Checked;
            config.DisablePhysicalPowerButton = chkPowerBtn.Checked;
            config.AutoStartOnLogon = chkAutoStart.Checked;

            ConfigManager.Save(config);
            SystemPolicyHelper.ApplyAll(config, true);

            this.DialogResult = DialogResult.OK;
            this.Close();
        }

        private void OnRestoreClick(object sender, EventArgs e)
        {
            DialogResult confirm = MessageBox.Show(
                "Reset shutdown policies and exit? Check your sleep and lid settings manually afterward.",
                "Reset policies",
                MessageBoxButtons.YesNo,
                MessageBoxIcon.Question);
            if (confirm == DialogResult.Yes)
            {
                SystemPolicyHelper.RestoreAllDefaults();
                this.DialogResult = DialogResult.Abort;
                this.Close();
            }
        }
    }

    internal class ChangePasswordForm : Form
    {
        private readonly GuardConfig config;
        private TextBox txtOld;
        private TextBox txtNew;
        private TextBox txtConfirm;

        public ChangePasswordForm(GuardConfig cfg)
        {
            this.config = cfg;
            this.Text = "Change shutdown password";
            this.FormBorderStyle = FormBorderStyle.FixedDialog;
            this.MaximizeBox = false;
            this.MinimizeBox = false;
            this.StartPosition = FormStartPosition.CenterScreen;
            this.TopMost = true;
            this.ClientSize = new Size(380, 210);
            this.Font = new Font("Microsoft YaHei UI", 9.5f);

            AddRow("Current:", 22, out txtOld);
            AddRow("New:", 62, out txtNew);
            AddRow("Confirm:", 102, out txtConfirm);

            Button btnOk = new Button();
            btnOk.Text = "Save";
            btnOk.Location = new Point(176, 152);
            btnOk.Size = new Size(92, 32);
            btnOk.Click += OnConfirm;
            this.Controls.Add(btnOk);

            Button btnCancel = new Button();
            btnCancel.Text = "Cancel";
            btnCancel.DialogResult = DialogResult.Cancel;
            btnCancel.Location = new Point(276, 152);
            btnCancel.Size = new Size(84, 32);
            this.Controls.Add(btnCancel);

            this.AcceptButton = btnOk;
            this.CancelButton = btnCancel;
        }

        private void AddRow(string labelText, int y, out TextBox box)
        {
            Label lbl = new Label();
            lbl.Text = labelText;
            lbl.Location = new Point(20, y + 3);
            lbl.Size = new Size(105, 24);
            this.Controls.Add(lbl);

            box = new TextBox();
            box.UseSystemPasswordChar = true;
            box.Location = new Point(130, y);
            box.Size = new Size(230, 26);
            this.Controls.Add(box);
        }

        private void OnConfirm(object sender, EventArgs e)
        {
            if (!ConfigManager.VerifyPassword(config, txtOld.Text))
            {
                MessageBox.Show("The current password is incorrect.", "Access denied", MessageBoxButtons.OK, MessageBoxIcon.Error);
                return;
            }
            if (string.IsNullOrEmpty(txtNew.Text) || txtNew.Text.Length < 4)
            {
                MessageBox.Show("Use at least four characters for the new password.", "Password too short", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }
            if (txtNew.Text != txtConfirm.Text)
            {
                MessageBox.Show("The new passwords do not match.", "Check passwords", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }
            ConfigManager.SetPassword(config, txtNew.Text);
            ConfigManager.Save(config);
            ConfigManager.Log("Shutdown password changed.");
            MessageBox.Show("Your shutdown password has been changed.", "Done", MessageBoxButtons.OK, MessageBoxIcon.Information);
            this.DialogResult = DialogResult.OK;
            this.Close();
        }
    }

    internal class GuardHostForm : Form
    {
        private readonly GuardConfig config;
        private NotifyIcon trayIcon;
        private bool allowShutdown = false;

        public GuardHostForm(GuardConfig cfg)
        {
            this.config = cfg;
            this.Text = "Win11ServerShutdownGuardHost";
            this.ShowInTaskbar = false;
            this.WindowState = FormWindowState.Minimized;
            this.FormBorderStyle = FormBorderStyle.None;
            this.Size = new Size(1, 1);
            this.Opacity = 0;

            InitTrayIcon();
        }

        protected override void OnLoad(EventArgs e)
        {
            base.OnLoad(e);
            this.Hide();
            NativeMethods.ShutdownBlockReasonCreate(
                this.Handle,
                "Shutdown Guard is active. Use the tray icon and enter your password to shut down.");
            ConfigManager.Log("Shutdown Guard started.");
            trayIcon.ShowBalloonTip(3000, "Shutdown Guard is active",
                "Right-click the tray icon to shut down or restart with your password.", ToolTipIcon.Info);
        }

        protected override void WndProc(ref Message m)
        {
            if (m.Msg == NativeMethods.WM_QUERYENDSESSION || m.Msg == NativeMethods.WM_ENDSESSION)
            {
                if (!allowShutdown)
                {
                    SystemPolicyHelper.RunHidden("shutdown.exe", "/a");
                    ConfigManager.Log("Intercepted a session end request (WM_QUERYENDSESSION/WM_ENDSESSION).");
                    trayIcon.ShowBalloonTip(4000, "Shutdown request intercepted",
                        "Use the tray menu and enter your password to shut down or restart.",
                        ToolTipIcon.Warning);
                    m.Result = IntPtr.Zero;
                    return;
                }
            }
            base.WndProc(ref m);
        }

        private void InitTrayIcon()
        {
            ContextMenuStrip menu = new ContextMenuStrip();

            ToolStripMenuItem header = new ToolStripMenuItem("Shutdown Guard is active");
            header.Enabled = false;
            menu.Items.Add(header);
            menu.Items.Add(new ToolStripSeparator());

            ToolStripMenuItem itemShutdown = new ToolStripMenuItem("Shut down...");
            itemShutdown.Click += delegate { ExecuteAuthorizedPowerAction(false); };
            menu.Items.Add(itemShutdown);

            ToolStripMenuItem itemRestart = new ToolStripMenuItem("Restart...");
            itemRestart.Click += delegate { ExecuteAuthorizedPowerAction(true); };
            menu.Items.Add(itemRestart);

            menu.Items.Add(new ToolStripSeparator());

            ToolStripMenuItem itemSettings = new ToolStripMenuItem("Protection settings...");
            itemSettings.Click += OnOpenSettings;
            menu.Items.Add(itemSettings);

            ToolStripMenuItem itemChangePwd = new ToolStripMenuItem("Change password...");
            itemChangePwd.Click += OnChangePassword;
            menu.Items.Add(itemChangePwd);

            ToolStripMenuItem itemLog = new ToolStripMenuItem("View log");
            itemLog.Click += delegate
            {
                string logPath = ConfigManager.GetLogPath();
                if (File.Exists(logPath))
                {
                    Process.Start("notepad.exe", logPath);
                }
                else
                {
                    MessageBox.Show("No log entries yet.", "Activity log", MessageBoxButtons.OK, MessageBoxIcon.Information);
                }
            };
            menu.Items.Add(itemLog);

            menu.Items.Add(new ToolStripSeparator());

            ToolStripMenuItem itemExit = new ToolStripMenuItem("Exit guard...");
            itemExit.Click += OnExitGuard;
            menu.Items.Add(itemExit);

            trayIcon = new NotifyIcon();
            trayIcon.Icon = CreateShieldIcon();
            trayIcon.Text = "Win11 Shutdown Guard (active)";
            trayIcon.ContextMenuStrip = menu;
            trayIcon.Visible = true;
            trayIcon.DoubleClick += delegate { ExecuteAuthorizedPowerAction(false); };
        }

        private bool PromptAndVerifyPassword(string title, string message, string buttonText)
        {
            using (PasswordPromptForm dlg = new PasswordPromptForm(title, message, buttonText))
            {
                if (dlg.ShowDialog() != DialogResult.OK)
                {
                    return false;
                }
                if (!ConfigManager.VerifyPassword(config, dlg.EnteredPassword))
                {
                    ConfigManager.Log("Password check failed: " + title);
                    MessageBox.Show("Incorrect password. The action was canceled.", "Access denied",
                        MessageBoxButtons.OK, MessageBoxIcon.Error);
                    return false;
                }
                return true;
            }
        }

        private void ExecuteAuthorizedPowerAction(bool isRestart)
        {
            string actionName = isRestart ? "Restart" : "Shut down";
            if (!PromptAndVerifyPassword(
                "Confirm: " + actionName + " now",
                string.Format("{0} this PC now? Enter your shutdown password.", actionName),
                actionName))
            {
                return;
            }

            allowShutdown = true;
            NativeMethods.ShutdownBlockReasonDestroy(this.Handle);
            ConfigManager.Log("Password accepted. Action: " + actionName + ".");

            string args = isRestart ? "/r /t 0" : "/s /t 0";
            SystemPolicyHelper.RunHidden("shutdown.exe", args);
        }

        private void OnOpenSettings(object sender, EventArgs e)
        {
            if (!PromptAndVerifyPassword(
                "Verify password",
                "Enter your password to change or reset policies.",
                "Verify"))
            {
                return;
            }

            using (SetupOrSettingsForm form = new SetupOrSettingsForm(config, false))
            {
                DialogResult res = form.ShowDialog();
                if (res == DialogResult.Abort)
                {
                    allowShutdown = true;
                    NativeMethods.ShutdownBlockReasonDestroy(this.Handle);
                    trayIcon.Visible = false;
                    Application.Exit();
                }
            }
        }

        private void OnChangePassword(object sender, EventArgs e)
        {
            using (ChangePasswordForm form = new ChangePasswordForm(config))
            {
                form.ShowDialog();
            }
        }

        private void OnExitGuard(object sender, EventArgs e)
        {
            if (!PromptAndVerifyPassword(
                "Exit Shutdown Guard",
                "Enter your password to stop monitoring. Policies will stay in effect.",
                "Exit"))
            {
                return;
            }
            allowShutdown = true;
            NativeMethods.ShutdownBlockReasonDestroy(this.Handle);
            ConfigManager.Log("Password accepted. Shutdown Guard stopped.");
            trayIcon.Visible = false;
            Application.Exit();
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing && trayIcon != null)
            {
                trayIcon.Visible = false;
                trayIcon.Dispose();
            }
            base.Dispose(disposing);
        }

        private static Icon CreateShieldIcon()
        {
            using (Bitmap bmp = new Bitmap(32, 32))
            using (Graphics g = Graphics.FromImage(bmp))
            {
                g.SmoothingMode = SmoothingMode.AntiAlias;
                g.Clear(Color.Transparent);

                Point[] shield = new Point[]
                {
                    new Point(16, 2),
                    new Point(28, 7),
                    new Point(26, 20),
                    new Point(16, 30),
                    new Point(6, 20),
                    new Point(4, 7)
                };

                using (SolidBrush fill = new SolidBrush(Color.FromArgb(16, 110, 190)))
                using (Pen border = new Pen(Color.White, 2f))
                {
                    g.FillPolygon(fill, shield);
                    g.DrawPolygon(border, shield);
                }

                using (Pen lockPen = new Pen(Color.White, 2.2f))
                using (SolidBrush lockBrush = new SolidBrush(Color.White))
                {
                    g.DrawArc(lockPen, 12, 9, 8, 8, 180, 180);
                    g.FillRectangle(lockBrush, 10, 14, 12, 9);
                }

                IntPtr hIcon = bmp.GetHicon();
                return Icon.FromHandle(hIcon);
            }
        }
    }

    internal static class Program
    {
        [STAThread]
        private static void Main()
        {
            try
            {
                NativeMethods.SetProcessDPIAware();
                Application.EnableVisualStyles();
                Application.SetCompatibleTextRenderingDefault(false);

                bool createdNew;
                using (Mutex mutex = new Mutex(true, @"Global\Win11ServerShutdownGuardMutex", out createdNew))
                {
                    if (!createdNew)
                    {
                        MessageBox.Show(
                            "Shutdown Guard is already running.\nLook for the shield icon in the system tray.",
                            "Shutdown Guard",
                            MessageBoxButtons.OK,
                            MessageBoxIcon.Information);
                        return;
                    }

                    GuardConfig cfg;
                    if (!ConfigManager.Exists())
                    {
                        cfg = new GuardConfig();
                        using (SetupOrSettingsForm setup = new SetupOrSettingsForm(cfg, true))
                        {
                            if (setup.ShowDialog() != DialogResult.OK)
                            {
                                return;
                            }
                        }
                    }
                    else
                    {
                        cfg = ConfigManager.Load();
                        SystemPolicyHelper.ApplyAll(cfg, false);
                    }

                    Application.Run(new GuardHostForm(cfg));
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show(
                    "An error occurred:\n" + ex.ToString(),
                    "Win11 Shutdown Guard - Error",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Error);
            }
        }
    }
}
