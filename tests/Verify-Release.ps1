# Run after build.ps1. The checks read release files into memory to avoid locking them.
$ErrorActionPreference = 'Stop'
$dist = Join-Path (Split-Path -Parent $PSScriptRoot) 'dist'
$appPath = Join-Path $dist '찰칵.exe'
$setupPath = Join-Path $dist '찰칵 설치.exe'
$app = [Reflection.Assembly]::Load([IO.File]::ReadAllBytes($appPath))
$setup = [Reflection.Assembly]::Load([IO.File]::ReadAllBytes($setupPath))

if ($app.GetName().Version -ne $setup.GetName().Version) { throw 'App and installer versions differ.' }
$payload = $setup.GetManifestResourceStream('app.exe')
if ($null -eq $payload) { throw 'Installer contains no app.exe resource.' }
try {
    $inside = (Get-FileHash -InputStream $payload -Algorithm SHA256).Hash
    if ($inside -ne (Get-FileHash -LiteralPath $appPath -Algorithm SHA256).Hash) {
        throw 'Embedded app differs from the standalone release.'
    }
} finally { $payload.Dispose() }

$setupType = $setup.GetType('ChalkakSetup.Installer', $true)
$registeredName = $setupType.GetField('DisplayName').GetRawConstantValue()
if ($registeredName -notmatch 'Chalkak' -or $registeredName -notmatch '찰칵') {
    throw "Registered name must remain searchable in both languages: $registeredName"
}

function Get-FormatSignature([string]$value) {
    # Consume escaped braces so literal "{{0}}" is not counted as argument zero.
    $fields = [regex]::Matches($value, '\{\{|\}\}|\{(\d+)(?:\s*,\s*-?\d+)?(?:\s*:[^{}]*)?\s*\}')
    $indices = foreach ($field in $fields) {
        if ($field.Groups[1].Success) { [int]$field.Groups[1].Value }
    }
    return (($indices | Sort-Object) -join ',')
}

