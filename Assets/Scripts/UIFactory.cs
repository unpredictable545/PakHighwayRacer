using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>
/// UIFactory.cs — builds every UI element from code (spec: "create all
/// buttons, panels, icons with code and basic shapes. No external images").
/// Uses TextMeshPro when its essential resources are imported, otherwise
/// falls back to legacy UI.Text so the game always renders text.
/// </summary>
public static class UIFactory
{
    static bool? _tmpAvailable;
    static Font _legacyFont;

    /// <summary>True once TMP Essentials have been imported (Window → TextMeshPro).</summary>
    public static bool TmpAvailable
    {
        get
        {
            if (_tmpAvailable == null)
            {
                try { _tmpAvailable = TMPro.TMP_Settings.instance != null; }
                catch { _tmpAvailable = false; }
            }
            return _tmpAvailable.Value;
        }
    }

    static Font LegacyFont
    {
        get
        {
            if (_legacyFont == null)
            {
                try { _legacyFont = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf"); }
                catch { }
                if (_legacyFont == null)
                {
                    try { _legacyFont = Resources.GetBuiltinResource<Font>("Arial.ttf"); }
                    catch { }
                }
            }
            return _legacyFont;
        }
    }

    // ───────────────────────── Canvas ─────────────────────────

    public static Canvas CreateCanvas(string name = "Canvas")
    {
        var go = new GameObject(name, typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        var canvas = go.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 0;

        var scaler = go.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.matchWidthOrHeight = 0.5f;

        // EventSystem drives all Button clicks.
        if (UnityEngine.Object.FindObjectOfType<EventSystem>() == null)
            new GameObject("EventSystem", typeof(EventSystem), typeof(StandaloneInputModule));

        return canvas;
    }

    // ───────────────────────── Primitives ─────────────────────────

    /// <summary>Full-stretch panel with a solid colour (semi-transparent allowed).</summary>
    public static GameObject Panel(Transform parent, string name, Color color)
    {
        var go = new GameObject(name, typeof(RectTransform), typeof(Image));
        go.transform.SetParent(parent, false);
        var rt = go.GetComponent<RectTransform>();
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = Vector2.zero;
        rt.offsetMax = Vector2.zero;
        var img = go.GetComponent<Image>();
        img.color = color;
        img.raycastTarget = true; // blocks clicks to things behind
        return go;
    }

    /// <summary>Simple coloured rectangle (icons, bars, swatches).</summary>
    public static Image Rect(Transform parent, string name, Vector2 anchor, Vector2 pos, Vector2 size, Color color)
    {
        var go = new GameObject(name, typeof(RectTransform), typeof(Image));
        go.transform.SetParent(parent, false);
        Place(go.GetComponent<RectTransform>(), anchor, pos, size);
        var img = go.GetComponent<Image>();
        img.color = color;
        img.raycastTarget = false;
        return img;
    }

    /// <summary>
    /// Text label. Uses TMP when available, else legacy Text.
    /// Returns the component so callers can update .text later (cast to
    /// TMPro.TMP_Text or UnityEngine.UI.Text, or use SetText()).
    /// </summary>
    public static Component Label(Transform parent, string text, float fontSize, Color color,
        TextAnchor alignment, Vector2 anchor, Vector2 pos, Vector2 size, bool bold = false)
    {
        if (TmpAvailable)
        {
            var go = new GameObject("Label", typeof(RectTransform));
            go.transform.SetParent(parent, false);
            Place(go.GetComponent<RectTransform>(), anchor, pos, size);
            var tmp = go.AddComponent<TMPro.TextMeshProUGUI>();
            tmp.text = text;
            tmp.fontSize = fontSize;
            tmp.color = color;
            tmp.alignment = ToTmpAlignment(alignment);
            tmp.fontStyle = bold ? TMPro.FontStyles.Bold : TMPro.FontStyles.Normal;
            tmp.enableWordWrapping = true;
            tmp.overflowMode = TMPro.TextOverflowModes.Overflow;
            tmp.raycastTarget = false;
            return tmp;
        }
        else
        {
            var go = new GameObject("Label", typeof(RectTransform));
            go.transform.SetParent(parent, false);
            Place(go.GetComponent<RectTransform>(), anchor, pos, size);
            var txt = go.AddComponent<Text>();
            txt.text = text;
            txt.fontSize = Mathf.RoundToInt(fontSize);
            txt.color = color;
            txt.alignment = alignment;
            txt.font = LegacyFont;
            txt.fontStyle = bold ? FontStyle.Bold : FontStyle.Normal;
            txt.horizontalOverflow = HorizontalWrapMode.Overflow;
            txt.verticalOverflow = VerticalWrapMode.Overflow;
            txt.raycastTarget = false;
            return txt;
        }
    }

    /// <summary>Update any label created by Label().</summary>
    public static void SetText(Component label, string text)
    {
        var tmp = label as TMPro.TMP_Text;
        if (tmp != null) { tmp.text = text; return; }
        var txt = label as Text;
        if (txt != null) txt.text = text;
    }

    /// <summary>Button with a solid colour + centred label. Click plays a procedural blip.</summary>
    public static Button Button(Transform parent, string name, string label,
        Vector2 anchor, Vector2 pos, Vector2 size, Color bg, Action onClick, float fontSize = 34f)
    {
        var go = new GameObject(name, typeof(RectTransform), typeof(Image), typeof(Button));
        go.transform.SetParent(parent, false);
        Place(go.GetComponent<RectTransform>(), anchor, pos, size);

        var img = go.GetComponent<Image>();
        img.color = bg;

        var btn = go.GetComponent<Button>();
        var colors = btn.colors;
        colors.normalColor = Color.white;
        colors.highlightedColor = new Color(1f, 1f, 1f, 0.92f);
        colors.pressedColor = new Color(0.75f, 0.75f, 0.75f, 1f);
        colors.selectedColor = Color.white;
        btn.colors = colors;
        btn.targetGraphic = img;
        btn.onClick.AddListener(() =>
        {
            EngineSound.PlayClick();
            if (onClick != null) onClick();
        });

        // Label child fills the button.
        var lbl = Label(go.transform, label, fontSize, Color.white, TextAnchor.MiddleCenter,
            new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero, bold: true);
        var lblRt = (RectTransform)lbl.transform;
        lblRt.anchorMin = Vector2.zero;
        lblRt.anchorMax = Vector2.one;
        lblRt.offsetMin = Vector2.zero;
        lblRt.offsetMax = Vector2.zero;

        return btn;
    }

    /// <summary>Button whose label can be refreshed later (returns label too).</summary>
    public static void ButtonWithLabel(Transform parent, string name, string label,
        Vector2 anchor, Vector2 pos, Vector2 size, Color bg, Action onClick, float fontSize,
        out Button button, out Component labelComponent)
    {
        button = Button(parent, name, label, anchor, pos, size, bg, onClick, fontSize);
        labelComponent = button.GetComponentInChildren<Text>() as Component
                         ?? (Component)button.GetComponentInChildren<TMPro.TMP_Text>();
        // GetComponentInChildren<Text> misses TMP labels — fetch generically:
        if (labelComponent == null)
        {
            var tmps = button.GetComponentsInChildren<TMPro.TMP_Text>(true);
            if (tmps.Length > 0) labelComponent = tmps[0];
        }
        if (labelComponent == null)
        {
            var texts = button.GetComponentsInChildren<Text>(true);
            if (texts.Length > 0) labelComponent = texts[0];
        }
    }

    // ───────────────────────── Layout helpers ─────────────────────────

    public static void Place(RectTransform rt, Vector2 anchor, Vector2 pos, Vector2 size)
    {
        rt.anchorMin = anchor;
        rt.anchorMax = anchor;
        rt.pivot = anchor;
        rt.anchoredPosition = pos;
        rt.sizeDelta = size;
    }

    static TMPro.TextAlignmentOptions ToTmpAlignment(TextAnchor anchor)
    {
        switch (anchor)
        {
            case TextAnchor.UpperLeft: return TMPro.TextAlignmentOptions.TopLeft;
            case TextAnchor.UpperCenter: return TMPro.TextAlignmentOptions.Top;
            case TextAnchor.UpperRight: return TMPro.TextAlignmentOptions.TopRight;
            case TextAnchor.MiddleLeft: return TMPro.TextAlignmentOptions.MidlineLeft;
            case TextAnchor.MiddleRight: return TMPro.TextAlignmentOptions.MidlineRight;
            case TextAnchor.LowerLeft: return TMPro.TextAlignmentOptions.BottomLeft;
            case TextAnchor.LowerCenter: return TMPro.TextAlignmentOptions.Bottom;
            case TextAnchor.LowerRight: return TMPro.TextAlignmentOptions.BottomRight;
            default: return TMPro.TextAlignmentOptions.Center;
        }
    }
}
