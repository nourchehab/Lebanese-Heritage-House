using System;
using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

// =====================================================================
// Calendar: widen it, then flip the months. April 1975 matters once you've read the book.
// =====================================================================
public class CalendarUI : MinigameWindow
{
    public static CalendarUI Instance { get; private set; }
    static readonly string[] Months = { "JANUARY", "FEBRUARY", "MARCH", "APRIL", "MAY", "JUNE", "JULY", "AUGUST", "SEPTEMBER", "OCTOBER", "NOVEMBER", "DECEMBER" };
    int month = 9, year = 1974;   // starts on October 1974
    Text yearText, monthText, grid;
    Image page;
    Action onApril;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Create() { if (Instance == null) new GameObject("CalendarUI").AddComponent<CalendarUI>(); }

    void Awake()
    {
        if (Instance != null && Instance != this) { Destroy(gameObject); return; }
        Instance = this;
        BuildWindow("", new Vector2(900, 980));
        window.color = new Color(0, 0, 0, 0);
        page = UIKit.Panel("Page", window.transform, new Color(0.93f, 0.89f, 0.8f), true);
        UIKit.Place(page.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0, 40), new Vector2(620, 800));
        var header = UIKit.Panel("Header", page.transform, new Color(0.59f, 0.12f, 0.11f));
        header.rectTransform.anchorMin = new Vector2(0, 1); header.rectTransform.anchorMax = new Vector2(1, 1);
        header.rectTransform.offsetMin = new Vector2(0, -120); header.rectTransform.offsetMax = Vector2.zero;
        yearText = UIKit.Label("Year", header.transform, 70, new Color(0.98f, 0.94f, 0.86f), FontStyle.Bold, TextAnchor.MiddleCenter);
        monthText = UIKit.Label("Month", page.transform, 52, new Color(0.24f, 0.16f, 0.12f), FontStyle.Bold, TextAnchor.UpperCenter);
        UIKit.Inset(monthText.rectTransform, 0, 140, 0, 560);
        grid = UIKit.Label("Days", page.transform, 32, new Color(0.18f, 0.13f, 0.1f), FontStyle.Normal, TextAnchor.UpperCenter);
        grid.font = Font.CreateDynamicFontFromOSFont("Courier New", 32) ?? UIKit.Font;
        UIKit.Inset(grid.rectTransform, 20, 230, 20, 20);
        UIKit.Button("Prev", window.transform, "<", new Vector2(0.5f, 0.5f), new Vector2(-400, 40), new Vector2(90, 90), () => Flip(-1), 44, clickSound: false);
        UIKit.Button("Next", window.transform, ">", new Vector2(0.5f, 0.5f), new Vector2(400, 40), new Vector2(90, 90), () => Flip(1), 44, clickSound: false);
        status.color = UIKit.Cream;
    }

    public void Open(Action reachedApril1975)
    {
        onApril = reachedApril1975;
        if (!GameState.CivilWarSeen) { month = 9; year = 1974; } // always start from the page on the wall
        status.text = "Click the arrows (or use A / D) to flip the pages.";
        OpenWindow(null);
        Refresh();
    }

    protected override void Update()
    {
        base.Update();
        if (!IsOpen || aprilRunning) return;
        var kb = Keyboard.current;
        if (kb == null) return;
        if (kb.dKey.wasPressedThisFrame || kb.rightArrowKey.wasPressedThisFrame) Flip(1);
        if (kb.aKey.wasPressedThisFrame || kb.leftArrowKey.wasPressedThisFrame) Flip(-1);
    }

    void Flip(int dir)
    {
        if (aprilRunning) return;
        Sfx.Play("page", SfxSettings.I.page); // page turns play only "page", not the button click
        month += dir;
        if (month > 11) { month = 0; year++; }
        if (month < 0) { month = 11; year--; }
        StartCoroutine(FlipAnim());
        Refresh();
        if (year == 1975 && month == 3)
        {
            // The civil war film plays the first time the calendar reaches April 1975 after the
            // book has been read; before that April only gives a hint, and afterwards just the text.
            if (GameState.CivilWarSeen) status.text = GameTexts.CalendarAfter;
            else if (!GameState.BookRead) status.text = GameTexts.CalendarNotYet;
            else if (!aprilRunning) StartCoroutine(April());
        }
        else status.text = "Click the arrows (or use A / D) to flip the pages.";
    }

    IEnumerator FlipAnim()
    {
        var r = page.rectTransform;
        for (float t = 0; t < 0.18f; t += Time.unscaledDeltaTime) { r.localScale = new Vector3(1f, 1f - 0.15f * Mathf.Sin(t / 0.18f * Mathf.PI), 1f); yield return null; }
        r.localScale = Vector3.one;
    }

    bool aprilRunning;

    IEnumerator April()
    {
        aprilRunning = true;
        status.text = "<color=#FFD86B><b>13 April 1975.</b></color>";
        yield return new WaitForSecondsRealtime(1.6f);
        aprilRunning = false;
        var cb = onApril; onApril = null;
        Close(false);
        cb?.Invoke();
    }

    void Refresh()
    {
        yearText.text = year.ToString();
        monthText.text = Months[month];
        var first = new DateTime(year, month + 1, 1);
        int offset = ((int)first.DayOfWeek + 6) % 7; // Monday first
        int days = DateTime.DaysInMonth(year, month + 1);
        var sb = new System.Text.StringBuilder("Mo Tu We Th Fr Sa Su\n");
        int col = 0;
        for (int i = 0; i < offset; i++) { sb.Append("   "); col++; }
        for (int d = 1; d <= days; d++)
        {
            string s = d.ToString().PadLeft(2);
            if (year == 1975 && month == 3 && d == 13) s = "<color=#b0201c><b>" + s + "</b></color>";
            sb.Append(s).Append(' ');
            if (++col == 7) { sb.Append('\n'); col = 0; }
        }
        grid.text = sb.ToString();
    }
}
