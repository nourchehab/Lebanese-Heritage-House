using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// English subtitles at the bottom-centre of the screen (TextMeshPro): white text with the
/// speaker's name, on a dark semi-transparent band, just above the item list.
///   SubtitleUI.Instance.Show("Guard", "You have one hour...");
///   SubtitleUI.Instance.Hide();
/// </summary>
public class SubtitleUI : MonoBehaviour
{
    public static SubtitleUI Instance { get; private set; }

    RectTransform band;
    Image background;
    TextMeshProUGUI text;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Create() { if (Instance == null) new GameObject("SubtitleUI").AddComponent<SubtitleUI>(); }

    void Awake()
    {
        if (Instance != null && Instance != this) { Destroy(gameObject); return; }
        Instance = this;
        DontDestroyOnLoad(gameObject);
        UIKit.Canvas(gameObject, 150);
        background = UIKit.Panel("Band", transform, new Color(0f, 0f, 0f, 0.62f));
        band = background.rectTransform;
        band.anchorMin = band.anchorMax = new Vector2(0.5f, 0f);
        band.pivot = new Vector2(0.5f, 0f);
        band.anchoredPosition = new Vector2(0, 190);
        var tr = UIKit.Rect("Text", band);
        text = tr.gameObject.AddComponent<TextMeshProUGUI>();
        text.fontSize = 34;
        text.color = Color.white;
        text.alignment = TextAlignmentOptions.Center;
        text.textWrappingMode = TextWrappingModes.Normal;
        text.outlineWidth = 0.15f;
        text.outlineColor = new Color32(0, 0, 0, 200);
        text.raycastTarget = false;
        UIKit.Inset(tr, 28, 14, 28, 14);
        Hide();
    }

    public void Show(string speaker, string line)
    {
        string s = string.IsNullOrEmpty(speaker) ? line : $"<color=#FFD86B><b>{speaker}:</b></color> {line}";
        text.text = s;
        // Size the band to the text (max 1400 wide).
        const float maxWidth = 1400f;
        Vector2 pref = text.GetPreferredValues(s, maxWidth - 56f, 0f);
        float w = Mathf.Min(maxWidth, pref.x + 56f);
        Vector2 pref2 = text.GetPreferredValues(s, w - 56f, 0f);
        band.sizeDelta = new Vector2(w, pref2.y + 28f);
        background.enabled = true;
        text.enabled = true;
    }

    public bool Showing => text != null && text.enabled;

    public void Hide()
    {
        text.text = "";
        text.enabled = false;
        background.enabled = false;
    }
}
