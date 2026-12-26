using System;
using System.Reflection;
using HarmonyLib;
using ModTheDice.Hooks;
using ModTheDice.Modding;
using TMPro;
using UI.Buttons;
using UnityEngine;
using UnityEngine.Localization;
using UnityEngine.Localization.Components;
using UnityEngine.Localization.Settings;
using UnityEngine.UI;

namespace ModMenu
{
    /// <summary>
    /// Clones DICEOMANCER's native MainMenuButton ("设置" / Settings) to inject a seamless
    /// "模组 / Mods" button into the Main Menu, preserving the exact hand-drawn font, hover deco,
    /// color tint, and gamepad/keyboard navigation.
    /// </summary>
    public static class MainMenuButtonInjector
    {
        private const string InjectedButtonName = "ModTheDice_ModsButton";

        private static readonly FieldInfo? SettingButtonField = AccessTools.Field(typeof(MainMenu), "settingButton");
        private static readonly FieldInfo? QuitButtonField = AccessTools.Field(typeof(MainMenu), "quitButton");
        private static readonly FieldInfo? MainMenuContainerField = AccessTools.Field(typeof(MainMenu), "mainMenu");
        private static readonly MethodInfo? RefreshButtonsMethod = AccessTools.Method(typeof(MainMenu), "GetAndInitializeMenuButtons");

        private static ModContext? _ctx;
        private static ModMenuConfig? _config;
        private static GameObject? _injectedButtonObj;
        private static TextMeshProUGUI? _injectedLabel;
        private static MainMenu? _lastMainMenu;

        public static void Install(ModContext ctx, ModMenuConfig config)
        {
            _ctx = ctx;
            _config = config;
            _config.OnVisualConfigChanged += RefreshVisibility;

            DiceEvents.OnMainMenuInitialized += OnMainMenuInitialized;

            try
            {
                LocalizationSettings.SelectedLocaleChanged += OnLocaleChanged;
            }
            catch { }

            // In case MainMenu already exists when initialized
            var existing = UnityEngine.Object.FindObjectOfType<MainMenu>();
            if (existing != null)
            {
                TryInjectInto(existing);
            }
        }

        private static void OnMainMenuInitialized(MainMenu menu)
        {
            TryInjectInto(menu);
        }

        private static void OnLocaleChanged(Locale _)
        {
            ModMenuI18n.RefreshFromGameLocale();
            if (_injectedLabel != null)
            {
                _injectedLabel.text = ModMenuI18n.T("mainmenu_button");
            }
        }

        public static void RefreshVisibility()
        {
            if (_injectedButtonObj == null || _config == null) return;
            bool shouldShow = _config.ShowMainMenuButton;
            if (_injectedButtonObj.activeSelf != shouldShow)
            {
                _injectedButtonObj.SetActive(shouldShow);
                if (_lastMainMenu != null)
                {
                    try { RefreshButtonsMethod?.Invoke(_lastMainMenu, null); } catch { }
                }
            }
        }

