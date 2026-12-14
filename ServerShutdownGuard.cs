using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Globalization;
using System.IO;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using System.Text;
using System.Threading;
using System.Windows;
using System.Windows.Media;
using Microsoft.Win32;
using Wpf = System.Windows.Controls;
using WinForms = System.Windows.Forms;

[assembly: AssemblyVersion("2.0.0.0")]
[assembly: AssemblyFileVersion("2.0.0.0")]
[assembly: AssemblyInformationalVersion("2.0.0")]
[assembly: AssemblyProduct("Win11 Server Shutdown Guard")]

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
    }

    internal static class L
    {
        public static string CurrentLang = "en";

        public static readonly string[] SupportedCodes = new string[]
        {
            "en", "zh-CN", "zh-TW", "ja", "ko", "es", "fr", "de"
        };

        public static readonly string[] SupportedNames = new string[]
        {
            "English", "简体中文", "繁體中文", "日本語", "한국어", "Español", "Français", "Deutsch"
        };

        private static readonly Dictionary<string, Dictionary<string, string>> Strings = InitStrings();

        public static string DetectSystemLanguage()
        {
            try
            {
                string name = CultureInfo.CurrentUICulture.Name;
                if (string.IsNullOrEmpty(name)) return "en";
                string lower = name.ToLowerInvariant();
                if (lower == "zh-tw" || lower == "zh-hk" || lower == "zh-mo" || lower.Contains("hant"))
                    return "zh-TW";
                if (lower.StartsWith("zh"))
                    return "zh-CN";
                if (lower.StartsWith("ja")) return "ja";
                if (lower.StartsWith("ko")) return "ko";
                if (lower.StartsWith("es")) return "es";
                if (lower.StartsWith("fr")) return "fr";
                if (lower.StartsWith("de")) return "de";
            }
            catch
            {
            }
            return "en";
        }

        public static string NormalizeCode(string code)
        {
            if (string.IsNullOrEmpty(code)) return DetectSystemLanguage();
            for (int i = 0; i < SupportedCodes.Length; i++)
            {
                if (string.Equals(SupportedCodes[i], code, StringComparison.OrdinalIgnoreCase))
                    return SupportedCodes[i];
            }
            return "en";
        }

        public static string T(string key)
        {
            Dictionary<string, string> dict;
            if (Strings.TryGetValue(CurrentLang, out dict))
            {
                string val;
                if (dict.TryGetValue(key, out val)) return val;
            }
            Dictionary<string, string> enDict = Strings["en"];
            string fallback;
            if (enDict.TryGetValue(key, out fallback)) return fallback;
            return key;
        }

        private static Dictionary<string, Dictionary<string, string>> InitStrings()
        {
            Dictionary<string, Dictionary<string, string>> all = new Dictionary<string, Dictionary<string, string>>();

            Dictionary<string, string> en = new Dictionary<string, string>();
            en["AppName"] = "Win11 Server Shutdown Guard";
            en["SetupTitle"] = "Win11 Server Shutdown Guard - Initial Setup";
            en["SettingsTitle"] = "Win11 Server Shutdown Guard - Settings";
            en["SetupIntro"] = "Set an administrator password to protect this server from accidental shutdowns. Once saved, the guard runs in the system tray:";
            en["SettingsIntro"] = "Protection policy settings (changes take effect immediately):";
            en["LblLang"] = "Language:";
            en["LblPwd"] = "Shutdown Password:";
            en["LblPwdConfirm"] = "Confirm Password:";
            en["ChkStartMenu"] = "Hide Shut down / Restart / Sleep in Start Menu & Alt+F4";
            en["ChkLockScreen"] = "Hide Power button on Lock & Sign-in screens";
            en["ChkPowerBtn"] = "Disable physical Power button & prevent auto Sleep/Hibernate";
            en["ChkAutoStart"] = "Auto-start with administrator privileges on logon";
            en["BtnSaveFirst"] = "Save & Enable Protection";
            en["BtnSave"] = "Save & Apply";
            en["BtnUninstall"] = "Restore Defaults & Uninstall";
            en["BtnCancel"] = "Cancel";
            en["BtnOk"] = "OK";
            en["ErrPwdLen"] = "Please set a password of at least 4 characters.";
            en["ErrPwdMismatch"] = "Passwords do not match. Please try again.";
            en["NoticeTitle"] = "Notice";
            en["ConfirmUninstall"] = "Are you sure you want to restore Windows 11 default power settings and completely uninstall Win11 Server Shutdown Guard?";
            en["ConfirmUninstallTitle"] = "Confirm Uninstall";
            en["UninstallDone"] = "Default Windows 11 power settings have been restored and Win11 Server Shutdown Guard has been uninstalled.";
            en["UninstallTitle"] = "Uninstall Win11 Server Shutdown Guard";
            en["UninstallPrompt"] = "Enter the administrator password to restore system defaults and uninstall:";
            en["TrayRunning"] = "Win11 Server Shutdown Guard (Active)";
            en["TrayHeader"] = "Server Shutdown Protection Active";
            en["MenuShutdown"] = "Authorized Shut down (Password)...";
            en["MenuRestart"] = "Authorized Restart (Password)...";
            en["MenuSettings"] = "Protection Settings (Password)...";
            en["MenuChangePwd"] = "Change Password...";
            en["MenuLog"] = "View Interception Log";
            en["MenuUninstall"] = "Uninstall Software (Password)...";
            en["MenuExit"] = "Exit Guard (Password)...";
            en["BlockReason"] = "Server shutdown protection is active. Use the system tray icon with your password to shut down.";
            en["BalloonStartedTitle"] = "Server Protection Active";
            en["BalloonStartedBody"] = "Standard shutdown entries are disabled. Right-click this tray icon and enter your password to shut down or restart.";
            en["BalloonBlockedTitle"] = "Shutdown Request Blocked";
            en["BalloonBlockedBody"] = "Unauthorized shutdown attempt blocked! Right-click the tray icon and enter your password to shut down.";
            en["NoLogMsg"] = "No interception logs recorded yet.";
            en["LogTitle"] = "Log";
            en["PwdVerifyFail"] = "Incorrect password. Action denied!";
            en["PwdVerifyFailTitle"] = "Authentication Failed";
            en["AuthShutdownTitle"] = "Authorized Shut down";
            en["AuthShutdownPrompt"] = "Enter administrator password to shut down the server:";
            en["AuthShutdownBtn"] = "Shut down";
            en["AuthRestartTitle"] = "Authorized Restart";
            en["AuthRestartPrompt"] = "Enter administrator password to restart the server:";
            en["AuthRestartBtn"] = "Restart";
            en["SettingsAuthTitle"] = "Administrator Verification";
            en["SettingsAuthPrompt"] = "Enter administrator password to open settings:";
            en["BtnVerify"] = "Verify";
            en["ExitAuthTitle"] = "Exit Protection";
            en["ExitAuthPrompt"] = "Exiting disables background shutdown interception. Enter password to confirm:";
            en["BtnExit"] = "Exit";
            en["ChangePwdTitle"] = "Change Shutdown Password";
            en["LblOldPwd"] = "Current Password:";
            en["LblNewPwd"] = "New Password:";
            en["LblNewPwdConfirm"] = "Confirm New Password:";
            en["BtnConfirmChange"] = "Update";
            en["ErrOldPwdWrong"] = "Current password is incorrect!";
            en["ChangePwdDone"] = "Password updated successfully.";
            en["DoneTitle"] = "Done";
            en["AlreadyRunning"] = "Win11 Server Shutdown Guard is already running in the background!\nCheck the blue shield icon in the system tray.";
            en["RuntimeErrTitle"] = "Win11 Server Shutdown Guard - Error";
            all["en"] = en;

            Dictionary<string, string> zhCN = new Dictionary<string, string>();
            zhCN["AppName"] = "Win11 服务器防关机卫士";
            zhCN["SetupTitle"] = "Win11 服务器防关机卫士 - 首次配置";
            zhCN["SettingsTitle"] = "Win11 服务器防关机卫士 - 防护设置";
            zhCN["SetupIntro"] = "请设置服务器关机密码。配置完成后，程序将驻留右下角托盘保护服务器：";
            zhCN["SettingsIntro"] = "当前服务器防关机策略配置（修改后立即生效）：";
            zhCN["LblLang"] = "界面语言：";
            zhCN["LblPwd"] = "设置关机密码：";
            zhCN["LblPwdConfirm"] = "确认关机密码：";
            zhCN["ChkStartMenu"] = "隐藏开始菜单、Alt+F4 中的关机 / 重启 / 睡眠选项";
            zhCN["ChkLockScreen"] = "隐藏锁屏及登录界面右下角的电源按钮";
            zhCN["ChkPowerBtn"] = "禁用机箱物理电源键（按一下不关机）并关闭自动睡眠";
            zhCN["ChkAutoStart"] = "开机登录时自动以管理员权限启动防护";
            zhCN["BtnSaveFirst"] = "保存密码并启用防护";
            zhCN["BtnSave"] = "保存并应用策略";
            zhCN["BtnUninstall"] = "恢复默认并卸载软件";
            zhCN["BtnCancel"] = "取消";
            zhCN["BtnOk"] = "确定";
            zhCN["ErrPwdLen"] = "请设置至少 4 位长度的关机密码。";
            zhCN["ErrPwdMismatch"] = "两次输入的密码不一致，请重新输入。";
            zhCN["NoticeTitle"] = "提示";
            zhCN["ConfirmUninstall"] = "确定要恢复 Windows 11 默认的关机/电源设置并彻底卸载本软件吗？";
            zhCN["ConfirmUninstallTitle"] = "确认卸载";
            zhCN["UninstallDone"] = "已恢复 Windows 11 默认电源设置，软件卸载完成。";
            zhCN["UninstallTitle"] = "卸载 Win11 服务器防关机卫士";
            zhCN["UninstallPrompt"] = "请输入管理员密码以恢复系统默认设置并卸载软件：";
            zhCN["TrayRunning"] = "Win11 服务器防关机卫士 (运行中)";
            zhCN["TrayHeader"] = "服务器防关机保护中";
            zhCN["MenuShutdown"] = "安全关机 (需输入密码)...";
            zhCN["MenuRestart"] = "安全重启 (需输入密码)...";
            zhCN["MenuSettings"] = "防护策略与语言设置 (需密码)...";
            zhCN["MenuChangePwd"] = "修改关机密码...";
            zhCN["MenuLog"] = "查看拦截日志";
            zhCN["MenuUninstall"] = "卸载软件 (需密码)...";
            zhCN["MenuExit"] = "退出保护程序 (需密码)...";
            zhCN["BlockReason"] = "服务器防误关机保护已启用：请通过右下角托盘图标输入密码后再执行关机。";
            zhCN["BalloonStartedTitle"] = "服务器防关机保护已启动";
            zhCN["BalloonStartedBody"] = "已屏蔽常规关机入口。如需关机或重启，请右键点击此处图标输入密码。";
            zhCN["BalloonBlockedTitle"] = "已拦截关机请求";
            zhCN["BalloonBlockedBody"] = "服务器正在保护中，禁止直接关机！如需真正关机，请右键托盘图标并输入密码。";
            zhCN["NoLogMsg"] = "暂无拦截记录。";
            zhCN["LogTitle"] = "日志";
            zhCN["PwdVerifyFail"] = "密码错误，操作已拒绝！";
            zhCN["PwdVerifyFailTitle"] = "权限验证失败";
            zhCN["AuthShutdownTitle"] = "安全关机验证";
            zhCN["AuthShutdownPrompt"] = "您正在请求关机服务器，请输入管理员密码确认：";
            zhCN["AuthShutdownBtn"] = "确认关机";
            zhCN["AuthRestartTitle"] = "安全重启验证";
            zhCN["AuthRestartPrompt"] = "您正在请求重启服务器，请输入管理员密码确认：";
            zhCN["AuthRestartBtn"] = "确认重启";
            zhCN["SettingsAuthTitle"] = "验证管理员密码";
            zhCN["SettingsAuthPrompt"] = "修改防关机策略或语言设置前，请输入密码：";
            zhCN["BtnVerify"] = "验证";
            zhCN["ExitAuthTitle"] = "退出防护验证";
            zhCN["ExitAuthPrompt"] = "退出后将无法拦截程序或命令行发起的关机请求。请输入密码确认退出：";
            zhCN["BtnExit"] = "确认退出";
            zhCN["ChangePwdTitle"] = "修改服务器关机密码";
            zhCN["LblOldPwd"] = "当前密码：";
            zhCN["LblNewPwd"] = "新密码：";
            zhCN["LblNewPwdConfirm"] = "确认新密码：";
            zhCN["BtnConfirmChange"] = "确认修改";
            zhCN["ErrOldPwdWrong"] = "当前密码错误！";
            zhCN["ChangePwdDone"] = "关机密码修改成功。";
            zhCN["DoneTitle"] = "完成";
            zhCN["AlreadyRunning"] = "Win11 服务器防关机卫士已经在后台运行中！\n请查看屏幕右下角系统托盘图标（蓝色盾牌）。";
            zhCN["RuntimeErrTitle"] = "Win11 服务器防关机卫士 - 错误";
            all["zh-CN"] = zhCN;

            Dictionary<string, string> zhTW = new Dictionary<string, string>();
            zhTW["AppName"] = "Win11 伺服器防關機衛士";
            zhTW["SetupTitle"] = "Win11 伺服器防關機衛士 - 初次設定";
            zhTW["SettingsTitle"] = "Win11 伺服器防關機衛士 - 防護設定";
            zhTW["SetupIntro"] = "請設定伺服器關機密碼。設定完成後，程式將常駐於右下角系統匣保護伺服器：";
            zhTW["SettingsIntro"] = "目前伺服器防關機原則設定（修改後立即生效）：";
            zhTW["LblLang"] = "介面語言：";
            zhTW["LblPwd"] = "設定關機密碼：";
            zhTW["LblPwdConfirm"] = "確認關機密碼：";
            zhTW["ChkStartMenu"] = "隱藏開始功能表、Alt+F4 中的關機 / 重新啟動 / 睡眠選項";
            zhTW["ChkLockScreen"] = "隱藏鎖定畫面及登入畫面右下角的電源按鈕";
            zhTW["ChkPowerBtn"] = "停用主機實體電源鍵（按一下不關機）並關閉自動睡眠";
            zhTW["ChkAutoStart"] = "開機登入時自動以系統管理員權限啟動防護";
            zhTW["BtnSaveFirst"] = "儲存密碼並啟用防護";
            zhTW["BtnSave"] = "儲存並套用原則";
            zhTW["BtnUninstall"] = "還原預設並解除安裝";
            zhTW["BtnCancel"] = "取消";
            zhTW["BtnOk"] = "確定";
            zhTW["ErrPwdLen"] = "請設定至少 4 位數的關機密碼。";
            zhTW["ErrPwdMismatch"] = "兩次輸入的密碼不一致，請重新輸入。";
            zhTW["NoticeTitle"] = "提示";
            zhTW["ConfirmUninstall"] = "確定要還原 Windows 11 預設的關機/電源設定並徹底解除安裝本軟體嗎？";
            zhTW["ConfirmUninstallTitle"] = "確認解除安裝";
            zhTW["UninstallDone"] = "已還原 Windows 11 預設電源設定，軟體已解除安裝。";
            zhTW["UninstallTitle"] = "解除安裝 Win11 伺服器防關機衛士";
            zhTW["UninstallPrompt"] = "請輸入管理員密碼以還原系統預設設定並解除安裝：";
            zhTW["TrayRunning"] = "Win11 伺服器防關機衛士 (執行中)";
            zhTW["TrayHeader"] = "伺服器防關機保護中";
            zhTW["MenuShutdown"] = "安全關機 (需輸入密碼)...";
            zhTW["MenuRestart"] = "安全重新啟動 (需輸入密碼)...";
            zhTW["MenuSettings"] = "防護原則與語言設定 (需密碼)...";
            zhTW["MenuChangePwd"] = "變更關機密碼...";
            zhTW["MenuLog"] = "檢視攔截紀錄";
            zhTW["MenuUninstall"] = "解除安裝軟體 (需密碼)...";
            zhTW["MenuExit"] = "結束保護程式 (需密碼)...";
            zhTW["BlockReason"] = "伺服器防誤關機保護已啟用：請透過右下角系統匣圖示輸入密碼後再執行關機。";
            zhTW["BalloonStartedTitle"] = "伺服器防關機保護已啟動";
            zhTW["BalloonStartedBody"] = "已停用一般關機入口。如需關機或重新啟動，請右鍵點擊此圖示輸入密碼。";
            zhTW["BalloonBlockedTitle"] = "已攔截關機要求";
            zhTW["BalloonBlockedBody"] = "伺服器保護中，禁止直接關機！如需關機，請右鍵系統匣圖示並輸入密碼。";
            zhTW["NoLogMsg"] = "尚無攔截紀錄。";
            zhTW["LogTitle"] = "紀錄";
            zhTW["PwdVerifyFail"] = "密碼錯誤，操作已拒絕！";
            zhTW["PwdVerifyFailTitle"] = "權限驗證失敗";
            zhTW["AuthShutdownTitle"] = "安全關機驗證";
            zhTW["AuthShutdownPrompt"] = "您正在要求關機伺服器，請輸入管理員密碼確認：";
            zhTW["AuthShutdownBtn"] = "確認關機";
            zhTW["AuthRestartTitle"] = "安全重新啟動驗證";
            zhTW["AuthRestartPrompt"] = "您正在要求重新啟動伺服器，請輸入管理員密碼確認：";
            zhTW["AuthRestartBtn"] = "確認重新啟動";
            zhTW["SettingsAuthTitle"] = "驗證管理員密碼";
            zhTW["SettingsAuthPrompt"] = "修改防護原則或語言設定前，請輸入密碼：";
            zhTW["BtnVerify"] = "驗證";
            zhTW["ExitAuthTitle"] = "結束防護驗證";
            zhTW["ExitAuthPrompt"] = "結束後將無法攔截程式或命令列發起的關機要求。請輸入密碼確認：";
            zhTW["BtnExit"] = "確認結束";
            zhTW["ChangePwdTitle"] = "變更伺服器關機密碼";
            zhTW["LblOldPwd"] = "目前密碼：";
            zhTW["LblNewPwd"] = "新密碼：";
            zhTW["LblNewPwdConfirm"] = "確認新密碼：";
            zhTW["BtnConfirmChange"] = "確認變更";
            zhTW["ErrOldPwdWrong"] = "目前密碼錯誤！";
            zhTW["ChangePwdDone"] = "關機密碼變更成功。";
            zhTW["DoneTitle"] = "完成";
            zhTW["AlreadyRunning"] = "Win11 伺服器防關機衛士已在背景執行中！\n請查看螢幕右下角系統匣圖示（藍色盾牌）。";
            zhTW["RuntimeErrTitle"] = "Win11 伺服器防關機衛士 - 錯誤";
            all["zh-TW"] = zhTW;

            Dictionary<string, string> ja = new Dictionary<string, string>();
            ja["AppName"] = "Win11 サーバーシャットダウン防止ガード";
            ja["SetupTitle"] = "Win11 サーバーシャットダウン防止ガード - 初期設定";
            ja["SettingsTitle"] = "Win11 サーバーシャットダウン防止ガード - 設定";
            ja["SetupIntro"] = "誤操作によるシャットダウンを防ぐため管理者パスワードを設定してください。設定後はタスクトレイに常駐します：";
            ja["SettingsIntro"] = "保護ポリシー設定（変更は即座に適用されます）：";
            ja["LblLang"] = "言語：";
            ja["LblPwd"] = "パスワード：";
            ja["LblPwdConfirm"] = "パスワード確認：";
            ja["ChkStartMenu"] = "スタートメニューと Alt+F4 のシャットダウン/再起動/スリープを非表示";
            ja["ChkLockScreen"] = "ロック画面・サインイン画面の電源ボタンを非表示";
            ja["ChkPowerBtn"] = "物理電源ボタンを無効化し、自動スリープをオフにする";
            ja["ChkAutoStart"] = "ログオン時に管理者権限で自動起動する";
            ja["BtnSaveFirst"] = "保存して保護を有効化";
            ja["BtnSave"] = "保存して適用";
            ja["BtnUninstall"] = "初期状態に戻してアンインストール";
            ja["BtnCancel"] = "キャンセル";
            ja["BtnOk"] = "OK";
            ja["ErrPwdLen"] = "4文字以上のパスワードを設定してください。";
            ja["ErrPwdMismatch"] = "パスワードが一致しません。";
            ja["NoticeTitle"] = "通知";
            ja["ConfirmUninstall"] = "Windows 11 の電源設定を元に戻し、本ソフトを完全にアンインストールしますか？";
            ja["ConfirmUninstallTitle"] = "アンインストールの確認";
            ja["UninstallDone"] = "既定の電源設定を復元し、アンインストールが完了しました。";
            ja["UninstallTitle"] = "アンインストール";
            ja["UninstallPrompt"] = "設定を復元してアンインストールするにはパスワードを入力してください：";
            ja["TrayRunning"] = "Win11 サーバーシャットダウン防止ガード (保護中)";
            ja["TrayHeader"] = "シャットダウン保護が有効です";
            ja["MenuShutdown"] = "正規シャットダウン (パスワード必須)...";
            ja["MenuRestart"] = "正規再起動 (パスワード必須)...";
            ja["MenuSettings"] = "保護設定と言語 (パスワード必須)...";
            ja["MenuChangePwd"] = "パスワード変更...";
            ja["MenuLog"] = "ブロック履歴を表示";
            ja["MenuUninstall"] = "アンインストール (パスワード必須)...";
            ja["MenuExit"] = "保護を終了 (パスワード必須)...";
            ja["BlockReason"] = "サーバー保護が有効です。トレイアイコンからパスワードを入力してシャットダウンしてください。";
            ja["BalloonStartedTitle"] = "サーバー保護が開始されました";
            ja["BalloonStartedBody"] = "通常のシャットダウンは無効化されています。操作するには右クリックしてパスワードを入力してください。";
            ja["BalloonBlockedTitle"] = "シャットダウンをブロックしました";
            ja["BalloonBlockedBody"] = "未承認のシャットダウンを阻止しました。トレイアイコンからパスワードを入力してください。";
            ja["NoLogMsg"] = "ブロック履歴はまだありません。";
            ja["LogTitle"] = "履歴";
            ja["PwdVerifyFail"] = "パスワードが間違っています！";
            ja["PwdVerifyFailTitle"] = "認証エラー";
            ja["AuthShutdownTitle"] = "シャットダウン認証";
            ja["AuthShutdownPrompt"] = "サーバーをシャットダウンするにはパスワードを入力してください：";
            ja["AuthShutdownBtn"] = "シャットダウン";
            ja["AuthRestartTitle"] = "再起動認証";
            ja["AuthRestartPrompt"] = "サーバーを再起動するにはパスワードを入力してください：";
            ja["AuthRestartBtn"] = "再起動";
            ja["SettingsAuthTitle"] = "管理者認証";
            ja["SettingsAuthPrompt"] = "設定を開くにはパスワードを入力してください：";
            ja["BtnVerify"] = "確認";
            ja["ExitAuthTitle"] = "保護終了の確認";
            ja["ExitAuthPrompt"] = "終了するとバックグラウンド保護が停止します。パスワードを入力してください：";
            ja["BtnExit"] = "終了";
            ja["ChangePwdTitle"] = "パスワード変更";
            ja["LblOldPwd"] = "現在のパスワード：";
            ja["LblNewPwd"] = "新しいパスワード：";
            ja["LblNewPwdConfirm"] = "新しいパスワード(確認)：";
            ja["BtnConfirmChange"] = "変更";
            ja["ErrOldPwdWrong"] = "現在のパスワードが正しくありません。";
            ja["ChangePwdDone"] = "パスワードを変更しました。";
            ja["DoneTitle"] = "完了";
            ja["AlreadyRunning"] = "すでにバックグラウンドで実行中です。タスクトレイの青い盾アイコンを確認してください。";
            ja["RuntimeErrTitle"] = "エラー";
            all["ja"] = ja;

            Dictionary<string, string> ko = new Dictionary<string, string>();
            ko["AppName"] = "Win11 서버 종료 방지 가드";
            ko["SetupTitle"] = "Win11 서버 종료 방지 가드 - 초기 설정";
            ko["SettingsTitle"] = "Win11 서버 종료 방지 가드 - 설정";
            ko["SetupIntro"] = "실수로 서버가 종료되는 것을 막기 위해 관리자 비밀번호를 설정하세요. 설정 후 트레이에서 실행됩니다:";
            ko["SettingsIntro"] = "보호 정책 설정 (변경 즉시 적용):";
            ko["LblLang"] = "언어:";
            ko["LblPwd"] = "종료 비밀번호:";
            ko["LblPwdConfirm"] = "비밀번호 확인:";
            ko["ChkStartMenu"] = "시작 메뉴 및 Alt+F4의 종료 / 다시 시작 / 절전 숨기기";
            ko["ChkLockScreen"] = "잠금 및 로그인 화면의 전원 버튼 숨기기";
            ko["ChkPowerBtn"] = "물리적 전원 버튼 비활성화 및 자동 절전 끄기";
            ko["ChkAutoStart"] = "로그온 시 관리자 권한으로 자동 시작";
            ko["BtnSaveFirst"] = "저장 및 보호 활성화";
            ko["BtnSave"] = "저장 및 적용";
            ko["BtnUninstall"] = "기본값 복원 및 제거";
            ko["BtnCancel"] = "취소";
            ko["BtnOk"] = "확인";
            ko["ErrPwdLen"] = "비밀번호는 4자 이상이어야 합니다.";
            ko["ErrPwdMismatch"] = "비밀번호가 일치하지 않습니다.";
            ko["NoticeTitle"] = "알림";
            ko["ConfirmUninstall"] = "Windows 11 전원 설정을 기본값으로 복원하고 프로그램을 완전히 제거하시겠습니까?";
            ko["ConfirmUninstallTitle"] = "제거 확인";
            ko["UninstallDone"] = "기본 설정이 복원되었으며 프로그램이 제거되었습니다.";
            ko["UninstallTitle"] = "프로그램 제거";
            ko["UninstallPrompt"] = "기본 설정 복원 및 제거를 위해 비밀번호를 입력하세요:";
            ko["TrayRunning"] = "Win11 서버 종료 방지 가드 (실행 중)";
            ko["TrayHeader"] = "서버 종료 보호 활성화됨";
            ko["MenuShutdown"] = "안전 종료 (비밀번호 필요)...";
            ko["MenuRestart"] = "안전 다시 시작 (비밀번호 필요)...";
            ko["MenuSettings"] = "보호 및 언어 설정 (비밀번호 필요)...";
            ko["MenuChangePwd"] = "비밀번호 변경...";
            ko["MenuLog"] = "차단 로그 보기";
            ko["MenuUninstall"] = "프로그램 제거 (비밀번호 필요)...";
            ko["MenuExit"] = "보호 종료 (비밀번호 필요)...";
            ko["BlockReason"] = "서버 종료 보호가 활성화되어 있습니다. 트레이 아이콘에서 비밀번호를 입력하세요.";
            ko["BalloonStartedTitle"] = "서버 보호 시작됨";
            ko["BalloonStartedBody"] = "일반 종료 메뉴가 차단되었습니다. 종료하려면 트레이 아이콘을 우클릭하세요.";
            ko["BalloonBlockedTitle"] = "종료 요청 차단됨";
            ko["BalloonBlockedBody"] = "무단 종료 시도가 차단되었습니다! 종료하려면 트레이 아이콘에서 비밀번호를 입력하세요.";
            ko["NoLogMsg"] = "기록된 차단 로그가 없습니다.";
            ko["LogTitle"] = "로그";
            ko["PwdVerifyFail"] = "비밀번호가 틀렸습니다!";
            ko["PwdVerifyFailTitle"] = "인증 실패";
            ko["AuthShutdownTitle"] = "안전 종료 인증";
            ko["AuthShutdownPrompt"] = "서버를 종료하려면 관리자 비밀번호를 입력하세요:";
            ko["AuthShutdownBtn"] = "종료";
            ko["AuthRestartTitle"] = "안전 다시 시작 인증";
            ko["AuthRestartPrompt"] = "서버를 다시 시작하려면 관리자 비밀번호를 입력하세요:";
            ko["AuthRestartBtn"] = "다시 시작";
            ko["SettingsAuthTitle"] = "관리자 인증";
            ko["SettingsAuthPrompt"] = "설정을 열려면 비밀번호를 입력하세요:";
            ko["BtnVerify"] = "확인";
            ko["ExitAuthTitle"] = "보호 종료";
            ko["ExitAuthPrompt"] = "종료하면 백그라운드 차단이 중지됩니다. 비밀번호를 입력하세요:";
            ko["BtnExit"] = "종료";
            ko["ChangePwdTitle"] = "비밀번호 변경";
            ko["LblOldPwd"] = "현재 비밀번호:";
            ko["LblNewPwd"] = "새 비밀번호:";
            ko["LblNewPwdConfirm"] = "새 비밀번호 확인:";
            ko["BtnConfirmChange"] = "변경";
            ko["ErrOldPwdWrong"] = "현재 비밀번호가 일치하지 않습니다.";
            ko["ChangePwdDone"] = "비밀번호가 변경되었습니다.";
            ko["DoneTitle"] = "완료";
            ko["AlreadyRunning"] = "이미 백그라운드에서 실행 중입니다! 트레이의 파란색 방패 아이콘을 확인하세요.";
            ko["RuntimeErrTitle"] = "오류";
            all["ko"] = ko;

            Dictionary<string, string> es = new Dictionary<string, string>();
            es["AppName"] = "Win11 Server Shutdown Guard";
            es["SetupTitle"] = "Win11 Server Shutdown Guard - Configuración inicial";
            es["SettingsTitle"] = "Win11 Server Shutdown Guard - Configuración";
            es["SetupIntro"] = "Establece una contraseña de administrador para evitar apagados accidentales del servidor:";
            es["SettingsIntro"] = "Políticas de protección (los cambios se aplican de inmediato):";
            es["LblLang"] = "Idioma:";
            es["LblPwd"] = "Contraseña:";
            es["LblPwdConfirm"] = "Confirmar contraseña:";
            es["ChkStartMenu"] = "Ocultar Apagar / Reiniciar / Suspender en Inicio y Alt+F4";
            es["ChkLockScreen"] = "Ocultar botón de encendido en bloqueo e inicio de sesión";
            es["ChkPowerBtn"] = "Desactivar botón físico de encendido y suspensión automática";
            es["ChkAutoStart"] = "Iniciar automáticamente con privilegios de administrador";
            es["BtnSaveFirst"] = "Guardar y activar protección";
            es["BtnSave"] = "Guardar y aplicar";
            es["BtnUninstall"] = "Restaurar valores y desinstalar";
            es["BtnCancel"] = "Cancelar";
            es["BtnOk"] = "Aceptar";
            es["ErrPwdLen"] = "La contraseña debe tener al menos 4 caracteres.";
            es["ErrPwdMismatch"] = "Las contraseñas no coinciden.";
            es["NoticeTitle"] = "Aviso";
            es["ConfirmUninstall"] = "¿Restaurar la configuración predeterminada de Windows 11 y desinstalar completamente?";
            es["ConfirmUninstallTitle"] = "Confirmar desinstalación";
            es["UninstallDone"] = "Configuración restaurada y programa desinstalarado correctamente.";
            es["UninstallTitle"] = "Desinstalar";
            es["UninstallPrompt"] = "Introduce la contraseña para restaurar valores y desinstalar:";
            es["MenuShutdown"] = "Apagar con contraseña...";
            es["MenuRestart"] = "Reiniciar con contraseña...";
            es["MenuSettings"] = "Configuración e idioma (Contraseña)...";
            es["MenuChangePwd"] = "Cambiar contraseña...";
            es["MenuLog"] = "Ver registro de bloqueos";
            es["MenuUninstall"] = "Desinstalar (Contraseña)...";
            es["MenuExit"] = "Salir (Contraseña)...";
            all["es"] = es;

            Dictionary<string, string> fr = new Dictionary<string, string>();
            fr["AppName"] = "Win11 Server Shutdown Guard";
            fr["SetupTitle"] = "Win11 Server Shutdown Guard - Configuration initiale";
            fr["SettingsTitle"] = "Win11 Server Shutdown Guard - Paramètres";
            fr["SetupIntro"] = "Définissez un mot de passe administrateur pour protéger le serveur contre tout arrêt accidentel :";
            fr["SettingsIntro"] = "Paramètres de protection (appliqués immédiatement) :";
            fr["LblLang"] = "Langue :";
            fr["LblPwd"] = "Mot de passe :";
            fr["LblPwdConfirm"] = "Confirmer :";
            fr["ChkStartMenu"] = "Masquer Arrêter / Redémarrer / Veille dans Démarrer et Alt+F4";
            fr["ChkLockScreen"] = "Masquer le bouton d'alimentation sur l'écran de verrouillage";
            fr["ChkPowerBtn"] = "Désactiver le bouton physique et la mise en veille automatique";
            fr["ChkAutoStart"] = "Démarrer automatiquement avec les droits administrateur";
            fr["BtnSaveFirst"] = "Enregistrer et activer";
            fr["BtnSave"] = "Enregistrer";
            fr["BtnUninstall"] = "Restaurer et désinstaller";
            fr["BtnCancel"] = "Annuler";
            fr["BtnOk"] = "OK";
            fr["ErrPwdLen"] = "Le mot de passe doit contenir au moins 4 caractères.";
            fr["ErrPwdMismatch"] = "Les mots de passe ne correspondent pas.";
            fr["NoticeTitle"] = "Information";
            fr["ConfirmUninstall"] = "Restaurer les paramètres par défaut de Windows 11 et désinstaller l'application ?";
            fr["ConfirmUninstallTitle"] = "Confirmer la désinstallation";
            fr["UninstallDone"] = "Paramètres restaurés et application désinstallée.";
            fr["UninstallTitle"] = "Désinstaller";
            fr["UninstallPrompt"] = "Entrez le mot de passe administrateur pour désinstaller :";
            fr["MenuShutdown"] = "Arrêter (Mot de passe)...";
            fr["MenuRestart"] = "Redémarrer (Mot de passe)...";
            fr["MenuSettings"] = "Paramètres et langue (Mot de passe)...";
            fr["MenuChangePwd"] = "Changer le mot de passe...";
            fr["MenuLog"] = "Voir le journal";
            fr["MenuUninstall"] = "Désinstaller (Mot de passe)...";
            fr["MenuExit"] = "Quitter (Mot de passe)...";
            all["fr"] = fr;

            Dictionary<string, string> de = new Dictionary<string, string>();
            de["AppName"] = "Win11 Server Shutdown Guard";
            de["SetupTitle"] = "Win11 Server Shutdown Guard - Ersteinrichtung";
            de["SettingsTitle"] = "Win11 Server Shutdown Guard - Einstellungen";
            de["SetupIntro"] = "Legen Sie ein Administrator-Passwort fest, um versehentliches Herunterfahren zu verhindern:";
            de["SettingsIntro"] = "Schutzrichtlinien (Änderungen werden sofort wirksam):";
            de["LblLang"] = "Sprache:";
            de["LblPwd"] = "Passwort:";
            de["LblPwdConfirm"] = "Passwort bestätigen:";
            de["ChkStartMenu"] = "Herunterfahren / Neustart / Energie sparen im Startmenü & Alt+F4 ausblenden";
            de["ChkLockScreen"] = "Netzschalter auf dem Sperr- und Anmeldebildschirm ausblenden";
            de["ChkPowerBtn"] = "Physischen Netzschalter & automatischen Energiesparmodus deaktivieren";
            de["ChkAutoStart"] = "Bei Anmeldung automatisch mit Administratorrechten starten";
            de["BtnSaveFirst"] = "Speichern & Schutz aktivieren";
            de["BtnSave"] = "Speichern & anwenden";
            de["BtnUninstall"] = "Standard wiederherstellen & deinstallieren";
            de["BtnCancel"] = "Abbrechen";
            de["BtnOk"] = "OK";
            de["ErrPwdLen"] = "Bitte mindestens 4 Zeichen eingeben.";
            de["ErrPwdMismatch"] = "Die Passwörter stimmen nicht überein.";
            de["NoticeTitle"] = "Hinweis";
            de["ConfirmUninstall"] = "Windows 11-Standardeinstellungen wiederherstellen und Programm vollständig deinstallieren?";
            de["ConfirmUninstallTitle"] = "Deinstallation bestätigen";
            de["UninstallDone"] = "Standardeinstellungen wiederhergestellt und Programm deinstalliert.";
            de["UninstallTitle"] = "Deinstallieren";
            de["UninstallPrompt"] = "Administrator-Passwort zur Deinstallation eingeben:";
            de["MenuShutdown"] = "Herunterfahren (Passwort)...";
            de["MenuRestart"] = "Neu starten (Passwort)...";
            de["MenuSettings"] = "Einstellungen & Sprache (Passwort)...";
            de["MenuChangePwd"] = "Passwort ändern...";
            de["MenuLog"] = "Protokoll anzeigen";
            de["MenuUninstall"] = "Deinstallieren (Passwort)...";
            de["MenuExit"] = "Beenden (Passwort)...";
            all["de"] = de;

            return all;
        }
    }

    internal class GuardConfig
    {
        public string SaltBase64 { get; set; }
        public string HashBase64 { get; set; }
        public string LanguageCode { get; set; }
        public bool HideStartMenuPower { get; set; }
        public bool HideLockScreenPower { get; set; }
        public bool DisablePhysicalPowerButton { get; set; }
        public bool AutoStartOnLogon { get; set; }

        public GuardConfig()
        {
            LanguageCode = L.DetectSystemLanguage();
            HideStartMenuPower = true;
            HideLockScreenPower = true;
            DisablePhysicalPowerButton = true;
            AutoStartOnLogon = true;
        }
    }

    internal static class ConfigManager
    {
        public static readonly string ConfigDir = Path.Combine(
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
            sb.AppendLine("Language=" + (cfg.LanguageCode ?? "en"));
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
                else if (key == "Language") cfg.LanguageCode = L.NormalizeCode(val);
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
        private const string UninstallRegPath = @"SOFTWARE\Microsoft\Windows\CurrentVersion\Uninstall\Win11ServerShutdownGuard";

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
                string exePath = Assembly.GetExecutingAssembly().Location;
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

            ConfigManager.Log("Applied policies: HideStartMenu=" + cfg.HideStartMenuPower +
                ", HideLockScreen=" + cfg.HideLockScreenPower +
                ", DisablePowerBtn=" + cfg.DisablePhysicalPowerButton +
                ", AutoStart=" + cfg.AutoStartOnLogon);
        }

        public static void RestoreAllDefaults()
        {
            GuardConfig reset = new GuardConfig();
            reset.HideStartMenuPower = false;
            reset.HideLockScreenPower = false;
            reset.DisablePhysicalPowerButton = false;
            reset.AutoStartOnLogon = false;
            ApplyAll(reset, true);
        }

        public static void PerformFullUninstall()
        {
            RestoreAllDefaults();

            try { Registry.LocalMachine.DeleteSubKeyTree(UninstallRegPath, false); } catch { }

            try
            {
                string startMenuFolder = Path.Combine(
                    Environment.GetFolderPath(Environment.SpecialFolder.CommonPrograms),
                    "Win11 Server Shutdown Guard");
                if (Directory.Exists(startMenuFolder))
                {
                    Directory.Delete(startMenuFolder, true);
                }
            }
            catch { }

            try
            {
                string desktopLnk = Path.Combine(
                    Environment.GetFolderPath(Environment.SpecialFolder.CommonDesktopDirectory),
                    "Win11 Server Shutdown Guard.lnk");
                if (File.Exists(desktopLnk)) File.Delete(desktopLnk);
            }
            catch { }

            try
            {
                if (Directory.Exists(ConfigManager.ConfigDir))
                {
                    Directory.Delete(ConfigManager.ConfigDir, true);
                }
            }
            catch { }

            string installDir = Path.GetDirectoryName(Assembly.GetExecutingAssembly().Location);
            if (!string.IsNullOrEmpty(installDir) && Directory.Exists(installDir))
            {
                try
                {
                    ProcessStartInfo psi = new ProcessStartInfo();
                    psi.FileName = "cmd.exe";
                    psi.Arguments = string.Format("/c timeout /t 2 /nobreak >nul & rmdir /s /q \"{0}\"", installDir);
                    psi.CreateNoWindow = true;
                    psi.UseShellExecute = false;
                    psi.WindowStyle = ProcessWindowStyle.Hidden;
                    Process.Start(psi);
                }
                catch { }
            }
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

    internal class PasswordPromptWindow : Window
    {
        private Wpf.PasswordBox txtPassword;
        public string EnteredPassword
        {
            get { return txtPassword.Password; }
        }

        public PasswordPromptWindow(string title, string promptText, string confirmButtonText)
        {
            this.Title = title;
            this.ResizeMode = ResizeMode.NoResize;
            this.WindowStartupLocation = WindowStartupLocation.CenterScreen;
            this.SizeToContent = SizeToContent.WidthAndHeight;
            this.Topmost = true;
            this.FontFamily = new System.Windows.Media.FontFamily("Microsoft YaHei UI, Segoe UI");
            this.FontSize = 14;
            this.Background = new SolidColorBrush(System.Windows.Media.Color.FromRgb(249, 249, 251));

            Wpf.StackPanel root = new Wpf.StackPanel();
            root.Margin = new Thickness(24);
            root.Width = 400;

            Wpf.TextBlock lbl = new Wpf.TextBlock();
            lbl.Text = promptText;
            lbl.TextWrapping = TextWrapping.Wrap;
            lbl.Margin = new Thickness(0, 0, 0, 12);
            root.Children.Add(lbl);

            txtPassword = new Wpf.PasswordBox();
            txtPassword.Padding = new Thickness(6, 5, 6, 5);
            txtPassword.Margin = new Thickness(0, 0, 0, 18);
            root.Children.Add(txtPassword);

            Wpf.StackPanel btnPanel = new Wpf.StackPanel();
            btnPanel.Orientation = Wpf.Orientation.Horizontal;
            btnPanel.HorizontalAlignment = System.Windows.HorizontalAlignment.Right;

            Wpf.Button btnOk = new Wpf.Button();
            btnOk.Content = confirmButtonText;
            btnOk.IsDefault = true;
            btnOk.MinWidth = 96;
            btnOk.Padding = new Thickness(14, 6, 14, 6);
            btnOk.Margin = new Thickness(0, 0, 10, 0);
            btnOk.Click += delegate { this.DialogResult = true; this.Close(); };
            btnPanel.Children.Add(btnOk);

            Wpf.Button btnCancel = new Wpf.Button();
            btnCancel.Content = L.T("BtnCancel");
            btnCancel.IsCancel = true;
            btnCancel.MinWidth = 88;
            btnCancel.Padding = new Thickness(14, 6, 14, 6);
            btnCancel.Click += delegate { this.DialogResult = false; this.Close(); };
            btnPanel.Children.Add(btnCancel);

            root.Children.Add(btnPanel);
            this.Content = root;
            this.Loaded += delegate { txtPassword.Focus(); };
        }
    }

    internal class SetupOrSettingsWindow : Window
    {
        private readonly bool isFirstRun;
        private readonly GuardConfig config;
        public bool Uninstalled { get; private set; }

        private Wpf.TextBlock lblTitle;
        private Wpf.TextBlock lblLang;
        private Wpf.ComboBox cmbLang;
        private Wpf.TextBlock lblP1;
        private Wpf.PasswordBox txtPwd;
        private Wpf.TextBlock lblP2;
        private Wpf.PasswordBox txtPwdConfirm;
        private Wpf.CheckBox chkStartMenu;
        private Wpf.CheckBox chkLockScreen;
        private Wpf.CheckBox chkPowerBtn;
        private Wpf.CheckBox chkAutoStart;
        private Wpf.Button btnSave;
        private Wpf.Button btnUninstall;

        public SetupOrSettingsWindow(GuardConfig cfg, bool firstRun)
        {
            this.config = cfg;
            this.isFirstRun = firstRun;
            this.ResizeMode = ResizeMode.NoResize;
            this.WindowStartupLocation = WindowStartupLocation.CenterScreen;
            this.SizeToContent = SizeToContent.WidthAndHeight;
            this.Topmost = true;
            this.FontFamily = new System.Windows.Media.FontFamily("Microsoft YaHei UI, Segoe UI");
            this.FontSize = 14;
            this.Background = new SolidColorBrush(System.Windows.Media.Color.FromRgb(249, 249, 251));

            Wpf.StackPanel root = new Wpf.StackPanel();
            root.Margin = new Thickness(24);
            root.Width = 520;

            lblTitle = new Wpf.TextBlock();
            lblTitle.TextWrapping = TextWrapping.Wrap;
            lblTitle.Margin = new Thickness(0, 0, 0, 16);
            root.Children.Add(lblTitle);

            Wpf.Grid grid = new Wpf.Grid();
            grid.Margin = new Thickness(0, 0, 0, 12);
            grid.ColumnDefinitions.Add(new Wpf.ColumnDefinition { Width = GridLength.Auto });
            grid.ColumnDefinitions.Add(new Wpf.ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });

            int row = 0;
            grid.RowDefinitions.Add(new Wpf.RowDefinition { Height = GridLength.Auto });

            lblLang = new Wpf.TextBlock();
            lblLang.VerticalAlignment = VerticalAlignment.Center;
            lblLang.Margin = new Thickness(0, 0, 14, 10);
            Wpf.Grid.SetRow(lblLang, row);
            Wpf.Grid.SetColumn(lblLang, 0);
            grid.Children.Add(lblLang);

            cmbLang = new Wpf.ComboBox();
            cmbLang.Padding = new Thickness(8, 5, 8, 5);
            cmbLang.Margin = new Thickness(0, 0, 0, 10);
            for (int i = 0; i < L.SupportedNames.Length; i++)
            {
                cmbLang.Items.Add(L.SupportedNames[i]);
            }
            int selectedIdx = Array.IndexOf(L.SupportedCodes, L.CurrentLang);
            cmbLang.SelectedIndex = selectedIdx >= 0 ? selectedIdx : 0;
            cmbLang.SelectionChanged += OnLanguageChanged;
            Wpf.Grid.SetRow(cmbLang, row);
            Wpf.Grid.SetColumn(cmbLang, 1);
            grid.Children.Add(cmbLang);
            row++;

            if (firstRun)
            {
                grid.RowDefinitions.Add(new Wpf.RowDefinition { Height = GridLength.Auto });
                lblP1 = new Wpf.TextBlock();
                lblP1.VerticalAlignment = VerticalAlignment.Center;
                lblP1.Margin = new Thickness(0, 0, 14, 10);
                Wpf.Grid.SetRow(lblP1, row);
                Wpf.Grid.SetColumn(lblP1, 0);
                grid.Children.Add(lblP1);

                txtPwd = new Wpf.PasswordBox();
                txtPwd.Padding = new Thickness(6, 5, 6, 5);
                txtPwd.Margin = new Thickness(0, 0, 0, 10);
                Wpf.Grid.SetRow(txtPwd, row);
                Wpf.Grid.SetColumn(txtPwd, 1);
                grid.Children.Add(txtPwd);
                row++;

                grid.RowDefinitions.Add(new Wpf.RowDefinition { Height = GridLength.Auto });
                lblP2 = new Wpf.TextBlock();
                lblP2.VerticalAlignment = VerticalAlignment.Center;
                lblP2.Margin = new Thickness(0, 0, 14, 6);
                Wpf.Grid.SetRow(lblP2, row);
                Wpf.Grid.SetColumn(lblP2, 0);
                grid.Children.Add(lblP2);

                txtPwdConfirm = new Wpf.PasswordBox();
                txtPwdConfirm.Padding = new Thickness(6, 5, 6, 5);
                txtPwdConfirm.Margin = new Thickness(0, 0, 0, 6);
                Wpf.Grid.SetRow(txtPwdConfirm, row);
                Wpf.Grid.SetColumn(txtPwdConfirm, 1);
                grid.Children.Add(txtPwdConfirm);
            }

            root.Children.Add(grid);

            chkStartMenu = new Wpf.CheckBox();
            chkStartMenu.IsChecked = cfg.HideStartMenuPower;
            chkStartMenu.Margin = new Thickness(0, 4, 0, 8);
            root.Children.Add(chkStartMenu);

            chkLockScreen = new Wpf.CheckBox();
            chkLockScreen.IsChecked = cfg.HideLockScreenPower;
            chkLockScreen.Margin = new Thickness(0, 4, 0, 8);
            root.Children.Add(chkLockScreen);

            chkPowerBtn = new Wpf.CheckBox();
            chkPowerBtn.IsChecked = cfg.DisablePhysicalPowerButton;
            chkPowerBtn.Margin = new Thickness(0, 4, 0, 8);
            root.Children.Add(chkPowerBtn);

            chkAutoStart = new Wpf.CheckBox();
            chkAutoStart.IsChecked = cfg.AutoStartOnLogon;
            chkAutoStart.Margin = new Thickness(0, 4, 0, 20);
            root.Children.Add(chkAutoStart);

            Wpf.DockPanel btnBar = new Wpf.DockPanel();
            btnBar.LastChildFill = false;

            if (!firstRun)
            {
                btnUninstall = new Wpf.Button();
                btnUninstall.Padding = new Thickness(14, 7, 14, 7);
                btnUninstall.Click += OnUninstallClick;
                Wpf.DockPanel.SetDock(btnUninstall, Wpf.Dock.Left);
                btnBar.Children.Add(btnUninstall);
            }

            btnSave = new Wpf.Button();
            btnSave.IsDefault = true;
            btnSave.Padding = new Thickness(18, 7, 18, 7);
            btnSave.Click += OnSaveClick;
            Wpf.DockPanel.SetDock(btnSave, Wpf.Dock.Right);
            btnBar.Children.Add(btnSave);

            root.Children.Add(btnBar);
            this.Content = root;
            ApplyLocalizedText();
        }

        private void OnLanguageChanged(object sender, Wpf.SelectionChangedEventArgs e)
        {
            int idx = cmbLang.SelectedIndex;
            if (idx >= 0 && idx < L.SupportedCodes.Length)
            {
                L.CurrentLang = L.SupportedCodes[idx];
                ApplyLocalizedText();
            }
        }

        private void ApplyLocalizedText()
        {
            this.Title = isFirstRun ? L.T("SetupTitle") : L.T("SettingsTitle");
            lblTitle.Text = isFirstRun ? L.T("SetupIntro") : L.T("SettingsIntro");
            lblLang.Text = L.T("LblLang");
            if (isFirstRun)
            {
                lblP1.Text = L.T("LblPwd");
                lblP2.Text = L.T("LblPwdConfirm");
            }
            chkStartMenu.Content = L.T("ChkStartMenu");
            chkLockScreen.Content = L.T("ChkLockScreen");
            chkPowerBtn.Content = L.T("ChkPowerBtn");
            chkAutoStart.Content = L.T("ChkAutoStart");
            btnSave.Content = isFirstRun ? L.T("BtnSaveFirst") : L.T("BtnSave");
            if (btnUninstall != null)
            {
                btnUninstall.Content = L.T("BtnUninstall");
            }
        }

        private void OnSaveClick(object sender, RoutedEventArgs e)
        {
            if (isFirstRun)
            {
                if (string.IsNullOrEmpty(txtPwd.Password) || txtPwd.Password.Length < 4)
                {
                    System.Windows.MessageBox.Show(this, L.T("ErrPwdLen"), L.T("NoticeTitle"),
                        MessageBoxButton.OK, MessageBoxImage.Warning);
                    return;
                }
                if (txtPwd.Password != txtPwdConfirm.Password)
                {
                    System.Windows.MessageBox.Show(this, L.T("ErrPwdMismatch"), L.T("NoticeTitle"),
                        MessageBoxButton.OK, MessageBoxImage.Warning);
                    return;
                }
                ConfigManager.SetPassword(config, txtPwd.Password);
            }

            int idx = cmbLang.SelectedIndex;
            if (idx >= 0 && idx < L.SupportedCodes.Length)
            {
                config.LanguageCode = L.SupportedCodes[idx];
                L.CurrentLang = config.LanguageCode;
            }

            config.HideStartMenuPower = chkStartMenu.IsChecked == true;
            config.HideLockScreenPower = chkLockScreen.IsChecked == true;
            config.DisablePhysicalPowerButton = chkPowerBtn.IsChecked == true;
            config.AutoStartOnLogon = chkAutoStart.IsChecked == true;

            ConfigManager.Save(config);
            SystemPolicyHelper.ApplyAll(config, true);

            this.DialogResult = true;
            this.Close();
        }

        private void OnUninstallClick(object sender, RoutedEventArgs e)
        {
            MessageBoxResult confirm = System.Windows.MessageBox.Show(
                this,
                L.T("ConfirmUninstall"),
                L.T("ConfirmUninstallTitle"),
                MessageBoxButton.YesNo,
                MessageBoxImage.Question);
            if (confirm == MessageBoxResult.Yes)
            {
                SystemPolicyHelper.PerformFullUninstall();
                System.Windows.MessageBox.Show(this, L.T("UninstallDone"), L.T("UninstallTitle"),
                    MessageBoxButton.OK, MessageBoxImage.Information);
                Uninstalled = true;
                this.DialogResult = false;
                this.Close();
            }
        }
    }

    internal class ChangePasswordWindow : Window
    {
        private readonly GuardConfig config;
        private Wpf.PasswordBox txtOld;
        private Wpf.PasswordBox txtNew;
        private Wpf.PasswordBox txtConfirm;

        public ChangePasswordWindow(GuardConfig cfg)
        {
            this.config = cfg;
            this.Title = L.T("ChangePwdTitle");
            this.ResizeMode = ResizeMode.NoResize;
            this.WindowStartupLocation = WindowStartupLocation.CenterScreen;
            this.SizeToContent = SizeToContent.WidthAndHeight;
            this.Topmost = true;
            this.FontFamily = new System.Windows.Media.FontFamily("Microsoft YaHei UI, Segoe UI");
            this.FontSize = 14;
            this.Background = new SolidColorBrush(System.Windows.Media.Color.FromRgb(249, 249, 251));

            Wpf.StackPanel root = new Wpf.StackPanel();
            root.Margin = new Thickness(24);
            root.Width = 420;

            Wpf.Grid grid = new Wpf.Grid();
            grid.Margin = new Thickness(0, 0, 0, 16);
            grid.ColumnDefinitions.Add(new Wpf.ColumnDefinition { Width = GridLength.Auto });
            grid.ColumnDefinitions.Add(new Wpf.ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });

            AddRow(grid, L.T("LblOldPwd"), 0, out txtOld);
            AddRow(grid, L.T("LblNewPwd"), 1, out txtNew);
            AddRow(grid, L.T("LblNewPwdConfirm"), 2, out txtConfirm);
            root.Children.Add(grid);

            Wpf.StackPanel btnPanel = new Wpf.StackPanel();
            btnPanel.Orientation = Wpf.Orientation.Horizontal;
            btnPanel.HorizontalAlignment = System.Windows.HorizontalAlignment.Right;

            Wpf.Button btnOk = new Wpf.Button();
            btnOk.Content = L.T("BtnConfirmChange");
            btnOk.IsDefault = true;
            btnOk.MinWidth = 96;
            btnOk.Padding = new Thickness(14, 6, 14, 6);
            btnOk.Margin = new Thickness(0, 0, 10, 0);
            btnOk.Click += OnConfirm;
            btnPanel.Children.Add(btnOk);

            Wpf.Button btnCancel = new Wpf.Button();
            btnCancel.Content = L.T("BtnCancel");
            btnCancel.IsCancel = true;
            btnCancel.MinWidth = 88;
            btnCancel.Padding = new Thickness(14, 6, 14, 6);
            btnCancel.Click += delegate { this.DialogResult = false; this.Close(); };
            btnPanel.Children.Add(btnCancel);

            root.Children.Add(btnPanel);
            this.Content = root;
        }

        private void AddRow(Wpf.Grid grid, string labelText, int row, out Wpf.PasswordBox box)
        {
            grid.RowDefinitions.Add(new Wpf.RowDefinition { Height = GridLength.Auto });
            Wpf.TextBlock lbl = new Wpf.TextBlock();
            lbl.Text = labelText;
            lbl.VerticalAlignment = VerticalAlignment.Center;
            lbl.Margin = new Thickness(0, 0, 14, 10);
            Wpf.Grid.SetRow(lbl, row);
            Wpf.Grid.SetColumn(lbl, 0);
            grid.Children.Add(lbl);

            box = new Wpf.PasswordBox();
            box.Padding = new Thickness(6, 5, 6, 5);
            box.Margin = new Thickness(0, 0, 0, 10);
            Wpf.Grid.SetRow(box, row);
            Wpf.Grid.SetColumn(box, 1);
            grid.Children.Add(box);
        }

        private void OnConfirm(object sender, RoutedEventArgs e)
        {
            if (!ConfigManager.VerifyPassword(config, txtOld.Password))
            {
                System.Windows.MessageBox.Show(this, L.T("ErrOldPwdWrong"), L.T("PwdVerifyFailTitle"),
                    MessageBoxButton.OK, MessageBoxImage.Error);
                return;
            }
            if (string.IsNullOrEmpty(txtNew.Password) || txtNew.Password.Length < 4)
            {
                System.Windows.MessageBox.Show(this, L.T("ErrPwdLen"), L.T("NoticeTitle"),
                    MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }
            if (txtNew.Password != txtConfirm.Password)
            {
                System.Windows.MessageBox.Show(this, L.T("ErrPwdMismatch"), L.T("NoticeTitle"),
                    MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }
            ConfigManager.SetPassword(config, txtNew.Password);
            ConfigManager.Save(config);
            ConfigManager.Log("Password updated.");
            System.Windows.MessageBox.Show(this, L.T("ChangePwdDone"), L.T("DoneTitle"),
                MessageBoxButton.OK, MessageBoxImage.Information);
            this.DialogResult = true;
            this.Close();
        }
    }

    internal class GuardHostForm : WinForms.Form
    {
        private readonly GuardConfig config;
        private WinForms.NotifyIcon trayIcon;
        private bool allowShutdown = false;

        public GuardHostForm(GuardConfig cfg)
        {
            this.config = cfg;
            this.Text = "Win11ServerShutdownGuardHost";
            this.ShowInTaskbar = false;
            this.WindowState = WinForms.FormWindowState.Minimized;
            this.FormBorderStyle = WinForms.FormBorderStyle.None;
            this.Size = new System.Drawing.Size(1, 1);
            this.Opacity = 0;

            trayIcon = new WinForms.NotifyIcon();
            trayIcon.Icon = CreateShieldIcon();
            trayIcon.Visible = true;
            trayIcon.DoubleClick += OnOpenSettings;
            RebuildTrayMenu();
        }

        protected override void OnLoad(EventArgs e)
        {
            base.OnLoad(e);
            this.Hide();
            UpdateBlockReason();
            ConfigManager.Log("Background shutdown guard started.");
            trayIcon.ShowBalloonTip(3000, L.T("BalloonStartedTitle"), L.T("BalloonStartedBody"), WinForms.ToolTipIcon.Info);
        }

        private void UpdateBlockReason()
        {
            NativeMethods.ShutdownBlockReasonDestroy(this.Handle);
            NativeMethods.ShutdownBlockReasonCreate(this.Handle, L.T("BlockReason"));
        }

        protected override void WndProc(ref WinForms.Message m)
        {
            if (m.Msg == NativeMethods.WM_QUERYENDSESSION || m.Msg == NativeMethods.WM_ENDSESSION)
            {
                if (!allowShutdown)
                {
                    SystemPolicyHelper.RunHidden("shutdown.exe", "/a");
                    ConfigManager.Log("Blocked unauthorized shutdown/restart request.");
                    trayIcon.ShowBalloonTip(4000, L.T("BalloonBlockedTitle"), L.T("BalloonBlockedBody"), WinForms.ToolTipIcon.Warning);
                    m.Result = IntPtr.Zero;
                    return;
                }
            }
            base.WndProc(ref m);
        }

        private void RebuildTrayMenu()
        {
            WinForms.ContextMenuStrip menu = new WinForms.ContextMenuStrip();

            WinForms.ToolStripMenuItem header = new WinForms.ToolStripMenuItem(L.T("TrayHeader"));
            header.Enabled = false;
            menu.Items.Add(header);
            menu.Items.Add(new WinForms.ToolStripSeparator());

            WinForms.ToolStripMenuItem itemShutdown = new WinForms.ToolStripMenuItem(L.T("MenuShutdown"));
            itemShutdown.Click += delegate { ExecuteAuthorizedPowerAction(false); };
            menu.Items.Add(itemShutdown);

            WinForms.ToolStripMenuItem itemRestart = new WinForms.ToolStripMenuItem(L.T("MenuRestart"));
            itemRestart.Click += delegate { ExecuteAuthorizedPowerAction(true); };
            menu.Items.Add(itemRestart);

            menu.Items.Add(new WinForms.ToolStripSeparator());

            WinForms.ToolStripMenuItem itemSettings = new WinForms.ToolStripMenuItem(L.T("MenuSettings"));
            itemSettings.Click += OnOpenSettings;
            menu.Items.Add(itemSettings);

            WinForms.ToolStripMenuItem itemChangePwd = new WinForms.ToolStripMenuItem(L.T("MenuChangePwd"));
            itemChangePwd.Click += OnChangePassword;
            menu.Items.Add(itemChangePwd);

            WinForms.ToolStripMenuItem itemLog = new WinForms.ToolStripMenuItem(L.T("MenuLog"));
            itemLog.Click += delegate
            {
                string logPath = ConfigManager.GetLogPath();
                if (File.Exists(logPath))
                {
                    Process.Start("notepad.exe", logPath);
                }
                else
                {
                    System.Windows.MessageBox.Show(L.T("NoLogMsg"), L.T("LogTitle"),
                        MessageBoxButton.OK, MessageBoxImage.Information);
                }
            };
            menu.Items.Add(itemLog);

            menu.Items.Add(new WinForms.ToolStripSeparator());

            WinForms.ToolStripMenuItem itemUninstall = new WinForms.ToolStripMenuItem(L.T("MenuUninstall"));
            itemUninstall.Click += OnUninstallFromMenu;
            menu.Items.Add(itemUninstall);

            WinForms.ToolStripMenuItem itemExit = new WinForms.ToolStripMenuItem(L.T("MenuExit"));
            itemExit.Click += OnExitGuard;
            menu.Items.Add(itemExit);

            if (trayIcon.ContextMenuStrip != null)
            {
                trayIcon.ContextMenuStrip.Dispose();
            }
            trayIcon.ContextMenuStrip = menu;
            string tip = L.T("TrayRunning");
            if (tip.Length > 63) tip = tip.Substring(0, 63);
            trayIcon.Text = tip;
        }

        private bool PromptAndVerifyPassword(string title, string message, string buttonText)
        {
            PasswordPromptWindow dlg = new PasswordPromptWindow(title, message, buttonText);
            if (dlg.ShowDialog() != true)
            {
                return false;
            }
            if (!ConfigManager.VerifyPassword(config, dlg.EnteredPassword))
            {
                ConfigManager.Log("Password verification failed: " + title);
                System.Windows.MessageBox.Show(L.T("PwdVerifyFail"), L.T("PwdVerifyFailTitle"),
                    MessageBoxButton.OK, MessageBoxImage.Error);
                return false;
            }
            return true;
        }

        private void ExecuteAuthorizedPowerAction(bool isRestart)
        {
            string title = isRestart ? L.T("AuthRestartTitle") : L.T("AuthShutdownTitle");
            string prompt = isRestart ? L.T("AuthRestartPrompt") : L.T("AuthShutdownPrompt");
            string btn = isRestart ? L.T("AuthRestartBtn") : L.T("AuthShutdownBtn");

            if (!PromptAndVerifyPassword(title, prompt, btn))
            {
                return;
            }

            allowShutdown = true;
            NativeMethods.ShutdownBlockReasonDestroy(this.Handle);
            ConfigManager.Log("Authorized power action: " + (isRestart ? "Restart" : "Shutdown"));

            string args = isRestart ? "/r /t 0" : "/s /t 0";
            SystemPolicyHelper.RunHidden("shutdown.exe", args);
        }

        private void OnOpenSettings(object sender, EventArgs e)
        {
            if (!PromptAndVerifyPassword(L.T("SettingsAuthTitle"), L.T("SettingsAuthPrompt"), L.T("BtnVerify")))
            {
                return;
            }

            SetupOrSettingsWindow form = new SetupOrSettingsWindow(config, false);
            bool? res = form.ShowDialog();
            if (form.Uninstalled)
            {
                allowShutdown = true;
                NativeMethods.ShutdownBlockReasonDestroy(this.Handle);
                trayIcon.Visible = false;
                WinForms.Application.Exit();
            }
            else if (res == true)
            {
                RebuildTrayMenu();
                UpdateBlockReason();
            }
        }

        private void OnChangePassword(object sender, EventArgs e)
        {
            ChangePasswordWindow form = new ChangePasswordWindow(config);
            form.ShowDialog();
        }

        private void OnUninstallFromMenu(object sender, EventArgs e)
        {
            if (!PromptAndVerifyPassword(L.T("UninstallTitle"), L.T("UninstallPrompt"), L.T("BtnVerify")))
            {
                return;
            }
            MessageBoxResult confirm = System.Windows.MessageBox.Show(
                L.T("ConfirmUninstall"),
                L.T("ConfirmUninstallTitle"),
                MessageBoxButton.YesNo,
                MessageBoxImage.Question);
            if (confirm == MessageBoxResult.Yes)
            {
                allowShutdown = true;
                NativeMethods.ShutdownBlockReasonDestroy(this.Handle);
                SystemPolicyHelper.PerformFullUninstall();
                System.Windows.MessageBox.Show(L.T("UninstallDone"), L.T("UninstallTitle"),
                    MessageBoxButton.OK, MessageBoxImage.Information);
                trayIcon.Visible = false;
                WinForms.Application.Exit();
            }
        }

        private void OnExitGuard(object sender, EventArgs e)
        {
            if (!PromptAndVerifyPassword(L.T("ExitAuthTitle"), L.T("ExitAuthPrompt"), L.T("BtnExit")))
            {
                return;
            }
            allowShutdown = true;
            NativeMethods.ShutdownBlockReasonDestroy(this.Handle);
            ConfigManager.Log("Guard exited by administrator.");
            trayIcon.Visible = false;
            WinForms.Application.Exit();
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
                g.Clear(System.Drawing.Color.Transparent);

                System.Drawing.Point[] shield = new System.Drawing.Point[]
                {
                    new System.Drawing.Point(16, 2),
                    new System.Drawing.Point(28, 7),
                    new System.Drawing.Point(26, 20),
                    new System.Drawing.Point(16, 30),
                    new System.Drawing.Point(6, 20),
                    new System.Drawing.Point(4, 7)
                };

                using (SolidBrush fill = new SolidBrush(System.Drawing.Color.FromArgb(16, 110, 190)))
                using (System.Drawing.Pen border = new System.Drawing.Pen(System.Drawing.Color.White, 2f))
                {
                    g.FillPolygon(fill, shield);
                    g.DrawPolygon(border, shield);
                }

                using (System.Drawing.Pen lockPen = new System.Drawing.Pen(System.Drawing.Color.White, 2.2f))
                using (SolidBrush lockBrush = new SolidBrush(System.Drawing.Color.White))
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
        private static void Main(string[] args)
        {
            try
            {
                WinForms.Application.EnableVisualStyles();
                WinForms.Application.SetCompatibleTextRenderingDefault(false);

                string argLang = null;
                bool isUninstallMode = false;
                if (args != null)
                {
                    foreach (string a in args)
                    {
                        if (string.Equals(a, "--uninstall", StringComparison.OrdinalIgnoreCase))
                        {
                            isUninstallMode = true;
                        }
                        else if (a.StartsWith("--lang=", StringComparison.OrdinalIgnoreCase))
                        {
                            argLang = L.NormalizeCode(a.Substring(7));
                        }
                    }
                }

                if (isUninstallMode)
                {
                    RunUninstallFlow();
                    return;
                }

                bool createdNew;
                using (Mutex mutex = new Mutex(true, @"Global\Win11ServerShutdownGuardMutex", out createdNew))
                {
                    if (!createdNew)
                    {
                        if (ConfigManager.Exists())
                        {
                            GuardConfig existing = ConfigManager.Load();
                            L.CurrentLang = existing.LanguageCode;
                        }
                        else
                        {
                            L.CurrentLang = argLang ?? L.DetectSystemLanguage();
                        }
                        System.Windows.MessageBox.Show(L.T("AlreadyRunning"), L.T("NoticeTitle"),
                            MessageBoxButton.OK, MessageBoxImage.Information);
                        return;
                    }

                    GuardConfig cfg;
                    if (!ConfigManager.Exists())
                    {
                        cfg = new GuardConfig();
                        if (!string.IsNullOrEmpty(argLang))
                        {
                            cfg.LanguageCode = argLang;
                        }
                        L.CurrentLang = cfg.LanguageCode;
                        SetupOrSettingsWindow setup = new SetupOrSettingsWindow(cfg, true);
                        if (setup.ShowDialog() != true)
                        {
                            return;
                        }
                    }
                    else
                    {
                        cfg = ConfigManager.Load();
                        L.CurrentLang = cfg.LanguageCode;
                        SystemPolicyHelper.ApplyAll(cfg, false);
                    }

                    WinForms.Application.Run(new GuardHostForm(cfg));
                }
            }
            catch (Exception ex)
            {
                System.Windows.MessageBox.Show(ex.ToString(), L.T("RuntimeErrTitle"),
                    MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private static void RunUninstallFlow()
        {
            if (ConfigManager.Exists())
            {
                GuardConfig cfg = ConfigManager.Load();
                L.CurrentLang = cfg.LanguageCode;
                PasswordPromptWindow dlg = new PasswordPromptWindow(
                    L.T("UninstallTitle"), L.T("UninstallPrompt"), L.T("BtnVerify"));
                if (dlg.ShowDialog() != true)
                {
                    return;
                }
                if (!ConfigManager.VerifyPassword(cfg, dlg.EnteredPassword))
                {
                    System.Windows.MessageBox.Show(L.T("PwdVerifyFail"), L.T("PwdVerifyFailTitle"),
                        MessageBoxButton.OK, MessageBoxImage.Error);
                    return;
                }
            }
            else
            {
                L.CurrentLang = L.DetectSystemLanguage();
            }

            MessageBoxResult confirm = System.Windows.MessageBox.Show(
                L.T("ConfirmUninstall"),
                L.T("ConfirmUninstallTitle"),
                MessageBoxButton.YesNo,
                MessageBoxImage.Question);
            if (confirm != MessageBoxResult.Yes)
            {
                return;
            }

            try
            {
                Process[] procs = Process.GetProcessesByName("ServerShutdownGuard");
                int selfId = Process.GetCurrentProcess().Id;
                foreach (Process p in procs)
                {
                    if (p.Id != selfId)
                    {
                        try { p.Kill(); } catch { }
                    }
                }
            }
            catch { }

            SystemPolicyHelper.PerformFullUninstall();
            System.Windows.MessageBox.Show(L.T("UninstallDone"), L.T("UninstallTitle"),
                MessageBoxButton.OK, MessageBoxImage.Information);
        }
    }
}
