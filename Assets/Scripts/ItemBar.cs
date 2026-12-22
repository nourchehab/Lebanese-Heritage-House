using System;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// The list of hidden objects at the bottom of the screen: six "?" boxes that fill in as the
/// objects are found, and a last box for Assem Salam's key (shown dimmed until it is found).
/// Appears once the guardian has finished talking. Creates itself when the game starts.
/// </summary>
public class ItemBar : MonoBehaviour
{
    public const int ObjectCount = 6;
    public const int SlotCount = ObjectCount + 1;
    public const int KeySlot = ObjectCount;

    public static readonly string[] Names =
    {
        "Carved Stone Panel", "Book", "500 L.L. Coin", "Ship Figurine", "Diary", "Dog Collar", "Key of Assem Salam"
    };
    static readonly string[] IconFiles = { "panel", "book", "coin", "ship", "diary", "collar", "key" };

    public static ItemBar Instance { get; private set; }
    public event Action<int> ItemFound;

    public const float SlotSize = 96f, Spacing = 14f, BottomMargin = 28f, Padding = 12f;

    Image[] slots;
    bool[] found;
    Sprite unknown;
    Sprite[] icons;
    GameObject bar;
    Text caption;

    public int FoundCount
    {
        get { int n = 0; for (int i = 0; i < ObjectCount; i++) if (found[i]) n++; return n; }
    }
    public bool IsFound(int slot) => slot >= 0 && slot < SlotCount && found[slot];
    public bool AllObjectsFound => FoundCount == ObjectCount;
    public Sprite Icon(int slot) => slot >= 0 && slot < SlotCount ? icons[slot] : null;

    /// <summary>Centre of a slot relative to the bottom-centre of the screen (for the reveal animation).</summary>
    public static Vector2 SlotCentre(int slot)
    {
        float width = SlotCount * SlotSize + (SlotCount - 1) * Spacing + Padding * 2;
        return new Vector2(-width / 2f + Padding + SlotSize / 2f + slot * (SlotSize + Spacing), BottomMargin + Padding + SlotSize / 2f);
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Create() { if (Instance == null) new GameObject("ItemBar").AddComponent<ItemBar>(); }

    void Awake()
    {
        if (Instance != null && Instance != this) { Destroy(gameObject); return; }
        Instance = this;
        DontDestroyOnLoad(gameObject);
        unknown = Resources.Load<Sprite>("ItemIcons/unknown");
        icons = new Sprite[SlotCount];
        for (int i = 0; i < SlotCount; i++) icons[i] = Resources.Load<Sprite>("ItemIcons/" + IconFiles[i]);

        UIKit.Canvas(gameObject, 100);
        var bg = UIKit.Panel("Bar", transform, new Color(0f, 0f, 0f, 0.4f));
        bar = bg.gameObject;
        var r = bg.rectTransform;
        r.anchorMin = r.anchorMax = new Vector2(0.5f, 0f);
        r.pivot = new Vector2(0.5f, 0f);
        float width = SlotCount * SlotSize + (SlotCount - 1) * Spacing + Padding * 2;
        r.sizeDelta = new Vector2(width, SlotSize + Padding * 2);
        r.anchoredPosition = new Vector2(0f, BottomMargin);

        caption = UIKit.Label("Caption", bar.transform, 20, new Color(1f, 0.92f, 0.75f, 0.85f), FontStyle.Bold, TextAnchor.LowerCenter);
        caption.rectTransform.anchorMin = new Vector2(0, 1); caption.rectTransform.anchorMax = new Vector2(1, 1);
        caption.rectTransform.offsetMin = new Vector2(0, 4); caption.rectTransform.offsetMax = new Vector2(0, 34);

        slots = new Image[SlotCount];
        found = new bool[SlotCount];
        for (int i = 0; i < SlotCount; i++)
        {
            var frame = UIKit.Panel($"Slot{i + 1}", bar.transform, i == KeySlot ? new Color(0.45f, 0.32f, 0.12f, 0.6f) : new Color(1f, 1f, 1f, 0.12f));
            var fr = frame.rectTransform;
            fr.anchorMin = fr.anchorMax = new Vector2(0f, 0.5f);
            fr.pivot = new Vector2(0f, 0.5f);
            fr.sizeDelta = new Vector2(SlotSize, SlotSize);
            fr.anchoredPosition = new Vector2(Padding + i * (SlotSize + Spacing), 0f);
            var img = UIKit.Panel("Icon", frame.transform, Color.white);
            UIKit.Inset(img.rectTransform, 6, 6, 6, 6);
            img.preserveAspect = true;
            slots[i] = img;
        }
        ResetAll();
        SetVisible(false);
    }

    public void SetVisible(bool visible) => bar.SetActive(visible);

    public void Reveal(int slot)
    {
        if (slot < 0 || slot >= SlotCount || found[slot]) return;
        found[slot] = true;
        slots[slot].sprite = icons[slot];
        slots[slot].color = Color.white;
        UpdateCaption();
        ItemFound?.Invoke(slot);
    }

    public void ResetAll()
    {
        for (int i = 0; i < SlotCount; i++)
        {
            found[i] = false;
            slots[i].sprite = i == KeySlot ? icons[i] : unknown;
            slots[i].color = i == KeySlot ? new Color(0.2f, 0.2f, 0.2f, 0.75f) : Color.white;
        }
        UpdateCaption();
    }

    void UpdateCaption() => caption.text = $"HIDDEN OBJECTS  {FoundCount}/{ObjectCount}";
}
