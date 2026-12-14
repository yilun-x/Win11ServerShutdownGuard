using System;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Reflection;
using System.Security.Principal;
using System.Threading;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using Microsoft.Win32;

[assembly: AssemblyVersion("2.0.0.0")]
[assembly: AssemblyFileVersion("2.0.0.0")]
[assembly: AssemblyInformationalVersion("2.0.0")]
[assembly: AssemblyProduct("Win11 Server Shutdown Guard")]

namespace Win11ServerShutdownGuardSetup
{
    internal static class SL
    {
        public static string Lang = DetectSystemLanguage();

        public static readonly string[] Codes = new string[]
        {
            "en", "zh-CN", "zh-TW", "ja", "ko", "es", "fr", "de"
        };

        public static readonly string[] Names = new string[]
        {
            "English", "简体中文", "繁體中文", "日本語", "한국어", "Español", "Français", "Deutsch"
        };

        public static string DetectSystemLanguage()
        {
            try
            {
                string lower = CultureInfo.CurrentUICulture.Name.ToLowerInvariant();
                if (lower == "zh-tw" || lower == "zh-hk" || lower == "zh-mo" || lower.Contains("hant")) return "zh-TW";
                if (lower.StartsWith("zh")) return "zh-CN";
                if (lower.StartsWith("ja")) return "ja";
                if (lower.StartsWith("ko")) return "ko";
                if (lower.StartsWith("es")) return "es";
                if (lower.StartsWith("fr")) return "fr";
                if (lower.StartsWith("de")) return "de";
            }
            catch { }
            return "en";
        }

        public static string T(string key)
        {
            if (Lang == "zh-CN")
            {
                if (key == "Title") return "Win11 服务器防关机卫士 - 安装向导";
                if (key == "Header") return "欢迎安装 Win11 服务器防关机卫士";
                if (key == "Desc") return "本程序将防止他人误点关机，并要求输入密码才能真正关机。\n安装完成后将自动打开首次配置窗口。";
                if (key == "Lang") return "安装语言：";
                if (key == "Path") return "安装路径：";
                if (key == "Desktop") return "创建桌面快捷方式";
                if (key == "Install") return "立即安装";
                if (key == "Installing") return "正在安装，请稍候...";
                if (key == "Done") return "安装完成！正在启动配置窗口...";
                if (key == "Close") return "完成";
                if (key == "Cancel") return "取消";
                if (key == "ErrCsc") return "未找到系统内置的 .NET Framework 4.x 编译器 (csc.exe)。";
                if (key == "ErrCompile") return "编译失败：";
            }
            if (Lang == "zh-TW")
            {
                if (key == "Title") return "Win11 伺服器防關機衛士 - 安裝精靈";
                if (key == "Header") return "歡迎安裝 Win11 伺服器防關機衛士";
                if (key == "Desc") return "本程式可防止他人誤按關機，並要求輸入密碼才能真正關機。\n安裝完成後將自動開啟初次設定視窗。";
                if (key == "Lang") return "安裝語言：";
                if (key == "Path") return "安裝路徑：";
                if (key == "Desktop") return "建立桌面捷徑";
                if (key == "Install") return "立即安裝";
                if (key == "Installing") return "正在安裝，請稍候...";
                if (key == "Done") return "安裝完成！正在啟動設定視窗...";
                if (key == "Close") return "完成";
                if (key == "Cancel") return "取消";
            }
            if (Lang == "ja")
            {
                if (key == "Title") return "Win11 Server Shutdown Guard - セットアップ";
                if (key == "Header") return "Win11 Server Shutdown Guard へようこそ";
                if (key == "Desc") return "誤操作によるシャットダウンを防ぎ、パスワード認証でのみシャットダウンを許可します。";
                if (key == "Lang") return "言語：";
                if (key == "Path") return "インストール先：";
                if (key == "Desktop") return "デスクトップにショートカットを作成";
                if (key == "Install") return "インストール";
                if (key == "Installing") return "インストール中...";
                if (key == "Done") return "インストール完了！初期設定を起動しています...";
                if (key == "Close") return "完了";
                if (key == "Cancel") return "キャンセル";
            }
            if (Lang == "ko")
            {
                if (key == "Title") return "Win11 Server Shutdown Guard - 설치 마법사";
                if (key == "Header") return "Win11 Server Shutdown Guard 설치";
                if (key == "Desc") return "실수로 서버가 종료되는 것을 방지하고 비밀번호 입력 시에만 종료를 허용합니다.";
                if (key == "Lang") return "언어:";
                if (key == "Path") return "설치 위치:";
                if (key == "Desktop") return "바탕 화면 바로 가기 만들기";
                if (key == "Install") return "설치";
                if (key == "Installing") return "설치 중...";
                if (key == "Done") return "설치 완료! 초기 설정을 시작합니다...";
                if (key == "Close") return "마침";
                if (key == "Cancel") return "취소";
            }
            if (key == "Title") return "Win11 Server Shutdown Guard - Setup Wizard";
            if (key == "Header") return "Welcome to Win11 Server Shutdown Guard";
            if (key == "Desc") return "Prevents accidental server shutdowns and requires a password for real shutdown or restart.\nInitial setup will launch automatically after installation.";
            if (key == "Lang") return "Language:";
            if (key == "Path") return "Install Location:";
            if (key == "Desktop") return "Create Desktop shortcut";
            if (key == "Install") return "Install";
            if (key == "Installing") return "Installing, please wait...";
            if (key == "Done") return "Installation complete! Launching setup...";
            if (key == "Close") return "Finish";
            if (key == "Cancel") return "Cancel";
            if (key == "ErrCsc") return ".NET Framework 4.x compiler (csc.exe) was not found.";
            if (key == "ErrCompile") return "Compilation failed: ";
            return key;
        }
    }

