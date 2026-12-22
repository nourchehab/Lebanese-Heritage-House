using System.Collections;
using UnityEngine;
using UnityEngine.Video;

/// <summary>The oculus: its text, then the "fix the oculus" mini-game. Fixing it moves Assem Salam's picture.</summary>
public class OculusSpot : InfoSpot
{
    public PictureSpot pictureSpot;
    [Tooltip("Sunlight through the fixed oculus, aimed at Assem Salam's picture (the hint for the doorknob).")]
    public Light sunBeam;

    void Start() { if (sunBeam != null) sunBeam.enabled = GameState.OculusFixed; }

    public override string Prompt => GameState.OculusFixed ? "Look at the oculus" : "Look at the oculus (something is wrong with it)";

    public override void Interact()
    {
        if (GameState.OculusFixed) { PopupUI.Instance.Show(title, new[] { text }); return; }
        PopupUI.Instance.Show(title, new[] { text + "\n\n<b>Its glass has been shattered and put back the wrong way. Can you fix it?</b>" }, null,
            () => OculusPuzzle.Instance.Open(() =>
            {
                GameState.OculusFixed = true;
                if (pictureSpot != null) pictureSpot.Shift();
                if (sunBeam != null) sunBeam.enabled = true;
                // The reward for fixing it: a clear pointer to the doorknob.
                PopupUI.Instance.Show("LIGHT!", new[] { GameTexts.OculusFixed });
                GameFlow.Instance?.ShowHint("Look behind Assem Salam's picture...");
            }));
    }
}
