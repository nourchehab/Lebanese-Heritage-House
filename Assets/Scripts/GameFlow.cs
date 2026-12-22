using System;
using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// Runs "The Key of Assem Salam" from start to finish: the title screen, the one-hour countdown
/// (starts when the guardian finishes talking; at 0:00 the game is over), the objective at the
/// top-left, the pause menu (Esc), fades between rooms and the win / time's-up screens.
/// Creates itself when the game starts.
/// </summary>
public class GameFlow : MonoBehaviour
{
    public static GameFlow Instance { get; private set; }

    /// <summary>Length of the countdown in real seconds (Assets/Resources/GameSettings, 60 minutes by default).</summary>
    public static float HourSeconds => GameSettings.I.timeLimitMinutes * 60f;
    int lastWarning = int.MaxValue;

    enum State { Title, Playing, Paused, Won, Lost }
    State state = State.Title;
    public bool MenuOpen => state != State.Playing;
    /// <summary>Seconds since the title screen closed (0 while on the title).</summary>
    public float PlayingTime => state == State.Title ? 0f : Time.time - startTime;
    float startTime;

    bool clockRunning;
    float timeLeft;
    float hintTimer;
    static bool skipTitle;

    GameObject titleScreen, pauseScreen, endScreen, hudPanel;
    Text clockText, objectiveText, hintText, endTitle, endBody;
    Image fade;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Create() { if (Instance == null) new GameObject("GameFlow").AddComponent<GameFlow>(); }

    void Awake()
    {
        if (Instance != null && Instance != this) { Destroy(gameObject); return; }
        Instance = this;
        DontDestroyOnLoad(gameObject);
        timeLeft = HourSeconds;
        Build();
        Time.timeScale = 1f;
        SceneManager.sceneLoaded += OnSceneLoaded;
        if (skipTitle) { skipTitle = false; StartGame(); } else ShowTitle();
    }

    void OnDestroy()
    {
        SceneManager.sceneLoaded -= OnSceneLoaded;
        if (Instance == this) Instance = null;
    }

    void OnSceneLoaded(Scene s, LoadSceneMode m)
    {
        if (!skipTitle) return;
        skipTitle = false;
        endScreen.SetActive(false);
        pauseScreen.SetActive(false);
        fade.color = new Color(0, 0, 0, 1);
        StartGame();
    }

    // ------------------------------------------------------------------ flow

    void ShowTitle()
    {
        state = State.Title;
        titleScreen.SetActive(true);
        hudPanel.SetActive(false);
        LockPlayer(true);
    }

    void StartGame()
    {
        state = State.Playing;
        startTime = Time.time;
        titleScreen.SetActive(false);
        hudPanel.SetActive(true);
        LockPlayer(false);
        StartCoroutine(Fade(1f, 0f, 1.2f));
    }

    /// <summary>The guardian finished: the hour starts and the list of objects appears.</summary>
    public void OnGuardFinished()
    {
        GameState.GuardDone = true;
        clockRunning = true;
        timeLeft = HourSeconds;
        lastWarning = int.MaxValue;
        ItemBar.Instance?.SetVisible(true);
        int mins = Mathf.RoundToInt(HourSeconds / 60f);
        ShowHint(mins == 60 ? "The clock is ticking: one hour to find the key." : $"The clock is ticking: {mins} minutes to find the key.");
    }

    public void Win()
    {
        if (state == State.Won || state == State.Lost) return;
        clockRunning = false;
        state = State.Won;
        int minutes = Mathf.FloorToInt(timeLeft / 60f);
        float used = HourSeconds - timeLeft;
        endTitle.text = "YOU FOUND THE KEY!";
        endTitle.color = UIKit.Gold;
        endBody.text =
            $"<size=34><b>All {ItemBar.ObjectCount} hidden objects found, in {Mathf.FloorToInt(used / 60f)}:{Mathf.FloorToInt(used % 60f):00}" +
            $" with {minutes} minute{(minutes == 1 ? "" : "s")} to spare.</b></size>\n" +
            "The key of Assem Salam is yours, and no one knows.\n\n" +
            "Assem Salam (1924-2012) kept this house on purpose while concrete towers went up around it.\n" +
            "<i>\"What is the use of preserving my house if the community around it is not preserved?\"</i>\n\n" +
            "Today the house stands abandoned.\n\n" +
            "[R] play again     [Q] quit";
        Sfx.Play("victory", 1f);
        StartCoroutine(ShowEnd(new Color(0.10f, 0.07f, 0.04f, 1f), true));
    }

