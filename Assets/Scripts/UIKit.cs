using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>Small helpers to build the game's screens from code (no prefabs needed).</summary>
public static class UIKit
{
    static Font font;
    public static Font Font => font != null ? font : (font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf"));

    public static readonly Color Gold = new Color(1f, 0.84f, 0.35f);
    public static readonly Color Cream = new Color(1f, 0.95f, 0.85f);
    public static readonly Color Dark = new Color(0.07f, 0.06f, 0.05f, 0.94f);

    public static Canvas Canvas(GameObject go, int order)
    {
        var canvas = go.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = order;
        var scaler = go.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, 1080);
        scaler.matchWidthOrHeight = 0.5f;
        go.AddComponent<GraphicRaycaster>();
        return canvas;
    }

    public static RectTransform Rect(string name, Transform parent)
    {
        var go = new GameObject(name, typeof(RectTransform));
        go.transform.SetParent(parent, false);
        return (RectTransform)go.transform;
    }

    public static Image Panel(string name, Transform parent, Color color, bool blocksClicks = false)
    {
        var r = Rect(name, parent);
        var img = r.gameObject.AddComponent<Image>();
        img.color = color;
        img.raycastTarget = blocksClicks;
        return img;
    }

    public static Text Label(string name, Transform parent, int size, Color color, FontStyle style = FontStyle.Normal, TextAnchor align = TextAnchor.UpperLeft)
    {
        var r = Rect(name, parent);
        var t = r.gameObject.AddComponent<Text>();
        t.font = Font; t.fontSize = size; t.color = color; t.fontStyle = style; t.alignment = align;
        t.horizontalOverflow = HorizontalWrapMode.Wrap; t.verticalOverflow = VerticalWrapMode.Overflow;
        t.raycastTarget = false;
        t.supportRichText = true;
        Stretch(r);
        return t;
    }

    /// <summary>A button. Every button plays the shared click sound (see Sfx.Button) unless clickSound is false.</summary>
    public static Button Button(string name, Transform parent, string text, Vector2 anchor, Vector2 pos, Vector2 size, Action onClick, int fontSize = 30, bool clickSound = true)
    {
        var img = Panel(name, parent, new Color(0.55f, 0.18f, 0.1f, 0.95f), true);
        Place(img.rectTransform, anchor, pos, size);
        var b = img.gameObject.AddComponent<Button>();
        var colors = b.colors;
        colors.highlightedColor = new Color(1.3f, 1.2f, 1.1f);
        colors.pressedColor = new Color(0.8f, 0.8f, 0.8f);
        b.colors = colors;
        b.onClick.AddListener(() =>
        {
            if (clickSound) Sfx.Button(); // played first, on a source that outlives the window
            onClick?.Invoke();
        });
        var t = Label("Text", img.transform, fontSize, Cream, FontStyle.Bold, TextAnchor.MiddleCenter);
        t.text = text;
        return b;
    }

    public static void Stretch(RectTransform r)
    {
        r.anchorMin = Vector2.zero; r.anchorMax = Vector2.one;
        r.offsetMin = r.offsetMax = Vector2.zero;
    }

    public static void Inset(RectTransform r, float left, float top, float right, float bottom)
    {
        r.anchorMin = Vector2.zero; r.anchorMax = Vector2.one;
        r.offsetMin = new Vector2(left, bottom);
        r.offsetMax = new Vector2(-right, -top);
    }

    public static void Place(RectTransform r, Vector2 anchor, Vector2 pos, Vector2 size)
    {
        r.anchorMin = r.anchorMax = anchor;
        r.pivot = new Vector2(0.5f, 0.5f);
        r.sizeDelta = size;
        r.anchoredPosition = pos;
    }

    /// <summary>Makes sure UI buttons work (an EventSystem with the new Input System module).</summary>
    public static void EnsureEventSystem()
    {
        var es = EventSystem.current != null ? EventSystem.current : UnityEngine.Object.FindAnyObjectByType<EventSystem>();
        if (es == null)
        {
            var go = new GameObject("EventSystem", typeof(EventSystem));
            UnityEngine.Object.DontDestroyOnLoad(go);
            es = go.GetComponent<EventSystem>();
        }
        foreach (var old in es.GetComponents<StandaloneInputModule>()) UnityEngine.Object.Destroy(old);
        var module = es.GetComponent<UnityEngine.InputSystem.UI.InputSystemUIInputModule>();
        if (module == null) module = es.gameObject.AddComponent<UnityEngine.InputSystem.UI.InputSystemUIInputModule>();
        // Added from code, the module starts with no input actions, so buttons would never get clicks.
        if (module.actionsAsset == null || module.point == null || module.point.action == null) module.AssignDefaultActions();
        if (!module.enabled) module.enabled = true;
    }

    public static Sprite ToSprite(Texture2D tex) =>
        tex == null ? null : Sprite.Create(tex, new UnityEngine.Rect(0, 0, tex.width, tex.height), new Vector2(0.5f, 0.5f), 100f);
}
