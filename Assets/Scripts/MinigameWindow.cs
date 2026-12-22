using System;
using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

/// <summary>Base for the full-screen mini-games: a dark window with a title, Esc to leave.</summary>
public abstract class MinigameWindow : MonoBehaviour
{
    protected GameObject root;
    protected Image window;
    protected Text title, status;
    protected Action onWon;
    public bool IsOpen => root != null && root.activeSelf;
    int openedFrame;

    protected void BuildWindow(string heading, Vector2 size)
    {
        DontDestroyOnLoad(gameObject);
        UIKit.Canvas(gameObject, 210);
        root = UIKit.Rect("Root", transform).gameObject;
        UIKit.Stretch((RectTransform)root.transform);
        UIKit.Stretch(UIKit.Panel("Dim", root.transform, new Color(0, 0, 0, 0.65f), true).rectTransform);
        window = UIKit.Panel("Window", root.transform, UIKit.Dark, true);
        UIKit.Place(window.rectTransform, new Vector2(0.5f, 0.5f), Vector2.zero, size);
        title = UIKit.Label("Title", window.transform, 42, UIKit.Gold, FontStyle.Bold, TextAnchor.UpperCenter);
        UIKit.Inset(title.rectTransform, 40, 28, 40, size.y - 90);
        title.text = heading;
        status = UIKit.Label("Status", window.transform, 28, Color.white, FontStyle.Normal, TextAnchor.LowerCenter);
        UIKit.Inset(status.rectTransform, 60, size.y - 170, 60, 30);
        UIKit.Button("Close", window.transform, "X", new Vector2(1, 1), new Vector2(-40, -40), new Vector2(56, 56), () => Close(false));
        root.SetActive(false);
    }

    protected void OpenWindow(Action won)
    {
        UIKit.EnsureEventSystem();
        onWon = won;
        openedFrame = Time.frameCount;
        root.SetActive(true);
        GameState.OpenWindow();
    }

    /// <summary>True once the game has been beaten: closing the window then still counts as a win.</summary>
    protected bool finished;

    /// <summary>Editor test key F11: wins the mini-game (a puzzle with levels wins the current level).</summary>
    protected virtual void DebugWin() => Close(true);

    protected void Close(bool won)
    {
        if (!IsOpen) return;
        won |= finished;
        finished = false;
        root.SetActive(false);
        GameState.CloseWindow();
        if (won) { var w = onWon; onWon = null; w?.Invoke(); }
    }

    protected virtual void Update()
    {
        if (!IsOpen || Time.frameCount <= openedFrame) return;
        var kb = Keyboard.current;
        if (kb != null && kb.escapeKey.wasPressedThisFrame) Close(false);
#if UNITY_EDITOR
        if (kb != null && kb.f11Key.wasPressedThisFrame) DebugWin(); // editor test: count the mini-game (or level) as won
#endif
    }
}