    void Lose()
    {
        if (state == State.Won || state == State.Lost) return;
        clockRunning = false;
        state = State.Lost;
        endTitle.text = "THE HOUR IS OVER";
        endTitle.color = new Color(0.95f, 0.45f, 0.35f);
        int n = ItemBar.Instance != null ? ItemBar.Instance.FoundCount : 0;
        endBody.text =
            "Footsteps in the courtyard... the guardian is back, and your hour is up.\n" +
            "The key of Assem Salam stays hidden in the house.\n\n" +
            $"You found {n} of {ItemBar.ObjectCount} hidden objects.\n\n" +
            "GAME OVER\n\n[R] try again     [Q] quit";
        StartCoroutine(ShowEnd(new Color(0.02f, 0.02f, 0.03f, 1f), false));
    }

    IEnumerator ShowEnd(Color fadeColor, bool won)
    {
        LockPlayer(true);
        hudPanel.SetActive(false);
        ItemBar.Instance?.SetVisible(false);
        fade.color = new Color(fadeColor.r, fadeColor.g, fadeColor.b, 0f);
        yield return Fade(0f, won ? 0.97f : 0.94f, won ? 1.0f : 1.5f);
        endScreen.SetActive(true);
        endBody.color = won ? UIKit.Cream : new Color(0.9f, 0.9f, 0.9f);
        winKey.gameObject.SetActive(won);
        if (won) StartCoroutine(Celebrate());
    }

    // The win screen: the key spins in, the title pops, confetti falls.
    Image winKey;
    readonly System.Collections.Generic.List<RectTransform> confetti = new System.Collections.Generic.List<RectTransform>();

    IEnumerator Celebrate()
    {
        var area = (RectTransform)endScreen.transform;
        foreach (var c in confetti) if (c != null) Destroy(c.gameObject);
        confetti.Clear();
        Color[] colours = { UIKit.Gold, new Color(0.85f, 0.25f, 0.2f), UIKit.Cream, new Color(0.3f, 0.7f, 0.4f), new Color(1f, 0.65f, 0.2f) };
        var speed = new System.Collections.Generic.List<Vector3>();
        for (int i = 0; i < 140; i++)
        {
            var p = UIKit.Panel("Confetti", area, colours[i % colours.Length]).rectTransform;
            p.SetAsFirstSibling(); // behind the text
            p.anchorMin = p.anchorMax = new Vector2(UnityEngine.Random.value, 1f);
            p.sizeDelta = new Vector2(UnityEngine.Random.Range(10f, 18f), UnityEngine.Random.Range(18f, 30f));
            p.anchoredPosition = new Vector2(0, UnityEngine.Random.Range(20f, 900f));
            confetti.Add(p);
            speed.Add(new Vector3(UnityEngine.Random.Range(-60f, 60f), UnityEngine.Random.Range(160f, 320f), UnityEngine.Random.Range(-360f, 360f)));
        }
        float t = 0f;
        while (state == State.Won && endScreen.activeSelf)
        {
            float dt = Time.unscaledDeltaTime;
            t += dt;
            // title pop and key spin-in during the first second
            float pop = t < 0.6f ? Mathf.Lerp(0.3f, 1.12f, t / 0.6f) : Mathf.Lerp(1.12f, 1f, Mathf.Clamp01((t - 0.6f) / 0.3f));
            endTitle.rectTransform.localScale = Vector3.one * (pop * (1f + 0.02f * Mathf.Sin(t * 3f)));
            float k = Mathf.Clamp01(t / 1.2f);
            winKey.rectTransform.localEulerAngles = new Vector3(0, (1f - k) * 720f, Mathf.Sin(t * 2f) * 6f);
            winKey.rectTransform.localScale = Vector3.one * Mathf.SmoothStep(0.2f, 1f, k);
            for (int i = 0; i < confetti.Count; i++)
            {
                var c = confetti[i]; var v = speed[i];
                c.anchoredPosition += new Vector2(v.x + Mathf.Sin(t * 2f + i) * 40f, -v.y) * dt;
                c.localEulerAngles += new Vector3(0, 0, v.z * dt);
                if (c.anchoredPosition.y < -1150f) c.anchoredPosition = new Vector2(0, UnityEngine.Random.Range(20f, 120f));
            }
            yield return null;
        }
    }

