using System;
using ModTheDice.Config;

namespace ModMenu
{
    public sealed class ModMenuConfig : ModConfig
    {
        public event Action? OnVisualConfigChanged;

        [ConfigToggle(
            "主菜单显示“模组”入口按钮",
            Description = "在游戏主菜单“设置”与“退出”之间注入原版美术风格的“模组”按钮。",
            Order = 1)]
        public bool ShowMainMenuButton { get; set; } = true;

        [ConfigSlider(
            "界面缩放倍率",
            0.80f,
            1.20f,
            Description = "调整模组管理界面的整体显示比例（0.80 ~ 1.20），即时生效。",
            Order = 2)]
        public float UiScale { get; set; } = 1.00f;

        [ConfigSlider(
            "背景遮罩不透明度",
            0.30f,
            0.92f,
            Description = "调整打开模组菜单时背后暗色遮罩的透明度。",
            Order = 3)]
        public float BackdropOpacity { get; set; } = 0.74f;

        [ConfigToggle(
            "点击空白遮罩关闭菜单",
            Description = "开启后点击模组面板外侧的暗色区域即可快速关闭模组菜单。",
            Order = 4)]
        public bool CloseOnBackdropClick { get; set; } = true;

        public override void OnConfigChanged()
        {
            OnVisualConfigChanged?.Invoke();
        }
    }
}