$formatSamples = [object[]]@('a', 'b', 'c', 'd', 'e', 'f')
$allowed = 'mscorlib', 'System', 'System.Core', 'System.Drawing', 'System.Windows.Forms'
$requiredKeys = @(
    'app', 'capture', 'copied_short', 'saved_short', 'failed_short', 'press_capture', 'hint_drag',
    'tip_with_key', 'this_monitor', 'settings', 'expand', 'shrink', 'hide_to_tray', 'open_folder',
    'preview_tip', 'capture_failed', 'saved', 'save_failed', 'copied_saved', 'copied_not_saved',
    'saved_not_copied', 'menu_full', 'mini_shape', 'shape_v', 'shape_h', 'hide_mode', 'hide_none',
    'hide_drawer', 'hide_tray', 'always_top', 'menu_settings', 'quit', 'tray_hint', 'settings_title',
    'settings_save_failed', 'row_hk_area', 'row_hk_full', 'row_folder', 'row_format', 'row_copy',
    'shape_v_short', 'shape_h_short', 'hide_none_short', 'hide_drawer_short', 'hide_tray_short',
    'row_autostart', 'autostart_failed', 'row_lang', 'lang_system', 'press_new_key', 'need_modifier',
    'key_in_use', 'pick_folder', 'overlay_hint', 'setup_title', 'setup_body', 'setup_desktop',
    'setup_autostart', 'setup_install', 'setup_done', 'setup_run', 'setup_failed', 'uninstall_title',
    'uninstall_confirm', 'uninstall_done', 'shortcut_desc', 'hotkey_conflict', 'open_folder_failed',
    'close_tray_hint', 'hotkey_failed', 'top_locked_drawer', 'crash_msg', 'setup_missing',
    'setup_occupied', 'setup_link_failed', 'setup_close_app', 'setup_busy',
    'menu_ocr_screen', 'menu_ocr_image', 'menu_ocr_last', 'menu_ocr_lang', 'menu_recopy', 'menu_recent',
    'overlay_hint_ocr', 'overlay_hint_text_mode', 'overlay_hint_nudge', 'overlay_text_badge',
    'ocr_reading', 'ocr_reading_short', 'ocr_copied', 'ocr_no_text', 'ocr_no_text_short',
    'ocr_copy_failed', 'ocr_no_lang', 'ocr_unavailable', 'ocr_failed', 'ocr_busy', 'image_missing',
    'image_recopied', 'save_busy', 'save_failed_short', 'copy_failed_short', 'preview_tip_v2',
    'row_hk_ocr', 'row_ocr_lang', 'hk_unassigned', 'hk_clear_hint', 'ocr_lang_auto',
    'ocr_lang_auto_named', 'ocr_lang_install', 'ocr_lang_unsupported', 'ocr_lang_loading',
    'tab_capture', 'tab_buttons', 'tab_ocr', 'btn_target_main', 'btn_target_mini', 'btn_preview_label',
    'btn_capture_fixed', 'btn_ocr', 'btn_screen', 'btn_folder', 'btn_recopy',
    'ocr_need_capture', 'ocr_copied_saved', 'ocr_copied_not_saved', 'ocr_saved_not_copied',
    'row_ocr_txt_save', 'row_ocr_txt_loc', 'ocr_txt_loc_same', 'ocr_txt_loc_sub', 'ocr_txt_loc_custom',
    'row_ocr_txt_dir', 'row_ocr_txt_mode', 'ocr_txt_mode_per', 'ocr_txt_mode_daily', 'ocr_txt_subfolder',
    'pick_txt_folder', 'tip_ocr_button', 'row_hk_ocr_last'
)
foreach ($assembly in $app, $setup) {
    foreach ($ref in $assembly.GetReferencedAssemblies()) {
        if ($allowed -notcontains $ref.Name) { throw "Unexpected dependency in $($assembly.GetName().Name): $ref" }
    }
    $lang = $assembly.GetType('Chalkak.L', $true)
    $codes = $lang.GetField('Codes').GetValue($null)
    if (($codes -join ',') -cne 'en,ko,zh,ja') { throw 'Unexpected translation language order.' }
    $keys = @($lang.GetProperty('Keys').GetValue($null, $null))
    foreach ($key in $requiredKeys) {
        if ($keys -cnotcontains $key) { throw "Missing translation key: $key ($($assembly.GetName().Name))" }
    }
    $getRow = $lang.GetMethod('Row')
    foreach ($key in $keys) {
        $row = $getRow.Invoke($null, @($key))
        if ($row.Length -ne $codes.Length) { throw "Wrong number of translations for $key" }
        $expected = Get-FormatSignature $row[0]
        for ($i = 0; $i -lt $row.Length; $i++) {
            if ([string]::IsNullOrWhiteSpace($row[$i])) { throw "Missing $($codes[$i]) translation for $key" }
            try { [void][string]::Format($row[$i], $formatSamples) }
            catch [FormatException] { throw "Invalid format for $key ($($codes[$i])): $($_.Exception.Message)" }
            if ((Get-FormatSignature $row[$i]) -cne $expected) { throw "Placeholder mismatch for $key ($($codes[$i]))" }
        }
    }
    $folders = $assembly.GetType('Chalkak.CaptureFolder', $true)
    $validate = $folders.GetMethod('IsAbsolute')
    foreach ($path in @('C:\', 'C:\pictures\새 폴더', '\\server\share\shots', 'D:/screenshots')) {
        if (!$validate.Invoke($null, @($path))) { throw "Valid folder rejected: $path" }
    }
    foreach ($path in @('folder', 'C:relative', '\rooted', '\\server', '\\.\pipe\sample',
            'C:\capture\NUL.png', 'C:\shots\name.', 'C:\one|two', 'C:\shots\file:stream')) {
        if ($validate.Invoke($null, @($path))) { throw "Invalid folder accepted: $path" }
    }
}
$store = $app.GetType('Chalkak.OcrTextStore', $true)
$flags = [Reflection.BindingFlags]'Public, Static, ExactBinding'
$resolveFolder = $store.GetMethod('ResolveFolder', $flags, $null, [type[]]@([string], [int], [string], [string]), $null)
if ($null -eq $resolveFolder -or $resolveFolder.ReturnType -ne [string]) {
    throw 'Expected OcrTextStore.ResolveFolder(string, int, string, string) to be public static and return string.'
}
$save = $store.GetMethod('Save', $flags, $null, [type[]]@([string], [string], [bool], [DateTime]), $null)
if ($null -eq $save -or $save.ReturnType -ne [string]) {
    throw 'Expected OcrTextStore.Save(string, string, bool, DateTime) to be public static and return string.'
}
$ocr = $app.GetType('Chalkak.OcrService', $true).GetMethod('SelfTest').Invoke($null, $null)
if ($ocr -isnot [string] -or $ocr -cnotmatch '^PASS\b') { throw "OCR self-test failed: $ocr" }
$appKiB = (Get-Item -LiteralPath $appPath).Length / 1KB
$setupKiB = (Get-Item -LiteralPath $setupPath).Length / 1KB
Write-Output ('PASS {0} | app {1:N1} KiB | setup {2:N1} KiB | {3} translation keys | OCR: {4}' -f
    $app.GetName().Version, $appKiB, $setupKiB, $keys.Count, $ocr)

