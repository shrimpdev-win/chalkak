// 찰칵 — 언어
// 본체(Chalkak.cs)와 설치 프로그램(Setup.cs)이 함께 쓴다.
//   L.Use("")        시스템 언어를 따른다 (기본). 지원하지 않는 언어면 English
//   L.Use("ja")      en / ko / zh / ja 중 하나로 고정
//   L.T("capture")   지금 언어의 문구
//   L.F("tip_with_key", a, b)   {0} {1} 자리를 채운 문구
// 문구를 더할 때는 아래 표에 한 줄을 넣는다. 순서는 항상 English, 한국어, 简体中文, 日本語.

using System;
using System.Collections.Generic;
using System.Drawing;
using System.Globalization;
using System.IO;

namespace Chalkak
{
    // Both setup and the app must resolve the same localized capture folder.
    static class CaptureFolder
    {
        static readonly char[] invalidNameChars = Path.GetInvalidFileNameChars();

        public static bool IsAbsolute(string path)
        {
            return AbsoluteFolderPath(path) != null;
        }

        static string AbsoluteFolderPath(string path)
        {
            if (string.IsNullOrEmpty(path)) return null;
            string[] parts = path.Replace('/', '\\').Split('\\');
            int firstFolder;
            if (parts[0].Length == 0)
            {
                if (parts.Length < 4 || parts[1].Length != 0) return null;
                string server = parts[2], share = parts[3];
                if (server.TrimEnd('.').Length == 0 || server.EndsWith(" ", StringComparison.Ordinal) ||
                    server.IndexOfAny(invalidNameChars) >= 0 || !IsFolderName(share)) return null;
                if (string.Equals(share, "pipe", StringComparison.OrdinalIgnoreCase) ||
                    string.Equals(share, "mailslot", StringComparison.OrdinalIgnoreCase) ||
                    string.Equals(share, "IPC$", StringComparison.OrdinalIgnoreCase)) return null;
                firstFolder = 4;
            }
            else
            {
                string drive = parts[0];
                if (parts.Length < 2 || drive.Length != 2 || drive[1] != ':' ||
                    !((drive[0] >= 'A' && drive[0] <= 'Z') || (drive[0] >= 'a' && drive[0] <= 'z'))) return null;
                firstFolder = 1;
            }
            for (int i = firstFolder; i < parts.Length; i++)
            {
                string name = parts[i];
                if (name.Length == 0 || name == "." || name == "..") continue;
                if (!IsFolderName(name) || IsDeviceName(name)) return null;
            }
            try
            {
                return Path.GetFullPath(path);
            }
            catch (ArgumentException) { return null; }
            catch (NotSupportedException) { return null; }
            catch (IOException) { return null; }
            catch (System.Security.SecurityException) { return null; }
        }

        static bool IsFolderName(string name)
        {
            return name.Length > 0 && name.IndexOfAny(invalidNameChars) < 0 &&
                name[name.Length - 1] != ' ' && name[name.Length - 1] != '.';
        }

        static bool IsDeviceName(string name)
        {
            int dot = name.IndexOf('.');
            string stem = (dot < 0 ? name : name.Substring(0, dot)).TrimEnd(' ').ToUpperInvariant();
            if (stem == "CON" || stem == "PRN" || stem == "AUX" || stem == "NUL") return true;
            if (string.Equals(name, "CONIN$", StringComparison.OrdinalIgnoreCase) ||
                string.Equals(name, "CONOUT$", StringComparison.OrdinalIgnoreCase)) return true;
            return stem.Length == 4 && "123456789¹²³".IndexOf(stem[3]) >= 0 &&
                (stem.StartsWith("COM", StringComparison.Ordinal) || stem.StartsWith("LPT", StringComparison.Ordinal));
        }

        public static string Resolve(string custom)
        {
            string absolute = AbsoluteFolderPath(custom);
            if (absolute != null) return absolute;
            string pictures = Environment.GetFolderPath(Environment.SpecialFolder.MyPictures,
                Environment.SpecialFolderOption.DoNotVerify);
            if (string.IsNullOrEmpty(pictures))
            {
                string profile = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
                if (string.IsNullOrEmpty(profile)) throw new DirectoryNotFoundException();
                pictures = Path.Combine(profile, "Pictures");
            }
            string ko = Path.Combine(pictures, L.Row("app")[L.Ko]);
            string en = Path.Combine(pictures, L.Row("app")[L.En]);
            if (Directory.Exists(ko)) return ko;
            if (Directory.Exists(en)) return en;
            string available;
            string existing = FindNumberedFolder(pictures, out available);
            if (existing != null) return existing;
            string preferred = L.IsKorean ? ko : en;
            string alternate = L.IsKorean ? en : ko;
            if (!File.Exists(preferred)) return preferred;
            if (!File.Exists(alternate)) return alternate;
            return available;
        }

