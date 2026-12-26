using System;
using System.Collections.Concurrent;
using System.Threading.Tasks;
using ModTheDice.Modding;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace ModMenu
{
    /// <summary>
    /// Storybook-styled modal panel inside ModMenu for downloading & installing mods
    /// directly from GitHub repositories, release tags, or direct .zip URLs.
    /// </summary>
    internal sealed class GitHubInstallPanel : MonoBehaviour
    {
        private readonly ConcurrentQueue<Action> _mainThreadQueue = new ConcurrentQueue<Action>();

        private GameObject? _panelRoot;
        private TMP_InputField? _urlInput;
        private TextMeshProUGUI? _statusText;
        private Image? _progressFill;
        private Button? _btnPreview;
        private Button? _btnInstall;
        private RectTransform? _featuredListContent;
        private Action? _onInstallCompleted;
        private bool _busy;

        public bool IsOpen => _panelRoot != null && _panelRoot.activeSelf;

        public void Build(Transform canvasParent, Action onInstallCompleted)
        {
            _onInstallCompleted = onInstallCompleted;

            var root = UiBuilder.CreateRect("GitHubInstallOverlay", canvasParent);
            UiBuilder.Stretch(root);
            _panelRoot = root.gameObject;

            // Scrim
            var scrim = UiBuilder.CreateImage("OverlayScrim", root, null, new Color(0.06f, 0.04f, 0.06f, 0.62f), Image.Type.Simple);
            UiBuilder.Stretch(scrim.rectTransform);
            var scrimBtn = scrim.gameObject.AddComponent<Button>();
            scrimBtn.transition = Selectable.Transition.None;
            scrimBtn.onClick.AddListener(() => { if (!_busy) Close(); });

            // Centered parchment dialog (1060 x 720)
            var modal = UiBuilder.CreateImage("GitHubModal", root, ParchmentTheme.PanelSprite, Color.white, Image.Type.Sliced);
            var rt = modal.rectTransform;
            rt.anchorMin = new Vector2(0.5f, 0.5f);
            rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.sizeDelta = new Vector2(1060f, 720f);

            var vlg = modal.gameObject.AddComponent<VerticalLayoutGroup>();
            vlg.padding = new RectOffset(6, 6, 4, 10);
            vlg.spacing = 0f;
            vlg.childControlWidth = true;
            vlg.childControlHeight = true;
            vlg.childForceExpandWidth = true;
            vlg.childForceExpandHeight = false;

            // Header bar
            var header = UiBuilder.CreateImage("Header", modal.transform, ParchmentTheme.HeaderSprite, Color.white, Image.Type.Sliced);
            var hLe = header.gameObject.AddComponent<LayoutElement>();
            hLe.minHeight = 72f;
            hLe.preferredHeight = 72f;
            hLe.flexibleHeight = 0f;

            var hhlg = header.gameObject.AddComponent<HorizontalLayoutGroup>();
            hhlg.padding = new RectOffset(22, 18, 12, 14);
            hhlg.spacing = 12f;
            hhlg.childAlignment = TextAnchor.MiddleLeft;
            hhlg.childControlWidth = true;
            hhlg.childControlHeight = true;
            hhlg.childForceExpandWidth = false;
            hhlg.childForceExpandHeight = false;

            var icon = UiBuilder.CreateImage("HexIcon", header.transform, ParchmentTheme.HexDiceSprite, Color.white, Image.Type.Simple);
            var iconLe = icon.gameObject.AddComponent<LayoutElement>();
            iconLe.minWidth = 38f;
            iconLe.preferredWidth = 38f;
            iconLe.minHeight = 38f;
            iconLe.preferredHeight = 38f;
            iconLe.flexibleHeight = 0f;

            var title = UiBuilder.CreateText("Title", header.transform, ModMenuI18n.T("gh_title"), 27f, ParchmentTheme.CreamTitle, TextAlignmentOptions.MidlineLeft, FontStyles.Bold, false);
            var tLe = title.gameObject.AddComponent<LayoutElement>();
            tLe.flexibleWidth = 1f;
            tLe.minHeight = 40f;
            tLe.flexibleHeight = 0f;

            UiBuilder.CreateButton(
                "BtnCloseGh", header.transform, ModMenuI18n.T("btn_close"),
                ParchmentTheme.CrimsonNormal, ParchmentTheme.CrimsonHover, ParchmentTheme.CrimsonPressed,
                ParchmentTheme.CreamTitle, 17f, () => { if (!_busy) Close(); }, minWidth: 92f, height: 40f);

            // Body container
            var body = UiBuilder.CreateRect("Body", modal.transform);
            var bLe = body.gameObject.AddComponent<LayoutElement>();
            bLe.flexibleHeight = 1f;
            bLe.minHeight = 460f;
            var bvlg = body.gameObject.AddComponent<VerticalLayoutGroup>();
            bvlg.padding = new RectOffset(22, 22, 16, 14);
            bvlg.spacing = 14f;
            bvlg.childControlWidth = true;
            bvlg.childControlHeight = true;
            bvlg.childForceExpandWidth = true;
            bvlg.childForceExpandHeight = false;

            // 1. URL Input + Paste + Preview + Install Card
            var inputCard = UiBuilder.CreateImage("UrlCard", body, ParchmentTheme.CardSprite, ParchmentTheme.ParchmentCardAlt, Image.Type.Sliced);
            var icLe = inputCard.gameObject.AddComponent<LayoutElement>();
            icLe.flexibleHeight = 0f;
            var icVlg = inputCard.gameObject.AddComponent<VerticalLayoutGroup>();
            icVlg.padding = new RectOffset(16, 16, 14, 14);
            icVlg.spacing = 10f;
            icVlg.childControlWidth = true;
            icVlg.childControlHeight = true;
            icVlg.childForceExpandWidth = true;
            icVlg.childForceExpandHeight = false;

            // Input row
            var urlRow = UiBuilder.CreateRect("UrlRow", inputCard.transform);
            var urLe = urlRow.gameObject.AddComponent<LayoutElement>();
            urLe.minHeight = 44f;
            urLe.preferredHeight = 44f;
            urLe.flexibleHeight = 0f;
            var urHlg = urlRow.gameObject.AddComponent<HorizontalLayoutGroup>();
            urHlg.spacing = 8f;
            urHlg.childControlWidth = true;
            urHlg.childControlHeight = true;
            urHlg.childForceExpandWidth = false;
            urHlg.childForceExpandHeight = true;

            _urlInput = UiBuilder.CreateInputField("GitHubUrlInput", urlRow, ModMenuI18n.T("gh_url_placeholder"), 17f, 44f);
            _urlInput.gameObject.GetComponent<LayoutElement>().flexibleWidth = 1f;

            UiBuilder.CreateButton(
                "BtnPaste", urlRow, ModMenuI18n.T("gh_btn_paste"),
                ParchmentTheme.NeutralBtnNormal, ParchmentTheme.NeutralBtnHover, ParchmentTheme.NeutralBtnPressed,
                ParchmentTheme.InkDark, 16f, PasteClipboard, minWidth: 82f, height: 44f);

            _btnPreview = UiBuilder.CreateButton(
                "BtnPreview", urlRow, ModMenuI18n.T("gh_btn_preview"),
                ParchmentTheme.NeutralBtnNormal, ParchmentTheme.NeutralBtnHover, ParchmentTheme.NeutralBtnPressed,
                ParchmentTheme.InkDark, 16f, () => StartPreview(_urlInput.text), minWidth: 108f, height: 44f);

            _btnInstall = UiBuilder.CreateButton(
                "BtnInstall", urlRow, ModMenuI18n.T("gh_btn_install"),
                ParchmentTheme.AmberNormal, ParchmentTheme.AmberHover, ParchmentTheme.AmberPressed,
                ParchmentTheme.CreamTitle, 17f, () => StartInstall(_urlInput.text), minWidth: 136f, height: 44f);

            // Progress bar track
            var track = UiBuilder.CreateImage("ProgressTrack", inputCard.transform, ParchmentTheme.TrackSprite, Color.white, Image.Type.Sliced);
            var trLe = track.gameObject.AddComponent<LayoutElement>();
            trLe.minHeight = 16f;
            trLe.preferredHeight = 16f;
            trLe.flexibleHeight = 0f;

            _progressFill = UiBuilder.CreateImage("ProgressFill", track.transform, ParchmentTheme.PillSprite, ParchmentTheme.AmberNormal, Image.Type.Sliced);
            _progressFill.rectTransform.anchorMin = new Vector2(0f, 0f);
            _progressFill.rectTransform.anchorMax = new Vector2(0f, 1f);
            _progressFill.rectTransform.offsetMin = new Vector2(2f, 2f);
            _progressFill.rectTransform.offsetMax = new Vector2(-2f, -2f);

            // Status line
            _statusText = UiBuilder.CreateText("StatusText", inputCard.transform, ModMenuI18n.T("gh_status_idle"), 15f, ParchmentTheme.InkMedium, TextAlignmentOptions.MidlineLeft, FontStyles.Normal, true);
            var stLe = _statusText.gameObject.AddComponent<LayoutElement>();
            stLe.minHeight = 28f;
            stLe.flexibleHeight = 0f;

            // 2. Official Standalone Mods Quick-Pick Section
            var featCard = UiBuilder.CreateImage("FeaturedCard", body, ParchmentTheme.CardSprite, ParchmentTheme.ParchmentCard, Image.Type.Sliced);
            var fcLe = featCard.gameObject.AddComponent<LayoutElement>();
            fcLe.flexibleHeight = 1f;
            fcLe.minHeight = 260f;
            var fcVlg = featCard.gameObject.AddComponent<VerticalLayoutGroup>();
            fcVlg.padding = new RectOffset(16, 16, 12, 12);
            fcVlg.spacing = 8f;
            fcVlg.childControlWidth = true;
            fcVlg.childControlHeight = true;
            fcVlg.childForceExpandWidth = true;
            fcVlg.childForceExpandHeight = false;

            var featTitle = UiBuilder.CreateText("FeaturedTitle", featCard.transform, ModMenuI18n.T("gh_featured_title"), 19f, ParchmentTheme.InkDark, TextAlignmentOptions.MidlineLeft, FontStyles.Bold, false);
            var ftLe = featTitle.gameObject.AddComponent<LayoutElement>();
            ftLe.minHeight = 30f;
            ftLe.flexibleHeight = 0f;

            var (sr, content) = UiBuilder.CreateScrollArea("FeaturedScroll", featCard.transform, spacing: 8f, padding: new RectOffset(2, 6, 4, 6));
            var srLe = sr.gameObject.AddComponent<LayoutElement>();
            srLe.flexibleHeight = 1f;
            srLe.minHeight = 180f;
            _featuredListContent = content;

            _panelRoot.SetActive(false);
        }

        private void Update()
        {
            while (_mainThreadQueue.TryDequeue(out var act))
            {
                try { act(); } catch { }
            }
        }

        public void Open(string? prefillUrl = null)
        {
            if (_panelRoot == null) return;
            _panelRoot.SetActive(true);
            if (!string.IsNullOrWhiteSpace(prefillUrl) && _urlInput != null)
            {
                _urlInput.text = prefillUrl;
            }
            if (!_busy)
            {
                SetProgress(0f);
                SetStatus(ModMenuI18n.T("gh_status_idle"), ParchmentTheme.InkMedium);
            }
            RefreshFeaturedList();
        }

        public void Close()
        {
            if (_panelRoot != null) _panelRoot.SetActive(false);
        }

        private void PasteClipboard()
        {
            if (_urlInput == null) return;
            var clip = GUIUtility.systemCopyBuffer;
            if (!string.IsNullOrWhiteSpace(clip))
            {
                _urlInput.text = clip.Trim();
            }
        }

        private void RefreshFeaturedList()
        {
            if (_featuredListContent == null) return;
            for (int i = _featuredListContent.childCount - 1; i >= 0; i--)
            {
                Destroy(_featuredListContent.GetChild(i).gameObject);
            }

            bool isZh = ModMenuI18n.T("title").Contains("模组");

            foreach (var entry in ModDownloader.OfficialFeaturedMods)
            {
                bool installed = ModManager.GetMod(entry.ModId) != null;

                var row = UiBuilder.CreateImage("Feat_" + entry.ModId, _featuredListContent, ParchmentTheme.CardSprite, ParchmentTheme.ParchmentMain, Image.Type.Sliced);
                var rowLe = row.gameObject.AddComponent<LayoutElement>();
                rowLe.minHeight = 82f;
                rowLe.preferredHeight = 82f;
                rowLe.flexibleHeight = 0f;

                var hlg = row.gameObject.AddComponent<HorizontalLayoutGroup>();
                hlg.padding = new RectOffset(14, 14, 10, 10);
                hlg.spacing = 12f;
                hlg.childAlignment = TextAnchor.MiddleLeft;
                hlg.childControlWidth = true;
                hlg.childControlHeight = true;
                hlg.childForceExpandWidth = false;
                hlg.childForceExpandHeight = false;

                // Monogram tile
                var tile = UiBuilder.CreateImage("Tile", row.transform, ParchmentTheme.CardSprite, ParchmentTheme.GetMonogramColor(entry.ModId), Image.Type.Sliced);
                var tileLe = tile.gameObject.AddComponent<LayoutElement>();
                tileLe.minWidth = 52f;
                tileLe.preferredWidth = 52f;
                tileLe.minHeight = 52f;
                tileLe.preferredHeight = 52f;
                tileLe.flexibleHeight = 0f;
                var letter = UiBuilder.CreateText("L", tile.transform, entry.ModId.Substring(0, 1).ToUpperInvariant(), 24f, ParchmentTheme.CreamTitle, TextAlignmentOptions.Center, FontStyles.Bold, false);
                UiBuilder.Stretch(letter.rectTransform);

                // Info stack
                var col = UiBuilder.CreateRect("Col", row.transform);
                var colLe = col.gameObject.AddComponent<LayoutElement>();
                colLe.flexibleWidth = 1f;
                colLe.minHeight = 58f;
                colLe.preferredHeight = 58f;
                colLe.flexibleHeight = 0f;
                var cvlg = col.gameObject.AddComponent<VerticalLayoutGroup>();
                cvlg.spacing = 4f;
                cvlg.childAlignment = TextAnchor.MiddleLeft;
                cvlg.childControlWidth = true;
                cvlg.childControlHeight = true;
                cvlg.childForceExpandWidth = true;
                cvlg.childForceExpandHeight = false;

                var topLine = $"{entry.DisplayName}  <size=13><color=#7A6759>({entry.RepoSlug})</color></size>";
                var titleTxt = UiBuilder.CreateText("Title", col, topLine, 18f, ParchmentTheme.InkDark, TextAlignmentOptions.MidlineLeft, FontStyles.Bold, false);
                var ttLe = titleTxt.gameObject.AddComponent<LayoutElement>();
                ttLe.minHeight = 26f;
                ttLe.preferredHeight = 26f;
                ttLe.flexibleHeight = 0f;

                var descTxt = UiBuilder.CreateText("Desc", col, isZh ? entry.SummaryZh : entry.SummaryEn, 14f, ParchmentTheme.InkMuted, TextAlignmentOptions.MidlineLeft, FontStyles.Normal, false);
                var dtLe = descTxt.gameObject.AddComponent<LayoutElement>();
                dtLe.minHeight = 22f;
                dtLe.preferredHeight = 22f;
                dtLe.flexibleHeight = 0f;

                // Installed / Available pill
                UiBuilder.CreateBadge(
                    row.transform,
                    ModMenuI18n.T(installed ? "gh_badge_installed" : "gh_badge_not_installed"),
                    installed ? ParchmentTheme.SageNormal : ParchmentTheme.SteelBlue,
                    ParchmentTheme.CreamTitle,
                    13f,
                    26f);

                // One-click Install/Update button
                var captured = entry;
                UiBuilder.CreateButton(
                    "BtnQuickInstall",
                    row.transform,
                    ModMenuI18n.T(installed ? "gh_btn_update" : "gh_btn_install"),
                    installed ? ParchmentTheme.NeutralBtnNormal : ParchmentTheme.AmberNormal,
                    installed ? ParchmentTheme.NeutralBtnHover : ParchmentTheme.AmberHover,
                    installed ? ParchmentTheme.NeutralBtnPressed : ParchmentTheme.AmberPressed,
                    installed ? ParchmentTheme.InkDark : ParchmentTheme.CreamTitle,
                    15f,
                    () =>
                    {
                        if (_busy) return;
                        if (_urlInput != null) _urlInput.text = captured.RepoUrl;
                        StartInstall(captured.RepoUrl);
                    },
                    minWidth: 112f,
                    height: 38f);
            }
        }

        private void StartPreview(string rawUrl)
        {
            if (_busy) return;
            SetBusy(true);
            SetProgress(0.25f);
            SetStatus(ModMenuI18n.T("gh_status_checking"), ParchmentTheme.InkDark);

            Task.Run(async () =>
            {
                try
                {
                    var preview = await ModDownloader.FetchReleasePreviewAsync(rawUrl);
                    _mainThreadQueue.Enqueue(() =>
                    {
                        SetProgress(1f);
                        var msg = ModMenuI18n.T(
                            "gh_preview_fmt",
                            preview.Owner,
                            preview.Repo,
                            preview.TagName,
                            preview.AssetName,
                            ModDownloader.FormatBytes(preview.AssetSizeBytes));
                        SetStatus(msg, ParchmentTheme.SageNormal);
                        SetBusy(false);
                    });
                }
                catch (Exception ex)
                {
                    _mainThreadQueue.Enqueue(() =>
                    {
                        SetProgress(0f);
                        SetStatus(ex.Message, ParchmentTheme.CrimsonNormal);
                        SetBusy(false);
                    });
                }
            });
        }

        private void StartInstall(string rawUrl)
        {
            if (_busy) return;
            SetBusy(true);
            SetProgress(0.05f);
            SetStatus(ModMenuI18n.T("gh_status_checking"), ParchmentTheme.InkDark);

            Task.Run(async () =>
            {
                var result = await ModDownloader.InstallFromGitHubAsync(
                    rawUrl,
                    status => _mainThreadQueue.Enqueue(() => SetStatus(status, ParchmentTheme.InkDark)),
                    pct => _mainThreadQueue.Enqueue(() => SetProgress(pct)));

                _mainThreadQueue.Enqueue(() =>
                {
                    SetBusy(false);
                    if (result.Success)
                    {
                        SetProgress(1f);
                        SetStatus("[OK] " + result.Message, ParchmentTheme.SageNormal);
                        RefreshFeaturedList();
                        _onInstallCompleted?.Invoke();
                    }
                    else
                    {
                        SetProgress(0f);
                        SetStatus("[ERR] " + (result.Error ?? result.Message), ParchmentTheme.CrimsonNormal);
                    }
                });
            });
        }

        private void SetBusy(bool busy)
        {
            _busy = busy;
            if (_btnPreview != null) _btnPreview.interactable = !busy;
            if (_btnInstall != null) _btnInstall.interactable = !busy;
        }

        private void SetProgress(float value)
        {
            if (_progressFill == null) return;
            float clamped = Mathf.Clamp01(value);
            _progressFill.rectTransform.anchorMax = new Vector2(clamped, 1f);
            _progressFill.enabled = clamped > 0.005f;
        }

        private void SetStatus(string text, Color color)
        {
            if (_statusText == null) return;
            _statusText.text = text;
            _statusText.color = color;
        }
    }
}
