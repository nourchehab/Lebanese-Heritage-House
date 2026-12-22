using UnityEngine;

/// <summary>
/// What the player has done so far (shared by the doors, the objects and the clock),
/// plus a counter of open full-screen windows (pop-ups, mini-games, cut-scenes).
/// While any window is open the player can't move or look and the mouse is free.
/// </summary>
public static class GameState
{
    public static bool GuardDone;        // the guardian finished talking: the hour started
    public static bool HasDoorknob;      // the door to the main hall can be opened
    public static bool OculusFixed;      // the oculus mini-game is done (the picture moved)
    public static bool BookRead;         // the book about the French Mandate was read
    public static bool CivilWarSeen;     // the calendar was flipped to April 1975
    public static bool RakwehDone;
    public static bool HeaterOn;

    static int openWindows;
    public static bool UIOpen => openWindows > 0;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    public static void ResetAll()
    {
        GuardDone = HasDoorknob = OculusFixed = BookRead = CivilWarSeen = RakwehDone = HeaterOn = false;
        openWindows = 0;
    }

    public static void OpenWindow()
    {
        openWindows++;
        Apply();
    }

    /// <summary>Frame a window last closed (so the same Esc press doesn't also open the pause menu).</summary>
    public static int LastCloseFrame = -1;

    public static void CloseWindow()
    {
        LastCloseFrame = Time.frameCount;
        openWindows = Mathf.Max(0, openWindows - 1);
        Apply();
    }

    static void Apply()
    {
        var p = FirstPersonController.Instance;
        if (p != null) p.InputLocked = openWindows > 0;
        FirstPersonController.SetCursorCaptured(openWindows == 0);
        GameHUD.Instance?.SetPrompt(null);
    }
}
