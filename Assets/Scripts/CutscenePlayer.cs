using System;
using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using UnityEngine.Video;

/// <summary>
/// Plays a full-screen video cut-scene (the history of Beirut, the civil war) with its sound.
/// The player can skip it with Space or Esc after the first second.
///   CutscenePlayer.Instance.Play(clip, onFinished);
/// </summary>
public class CutscenePlayer : MonoBehaviour
{
    public static CutscenePlayer Instance { get; private set; }
    public bool Playing { get; private set; }

    GameObject root;
    RawImage screen;
    Text skip;
    VideoPlayer video;
    AudioSource audioOut;
    RenderTexture rt;
    Action onFinished;
    float started;
    bool finishedFlag;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Create() { if (Instance == null) new GameObject("CutscenePlayer").AddComponent<CutscenePlayer>(); }

    void Awake()
    {
        if (Instance != null && Instance != this) { Destroy(gameObject); return; }
        Instance = this;
        DontDestroyOnLoad(gameObject);
        UIKit.Canvas(gameObject, 400);
        root = UIKit.Panel("Black", transform, Color.black, true).gameObject;
        UIKit.Stretch((RectTransform)root.transform);
        var r = UIKit.Rect("Screen", root.transform);
        UIKit.Stretch(r);
        screen = r.gameObject.AddComponent<RawImage>();
        screen.raycastTarget = false;
        var fitter = r.gameObject.AddComponent<AspectRatioFitter>();
        fitter.aspectMode = AspectRatioFitter.AspectMode.FitInParent;
        fitter.aspectRatio = 16f / 9f;
        skip = UIKit.Label("Skip", root.transform, 22, new Color(1, 1, 1, 0.55f), FontStyle.Normal, TextAnchor.LowerRight);
        UIKit.Inset(skip.rectTransform, 0, 0, 30, 20);
        skip.text = "Space / Esc to skip";

        video = gameObject.AddComponent<VideoPlayer>();
        video.playOnAwake = false;
        video.renderMode = VideoRenderMode.RenderTexture;
        video.audioOutputMode = VideoAudioOutputMode.AudioSource;
        audioOut = gameObject.AddComponent<AudioSource>();
        audioOut.playOnAwake = false;
        audioOut.spatialBlend = 0f;
        video.loopPointReached += _ => finishedFlag = true;
        root.SetActive(false);
    }

    public void Play(VideoClip clip, Action finished) => Play(clip, null, finished);

    /// <summary>
    /// Plays the clip. In the web build the clips are left out (too big) and the film is streamed from
    /// StreamingAssets/Cutscenes/&lt;webFile&gt; instead.
    /// </summary>
    public void Play(VideoClip clip, string webFile, Action finished)
    {
        if (Playing) return;
        bool web = Application.platform == RuntimePlatform.WebGLPlayer && !string.IsNullOrEmpty(webFile);
        if (clip == null && !web) { finished?.Invoke(); return; }
        StartCoroutine(Run(web ? null : clip, web ? webFile : null, finished));
    }

    IEnumerator Run(VideoClip clip, string webFile, Action finished)
    {
        Playing = true;
        finishedFlag = false;
        onFinished = finished;
        GameState.OpenWindow();
        FirstPersonController.SetCursorCaptured(true); // nothing to click during the film
        Duck(true);

        if (clip != null) { video.source = VideoSource.VideoClip; video.clip = clip; }
        else { video.source = VideoSource.Url; video.url = Application.streamingAssetsPath + "/Cutscenes/" + webFile; }
        video.SetTargetAudioSource(0, audioOut);
        root.SetActive(true);
        // Stop drawing the 3D world behind the film (the courtyard is heavy), so the video plays smoothly.
        var cam = Camera.main;
        int oldMask = cam != null ? cam.cullingMask : 0;
        var oldClear = cam != null ? cam.clearFlags : CameraClearFlags.Skybox;
        var oldBg = cam != null ? cam.backgroundColor : Color.black;
        if (cam != null) { cam.cullingMask = 0; cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = Color.black; }
        video.Prepare();
        float wait = 0f;
        while (!video.isPrepared && wait < 20f) { wait += Time.unscaledDeltaTime; yield return null; }
        int w = (int)Mathf.Max(16, video.width > 0 ? video.width : 1280), h = (int)Mathf.Max(16, video.height > 0 ? video.height : 720);
        if (rt == null || rt.width != w || rt.height != h)
        {
            if (rt != null) rt.Release();
            rt = new RenderTexture(w, h, 0);
        }
        video.targetTexture = rt;
        screen.texture = rt;
        screen.GetComponent<AspectRatioFitter>().aspectRatio = (float)w / h;
        video.Play();
        started = Time.unscaledTime;

        while (!finishedFlag)
        {
            var kb = Keyboard.current;
            if (Time.unscaledTime - started > 1f && kb != null && (kb.spaceKey.wasPressedThisFrame || kb.escapeKey.wasPressedThisFrame)) break;
            yield return null;
        }
        video.Stop();
        if (cam != null) { cam.cullingMask = oldMask; cam.clearFlags = oldClear; cam.backgroundColor = oldBg; }
        root.SetActive(false);
        Duck(false);
        GameState.CloseWindow();
        Playing = false;
        var done = onFinished; onFinished = null;
        done?.Invoke();
    }

    /// <summary>Mutes the game's own sounds (fountain, guard...) while a film plays.</summary>
    static void Duck(bool on)
    {
        foreach (var a in FindObjectsByType<AudioSource>(FindObjectsSortMode.None))
            if (a.GetComponent<VideoPlayer>() == null) a.mute = on;
    }
}
