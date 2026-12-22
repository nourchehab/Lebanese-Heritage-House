using System.Collections;
using UnityEngine;
using UnityEngine.Video;

/// <summary>Something to look at: a click shows its text (and optionally a picture) in a pop-up.</summary>
public class InfoSpot : Interactable
{
    public string promptText = "Look";
    public string title;
    [TextArea(3, 8)] public string text;
    public Sprite picture;

    public override string Prompt => promptText;
    public override void Interact() => PopupUI.Instance.Show(title, new[] { text }, picture);
}
