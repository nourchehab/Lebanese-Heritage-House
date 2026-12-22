using System;
using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

// =====================================================================
// Rakweh: bring the coffee to a boil three times without letting it spill.
// A cut-away pot shows the coffee: it rises with the heat, foams near the top,
// and if it reaches the rim it boils over, runs down the pot and the pot empties.
// The game opens with a short card explaining what a rakweh is and how to play.
// =====================================================================
public class RakwehGame : MinigameWindow
{
    public static RakwehGame Instance { get; private set; }
    const float ZoneLow = 0.62f, ZoneHigh = 0.85f, Spill = 0.97f, HoldToBoil = 2.2f;
    const float StartLevel = 0.35f;

    // Where the inside of the pot is in the pot picture (fractions of its height, from the bottom).
    const float InsideBottom = 60f / 640f, InsideTop = 456f / 640f;

    RectTransform marker, progressFill, coffee, foam, flame;
    RectTransform[] drips;
    GameObject intro;
    float heat, level, hold, spillTimer;
    int boils;
    bool running, cooling;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Create() { if (Instance == null) new GameObject("RakwehGame").AddComponent<RakwehGame>(); }

    void Awake()
    {
        if (Instance != null && Instance != this) { Destroy(gameObject); return; }
        Instance = this;
        BuildWindow("BOIL THE COFFEE", new Vector2(1100, 900));

        // --- the pot, cut away so the coffee inside shows
        var potArea = UIKit.Rect("PotArea", window.transform);
        UIKit.Place(potArea, new Vector2(0.5f, 0.5f), new Vector2(-150, 40), new Vector2(400, 500));

        // flame under the pot (grows while heating)
        var fl = UIKit.Panel("Flame", potArea, Color.white);
        fl.sprite = Resources.Load<Sprite>("Minigames/flame");
        flame = fl.rectTransform;
        flame.anchorMin = flame.anchorMax = new Vector2(0.5f, 0f);
        flame.pivot = new Vector2(0.5f, 1f);
        flame.anchoredPosition = new Vector2(0, -2);
        flame.sizeDelta = new Vector2(170, 90);

        var inside = UIKit.Panel("Inside", potArea, Color.white);
        inside.sprite = Resources.Load<Sprite>("Minigames/rakweh_inside");
        UIKit.Stretch(inside.rectTransform);
        inside.gameObject.AddComponent<Mask>().showMaskGraphic = true; // the coffee only shows inside the pot

        coffee = UIKit.Panel("Coffee", inside.transform, new Color(0.30f, 0.17f, 0.08f)).rectTransform;
        coffee.anchorMin = new Vector2(0, 0); coffee.pivot = new Vector2(0.5f, 0f);
        foam = UIKit.Panel("Foam", inside.transform, new Color(0.78f, 0.6f, 0.38f)).rectTransform;
        foam.anchorMin = foam.anchorMax = new Vector2(0.5f, 0f); foam.pivot = new Vector2(0.5f, 0f);

        var pot = UIKit.Panel("Pot", potArea, Color.white);
        pot.sprite = Resources.Load<Sprite>("Minigames/rakweh_pot");
        UIKit.Stretch(pot.rectTransform);

        // coffee running down the outside when it boils over
        drips = new RectTransform[3];
        for (int i = 0; i < drips.Length; i++)
        {
            drips[i] = UIKit.Panel("Drip" + i, potArea, new Color(0.30f, 0.17f, 0.08f)).rectTransform;
            drips[i].sizeDelta = new Vector2(14, 46);
            drips[i].gameObject.SetActive(false);
        }

        // --- the side bar: the level of the coffee, with the "simmer" band in green and the spill line in red
        var bar = UIKit.Panel("Bar", window.transform, new Color(1, 1, 1, 0.12f));
        UIKit.Place(bar.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(300, 20), new Vector2(80, 520));
        var zone = UIKit.Panel("Zone", bar.transform, new Color(0.3f, 0.8f, 0.35f, 0.55f));
        zone.rectTransform.anchorMin = new Vector2(0, ZoneLow); zone.rectTransform.anchorMax = new Vector2(1, ZoneHigh);
        zone.rectTransform.offsetMin = zone.rectTransform.offsetMax = Vector2.zero;
        var spill = UIKit.Panel("Spill", bar.transform, new Color(0.9f, 0.25f, 0.2f, 0.7f));
        spill.rectTransform.anchorMin = new Vector2(0, Spill); spill.rectTransform.anchorMax = new Vector2(1, 1);
        spill.rectTransform.offsetMin = spill.rectTransform.offsetMax = Vector2.zero;
        marker = UIKit.Panel("Level", bar.transform, Color.white).rectTransform;
        marker.anchorMin = new Vector2(-0.2f, 0); marker.anchorMax = new Vector2(1.2f, 0); marker.sizeDelta = new Vector2(0, 8);
        Legend("PERFECT", ZoneLow + (ZoneHigh - ZoneLow) / 2f, bar.rectTransform, new Color(0.6f, 1f, 0.6f));
        Legend("SPILLS", 0.985f, bar.rectTransform, new Color(1f, 0.6f, 0.55f));

        var prog = UIKit.Panel("Progress", window.transform, new Color(1, 1, 1, 0.12f));
        UIKit.Place(prog.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0, -290), new Vector2(700, 22));
        progressFill = UIKit.Panel("Fill", prog.transform, UIKit.Gold).rectTransform;
        progressFill.anchorMin = Vector2.zero; progressFill.anchorMax = new Vector2(0, 1); progressFill.offsetMin = progressFill.offsetMax = Vector2.zero;