    internal class InstallerWindow : Window
    {
        private TextBlock lblHeader;
        private TextBlock lblDesc;
        private TextBlock lblLang;
        private ComboBox cmbLang;
        private TextBlock lblPath;
        private TextBox txtPath;
        private CheckBox chkDesktop;
        private ProgressBar progress;
        private TextBlock lblStatus;
        private Button btnInstall;
        private Button btnCancel;

        public InstallerWindow()
        {
            this.ResizeMode = ResizeMode.NoResize;
            this.WindowStartupLocation = WindowStartupLocation.CenterScreen;
            this.SizeToContent = SizeToContent.WidthAndHeight;
            this.FontFamily = new FontFamily("Microsoft YaHei UI, Segoe UI");
            this.FontSize = 14;
            this.Background = new SolidColorBrush(Color.FromRgb(249, 249, 251));

            StackPanel root = new StackPanel();
            root.Margin = new Thickness(26);
            root.Width = 540;

            lblHeader = new TextBlock();
            lblHeader.FontSize = 18;
            lblHeader.FontWeight = FontWeights.Bold;
            lblHeader.Margin = new Thickness(0, 0, 0, 10);
            root.Children.Add(lblHeader);

            lblDesc = new TextBlock();
            lblDesc.TextWrapping = TextWrapping.Wrap;
            lblDesc.Margin = new Thickness(0, 0, 0, 18);
            root.Children.Add(lblDesc);

            Grid grid = new Grid();
            grid.Margin = new Thickness(0, 0, 0, 12);
            grid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            grid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            grid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });

            lblLang = new TextBlock();
            lblLang.VerticalAlignment = VerticalAlignment.Center;
            lblLang.Margin = new Thickness(0, 0, 14, 12);
            Grid.SetRow(lblLang, 0);
            Grid.SetColumn(lblLang, 0);
            grid.Children.Add(lblLang);

            cmbLang = new ComboBox();
            cmbLang.Padding = new Thickness(8, 5, 8, 5);
            cmbLang.Margin = new Thickness(0, 0, 0, 12);
            for (int i = 0; i < SL.Names.Length; i++) cmbLang.Items.Add(SL.Names[i]);
            int idx = Array.IndexOf(SL.Codes, SL.Lang);
            cmbLang.SelectedIndex = idx >= 0 ? idx : 0;
            cmbLang.SelectionChanged += delegate
            {
                if (cmbLang.SelectedIndex >= 0)
                {
                    SL.Lang = SL.Codes[cmbLang.SelectedIndex];
                    RefreshText();
                }
            };
            Grid.SetRow(cmbLang, 0);
            Grid.SetColumn(cmbLang, 1);
            grid.Children.Add(cmbLang);

            lblPath = new TextBlock();
            lblPath.VerticalAlignment = VerticalAlignment.Center;
            lblPath.Margin = new Thickness(0, 0, 14, 6);
            Grid.SetRow(lblPath, 1);
            Grid.SetColumn(lblPath, 0);
            grid.Children.Add(lblPath);

