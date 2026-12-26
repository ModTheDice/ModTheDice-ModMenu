using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Reflection;
using ModTheDice;
using ModTheDice.Config;
using ModTheDice.Diagnostics;
using ModTheDice.Modding;
using ModTheDice.Patches;
using ModTheDice.UI;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.Localization;
using UnityEngine.Localization.Settings;
using UnityEngine.UI;

namespace ModMenu
{
    /// <summary>
    /// Full-featured DICEOMANCER-styled Mod Manager & Config UI.
    /// Combines Minecraft Mod Menu's searchable two-pane browser + restart banner
    /// with The Binding of Isaac Mod Config Menu's clean inline controls + bottom description bar.
    /// </summary>
    public sealed class ModMenuUI : MonoBehaviour
    {
        private enum FilterTab { All, Gameplay, QoL }

        private ModContext _ctx = null!;
        private ModMenuConfig _config = null!;

        private Canvas? _canvas;
        private GameObject? _rootObj;
        private Image? _scrimImage;
        private RectTransform? _modalRoot;

        // Header refs
        private TextMeshProUGUI? _titleText;
        private TextMeshProUGUI? _summaryText;
        private GameObject? _restartBanner;
        private TextMeshProUGUI? _restartBannerText;

        // Left pane refs
        private TMP_InputField? _searchInput;
        private TextMeshProUGUI? _tabAllLabel;
        private TextMeshProUGUI? _tabGameplayLabel;
        private TextMeshProUGUI? _tabQolLabel;
        private Image? _tabAllBg;
        private Image? _tabGameplayBg;
        private Image? _tabQolBg;
        private RectTransform? _modListContent;

        // Right pane refs
        private RectTransform? _detailHeaderContainer;
        private RectTransform? _configSectionContainer;
        private RectTransform? _configListContent;
        private TextMeshProUGUI? _configHeaderTitle;
        private Button? _resetDefaultsButton;

        // Footer ref
        private TextMeshProUGUI? _footerText;
        private string? _toastMessage;
        private float _toastExpireTime;
        private GitHubInstallPanel? _githubPanel;

        private bool _isOpen;
        private FilterTab _filterTab = FilterTab.All;
        private string _searchQuery = "";
        private string? _selectedModId;

        private readonly Dictionary<string, Sprite?> _modIconCache = new Dictionary<string, Sprite?>(StringComparer.OrdinalIgnoreCase);

        public bool IsOpen => _isOpen;

        public void Initialize(ModContext ctx, ModMenuConfig config)
        {
            _ctx = ctx;
            _config = config;
            _config.OnVisualConfigChanged += ApplyVisualSettings;

            ModMenuI18n.RefreshFromGameLocale();
            try
            {
                LocalizationSettings.SelectedLocaleChanged += OnLocaleChanged;
            }
            catch { }
        }

        private void OnDestroy()
        {
            try
            {
                LocalizationSettings.SelectedLocaleChanged -= OnLocaleChanged;
            }
            catch { }

            if (_config != null)
            {
                _config.OnVisualConfigChanged -= ApplyVisualSettings;
            }
        }

        private void OnLocaleChanged(Locale _)
        {
            ModMenuI18n.RefreshFromGameLocale();
            if (_rootObj != null)
            {
                RebuildEntireUi();
            }
        }

        private void Update()
        {
            if (_toastMessage != null && Time.unscaledTime >= _toastExpireTime)
            {
                _toastMessage = null;
                ResetFooterText();
            }

            bool typingInInput = IsTypingInAnyInputField();

            if (!typingInInput && Input.GetKeyDown(ModTheDicePlugin.LoaderConfig.ModsMenuHotkey.Value))
            {
                Toggle();
                return;
            }

            if (_isOpen && Input.GetKeyDown(KeyCode.Escape))
            {
                if (_githubPanel != null && _githubPanel.IsOpen)
                {
                    _githubPanel.Close();
                }
                else if (typingInInput && EventSystem.current != null)
                {
                    EventSystem.current.SetSelectedGameObject(null);
                }
                else
                {
                    Close();
                }
            }
        }

        private static bool IsTypingInAnyInputField()
        {
            var es = EventSystem.current;
            if (es == null || es.currentSelectedGameObject == null) return false;
            var tmpInput = es.currentSelectedGameObject.GetComponent<TMP_InputField>();
            if (tmpInput != null && tmpInput.isFocused) return true;
            var legacyInput = es.currentSelectedGameObject.GetComponent<InputField>();
            return legacyInput != null && legacyInput.isFocused;
        }

        public void Open(string? selectModId = null)
        {
            ModMenuI18n.RefreshFromGameLocale();
            ParchmentTheme.EnsureInitialized();

            if (_rootObj == null)
            {
                BuildCanvas();
            }

            if (!string.IsNullOrWhiteSpace(selectModId))
            {
                var found = ModManager.GetMod(selectModId!);
                if (found != null) _selectedModId = found.Id;
            }

            _isOpen = true;
            _rootObj!.SetActive(true);
            ApplyVisualSettings();
            RefreshAll();
        }

        public void OpenGitHubInstaller(string? prefillUrl = null)
        {
            if (!_isOpen) Open();
            _githubPanel?.Open(prefillUrl);
        }

        public void Close()
        {
            _isOpen = false;
            _githubPanel?.Close();
            if (_rootObj != null)
            {
                _rootObj.SetActive(false);
            }
        }

        public void Toggle()
        {
            if (_isOpen) Close();
            else Open();
        }

        public void SelectMod(string modId)
        {
            var mod = ModManager.GetMod(modId);
            if (mod == null) return;
            _selectedModId = mod.Id;
            if (!_isOpen) Open(mod.Id);
            else RefreshAll();
        }

        private void RebuildEntireUi()
        {
            bool wasOpen = _isOpen;
            if (_canvas != null)
            {
                Destroy(_canvas.gameObject);
                _canvas = null;
                _rootObj = null;
            }
            if (wasOpen)
            {
                Open(_selectedModId);
            }
        }

        private void ApplyVisualSettings()
        {
            if (_scrimImage != null)
            {
                var c = ParchmentTheme.ScrimColor;
                c.a = Mathf.Clamp(_config.BackdropOpacity, 0.25f, 0.95f);
                _scrimImage.color = c;
            }

            if (_modalRoot != null)
            {
                float s = Mathf.Clamp(_config.UiScale, 0.80f, 1.20f);
                _modalRoot.localScale = new Vector3(s, s, 1f);
            }
        }

