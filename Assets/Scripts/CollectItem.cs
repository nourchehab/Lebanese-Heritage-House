using System.Collections;
using UnityEngine;
using UnityEngine.Video;

/// <summary>
/// One of the hidden objects. A click runs its moment from the design document (a cut-scene,
/// a pop-up, a book to read, a mini-game), then the object flies into its box in the list.
///   Panel    -> History of Beirut cut-scene, then the Zokak el-Blat text
///   Book     -> the French Mandate pages (unlocks the calendar's April 1975)
///   Coin     -> the coin-flip mini-game
///   Ship     -> the 4 August 2020 pages
///   Diary    -> three pages, flipped one by one
///   Collar   -> only once the other five are found: Assem Salam's story, then the key (the end)
///   Doorknob -> not in the list: it opens the door to the main hall
/// </summary>
public class CollectItem : Interactable
{
    public enum Kind { Panel, Book, Coin, Ship, Diary, Collar, Doorknob }

    public Kind kind;
    public string promptText = "Pick it up";
    public VideoClip cutscene;
    public string cutsceneWebFile; // the web build streams the film from StreamingAssets/Cutscenes
    public AudioClip foundSound;

    bool busy;

    public override string Prompt => kind == Kind.Collar && !Ready ? "Look at the dog collar" : promptText;

    bool Ready => kind != Kind.Collar || (ItemBar.Instance != null && ItemBar.Instance.FoundCount >= ItemBar.ObjectCount - 1);

    int Slot => kind switch
    {
        Kind.Panel => 0, Kind.Book => 1, Kind.Coin => 2, Kind.Ship => 3, Kind.Diary => 4, Kind.Collar => 5, _ => -1,
    };

    public override void Interact()
    {
        if (busy) return;
        switch (kind)
        {
            case Kind.Panel:
                busy = true;
                CutscenePlayer.Instance.Play(cutscene, cutsceneWebFile, () => PopupUI.Instance.Show("CARVED STONE PANEL", new[] { GameTexts.PanelAfter }, null, Collect));
                break;
            case Kind.Book:
                busy = true;
                PopupUI.Instance.Show("A BOOK ON THE LEFT BOOKSHELF", GameTexts.Book, null, () => { GameState.BookRead = true; Collect(); }, PopupUI.Style.Paper);
                break;
            case Kind.Coin:
                CoinFlipGame.Instance.Open(() => { busy = true; Collect(); });
                break;
            case Kind.Ship:
                busy = true;
                PopupUI.Instance.Show("SHIP FIGURINE", GameTexts.Ship, null, Collect);
                break;
            case Kind.Diary:
                busy = true;
                PopupUI.Instance.Show("DIARY", GameTexts.Diary, null, Collect, PopupUI.Style.Paper);
                break;
            case Kind.Collar:
                if (!Ready) { PopupUI.Instance.Show("DOG COLLAR", new[] { GameTexts.CollarTooEarly }); return; }
                busy = true;
                PopupUI.Instance.Show("DOG COLLAR", GameTexts.Collar, null, Collect);
                break;
            case Kind.Doorknob:
                busy = true;
                Collect();
                break;
        }
    }

    void Collect() => StartCoroutine(CollectRoutine());

    IEnumerator CollectRoutine()
    {
        yield return null; // let the pop-up finish closing
        foreach (var r in GetComponentsInChildren<Renderer>()) r.enabled = false;
        foreach (var c in GetComponentsInChildren<Collider>()) c.enabled = false;

        int slot = Slot;
        Sprite icon = slot >= 0 ? ItemBar.Instance?.Icon(slot) : Resources.Load<Sprite>("ItemIcons/doorknob");
        string name = slot >= 0 ? ItemBar.Names[slot] : "Brass Doorknob";
        bool done = false;
        ItemRevealUI.Instance.Play(icon, "YOU FOUND", name, foundSound, slot, () => done = true);
        while (!done) yield return null;

        if (slot >= 0) ItemBar.Instance?.Reveal(slot);
        if (kind == Kind.Doorknob)
        {
            GameState.HasDoorknob = true;
            PopupUI.Instance.Show("BRASS DOORKNOB", new[] { GameTexts.Doorknob });
        }
        if (kind == Kind.Collar)
        {
            // The key of Assem Salam, then the end.
            done = false;
            ItemRevealUI.Instance.Play(ItemBar.Instance?.Icon(ItemBar.KeySlot), "AT LAST", ItemBar.Names[ItemBar.KeySlot], foundSound, ItemBar.KeySlot, () => done = true);
            while (!done) yield return null;
            ItemBar.Instance?.Reveal(ItemBar.KeySlot);
            yield return new WaitForSeconds(0.8f);
            GameFlow.Instance?.Win();
        }
        gameObject.SetActive(false);
    }
}
