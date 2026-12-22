using System;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

/// <summary>
/// Full-screen pop-up for texts, pictures and books: a title, an optional picture and one or
/// more pages the player flips through (arrows / A D / buttons). Esc or the X closes it.
///   PopupUI.Instance.Show("Title", new[] { "page 1", "page 2" }, picture, onClosed);
/// </summary>
public class PopupUI : MonoBehaviour
{
    public enum Style { Card, Paper }

    public static PopupUI Instance { get; private set; }
    public bool IsOpen => root != null && root.activeSelf;

    GameObject root;
    Image window, picture;
    Text title, body, pageLabel;
    Button prev, next, close, action;
    Text actionText;
    Func<string> actionLabel;
    Action actionClick;
    string[] pages;
    int page;
    Action onClosed;
    int openedFrame;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Create() { if (Instance == null) new GameObject("PopupUI").AddComponent<PopupUI>(); }

    void Awake()
    {
        if (Instance != null && Instance != this) { Destroy(gameObject); return; }
        Instance = this;
        DontDestroyOnLoad(gameObject);
        UIKit.Canvas(gameObject, 200);
        root = UIKit.Rect("Root", transform).gameObject;
        UIKit.Stretch((RectTransform)root.transform);
        var dim = UIKit.Panel("Dim", root.transform, new Color(0, 0, 0, 0.6f), true);
        UIKit.Stretch(dim.rectTransform);
        window = UIKit.Panel("Window", root.transform, UIKit.Dark, true);
        UIKit.Place(window.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0, 20), new Vector2(1500, 860));
        title = UIKit.Label("Title", window.transform, 44, UIKit.Gold, FontStyle.Bold, TextAnchor.UpperCenter);
        UIKit.Inset(title.rectTransform, 60, 34, 60, 760);
        picture = UIKit.Panel("Picture", window.transform, Color.white);
        picture.preserveAspect = true;
        body = UIKit.Label("Body", window.transform, 30, Color.white, FontStyle.Normal, TextAnchor.UpperLeft);
        body.lineSpacing = 1.15f;
        pageLabel = UIKit.Label("Page", window.transform, 22, new Color(1, 1, 1, 0.6f), FontStyle.Normal, TextAnchor.LowerCenter);
        UIKit.Inset(pageLabel.rectTransform, 0, 780, 0, 40);
        prev = UIKit.Button("Prev", window.transform, "<  Back", new Vector2(0, 0), new Vector2(160, 55), new Vector2(220, 64), () => Flip(-1));
        next = UIKit.Button("Next", window.transform, "Next  >", new Vector2(1, 0), new Vector2(-160, 55), new Vector2(220, 64), () => Flip(1));
        close = UIKit.Button("Close", window.transform, "X", new Vector2(1, 1), new Vector2(-40, -40), new Vector2(56, 56), Close, 30);
        action = UIKit.Button("Action", window.transform, "", new Vector2(0.5f, 0), new Vector2(0, 108), new Vector2(420, 56), () =>
        {
            actionClick?.Invoke();
            if (actionLabel != null) actionText.text = actionLabel();
        });
        actionText = action.GetComponentInChildren<Text>();
        action.gameObject.SetActive(false);
        root.SetActive(false);
    }

    /// <summary>Adds a button at the bottom of the open pop-up (e.g. "Turn the music off"); its label refreshes after each click.</summary>
    public void SetAction(Func<string> label, Action onClick)
    {
        actionLabel = label; actionClick = onClick;
        actionText.text = label();
        action.gameObject.SetActive(true);
    }

    public void Show(string heading, string[] newPages, Sprite image = null, Action closed = null, Style style = Style.Card)
    {
        UIKit.EnsureEventSystem();
        if (!IsOpen) GameState.OpenWindow();
        pages = newPages != null && newPages.Length > 0 ? newPages : new[] { "" };
        action.gameObject.SetActive(false); actionLabel = null; actionClick = null;
        page = 0;
        onClosed = closed;
        openedFrame = Time.frameCount;
        title.text = heading;
        bool paper = style == Style.Paper;
        window.color = paper ? new Color(0.93f, 0.89f, 0.8f, 0.98f) : UIKit.Dark;
        body.color = paper ? new Color(0.18f, 0.13f, 0.1f) : Color.white;
        body.fontStyle = paper ? FontStyle.Italic : FontStyle.Normal;
        title.color = paper ? new Color(0.45f, 0.15f, 0.1f) : UIKit.Gold;
        picture.gameObject.SetActive(image != null);
        if (image != null)
        {
            picture.sprite = image;
            // Picture on the left, text on the right (or the picture alone if there is no text).
            bool textToo = !string.IsNullOrEmpty(string.Concat(pages).Trim());
            if (textToo)
            {
                UIKit.Inset(picture.rectTransform, 60, 120, 820, 120);
                UIKit.Inset(body.rectTransform, 740, 130, 60, 130);
            }
            else UIKit.Inset(picture.rectTransform, 60, 110, 60, 110);
        }
        else UIKit.Inset(body.rectTransform, 90, 130, 90, 130);
        root.SetActive(true);
        Refresh();
    }

    void Flip(int dir)
    {
        int p = Mathf.Clamp(page + dir, 0, pages.Length - 1);
        if (p == page) { if (dir > 0 && page == pages.Length - 1) Close(); return; }
        page = p;
        Refresh();
    }

    void Refresh()
    {
        body.text = pages[page];
        bool many = pages.Length > 1;
        pageLabel.text = many ? $"{page + 1} / {pages.Length}" : "";
        prev.gameObject.SetActive(many && page > 0);
        next.gameObject.SetActive(true);
        next.GetComponentInChildren<Text>().text = page < pages.Length - 1 ? "Next  >" : "Close";
    }

    public void Close()
    {
        if (!IsOpen) return;
        root.SetActive(false);
        GameState.CloseWindow();
        var done = onClosed; onClosed = null;
        done?.Invoke();
    }

    void Update()
    {
        if (!IsOpen || Time.frameCount <= openedFrame) return;
        var kb = Keyboard.current;
        if (kb == null) return;
        if (kb.escapeKey.wasPressedThisFrame) Close();
        else if (kb.rightArrowKey.wasPressedThisFrame || kb.dKey.wasPressedThisFrame || kb.spaceKey.wasPressedThisFrame || kb.enterKey.wasPressedThisFrame || kb.eKey.wasPressedThisFrame) Flip(1);
        else if (kb.leftArrowKey.wasPressedThisFrame || kb.aKey.wasPressedThisFrame) Flip(-1);
    }
}