        static string FindNumberedFolder(string pictures, out string available)
        {
            const string prefix = "Chalkak (";
            for (int n = 2; ; n++)
            {
                available = Path.Combine(pictures, prefix + n.ToString(CultureInfo.InvariantCulture) + ")");
                if (Directory.Exists(available)) return available;
                if (!File.Exists(available)) break;
            }
            // Reuse earlier captures even if a lower-numbered file has since been moved.
            string existing = null;
            int lowest = int.MaxValue;
            try
            {
                foreach (string path in Directory.EnumerateDirectories(pictures, prefix + "*)"))
                {
                    string name = Path.GetFileName(path);
                    if (!name.StartsWith(prefix, StringComparison.OrdinalIgnoreCase) ||
                        !name.EndsWith(")", StringComparison.Ordinal)) continue;
                    string suffix = name.Substring(prefix.Length, name.Length - prefix.Length - 1);
                    int n;
                    if (int.TryParse(suffix, NumberStyles.None, CultureInfo.InvariantCulture, out n) &&
                        n >= 2 && suffix[0] != '0' && (existing == null || n < lowest ||
                        (n == lowest && string.CompareOrdinal(path, existing) < 0)))
                    {
                        existing = path;
                        lowest = n;
                    }
                }
            }
            catch (UnauthorizedAccessException) { } // Some shares allow named lookups but not listing.
            catch (IOException) { }
            return existing;
        }
    }

    static class L
    {
        public const int En = 0, Ko = 1, Zh = 2, Ja = 3;

        // 설정 파일에 적는 값과, 고르는 목록에 보이는 이름 (각 언어의 자기 이름이라 번역하지 않는다)
        public static readonly string[] Codes = { "en", "ko", "zh", "ja" };
        public static readonly string[] Names = { "English", "한국어", "简体中文", "日本語" };

        static string setting = "";
        static int cur = SystemIndex();
        static string fontName;

        // 사용자가 고른 값. ""이면 시스템 언어
        public static string Setting { get { return setting; } }

        // 지금 쓰고 있는 언어 (En, Ko, Zh, Ja)
        public static int Index { get { return cur; } }

        public static bool IsKorean { get { return cur == Ko; } }

        // 윈도우 표시 언어. 넷 중 하나가 아니면 English
        public static int SystemIndex()
        {
            try
            {
                string two = CultureInfo.CurrentUICulture.TwoLetterISOLanguageName.ToLowerInvariant();
                int i = Array.IndexOf(Codes, two);
                if (i >= 0) return i;
            }
            catch { }
            return En;
        }

        // code: "", "en", "ko", "zh", "ja". 모르는 값은 시스템 언어로 본다
        public static void Use(string code)
        {
            code = (code ?? "").Trim().ToLowerInvariant();
            int i = Array.IndexOf(Codes, code);
            setting = i >= 0 ? code : "";
            cur = i >= 0 ? i : SystemIndex();
            fontName = null;
        }

        // 지금 언어에 맞는 글꼴. 없는 글꼴이면 Segoe UI (모자란 글자는 윈도우가 다른 글꼴에서 채운다)
        public static string FontName
        {
            get
            {
                if (fontName != null) return fontName;
                string want = cur == Ko ? "Malgun Gothic" : cur == Zh ? "Microsoft YaHei UI" : cur == Ja ? "Yu Gothic UI" : "Segoe UI";
                try
                {
                    // 글꼴 이름은 윈도우 표시 언어에 따라 "맑은 고딕"처럼 번역되어 나오므로 영어 이름(0x0409)으로 견준다
                    using (Font f = new Font(want, 9f))
                        fontName = string.Equals(f.FontFamily.GetName(0x0409), want, StringComparison.OrdinalIgnoreCase) ? want : "Segoe UI";
                }
                catch { fontName = "Segoe UI"; }
                return fontName;
            }
        }

        public static string T(string key)
        {
            string[] row;
            if (!table.TryGetValue(key, out row)) return key;
            string v = cur < row.Length ? row[cur] : null;
            return string.IsNullOrEmpty(v) ? row[En] : v;
        }

        public static string F(string key, params object[] args)
        {
            try { return string.Format(T(key), args); }
            catch (FormatException) { return T(key); }
        }

        // 표에 있는 모든 키 (점검용)
        public static IEnumerable<string> Keys { get { return table.Keys; } }

        // 한 키의 네 언어 문구 (점검용). 없으면 null
        public static string[] Row(string key)
        {
            string[] row;
            return table.TryGetValue(key, out row) ? row : null;
        }

        static readonly Dictionary<string, string[]> table = Build();

        static Dictionary<string, string[]> Build()
        {
            Dictionary<string, string[]> t = new Dictionary<string, string[]>();
            table0 = t;
            Fill();
            table0 = null;
            return t;
        }

        static Dictionary<string, string[]> table0;

        static void Add(string key, string en, string ko, string zh, string ja)
        {
            table0.Add(key, new string[] { en, ko, zh, ja });
        }

