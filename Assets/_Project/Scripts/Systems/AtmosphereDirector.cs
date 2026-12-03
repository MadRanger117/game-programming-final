using System.Collections.Generic;
using UnityEngine;

namespace ZombieEscape
{
    /// <summary>
    /// Progressive distortion: music, ambience pitch, light flicker, light tint, fog, post-processing and
    /// scripted "the building is changing" events (moved chairs, distant steps, knocks, whispers, falling books).
    /// Driven by the wave stage plus which area the player is in. Never touches the UI, so clues stay readable.
    /// </summary>
    public class AtmosphereDirector : MonoBehaviour
    {
        public static AtmosphereDirector I { get; private set; }

        public List<Light> CafeLights = new List<Light>();
        public List<Light> WarmLights = new List<Light>();      // café + hallway + bookstore (tinted over time)
        public List<FlickerLight> BunkerMain = new List<FlickerLight>();
        public List<FlickerLight> HallPowered = new List<FlickerLight>();   // dark until the hallway fuse box is fixed
        public List<Light> DimUntilPower = new List<Light>();               // dim hallway lights, full brightness after
        public List<Light> BunkerEmergency = new List<Light>();
        public List<Transform> MovableChairs = new List<Transform>();
        public List<Vector3> BookFallPoints = new List<Vector3>();
        public Transform UpsideDownChair;     // appears stacked on a table at stage 1
        public Vector3 UpsideDownTarget;
        public Camera SecurityCam;
        public AudioSource BunkerHum;
        public Vector3[] HallwayPoints;

        static readonly float[] Dread = { 0f, 0.35f, 0.6f, 0.85f, 1f };
        static readonly float[] Flicker = { 0.004f, 0.02f, 0.045f, 0.08f, 0.13f };
        static readonly float[] CafeAmb = { 0.45f, 0.3f, 0.12f, 0.05f, 0f };
        static readonly float[] AmbPitch = { 1f, 0.96f, 0.9f, 0.84f, 0.8f };
        static readonly float[] Vig = { 0.26f, 0.3f, 0.35f, 0.4f, 0.46f };
        static readonly float[] Sat = { 0f, -8f, -18f, -26f, -32f };
        static readonly float[] Chroma = { 0f, 0f, 0.05f, 0.12f, 0.2f };
        static readonly Color[] Tint =
        {
            Color.white, new Color(1f, 0.97f, 0.9f), new Color(0.9f, 0.95f, 0.85f), new Color(0.8f, 0.9f, 0.82f), new Color(0.75f, 0.85f, 0.85f)
        };

        readonly Dictionary<Light, Color> baseColors = new Dictionary<Light, Color>();
        float eventTimer = 40f;
        bool chairPlaced;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() { I = null; }

        void Awake() { I = this; }
        void OnDestroy() { if (I == this) I = null; }

        void Start()
        {
            foreach (var l in WarmLights) if (l != null) baseColors[l] = l.color;
            Progression.I.FlagSet += OnFlag;
            if (BunkerHum != null) BunkerHum.volume = 0.12f;
        }

        void OnFlag(Flag f)
        {
            if (f == Flag.HallPowerRestored) StartCoroutine(PowerOnHall());
            if (f == Flag.PowerRestored)
            {
                foreach (var b in BunkerMain) b.PoweredOff = false;
                foreach (var e in BunkerEmergency) e.intensity *= 0.4f;
                if (BunkerHum != null) BunkerHum.volume = 0.45f;
            }
        }

        System.Collections.IEnumerator PowerOnHall()
        {
            // lights come on one after another down the hallway and into the shop, with a stutter
            foreach (var l in DimUntilPower)
            {
                if (l == null) continue;
                var fl = l.GetComponent<FlickerLight>();
                if (fl != null) fl.BaseIntensity *= 1.8f; else l.intensity *= 1.8f;
            }
            foreach (var fl in HallPowered)
            {
                if (fl == null) continue;
                fl.PoweredOff = false;
                fl.Kick(0.5f);
                AudioManager.At(Sfx.Tick, fl.transform.position, 0.5f, 0.7f, 14f);
                yield return new WaitForSeconds(0.22f);
            }
        }

        int Stage => WaveDirector.I != null ? WaveDirector.I.Stage : 0;

