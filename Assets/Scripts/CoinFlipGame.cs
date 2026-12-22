using System;
using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

// =====================================================================
// 500 L.L. coin: choose a side, then flip the coin three times and land on it.
// Every win opens a fact card about the coin (read before flipping again), and the
// reward for three wins is a clue to another hidden object (shown in the objective).
// =====================================================================
public class CoinFlipGame : MinigameWindow
{
    public static CoinFlipGame Instance { get; private set; }
    Image coin;
    Sprite arabic, latin;
    Button chooseArabic, chooseEnglish, flip, take;
    Text fact, cardHeading, cardText;
    GameObject card;
    Button cardButton;
    Action cardDone;
    int choice = -1;     // 0 = Arabic, 1 = English
    int wins;
    bool flipping;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Create() { if (Instance == null) new GameObject("CoinFlipGame").AddComponent<CoinFlipGame>(); }

    void Awake()
    {
        if (Instance != null && Instance != this) { Destroy(gameObject); return; }
        Instance = this;
        BuildWindow("THE 500 L.L. COIN", new Vector2(1200, 900));
        arabic = Resources.Load<Sprite>("Minigames/coin_arabic");
        latin = Resources.Load<Sprite>("Minigames/coin_english");
        coin = UIKit.Panel("Coin", window.transform, Color.white);
        coin.preserveAspect = true;
        coin.sprite = arabic;
        UIKit.Place(coin.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0, 110), new Vector2(380, 380));
        fact = UIKit.Label("Fact", window.transform, 27, UIKit.Cream, FontStyle.Italic, TextAnchor.UpperCenter);
        UIKit.Place(fact.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0, -185), new Vector2(1050, 140));
        chooseEnglish = UIKit.Button("English", window.transform, "English side", new Vector2(0.5f, 0.5f), new Vector2(-180, -300), new Vector2(320, 70), () => Choose(1));
        chooseArabic = UIKit.Button("Arabic", window.transform, "Arabic side", new Vector2(0.5f, 0.5f), new Vector2(180, -300), new Vector2(320, 70), () => Choose(0));
        flip = UIKit.Button("Flip", window.transform, "Flip the coin", new Vector2(0.5f, 0.5f), new Vector2(0, -300), new Vector2(360, 70), Flip);
        take = UIKit.Button("Take", window.transform, "Take the coin", new Vector2(0.5f, 0.5f), new Vector2(0, -300), new Vector2(360, 70), () => Close(true));

        // The fact card, over the coin.
        var c = UIKit.Panel("FactCard", window.transform, new Color(0.96f, 0.91f, 0.80f, 0.99f), true);
        UIKit.Inset(c.rectTransform, 90, 120, 90, 110);
        card = c.gameObject;
        cardHeading = UIKit.Label("Heading", c.transform, 34, new Color(0.55f, 0.18f, 0.1f), FontStyle.Bold, TextAnchor.UpperCenter);
        UIKit.Inset(cardHeading.rectTransform, 40, 40, 40, 560);
        cardText = UIKit.Label("Text", c.transform, 34, new Color(0.15f, 0.11f, 0.08f), FontStyle.Normal, TextAnchor.MiddleCenter);
        UIKit.Inset(cardText.rectTransform, 70, 120, 70, 150);
        cardButton = UIKit.Button("Continue", c.transform, "Continue", new Vector2(0.5f, 0f), new Vector2(0, 75), new Vector2(340, 70), CloseCard);
        card.SetActive(false);
    }

    public void Open(Action won)
    {
        choice = -1; wins = 0; flipping = false;
        fact.text = "";
        coin.sprite = arabic;
        coin.rectTransform.localScale = Vector3.one;
        chooseArabic.gameObject.SetActive(true);
        chooseEnglish.gameObject.SetActive(true);
        flip.gameObject.SetActive(false);
        take.gameObject.SetActive(false);
        finished = false;
        card.SetActive(false);
        status.text = "Would you prefer the English side or the Arabic side?\n<size=22>Land on it three times: each win teaches you something, and the coin gives you a clue to another hidden object.</size>";
        OpenWindow(won);
    }

    void Choose(int side)
    {
        choice = side;
        chooseArabic.gameObject.SetActive(false);
        chooseEnglish.gameObject.SetActive(false);
        flip.gameObject.SetActive(true);
        coin.sprite = side == 0 ? arabic : latin;
        status.text = $"Flip it 3 times and land on the {(side == 0 ? "Arabic" : "English")} side.  Correct: 0 / 3";
    }

    void Flip()
    {
        if (flipping || choice < 0 || card.activeSelf) return;
        StartCoroutine(FlipRoutine());
    }

    AudioSource flipSound, landSound;

    void ShowCard(string heading, string text, string button, Action done)
    {
        cardHeading.text = heading;
        cardText.text = text;
        cardButton.GetComponentInChildren<Text>().text = button;
        cardDone = done;
        card.SetActive(true);
    }

    void CloseCard()
    {
        card.SetActive(false);
        var d = cardDone; cardDone = null;
        d?.Invoke();
    }

    protected override void Update()
    {
        base.Update();
        var kb = Keyboard.current;
        if (IsOpen && card.activeSelf && kb != null && (kb.enterKey.wasPressedThisFrame || kb.numpadEnterKey.wasPressedThisFrame))
        { Sfx.Button(); CloseCard(); }
    }

    IEnumerator FlipRoutine()
    {
        flipping = true;
        if (flipSound == null) { flipSound = Sfx.Source(gameObject, "coin_flip", false); landSound = Sfx.Source(gameObject, "coin_land", false); }
        flipSound.volume = SfxSettings.I.coinFlip * SfxSettings.I.master;
        flipSound.Play();
        int result = UnityEngine.Random.Range(0, 2);
        int halfTurns = 7 + UnityEngine.Random.Range(0, 3) * 2 + (result == 0 ? 0 : 1);
        float t = 0f, total = 1.3f;
        int side = 0;
        while (t < total)
        {
            t += Time.unscaledDeltaTime;
            float a = Mathf.Clamp01(t / total) * halfTurns * Mathf.PI;
            float s = Mathf.Cos(a);
            side = Mathf.FloorToInt((a + Mathf.PI / 2f) / Mathf.PI) % 2;
            coin.sprite = side == 0 ? arabic : latin;
            float height = Mathf.Sin(Mathf.Clamp01(t / total) * Mathf.PI) * 120f;
            coin.rectTransform.anchoredPosition = new Vector2(0, 110 + height);
            coin.rectTransform.localScale = new Vector3(1f, Mathf.Max(0.05f, Mathf.Abs(s)), 1f);
            yield return null;
        }
        // landed
        flipSound.Stop();
        landSound.volume = SfxSettings.I.coinLand * SfxSettings.I.master;
        landSound.Play();
        coin.sprite = result == 0 ? arabic : latin;
        coin.rectTransform.localScale = Vector3.one;
        coin.rectTransform.anchoredPosition = new Vector2(0, 110);
        if (result == choice)
        {
            string factText = GameTexts.CoinFacts[Mathf.Min(wins, GameTexts.CoinFacts.Length - 1)];
            wins++;
            if (wins >= 3) finished = true;
            status.text = $"<color=#9fe08a><b>It landed on your side!</b></color>  Correct: {wins} / 3";
            yield return new WaitForSecondsRealtime(0.5f);
            int won = wins;
            string clue = null;
            if (won >= 3)
            {
                // Won: the coin (and its clue) are the player's however they close the window (button, X or Esc).
                finished = true;
                flip.gameObject.SetActive(false);
                clue = GameFlow.Instance != null ? GameFlow.Instance.GiveClue(except: 2) : "";
            }
            ShowCard($"DID YOU KNOW?  ({won} of 3)", factText, won >= 3 ? "Claim your reward" : "Continue", () =>
            {
                if (won < 3) return;
                ShowCard("YOUR REWARD: A CLUE", clue + "\n\n<size=26>(The clue stays in your objective at the top-left until you find it.)</size>", "Take the coin", () => Close(true));
                status.text = "<color=#9fe08a><b>Three times on your side!</b></color>  The coin is yours.";
            });
            flipping = false;
            yield break;
        }
        else status.text = $"<color=#ff9a80><b>Try again!</b></color>  Correct: {wins} / 3";
        flipping = false;
    }
}
