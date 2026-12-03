using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace ZombieEscape
{
    /// <summary>
    /// Scripted, hand-placed psychological-horror beats (as opposed to the AtmosphereDirector's ambient
    /// randomness). Each fires once, at a story moment, and never blocks a puzzle:
    /// - register opens: the music tape-stops and both staff snap their heads toward you
    /// - first time in the dark bookstore: the door swings shut behind you
    /// - reading the visitor's log: every book in the shop changes colour while the page covers the screen
    /// - power restored: a figure at the far end of the hallway, gone when the light stutters
    /// - a person's shadow beside the bookstore desk lamp, with nobody casting it
    /// - a hallway light that goes out when you walk under it
    /// - the bunker: your coat, which is also still upstairs; backwards voices; the barista's greeting
    /// - the memory room: a heartbeat; when solved, the staff member who looks normal
    /// </summary>
    public class EnvironmentalEvents : MonoBehaviour
    {
        public static EnvironmentalEvents I { get; private set; }
        public LevelRefs Level;

        readonly HashSet<string> done = new HashSet<string>();
        AudioSource heartbeat;
        GameObject hallFigure, lampShadow;
        float bookstoreEnteredAt = -1, bunkerEnteredAt = -1;
        int shyCount;
        bool shyOff;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() { I = null; }

        void Awake() { I = this; }
        void OnDestroy() { if (I == this) I = null; }

        void Start()
        {
            Progression.I.FlagSet += OnFlag;
            Progression.I.AreaChanged += OnArea;
            heartbeat = new GameObject("Heartbeat").AddComponent<AudioSource>();
            heartbeat.transform.SetParent(transform, false);
            heartbeat.clip = ProcAudio.Get(Sfx.Heartbeat);
            heartbeat.loop = true;
            heartbeat.volume = 0;
            heartbeat.spatialBlend = 0;
        }

        bool Once(string key) => done.Add(key);

        Transform Cam => GameManager.I != null && GameManager.I.Player != null ? GameManager.I.Player.Cam.transform : null;
        Vector3 PlayerPos => GameManager.I.Player.transform.position;

        bool Looking(Vector3 p, float dot = 0.75f, float maxDist = 30f)
        {
            var c = Cam;
            if (c == null) return false;
            var to = p - c.position;
            return to.magnitude < maxDist && Vector3.Dot(c.forward, to.normalized) > dot;
        }

        void OnFlag(Flag f)
        {
            switch (f)
            {
                case Flag.RegisterOpened:
                    if (Once("tapestop")) StartCoroutine(TapeStop());
                    break;
                case Flag.VisitorLogRead:
                    if (Once("books")) ShiftBookColours();
                    break;
                case Flag.HallPowerRestored:
                    if (Once("hallfigure")) StartCoroutine(HallFigure());
                    if (Once("lampshadow")) SpawnLampShadow();
                    break;
                case Flag.BunkerEntered:
                    if (Once("coat")) SpawnSecondCoat();
                    break;
                case Flag.MemorySolved:
                    if (Once("memory")) StartCoroutine(MemorySolvedBeat());
                    break;
            }
        }

        void OnArea(Area a)
        {
            if (a == Area.Bookstore && bookstoreEnteredAt < 0) bookstoreEnteredAt = Time.time;
            if (a == Area.Bunker && bunkerEnteredAt < 0) bunkerEnteredAt = Time.time;
        }

        void Update()
        {
            var gm = GameManager.I;
            if (gm == null || gm.Player == null || !gm.IsWorldActive || gm.CinematicLock) { if (heartbeat != null) heartbeat.volume = 0; return; }
            var area = Progression.I.CurrentArea;
            Vector3 pp = PlayerPos;

            // the bookstore door closes behind you (once, only while it's dark in there)
            if (bookstoreEnteredAt > 0 && !done.Contains("doorclose") && Time.time - bookstoreEnteredAt > 5f && area == Area.Bookstore
                && !Progression.Has(Flag.HallPowerRestored) && Level.BookstoreDoor != null && Level.BookstoreDoor.IsOpen
                && Vector3.Distance(pp, Level.BookstoreDoor.transform.position) > 4.5f && !Looking(Level.BookstoreDoor.transform.position + Vector3.up, 0.5f))
            {
                done.Add("doorclose");
                Level.BookstoreDoor.CloseSlowly();
            }

            // a hallway light that goes out when you walk under it (twice), and comes back when you leave
            if (Level.ShyLight != null && Progression.Has(Flag.HallPowerRestored) && shyCount < 2)
            {
                float d = Vector3.Distance(new Vector3(pp.x, 0, pp.z), new Vector3(Level.ShyLight.transform.position.x, 0, Level.ShyLight.transform.position.z));
                if (!shyOff && d < 1.8f)
                {
                    shyOff = true;
                    Level.ShyLight.PoweredOff = true;
                    AudioManager.At(Sfx.Tick, Level.ShyLight.transform.position, 0.7f, 0.6f, 12f);
                }
                else if (shyOff && d > 4.5f)
                {
                    shyOff = false;
                    shyCount++;
                    Level.ShyLight.PoweredOff = false;
                    Level.ShyLight.Kick(0.6f);
                }
            }

            // the lamp shadow disappears if you walk up to it
            if (lampShadow != null && lampShadow.activeSelf && Vector3.Distance(pp, lampShadow.transform.position) < 3.2f)
            {
                lampShadow.SetActive(false);
                AudioManager.At(Sfx.Whisper, lampShadow.transform.position + Vector3.up * 1.5f, 0.35f, 0.8f, 8f);
            }

            // the bunker: backwards voices, then the barista's greeting from nowhere
            if (bunkerEnteredAt > 0 && area == Area.Bunker)
            {
                if (Time.time - bunkerEnteredAt > 18f && Once("reverse"))
                    AudioManager.At(Sfx.ReverseVoices, new Vector3(LevelLayout.StairCenterX, -2.6f, 48f), 0.7f, 0.9f, 22f);
                if (Time.time - bunkerEnteredAt > 45f && Once("greeting"))
                {
                    AudioManager.At(Sfx.Blip, pp + Cam.right * -2f + Vector3.up * 1.5f, 0.4f, 1.1f, 10f);
                    UIManager.I?.Subtitle("Barista", "Welcome in.", 2.5f);
                }
            }

            // heartbeat in the memory room, until it's solved
            float hbTarget = area == Area.Memory && !Progression.Has(Flag.MemorySolved) ? 0.55f : 0f;
            heartbeat.volume = Mathf.MoveTowards(heartbeat.volume, hbTarget, Time.deltaTime * 0.3f);
            if (heartbeat.volume > 0 && !heartbeat.isPlaying) heartbeat.Play();
            else if (heartbeat.volume <= 0 && heartbeat.isPlaying) heartbeat.Stop();
        }

        // ------------------------------------------------------------------ beats

        IEnumerator TapeStop()
        {
            var am = AudioManager.I;
            if (am != null) am.TapeStop(1.1f, 2.6f);
            foreach (var npc in FindObjectsByType<CafeNPC>()) npc.SnapStare(3.5f);
            yield break;
        }

        void ShiftBookColours()
        {
            if (Pal.Books == null) return;
            // happens while the page covers the screen: every spine in the building is a different colour afterwards
            for (int i = 0; i < Pal.Books.Length; i++)
            {
                var c = Mats.GetColor(Pal.Books[i]);
                Color.RGBToHSV(c, out float h, out float s, out float v);
                Mats.SetColor(Pal.Books[i], Color.HSVToRGB((h + 0.37f) % 1f, Mathf.Clamp01(s * 0.85f), v * 0.9f));
            }
        }

        IEnumerator HallFigure()
        {
            hallFigure = Silhouette("HallFigure", Level.HallFigurePos, Level.HallFigureYaw, false);
            float until = Time.time + 25f;
            bool seen = false;
            while (Time.time < until)
            {
                if (Looking(Level.HallFigurePos + Vector3.up * 1.2f, 0.9f, 22f)) { seen = true; break; }
                yield return null;
            }
            if (seen)
            {
                yield return new WaitForSeconds(0.7f);
                if (Level.HallFigureLight != null) Level.HallFigureLight.Kick(0.5f);
                AudioManager.At(Sfx.Tick, Level.HallFigurePos + Vector3.up * 2.5f, 0.7f, 0.5f, 25f);
                yield return new WaitForSeconds(0.12f);
            }
            Destroy(hallFigure);
        }

        void SpawnLampShadow()
        {
            if (Level.DeskLamp == null) return;
            Level.DeskLamp.shadows = LightShadows.Soft;
            lampShadow = Silhouette("LampShadow", Level.LampShadowPos, Level.LampShadowYaw, true);
        }

        void SpawnSecondCoat()
        {
            var coat = B.Group("SecondCoat", B.Root, Level.SecondCoatPos, Level.SecondCoatYaw);
            B.LBox(coat, "Coat", Vector3.zero, new Vector3(0.45f, 0.5f, 0.12f), Mats.Lit(new Color(0.3f, 0.25f, 0.2f), 0.1f), true, Quaternion.Euler(10, 0, 0));
            Inspectable.Attach(coat.gameObject, "the coat",
                "Your coat. It was upstairs, over a café chair.",
                "Your size. Same receipts in the pocket. The same order on every one.",
                "It's still upstairs, too. You're sure of it.");
        }

        IEnumerator MemorySolvedBeat()
        {
            // the lights stutter, everything goes quiet, the image swims
            foreach (var fl in FindObjectsByType<FlickerLight>()) fl.Kick(1.6f);
            PostFX.I?.Distort(0.9f);
            ZombieAI.Silenced = true;
            var am = AudioManager.I;
            if (am != null) { am.MusicVolume = 0.0f; am.AmbienceVolume = 0f; }
            if (Level.BunkerHum != null) Level.BunkerHum.volume = 0;
            yield return new WaitForSeconds(2.5f);
            UIManager.I?.Toast("Silence. No growls, no footsteps, no hum. Just the white light under the door.", 5f);
            yield return new WaitForSeconds(3.5f);
            // she's standing in the white corridor, and she looks... normal
            var rig = Staff("Apparition", Level.BaristaLook, Level.ApparitionPos);
            rig.transform.parent.rotation = Quaternion.Euler(0, 180f, 0);
            rig.HeadPitch = 4f;
            yield return new WaitForSeconds(1.5f);
            UIManager.I?.Subtitle("Barista", "Hey, you fell asleep. Are you alright?", 4f);
            for (int i = 0; i < 9; i++)
            {
                AudioManager.At(Sfx.Blip, rig.Head.position, 0.45f, 1.15f * Random.Range(0.9f, 1.1f), 14f);
                yield return new WaitForSeconds(0.1f);
            }
            yield return new WaitForSeconds(2.5f);
            foreach (var fl in FindObjectsByType<FlickerLight>()) fl.Kick(0.5f);
            PostFX.I?.Distort(0.6f);
            yield return new WaitForSeconds(0.15f);
            Destroy(rig.transform.parent.gameObject);
        }

        // ------------------------------------------------------------------ helpers

        static GameObject Silhouette(string name, Vector3 pos, float yaw, bool shadowOnly)
        {
            var go = new GameObject(name);
            go.transform.SetParent(B.Root, false);
            go.transform.SetPositionAndRotation(pos, Quaternion.Euler(0, yaw, 0));
            HumanoidRig.Build(go.transform, new HumanoidRig.Look { Skin = Color.black, Shirt = Color.black, Pants = Color.black, Hair = Color.black, Shoes = Color.black, Height = 1.05f, LongHair = false });
            foreach (var r in go.GetComponentsInChildren<Renderer>())
            {
                r.sharedMaterial = Pal.Void;
                r.shadowCastingMode = shadowOnly ? ShadowCastingMode.ShadowsOnly : ShadowCastingMode.On;
            }
            return go;
        }

        static HumanoidRig Staff(string name, HumanoidRig.Look look, Vector3 pos)
        {
            var go = new GameObject(name);
            go.transform.SetParent(B.Root, false);
            go.transform.position = pos;
            return HumanoidRig.Build(go.transform, look);
        }
    }
}