            txtPath = new TextBox();
            txtPath.Text = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles), "Win11ServerShutdownGuard");
            txtPath.IsReadOnly = true;
            txtPath.Padding = new Thickness(6, 5, 6, 5);
            txtPath.Margin = new Thickness(0, 0, 0, 6);
            Grid.SetRow(txtPath, 1);
            Grid.SetColumn(txtPath, 1);
            grid.Children.Add(txtPath);

            root.Children.Add(grid);

            chkDesktop = new CheckBox();
            chkDesktop.IsChecked = true;
            chkDesktop.Margin = new Thickness(0, 4, 0, 14);
            root.Children.Add(chkDesktop);

            progress = new ProgressBar();
            progress.Height = 14;
            progress.Margin = new Thickness(0, 0, 0, 6);
            progress.Visibility = Visibility.Collapsed;
            root.Children.Add(progress);

            lblStatus = new TextBlock();
            lblStatus.Margin = new Thickness(0, 0, 0, 14);
            root.Children.Add(lblStatus);

            StackPanel btnPanel = new StackPanel();
            btnPanel.Orientation = Orientation.Horizontal;
            btnPanel.HorizontalAlignment = HorizontalAlignment.Right;

            btnInstall = new Button();
            btnInstall.IsDefault = true;
            btnInstall.MinWidth = 112;
            btnInstall.Padding = new Thickness(16, 7, 16, 7);
            btnInstall.Margin = new Thickness(0, 0, 10, 0);
            btnInstall.Click += OnInstallClick;
            btnPanel.Children.Add(btnInstall);

            btnCancel = new Button();
            btnCancel.IsCancel = true;
            btnCancel.MinWidth = 92;
            btnCancel.Padding = new Thickness(16, 7, 16, 7);
            btnCancel.Click += delegate { this.Close(); };
            btnPanel.Children.Add(btnCancel);

            root.Children.Add(btnPanel);
            this.Content = root;
            RefreshText();
        }

        private void RefreshText()
        {
            this.Title = SL.T("Title");
            lblHeader.Text = SL.T("Header");
            lblDesc.Text = SL.T("Desc");
            lblLang.Text = SL.T("Lang");
            lblPath.Text = SL.T("Path");
            chkDesktop.Content = SL.T("Desktop");
            btnInstall.Content = SL.T("Install");
            btnCancel.Content = SL.T("Cancel");
        }

        private void OnInstallClick(object sender, RoutedEventArgs e)
        {
            btnInstall.IsEnabled = false;
            btnCancel.IsEnabled = false;
            cmbLang.IsEnabled = false;
            chkDesktop.IsEnabled = false;
            progress.Visibility = Visibility.Visible;
            progress.IsIndeterminate = true;
            lblStatus.Text = SL.T("Installing");

            string installDir = txtPath.Text;
            bool createDesktop = chkDesktop.IsChecked == true;
            string selectedLang = SL.Lang;

            Thread t = new Thread(delegate()
            {
                try
                {
                    DoInstall(installDir, createDesktop, selectedLang);
                    this.Dispatcher.Invoke(new Action(delegate
                    {
                        progress.IsIndeterminate = false;
                        progress.Value = 100;
                        lblStatus.Text = SL.T("Done");
                        this.Close();
                    }));
                }
                catch (Exception ex)
                {
                    this.Dispatcher.Invoke(new Action(delegate
                    {
                        progress.Visibility = Visibility.Collapsed;
                        btnInstall.IsEnabled = true;
                        btnCancel.IsEnabled = true;
                        cmbLang.IsEnabled = true;
                        chkDesktop.IsEnabled = true;
                        MessageBox.Show(this, ex.Message, SL.T("Title"), MessageBoxButton.OK, MessageBoxImage.Error);
                    }));
                }
            });
            t.IsBackground = true;
            t.Start();
        }

        private static void DoInstall(string installDir, bool createDesktop, string lang)
        {
            try
            {
                Process[] running = Process.GetProcessesByName("ServerShutdownGuard");
                foreach (Process p in running)
                {
                    try { p.Kill(); p.WaitForExit(2000); } catch { }
                }
            }
            catch { }

            Directory.CreateDirectory(installDir);
            string targetCs = Path.Combine(installDir, "ServerShutdownGuard.cs");
            string targetExe = Path.Combine(installDir, "ServerShutdownGuard.exe");

            using (Stream s = Assembly.GetExecutingAssembly().GetManifestResourceStream("ServerShutdownGuard.cs"))
            {
                if (s == null) throw new Exception("Embedded ServerShutdownGuard.cs not found.");
                using (FileStream fs = new FileStream(targetCs, FileMode.Create, FileAccess.Write))
                {
                    s.CopyTo(fs);
                }
            }

            string winDir = Environment.GetFolderPath(Environment.SpecialFolder.Windows);
            string csc64 = Path.Combine(winDir, @"Microsoft.NET\Framework64\v4.0.30319\csc.exe");
            string csc32 = Path.Combine(winDir, @"Microsoft.NET\Framework\v4.0.30319\csc.exe");
            string csc = File.Exists(csc64) ? csc64 : (File.Exists(csc32) ? csc32 : null);
            if (csc == null) throw new Exception(SL.T("ErrCsc"));

            ProcessStartInfo psi = new ProcessStartInfo();
            psi.FileName = csc;
            psi.Arguments = string.Format(
                "/nologo /target:winexe /optimize+ /codepage:65001 \"/out:{0}\" /r:System.dll /r:System.Drawing.dll /r:System.Windows.Forms.dll /r:WPF\\PresentationCore.dll /r:WPF\\PresentationFramework.dll /r:WPF\\WindowsBase.dll /r:System.Xaml.dll \"{1}\"",
                targetExe, targetCs);
            psi.CreateNoWindow = true;
            psi.UseShellExecute = false;
            psi.RedirectStandardOutput = true;
            psi.RedirectStandardError = true;

            using (Process p = Process.Start(psi))
            {
                string stdout = p.StandardOutput.ReadToEnd();
                string stderr = p.StandardError.ReadToEnd();
                p.WaitForExit();
                if (p.ExitCode != 0)
                {
                    throw new Exception(SL.T("ErrCompile") + stdout + "\n" + stderr);
                }
            }

            string regPath = @"SOFTWARE\Microsoft\Windows\CurrentVersion\Uninstall\Win11ServerShutdownGuard";
            using (RegistryKey key = Registry.LocalMachine.CreateSubKey(regPath))
            {
                if (key != null)
                {
                    key.SetValue("DisplayName", "Win11 Server Shutdown Guard", RegistryValueKind.String);
                    key.SetValue("DisplayVersion", "2.0.0", RegistryValueKind.String);
                    key.SetValue("Publisher", "Win11 Server Shutdown Guard", RegistryValueKind.String);
                    key.SetValue("InstallLocation", installDir, RegistryValueKind.String);
                    key.SetValue("DisplayIcon", targetExe, RegistryValueKind.String);
                    key.SetValue("UninstallString", string.Format("\"{0}\" --uninstall", targetExe), RegistryValueKind.String);
                    key.SetValue("NoModify", 1, RegistryValueKind.DWord);
                    key.SetValue("NoRepair", 1, RegistryValueKind.DWord);
                }
            }

            string startMenuDir = Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.CommonPrograms),
                "Win11 Server Shutdown Guard");
            Directory.CreateDirectory(startMenuDir);
            CreateShortcut(Path.Combine(startMenuDir, "Win11 Server Shutdown Guard.lnk"), targetExe, "", installDir);
            CreateShortcut(Path.Combine(startMenuDir, "Uninstall Win11 Server Shutdown Guard.lnk"), targetExe, "--uninstall", installDir);

            if (createDesktop)
            {
                string desktopLnk = Path.Combine(
                    Environment.GetFolderPath(Environment.SpecialFolder.CommonDesktopDirectory),
                    "Win11 Server Shutdown Guard.lnk");
                CreateShortcut(desktopLnk, targetExe, "", installDir);
            }

            ProcessStartInfo launch = new ProcessStartInfo();
            launch.FileName = targetExe;
            launch.Arguments = "--lang=" + lang;
            launch.WorkingDirectory = installDir;
            launch.UseShellExecute = true;
            Process.Start(launch);
        }

        private static void CreateShortcut(string shortcutPath, string targetPath, string arguments, string workingDir)
        {
            try
            {
                Type shellType = Type.GetTypeFromProgID("WScript.Shell");
                if (shellType == null) return;
                object shell = Activator.CreateInstance(shellType);
                object shortcut = shellType.InvokeMember("CreateShortcut", BindingFlags.InvokeMethod, null, shell, new object[] { shortcutPath });
                Type scType = shortcut.GetType();
                scType.InvokeMember("TargetPath", BindingFlags.SetProperty, null, shortcut, new object[] { targetPath });
                scType.InvokeMember("Arguments", BindingFlags.SetProperty, null, shortcut, new object[] { arguments });
                scType.InvokeMember("WorkingDirectory", BindingFlags.SetProperty, null, shortcut, new object[] { workingDir });
                scType.InvokeMember("IconLocation", BindingFlags.SetProperty, null, shortcut, new object[] { targetPath + ",0" });
                scType.InvokeMember("Save", BindingFlags.InvokeMethod, null, shortcut, null);
            }
            catch { }
        }
    }

    internal static class Program
    {
        [STAThread]
        private static void Main()
        {
            WindowsIdentity id = WindowsIdentity.GetCurrent();
            WindowsPrincipal principal = new WindowsPrincipal(id);
            if (!principal.IsInRole(WindowsBuiltInRole.Administrator))
            {
                try
                {
                    ProcessStartInfo psi = new ProcessStartInfo();
                    psi.FileName = Assembly.GetExecutingAssembly().Location;
                    psi.Verb = "runas";
                    psi.UseShellExecute = true;
                    Process.Start(psi);
                }
                catch { }
                return;
            }

            Application app = new Application();
            app.Run(new InstallerWindow());
        }
    }
}
