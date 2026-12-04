using System;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace ZombieEscape
{
    /// <summary>
    /// Entry point (the only object in the ZombieEscape scene). Builds the level, player, systems and UI.
    /// Restarting reloads the scene, so every attempt starts from a clean, identical state.
    /// </summary>
    public class GameBootstrap : MonoBehaviour
    {
        public LevelRefs Level { get; private set; }
        public static GameBootstrap Current { get; private set; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() { Current = null; }

        void Awake()
        {
            Current = this;
            Mats.Init();
            Journal.Clear();
            NavBaker.Clear();
            Inventory.Clear();
            ZombieAI.Silenced = false;

            // indoor lighting environment
            RenderSettings.skybox = null;
            RenderSettings.ambientMode = AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(0.075f, 0.068f, 0.065f);
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.ExponentialSquared;
            RenderSettings.fogColor = new Color(0.02f, 0.018f, 0.016f);
            RenderSettings.fogDensity = 0.012f;
            RenderSettings.defaultReflectionMode = DefaultReflectionMode.Custom;

            var gm = gameObject.AddComponent<GameManager>();
            gameObject.AddComponent<Progression>();
            new GameObject("Audio").AddComponent<AudioManager>();

            var levelRoot = new GameObject("Level").transform;
            Level = LevelBuilder.Build(levelRoot);

            bool baked = NavBaker.Bake(new Bounds(new Vector3(10f, -1f, 31f), new Vector3(36f, 14f, 76f)));
            if (!baked) Debug.LogError("[ZombieEscape] NavMesh did not bake - zombies will not move.");

            CreatePlayer(gm);

            new GameObject("PostFX").AddComponent<PostFX>();
            UIManager.Create();

            var wd = gameObject.AddComponent<WaveDirector>();
            wd.Points = Level.Spawns;

            var atmos = gameObject.AddComponent<AtmosphereDirector>();
            atmos.WarmLights = Level.WarmLights;
            atmos.BunkerMain = Level.BunkerMain;
            atmos.BunkerEmergency = Level.BunkerEmergency;
            atmos.MovableChairs = Level.MovableChairs;
            atmos.BookFallPoints = Level.BookFallPoints;
            atmos.UpsideDownChair = Level.UpsideDownChair;
            atmos.UpsideDownTarget = Level.UpsideDownTarget;
            atmos.SecurityCam = Level.SecurityCam;
            atmos.BunkerHum = Level.BunkerHum;
            atmos.HallPowered = Level.HallPowered;
            atmos.DimUntilPower = Level.DimUntilPower;

            var ev = gameObject.AddComponent<EnvironmentalEvents>();
            ev.Level = Level;
            gameObject.AddComponent<HintSystem>();
            var end = gameObject.AddComponent<EndingSequence>();
            end.Level = Level;
            atmos.HallwayPoints = new[] { new Vector3(16f, 1f, 13.75f), new Vector3(1.75f, 1f, 24f), new Vector3(6f, 1f, 13.75f) };
        }

        void Start()
        {
            var gm = GameManager.I;
            if (GameManager.SkipMenuOnLoad)
            {
                GameManager.SkipMenuOnLoad = false;
                gm.StartGame();
                UIManager.I.FadeIn(1.5f);
            }
            else gm.ShowMenu();

            if (Array.IndexOf(Environment.GetCommandLineArgs(), "-zeAutoTest") >= 0)
                gameObject.AddComponent<AutoTest>();
        }

        void CreatePlayer(GameManager gm)
        {
            var p = new GameObject("Player");
            p.layer = PlayerInteractor.IgnoreRaycastLayer;
            p.transform.position = Level.PlayerStart;
            var cc = p.AddComponent<CharacterController>();
            cc.height = 1.8f;
            cc.radius = 0.3f;
            cc.center = new Vector3(0, 0.9f, 0);
            cc.stepOffset = 0.35f;
            cc.slopeLimit = 46f;
            cc.skinWidth = 0.03f;

            var camGo = new GameObject("PlayerCamera");
            camGo.tag = "MainCamera";
            camGo.transform.SetParent(p.transform, false);
            camGo.transform.localPosition = new Vector3(0, 1.65f, 0);
            var cam = camGo.AddComponent<Camera>();
            cam.nearClipPlane = 0.05f;
            cam.farClipPlane = 80f;
            cam.fieldOfView = GameSettings.Fov;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = Color.black;
            var data = cam.GetUniversalAdditionalCameraData();
            data.renderPostProcessing = true;
            data.antialiasing = AntialiasingMode.SubpixelMorphologicalAntiAliasing;
            camGo.AddComponent<AudioListener>();

            var hold = new GameObject("HoldPoint").transform;
            hold.SetParent(camGo.transform, false);
            hold.localPosition = new Vector3(0.28f, -0.25f, 0.5f);

            var flash = new GameObject("Flashlight").AddComponent<Light>();
            flash.transform.SetParent(camGo.transform, false);
            flash.transform.localPosition = new Vector3(0.2f, -0.15f, 0.1f);
            flash.type = LightType.Spot;
            flash.spotAngle = 55f;
            flash.innerSpotAngle = 25f;
            flash.range = 14f;
            flash.intensity = 2.2f;
            flash.color = new Color(1f, 0.95f, 0.85f);
            flash.shadows = LightShadows.Soft;
            flash.enabled = false;

            var fpc = p.AddComponent<FirstPersonController>();
            fpc.Cam = cam;
            fpc.Flashlight = flash;
            var inter = p.AddComponent<PlayerInteractor>();
            inter.Cam = cam;
            inter.HoldPoint = hold;
            var hp = p.AddComponent<PlayerHealth>();

            fpc.Teleport(Level.PlayerStart, Level.PlayerYaw, 4f);

            gm.Player = fpc;
            gm.Interactor = inter;
            gm.Health = hp;
        }
    }
}