        BuildIntro();
    }

    void Legend(string text, float at, RectTransform bar, Color c)
    {
        var l = UIKit.Label(text, bar, 20, c, FontStyle.Bold, TextAnchor.MiddleLeft);
        l.rectTransform.anchorMin = l.rectTransform.anchorMax = new Vector2(1f, at);
        l.rectTransform.pivot = new Vector2(0f, 0.5f);
        l.rectTransform.anchoredPosition = new Vector2(16, 0);
        l.rectTransform.sizeDelta = new Vector2(140, 30);
        l.text = text;
    }

    // The explanation card shown before playing.
    void BuildIntro()
    {
        var card = UIKit.Panel("Intro", window.transform, new Color(0.10f, 0.07f, 0.05f, 0.98f), true);
        UIKit.Inset(card.rectTransform, 30, 100, 30, 30);
        intro = card.gameObject;
        var h = UIKit.Label("Heading", card.transform, 34, UIKit.Gold, FontStyle.Bold, TextAnchor.UpperCenter);
        UIKit.Inset(h.rectTransform, 40, 30, 40, 640);
        h.text = "WHAT IS A RAKWEH?";
        var t = UIKit.Label("Text", card.transform, 27, UIKit.Cream, FontStyle.Normal, TextAnchor.UpperLeft);
        UIKit.Inset(t.rectTransform, 60, 100, 60, 140);
        t.text = GameTexts.RakwehIntro;
        UIKit.Button("Start", card.transform, "Start brewing", new Vector2(0.5f, 0f), new Vector2(0, 75), new Vector2(360, 72), StartBrewing);
    }

    void StartBrewing()
    {
        intro.SetActive(false);
        running = true;
        Say();
    }

    public void Open(Action won)
    {
        heat = 0f; level = StartLevel; hold = 0f; boils = 0; cooling = false; spillTimer = 0f;
        running = false;
        intro.SetActive(true);
        foreach (var d in drips) d.gameObject.SetActive(false);
        OpenWindow(won);
        status.text = "";
        Draw();
    }

    void Say(string extra = null)
    {
        string boilsText = $"Boils: {boils} / 3";
        string what = cooling ? "Let it settle: release to take it off the heat." : "Hold the mouse button (or Space) to heat. Keep the coffee in the green band.";
        status.text = (extra != null ? extra + "\n" : "") + $"<b>{boilsText}</b>   {what}";
    }

    protected override void Update()
    {
        base.Update();
        if (!IsOpen) return;
        var kb = Keyboard.current;
        if (intro.activeSelf)
        {
            if (kb != null && (kb.enterKey.wasPressedThisFrame || kb.numpadEnterKey.wasPressedThisFrame)) { Sfx.Button(); StartBrewing(); }
            return;
        }
        if (!running) return;

        // Boiling over: the coffee runs down the pot and the pot empties, then you start again.
        if (spillTimer > 0f)
        {
            spillTimer -= Time.unscaledDeltaTime;
            heat = 0f;
            level = Mathf.MoveTowards(level, 0.08f, 0.75f * Time.unscaledDeltaTime);
            AnimateDrips(1f - spillTimer / 1.4f);
            if (spillTimer <= 0f)
            {
                foreach (var d in drips) d.gameObject.SetActive(false);
                Say("<color=#ff7766><b>It boiled over and the pot is empty.</b></color> Fresh coffee, start again.");
            }
            Draw();
            return;
        }
        if (level < StartLevel - 0.01f && !cooling) level = Mathf.MoveTowards(level, StartLevel, 0.3f * Time.unscaledDeltaTime); // refilled

        var mouse = Mouse.current;
        bool heating = (mouse != null && mouse.leftButton.isPressed) || (kb != null && kb.spaceKey.isPressed);
        heat = Mathf.Clamp01(heat + (heating ? 0.9f : -0.8f) * Time.unscaledDeltaTime);
        float target = 0.2f + heat * 0.9f;
        level = Mathf.MoveTowards(level, target, (target > level ? 0.28f : 0.35f) * Time.unscaledDeltaTime);
        level += Mathf.Sin(Time.unscaledTime * 7f) * 0.002f;

        if (level >= Spill)
        {
            boils = 0; hold = 0f; cooling = false;
            spillTimer = 1.4f;
            foreach (var d in drips) d.gameObject.SetActive(true);
            Say("<color=#ff7766><b>It's boiling over!</b></color>");
        }
        else if (cooling)
        {
            if (level < 0.45f) { cooling = false; Say(); }
        }
        else if (level >= ZoneLow && level <= ZoneHigh)
        {
            hold += Time.unscaledDeltaTime;
            if (hold >= HoldToBoil)
            {
                boils++; hold = 0f;
                if (boils >= 3) { running = false; StartCoroutine(Won()); }
                else { cooling = true; Say("<color=#9fe08a><b>The foam rises... take it off the heat.</b></color>"); }
            }
        }
        Draw();
    }

    void Draw()
    {
        float l = Mathf.Clamp01(level);
        // coffee inside the pot
        float top = InsideBottom + l * (InsideTop - InsideBottom);
        coffee.anchorMax = new Vector2(1f, top);
        coffee.offsetMin = coffee.offsetMax = Vector2.zero;
        // foam on top: thicker the hotter it gets
        float foamH = Mathf.Lerp(6f, 34f, Mathf.InverseLerp(0.45f, 0.95f, l)) * (1f + 0.08f * Mathf.Sin(Time.unscaledTime * 9f));
        foam.anchorMin = foam.anchorMax = new Vector2(0.5f, top);
        foam.sizeDelta = new Vector2(420, foamH);
        foam.anchoredPosition = new Vector2(0, -foamH * 0.35f);
        // flame
        float f = heat * (0.9f + 0.1f * Mathf.Sin(Time.unscaledTime * 18f));
        flame.localScale = new Vector3(0.6f + 0.4f * f, Mathf.Max(0.05f, f), 1f);
        // side meter
        marker.anchorMin = new Vector2(-0.2f, l); marker.anchorMax = new Vector2(1.2f, l);
        marker.anchoredPosition = Vector2.zero;
        progressFill.anchorMax = new Vector2((boils + hold / HoldToBoil) / 3f, 1);
    }

    // Drips start at the spout and the rim of the pot picture.
    void AnimateDrips(float t)
    {
        Vector2[] starts = { new Vector2(-133, 135), new Vector2(-108, 122), new Vector2(110, 118) };
        for (int i = 0; i < drips.Length; i++)
        {
            float k = Mathf.Clamp01(t * (1f + 0.25f * i));
            drips[i].anchorMin = drips[i].anchorMax = new Vector2(0.5f, 0.5f);
            drips[i].anchoredPosition = starts[i] + new Vector2(i == 2 ? 18f * k : -10f * k, -360f * k * k);
            drips[i].localScale = new Vector3(1f, 0.6f + k, 1f);
        }
    }

    IEnumerator Won()
    {
        finished = true; // closing early still counts
        status.text = "<color=#FFD86B><b>Three boils, not a drop spilled. Perfect Lebanese coffee.</b></color>";
        yield return new WaitForSecondsRealtime(1.8f);
        Close(true);
    }
}