        static void Fill()
        {
            // ── 이름 ────────────────────────────────────────────────
            Add("app", "Chalkak", "찰칵", "Chalkak", "Chalkak");

            // ── 본체: 큰 창 · 미니 모드 ──────────────────────────────
            Add("capture", "Capture", "캡처", "截图", "キャプチャ");
            Add("copied_short", "Copied", "복사됨", "已复制", "コピー済み");
            Add("saved_short", "Saved", "저장됨", "已保存", "保存済み");
            Add("failed_short", "Failed", "실패", "失败", "失敗");
            Add("press_capture", "Press Capture to start", "캡처를 눌러 시작", "点击“截图”开始", "「キャプチャ」を押して開始");
            Add("hint_drag", "Drag for an area, click for a window", "끌면 영역, 누르면 창", "拖动选区域，点击选窗口", "ドラッグで範囲、クリックでウィンドウ");

            // ── 본체: 풍선 도움말 ───────────────────────────────────
            Add("tip_with_key", "{0} ({1})", "{0} ({1})", "{0} ({1})", "{0} ({1})");
            Add("this_monitor", "This whole monitor", "이 모니터 전체", "当前整个显示器", "このモニター全体");
            Add("settings", "Settings", "설정", "设置", "設定");
            Add("expand", "Expand", "크게 보기", "展开", "大きく表示");
            Add("shrink", "Mini mode", "작게 보기", "缩小", "小さく表示");
            Add("hide_to_tray", "Hide to tray", "트레이로 숨기기", "隐藏到托盘", "トレイに隠す");
            Add("open_folder", "Open save folder", "저장 폴더 열기", "打开保存文件夹", "保存フォルダーを開く");

            // ── 본체: 결과 알림 ─────────────────────────────────────
            Add("capture_failed", "Couldn't capture", "캡처하지 못했어요", "截图失败", "キャプチャできませんでした");
            Add("saved", "Saved", "저장했어요", "已保存", "保存しました");
            Add("save_failed", "Couldn't save", "저장하지 못했어요", "保存失败", "保存できませんでした");
            Add("copied_saved", "Copied and saved", "복사하고 저장했어요", "已复制并保存", "コピーして保存しました");
            Add("copied_not_saved", "Save failed · Copied", "저장 실패 · 복사 완료", "保存失败 · 已复制", "保存失敗・コピー済み");
            Add("saved_not_copied", "Copy failed · Saved", "복사 실패 · 저장 완료", "复制失败 · 已保存", "コピー失敗・保存済み");

            // ── 본체: 오른쪽 버튼 메뉴 · 트레이 ─────────────────────
            Add("menu_full", "Capture this monitor", "이 모니터 전체 캡처", "截取当前显示器", "このモニター全体をキャプチャ");
            Add("mini_shape", "Mini mode shape", "미니 모드 모양", "迷你模式形状", "ミニモードの形");
            Add("shape_v", "Vertical bar", "세로 막대", "竖条", "縦バー");
            Add("shape_h", "Horizontal pill", "가로 알약", "横条", "横バー");
            Add("hide_mode", "Auto-hide", "숨기는 방식", "隐藏方式", "隠し方");
            Add("hide_none", "Don't hide", "숨기지 않기", "不隐藏", "隠さない");
            Add("hide_drawer", "Drawer: tuck into the screen edge", "서랍: 화면 가장자리에 숨기기", "抽屉：收到屏幕边缘", "引き出し: 画面の端に隠す");
            Add("hide_tray", "Tray: open from the tray icon", "트레이: 아이콘을 누르면 열기", "托盘：点击图标打开", "トレイ: アイコンをクリックで開く");
            Add("always_top", "Always on top", "항상 위에 두기", "窗口置顶", "常に手前に表示");
            Add("menu_settings", "Settings…", "설정…", "设置…", "設定…");
            Add("quit", "Quit", "끝내기", "退出", "終了");
            Add("tray_hint", "Click the tray icon to open.", "트레이 아이콘을 누르면 열립니다.", "点击托盘图标即可打开。", "トレイのアイコンをクリックすると開きます。");

            // ── 설정 창 ─────────────────────────────────────────────
            Add("settings_title", "Chalkak Settings", "찰칵 설정", "Chalkak 设置", "Chalkak 設定");
            Add("settings_save_failed", "Couldn't save settings", "설정을 저장하지 못했어요", "无法保存设置", "設定を保存できませんでした");
            Add("menu_pause_hk", "Pause shortcuts", "단축키 일시 중지", "暂停快捷键", "ショートカットを一時停止");
            Add("menu_resume_hk", "Resume shortcuts", "단축키 다시 사용", "恢复快捷键", "ショートカットを再開");
            Add("hk_paused", "Shortcuts paused", "단축키 일시 중지", "快捷键已暂停", "ショートカットを一時停止");
            Add("hk_resumed", "Shortcuts active", "단축키 다시 사용 중", "快捷键已恢复", "ショートカットを再開");
            Add("hk_yielding", "Remote viewer active", "원격 뷰어에 양보 중", "远程窗口使用中", "リモート操作中");
            Add("hk_paused_short", "Paused", "중지", "已暂停", "停止中");
            Add("hk_resumed_short", "Active", "사용 중", "已恢复", "有効");
            Add("hk_yield_failed", "Could not watch remote windows", "원격 창 전환을 감지할 수 없어요", "无法检测远程窗口切换", "リモートウィンドウを検出できません");
            Add("row_hk_yield", "Yield shortcuts to remote viewers", "원격 뷰어에 단축키 양보", "远程窗口优先使用快捷键", "リモート画面のキー操作を優先");
            Add("menu_drawer_flip", "Move drawer to opposite edge", "반대쪽 가장자리로 이동", "移到另一侧边缘", "反対側の端へ移動");
            Add("row_drawer_click", "Open drawer only on click", "서랍을 클릭으로만 열기", "仅点击时打开抽屉", "クリックでのみ引き出しを開く");
            Add("row_hk_area", "Area capture shortcut", "영역 캡처 단축키", "区域截图快捷键", "範囲キャプチャのキー");
            Add("row_hk_full", "Full monitor shortcut", "모니터 전체 단축키", "整个显示器快捷键", "モニター全体のキー");
            Add("row_folder", "Save to", "저장 위치", "保存位置", "保存先");
            Add("row_format", "File format", "파일 형식", "文件格式", "ファイル形式");
            Add("row_clip_remote_fit", "Resize remote clipboard images", "원격 복사용 그림 크기 줄이기", "缩小远程剪贴板图片", "リモートコピー用に画像を縮小");
            Add("clip_fitted", "Smaller copy made", "그림을 줄여 복사했어요", "已缩小复制", "縮小してコピーしました");
            Add("clip_fitted_saved", "Smaller copy · Saved full size", "축소 복사 · 원본 크기 저장", "缩小复制 · 原尺寸保存", "縮小コピー・原寸で保存");
            Add("clip_fitted_not_saved", "Save failed · Smaller copy", "원본 저장 실패 · 축소 복사", "保存失败 · 已缩小复制", "原寸保存失敗・縮小コピー");
            Add("clip_fitted_short", "Resized", "축소 복사", "已缩小", "縮小済み");
            Add("row_copy", "Copy right after capture", "찍으면 바로 복사", "截图后立即复制", "撮ったらすぐコピー");
            Add("shape_v_short", "Vertical", "세로", "竖", "縦");
            Add("shape_h_short", "Horizontal", "가로", "横", "横");
            Add("hide_none_short", "Off", "안 숨김", "不隐藏", "なし");
            Add("hide_drawer_short", "Drawer", "서랍", "抽屉", "引き出し");
            Add("hide_tray_short", "Tray", "트레이", "托盘", "トレイ");
            Add("row_autostart", "Start with Windows", "윈도우 시작할 때 실행", "开机时启动", "Windows 起動時に実行");
            Add("autostart_failed", "Startup change failed", "자동 실행 변경 실패", "开机启动设置失败", "自動起動の変更に失敗");
            Add("row_lang", "Language", "언어", "语言", "言語");
            Add("lang_system", "System default", "시스템 언어", "跟随系统", "システムの言語");
            Add("press_new_key", "Press new keys", "새 키를 누르세요", "请按新快捷键", "新しいキーを押す");
            Add("need_modifier", "Use it with Ctrl, Alt, or Shift", "Ctrl, Alt, Shift와 함께 눌러 주세요", "请与 Ctrl、Alt 或 Shift 一起按", "Ctrl・Alt・Shift と一緒に押してください");
            Add("key_in_use", "Already in use, so it was left as is", "이미 쓰이고 있는 키라서 그대로 두었어요", "该按键已被占用，未作更改", "使用中のキーなので変更しませんでした");
            Add("pick_folder", "Choose a folder to save captures in.", "캡처를 저장할 폴더를 고르세요.", "请选择保存截图的文件夹。", "キャプチャの保存先フォルダーを選んでください。");

            // ── 영역 고르는 화면 ────────────────────────────────────
            Add("overlay_hint", "{0}  ·  Space to fine-tune  ·  Esc cancel", "{0}  ·  Space 고정·미세 조정  ·  Esc 취소", "{0}  ·  Space 锁定微调  ·  Esc 取消", "{0}  ·  Space 固定・微調整  ·  Esc キャンセル");

            // ── 설치 프로그램 ───────────────────────────────────────
            Add("setup_tagline", "Capture your screen and copy text offline.", "화면을 찍고 글자를 바로 복사하세요.", "轻松截图，离线复制文字。", "画面をキャプチャして、文字をオフラインでコピー。");
            Add("setup_update", "Update", "업데이트", "更新", "更新");
            Add("setup_reinstall", "Reinstall", "다시 설치", "重新安装", "再インストール");
            Add("setup_preserve", "Captures and settings stay with you", "캡처와 설정은 그대로 유지돼요", "保留截图和设置", "画像と設定を引き継ぎます");
            Add("setup_newer", "A newer version of Chalkak is already installed.", "더 최신 버전의 찰칵이 설치되어 있어요.", "已安装更高版本的 Chalkak。", "新しいバージョンの Chalkak が既にインストールされています。");
            Add("setup_keep_version", "Keep your current version. Your captures and settings are unchanged.", "설치된 버전을 계속 사용하세요. 캡처와 설정은 그대로 유지됩니다.", "请继续使用当前版本。截图和设置保持不变。", "現在のバージョンをお使いください。画像と設定はそのまま残ります。");
            Add("setup_shortcuts", "Desktop shortcut", "바탕 화면 바로 가기", "桌面快捷方式", "デスクトップにショートカットを作成");
            Add("setup_startup", "Start with Windows", "Windows 시작 시 자동 실행", "随 Windows 启动", "Windows 起動時に自動実行");
            Add("setup_license", "License", "라이선스", "许可证", "ライセンス");
            Add("setup_back", "Back", "뒤로", "返回", "戻る");
            Add("setup_close", "Close", "닫기", "关闭", "閉じる");
            Add("setup_languages", "Language", "언어", "语言", "言語");
            Add("setup_folder", "Install location", "설치 위치", "安装位置", "インストール先");
            Add("setup_prepare", "Ready to install", "설치 준비", "准备安装", "インストールの準備");
            Add("setup_working", "Installing Chalkak", "찰칵 설치 중", "正在安装 Chalkak", "Chalkak をインストール中");
            Add("setup_check_step", "Verify", "검증", "验证", "確認");
            Add("setup_options_step", "Options", "옵션", "选项", "設定");
            Add("setup_verify", "Verifying files", "설치 파일 확인", "验证安装文件", "ファイルの検証");
            Add("setup_installing", "Installing files", "프로그램 설치", "安装程序文件", "プログラムのインストール");
            Add("setup_options", "Applying your preferences", "바로 가기와 시작 옵션 적용", "应用快捷方式和启动选项", "ショートカットと起動設定の適用");
            Add("setup_complete", "Chalkak is ready", "설치를 마쳤어요", "安装完成", "インストールが完了しました");
            Add("setup_updated", "Chalkak is up to date", "업데이트를 마쳤어요", "更新完成", "更新が完了しました");
            Add("setup_reinstalled", "Chalkak is installed again", "다시 설치했어요", "重新安装完成", "再インストールが完了しました");
            Add("setup_open_hint", "Open Chalkak now or find it in the Start menu.", "지금 실행하거나 시작 메뉴에서 찰칵을 찾으세요.", "现在启动或从开始菜单打开 Chalkak。", "今すぐ、またはスタートメニューから Chalkak を開けます。");
            Add("setup_error", "Installation paused", "설치를 마치지 못했어요", "安装未完成", "インストールできませんでした");
            Add("setup_partial", "One last step", "옵션만 남았어요", "还差最后一步", "あと一歩です");
            Add("setup_retry", "Try again", "다시 시도", "重试", "再試行");
            Add("setup_retry_options", "Retry preferences", "옵션만 다시 적용", "重新应用选项", "設定だけ再試行");
            Add("setup_integrity", "The files failed verification. Get a new installer from shrimpdev.win.", "설치 파일을 확인할 수 없어요. shrimpdev.win에서 다시 받아 주세요.", "文件验证失败。请从 shrimpdev.win 重新下载安装程序。", "ファイルの検証に失敗しました。shrimpdev.win からもう一度入手してください。");
            Add("setup_temp", "Check free space and access to your temporary folder, then try again.", "임시 폴더의 여유 공간과 쓰기 권한을 확인한 뒤 다시 시도하세요.", "请检查临时文件夹的可用空间和写入权限，然后重试。", "一時フォルダーの空き容量と書き込み権限を確認して再試行してください。");
            Add("setup_conflict", "Another file or registration uses this location. Check the existing installation and try again.", "같은 위치에 다른 파일이나 등록 정보가 있어요. 기존 설치를 확인한 뒤 다시 시도하세요.", "此位置已有其他文件或注册项。请检查现有安装并重试。", "同じ場所に別のファイルまたは登録情報があります。既存のインストールを確認してください。");
            Add("setup_options_error", "Chalkak is installed. Check shortcut and startup permissions, then retry just these settings.", "찰칵은 설치됐어요. 바로 가기와 자동 실행 권한을 확인한 뒤 옵션만 다시 적용하세요.", "Chalkak 已安装。请检查快捷方式和自动启动权限，然后仅重试设置。", "インストール済みです。ショートカットと自動起動の権限を確認し、設定だけ再試行してください。");
            Add("setup_launch_error", "Couldn’t open Chalkak", "찰칵을 실행하지 못했어요", "无法打开 Chalkak", "Chalkak を開けませんでした");
            Add("setup_launch_hint", "Try again or open Chalkak from the Start menu.", "다시 시도하거나 시작 메뉴에서 찰칵을 실행하세요.", "请重试或从开始菜单打开 Chalkak。", "再試行するか、スタートメニューから開いてください。");
            Add("setup_unknown", "Check disk space and folder permissions, then try again.", "저장 공간과 폴더 권한을 확인한 뒤 다시 시도하세요.", "请检查磁盘空间和文件夹权限，然后重试。", "空き容量とフォルダーの権限を確認して再試行してください。");
            Add("setup_title", "Chalkak Setup", "찰칵 설치", "Chalkak 安装", "Chalkak セットアップ");
            Add("setup_body", "The simplest screen capture.\nInstalls for this account only, no administrator rights needed.", "가장 단순한 화면 캡처.\n관리자 권한 없이 이 계정에만 설치합니다.", "最简单的截图工具。\n仅为当前账户安装，无需管理员权限。", "いちばんシンプルな画面キャプチャ。\n管理者権限なしで、このアカウントにだけインストールします。");
            Add("setup_desktop", "Create a desktop shortcut", "바탕 화면에 바로 가기 만들기", "创建桌面快捷方式", "デスクトップにショートカットを作成");
            Add("setup_autostart", "Start with Windows", "윈도우를 시작할 때 함께 실행", "开机时自动启动", "Windows の起動時に実行");
            Add("setup_install", "Install", "설치", "安装", "インストール");
            Add("setup_done", "All set.\nFind it in the Start menu as “{0}”.", "설치를 마쳤어요.\n시작 메뉴에서 ‘{0}’으로 찾을 수 있습니다.", "安装完成。\n可在“开始”菜单中找到“{0}”。", "インストールが完了しました。\nスタートメニューの「{0}」から起動できます。");
            Add("setup_run", "Open Chalkak", "찰칵 실행", "启动 Chalkak", "Chalkak を起動");
            Add("setup_failed", "Couldn't install.", "설치하지 못했어요.", "安装失败。", "インストールできませんでした。");
            Add("uninstall_title", "Uninstall Chalkak", "찰칵 제거", "卸载 Chalkak", "Chalkak のアンインストール");
            Add("uninstall_confirm", "Uninstall Chalkak?\n\nYour settings and captures ({0}) will be kept.", "찰칵을 제거할까요?\n\n설정과 찍어 둔 그림({0})은 그대로 둡니다.", "要卸载 Chalkak 吗？\n\n设置和已保存的截图（{0}）会保留。", "Chalkak をアンインストールしますか？\n\n設定と撮った画像（{0}）はそのまま残ります。");
            Add("uninstall_done", "Chalkak has been uninstalled.", "찰칵을 제거했어요.", "已卸载 Chalkak。", "Chalkak をアンインストールしました。");
            Add("shortcut_desc", "Screen capture", "화면 캡처", "截图", "画面キャプチャ");

            Add("hotkey_conflict", "{0}: already in use by another app", "{0}: 다른 프로그램이 쓰고 있어요", "{0}：已被其他程序占用", "{0}: 他のアプリが使用中です");
            Add("open_folder_failed", "Cannot open folder", "저장 폴더 열기 실패", "无法打开保存文件夹", "保存フォルダーを開けません");
            Add("close_tray_hint", "Chalkak is still running in the tray.", "찰칵은 트레이에 남아 있어요.", "Chalkak 仍在托盘中运行。", "Chalkak はトレイに残っています。");

            Add("hotkey_failed", "Another app is using this shortcut", "다른 프로그램이 쓰고 있는 단축키예요", "此快捷键已被其他应用占用", "別のアプリがこのキーを使っています");
            Add("top_locked_drawer", "Drawer mode always stays on top", "서랍 방식에서는 항상 위에 있어요", "抽屉模式下始终置顶", "引き出しモードでは常に手前に表示されます");
            Add("crash_msg", "An unexpected error occurred.\nDetails were saved to {0}.", "예기치 않은 오류가 발생했어요.\n자세한 내용을 {0}에 저장했습니다.", "发生了意外错误。\n详细信息已保存到 {0}。", "予期しないエラーが発生しました。\n詳細は {0} に保存されました。");

            Add("setup_missing", "The installer file is damaged.", "설치 파일이 손상되었어요.", "安装文件已损坏。", "インストーラーが破損しています。");
            Add("setup_occupied", "Another item already uses this name.\n{0}", "다른 항목이 이미 이 이름을 사용하고 있어요.\n{0}", "此名称已被其他项目使用。\n{0}", "この名前は別の項目で使われています。\n{0}");
            Add("setup_link_failed", "Couldn't verify the shortcut in {0}.", "{0}에 만든 바로 가기를 확인하지 못했어요.", "无法验证 {0} 中的快捷方式。", "{0} に作成したショートカットを確認できませんでした。");
            Add("setup_close_app", "Quit Chalkak from the tray, then try again.", "트레이에서 찰칵을 종료한 뒤 다시 시도해 주세요.", "请从系统托盘退出 Chalkak，然后重试。", "通知領域から Chalkak を終了して、もう一度お試しください。");
            Add("setup_busy", "Another Chalkak setup is running. Try again when it finishes.", "다른 찰칵 설치 프로그램이 끝난 뒤 다시 시도해 주세요.", "另一个 Chalkak 安装程序正在运行。请在其完成后重试。", "別の Chalkak セットアップが実行中です。終了後にもう一度お試しください。");

            // ── OCR · v1.2 업그레이드 ──
            Add("menu_ocr_screen", "Copy text from screen", "화면 글자 복사", "复制屏幕文字", "画面の文字をコピー");
            Add("menu_ocr_image", "Copy text from this image", "이 그림의 글자 복사", "复制此图中的文字", "この画像の文字をコピー");
            Add("menu_ocr_last", "Copy text from last capture", "마지막 그림의 글자 복사", "复制上次截图中的文字", "直前の画像の文字をコピー");
            Add("menu_ocr_lang", "Copy text in another language", "다른 언어로 글자 복사", "用其他语言复制文字", "別の言語で文字をコピー");
            Add("menu_recopy", "Copy image again", "그림 다시 복사", "重新复制图片", "画像をもう一度コピー");
            Add("menu_recent_open", "Open", "열기", "打开", "開く");
            Add("menu_recent_copy", "Copy image", "그림 복사", "复制图片", "画像をコピー");
            Add("menu_recent_ocr", "Copy text", "글자 복사", "复制文字", "文字をコピー");
            Add("menu_recent", "Recent captures", "최근 캡처", "最近截图", "最近のキャプチャ");
            Add("overlay_hint_ocr", "Drag an area  ·  Click a window  ·  T text", "끌면 영역  ·  누르면 창  ·  T 글자", "拖动选区域  ·  点击选窗口  ·  T 文字", "ドラッグで範囲  ·  クリックで窓  ·  T 文字");
            Add("overlay_hint_text_mode", "Drag or click for text  ·  T image", "끌거나 눌러 글자 복사  ·  T 그림", "拖动或点击复制文字  ·  T 图片", "ドラッグ・クリックで文字コピー  ·  T 画像");
            Add("overlay_hint_nudge", "Arrows move  ·  Shift resize  ·  Ctrl 10 px  ·  Space unlock  ·  Enter confirm  ·  Esc cancel", "화살표 이동  ·  Shift 크기  ·  Ctrl 10px  ·  Space 해제  ·  Enter 확정  ·  Esc 취소", "方向键移动  ·  Shift 调大小  ·  Ctrl 10px  ·  Space 解锁  ·  Enter 确认  ·  Esc 取消", "矢印で移動  ·  Shift サイズ  ·  Ctrl 10px  ·  Space 解除  ·  Enter 確定  ·  Esc 中止");
            Add("overlay_text_badge", "Text", "글자", "文字", "文字");
            Add("ocr_reading", "Reading text…", "글자를 읽는 중…", "正在识别文字…", "文字を読み取り中…");
            Add("ocr_reading_short", "Reading", "읽는 중", "识别中", "読取中");
            Add("ocr_copied", "Text copied ({0})", "글자 복사 완료 ({0}자)", "已复制文字（{0} 字）", "文字コピー済み（{0} 字）");
            Add("ocr_no_text", "No text found", "글자를 찾지 못했어요", "未找到文字", "文字が見つかりません");
            Add("ocr_no_text_short", "No text", "글자 없음", "无文字", "文字なし");
            Add("ocr_copy_failed", "Couldn't copy text", "글자를 복사하지 못했어요", "无法复制文字", "文字をコピーできません");
            Add("ocr_no_lang", "Add an OCR language", "OCR 언어 추가 필요", "请添加 OCR 语言", "OCR 言語を追加してください");
            Add("ocr_unavailable", "OCR unavailable", "글자 인식 사용 불가", "文字识别不可用", "文字認識を利用できません");
            Add("ocr_failed", "Couldn't read text", "글자를 읽지 못했어요", "文字识别失败", "文字を読み取れませんでした");
            Add("ocr_busy", "Finishing previous OCR…", "이전 글자 인식 중…", "正在识别上一段文字…", "前の文字を認識中…");
            Add("image_missing", "Cannot open image", "원본 그림을 열 수 없어요", "无法打开原图", "元の画像を開けません");
            Add("image_recopied", "Image copied", "그림을 다시 복사했어요", "已重新复制图片", "画像をコピーしました");
            Add("save_busy", "Saving… Try again soon", "저장 중… 잠시 후 재시도", "保存中，请稍后重试", "保存中です。後で再試行");
            Add("save_busy_short", "Saving", "저장 중", "保存中", "保存中");
            Add("save_failed_short", "Not saved", "저장 실패", "保存失败", "保存失敗");
            Add("copy_failed_short", "Not copied", "복사 실패", "复制失败", "コピー失敗");
            Add("preview_tip_v2", "Click to open, drag to share, or right-click for text/copy", "누르면 열기, 끌면 첨부, 오른쪽 버튼으로 글자·그림 복사", "点击打开，拖动分享，右键复制文字或图片", "クリックで開く・ドラッグで共有・右クリックで文字や画像をコピー");
            Add("row_hk_ocr", "Text from screen", "화면 글자 복사 단축키", "屏幕文字快捷键", "画面の文字をコピー");
            Add("row_ocr_lang", "Text recognition language", "글자 인식 언어", "文字识别语言", "文字認識言語");
            Add("hk_unassigned", "Unassigned", "미지정", "未设置", "未設定");
            Add("hk_clear_hint", "New keys · Del / ⌫ to clear", "새 키 · Del / ⌫ 해제", "请按新键 · Del / ⌫ 清除", "キーを入力 · Del / ⌫ 解除");
            Add("ocr_lang_auto", "Windows default", "Windows 기본값", "Windows 默认", "Windows 既定");
            Add("ocr_lang_auto_named", "Windows default ({0})", "Windows 기본값 ({0})", "Windows 默认（{0}）", "Windows 既定（{0}）");
            Add("ocr_lang_install", "Add in Windows Settings…", "Windows 언어 설정 열기…", "打开 Windows 语言设置…", "Windows の言語設定を開く…");
            Add("ocr_lang_unsupported", "Unavailable", "지원 안 됨", "不支持", "利用不可");
            Add("ocr_lang_loading", "Checking…", "확인 중…", "检查中…", "確認中…");

            // ── 3탭 설정 · 버튼 선택 · .txt 저장 ──
            Add("tab_capture", "Capture · Window", "캡처 · 창", "截图 · 窗口", "キャプチャ・窓");
            Add("tab_buttons", "Buttons", "표시 버튼", "显示按钮", "表示ボタン");
            Add("tab_ocr", "Text (OCR)", "글자 (OCR)", "文字 (OCR)", "文字 (OCR)");
            Add("btn_target_main", "Main window", "일반 창", "主窗口", "通常ウィンドウ");
            Add("btn_target_mini", "Mini mode", "미니 모드", "迷你模式", "ミニモード");
            Add("btn_preview_label", "Button bar preview", "버튼 막대 미리보기", "按钮栏预览", "ボタンバーのプレビュー");
            Add("btn_capture_fixed", "Capture (required)", "영역 캡처 (필수)", "区域截图（必选）", "範囲キャプチャ（必須）");
            Add("btn_ocr", "Extract text (OCR)", "글자 추출 (OCR)", "提取文字 (OCR)", "文字を抽出 (OCR)");
            Add("btn_screen", "Full monitor", "모니터 전체", "整个显示器", "モニター全体");
            Add("btn_folder", "Save folder", "저장 폴더", "保存文件夹", "保存フォルダー");
            Add("btn_recopy", "Copy image again", "그림 다시 복사", "重新复制图片", "画像を再コピー");
            Add("ocr_need_capture", "Capture an image first", "먼저 캡처해 주세요", "请先截图", "先にキャプチャしてください");
            Add("ocr_copied_saved", "Copied + saved ({0})", "복사·저장 완료 ({0}자)", "已复制和保存（{0} 字）", "コピー・保存済み（{0} 字）");
            Add("ocr_copied_not_saved", ".txt save failed · Copied", ".txt 저장 실패 · 복사 완료", ".txt 保存失败 · 已复制", ".txt 保存失敗・コピー済み");
            Add("ocr_saved_not_copied", "Copy failed · .txt saved", "복사 실패 · .txt 저장 완료", "复制失败 · 已保存 .txt", "コピー失敗・.txt 保存済み");
            Add("ocr_txt_saved", ".txt saved · Clipboard kept", ".txt 저장 · 클립보드 유지", ".txt 已保存 · 保留剪贴板", ".txt 保存・コピー内容を維持");
            Add("ocr_txt_failed", ".txt failed · Clipboard kept", ".txt 실패 · 클립보드 유지", ".txt 保存失败 · 保留剪贴板", ".txt 保存失敗・コピーを維持");
            Add("row_ocr_txt_save", "Save extracted text as .txt", "추출한 글자 .txt 파일로 저장", "将提取的文字保存为 .txt", "抽出した文字を .txt で保存");
            Add("row_ocr_txt_loc", ".txt save location", ".txt 저장 위치", ".txt 保存位置", ".txt の保存先");
            Add("ocr_txt_loc_same", "Same", "캡처 폴더", "同截图", "同じ場所");
            Add("ocr_txt_loc_sub", "Text folder", "텍스트 폴더", "文字目录", "文字フォルダー");
            Add("ocr_txt_loc_custom", "Custom", "직접 지정", "自定义", "指定");
            Add("row_ocr_txt_dir", "Custom .txt folder", "지정 .txt 폴더", "自定义 .txt 文件夹", "指定 .txt フォルダー");
            Add("row_ocr_txt_mode", ".txt save mode", ".txt 저장 방식", ".txt 保存方式", ".txt の保存方法");
            Add("ocr_txt_mode_per", "New file", "건당 1파일", "每次新建", "毎回新規");
            Add("ocr_txt_mode_daily", "Daily log", "날짜 이어쓰기", "按日追加", "日別追記");
            Add("ocr_txt_subfolder", "Text", "텍스트", "文字", "テキスト");
            Add("pick_txt_folder", "Choose a folder to save OCR text files in.", "추출한 글자(.txt)를 저장할 폴더를 고르세요.", "请选择保存提取文字（.txt）的文件夹。", "抽出した文字（.txt）の保存先フォルダーを選んでください。");
            Add("tip_ocr_button", "Extract text from last capture", "방금 찍은 그림에서 글자 추출", "从最新截图提取文字", "直前の画像から文字を抽出");
            Add("row_hk_ocr_last", "Text from last capture", "마지막 그림 글자 단축키", "上次截图文字快捷键", "直前の画像から文字抽出");
        }
    }
}
