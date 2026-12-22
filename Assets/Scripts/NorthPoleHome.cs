using UnityEngine;
using UnityEngine.SceneManagement;

public sealed class NorthPoleHome : MonoBehaviour
{
    internal enum Page { Level, Home, Showreels, Network, Restarting }
    static NorthPoleHome instance;
    static string restartingLevelPath;
    public static bool PlayingEvilDwarf { get; private set; }
    static bool selectedEvilDwarf;
    public const string SantaObjective = "Santa: hold R to gather wood. Build three bases with walls, four igloos, four cannons, a Gingerbread House (20 wood) and Santa's Workshop.";
    public static bool IsPaused => NorthPoleMatch.Finished || (NorthPoleNetwork.Active ? !NorthPoleNetwork.InMatch : instance != null && instance.page != Page.Level);
    public static bool LocalInputBlocked => IsPaused || instance != null && instance.page != Page.Level || SettingsInputBlocked;
    internal static bool SettingsInputBlocked => NorthPoleMenuUI.Active && !NorthPoleNetwork.Active && SnowmanEnemyGame.Instance != null && SnowmanEnemyGame.Instance.ShowSettings;
    public static bool DwarfIsPlayerControlled => PlayingEvilDwarf || NorthPoleNetwork.IsHost;
    public static bool PointerOverButton => instance != null &&
        (LocalInputBlocked || !NorthPoleMenuUI.Active && ExitButton.Contains(NorthPoleGui.Pointer) || NorthPoleNetwork.Active && NorthPoleNetwork.StatusRect.Contains(NorthPoleGui.Pointer));

