using System;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace ModMenu
{
    public sealed class HoverNotifier : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
    {
        public Action? OnEnter;
        public Action? OnExit;

        public void OnPointerEnter(PointerEventData eventData) => OnEnter?.Invoke();
        public void OnPointerExit(PointerEventData eventData) => OnExit?.Invoke();
    }

    /// <summary>
    /// Compact UGUI factory helpers tailored to DICEOMANCER's hand-drawn parchment theme.
    /// </summary>
    internal static class UiBuilder
    {
        public static RectTransform CreateRect(string name, Transform parent)
        {
            var go = new GameObject(name, typeof(RectTransform));
            var rt = go.GetComponent<RectTransform>();
            rt.SetParent(parent, false);
            rt.localScale = Vector3.one;
            return rt;
        }

        public static void Stretch(RectTransform rt, float left = 0, float bottom = 0, float right = 0, float top = 0)
        {
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = new Vector2(left, bottom);
            rt.offsetMax = new Vector2(-right, -top);
        }

        public static Image CreateImage(string name, Transform parent, Sprite? sprite, Color color, Image.Type imageType = Image.Type.Sliced)
        {
            var rt = CreateRect(name, parent);
            var img = rt.gameObject.AddComponent<Image>();
            img.sprite = sprite;
            img.color = color;
            img.type = sprite != null ? imageType : Image.Type.Simple;
            return img;
        }

        public static TextMeshProUGUI CreateText(
            string name,
            Transform parent,
            string content,
            float fontSize,
            Color color,
            TextAlignmentOptions align = TextAlignmentOptions.Left,
            FontStyles style = FontStyles.Normal,
            bool wrap = true)
        {
            var rt = CreateRect(name, parent);
            var tmp = rt.gameObject.AddComponent<TextMeshProUGUI>();
            if (ParchmentTheme.GameFont != null)
            {
                tmp.font = ParchmentTheme.GameFont;
            }
            tmp.text = content;
            tmp.fontSize = fontSize;
            tmp.color = color;
            tmp.alignment = align;
            tmp.fontStyle = style;
            tmp.textWrappingMode = wrap ? TextWrappingModes.Normal : TextWrappingModes.NoWrap;
            tmp.overflowMode = wrap ? TextOverflowModes.Overflow : TextOverflowModes.Ellipsis;
            tmp.raycastTarget = false;
            return tmp;
        }

        public static Button CreateButton(
            string name,
            Transform parent,
            string label,
            Color normalColor,
            Color hoverColor,
            Color pressedColor,
            Color textColor,
            float fontSize,
            Action onClick,
            Sprite? sprite = null,
            float minWidth = -1f,
            float height = 38f)
        {
            var img = CreateImage(name, parent, sprite ?? ParchmentTheme.ButtonSprite, Color.white, Image.Type.Sliced);
            var btn = img.gameObject.AddComponent<Button>();
            btn.targetGraphic = img;
            btn.transition = Selectable.Transition.ColorTint;
            btn.colors = new ColorBlock
            {
                normalColor = normalColor,
                highlightedColor = hoverColor,
                selectedColor = hoverColor,
                pressedColor = pressedColor,
                disabledColor = new Color(normalColor.r * 0.7f, normalColor.g * 0.7f, normalColor.b * 0.7f, 0.5f),
                colorMultiplier = 1f,
                fadeDuration = 0.08f
            };
            btn.onClick.AddListener(() => onClick());

            var le = img.gameObject.AddComponent<LayoutElement>();
            if (minWidth > 0)
            {
                le.minWidth = minWidth;
                le.preferredWidth = minWidth;
            }
            if (height > 0)
            {
                le.minHeight = height;
                le.preferredHeight = height;
                le.flexibleHeight = 0f;
            }

            var txt = CreateText("Label", img.transform, label, fontSize, textColor, TextAlignmentOptions.Center, FontStyles.Bold, false);
            Stretch(txt.rectTransform, 10, 2, 10, 2);

            return btn;
        }

        public static GameObject CreateBadge(Transform parent, string text, Color bgColor, Color textColor, float fontSize = 15f, float height = 26f)
        {
            var img = CreateImage("Badge_" + text, parent, ParchmentTheme.PillSprite, bgColor, Image.Type.Sliced);
            var hlg = img.gameObject.AddComponent<HorizontalLayoutGroup>();
            hlg.padding = new RectOffset(10, 10, 2, 2);
            hlg.childAlignment = TextAnchor.MiddleCenter;
            hlg.childControlWidth = true;
            hlg.childControlHeight = true;
            hlg.childForceExpandWidth = false;
            hlg.childForceExpandHeight = false;

            var csf = img.gameObject.AddComponent<ContentSizeFitter>();
            csf.horizontalFit = ContentSizeFitter.FitMode.PreferredSize;
            csf.verticalFit = ContentSizeFitter.FitMode.Unconstrained;

            var le = img.gameObject.AddComponent<LayoutElement>();
            le.minHeight = height;
            le.preferredHeight = height;

            CreateText("Text", img.transform, text, fontSize, textColor, TextAlignmentOptions.Center, FontStyles.Bold, false);
            return img.gameObject;
        }

        public static (ScrollRect scrollRect, RectTransform content) CreateScrollArea(string name, Transform parent, float spacing = 8f, RectOffset? padding = null)
        {
            var root = CreateRect(name, parent);
            var sr = root.gameObject.AddComponent<ScrollRect>();
            sr.horizontal = false;
            sr.vertical = true;
            sr.movementType = ScrollRect.MovementType.Clamped;
            sr.scrollSensitivity = 42f;

            // Viewport
            var vp = CreateRect("Viewport", root);
            Stretch(vp, 0, 0, 14, 0);
            vp.gameObject.AddComponent<RectMask2D>();
            var vpImg = vp.gameObject.AddComponent<Image>();
            vpImg.color = new Color(0, 0, 0, 0); // raycast catcher for wheel scroll anywhere inside viewport

            // Content
            var content = CreateRect("Content", vp);
            content.anchorMin = new Vector2(0f, 1f);
            content.anchorMax = new Vector2(1f, 1f);
            content.pivot = new Vector2(0.5f, 1f);
            content.anchoredPosition = Vector2.zero;
            content.sizeDelta = Vector2.zero;

            var vlg = content.gameObject.AddComponent<VerticalLayoutGroup>();
            vlg.spacing = spacing;
            vlg.padding = padding ?? new RectOffset(2, 6, 4, 8);
            vlg.childAlignment = TextAnchor.UpperCenter;
            vlg.childControlWidth = true;
            vlg.childControlHeight = true;
            vlg.childForceExpandWidth = true;
            vlg.childForceExpandHeight = false;

            var csf = content.gameObject.AddComponent<ContentSizeFitter>();
            csf.horizontalFit = ContentSizeFitter.FitMode.Unconstrained;
            csf.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            // Scrollbar
            var sbRt = CreateRect("Scrollbar", root);
            sbRt.anchorMin = new Vector2(1f, 0f);
            sbRt.anchorMax = new Vector2(1f, 1f);
            sbRt.pivot = new Vector2(1f, 0.5f);
            sbRt.sizeDelta = new Vector2(10f, 0f);
            sbRt.anchoredPosition = Vector2.zero;

            var sbBg = sbRt.gameObject.AddComponent<Image>();
            sbBg.sprite = ParchmentTheme.TrackSprite;
            sbBg.type = Image.Type.Sliced;
            sbBg.color = new Color(0.84f, 0.77f, 0.63f, 0.75f);

            var slideArea = CreateRect("SlidingArea", sbRt);
            Stretch(slideArea, 1, 2, 1, 2);

            var handle = CreateImage("Handle", slideArea, ParchmentTheme.PillSprite, ParchmentTheme.InkMuted, Image.Type.Sliced);
            Stretch(handle.rectTransform);

            var scrollbar = sbRt.gameObject.AddComponent<Scrollbar>();
            scrollbar.direction = Scrollbar.Direction.BottomToTop;
            scrollbar.handleRect = handle.rectTransform;
            scrollbar.targetGraphic = handle;

            sr.viewport = vp;
            sr.content = content;
            sr.verticalScrollbar = scrollbar;
            sr.verticalScrollbarVisibility = ScrollRect.ScrollbarVisibility.AutoHideAndExpandViewport;
            sr.verticalScrollbarSpacing = 4f;

            return (sr, content);
        }

        public static TMP_InputField CreateInputField(string name, Transform parent, string placeholder, float fontSize = 18f, float height = 42f)
        {
            var bg = CreateImage(name, parent, ParchmentTheme.InputSprite, Color.white, Image.Type.Sliced);
            var le = bg.gameObject.AddComponent<LayoutElement>();
            le.minHeight = height;
            le.preferredHeight = height;

            var textArea = CreateRect("TextArea", bg.transform);
            Stretch(textArea, 14, 4, 14, 4);
            textArea.gameObject.AddComponent<RectMask2D>();

            var ph = CreateText("Placeholder", textArea, placeholder, fontSize, ParchmentTheme.InkMuted, TextAlignmentOptions.MidlineLeft, FontStyles.Italic, false);
            Stretch(ph.rectTransform);

            var txt = CreateText("Text", textArea, "", fontSize, ParchmentTheme.InkDark, TextAlignmentOptions.MidlineLeft, FontStyles.Normal, false);
            Stretch(txt.rectTransform);

            var input = bg.gameObject.AddComponent<TMP_InputField>();
            input.textViewport = textArea;
            input.textComponent = txt;
            input.placeholder = ph;
            input.fontAsset = ParchmentTheme.GameFont;
            input.pointSize = fontSize;
            input.caretColor = ParchmentTheme.InkDark;
            input.caretWidth = 2;
            input.selectionColor = new Color(0.89f, 0.49f, 0.15f, 0.30f);
            input.customCaretColor = true;
            input.lineType = TMP_InputField.LineType.SingleLine;
            return input;
        }

        public static (Button button, Action<bool> setVisual) CreateToggleSwitch(
            string name,
            Transform parent,
            bool initial,
            string onLabel,
            string offLabel,
            Action<bool> onChanged,
            float width = 128f,
            float height = 38f)
        {
            bool state = initial;
            var bg = CreateImage(name, parent, ParchmentTheme.PillSprite, state ? ParchmentTheme.SageNormal : ParchmentTheme.InkMuted, Image.Type.Sliced);
            var le = bg.gameObject.AddComponent<LayoutElement>();
            le.minWidth = width;
            le.preferredWidth = width;
            le.minHeight = height;
            le.preferredHeight = height;

            var knob = CreateImage("Knob", bg.transform, ParchmentTheme.KnobSprite, Color.white, Image.Type.Simple);
            var knobRt = knob.rectTransform;
            knobRt.sizeDelta = new Vector2(height - 8f, height - 8f);

            var lbl = CreateText("StateText", bg.transform, "", 16f, ParchmentTheme.CreamTitle, TextAlignmentOptions.Center, FontStyles.Bold, false);

            void ApplyVisual(bool val)
            {
                state = val;
                bg.color = val ? ParchmentTheme.SageNormal : ParchmentTheme.InkMuted;
                lbl.text = val ? onLabel : offLabel;
                if (val)
                {
                    knobRt.anchorMin = new Vector2(1f, 0.5f);
                    knobRt.anchorMax = new Vector2(1f, 0.5f);
                    knobRt.pivot = new Vector2(1f, 0.5f);
                    knobRt.anchoredPosition = new Vector2(-4f, 0f);
                    Stretch(lbl.rectTransform, 8f, 0f, height + 2f, 0f);
                }
                else
                {
                    knobRt.anchorMin = new Vector2(0f, 0.5f);
                    knobRt.anchorMax = new Vector2(0f, 0.5f);
                    knobRt.pivot = new Vector2(0f, 0.5f);
                    knobRt.anchoredPosition = new Vector2(4f, 0f);
                    Stretch(lbl.rectTransform, height + 2f, 0f, 8f, 0f);
                }
            }

            ApplyVisual(initial);

            var btn = bg.gameObject.AddComponent<Button>();
            btn.targetGraphic = bg;
            btn.transition = Selectable.Transition.None;
            btn.onClick.AddListener(() =>
            {
                ApplyVisual(!state);
                onChanged(state);
            });

            return (btn, ApplyVisual);
        }

        public static Slider CreateParchmentSlider(string name, Transform parent, float min, float max, float value, Action<float> onChanged, float width = 230f)
        {
            var root = CreateRect(name, parent);
            var le = root.gameObject.AddComponent<LayoutElement>();
            le.minWidth = width;
            le.preferredWidth = width;
            le.minHeight = 32f;
            le.preferredHeight = 32f;

            var bg = CreateImage("Background", root, ParchmentTheme.TrackSprite, Color.white, Image.Type.Sliced);
            bg.rectTransform.anchorMin = new Vector2(0f, 0.5f);
            bg.rectTransform.anchorMax = new Vector2(1f, 0.5f);
            bg.rectTransform.sizeDelta = new Vector2(0f, 14f);
            bg.rectTransform.anchoredPosition = Vector2.zero;

            var fillArea = CreateRect("FillArea", root);
            fillArea.anchorMin = new Vector2(0f, 0.5f);
            fillArea.anchorMax = new Vector2(1f, 0.5f);
            fillArea.sizeDelta = new Vector2(-12f, 12f);
            fillArea.anchoredPosition = Vector2.zero;

            var fill = CreateImage("Fill", fillArea, ParchmentTheme.PillSprite, ParchmentTheme.AmberNormal, Image.Type.Sliced);
            fill.rectTransform.anchorMin = Vector2.zero;
            fill.rectTransform.anchorMax = Vector2.one;
            fill.rectTransform.sizeDelta = Vector2.zero;

            var handleArea = CreateRect("HandleSlideArea", root);
            Stretch(handleArea, 12, 0, 12, 0);

            var handle = CreateImage("Handle", handleArea, ParchmentTheme.KnobSprite, Color.white, Image.Type.Simple);
            handle.preserveAspect = true;
            handle.rectTransform.sizeDelta = new Vector2(26f, 26f);

            var slider = root.gameObject.AddComponent<Slider>();
            slider.minValue = min;
            slider.maxValue = max;
            slider.value = Mathf.Clamp(value, min, max);
            slider.fillRect = fill.rectTransform;
            slider.handleRect = handle.rectTransform;
            slider.targetGraphic = handle;
            slider.direction = Slider.Direction.LeftToRight;
            slider.onValueChanged.AddListener(v => onChanged(v));

            return slider;
        }
    }
}