    void Pause(bool pause)
    {
        if (pause && state != State.Playing) return;
        if (!pause && state != State.Paused) return;
        state = pause ? State.Paused : State.Playing;
        pauseScreen.SetActive(pause);
        Time.timeScale = pause ? 0f : 1f;
        AudioListener.pause = pause;
        LockPlayer(pause);
    }

    void Restart()
    {
        Time.timeScale = 1f;
        AudioListener.pause = false;
        skipTitle = true;
        clockRunning = false;
        timeLeft = HourSeconds;
        lastWarning = int.MaxValue;
        clueSlot = -1;
        StopAllCoroutines();
        GameState.ResetAll();
        OculusPuzzle.Instance?.ResetLevels();
        ItemBar.Instance?.ResetAll();
        ItemBar.Instance?.SetVisible(false);
        SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
    }

    static void Quit()
    {
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }

    void LockPlayer(bool locked)
    {
        if (FirstPersonController.Instance != null) FirstPersonController.Instance.InputLocked = locked || GameState.UIOpen;
        FirstPersonController.SetCursorCaptured(!locked && !GameState.UIOpen);
    }

    /// <summary>Fade to black, run the action (e.g. move the player), fade back in.</summary>
    public void FadeThrough(Action middle)
    {
        StartCoroutine(FadeThroughRoutine(middle));
    }

    IEnumerator FadeThroughRoutine(Action middle)
    {
        fade.color = new Color(0, 0, 0, 0);
        yield return Fade(0f, 1f, 0.25f);
        middle?.Invoke();
        yield return Fade(1f, 0f, 0.35f);
    }

    // ------------------------------------------------------------------ update

    void Update()
    {
        var kb = Keyboard.current; var mouse = Mouse.current;
        switch (state)
        {
            case State.Title:
                if ((kb != null && (kb.enterKey.wasPressedThisFrame || kb.spaceKey.wasPressedThisFrame)) || (mouse != null && mouse.leftButton.wasPressedThisFrame))
                    StartGame();
                break;
            case State.Playing:
                if (kb != null && kb.escapeKey.wasPressedThisFrame && !GameState.UIOpen && Time.frameCount != GameState.LastCloseFrame && !(GameHUD.Instance != null && GameHUD.Instance.DialogueOpen)) { Pause(true); break; }
#if UNITY_EDITOR
                if (kb != null && kb.f9Key.wasPressedThisFrame && clockRunning) timeLeft = Mathf.Min(timeLeft, 5f); // test: jump to the last seconds
                if (kb != null) DebugJumps(kb);
#endif
                if (clockRunning)
                {
                    timeLeft -= Time.deltaTime * GameSettings.I.ClockSpeed; // the in-game hour lasts GameSettings.realMinutes
                    if (timeLeft <= 0f) { timeLeft = 0f; Lose(); }
                    else WarnTime();
                }
                UpdateHud();
                break;
            case State.Paused:
                if (kb == null) break;
                if (kb.escapeKey.wasPressedThisFrame || kb.enterKey.wasPressedThisFrame) Pause(false);
                else if (kb.rKey.wasPressedThisFrame) Restart();
                else if (kb.qKey.wasPressedThisFrame) Quit();
                break;
            case State.Won:
            case State.Lost:
                if (kb == null || !endScreen.activeSelf) break;
                if (kb.rKey.wasPressedThisFrame || kb.enterKey.wasPressedThisFrame) Restart();
                else if (kb.qKey.wasPressedThisFrame) Quit();
                break;
        }
        if (hintTimer > 0f)
        {
            hintTimer -= Time.unscaledDeltaTime;
            var c = hintText.color; c.a = Mathf.Clamp01(hintTimer); hintText.color = c;
        }
    }

