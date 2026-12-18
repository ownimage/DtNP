// Copy into the isolated project's Assets/Editor; run ChristmasModelChecks.Run.
using System;
using System.IO;
using System.Linq;
using System.Reflection;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

[InitializeOnLoad]
public static class ChristmasModelChecks
{
    const BindingFlags Flags = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
    const string Key = "ChristmasModelChecks";
    static readonly string[] Names = { "Santas_Workshop", "Gingerbread_house", "Gingerbread_man" };
    static readonly string[] Scenes = { "SantaExploration", "NorthPoleBaseBuilding" };
    static ChristmasModelChecks() { EditorApplication.update += Update; }
    public static void Run() { SessionState.SetBool(Key, true); SessionState.SetInt(Key + "Scene", 0); Next(); }
    static void Next()
    {
        SessionState.SetBool(Key + "Done", false);
        SessionState.SetFloat(Key + "Start", (float)EditorApplication.timeSinceStartup);
        EditorSceneManager.OpenScene("Assets/Scenes/" + Scenes[SessionState.GetInt(Key + "Scene", 0)] + ".unity");
        EditorApplication.EnterPlaymode();
    }
    static object Field(object o, string n) => o.GetType().GetField(n, Flags).GetValue(o);
    static object Call(object o, string n, params object[] args) => o.GetType().GetMethod(n, Flags).Invoke(o, args);
    static void Set(object o, string n, object v) => o.GetType().GetField(n, Flags).SetValue(o, v);
    static T Prop<T>(object o, string n) => (T)o.GetType().GetProperty(n, Flags).GetValue(o);
    static void Check(bool ok, string message) { if (!ok) throw new Exception(message); Debug.Log("CHRISTMAS_CHECK_OK " + message); }
    static void Update()
    {
        if (!SessionState.GetBool(Key, false)) return;
        try
        {
            if (EditorApplication.timeSinceStartup - SessionState.GetFloat(Key + "Start", 0) > 240) throw new Exception("Christmas checks timeout");
            if (SessionState.GetBool(Key + "Done", false))
            {
                if (EditorApplication.isPlayingOrWillChangePlaymode) return;
                int scene = SessionState.GetInt(Key + "Scene", 0) + 1; SessionState.SetInt(Key + "Scene", scene);
                if (scene < Scenes.Length) Next(); else { SessionState.SetBool(Key, false); Debug.Log("CHRISTMAS_SHOWREELS_ALL_OK"); EditorApplication.Exit(0); }
                return;
            }
            if (!EditorApplication.isPlaying || Time.unscaledTime < 2) return;
            Check(NorthPoleHome.IsPaused && Time.timeScale == 0, "home remains paused");
            var game = SnowmanEnemyGame.Instance; var santa = game.Player.transform.position;
            int count = TopHatSnowmanSpawns.Instance.AliveCount;
            TreeTypeChecks.Check();
            var gallery = (NorthPoleShowreels)Field(UnityEngine.Object.FindAnyObjectByType<NorthPoleHome>(), "showreels");
            gallery.Update();
            foreach (string name in Names)
            {
                var prefab = Resources.Load<GameObject>("Christmas/" + name);
                Check(prefab != null && prefab.name == name, name + " native prefab");
                var colliders = prefab.GetComponentsInChildren<MeshCollider>(true);
                Check(colliders.Length == (name == "Gingerbread_man" ? 4 : 1), name + " collision pieces");
                foreach (var c in colliders) Check(c.sharedMesh != null && c.enabled, name + " collision enabled");
                if (name == "Gingerbread_man")
                    Check(colliders.Sum(c => c.sharedMesh.triangles.Length / 3) == 396, "cookie silhouette collision");
                else Check(colliders[0].sharedMesh.triangles.Length == 372, name + " preserved 124-triangle collision");
                object tile = null;
                foreach (var t in (Array)Field(gallery, "tiles")) if ((string)Field(t, "Name") == name) tile = t;
                Check(tile != null && Field(tile, "Viewer") != null, name + " gallery entry");
                var viewer = Field(tile, "Viewer"); var camera = (Camera)Field(viewer, "camera");
                Render(camera, name + "-portrait"); gallery.Update();
                Check(Prop<Texture>(viewer, "Portrait") != null, name + " rendered portrait");
                Set(gallery, "requested", tile); gallery.Update();
                Check(gallery.ViewingCharacter && Prop<bool>(viewer, "CanRestart"), name + " opens with Restart");
                var reel = Field(viewer, "christmas"); var model = (GameObject)Field(reel, "model");
                foreach (var c in model.GetComponentsInChildren<Collider>(true)) Check(!c.enabled, name + " preview collision disabled");
                Check(model.GetComponentsInChildren<MonoBehaviour>().Length == 0, name + " no live AI/input/economy scripts");
                var bounds = Prop<Bounds>(reel, "Bounds");
                Check(Mathf.Abs(bounds.min.y) < .01f && Mathf.Abs(bounds.size.y - (name == "Gingerbread_man" ? 2.2f : name == "Santas_Workshop" ? 8 : 5)) < .02f, name + " grounded game scale");
                Render(camera, name + "-open");
                if (name == "Gingerbread_man")
                {
                    Check(Prop<bool>(reel, "Walking"), "walk clip is linked");
                    Call(viewer, "Restart");
                    var skin = model.GetComponentInChildren<SkinnedMeshRenderer>();
                    Check(skin != null && skin.bones.Length == 13 && skin.sharedMesh.bindposes.Length == 13, "cookie rig");
                    Check(skin.sharedMesh.triangles.Length / 3 == 5602, "low-poly cookie surface");
                    var hip = skin.bones[0];
                    var walkStart = hip.localPosition;
                    var knees = new[] {skin.bones[2], skin.bones[4]};
                    float KneeSpacing() => Vector3.Distance(knees[0].position, knees[1].position);
                    float walkingWidth = KneeSpacing();
                    var rotations = Array.ConvertAll(skin.bones, b => b.localRotation);
                    for (int i = 0; i < skin.bones.Length; i++)
                    {
                        var m = skin.sharedMesh.bindposes[i].inverse;
                        skin.bones[i].SetPositionAndRotation(skin.transform.TransformPoint(m.GetColumn(3)), skin.transform.rotation * m.rotation);
                    }
                    var bake = new Mesh(); skin.BakeMesh(bake); var before = bake.vertices;
                    // Validate the imported bind pose independently of the walk.
                    var source = skin.sharedMesh.vertices; float restError = 0;
                    Check(walkingWidth < .75f * KneeSpacing(), "walking stance narrower than spread cookie pose");
                    for (int i = 0; i < source.Length; i++) restError = Mathf.Max(restError, Vector3.Distance(before[i], Vector3.Scale(source[i], skin.transform.lossyScale)));
                    Debug.Log("CHRISTMAS_SKIN_DIAGNOSTIC source=" + source[0] + " baked=" + before[0] + " scale=" + skin.transform.lossyScale + " root=" + skin.rootBone.name);
                    Check(restError < .001f, "skin rest matches source surface: " + restError);
                    for (int i = 0; i < skin.bones.Length; i++) skin.bones[i].localRotation = rotations[i];
                    hip.localPosition = walkStart;
                    skin.BakeMesh(bake); before = bake.vertices;
                    var leftShoulder = Array.Find(skin.bones, b => b.name.EndsWith("LeftForeArm"));
                    var rightShoulder = Array.Find(skin.bones, b => b.name.EndsWith("RightForeArm"));
                    var leftHand = Array.Find(skin.bones, b => b.name.EndsWith("LeftHand"));
                    var rightHand = Array.Find(skin.bones, b => b.name.EndsWith("RightHand"));
                    Check(leftHand.position.y < leftShoulder.position.y - .12f && rightHand.position.y < rightShoulder.position.y - .12f, "both arms lowered from raised pose");
                    for (int i = 0; i < 25; i++) Call(viewer, "AdvanceChristmas", .01f);
                    skin.BakeMesh(bake); var after = bake.vertices; float movement = 0;
                    for (int i = 0; i < before.Length; i++) movement = Mathf.Max(movement, Vector3.Distance(before[i], after[i]));
                    Check(movement > .01f && movement < .5f, "walk deforms actual skin while paused: " + movement);
                    Call(viewer, "PositionCamera");
                    var left = Array.Find(skin.bones, t => t.name.EndsWith("LeftForeArm"));
                    var right = Array.Find(skin.bones, t => t.name.EndsWith("RightForeArm"));
                    var leftStride = left.localRotation; var rightStride = right.localRotation;
                    for (int i = 0; i < 50; i++) Call(viewer, "AdvanceChristmas", .01f);
                    Check(Quaternion.Angle(leftStride, left.localRotation) > 50 && Quaternion.Angle(rightStride, right.localRotation) > 50, "both arms swing through opposite strides");
                    Call(viewer, "PositionCamera");
                    Render(camera, name + "-stride");
                    Call(viewer, "Restart"); skin.BakeMesh(bake); after = bake.vertices; float reset = 0;
                    for (int i = 0; i < before.Length; i++) reset = Mathf.Max(reset, Vector3.Distance(before[i], after[i]));
                    Check(reset < .001f, "Restart restores initial walk pose");
                    for (int i = 0; i < 100; i++) Call(viewer, "AdvanceChristmas", .01f);
                    skin.BakeMesh(bake); after = bake.vertices; reset = 0;
                    for (int i = 0; i < before.Length; i++) reset = Mathf.Max(reset, Vector3.Distance(before[i], after[i]));
                    Check(reset < .001f, "walk loops continuously");
                    UnityEngine.Object.DestroyImmediate(bake);
                    Call(viewer, "Restart");
                    var startPosition = model.transform.position; var cameraStart = camera.transform.position;
                    var pan = new Vector3(.65f, .15f, -.3f);
                    Set(viewer, "focus", (Vector3)Field(viewer, "focus") + pan);
                    Set(viewer, "yaw", 47f); Set(viewer, "pitch", 31f); Call(viewer, "ZoomBy", .8f);
                    Call(viewer, "PositionCamera"); cameraStart = camera.transform.position;
                    var initialOffset = (Vector3)Field(viewer, "focus") - Prop<Vector3>(viewer, "ViewCenter");
                    for (int i = 0; i < 200; i++) Call(viewer, "AdvanceChristmas", .01f);
                    Call(viewer, "PositionCamera");
                    var translation = model.transform.position - startPosition;
                    Check(translation.magnitude > 1.45f && translation.magnitude < 1.55f, "walk travels at 0.75 metres per second");
                    Check(Vector3.Distance(camera.transform.position - cameraStart, translation) < .002f, "camera tracks character translation");
                    Check(Vector3.Distance((Vector3)Field(viewer, "focus") - Prop<Vector3>(viewer, "ViewCenter"), initialOffset) < .002f, "follow retains manual pan offset");
                    Check(Mathf.Abs((float)Field(viewer, "yaw") - 47) < .001f && Mathf.Abs((float)Field(viewer, "pitch") - 31) < .001f, "follow retains manual orbit");
                    Check(Mathf.Abs((float)Field(viewer, "zoom") - .8f) < .001f, "follow retains manual zoom");
                    Call(viewer, "Recenter"); Call(viewer, "PositionCamera");
                    Check(Vector3.Distance((Vector3)Field(viewer, "focus"), Prop<Vector3>(viewer, "ViewCenter")) < .001f, "Recenter targets moving character");
                    Render(camera, name + "-tracking");
                    Call(viewer, "Restart");
                    float seconds = 2 * Mathf.PI * 4 / .75f;
                    int steps = Mathf.FloorToInt(seconds / .01f);
                    for (int i = 0; i < steps; i++) Call(viewer, "AdvanceChristmas", .01f);
                    Call(viewer, "AdvanceChristmas", seconds - steps * .01f);
                    Check(Vector3.Distance(model.transform.position, startPosition) < .005f, "continuous circular route returns without teleporting");
                    Check(Quaternion.Angle(model.transform.localRotation, Quaternion.Euler(0,180,0)) < .1f, "walk faces route tangent at loop seam");
                }
                Call(viewer, "ZoomBy", .8f); Call(viewer, "UpdateView"); var position = camera.transform.position - model.transform.position;
                Call(viewer, "Restart"); Check(Vector3.Distance(position, camera.transform.position - model.transform.position) < .002f, name + " Restart retains relative camera view");
                Set(gallery, "requested", null); gallery.Update(); Check(!model.activeSelf, name + " closes cleanly");
                Set(gallery, "requested", tile); gallery.Update(); Check(model.activeSelf, name + " reopens");
                Set(gallery, "requested", null); gallery.Update();
            }
            object treeTile = null;
            foreach (var t in (Array)Field(gallery, "tiles")) if ((string)Field(t, "Name") == "Tree Harvesting") treeTile = t;
            Set(gallery, "requested", treeTile); gallery.Update();
            var treeViewer = Field(treeTile, "Viewer"); var treeReel = Field(treeViewer, "tree");
            var previewTree = (HarvestableTree)Field(treeReel, "tree");
            Check(previewTree.GetComponentInChildren<MeshFilter>().sharedMesh == Resources.Load<GameObject>(NorthPoleTreeType.Resource).GetComponentInChildren<MeshFilter>().sharedMesh, "Tree Harvesting reel uses second tree type");
            Render((Camera)Field(treeViewer, "camera"), "Tree_02-harvesting");
            for (int i = 0; i < 400; i++) Call(treeReel, "Advance", .01f);
            Check(previewTree.State == HarvestableTree.TreeState.Falling, "showreel fells new tree");
            Set(previewTree, "animationAt", Time.unscaledTime - 1); Call(previewTree, "Update");
            var previewStump = (GameObject)Field(previewTree, "stump");
            Check(previewStump.GetComponent<Renderer>().sharedMaterial == Resources.Load<GameObject>(NorthPoleTreeType.Resource).GetComponent<NorthPoleTreeType>().StumpMaterial, "showreel keeps brown stump");
            Set(previewTree, "cutAt", Time.unscaledTime - 3); Call(previewTree, "Update");
            Set(previewTree, "animationAt", Time.unscaledTime - 3); Call(previewTree, "Update");
            Check(previewTree.CanHarvest && !HarvestableTree.Trees.Contains(previewTree), "showreel new tree regrows outside live registry");
            Set(gallery, "requested", null); gallery.Update();
            Check(NorthPoleHome.IsPaused && Time.timeScale == 0 && game.Player.transform.position == santa && TopHatSnowmanSpawns.Instance.AliveCount == count, "live session unchanged");
            gallery.Dispose();
            foreach (var tile in (Array)Field(gallery, "tiles"))
            {
                var viewer = Field(tile, "Viewer"); if (viewer != null) Check(!((GameObject)Field(viewer, "stage")).activeSelf, "stage disposed");
            }
            Debug.Log("CHRISTMAS_SCENE_OK " + Scenes[SessionState.GetInt(Key + "Scene", 0)]);
            SessionState.SetBool(Key + "Done", true); EditorApplication.ExitPlaymode();
        }
        catch (Exception ex) { Debug.LogException(ex); SessionState.SetBool(Key, false); EditorApplication.Exit(1); }
    }
    static void Render(Camera camera, string name)
    {
        ShaderUtil.allowAsyncCompilation = false;
        var previous = camera.targetTexture; var rt = new RenderTexture(1000, 800, 24); camera.targetTexture = rt;
        for (int i = 0; i < 8; i++) camera.Render();
        RenderTexture.active = rt; var tex = new Texture2D(1000, 800, TextureFormat.RGB24, false);
        tex.ReadPixels(new Rect(0, 0, 1000, 800), 0, 0); tex.Apply();
        Directory.CreateDirectory("Logs/Christmas"); File.WriteAllBytes("Logs/Christmas/" + Scenes[SessionState.GetInt(Key + "Scene", 0)] + "-" + name + ".png", tex.EncodeToPNG());
        RenderTexture.active = null; camera.targetTexture = previous; rt.Release(); UnityEngine.Object.DestroyImmediate(rt); UnityEngine.Object.DestroyImmediate(tex);
        if (previous != null) camera.Render();
    }
}
