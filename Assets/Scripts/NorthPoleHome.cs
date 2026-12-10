using UnityEngine;
using UnityEngine.SceneManagement;

public sealed class NorthPoleHome : MonoBehaviour
{
    enum Page { Level, Home, Showreels, Restarting }
    static NorthPoleHome instance;
    static string restartingLevelPath;
    public static bool IsPaused => instance != null && instance.page != Page.Level;
    public static bool PointerOverButton => instance != null &&
        (IsPaused || ExitButton.Contains(NorthPoleGui.Pointer));

    static Rect ExitButton => new Rect(728, 16, 180, 28);
    Page page;
    bool levelStarted;
    Scene level;
    float previousTimeScale;
    bool previousAudioPause;
    NorthPoleShowreels showreels;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetRestartRequest() => restartingLevelPath = null;

    public static void Install(SantaPlayer santa)
    {
        if (instance != null) return;
        instance = new GameObject("North Pole home").AddComponent<NorthPoleHome>();
        instance.level = santa.gameObject.scene;
        instance.showreels = new NorthPoleShowreels(santa);
        bool restarting = restartingLevelPath == instance.level.path;
        restartingLevelPath = null;
        instance.levelStarted = restarting;
        if (!restarting) instance.OpenHome();
    }

    void OpenHome()
    {
        previousTimeScale = Time.timeScale;
        previousAudioPause = AudioListener.pause;
        page = Page.Home;
        Time.timeScale = 0;
        AudioListener.pause = true;
    }

    void Resume()
    {
        Time.timeScale = previousTimeScale;
        AudioListener.pause = previousAudioPause;
        page = Page.Level;
    }

    void Restart()
    {
        page = Page.Restarting;
        restartingLevelPath = level.path;
        try
        {
#if UNITY_EDITOR
            var load = UnityEditor.SceneManagement.EditorSceneManager.LoadSceneAsyncInPlayMode(
                level.path, new LoadSceneParameters(LoadSceneMode.Single));
#else
            var load = SceneManager.LoadSceneAsync(level.path, LoadSceneMode.Single);
#endif
            if (load == null) throw new System.InvalidOperationException("Could not reload " + level.path);
        }
        catch (System.Exception error)
        {
            restartingLevelPath = null;
            page = Page.Home;
            Debug.LogException(error);
        }
    }

    static void ExitToWindows()
    {
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }

    void Update()
    {
        if (page == Page.Showreels) showreels.Update();
    }

    void OnGUI()
    {
        using var scale = NorthPoleGui.Begin();
        if (page == Page.Level)
        {
            if (GUI.Button(ExitButton, "Exit to home page")) OpenHome();
            return;
        }

        int previousDepth = GUI.depth;
        GUI.depth = -100;
        try
        {
            if (page == Page.Showreels && showreels.ViewingCharacter)
            {
                showreels.DrawViewer();
                return;
            }

            GUI.DrawTexture(new Rect(0, 0, NorthPoleGui.Width, NorthPoleGui.Height),
                Texture2D.whiteTexture, ScaleMode.StretchToFill, false, 0,
                new Color(.055f, .095f, .15f), 0, 0);
            if (page == Page.Showreels)
            {
                if (showreels.DrawGallery()) page = Page.Home;
                return;
            }

            var title = new GUIStyle(GUI.skin.label)
                { alignment = TextAnchor.MiddleCenter, fontSize = 52, fontStyle = FontStyle.Bold };
            var button = new GUIStyle(GUI.skin.button) { fontSize = 25 };
            float center = NorthPoleGui.Width * .5f;
            float top = NorthPoleGui.Height * .5f - 225;
            GUI.Label(new Rect(16, top, NorthPoleGui.Width - 32, 90), "Defend the North Pole", title);

            var action = new Rect(center - 200, top + 125, 400, 60);
            if (page == Page.Restarting)
            {
                GUI.Label(action, "Restarting level…", button);
                return;
            }

            bool enabled = GUI.enabled;
            GUI.enabled = enabled && levelStarted;
            if (GUI.Button(action, "Continue level", button) && levelStarted) Resume();
            GUI.enabled = enabled;
            action.y += 76;
            if (GUI.Button(action, levelStarted ? "Restart level" : "Start level", button))
            {
                if (levelStarted) Restart();
                else
                {
                    levelStarted = true;
                    Resume();
                }
            }
            action.y += 76;
            if (GUI.Button(action, "Showreels", button)) page = Page.Showreels;
            action.y += 76;
            if (GUI.Button(action, "Exit to Windows", button)) ExitToWindows();
        }
        finally { GUI.depth = previousDepth; }
    }

    void OnDestroy()
    {
        if (instance != this) return;
        if (page != Page.Level) Resume();
        showreels?.Dispose();
        instance = null;
    }
}