    // ------------------------------------------------------------------ clues

    /// <summary>Where each hidden object is (same order as the item bar).</summary>
    static readonly string[] Where =
    {
        "The carved stone panel is on the fountain, on the side that faces the house.",
        "The book is on the left bookshelf of the main hall.",
        "The coin is on the table along the north wall of the main hall.",
        "The ship figurine is on the table along the south wall of the main hall.",
        "The diary is on the table along the north wall of the main hall.",
        "Assem Salam's dog collar lies on the floor beside the small black stove at the far end of the main hall.",
    };
    int clueSlot = -1;

    /// <summary>
    /// Gives a clue to a hidden object the player hasn't found yet (the collar only once it is
    /// the last one), shows it in the objective until that object is found, and returns it.
    /// </summary>
    public string GiveClue(int except = -1)
    {
        var bar = ItemBar.Instance;
        int pick = -1;
        for (int i = 0; i < ItemBar.ObjectCount - 1; i++)
            if (i != except && (bar == null || !bar.IsFound(i))) { pick = i; break; }
        if (pick < 0 && (bar == null || !bar.IsFound(ItemBar.ObjectCount - 1))) pick = ItemBar.ObjectCount - 1;
        clueSlot = pick;
        return pick >= 0 ? Where[pick] : "You have already found everything else. Only the key is left!";
    }

    // "15 minutes left!" style warnings (minutes from GameSettings.warnAtMinutes).
    void WarnTime()
    {
        foreach (int m in GameSettings.I.warnAtMinutes)
        {
            if (m <= 0 || m >= lastWarning || m * 60f >= HourSeconds) continue;
            if (timeLeft <= m * 60f)
            {
                lastWarning = m;
                ShowHint(m == 1 ? "Only one minute left!" : $"{m} minutes left!");
                break;
            }
        }
    }

    void UpdateHud()
    {
        int mm = Mathf.FloorToInt(timeLeft / 60f), ss = Mathf.FloorToInt(timeLeft % 60f);
        clockText.text = $"{mm:00}:{ss:00}";
        bool hurry = clockRunning && mm < 5;
        clockText.color = hurry ? Color.Lerp(new Color(1f, 0.35f, 0.3f), Color.white, Mathf.PingPong(Time.time * 2f, 1f)) : new Color(1f, 0.92f, 0.75f);
        objectiveText.text = Objective();
        objectiveText.transform.parent.gameObject.SetActive(!GameState.UIOpen); // keep it off pop-ups
    }

