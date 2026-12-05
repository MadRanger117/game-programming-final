using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace ZombieEscape.EditorTools
{
    /// <summary>
    /// One-click project setup: creates the template materials (so URP Lit is included in builds),
    /// the ZombieEscape scene containing only the GameBootstrap, and registers it in Build Settings.
    /// Menu: Zombie Escape / Setup Project.
    /// </summary>
    public static class ZombieEscapeSetup
    {
        public const string ScenePath = "Assets/Scenes/ZombieEscape.unity";
        const string ResDir = "Assets/_Project/Resources";

        [MenuItem("Zombie Escape/Setup Project (scene + materials)")]
        public static void Setup()
        {
            Directory.CreateDirectory(ResDir);
            var lit = Shader.Find("Universal Render Pipeline/Lit");
            if (lit == null) { Debug.LogError("URP Lit shader not found"); return; }

            CreateMat(ResDir + "/ZE_Lit.mat", lit, false);
            CreateMat(ResDir + "/ZE_LitEmissive.mat", lit, true);
            var glass = CreateMat(ResDir + "/ZE_Glass.mat", lit, false);
            Mats.MakeTransparent(glass);
            EditorUtility.SetDirty(glass);

            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var go = new GameObject("GameBootstrap");
            go.AddComponent<GameBootstrap>();
            EditorSceneManager.SaveScene(scene, ScenePath);

            var scenes = EditorBuildSettings.scenes.Where(s => s.path != ScenePath).ToList();
            scenes.Insert(0, new EditorBuildSettingsScene(ScenePath, true));
            foreach (var s in scenes.Skip(1)) s.enabled = false;
            EditorBuildSettings.scenes = scenes.ToArray();

            PlayerSettings.productName = "Zombie Puzzle Escape Room";
            AssetDatabase.SaveAssets();
            Debug.Log("[ZombieEscape] Setup complete: " + ScenePath);
        }

        static Material CreateMat(string path, Shader shader, bool emissive)
        {
            var m = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (m == null)
            {
                m = new Material(shader);
                AssetDatabase.CreateAsset(m, path);
            }
            m.shader = shader;
            if (emissive)
            {
                m.EnableKeyword("_EMISSION");
                m.SetColor("_EmissionColor", Color.white);
                m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
            }
            EditorUtility.SetDirty(m);
            return m;
        }

        /// <summary>Batch-mode entry: Unity -batchmode -executeMethod ZombieEscape.EditorTools.ZombieEscapeSetup.SetupBatch</summary>
        public static void SetupBatch()
        {
            try { Setup(); EditorApplication.Exit(0); }
            catch (Exception e) { Debug.LogException(e); EditorApplication.Exit(1); }
        }

        [MenuItem("Zombie Escape/Open Game Scene")]
        public static void OpenScene()
        {
            if (EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
                EditorSceneManager.OpenScene(ScenePath);
        }
    }

    /// <summary>
    /// When the editor is started with -zeAutoTest, opens the game scene and enters Play mode; the
    /// runtime AutoTest component then plays through the whole game and exits the editor.
    /// </summary>
    [InitializeOnLoad]
    static class AutoTestLauncher
    {
        static AutoTestLauncher()
        {
            if (!Environment.GetCommandLineArgs().Contains("-zeAutoTest")) return;
            // In -batchmode the editor doesn't tick the player loop on its own, and Unity's own startup
            // exceptions can trip Error Pause, so Play mode would sit on its first frame. Pump it manually.
            // (Registered on every domain reload, including the one on entering Play mode.)
            if (Application.isBatchMode)
            {
                EditorApplication.update += () =>
                {
                    if (!EditorApplication.isPlaying) return;
                    if (EditorApplication.isPaused) EditorApplication.isPaused = false;
                    EditorApplication.QueuePlayerLoopUpdate();
                };
            }
            if (EditorApplication.isPlayingOrWillChangePlaymode) return;
            EditorApplication.delayCall += () =>
            {
                if (!File.Exists(ZombieEscapeSetup.ScenePath)) ZombieEscapeSetup.Setup();
                EditorSceneManager.OpenScene(ZombieEscapeSetup.ScenePath);
                EditorApplication.isPlaying = true;
            };
        }
    }
}
