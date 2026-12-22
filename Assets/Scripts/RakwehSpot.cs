using System.Collections;
using UnityEngine;
using UnityEngine.Video;

/// <summary>The rakweh (coffee pot): the boiling mini-game, then its text.</summary>
public class RakwehSpot : Interactable
{
    public string promptText = "Make coffee in the rakweh";
    public override string Prompt => GameState.RakwehDone ? "Look at the rakweh" : promptText;

    public override void Interact()
    {
        if (GameState.RakwehDone) { PopupUI.Instance.Show("RAKWEH", new[] { GameTexts.Rakweh }); return; }
        RakwehGame.Instance.Open(() =>
        {
            GameState.RakwehDone = true;
            PopupUI.Instance.Show("RAKWEH", new[] { GameTexts.Rakweh });
        });
    }
}
