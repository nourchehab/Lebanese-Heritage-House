using System;
using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

// =====================================================================
// Fix the oculus, in three levels that get harder:
//   1. 3 x 3 pieces, only three of them turned the wrong way
//   2. 3 x 3 pieces, all of them turned
//   3. 4 x 4 pieces, all of them turned
// Click a piece to turn it a quarter; when all are straight the level is done.
// Progress is kept if the window is closed between levels.
// =====================================================================
public class OculusPuzzle : MinigameWindow
{
    public static OculusPuzzle Instance { get; private set; }
    static readonly int[] LevelSize = { 3, 3, 4 };
    static readonly int[] LevelScrambled = { 3, -1, -1 }; // -1 = every piece

    int N = 3, level;
    Image[] tiles = new Image[0];
    int[] turns = new int[0];
    bool solved;
    Texture2D tex;
    Text levelLabel;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Create() { if (Instance == null) new GameObject("OculusPuzzle").AddComponent<OculusPuzzle>(); }

    void Awake()
    {
        if (Instance != null && Instance != this) { Destroy(gameObject); return; }
        Instance = this;
        BuildWindow("FIX THE OCULUS", new Vector2(1000, 960));
        tex = Resources.Load<Texture2D>("Minigames/oculus");
        levelLabel = UIKit.Label("Level", window.transform, 26, UIKit.Cream, FontStyle.Bold, TextAnchor.UpperCenter);
        UIKit.Inset(levelLabel.rectTransform, 40, 80, 40, 840);
    }

    /// <summary>Lays out the pieces for the current level.</summary>
    void BuildLevel()
    {
        foreach (var t in tiles) if (t != null) Destroy(t.gameObject);
        N = LevelSize[level];
        tiles = new Image[N * N];
        turns = new int[N * N];
        const float size = 600f, gap = 6f;
        float cell = (size - gap * (N - 1)) / N;
        for (int i = 0; i < N * N; i++)
        {
            int x = i % N, y = i / N;
            var img = UIKit.Panel($"Tile{i}", window.transform, Color.white, true);
            UIKit.Place(img.rectTransform, new Vector2(0.5f, 0.5f),
                new Vector2(-size / 2 + cell / 2 + x * (cell + gap), size / 2 - cell / 2 - y * (cell + gap) - 10f), new Vector2(cell, cell));
            if (tex != null)
            {
                float w = tex.width / (float)N, h = tex.height / (float)N;
                img.sprite = Sprite.Create(tex, new Rect(x * w, (N - 1 - y) * h, w, h), new Vector2(0.5f, 0.5f));
            }
            int index = i;
            img.gameObject.AddComponent<Button>().onClick.AddListener(() => Turn(index));
            tiles[i] = img;
        }
        // Scramble: turn the chosen pieces to a wrong position.
        var rng = new System.Random();
        var order = new System.Collections.Generic.List<int>();
        for (int i = 0; i < tiles.Length; i++) order.Add(i);
        for (int i = order.Count - 1; i > 0; i--) { int j = rng.Next(i + 1); (order[i], order[j]) = (order[j], order[i]); }
        int count = LevelScrambled[level] < 0 ? tiles.Length : LevelScrambled[level];
        foreach (int i in order)
        {
            if (count == 0) break;
            do turns[i] = 1 + rng.Next(3); while (LooksRight(i));
            count--;
        }
        for (int i = 0; i < tiles.Length; i++) tiles[i].rectTransform.localEulerAngles = new Vector3(0, 0, -90f * turns[i]);
        levelLabel.text = $"LEVEL {level + 1} OF {LevelSize.Length}";
        status.text = level == 0
            ? "Click a piece to turn it. Put the oculus back together so light can come in again."
            : level == 1 ? "Harder: every piece is turned now." : "Last one: the glass is broken into smaller pieces.";
        solved = false;
    }

    public void Open(Action won)
    {
        finished = false;
        if (level >= LevelSize.Length) level = 0;
        BuildLevel();
        OpenWindow(won);
    }

    /// <summary>Starts again from level 1 (a new game).</summary>
    public void ResetLevels() => level = 0;

    // The middle piece of the 3 x 3 oculus looks the same turned upside down (checked on the picture),
    // so a half turn counts as right too. Every other piece has only one right way.
    bool LooksRight(int i) => turns[i] == 0 || (N == 3 && i == 4 && turns[i] == 2);

    protected override void DebugWin()
    {
        if (solved) return;
        for (int i = 0; i < turns.Length; i++) { turns[i] = 0; tiles[i].rectTransform.localEulerAngles = Vector3.zero; }
        solved = true;
        StartCoroutine(Win());
    }

    AudioSource turnSound;

    void Turn(int i)
    {
        if (solved) return;
        if (turnSound == null) turnSound = Sfx.Source(gameObject, "oculus", false);
        turnSound.volume = SfxSettings.I.oculus * SfxSettings.I.master;
        turnSound.Stop(); turnSound.Play(); // restarts on every rotation
        turns[i] = (turns[i] + 1) % 4;
        StartCoroutine(Rotate(tiles[i].rectTransform, -90f * turns[i]));
        for (int k = 0; k < turns.Length; k++) if (!LooksRight(k)) return;
        solved = true;
        StartCoroutine(Win());
    }

    IEnumerator Rotate(RectTransform r, float target)
    {
        float start = r.localEulerAngles.z;
        float end = target;
        float delta = Mathf.DeltaAngle(start, end);
        for (float t = 0; t < 0.15f; t += Time.unscaledDeltaTime)
        {
            r.localEulerAngles = new Vector3(0, 0, start + delta * (t / 0.15f));
            yield return null;
        }
        r.localEulerAngles = new Vector3(0, 0, end);
    }

    IEnumerator Win()
    {
        yield return new WaitForSecondsRealtime(0.3f);
        level++;
        if (level < LevelSize.Length)
        {
            status.text = $"<color=#9fe08a><b>Level {level} done!</b></color> The next one is harder...";
            yield return new WaitForSecondsRealtime(1.6f);
            if (IsOpen) BuildLevel();
            yield break;
        }
        finished = true; // closing early still counts
        status.text = "<color=#FFD86B><b>The oculus is whole again.</b></color> Light pours into the room...";
        yield return new WaitForSecondsRealtime(1.8f);
        Close(true);
    }
}
