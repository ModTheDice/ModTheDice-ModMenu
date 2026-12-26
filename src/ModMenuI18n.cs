using System;
using System.Collections.Generic;
using UnityEngine.Localization.Settings;

namespace ModMenu
{
    public static class ModMenuI18n
    {
        private static string _lang = "zh-Hans";

        private static readonly Dictionary<string, Dictionary<string, string>> Dict =
            new Dictionary<string, Dictionary<string, string>>(StringComparer.OrdinalIgnoreCase)
            {
                ["zh-Hans"] = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
                {
                    ["mainmenu_button"] = "模组",
                    ["title"] = "模组工坊",
                    ["summary_modded"] = "{0}/{1} 已加载  ·  存档: 模组隔离",
                    ["summary_vanilla"] = "{0}/{1} 已加载  ·  存档: 原版",
                    ["btn_open_folder"] = "打开目录",
                    ["btn_install_github"] = "+ GitHub安装",
                    ["btn_open_mod_folder"] = "打开此模组目录",
                    ["btn_console"] = "控制台",
                    ["btn_validate"] = "体检",
                    ["btn_close"] = "关闭",
                    ["btn_reset"] = "恢复默认",
                    ["gh_title"] = "从 GitHub 下载并安装模组",
                    ["gh_url_placeholder"] = "输入 GitHub 仓库链接 / Release 链接 / owner/repo ...",
                    ["gh_btn_paste"] = "粘贴",
                    ["gh_btn_preview"] = "检查版本",
                    ["gh_btn_install"] = "下载并安装",
                    ["gh_btn_update"] = "检查更新",
                    ["gh_featured_title"] = "官方独立模组仓库（点击一键安装 / 更新）",
                    ["gh_badge_installed"] = "已安装",
                    ["gh_badge_not_installed"] = "未安装",
                    ["gh_status_idle"] = "支持格式：https://github.com/owner/repo、Release 链接、owner/repo 或 .zip 直链",
                    ["gh_status_checking"] = "正在查询 GitHub Release 信息...",
                    ["gh_preview_fmt"] = "已找到 {0}/{1}  ·  版本 {2}  ·  文件 {3} ({4})",
                    ["gh_restart_hint"] = "模组已下载/变更，重启游戏后自动生效。",
                    ["search_placeholder"] = "搜索模组名称 / ID / 作者...",
                    ["tab_all"] = "全部 ({0})",
                    ["tab_gameplay"] = "玩法 ({0})",
                    ["tab_qol"] = "功能 ({0})",
                    ["badge_gameplay"] = "玩法",
                    ["badge_qol"] = "功能",
                    ["badge_loaded"] = "已启用",
                    ["badge_disabled"] = "已禁用",
                    ["badge_failed"] = "加载失败",
                    ["badge_pending_enable"] = "待启用",
                    ["badge_pending_disable"] = "待禁用",
                    ["badge_has_config"] = "可配置",
                    ["restart_banner"] = "模组启用状态已变更，重启游戏后生效。",
                    ["author_fmt"] = "作者: {0}",
                    ["version_fmt"] = "版本 v{0}   ·   ID: {1}",
                    ["deps_fmt"] = "依赖: {0}",
                    ["conflicts_fmt"] = "冲突: {0}",
                    ["error_fmt"] = "加载错误: {0}",
                    ["toggle_enabled"] = "已启用",
                    ["toggle_disabled"] = "已禁用",
                    ["state_on"] = "开启",
                    ["state_off"] = "关闭",
                    ["config_section"] = "模组配置",
                    ["no_config"] = "该模组没有可配置项。",
                    ["no_mods_found"] = "未找到匹配的模组。",
                    ["no_mod_selected"] = "请在左侧选择一个模组查看详情与配置。",
                    ["footer_default"] = "[F8] 打开/关闭模组工坊   ·   [Esc] 关闭   ·   配置修改立即保存并生效",
                    ["toast_validate_ok"] = "模组体检通过：未发现错误或警告。",
                    ["toast_validate_warn"] = "模组体检完成：{0} 个错误，{1} 个警告（可在控制台执行 validate_mods 查看详情）。",
                    ["toast_reset_ok"] = "已将“{0}”的配置恢复为默认值。",
                    ["toast_folder_opened"] = "已打开目录：{0}"
                },
                ["en"] = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
                {
                    ["mainmenu_button"] = "Mods",
                    ["title"] = "Mod Menu",
                    ["summary_modded"] = "{0}/{1} Loaded  ·  Save: MODDED",
                    ["summary_vanilla"] = "{0}/{1} Loaded  ·  Save: VANILLA",
                    ["btn_open_folder"] = "Mods Folder",
                    ["btn_install_github"] = "+ GitHub",
                    ["btn_open_mod_folder"] = "Open Mod Folder",
                    ["btn_console"] = "Console",
                    ["btn_validate"] = "Validate",
                    ["btn_close"] = "Close",
                    ["btn_reset"] = "Reset Defaults",
                    ["gh_title"] = "Install Mod from GitHub",
                    ["gh_url_placeholder"] = "GitHub repo URL, release URL, owner/repo, or .zip URL...",
                    ["gh_btn_paste"] = "Paste",
                    ["gh_btn_preview"] = "Preview",
                    ["gh_btn_install"] = "Download & Install",
                    ["gh_btn_update"] = "Update",
                    ["gh_featured_title"] = "Official Standalone Mod Repos (One-Click Install / Update)",
                    ["gh_badge_installed"] = "Installed",
                    ["gh_badge_not_installed"] = "Available",
                    ["gh_status_idle"] = "Supports: https://github.com/owner/repo, release tag URL, owner/repo, or direct .zip URL",
                    ["gh_status_checking"] = "Fetching GitHub release metadata...",
                    ["gh_preview_fmt"] = "Found {0}/{1}  ·  Tag {2}  ·  Asset {3} ({4})",
                    ["gh_restart_hint"] = "Mods installed or toggled. Restart the game to apply.",
                    ["search_placeholder"] = "Search mod name / ID / author...",
                    ["tab_all"] = "All ({0})",
                    ["tab_gameplay"] = "Gameplay ({0})",
                    ["tab_qol"] = "QoL ({0})",
                    ["badge_gameplay"] = "Gameplay",
                    ["badge_qol"] = "QoL",
                    ["badge_loaded"] = "Enabled",
                    ["badge_disabled"] = "Disabled",
                    ["badge_failed"] = "Failed",
                    ["badge_pending_enable"] = "Restart+",
                    ["badge_pending_disable"] = "Restart-",
                    ["badge_has_config"] = "Config",
                    ["restart_banner"] = "Mod enable states changed. Restart the game to apply.",
                    ["author_fmt"] = "By {0}",
                    ["version_fmt"] = "v{0}   ·   ID: {1}",
                    ["deps_fmt"] = "Dependencies: {0}",
                    ["conflicts_fmt"] = "Conflicts: {0}",
                    ["error_fmt"] = "Load Error: {0}",
                    ["toggle_enabled"] = "Enabled",
                    ["toggle_disabled"] = "Disabled",
                    ["state_on"] = "ON",
                    ["state_off"] = "OFF",
                    ["config_section"] = "Configuration",
                    ["no_config"] = "This mod has no configurable options.",
                    ["no_mods_found"] = "No matching mods found.",
                    ["no_mod_selected"] = "Select a mod on the left to view details and settings.",
                    ["footer_default"] = "[F8] Toggle Mod Menu   ·   [Esc] Close   ·   Config changes apply immediately",
                    ["toast_validate_ok"] = "Mod validation passed with 0 errors and 0 warnings.",
                    ["toast_validate_warn"] = "Validation complete: {0} error(s), {1} warning(s) (run 'validate_mods' in Console for details).",
                    ["toast_reset_ok"] = "Reset '{0}' configuration to defaults.",
                    ["toast_folder_opened"] = "Opened folder: {0}"
                },
                ["ja"] = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
                {
                    ["mainmenu_button"] = "MOD",
                    ["title"] = "MODメニュー",
                    ["summary_modded"] = "{0}/{1} 読込済  ·  セーブ: MOD隔離",
                    ["summary_vanilla"] = "{0}/{1} 読込済  ·  セーブ: バニラ",
                    ["btn_open_folder"] = "フォルダを開く",
                    ["btn_install_github"] = "+ GitHub導入",
                    ["btn_open_mod_folder"] = "このMODのフォルダ",
                    ["btn_console"] = "コンソール",
                    ["btn_validate"] = "診断",
                    ["btn_close"] = "閉じる",
                    ["btn_reset"] = "初期設定に戻す",
                    ["gh_title"] = "GitHub から MOD をダウンロード",
                    ["gh_url_placeholder"] = "GitHub URL / Release URL / owner/repo ...",
                    ["gh_btn_paste"] = "貼付",
                    ["gh_btn_preview"] = "確認",
                    ["gh_btn_install"] = "ダウンロード＆導入",
                    ["gh_btn_update"] = "更新",
                    ["gh_featured_title"] = "公式独立 MOD リポジトリ（ワンクリック導入・更新）",
                    ["gh_badge_installed"] = "導入済",
                    ["gh_badge_not_installed"] = "未導入",
                    ["gh_status_idle"] = "対応形式: https://github.com/owner/repo、Release URL、owner/repo、.zip 直リンク",
                    ["gh_status_checking"] = "GitHub Release 情報を取得中...",
                    ["gh_preview_fmt"] = "{0}/{1}  ·  タグ {2}  ·  {3} ({4})",
                    ["gh_restart_hint"] = "MOD が追加または変更されました。再起動後に反映されます。",
                    ["search_placeholder"] = "MOD名 / ID / 作者を検索...",
                    ["tab_all"] = "すべて ({0})",
                    ["tab_gameplay"] = "ゲームプレイ ({0})",
                    ["tab_qol"] = "便利機能 ({0})",
                    ["badge_gameplay"] = "プレイ",
                    ["badge_qol"] = "QoL",
                    ["badge_loaded"] = "有効",
                    ["badge_disabled"] = "無効",
                    ["badge_failed"] = "失敗",
                    ["badge_pending_enable"] = "要再起動+",
                    ["badge_pending_disable"] = "要再起動-",
                    ["badge_has_config"] = "設定可",
                    ["restart_banner"] = "MODの有効状態が変更されました。ゲームを再起動すると反映されます。",
                    ["author_fmt"] = "作者: {0}",
                    ["version_fmt"] = "v{0}   ·   ID: {1}",
                    ["deps_fmt"] = "依存: {0}",
                    ["conflicts_fmt"] = "競合: {0}",
                    ["error_fmt"] = "読込エラー: {0}",
                    ["toggle_enabled"] = "有効",
                    ["toggle_disabled"] = "無効",
                    ["state_on"] = "オン",
                    ["state_off"] = "オフ",
                    ["config_section"] = "MOD設定",
                    ["no_config"] = "このMODには設定項目がありません。",
                    ["no_mods_found"] = "一致するMODが見つかりません。",
                    ["no_mod_selected"] = "左のリストからMODを選択してください。",
                    ["footer_default"] = "[F8] MODメニュー切替   ·   [Esc] 閉じる   ·   設定変更は即時保存・反映されます",
                    ["toast_validate_ok"] = "MOD診断完了：エラー・警告はありません。",
                    ["toast_validate_warn"] = "MOD診断完了：エラー {0} 件、警告 {1} 件（詳細はコンソールで validate_mods を実行）。",
                    ["toast_reset_ok"] = "「{0}」の設定を初期値にリセットしました。",
                    ["toast_folder_opened"] = "フォルダを開きました：{0}"
                }
            };

        public static void RefreshFromGameLocale()
        {
            try
            {
                var locale = LocalizationSettings.SelectedLocale;
                var code = locale != null ? locale.Identifier.Code : "";
                if (code.StartsWith("zh", StringComparison.OrdinalIgnoreCase)) _lang = "zh-Hans";
                else if (code.StartsWith("ja", StringComparison.OrdinalIgnoreCase)) _lang = "ja";
                else if (!string.IsNullOrEmpty(code)) _lang = "en";
            }
            catch
            {
                // Fallback to current language
            }
        }

        public static string T(string key)
        {
            if (Dict.TryGetValue(_lang, out var table) && table.TryGetValue(key, out var val))
                return val;
            if (Dict["en"].TryGetValue(key, out var fallback))
                return fallback;
            return key;
        }

        public static string T(string key, params object[] args)
        {
            var fmt = T(key);
            try { return string.Format(fmt, args); }
            catch { return fmt; }
        }
    }
}
