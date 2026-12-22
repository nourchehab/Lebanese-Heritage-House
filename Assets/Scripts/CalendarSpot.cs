using System.Collections;
using UnityEngine;
using UnityEngine.Video;

/// <summary>The wall calendar: widen it and flip it. On April 1975 (after the book) the civil war cut-scene plays.</summary>
public class CalendarSpot : Interactable
{
    public VideoClip civilWar;
    public string civilWarWebFile = "CivilWar.mp4"; // the web build streams the film from StreamingAssets/Cutscenes
    public override string Prompt => "Look at the calendar";

    public override void Interact()
    {
        CalendarUI.Instance.Open(() =>
        {
            CutscenePlayer.Instance.Play(civilWar, civilWarWebFile, () =>
            {
                GameState.CivilWarSeen = true;
                PopupUI.Instance.Show("13 APRIL 1975", new[] { GameTexts.CalendarAfter });
            });
        });
    }
}