    static Rect ExitButton => new Rect(728, 16, 180, 28);
    Page page;
    bool levelStarted;
    bool initialPlayerFollowPending;
    Scene level;
    float previousTimeScale;
    bool previousAudioPause;
    NorthPoleShowreels showreels;
    internal Page CurrentPage => page;
    internal bool LevelStarted => levelStarted;
    internal bool SelectedEvilDwarf { get => selectedEvilDwarf; set => selectedEvilDwarf = value; }
    internal NorthPoleShowreels Showreels => showreels;
    internal void Navigate(Page next) { page = next; NorthPoleUIInput.ResetActions(); NorthPoleUIInput.ConsumeRelease(); }
    internal void StartSelectedLevel()
    {
        if (levelStarted) { Restart(); return; }
        PlayingEvilDwarf = selectedEvilDwarf;
        levelStarted = true; initialPlayerFollowPending = true; NorthPoleMatch.Begin(); Resume();
    }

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
        instance.gameObject.AddComponent<NorthPoleMatch>();
        instance.level = santa.gameObject.scene;
        instance.showreels = new NorthPoleShowreels(santa);
        instance.gameObject.AddComponent<NorthPoleMenuUI>().Initialize(instance);
        bool restarting = restartingLevelPath == instance.level.path;
        restartingLevelPath = null;
        instance.levelStarted = restarting;
        instance.initialPlayerFollowPending = restarting;
        if (NorthPoleNetwork.Active)
        {
            PlayingEvilDwarf = NorthPoleNetwork.LocalFaction == NorthPoleSide.Dwarf;
            instance.levelStarted = true;
            instance.page = Page.Level;
            NorthPoleNetwork.LevelLoaded();
        }
        else if (!restarting) instance.OpenHome();
        else NorthPoleMatch.Begin();
    }

    internal void OpenHome()
    {
        NorthPoleUIInput.ResetActions(); NorthPoleUIInput.ConsumeRelease();
        previousTimeScale = Time.timeScale;
        previousAudioPause = AudioListener.pause;
        page = Page.Home;
        if (!NorthPoleNetwork.InMatch) Time.timeScale = 0;
        AudioListener.pause = true;
    }

    internal void Resume()
    {
        if(NorthPoleMatch.Finished)return;
        if(DwarfIsPlayerControlled && !NorthPoleNetwork.IsClient)TopHatSnowmanSpawns.Instance?.ConfigurePlayerMode();
        Time.timeScale = NorthPoleNetwork.InMatch ? 1 : previousTimeScale;
        AudioListener.pause = previousAudioPause;
        page = Page.Level;
    }

    public static void BeginNetworkLevel(bool dwarf, string path)
    {
        if (instance == null) throw new System.InvalidOperationException("Open a Santa scene before starting a match.");
#if !UNITY_EDITOR
        if (!Application.CanStreamedLevelBeLoaded(path)) throw new System.InvalidOperationException("The host's scene is not in this build. Use the same game build on both PCs.");
#endif
        PlayingEvilDwarf = selectedEvilDwarf = dwarf;
        restartingLevelPath = path;
        instance.page = Page.Restarting;
#if UNITY_EDITOR
        UnityEditor.SceneManagement.EditorSceneManager.LoadSceneAsyncInPlayMode(path, new LoadSceneParameters(LoadSceneMode.Single));
#else
        SceneManager.LoadSceneAsync(path, LoadSceneMode.Single);
#endif
    }
    public static void NetworkStarted()
    {
        if (instance == null) return;
        NorthPoleMatch.Begin();
        instance.previousTimeScale = 1;
        instance.previousAudioPause = false;
        instance.page = Page.Level;
        instance.initialPlayerFollowPending = true;
        Time.timeScale = 1;
        AudioListener.pause = false;
    }
    public static void ReturnFromNetwork()
    {
        // Reload restores disabled client-side components and clears all match state.
        restartingLevelPath = null;
        PlayingEvilDwarf = selectedEvilDwarf = false;
        Time.timeScale = 1; AudioListener.pause = false;
        if (instance == null) return;
        instance.page = Page.Restarting;
#if UNITY_EDITOR
        UnityEditor.SceneManagement.EditorSceneManager.LoadSceneAsyncInPlayMode(instance.level.path, new LoadSceneParameters(LoadSceneMode.Single));
#else
        SceneManager.LoadSceneAsync(instance.level.path, LoadSceneMode.Single);
#endif
    }

    internal void Restart()
    {
        PlayingEvilDwarf = selectedEvilDwarf;
        previousTimeScale = 1;
        Time.timeScale = previousTimeScale;
        AudioListener.pause = previousAudioPause;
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

    internal static void ExitToWindows()
    {
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }

    void Update()
    {
        NorthPoleNetwork.TryCommandLine();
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
        if (NorthPoleMenuUI.Active)
        {
            if (page == Page.Showreels && showreels.ViewingCharacter) showreels.CurrentViewer?.DrawHealthBars();
            return;
        }
        if (NorthPoleNetwork.Active && !NorthPoleNetwork.InMatch) { NorthPoleNetwork.DrawWaiting(); return; }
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
            if (page == Page.Network)
            {
                if (NorthPoleNetwork.DrawSetup(center, top + 85)) page = Page.Home;
                return;
            }
            if (NorthPoleNetwork.InMatch)
            {
                GUI.Label(new Rect(center - 350, top + 100, 700, 80), "The match keeps running while this menu is open.\nYour character stops until you return.", copy);
                if (GUI.Button(action, "Return to match", button)) Resume();
                action.y += 76;
                if (GUI.Button(action, "Leave match", button)) NorthPoleNetwork.Leave();
                return;
            }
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
            if (GUI.Button(action, "Two players — Host / Join", button)) page = Page.Network;
            action.y += 76;
            if (GUI.Button(action, "Exit to Windows", button)) ExitToWindows();
            if (!string.IsNullOrEmpty(NorthPoleNetwork.LastMessage))
                GUI.Label(new Rect(center - 400, action.y + 66, 800, 55), NorthPoleNetwork.LastMessage, copy);
        }
        finally { GUI.depth = previousDepth; }
    }

    void OnDestroy()
    {
        if (instance != this) return;
        if (page != Page.Level && page != Page.Restarting) Resume();
        showreels?.Dispose();
        instance = null;
    }
}