    string Objective()
    {
        if (!GameState.GuardDone) return "Walk up to the guardian of the house.";
        var bar = ItemBar.Instance;
        if (bar == null) return "";
        int n = bar.FoundCount;
        string hint;
        if (bar.IsFound(ItemBar.KeySlot)) hint = "You have the key.";
        else if (!bar.IsFound(0)) hint = "Start in the courtyard: something carved in stone is hidden here.";
        else if (!GameState.HasDoorknob) hint = "The door to the main hall has no handle. Explore the connecting room.";
        else if (n < ItemBar.ObjectCount - 1) hint = "Search the main hall: the bookshelves, the tables, the calendar...";
        else hint = "One last object, something that belonged to Assem Salam.";
        if (clueSlot >= 0 && !bar.IsFound(clueSlot)) hint = "Clue: " + Where[clueSlot];
        return $"Find the {ItemBar.ObjectCount} hidden objects ({n}/{ItemBar.ObjectCount})\n<size=20><color=#d8c8a8>{hint}</color></size>";
    }

#if UNITY_EDITOR
    // Editor-only test shortcuts: F1 courtyard, F2 connecting room, F3 main hall,
    // F4 skip the guardian, F5 doorknob + book read, F6 five objects found (collar ready).
    int debugIndex = -1;
    void DebugJumps(Keyboard kb)
    {
        var p = FirstPersonController.Instance;
        if (p == null) return;
        void Go(string name) { var t = GameObject.Find(name); if (t != null) p.TeleportTo(t.transform.position, t.transform.eulerAngles.y); }
        if (kb.f1Key.wasPressedThisFrame) Go("Arrive_Courtyard");
        if (kb.f2Key.wasPressedThisFrame) Go("Arrive_ConnectingRoom_FromCourtyard");
        if (kb.f3Key.wasPressedThisFrame) Go("Arrive_MainHall");
        if (kb.f4Key.wasPressedThisFrame && !GameState.GuardDone)
        {
            var g = FindAnyObjectByType<GuardDialogue>();
            if (g != null) g.gameObject.SetActive(false);
            if (SubtitleUI.Instance != null) SubtitleUI.Instance.Hide();
            p.MovementLocked = false;
            OnGuardFinished();
        }
        if (kb.f5Key.wasPressedThisFrame) { GameState.HasDoorknob = true; GameState.BookRead = true; ShowHint("Test: doorknob + book"); }
        if (kb.f7Key.wasPressedThisFrame || kb.f8Key.wasPressedThisFrame)
        {
            var list = new System.Collections.Generic.List<Interactable>(Interactable.All);
            list.RemoveAll(x => x == null || x is DoorPortal);
            list.Sort((a, b) => string.CompareOrdinal(a.name, b.name));
            if (list.Count > 0)
            {
                debugIndex = (debugIndex + (kb.f7Key.wasPressedThisFrame ? 1 : -1) + list.Count) % list.Count;
                var it = list[debugIndex];
                bool ok = p.StandNear(it.FocusPosition, Mathf.Min(1.3f, it.radius * 0.8f));
                if (!ok)
                {
                    // e.g. something high on a wall: stand at the nearest arrival point and look up at it
                    Transform best = null;
                    foreach (var t in FindObjectsByType<Transform>(FindObjectsSortMode.None))
                        if (t.name.StartsWith("Arrive_") && (best == null || (t.position - it.FocusPosition).sqrMagnitude < (best.position - it.FocusPosition).sqrMagnitude)) best = t;
                    if (best != null) { p.TeleportTo(best.position, 0f); p.LookAt(it.FocusPosition); ok = true; }
                }
                ShowHint($"Test {debugIndex + 1}/{list.Count}: {it.name}{(ok ? "" : " (no free spot)")}");
            }
        }
        if (kb.f10Key.wasPressedThisFrame)
        {
            var es = UnityEngine.EventSystems.EventSystem.current;
            var mod = es != null ? es.currentInputModule as UnityEngine.InputSystem.UI.InputSystemUIInputModule : null;
            var mp = Mouse.current != null ? Mouse.current.position.ReadValue() : Vector2.zero;
            var sb = new System.Text.StringBuilder();
            sb.AppendLine($"UI debug: es={(es != null ? es.name : "none")} module={(mod != null)} actions={(mod != null && mod.actionsAsset != null ? mod.actionsAsset.name : "null")} point={(mod != null && mod.point != null ? mod.point.action?.name + " enabled=" + mod.point.action?.enabled : "null")}");
            sb.AppendLine($"mouse={mp} screen={Screen.width}x{Screen.height} lock={Cursor.lockState} visible={Cursor.visible} uiOpen={GameState.UIOpen}");
            if (es != null)
            {
                var data = new UnityEngine.EventSystems.PointerEventData(es) { position = mp };
                var hits = new System.Collections.Generic.List<UnityEngine.EventSystems.RaycastResult>();
                es.RaycastAll(data, hits);
                foreach (var h in hits) sb.AppendLine("  hit " + h.gameObject.name + " (" + h.module?.name + ")");
            }
            Debug.Log(sb.ToString());
        }
        if (kb.f6Key.wasPressedThisFrame) { for (int i = 0; i < ItemBar.ObjectCount - 1; i++) ItemBar.Instance?.Reveal(i); ShowHint("Test: five objects"); }
    }
#endif

