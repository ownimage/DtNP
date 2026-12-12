using UnityEngine;
using UnityEngine.SceneManagement;

public sealed class NorthPoleHome : MonoBehaviour
{
    enum Page { Level, Home, Showreels, Restarting }
    static NorthPoleHome instance;
    static string restartingLevelPath;
    public static bool PlayingEvilDwarf { get; private set; }
    static bool selectedEvilDwarf;
    public const string SantaObjective = "Santa: find a site for your first base and start a full build. Then find a second site and start a full build, followed by a third. Full build: walls, four igloos and four roof cannons.";
    public static bool IsPaused => instance != null && instance.page != Page.Level;
    public static bool PointerOverButton => instance != null &&
        (IsPaused || ExitButton.Contains(NorthPoleGui.Pointer));

    static Rect ExitButton => new Rect(728, 16, 180, 28);
    Page page;
    bool levelStarted;
    bool initialPlayerFollowPending;
    Scene level;
    float previousTimeScale;
    bool previousAudioPause;
    NorthPoleShowreels showreels;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetRestartRequest()
    {
        restartingLevelPath = null;
        PlayingEvilDwarf = selectedEvilDwarf = false;
    }

    public static void Install(SantaPlayer santa)
    {
        if (instance != null) return;
        instance = new GameObject("North Pole home").AddComponent<NorthPoleHome>();
        instance.level = santa.gameObject.scene;
        instance.showreels = new NorthPoleShowreels(santa);
        bool restarting = restartingLevelPath == instance.level.path;
        restartingLevelPath = null;
        instance.levelStarted = restarting;
        instance.initialPlayerFollowPending = restarting;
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
        if(PlayingEvilDwarf)TopHatSnowmanSpawns.Instance?.ConfigurePlayerMode();
        Time.timeScale = previousTimeScale;
        AudioListener.pause = previousAudioPause;
        page = Page.Level;
    }

    void Restart()
    {
        PlayingEvilDwarf = selectedEvilDwarf;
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
        if (page == Page.Level && initialPlayerFollowPending && Camera.main != null)
        {
            var camera = Camera.main.GetComponent<NorthPoleRtsCamera>();
            if (camera != null && (!PlayingEvilDwarf || DarkElfIndustry.Instance != null))
            {
                camera.Recenter();
                initialPlayerFollowPending = false;
            }
        }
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

            var action = new Rect(center - 200, top + 200, 400, 60);
            if (page == Page.Restarting)
            {
                GUI.Label(action, "Restarting level…", button);
                return;
            }

            var copy = new GUIStyle(GUI.skin.label) { wordWrap = true, alignment = TextAnchor.MiddleCenter, fontSize = 19 };
            selectedEvilDwarf = GUI.SelectionGrid(new Rect(center - 250, top + 90, 500, 42),
                selectedEvilDwarf ? 1 : 0, new[] { "Play as Santa", "Play as Evil Dwarf" }, 2, button) == 1;
            GUI.Label(new Rect(center - 400, top + 138, 800, 60), selectedEvilDwarf
                ? "Evil Dwarf: WASD / arrows to move, Shift to run. Stand near a tree and hold R to chop. Character choice applies to Start / Restart."
                : SantaObjective, copy);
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
                    PlayingEvilDwarf = selectedEvilDwarf;
                    levelStarted = true;
                    initialPlayerFollowPending = true;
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