        private static void TryInjectInto(MainMenu menu)
        {
            if (menu == null) return;
            _lastMainMenu = menu;

            try
            {
                var settingBtn = SettingButtonField?.GetValue(menu) as MainMenuButton;
                var quitBtn = QuitButtonField?.GetValue(menu) as MainMenuButton;
                if (settingBtn == null)
                {
                    _ctx?.Log.Warn("MainMenu.settingButton not found; skipping Main Menu Mods button injection.");
                    return;
                }

                // Capture exact native game TMP_FontAsset from MainMenu's own button!
                var settingTmp = settingBtn.GetComponentInChildren<TextMeshProUGUI>(true);
                ParchmentTheme.CaptureFontFrom(settingTmp);

                var parent = settingBtn.transform.parent;
                if (parent == null) return;

                // Avoid duplicate injection
                var existing = parent.Find(InjectedButtonName);
                if (existing != null)
                {
                    _injectedButtonObj = existing.gameObject;
                    _injectedLabel = existing.GetComponentInChildren<TextMeshProUGUI>(true);
                    RefreshVisibility();
                    return;
                }

                var cloneGo = UnityEngine.Object.Instantiate(settingBtn.gameObject, parent);
                cloneGo.name = InjectedButtonName;

                // Place right between Setting and Quit
                int targetSiblingIndex = settingBtn.transform.GetSiblingIndex() + 1;
                cloneGo.transform.SetSiblingIndex(targetSiblingIndex);

                // Strip any localization components on the clone so it won't revert text back to "设置"
                foreach (var comp in cloneGo.GetComponentsInChildren<Component>(true))
                {
                    if (comp == null) continue;
                    var typeName = comp.GetType().Name;
                    if (typeName.IndexOf("Localize", StringComparison.OrdinalIgnoreCase) >= 0)
                    {
                        UnityEngine.Object.DestroyImmediate(comp);
                    }
                }

                ModMenuI18n.RefreshFromGameLocale();
                var cloneTmp = cloneGo.GetComponentInChildren<TextMeshProUGUI>(true);
                if (cloneTmp != null)
                {
                    cloneTmp.text = ModMenuI18n.T("mainmenu_button");
                    _injectedLabel = cloneTmp;
                    var keeper = cloneGo.AddComponent<ModsButtonLabelKeeper>();
                    keeper.Target = cloneTmp;
                }

                var cloneBtn = cloneGo.GetComponent<MainMenuButton>();
                if (cloneBtn != null)
                {
                    // Replace persistent serialized UnityEvent listeners so clicking doesn't open Settings
                    cloneBtn.onClick = new Button.ButtonClickedEvent();
                    cloneBtn.onClick.AddListener(() =>
                    {
                        ModMenuEntry.UI?.Open();
                    });
                    cloneBtn.interactable = true;
                }

                // Handle manual positioning if parent does NOT use a Unity LayoutGroup
                var layoutGroup = parent.GetComponent<LayoutGroup>();
                if (layoutGroup != null)
                {
                    if (parent is RectTransform prt)
                    {
                        LayoutRebuilder.ForceRebuildLayoutImmediate(prt);
                    }
                }
                else if (quitBtn != null)
                {
                    var settingRt = settingBtn.GetComponent<RectTransform>();
                    var quitRt = quitBtn.GetComponent<RectTransform>();
                    var cloneRt = cloneGo.GetComponent<RectTransform>();
                    if (settingRt != null && quitRt != null && cloneRt != null)
                    {
                        float dy = quitRt.anchoredPosition.y - settingRt.anchoredPosition.y;
                        if (Mathf.Abs(dy) < 5f) dy = -68f;

                        cloneRt.anchoredPosition = quitRt.anchoredPosition;
                        quitRt.anchoredPosition = new Vector2(quitRt.anchoredPosition.x, quitRt.anchoredPosition.y + dy);

                        // Nudge button group slightly upward if needed so Quit stays well above bottom edge
                        if (parent is RectTransform parentRt)
                        {
                            parentRt.anchoredPosition += new Vector2(0f, Mathf.Abs(dy) * 0.45f);
                        }
                    }
                }

                _injectedButtonObj = cloneGo;
                cloneGo.SetActive(_config?.ShowMainMenuButton ?? true);

                // Re-register with MainMenu so hover highlight & gamepad/keyboard nav work natively
                RefreshButtonsMethod?.Invoke(menu, null);

                _ctx?.Log.Info($"Injected native MainMenu '{ModMenuI18n.T("mainmenu_button")}' button (layoutGroup={(layoutGroup != null ? layoutGroup.GetType().Name : "manual")}).");
            }
            catch (Exception ex)
            {
                _ctx?.Log.Error(ex, "Failed to inject native MainMenu Mods button");
            }
        }
    }

    internal sealed class ModsButtonLabelKeeper : MonoBehaviour
    {
        public TextMeshProUGUI? Target;

        private void LateUpdate()
        {
            if (Target == null) return;
            var expected = ModMenuI18n.T("mainmenu_button");
            if (Target.text != expected)
            {
                Target.text = expected;
            }
        }
    }
}