    public void ShowHint(string text)
    {
        hintText.text = text;
        hintTimer = 5f;
    }

    IEnumerator Fade(float from, float to, float seconds)
    {
        var c = fade.color;
        for (float t = 0; t < seconds; t += Time.unscaledDeltaTime)
        {
            c.a = Mathf.Lerp(from, to, t / seconds);
            fade.color = c;
            yield return null;
        }
        c.a = to;
        fade.color = c;
    }

    // ------------------------------------------------------------------ UI

    void Build()
    {
        UIKit.EnsureEventSystem();
        UIKit.Canvas(gameObject, 300);
        hudPanel = UIKit.Rect("HUD", transform).gameObject;
        UIKit.Stretch((RectTransform)hudPanel.transform);

        var clockBg = UIKit.Panel("ClockBg", hudPanel.transform, new Color(0.05f, 0.04f, 0.03f, 0.6f));
        Anchor(clockBg.rectTransform, new Vector2(1, 1), new Vector2(-30, -30), new Vector2(210, 84));
        var clockLabel = UIKit.Label("ClockLabel", clockBg.transform, 16, new Color(1, 1, 1, 0.6f), FontStyle.Normal, TextAnchor.UpperCenter);
        clockLabel.text = "TIME LEFT";
        UIKit.Inset(clockLabel.rectTransform, 0, 6, 0, 0);
        clockText = UIKit.Label("Clock", clockBg.transform, 44, Color.white, FontStyle.Bold, TextAnchor.LowerCenter);
        UIKit.Inset(clockText.rectTransform, 0, 0, 0, 4);
        clockText.text = "60:00";

        var objBg = UIKit.Panel("ObjectiveBg", hudPanel.transform, new Color(0.05f, 0.04f, 0.03f, 0.55f));
        Anchor(objBg.rectTransform, new Vector2(0, 1), new Vector2(30, -90), new Vector2(820, 104));
        objectiveText = UIKit.Label("Objective", objBg.transform, 24, UIKit.Cream, FontStyle.Bold, TextAnchor.MiddleLeft);
        UIKit.Inset(objectiveText.rectTransform, 20, 8, 16, 8);

        hintText = UIKit.Label("Hint", hudPanel.transform, 28, new Color(1f, 0.84f, 0.35f, 0f), FontStyle.Bold, TextAnchor.MiddleCenter);
        Anchor(hintText.rectTransform, new Vector2(0.5f, 1), new Vector2(0, -150), new Vector2(1300, 60));
        hintText.gameObject.AddComponent<Outline>().effectColor = new Color(0, 0, 0, 0.8f);

        fade = UIKit.Panel("Fade", transform, new Color(0, 0, 0, 1));
        UIKit.Stretch(fade.rectTransform);

        titleScreen = UIKit.Panel("TitleScreen", transform, new Color(0.06f, 0.05f, 0.05f, 0.95f)).gameObject;
        UIKit.Stretch((RectTransform)titleScreen.transform);
        TitleLine("Kicker", 26, new Color(1f, 0.84f, 0.35f, 0.85f), FontStyle.Normal, 300, 50, "ZOQAQ EL-BLAT  ·  BEIRUT");
        var t2 = TitleLine("Title", 104, new Color(1f, 0.92f, 0.75f), FontStyle.Bold, 180, 150, "THE KEY OF ASSEM SALAM");
        t2.gameObject.AddComponent<Outline>().effectColor = new Color(0.4f, 0.15f, 0.1f, 0.9f);
        TitleLine("Subtitle", 34, Color.white, FontStyle.Italic, 80, 60, "One hour. One old house. One key.");
        TitleLine("Story", 25, new Color(1, 1, 1, 0.82f), FontStyle.Normal, -40, 170,
            "Your goal is to find a key. You start in the courtyard, the entrance to the house and to the game.\n" +
            "While you search, you explore the house itself: its architecture, its history,\n" +
            "and the life of Assem Salam, the last person to live here.");
        TitleLine("Controls", 22, new Color(1f, 0.92f, 0.75f, 0.75f), FontStyle.Normal, -190, 40,
            "WASD move   ·   Shift run   ·   Mouse look   ·   Click or E to interact   ·   Esc pause");
        var start = TitleLine("Start", 36, UIKit.Gold, FontStyle.Bold, -290, 60, "Click or press Enter to begin");
        start.gameObject.AddComponent<UIBlink>();
        var credit = UIKit.Label("Credit", titleScreen.transform, 18, new Color(1, 1, 1, 0.45f), FontStyle.Normal, TextAnchor.LowerCenter);
        Anchor(credit.rectTransform, new Vector2(0.5f, 0f), new Vector2(0, 30), new Vector2(1400, 40));
        credit.text = "AUB  ·  UNESCO Digitalization of Cultural Heritage  ·  Lebanese Heritage House";

        pauseScreen = UIKit.Panel("PauseScreen", transform, new Color(0, 0, 0, 0.75f)).gameObject;
        UIKit.Stretch((RectTransform)pauseScreen.transform);
        var p1 = UIKit.Label("Paused", pauseScreen.transform, 80, new Color(1f, 0.92f, 0.75f), FontStyle.Bold, TextAnchor.MiddleCenter);
        Anchor(p1.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0, 80), new Vector2(1000, 120));
        p1.text = "PAUSED";
        var p2 = UIKit.Label("Options", pauseScreen.transform, 30, Color.white, FontStyle.Normal, TextAnchor.MiddleCenter);
        Anchor(p2.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0, -40), new Vector2(1000, 120));
        p2.text = "[Esc] resume     [R] restart     [Q] quit";
        pauseScreen.SetActive(false);

        endScreen = UIKit.Rect("EndScreen", transform).gameObject;
        UIKit.Stretch((RectTransform)endScreen.transform);
        endTitle = UIKit.Label("EndTitle", endScreen.transform, 84, Color.white, FontStyle.Bold, TextAnchor.MiddleCenter);
        Anchor(endTitle.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0, 300), new Vector2(1700, 140));
        endTitle.gameObject.AddComponent<Outline>().effectColor = new Color(0, 0, 0, 0.5f);
        endBody = UIKit.Label("EndBody", endScreen.transform, 28, Color.white, FontStyle.Normal, TextAnchor.UpperCenter);
        Anchor(endBody.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0, -60), new Vector2(1400, 560));
        winKey = UIKit.Panel("WinKey", endScreen.transform, Color.white);
        winKey.sprite = Resources.Load<Sprite>("ItemIcons/key");
        winKey.preserveAspect = true;
        Anchor(winKey.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0, 440), new Vector2(340, 170));
        winKey.gameObject.SetActive(false);
        endScreen.SetActive(false);
    }

    Text TitleLine(string name, int size, Color color, FontStyle style, float y, float h, string text)
    {
        var t = UIKit.Label(name, titleScreen.transform, size, color, style, TextAnchor.MiddleCenter);
        Anchor(t.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0, y), new Vector2(1700, h));
        t.text = text;
        return t;
    }

    static void Anchor(RectTransform r, Vector2 anchor, Vector2 pos, Vector2 size)
    {
        r.anchorMin = r.anchorMax = anchor;
        r.pivot = anchor;
        r.sizeDelta = size;
        r.anchoredPosition = pos;
    }
}

/// <summary>Gently pulses a text's transparency (title screen).</summary>
public class UIBlink : MonoBehaviour
{
    Text t;
    void Awake() => t = GetComponent<Text>();
    void Update()
    {
        var c = t.color;
        c.a = 0.45f + 0.55f * Mathf.Abs(Mathf.Sin(Time.unscaledTime * 2f));
        t.color = c;
    }
}