        void Update()
        {
            if (GameManager.I != null && GameManager.I.CinematicLock) return; // the ending drives everything itself
            int s = Mathf.Clamp(Stage, 0, 4);
            var area = Progression.I != null ? Progression.I.CurrentArea : Area.Cafe;
            bool under = area == Area.Bunker || area == Area.Stairs || area == Area.Exit || area == Area.Memory;
            bool silent = Progression.Has(Flag.MemorySolved);

            var am = AudioManager.I;
            if (am != null && silent)
            {
                am.AmbienceVolume = 0f;
                am.MusicVolume = 0f;
            }
            else if (am != null)
            {
                am.MusicWarp = s >= 2 ? 0.5f + 0.25f * (s - 2) : 0f;
                am.Dread = Mathf.Max(Dread[s], under ? 0.7f : 0f);
                float cafeVol = CafeAmb[s];
                if (area != Area.Cafe) cafeVol *= area == Area.Hallway ? 0.45f : 0.15f;
                am.AmbienceVolume = cafeVol;
                am.AmbiencePitch = AmbPitch[s];
            }

            FlickerLight.GlobalChance = Flicker[s];

            float dt = Time.deltaTime;
            foreach (var l in WarmLights)
            {
                if (l == null || !baseColors.TryGetValue(l, out var bc)) continue;
                var target = bc * Tint[s];
                var fl = l.GetComponent<FlickerLight>();
                if (fl != null) fl.BaseColor = target;
                l.color = Color.Lerp(l.color, target, dt * 0.5f);
            }

            var fx = PostFX.I;
            if (fx != null)
            {
                fx.TargetVignette = Vig[s] + (under ? 0.05f : 0f);
                fx.TargetSaturation = Sat[s];
                fx.TargetChroma = Chroma[s];
            }

            RenderSettings.fogDensity = Mathf.Lerp(RenderSettings.fogDensity, (under ? 0.045f : 0.012f) + s * 0.004f, dt);

            if (SecurityCam != null) SecurityCam.enabled = area == Area.Bunker;

            // the upside-down chair: something re-arranged the café while you were away
            if (!chairPlaced && s >= 1 && UpsideDownChair != null && area != Area.Cafe)
            {
                chairPlaced = true;
                UpsideDownChair.SetPositionAndRotation(UpsideDownTarget, Quaternion.Euler(180, Random.Range(0, 360), 0));
            }

            var gm = GameManager.I;
            if (gm == null || gm.State != GameState.Playing || silent || gm.CinematicLock) return;
            eventTimer -= dt;
            if (eventTimer <= 0)
            {
                // controlled: a few ambient events, not a constant barrage (the big beats are scripted)
                eventTimer = Random.Range(30f, 60f) / (1f + s * 0.25f);
                RandomEvent(s, area);
            }
        }

        void RandomEvent(int s, Area area)
        {
            var gm = GameManager.I;
            Vector3 pp = gm.Player.transform.position;
            int roll = Random.Range(0, s == 0 ? 2 : 6);
            switch (roll)
            {
                case 0: // distant footsteps from an empty hallway
                    if (HallwayPoints != null && HallwayPoints.Length > 0)
                    {
                        var p = HallwayPoints[Random.Range(0, HallwayPoints.Length)];
                        if (Vector3.Distance(p, pp) > 6f) AudioManager.At(Sfx.DistantSteps, p, 0.7f, Random.Range(0.85f, 1f), 30f);
                    }
                    break;
                case 1: // a chair has moved when you weren't looking
                    MoveChairUnseen();
                    break;
                case 2:
                    AudioManager.At(Sfx.Knock, pp + Random.onUnitSphere * 6f, 0.6f, Random.Range(0.8f, 1f), 30f);
                    break;
                case 3:
                    AudioManager.At(Sfx.Whisper, gm.Player.Cam.transform.position + gm.Player.transform.right * (Random.value < 0.5f ? -1.5f : 1.5f), 0.5f, Random.Range(0.8f, 1.1f), 8f);
                    break;
                case 4:
                    DropBook(pp);
                    break;
                default:
                    AudioManager.At(Sfx.DistantMoan, pp + Random.onUnitSphere * 10f, 0.55f, Random.Range(0.8f, 1.05f), 40f);
                    break;
            }
        }

        void MoveChairUnseen()
        {
            if (MovableChairs.Count == 0) return;
            var cam = GameManager.I.Player.Cam.transform;
            var c = MovableChairs[Random.Range(0, MovableChairs.Count)];
            Vector3 to = c.position - cam.position;
            if (Vector3.Dot(cam.forward, to.normalized) > 0.3f) return; // only when not visible
            c.rotation = Quaternion.Euler(0, c.eulerAngles.y + Random.Range(-70f, 70f), 0);
            AudioManager.At(Sfx.ImpactWood, c.position, 0.5f, 0.6f, 18f);
        }

        void DropBook(Vector3 pp)
        {
            if (BookFallPoints.Count == 0) return;
            Vector3 best = BookFallPoints[0];
            float bd = float.MaxValue;
            foreach (var p in BookFallPoints)
            {
                float d = Vector3.Distance(p, pp);
                if (d > 3f && d < bd) { bd = d; best = p; }
            }
            if (bd > 14f) return;
            var go = B.LBox(B.Root, "FallenBook", Vector3.zero, new Vector3(0.05f, 0.24f, 0.17f),
                Mats.Lit(Color.HSVToRGB(Random.value, 0.5f, 0.45f), 0.2f), true);
            go.transform.position = best;
            var rb = go.AddComponent<Rigidbody>();
            rb.mass = 0.4f;
            rb.AddForce(Random.insideUnitSphere * 0.6f + Vector3.up * 0.3f, ForceMode.VelocityChange);
            rb.AddTorque(Random.insideUnitSphere * 4f, ForceMode.VelocityChange);
            AudioManager.At(Sfx.BookThud, best, 0.8f, 1f, 20f);
            BookFallPoints.Remove(best);
        }
    }
}