        private void BuildCanvas()
        {
            ParchmentTheme.EnsureInitialized();

            var canvasGo = new GameObject("ModTheDice_ModMenuCanvas", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            DontDestroyOnLoad(canvasGo);

            _canvas = canvasGo.GetComponent<Canvas>();
            _canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            _canvas.sortingOrder = 520;

            var scaler = canvasGo.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = 0.5f;

            _rootObj = UiBuilder.CreateRect("Root", canvasGo.transform).gameObject;
            UiBuilder.Stretch(_rootObj.GetComponent<RectTransform>());

            // Full-screen scrim
            _scrimImage = UiBuilder.CreateImage("Scrim", _rootObj.transform, null, ParchmentTheme.ScrimColor, Image.Type.Simple);
            UiBuilder.Stretch(_scrimImage.rectTransform);
            var scrimBtn = _scrimImage.gameObject.AddComponent<Button>();
            scrimBtn.transition = Selectable.Transition.None;
            scrimBtn.onClick.AddListener(() =>
            {
                if (_config.CloseOnBackdropClick) Close();
            });

            // Main Storybook Parchment Modal Frame (1480 x 890)
            var modalImg = UiBuilder.CreateImage("ParchmentModal", _rootObj.transform, ParchmentTheme.PanelSprite, Color.white, Image.Type.Sliced);
            _modalRoot = modalImg.rectTransform;
            _modalRoot.anchorMin = new Vector2(0.5f, 0.5f);
            _modalRoot.anchorMax = new Vector2(0.5f, 0.5f);
            _modalRoot.pivot = new Vector2(0.5f, 0.5f);
            _modalRoot.sizeDelta = new Vector2(1480f, 890f);
            _modalRoot.anchoredPosition = Vector2.zero;

            var modalVlg = modalImg.gameObject.AddComponent<VerticalLayoutGroup>();
            modalVlg.padding = new RectOffset(6, 6, 4, 8);
            modalVlg.spacing = 0f;
            modalVlg.childControlWidth = true;
            modalVlg.childControlHeight = true;
            modalVlg.childForceExpandWidth = true;
            modalVlg.childForceExpandHeight = false;

            BuildHeader(modalImg.transform);
            BuildRestartBanner(modalImg.transform);
            BuildBody(modalImg.transform);
            BuildFooter(modalImg.transform);

            _githubPanel = canvasGo.AddComponent<GitHubInstallPanel>();
            _githubPanel.Build(_rootObj.transform, RefreshHeaderAndBanner);

            _rootObj.SetActive(false);
        }

        private void BuildHeader(Transform parent)
        {
            var headerImg = UiBuilder.CreateImage("HeaderBar", parent, ParchmentTheme.HeaderSprite, Color.white, Image.Type.Sliced);
            var le = headerImg.gameObject.AddComponent<LayoutElement>();
            le.minHeight = 76f;
            le.preferredHeight = 76f;
            le.flexibleHeight = 0f;

            var hlg = headerImg.gameObject.AddComponent<HorizontalLayoutGroup>();
            hlg.padding = new RectOffset(22, 18, 12, 14);
            hlg.spacing = 14f;
            hlg.childAlignment = TextAnchor.MiddleLeft;
            hlg.childControlWidth = true;
            hlg.childControlHeight = true;
            hlg.childForceExpandWidth = false;
            hlg.childForceExpandHeight = false;

            // Hex die icon
            var icon = UiBuilder.CreateImage("HexDiceEmblem", headerImg.transform, ParchmentTheme.HexDiceSprite, Color.white, Image.Type.Simple);
            var iconLe = icon.gameObject.AddComponent<LayoutElement>();
            iconLe.minWidth = 44f;
            iconLe.preferredWidth = 44f;
            iconLe.minHeight = 44f;
            iconLe.preferredHeight = 44f;
            iconLe.flexibleHeight = 0f;

            // Title
            _titleText = UiBuilder.CreateText("Title", headerImg.transform, ModMenuI18n.T("title"), 31f, ParchmentTheme.CreamTitle, TextAlignmentOptions.MidlineLeft, FontStyles.Bold, false);
            var titleLe = _titleText.gameObject.AddComponent<LayoutElement>();
            titleLe.minWidth = 148f;
            titleLe.preferredWidth = 158f;
            titleLe.minHeight = 44f;
            titleLe.preferredHeight = 44f;
            titleLe.flexibleHeight = 0f;

            // Summary badge
            var summaryPill = UiBuilder.CreateImage("SummaryPill", headerImg.transform, ParchmentTheme.PillSprite, ParchmentTheme.Hex("#43332B"), Image.Type.Sliced);
            var sumHlg = summaryPill.gameObject.AddComponent<HorizontalLayoutGroup>();
            sumHlg.padding = new RectOffset(18, 18, 4, 4);
            sumHlg.childAlignment = TextAnchor.MiddleCenter;
            sumHlg.childControlWidth = true;
            sumHlg.childControlHeight = true;
            sumHlg.childForceExpandWidth = true;
            sumHlg.childForceExpandHeight = false;
            var sumLe = summaryPill.gameObject.AddComponent<LayoutElement>();
            sumLe.minWidth = 286f;
            sumLe.preferredWidth = 310f;
            sumLe.minHeight = 36f;
            sumLe.preferredHeight = 36f;
            sumLe.flexibleHeight = 0f;
            _summaryText = UiBuilder.CreateText("SummaryText", summaryPill.transform, "", 16f, ParchmentTheme.Hex("#E7D8B7"), TextAlignmentOptions.Center, FontStyles.Normal, false);

            // Flexible spacer
            var spacer = UiBuilder.CreateRect("Spacer", headerImg.transform);
            var spacerLe = spacer.gameObject.AddComponent<LayoutElement>();
            spacerLe.flexibleWidth = 1f;
            spacerLe.flexibleHeight = 0f;

            // Utility buttons on right
            UiBuilder.CreateButton(
                "BtnInstallGitHub", headerImg.transform, ModMenuI18n.T("btn_install_github"),
                ParchmentTheme.SageNormal, ParchmentTheme.SageHover, ParchmentTheme.SagePressed,
                ParchmentTheme.CreamTitle, 17f, () => OpenGitHubInstaller(), minWidth: 132f, height: 42f);

            UiBuilder.CreateButton(
                "BtnOpenFolder", headerImg.transform, ModMenuI18n.T("btn_open_folder"),
                ParchmentTheme.NeutralBtnNormal, ParchmentTheme.NeutralBtnHover, ParchmentTheme.NeutralBtnPressed,
                ParchmentTheme.InkDark, 17f, () => OpenFolder(ModManager.ModsDirectory), minWidth: 110f, height: 42f);

            UiBuilder.CreateButton(
                "BtnValidate", headerImg.transform, ModMenuI18n.T("btn_validate"),
                ParchmentTheme.NeutralBtnNormal, ParchmentTheme.NeutralBtnHover, ParchmentTheme.NeutralBtnPressed,
                ParchmentTheme.InkDark, 17f, RunValidation, minWidth: 94f, height: 42f);

            UiBuilder.CreateButton(
                "BtnConsole", headerImg.transform, ModMenuI18n.T("btn_console"),
                ParchmentTheme.AmberNormal, ParchmentTheme.AmberHover, ParchmentTheme.AmberPressed,
                ParchmentTheme.CreamTitle, 17f, OpenConsoleFromMenu, minWidth: 102f, height: 42f);

            UiBuilder.CreateButton(
                "BtnClose", headerImg.transform, ModMenuI18n.T("btn_close"),
                ParchmentTheme.CrimsonNormal, ParchmentTheme.CrimsonHover, ParchmentTheme.CrimsonPressed,
                ParchmentTheme.CreamTitle, 17f, Close, minWidth: 92f, height: 42f);
        }

        private void BuildRestartBanner(Transform parent)
        {
            var wrap = UiBuilder.CreateRect("RestartBannerWrap", parent);
            var wrapLe = wrap.gameObject.AddComponent<LayoutElement>();
            wrapLe.minHeight = 46f;
            wrapLe.preferredHeight = 46f;
            wrapLe.flexibleHeight = 0f;

            var wrapHlg = wrap.gameObject.AddComponent<HorizontalLayoutGroup>();
            wrapHlg.padding = new RectOffset(18, 18, 8, 0);
            wrapHlg.childControlWidth = true;
            wrapHlg.childControlHeight = true;
            wrapHlg.childForceExpandWidth = true;
            wrapHlg.childForceExpandHeight = true;

            var bannerImg = UiBuilder.CreateImage("RestartBanner", wrap, ParchmentTheme.BannerSprite, Color.white, Image.Type.Sliced);
            _restartBannerText = UiBuilder.CreateText("RestartText", bannerImg.transform, ModMenuI18n.T("restart_banner"), 17f, ParchmentTheme.InkDark, TextAlignmentOptions.Center, FontStyles.Bold, false);
            UiBuilder.Stretch(_restartBannerText.rectTransform, 14, 2, 14, 2);

            _restartBanner = wrap.gameObject;
            _restartBanner.SetActive(false);
        }

        private void BuildBody(Transform parent)
        {
            var body = UiBuilder.CreateRect("Body", parent);
            var bodyLe = body.gameObject.AddComponent<LayoutElement>();
            bodyLe.flexibleHeight = 1f;
            bodyLe.minHeight = 400f;

            var hlg = body.gameObject.AddComponent<HorizontalLayoutGroup>();
            hlg.padding = new RectOffset(18, 18, 14, 10);
            hlg.spacing = 18f;
            hlg.childControlWidth = true;
            hlg.childControlHeight = true;
            hlg.childForceExpandWidth = false;
            hlg.childForceExpandHeight = true;

            BuildLeftSidebar(body);
            BuildRightPane(body);
        }

        private void BuildLeftSidebar(Transform parent)
        {
            var leftCard = UiBuilder.CreateImage("LeftSidebar", parent, ParchmentTheme.CardSprite, ParchmentTheme.ParchmentCard, Image.Type.Sliced);
            var leftLe = leftCard.gameObject.AddComponent<LayoutElement>();
            leftLe.minWidth = 490f;
            leftLe.preferredWidth = 490f;
            leftLe.flexibleHeight = 1f;

            var vlg = leftCard.gameObject.AddComponent<VerticalLayoutGroup>();
            vlg.padding = new RectOffset(14, 14, 14, 12);
            vlg.spacing = 10f;
            vlg.childControlWidth = true;
            vlg.childControlHeight = true;
            vlg.childForceExpandWidth = true;
            vlg.childForceExpandHeight = false;

            // Search row
            var searchRow = UiBuilder.CreateRect("SearchRow", leftCard.transform);
            var srLe = searchRow.gameObject.AddComponent<LayoutElement>();
            srLe.minHeight = 42f;
            srLe.preferredHeight = 42f;
            srLe.flexibleHeight = 0f;
            var srHlg = searchRow.gameObject.AddComponent<HorizontalLayoutGroup>();
            srHlg.spacing = 6f;
            srHlg.childControlWidth = true;
            srHlg.childControlHeight = true;
            srHlg.childForceExpandWidth = false;
            srHlg.childForceExpandHeight = true;

            _searchInput = UiBuilder.CreateInputField("SearchInput", searchRow, ModMenuI18n.T("search_placeholder"), 17f, 42f);
            _searchInput.gameObject.GetComponent<LayoutElement>().flexibleWidth = 1f;
            _searchInput.onValueChanged.AddListener(q =>
            {
                _searchQuery = q ?? "";
                RefreshModList();
            });

            UiBuilder.CreateButton(
                "BtnClearSearch", searchRow, "×",
                ParchmentTheme.NeutralBtnNormal, ParchmentTheme.NeutralBtnHover, ParchmentTheme.NeutralBtnPressed,
                ParchmentTheme.InkDark, 20f, () =>
                {
                    if (_searchInput != null) _searchInput.text = "";
                }, minWidth: 40f, height: 42f);

            // Filter tabs row
            var tabRow = UiBuilder.CreateRect("FilterTabs", leftCard.transform);
            var tabLe = tabRow.gameObject.AddComponent<LayoutElement>();
            tabLe.minHeight = 38f;
            tabLe.preferredHeight = 38f;
            tabLe.flexibleHeight = 0f;
            var tabHlg = tabRow.gameObject.AddComponent<HorizontalLayoutGroup>();
            tabHlg.spacing = 8f;
            tabHlg.childControlWidth = true;
            tabHlg.childControlHeight = true;
            tabHlg.childForceExpandWidth = true;
            tabHlg.childForceExpandHeight = true;

            (_tabAllBg, _tabAllLabel) = CreateFilterTabButton(tabRow, "TabAll", FilterTab.All);
            (_tabGameplayBg, _tabGameplayLabel) = CreateFilterTabButton(tabRow, "TabGameplay", FilterTab.Gameplay);
            (_tabQolBg, _tabQolLabel) = CreateFilterTabButton(tabRow, "TabQoL", FilterTab.QoL);

            // Scrollable mod list
            var (scroll, content) = UiBuilder.CreateScrollArea("ModListScroll", leftCard.transform, spacing: 10f, padding: new RectOffset(2, 6, 4, 6));
            var scrollLe = scroll.gameObject.AddComponent<LayoutElement>();
            scrollLe.flexibleHeight = 1f;
            scrollLe.minHeight = 200f;
            _modListContent = content;
        }

        private (Image bg, TextMeshProUGUI label) CreateFilterTabButton(Transform parent, string name, FilterTab tab)
        {
            var img = UiBuilder.CreateImage(name, parent, ParchmentTheme.PillSprite, ParchmentTheme.NeutralBtnNormal, Image.Type.Sliced);
            var btn = img.gameObject.AddComponent<Button>();
            btn.targetGraphic = img;
            btn.transition = Selectable.Transition.None;
            btn.onClick.AddListener(() =>
            {
                _filterTab = tab;
                RefreshFilterTabs();
                RefreshModList();
            });
            var txt = UiBuilder.CreateText("Label", img.transform, "", 15f, ParchmentTheme.InkDark, TextAlignmentOptions.Center, FontStyles.Bold, false);
            UiBuilder.Stretch(txt.rectTransform, 6, 2, 6, 2);
            return (img, txt);
        }

        private void BuildRightPane(Transform parent)
        {
            var rightCol = UiBuilder.CreateRect("RightPane", parent);
            var rightLe = rightCol.gameObject.AddComponent<LayoutElement>();
            rightLe.flexibleWidth = 1f;
            rightLe.flexibleHeight = 1f;

            var vlg = rightCol.gameObject.AddComponent<VerticalLayoutGroup>();
            vlg.spacing = 12f;
            vlg.childControlWidth = true;
            vlg.childControlHeight = true;
            vlg.childForceExpandWidth = true;
            vlg.childForceExpandHeight = false;

            // Top: Mod Detail Card
            var detailCard = UiBuilder.CreateImage("DetailCard", rightCol, ParchmentTheme.CardSprite, ParchmentTheme.ParchmentCardAlt, Image.Type.Sliced);
            var detailLe = detailCard.gameObject.AddComponent<LayoutElement>();
            detailLe.flexibleHeight = 0f;
            var detailVlg = detailCard.gameObject.AddComponent<VerticalLayoutGroup>();
            detailVlg.padding = new RectOffset(18, 18, 16, 16);
            detailVlg.spacing = 10f;
            detailVlg.childControlWidth = true;
            detailVlg.childControlHeight = true;
            detailVlg.childForceExpandWidth = true;
            detailVlg.childForceExpandHeight = false;

            var detailCsf = detailCard.gameObject.AddComponent<ContentSizeFitter>();
            detailCsf.horizontalFit = ContentSizeFitter.FitMode.Unconstrained;
            detailCsf.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            _detailHeaderContainer = detailCard.rectTransform;

            // Bottom: MCM Config Card
            var cfgCard = UiBuilder.CreateImage("ConfigCard", rightCol, ParchmentTheme.CardSprite, ParchmentTheme.ParchmentCard, Image.Type.Sliced);
            var cfgLe = cfgCard.gameObject.AddComponent<LayoutElement>();
            cfgLe.flexibleHeight = 1f;
            cfgLe.minHeight = 260f;

            var cfgVlg = cfgCard.gameObject.AddComponent<VerticalLayoutGroup>();
            cfgVlg.padding = new RectOffset(16, 16, 12, 12);
            cfgVlg.spacing = 10f;
            cfgVlg.childControlWidth = true;
            cfgVlg.childControlHeight = true;
            cfgVlg.childForceExpandWidth = true;
            cfgVlg.childForceExpandHeight = false;
            _configSectionContainer = cfgCard.rectTransform;

            // Config section header bar
            var cfgHeader = UiBuilder.CreateRect("ConfigHeader", cfgCard.transform);
            var chLe = cfgHeader.gameObject.AddComponent<LayoutElement>();
            chLe.minHeight = 38f;
            chLe.preferredHeight = 38f;
            chLe.flexibleHeight = 0f;
            var chHlg = cfgHeader.gameObject.AddComponent<HorizontalLayoutGroup>();
            chHlg.spacing = 10f;
            chHlg.childAlignment = TextAnchor.MiddleLeft;
            chHlg.childControlWidth = true;
            chHlg.childControlHeight = true;
            chHlg.childForceExpandWidth = false;
            chHlg.childForceExpandHeight = false;

            _configHeaderTitle = UiBuilder.CreateText("ConfigTitle", cfgHeader, ModMenuI18n.T("config_section"), 22f, ParchmentTheme.InkDark, TextAlignmentOptions.MidlineLeft, FontStyles.Bold, false);
            var titleLe = _configHeaderTitle.gameObject.AddComponent<LayoutElement>();
            titleLe.flexibleWidth = 1f;
            titleLe.minHeight = 34f;
            titleLe.flexibleHeight = 0f;

            _resetDefaultsButton = UiBuilder.CreateButton(
                "BtnResetDefaults", cfgHeader, ModMenuI18n.T("btn_reset"),
                ParchmentTheme.NeutralBtnNormal, ParchmentTheme.NeutralBtnHover, ParchmentTheme.NeutralBtnPressed,
                ParchmentTheme.InkDark, 15f, ResetSelectedModConfig, minWidth: 118f, height: 34f);

            // Divider
            var divider = UiBuilder.CreateImage("Divider", cfgCard.transform, null, ParchmentTheme.DividerColor, Image.Type.Simple);
            var divLe = divider.gameObject.AddComponent<LayoutElement>();
            divLe.minHeight = 2f;
            divLe.preferredHeight = 2f;
            divLe.flexibleHeight = 0f;

            // Scrollable MCM config list
            var (cfgScroll, cfgContent) = UiBuilder.CreateScrollArea("ConfigScroll", cfgCard.transform, spacing: 8f, padding: new RectOffset(2, 6, 4, 8));
            var cfgScrollLe = cfgScroll.gameObject.AddComponent<LayoutElement>();
            cfgScrollLe.flexibleHeight = 1f;
            cfgScrollLe.minHeight = 160f;
            _configListContent = cfgContent;
        }

        private void BuildFooter(Transform parent)
        {
            var footerWrap = UiBuilder.CreateRect("FooterWrap", parent);
            var fwLe = footerWrap.gameObject.AddComponent<LayoutElement>();
            fwLe.minHeight = 52f;
            fwLe.preferredHeight = 52f;
            fwLe.flexibleHeight = 0f;

            var fwHlg = footerWrap.gameObject.AddComponent<HorizontalLayoutGroup>();
            fwHlg.padding = new RectOffset(18, 18, 2, 6);
            fwHlg.childControlWidth = true;
            fwHlg.childControlHeight = true;
            fwHlg.childForceExpandWidth = true;
            fwHlg.childForceExpandHeight = true;

            var footerCard = UiBuilder.CreateImage("FooterBar", footerWrap, ParchmentTheme.CardSprite, ParchmentTheme.ParchmentFooter, Image.Type.Sliced);
            _footerText = UiBuilder.CreateText("FooterText", footerCard.transform, ModMenuI18n.T("footer_default"), 16f, ParchmentTheme.InkMedium, TextAlignmentOptions.MidlineLeft, FontStyles.Normal, false);
            UiBuilder.Stretch(_footerText.rectTransform, 16, 4, 16, 4);
        }

        private void RefreshAll()
        {
            var all = ModManager.GetAllMods();
            if (_selectedModId == null || ModManager.GetMod(_selectedModId) == null)
            {
                _selectedModId = all.FirstOrDefault()?.Id;
            }

            RefreshHeaderAndBanner();
            RefreshFilterTabs();
            RefreshModList();
            RefreshRightPane();
            ResetFooterText();
        }

        private void RefreshHeaderAndBanner()
        {
            var all = ModManager.GetAllMods();
            var loadedCount = ModManager.GetLoadedMods().Count;
            if (_summaryText != null)
            {
                bool saveIsolated = ModManager.HasGameplayAffectingMods && ModTheDicePlugin.LoaderConfig.IsolateModdedSaves.Value;
                var key = saveIsolated ? "summary_modded" : "summary_vanilla";
                _summaryText.text = ModMenuI18n.T(key, loadedCount, all.Count);
            }

            bool restartRequired = all.Any(IsPendingRestart) || ModDownloader.HasPendingModInstallsOrUpdates();
            if (_restartBanner != null)
            {
                _restartBanner.SetActive(restartRequired);
                if (_restartBannerText != null && ModDownloader.HasPendingModInstallsOrUpdates())
                {
                    _restartBannerText.text = ModMenuI18n.T("gh_restart_hint");
                }
                else if (_restartBannerText != null)
                {
                    _restartBannerText.text = ModMenuI18n.T("restart_banner");
                }
            }
        }

        private static bool IsPendingRestart(LoadedMod mod)
        {
            bool disabledInConfig = ModManager.IsModDisabledInConfig(mod.Id);
            if (disabledInConfig && mod.State == ModLoadState.Loaded) return true;
            if (!disabledInConfig && mod.State == ModLoadState.Disabled) return true;
            return false;
        }

        private void RefreshFilterTabs()
        {
            var all = ModManager.GetAllMods();
            int gameplayCount = all.Count(m => m.Manifest.AffectsGameplay);
            int qolCount = all.Count - gameplayCount;

            if (_tabAllLabel != null) _tabAllLabel.text = ModMenuI18n.T("tab_all", all.Count);
            if (_tabGameplayLabel != null) _tabGameplayLabel.text = ModMenuI18n.T("tab_gameplay", gameplayCount);
            if (_tabQolLabel != null) _tabQolLabel.text = ModMenuI18n.T("tab_qol", qolCount);

            StyleTab(_tabAllBg, _tabAllLabel, _filterTab == FilterTab.All);
            StyleTab(_tabGameplayBg, _tabGameplayLabel, _filterTab == FilterTab.Gameplay);
            StyleTab(_tabQolBg, _tabQolLabel, _filterTab == FilterTab.QoL);
        }

        private static void StyleTab(Image? bg, TextMeshProUGUI? label, bool active)
        {
            if (bg != null) bg.color = active ? ParchmentTheme.AmberNormal : ParchmentTheme.NeutralBtnNormal;
            if (label != null) label.color = active ? ParchmentTheme.CreamTitle : ParchmentTheme.InkDark;
        }

        private void RefreshModList()
        {
            if (_modListContent == null) return;
            ClearChildren(_modListContent);

            var all = ModManager.GetAllMods();
            var filtered = all.Where(MatchesFilter).OrderBy(m => m.Name, StringComparer.OrdinalIgnoreCase).ToList();

            if (filtered.Count == 0)
            {
                var empty = UiBuilder.CreateText("Empty", _modListContent, ModMenuI18n.T("no_mods_found"), 18f, ParchmentTheme.InkMuted, TextAlignmentOptions.Center, FontStyles.Italic, true);
                var le = empty.gameObject.AddComponent<LayoutElement>();
                le.minHeight = 60f;
                return;
            }

            foreach (var mod in filtered)
            {
                BuildModListItem(mod);
            }
        }

        private bool MatchesFilter(LoadedMod mod)
        {
            if (_filterTab == FilterTab.Gameplay && !mod.Manifest.AffectsGameplay) return false;
            if (_filterTab == FilterTab.QoL && mod.Manifest.AffectsGameplay) return false;

            if (!string.IsNullOrWhiteSpace(_searchQuery))
            {
                var q = _searchQuery.Trim();
                bool match =
                    (mod.Name?.IndexOf(q, StringComparison.OrdinalIgnoreCase) ?? -1) >= 0 ||
                    (mod.Id?.IndexOf(q, StringComparison.OrdinalIgnoreCase) ?? -1) >= 0 ||
                    (mod.Manifest.Author?.IndexOf(q, StringComparison.OrdinalIgnoreCase) ?? -1) >= 0;
                if (!match) return false;
            }

            return true;
        }

        private void BuildModListItem(LoadedMod mod)
        {
            bool selected = string.Equals(mod.Id, _selectedModId, StringComparison.OrdinalIgnoreCase);
            bool disabledInCfg = ModManager.IsModDisabledInConfig(mod.Id);
            bool pending = IsPendingRestart(mod);
            bool hasConfig = ModConfigRegistry.TryGet(mod.Id, out _);

            var cardImg = UiBuilder.CreateImage(
                "ModItem_" + mod.Id,
                _modListContent!,
                selected ? ParchmentTheme.SelectedCardSprite : ParchmentTheme.CardSprite,
                selected ? Color.white : ParchmentTheme.ParchmentCardAlt,
                Image.Type.Sliced);

            var le = cardImg.gameObject.AddComponent<LayoutElement>();
            le.minHeight = 90f;
            le.preferredHeight = 90f;
            le.flexibleHeight = 0f;

            if (!selected)
            {
                var hover = cardImg.gameObject.AddComponent<HoverNotifier>();
                hover.OnEnter = () => cardImg.color = ParchmentTheme.ParchmentSelected;
                hover.OnExit = () => cardImg.color = ParchmentTheme.ParchmentCardAlt;
            }

            var btn = cardImg.gameObject.AddComponent<Button>();
            btn.targetGraphic = cardImg;
            btn.transition = Selectable.Transition.None;
            btn.onClick.AddListener(() =>
            {
                _selectedModId = mod.Id;
                RefreshModList();
                RefreshRightPane();
            });

            var hlg = cardImg.gameObject.AddComponent<HorizontalLayoutGroup>();
            hlg.padding = new RectOffset(12, 12, 10, 10);
            hlg.spacing = 12f;
            hlg.childAlignment = TextAnchor.MiddleLeft;
            hlg.childControlWidth = true;
            hlg.childControlHeight = true;
            hlg.childForceExpandWidth = false;
            hlg.childForceExpandHeight = false;

            // Left icon tile
            BuildModIconTile(cardImg.transform, mod, 58f);

            // Middle text stack
            var infoCol = UiBuilder.CreateRect("InfoCol", cardImg.transform);
            var infoLe = infoCol.gameObject.AddComponent<LayoutElement>();
            infoLe.flexibleWidth = 1f;
            infoLe.minHeight = 66f;

            var infoVlg = infoCol.gameObject.AddComponent<VerticalLayoutGroup>();
            infoVlg.spacing = 4f;
            infoVlg.childAlignment = TextAnchor.MiddleLeft;
            infoVlg.childControlWidth = true;
            infoVlg.childControlHeight = true;
            infoVlg.childForceExpandWidth = true;
            infoVlg.childForceExpandHeight = false;

            // Name + version row
            var titleStr = $"{mod.Name}  <size=14><color=#7A6759>v{mod.Version}</color></size>";
            var nameTxt = UiBuilder.CreateText("Name", infoCol, titleStr, 19f, disabledInCfg ? ParchmentTheme.InkMuted : ParchmentTheme.InkDark, TextAlignmentOptions.MidlineLeft, FontStyles.Bold, false);
            var nameLe = nameTxt.gameObject.AddComponent<LayoutElement>();
            nameLe.minHeight = 26f;

            // Badges row
            var badgeRow = UiBuilder.CreateRect("Badges", infoCol);
            var brLe = badgeRow.gameObject.AddComponent<LayoutElement>();
            brLe.minHeight = 26f;
            var brHlg = badgeRow.gameObject.AddComponent<HorizontalLayoutGroup>();
            brHlg.spacing = 6f;
            brHlg.childAlignment = TextAnchor.MiddleLeft;
            brHlg.childControlWidth = true;
            brHlg.childControlHeight = true;
            brHlg.childForceExpandWidth = false;
            brHlg.childForceExpandHeight = false;

            // Gameplay vs QoL pill
            if (mod.Manifest.AffectsGameplay)
                UiBuilder.CreateBadge(badgeRow, ModMenuI18n.T("badge_gameplay"), ParchmentTheme.CrimsonNormal, ParchmentTheme.CreamTitle, 13f, 24f);
            else
                UiBuilder.CreateBadge(badgeRow, ModMenuI18n.T("badge_qol"), ParchmentTheme.TealNormal, ParchmentTheme.CreamTitle, 13f, 24f);

            // Status pill
            if (mod.State == ModLoadState.Failed)
                UiBuilder.CreateBadge(badgeRow, ModMenuI18n.T("badge_failed"), ParchmentTheme.ErrorCardBorder, ParchmentTheme.CreamTitle, 13f, 24f);
            else if (pending && !disabledInCfg)
                UiBuilder.CreateBadge(badgeRow, ModMenuI18n.T("badge_pending_enable"), ParchmentTheme.AmberNormal, ParchmentTheme.CreamTitle, 13f, 24f);
            else if (pending && disabledInCfg)
                UiBuilder.CreateBadge(badgeRow, ModMenuI18n.T("badge_pending_disable"), ParchmentTheme.AmberPressed, ParchmentTheme.CreamTitle, 13f, 24f);
            else if (disabledInCfg)
                UiBuilder.CreateBadge(badgeRow, ModMenuI18n.T("badge_disabled"), ParchmentTheme.InkMuted, ParchmentTheme.CreamTitle, 13f, 24f);
            else
                UiBuilder.CreateBadge(badgeRow, ModMenuI18n.T("badge_loaded"), ParchmentTheme.SageNormal, ParchmentTheme.CreamTitle, 13f, 24f);

            if (hasConfig)
                UiBuilder.CreateBadge(badgeRow, ModMenuI18n.T("badge_has_config"), ParchmentTheme.SteelBlue, ParchmentTheme.CreamTitle, 13f, 24f);
        }

        private void BuildModIconTile(Transform parent, LoadedMod mod, float size)
        {
            if (!_modIconCache.TryGetValue(mod.Id, out var iconSprite))
            {
                iconSprite = ParchmentTheme.TryLoadModIcon(mod.DirectoryPath);
                _modIconCache[mod.Id] = iconSprite;
            }

            if (iconSprite != null)
            {
                var frame = UiBuilder.CreateImage("IconFrame", parent, ParchmentTheme.CardSprite, ParchmentTheme.ParchmentMain, Image.Type.Sliced);
                var frameLe = frame.gameObject.AddComponent<LayoutElement>();
                frameLe.minWidth = size;
                frameLe.preferredWidth = size;
                frameLe.minHeight = size;
                frameLe.preferredHeight = size;

                var img = UiBuilder.CreateImage("Icon", frame.transform, iconSprite, Color.white, Image.Type.Simple);
                img.preserveAspect = true;
                UiBuilder.Stretch(img.rectTransform, 5, 5, 5, 5);
            }
            else
            {
                var col = ParchmentTheme.GetMonogramColor(mod.Id);
                var tile = UiBuilder.CreateImage("MonogramTile", parent, ParchmentTheme.CardSprite, col, Image.Type.Sliced);
                var tileLe = tile.gameObject.AddComponent<LayoutElement>();
                tileLe.minWidth = size;
                tileLe.preferredWidth = size;
                tileLe.minHeight = size;
                tileLe.preferredHeight = size;

                string letter = !string.IsNullOrWhiteSpace(mod.Name)
                    ? mod.Name.Trim().Substring(0, 1).ToUpperInvariant()
                    : "?";

                var txt = UiBuilder.CreateText("Letter", tile.transform, letter, size * 0.48f, ParchmentTheme.CreamTitle, TextAlignmentOptions.Center, FontStyles.Bold, false);
                UiBuilder.Stretch(txt.rectTransform);
            }
        }

        private void RefreshRightPane()
        {
            if (_detailHeaderContainer == null || _configListContent == null) return;
            ClearChildren(_detailHeaderContainer);
            ClearChildren(_configListContent);

            var mod = _selectedModId != null ? ModManager.GetMod(_selectedModId) : null;
            if (mod == null)
            {
                UiBuilder.CreateText("NoSelection", _detailHeaderContainer, ModMenuI18n.T("no_mod_selected"), 19f, ParchmentTheme.InkMuted, TextAlignmentOptions.Center, FontStyles.Italic, true);
                if (_resetDefaultsButton != null) _resetDefaultsButton.gameObject.SetActive(false);
                return;
            }

            // 1. Top row inside Detail Card: Icon + Meta + Enable Toggle
            var topRow = UiBuilder.CreateRect("DetailTopRow", _detailHeaderContainer);
            var topHlg = topRow.gameObject.AddComponent<HorizontalLayoutGroup>();
            topHlg.spacing = 16f;
            topHlg.childAlignment = TextAnchor.MiddleLeft;
            topHlg.childControlWidth = true;
            topHlg.childControlHeight = true;
            topHlg.childForceExpandWidth = false;
            topHlg.childForceExpandHeight = false;
            var topLe = topRow.gameObject.AddComponent<LayoutElement>();
            topLe.minHeight = 72f;
            topLe.preferredHeight = 72f;
            topLe.flexibleHeight = 0f;

            BuildModIconTile(topRow, mod, 70f);

            var metaCol = UiBuilder.CreateRect("MetaCol", topRow);
            var metaLe = metaCol.gameObject.AddComponent<LayoutElement>();
            metaLe.flexibleWidth = 1f;
            var metaVlg = metaCol.gameObject.AddComponent<VerticalLayoutGroup>();
            metaVlg.spacing = 4f;
            metaVlg.childControlWidth = true;
            metaVlg.childControlHeight = true;
            metaVlg.childForceExpandWidth = true;
            metaVlg.childForceExpandHeight = false;

            UiBuilder.CreateText("ModName", metaCol, mod.Name, 26f, ParchmentTheme.InkDark, TextAlignmentOptions.MidlineLeft, FontStyles.Bold, false);
            UiBuilder.CreateText(
                "ModMeta",
                metaCol,
                ModMenuI18n.T("version_fmt", mod.Version, mod.Id) + "   ·   " + ModMenuI18n.T("author_fmt", mod.Manifest.Author),
                15f,
                ParchmentTheme.InkMuted,
                TextAlignmentOptions.MidlineLeft,
                FontStyles.Normal,
                false);

            // Right-side Enable/Disable Switch
            bool currentlyEnabled = !ModManager.IsModDisabledInConfig(mod.Id);
            UiBuilder.CreateToggleSwitch(
                "ModEnableToggle",
                topRow,
                currentlyEnabled,
                ModMenuI18n.T("toggle_enabled"),
                ModMenuI18n.T("toggle_disabled"),
                nextEnabled =>
                {
                    ModManager.SetModDisabledInConfig(mod.Id, !nextEnabled);
                    _ctx.Log.Info($"Toggled mod '{mod.Id}' -> {(nextEnabled ? "Enabled" : "Disabled")} (restart to apply).");
                    RefreshHeaderAndBanner();
                    RefreshModList();
                },
                width: 136f,
                height: 42f);

            // 2. Description text
            if (!string.IsNullOrWhiteSpace(mod.Manifest.Description))
            {
                var desc = UiBuilder.CreateText("Description", _detailHeaderContainer, mod.Manifest.Description, 17f, ParchmentTheme.InkMedium, TextAlignmentOptions.TopLeft, FontStyles.Normal, true);
                desc.lineSpacing = 4f;
            }

            // 3. Dependencies / Conflicts line (if any)
            var deps = mod.Manifest.Dependencies?.Select(d => d.Optional ? $"{d.Id}?" : d.Id).ToArray() ?? Array.Empty<string>();
            var conflicts = mod.Manifest.Conflicts?.ToArray() ?? Array.Empty<string>();
            if (deps.Length > 0 || conflicts.Length > 0)
            {
                var parts = new List<string>();
                if (deps.Length > 0) parts.Add(ModMenuI18n.T("deps_fmt", string.Join(", ", deps)));
                if (conflicts.Length > 0) parts.Add(ModMenuI18n.T("conflicts_fmt", string.Join(", ", conflicts)));
                UiBuilder.CreateText("Relations", _detailHeaderContainer, string.Join("    |    ", parts), 14f, ParchmentTheme.InkMuted, TextAlignmentOptions.Left, FontStyles.Normal, true);
            }

            // 4. Error Box (if failed)
            if (!string.IsNullOrWhiteSpace(mod.ErrorMessage))
            {
                var errImg = UiBuilder.CreateImage("ErrorBox", _detailHeaderContainer, ParchmentTheme.ErrorBoxSprite, Color.white, Image.Type.Sliced);
                var errHlg = errImg.gameObject.AddComponent<HorizontalLayoutGroup>();
                errHlg.padding = new RectOffset(12, 12, 8, 8);
                errHlg.childControlWidth = true;
                errHlg.childControlHeight = true;
                UiBuilder.CreateText("ErrText", errImg.transform, ModMenuI18n.T("error_fmt", mod.ErrorMessage), 15f, ParchmentTheme.CrimsonPressed, TextAlignmentOptions.Left, FontStyles.Bold, true);
            }

            // 5. MCM-Style Config Rows
            bool hasConfig = ModConfigRegistry.TryGet(mod.Id, out var cfg) && cfg != null;
            if (_configHeaderTitle != null)
            {
                _configHeaderTitle.text = $"{ModMenuI18n.T("config_section")}  —  {mod.Name}";
            }
            if (_resetDefaultsButton != null)
            {
                _resetDefaultsButton.gameObject.SetActive(hasConfig);
            }

            if (!hasConfig)
            {
                BuildNoConfigPlaceholder(mod);
                return;
            }

            var props = cfg!.GetConfigProperties();
            if (props.Length == 0)
            {
                BuildNoConfigPlaceholder(mod);
                return;
            }

            for (int i = 0; i < props.Length; i++)
            {
                BuildConfigRow(cfg, props[i], i);
            }

            LayoutRebuilder.ForceRebuildLayoutImmediate(_detailHeaderContainer);
        }

        private void BuildNoConfigPlaceholder(LoadedMod mod)
        {
            var card = UiBuilder.CreateImage("NoConfigCard", _configListContent!, ParchmentTheme.CardSprite, ParchmentTheme.ParchmentCardAlt, Image.Type.Sliced);
            var vlg = card.gameObject.AddComponent<VerticalLayoutGroup>();
            vlg.padding = new RectOffset(20, 20, 24, 24);
            vlg.spacing = 12f;
            vlg.childAlignment = TextAnchor.MiddleCenter;
            vlg.childControlWidth = true;
            vlg.childControlHeight = true;
            vlg.childForceExpandWidth = false;
            vlg.childForceExpandHeight = false;

            var le = card.gameObject.AddComponent<LayoutElement>();
            le.minHeight = 136f;

            UiBuilder.CreateText("Msg", card.transform, ModMenuI18n.T("no_config"), 18f, ParchmentTheme.InkMuted, TextAlignmentOptions.Center, FontStyles.Italic, true);
            UiBuilder.CreateButton(
                "BtnOpenModFolder", card.transform, ModMenuI18n.T("btn_open_mod_folder"),
                ParchmentTheme.NeutralBtnNormal, ParchmentTheme.NeutralBtnHover, ParchmentTheme.NeutralBtnPressed,
                ParchmentTheme.InkDark, 16f, () => OpenFolder(mod.DirectoryPath), minWidth: 180f, height: 38f);
        }

        private void BuildConfigRow(ModConfig cfg, PropertyInfo prop, int rowIndex)
        {
            var attr = prop.GetCustomAttribute<ConfigOptionAttribute>();
            if (attr == null) return;

            var baseColor = (rowIndex % 2 == 0) ? ParchmentTheme.ParchmentMain : ParchmentTheme.ParchmentCardAlt;
            var rowImg = UiBuilder.CreateImage("CfgRow_" + prop.Name, _configListContent!, ParchmentTheme.CardSprite, baseColor, Image.Type.Sliced);
            var rowLe = rowImg.gameObject.AddComponent<LayoutElement>();
            rowLe.minHeight = 64f;
            rowLe.preferredHeight = 64f;
            rowLe.flexibleHeight = 0f;

            var hlg = rowImg.gameObject.AddComponent<HorizontalLayoutGroup>();
            hlg.padding = new RectOffset(18, 16, 10, 10);
            hlg.spacing = 14f;
            hlg.childAlignment = TextAnchor.MiddleLeft;
            hlg.childControlWidth = true;
            hlg.childControlHeight = true;
            hlg.childForceExpandWidth = false;
            hlg.childForceExpandHeight = false;

            // Hover highlight + MCM bottom description bar binding
            var hover = rowImg.gameObject.AddComponent<HoverNotifier>();
            var descText = !string.IsNullOrWhiteSpace(attr.Description) ? $"{attr.Label}：{attr.Description}" : attr.Label;
            hover.OnEnter = () =>
            {
                rowImg.color = ParchmentTheme.ParchmentSelected;
                SetFooterHint(descText);
            };
            hover.OnExit = () =>
            {
                rowImg.color = baseColor;
                ResetFooterText();
            };

            // Option label (left side)
            var labelTxt = UiBuilder.CreateText("Label", rowImg.transform, attr.Label, 19f, ParchmentTheme.InkDark, TextAlignmentOptions.MidlineLeft, FontStyles.Bold, false);
            var lblLe = labelTxt.gameObject.AddComponent<LayoutElement>();
            lblLe.flexibleWidth = 1f;
            lblLe.minHeight = 36f;

            // Control (right side)
            var currentVal = prop.GetValue(cfg);

            if (attr is ConfigToggleAttribute && prop.PropertyType == typeof(bool))
            {
                bool cur = (bool)currentVal;
                UiBuilder.CreateToggleSwitch(
                    "Toggle_" + prop.Name,
                    rowImg.transform,
                    cur,
                    ModMenuI18n.T("state_on"),
                    ModMenuI18n.T("state_off"),
                    next => ApplyConfigValue(cfg, prop, next, descText),
                    width: 118f,
                    height: 38f);
            }
            else if (attr is ConfigDropdownAttribute dd && prop.PropertyType == typeof(string) && dd.Options.Length > 0)
            {
                BuildDropdownControl(rowImg.transform, cfg, prop, dd, currentVal as string, descText);
            }
            else if (attr is ConfigSliderAttribute sliderAttr && prop.PropertyType == typeof(float))
            {
                BuildSliderControl(rowImg.transform, cfg, prop, sliderAttr, (float)currentVal, descText);
            }
            else if (attr is ConfigIntAttribute intAttr && prop.PropertyType == typeof(int))
            {
                BuildIntStepperControl(rowImg.transform, cfg, prop, intAttr, (int)currentVal, descText);
            }
            else if (prop.PropertyType == typeof(string))
            {
                string cur = currentVal as string ?? "";
                var input = UiBuilder.CreateInputField("Text_" + prop.Name, rowImg.transform, "", 17f, 40f);
                input.text = cur;
                var inpLe = input.gameObject.GetComponent<LayoutElement>();
                inpLe.minWidth = 280f;
                inpLe.preferredWidth = 280f;
                input.onEndEdit.AddListener(next =>
                {
                    if (!string.Equals(next, prop.GetValue(cfg) as string, StringComparison.Ordinal))
                    {
                        ApplyConfigValue(cfg, prop, next, descText);
                    }
                });
            }
        }

        private void BuildDropdownControl(Transform parent, ModConfig cfg, PropertyInfo prop, ConfigDropdownAttribute dd, string? current, string descText)
        {
            int idx = Array.IndexOf(dd.Options, current ?? dd.Options[0]);
            if (idx < 0) idx = 0;

            var group = UiBuilder.CreateRect("Dropdown_" + prop.Name, parent);
            var hlg = group.gameObject.AddComponent<HorizontalLayoutGroup>();
            hlg.spacing = 6f;
            hlg.childAlignment = TextAnchor.MiddleRight;
            hlg.childControlWidth = true;
            hlg.childControlHeight = true;
            hlg.childForceExpandWidth = false;
            hlg.childForceExpandHeight = false;

            TextMeshProUGUI? valueText = null;

            void Step(int delta)
            {
                idx = (idx + delta + dd.Options.Length) % dd.Options.Length;
                var next = dd.Options[idx];
                if (valueText != null) valueText.text = next;
                ApplyConfigValue(cfg, prop, next, descText);
            }

            UiBuilder.CreateButton(
                "Prev", group, "<",
                ParchmentTheme.NeutralBtnNormal, ParchmentTheme.NeutralBtnHover, ParchmentTheme.NeutralBtnPressed,
                ParchmentTheme.InkDark, 19f, () => Step(-1), minWidth: 38f, height: 38f);

            var centerBtn = UiBuilder.CreateButton(
                "Value", group, dd.Options[idx],
                ParchmentTheme.ParchmentInput, ParchmentTheme.ParchmentSelected, ParchmentTheme.NeutralBtnPressed,
                ParchmentTheme.InkDark, 16f, () => Step(1), minWidth: 240f, height: 38f);
            valueText = centerBtn.GetComponentInChildren<TextMeshProUGUI>();

            UiBuilder.CreateButton(
                "Next", group, ">",
                ParchmentTheme.NeutralBtnNormal, ParchmentTheme.NeutralBtnHover, ParchmentTheme.NeutralBtnPressed,
                ParchmentTheme.InkDark, 19f, () => Step(1), minWidth: 38f, height: 38f);
        }

        private void BuildSliderControl(Transform parent, ModConfig cfg, PropertyInfo prop, ConfigSliderAttribute attr, float current, string descText)
        {
            var group = UiBuilder.CreateRect("SliderGroup_" + prop.Name, parent);
            var hlg = group.gameObject.AddComponent<HorizontalLayoutGroup>();
            hlg.spacing = 12f;
            hlg.childAlignment = TextAnchor.MiddleRight;
            hlg.childControlWidth = true;
            hlg.childControlHeight = true;
            hlg.childForceExpandWidth = false;
            hlg.childForceExpandHeight = false;

            var valuePill = UiBuilder.CreateImage("ValuePill", group, ParchmentTheme.InputSprite, Color.white, Image.Type.Sliced);
            var vpLe = valuePill.gameObject.AddComponent<LayoutElement>();
            vpLe.minWidth = 74f;
            vpLe.preferredWidth = 74f;
            vpLe.minHeight = 36f;
            vpLe.preferredHeight = 36f;
            var valueTxt = UiBuilder.CreateText("Val", valuePill.transform, current.ToString("0.00"), 17f, ParchmentTheme.InkDark, TextAlignmentOptions.Center, FontStyles.Bold, false);
            UiBuilder.Stretch(valueTxt.rectTransform);

            UiBuilder.CreateParchmentSlider("Slider", group, attr.Min, attr.Max, current, val =>
            {
                float rounded = Mathf.Round(val * 100f) / 100f;
                valueTxt.text = rounded.ToString("0.00");
                if (Mathf.Abs(rounded - (float)prop.GetValue(cfg)) > 0.004f)
                {
                    ApplyConfigValue(cfg, prop, rounded, descText);
                }
            }, width: 230f);
        }

        private void BuildIntStepperControl(Transform parent, ModConfig cfg, PropertyInfo prop, ConfigIntAttribute attr, int current, string descText)
        {
            int curVal = current;
            int range = (attr.Max > attr.Min && (long)attr.Max - attr.Min < 100000) ? (attr.Max - attr.Min) : 100;
            int bigStep = range >= 50 ? 5 : 1;

            var group = UiBuilder.CreateRect("Stepper_" + prop.Name, parent);
            var hlg = group.gameObject.AddComponent<HorizontalLayoutGroup>();
            hlg.spacing = 6f;
            hlg.childAlignment = TextAnchor.MiddleRight;
            hlg.childControlWidth = true;
            hlg.childControlHeight = true;
            hlg.childForceExpandWidth = false;
            hlg.childForceExpandHeight = false;

            TMP_InputField? numInput = null;

            void SetVal(int next)
            {
                next = Mathf.Clamp(next, attr.Min, attr.Max);
                curVal = next;
                if (numInput != null && numInput.text != curVal.ToString())
                {
                    numInput.SetTextWithoutNotify(curVal.ToString());
                }
                ApplyConfigValue(cfg, prop, curVal, descText);
            }

            UiBuilder.CreateButton(
                "Minus", group, "-",
                ParchmentTheme.NeutralBtnNormal, ParchmentTheme.NeutralBtnHover, ParchmentTheme.NeutralBtnPressed,
                ParchmentTheme.InkDark, 21f, () => SetVal(curVal - (Input.GetKey(KeyCode.LeftShift) || Input.GetKey(KeyCode.RightShift) ? bigStep : 1)),
                minWidth: 40f, height: 38f);

            numInput = UiBuilder.CreateInputField("NumInput", group, "", 18f, 38f);
            numInput.contentType = TMP_InputField.ContentType.IntegerNumber;
            numInput.textComponent.alignment = TextAlignmentOptions.Center;
            numInput.text = curVal.ToString();
            var inpLe = numInput.gameObject.GetComponent<LayoutElement>();
            inpLe.minWidth = 96f;
            inpLe.preferredWidth = 96f;
            numInput.onEndEdit.AddListener(raw =>
            {
                if (int.TryParse(raw, out int parsed)) SetVal(parsed);
                else numInput.SetTextWithoutNotify(curVal.ToString());
            });

            UiBuilder.CreateButton(
                "Plus", group, "+",
                ParchmentTheme.NeutralBtnNormal, ParchmentTheme.NeutralBtnHover, ParchmentTheme.NeutralBtnPressed,
                ParchmentTheme.InkDark, 21f, () => SetVal(curVal + (Input.GetKey(KeyCode.LeftShift) || Input.GetKey(KeyCode.RightShift) ? bigStep : 1)),
                minWidth: 40f, height: 38f);
        }

        private void ApplyConfigValue(ModConfig cfg, PropertyInfo prop, object value, string descText)
        {
            try
            {
                prop.SetValue(cfg, value);
                cfg.Save();
                cfg.NotifyChanged();
                SetFooterHint(descText);
            }
            catch (Exception ex)
            {
                _ctx.Log.Error(ex, $"Failed to apply config '{cfg.ModId}.{prop.Name}'");
            }
        }

        private void ResetSelectedModConfig()
        {
            if (_selectedModId == null) return;
            if (!ModConfigRegistry.TryGet(_selectedModId, out var cfg) || cfg == null) return;

            var modName = ModManager.GetMod(_selectedModId)?.Name ?? _selectedModId;
            cfg.ResetToDefaults();
            RefreshRightPane();
            ShowToast(ModMenuI18n.T("toast_reset_ok", modName));
        }

        private void RunValidation()
        {
            try
            {
                var issues = ModValidator.ValidateAll();
                int errCount = issues.Count(i => string.Equals(i.Severity, "ERROR", StringComparison.OrdinalIgnoreCase));
                int warnCount = issues.Count(i => !string.Equals(i.Severity, "ERROR", StringComparison.OrdinalIgnoreCase));
                if (errCount == 0 && warnCount == 0)
                {
                    ShowToast(ModMenuI18n.T("toast_validate_ok"));
                }
                else
                {
                    ShowToast(ModMenuI18n.T("toast_validate_warn", errCount, warnCount));
                }
            }
            catch (Exception ex)
            {
                _ctx.Log.Error(ex, "Validation failed from ModMenu");
            }
        }

        private void OpenConsoleFromMenu()
        {
            Close();
            ModOverlayUI.OnOpenConsoleRequested?.Invoke();
        }

        private void OpenFolder(string path)
        {
            if (string.IsNullOrWhiteSpace(path)) return;
            try
            {
                Process.Start(new ProcessStartInfo("explorer.exe", $"\"{path}\"") { UseShellExecute = true });
                ShowToast(ModMenuI18n.T("toast_folder_opened", path));
            }
            catch (Exception ex)
            {
                _ctx.Log.Error(ex, $"Failed to open folder '{path}'");
            }
        }

        private void ShowToast(string message)
        {
            _toastMessage = message;
            _toastExpireTime = Time.unscaledTime + 4.5f;
            if (_footerText != null)
            {
                _footerText.text = message;
                _footerText.color = ParchmentTheme.AmberPressed;
            }
        }

        private void SetFooterHint(string text)
        {
            if (_toastMessage != null) return;
            if (_footerText != null)
            {
                _footerText.text = text;
                _footerText.color = ParchmentTheme.InkDark;
            }
        }

        private void ResetFooterText()
        {
            if (_footerText == null) return;
            if (_toastMessage != null)
            {
                _footerText.text = _toastMessage;
                _footerText.color = ParchmentTheme.AmberPressed;
            }
            else
            {
                _footerText.text = ModMenuI18n.T("footer_default");
                _footerText.color = ParchmentTheme.InkMedium;
            }
        }

        private static void ClearChildren(Transform parent)
        {
            for (int i = parent.childCount - 1; i >= 0; i--)
            {
                Destroy(parent.GetChild(i).gameObject);
            }
        }
    }
}
