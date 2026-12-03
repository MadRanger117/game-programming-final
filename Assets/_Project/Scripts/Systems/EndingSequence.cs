using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace ZombieEscape
{
    /// <summary>
    /// The ending cinematic. Cannot be interrupted: movement, interaction, pausing and the timer are locked.
    /// Lights flicker, the image warps, everything goes silent, fade to white - "Hey. Wake up." - and the
    /// player is sitting at the café's study table on an ordinary morning. Then the details that don't fit.
    /// </summary>
    public class EndingSequence : MonoBehaviour
    {
        public static EndingSequence I { get; private set; }
        public LevelRefs Level;
        public bool Running { get; private set; }
        public bool Finished { get; private set; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() { I = null; }

        void Awake() { I = this; }
        void OnDestroy() { if (I == this) I = null; }

        public static void Begin()
        {
            if (I == null || I.Running) return;
            I.StartCoroutine(I.Run());
        }

        IEnumerator Run()
        {
            Running = true;
            var gm = GameManager.I;
            var ui = UIManager.I;
            var fpc = gm.Player;
            var am = AudioManager.I;
            Progression.Set(Flag.EndingStarted);
            gm.BeginCinematic();
            fpc.Cinematic = true;
            gm.Interactor.Locked = true;
            if (gm.Interactor.Held != null) gm.Interactor.Drop();
            if (fpc.Flashlight != null) fpc.Flashlight.enabled = false;
            ui?.SetCinematic(true);

            // ---- 1. the world comes apart
            FlickerLight.GlobalChance = 2.5f;
            PostFX.I?.Distort(1f);
            if (PostFX.I != null) { PostFX.I.TargetChroma = 0.6f; PostFX.I.TargetDistortion = -0.35f; }
            AudioManager.Play2D(Sfx.Rumble, 0.6f, 0.8f);
            fpc.AddShake(0.5f);
            foreach (var z in new List<ZombieAI>(ZombieAI.All)) z.Freeze();
            yield return new WaitForSeconds(2.2f);

            // ---- 2. silence
            if (am != null) { am.MusicVolume = 0; am.AmbienceVolume = 0; }
            foreach (var src in FindObjectsByType<AudioSource>())
                if (src.loop && src.transform.parent != (am != null ? am.transform : null)) src.Stop();
            FlickerLight.GlobalChance = 0f;
            yield return new WaitForSeconds(1.8f);

            // ---- 3. fade to white
            ui?.Overlay(Color.white, 0f, 1f, 2.2f);
            fpc.FovOverride = 52f;
            yield return new WaitForSeconds(2.6f);
            AudioManager.Play2D(Sfx.WakeVoice, 0.9f);
            ui?.BigText("Hey. Wake up.", new Color(0.25f, 0.25f, 0.28f), 2.6f);
            yield return new WaitForSeconds(3.0f);

            // ---- 4. rebuild the morning under the white
            BuildMorning(out var barista, out var tableItems, out var shadow);
            if (PostFX.I != null)
            {
                PostFX.I.TargetChroma = 0f; PostFX.I.TargetDistortion = 0f; PostFX.I.TargetSaturation = 6f;
                PostFX.I.TargetVignette = 0.18f; PostFX.I.TargetGrain = 0.08f; PostFX.I.TargetExposure = 0.25f;
            }
            // seated at the study table, looking down at it
            fpc.EyeHeight = 1.18f;
            fpc.FovOverride = null;
            fpc.Teleport(Level.EndSeat, 0f, 32f);
            if (am != null) { am.Dread = 0; am.MusicVolume = 0.28f; am.AmbienceVolume = 0.5f; am.AmbiencePitch = 1f; }
            yield return new WaitForSeconds(0.5f);
            ui?.Overlay(Color.white, 1f, 0f, 3.5f);
            yield return new WaitForSeconds(3.2f);

            // ---- 5. the barista walks over
            yield return LookTo(fpc, YawTo(fpc.transform.position, barista.transform.position), 8f, 1.6f);
            yield return WalkNpc(barista, Level.EndBaristaStop, 3.2f);
            yield return Say(barista, "Barista", "Hey, you fell asleep. Everything okay?");
            yield return new WaitForSeconds(0.6f);
            if (Progression.Has(Flag.AllCollectibles))
            {
                yield return Say(barista, "Barista", "Same order tomorrow? Two coffees, one tea?");
                yield return new WaitForSeconds(0.4f);
            }

            // ---- 6. the receipt
            yield return LookTo(fpc, YawTo(fpc.transform.position, tableItems[0].position), 58f, 1.8f);
            fpc.FovOverride = 34f;
            yield return new WaitForSeconds(1.6f);
            ui?.Caption("The receipt. 08:24. Two coffees, one tea.", 3.2f);
            yield return new WaitForSeconds(3.4f);
            ui?.Caption("Printed under the total, where the café's name should be: an eye. A spiral.", 4.2f);
            yield return new WaitForSeconds(4.6f);

            // ---- 7. the notebook
            fpc.FovOverride = 44f;
            yield return LookTo(fpc, YawTo(fpc.transform.position, tableItems[1].position), 55f, 1.4f);
            yield return new WaitForSeconds(0.6f);
            ui?.Caption("Your notebook is open. In your handwriting:\n<i>Find the book marked with a crescent.</i>", 4.8f);
            yield return new WaitForSeconds(5.2f);

            // ---- 8. the hallway door
            fpc.FovOverride = 40f;
            Vector3 doorLook = Level.CafeDoor.transform.position + Vector3.up * 1.2f + Vector3.forward * 0.6f;
            float pitchToDoor = -Mathf.Atan2(doorLook.y - (fpc.transform.position.y + fpc.EyeHeight), Vector3.Distance(Flat(doorLook), Flat(fpc.transform.position))) * Mathf.Rad2Deg;
            yield return LookTo(fpc, YawTo(fpc.transform.position, doorLook), pitchToDoor, 2.2f);
            yield return new WaitForSeconds(1.2f);
            shadow.SetActive(true);
            AudioManager.At(Sfx.Footstep, shadow.transform.position, 0.35f, 0.8f, 20f);
            for (float t = 0; t < 1.6f; t += Time.deltaTime)
            {
                shadow.transform.position = Vector3.Lerp(Level.EndShadowFrom, Level.EndShadowTo, t / 1.6f);
                yield return null;
            }
            shadow.SetActive(false);
            yield return new WaitForSeconds(1.4f);

            // ---- 9. black, and the last words
            ui?.Overlay(Color.black, 0f, 1f, 2.0f);
            if (am != null) am.MusicVolume = 0;
            yield return new WaitForSeconds(2.6f);
            if (am != null) am.AmbienceVolume = 0;
            ui?.BigText("YOU WOKE UP.", Color.white, 3.2f);
            yield return new WaitForSeconds(4.0f);
            AudioManager.Play2D(Sfx.Tick, 0.5f, 0.9f);
            ui?.BigText("OR DID YOU?", new Color(0.85f, 0.82f, 0.78f), 3.4f);
            yield return new WaitForSeconds(4.2f);

            Progression.Set(Flag.Escaped);
            Finished = true;
            ui?.SetCinematic(false);
            gm.Victory();
        }

        static Vector3 Flat(Vector3 v) => new Vector3(v.x, 0, v.z);

        static float YawTo(Vector3 from, Vector3 to)
        {
            var d = to - from;
            return Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg;
        }

        static IEnumerator LookTo(FirstPersonController fpc, float yaw, float pitch, float dur)
        {
            float y0 = fpc.Yaw, p0 = fpc.Pitch;
            for (float t = 0; t < dur; t += Time.deltaTime)
            {
                float k = Mathf.SmoothStep(0, 1, t / dur);
                fpc.SetLook(Mathf.LerpAngle(y0, yaw, k), Mathf.Lerp(p0, pitch, k));
                yield return null;
            }
            fpc.SetLook(yaw, pitch);
        }

        IEnumerator WalkNpc(HumanoidRig rig, Vector3 to, float speed)
        {
            Transform body = rig.transform.parent != null ? rig.transform.parent : rig.transform;
            Vector3 start = body.position;
            float dist = Vector3.Distance(Flat(start), Flat(to));
            float dur = dist / 1.1f;
            body.rotation = Quaternion.LookRotation(Flat(to - start).normalized);
            for (float k = 0; k < dur; k += Time.deltaTime)
            {
                body.position = Vector3.Lerp(start, to, k / dur);
                rig.MoveSpeed = 1.1f;
                yield return null;
            }
            body.position = to;
            rig.MoveSpeed = 0;
            var cam = GameManager.I.Player.Cam.transform.position;
            body.rotation = Quaternion.LookRotation(Flat(cam - to).normalized);
        }

        static IEnumerator Say(HumanoidRig rig, string speaker, string line)
        {
            UIManager.I?.Subtitle(speaker, line, 2.2f + line.Length * 0.05f);
            rig.Talking = true;
            int blips = Mathf.Clamp(line.Length / 4, 3, 18);
            for (int i = 0; i < blips; i++)
            {
                AudioManager.At(Sfx.Blip, rig.Head.position, 0.45f, 1.15f * Random.Range(0.9f, 1.1f), 12f);
                yield return new WaitForSeconds(0.08f + Random.value * 0.05f);
            }
            rig.Talking = false;
            yield return new WaitForSeconds(1.2f);
        }

        /// <summary>Turns the night café into an ordinary morning. Runs while the screen is white.</summary>
        void BuildMorning(out HumanoidRig barista, out List<Transform> tableItems, out GameObject shadow)
        {
            // no zombies, no revealed staff
            foreach (var z in new List<ZombieAI>(ZombieAI.All)) Destroy(z.gameObject);
            foreach (var npc in FindObjectsByType<CafeNPC>()) Destroy(npc.gameObject);
            if (WaveDirector.I != null) WaveDirector.I.enabled = false;
            if (AtmosphereDirector.I != null) AtmosphereDirector.I.enabled = false;
            if (EnvironmentalEvents.I != null) EnvironmentalEvents.I.enabled = false;

            // daylight through the south windows
            if (Pal.NightGlass != null)
            {
                Mats.SetColor(Pal.NightGlass, new Color(0.85f, 0.9f, 0.95f));
                Mats.SetEmission(Pal.NightGlass, new Color(1.6f, 1.7f, 1.8f));
            }
            var sunGo = new GameObject("MorningSun");
            sunGo.transform.SetParent(B.Root, false);
            sunGo.transform.rotation = Quaternion.Euler(28f, 20f, 0);
            var sun = sunGo.AddComponent<Light>();
            sun.type = LightType.Directional;
            sun.color = new Color(1f, 0.93f, 0.8f);
            sun.intensity = 0.9f;
            sun.shadows = LightShadows.Soft;
            var fill = B.PointLight("MorningFill", new Vector3(10f, 2.6f, 3.5f), new Color(1f, 0.95f, 0.88f), 2.2f, 16f, false, B.Root);
            _ = fill;
            RenderSettings.ambientLight = new Color(0.36f, 0.34f, 0.32f);
            RenderSettings.fogDensity = 0.004f;
            RenderSettings.fogColor = new Color(0.5f, 0.48f, 0.45f);
            FlickerLight.GlobalChance = 0f;
            foreach (var fl in FindObjectsByType<FlickerLight>()) { fl.PoweredOff = false; fl.BaseColor = new Color(1f, 0.85f, 0.65f); }

            // the café put back as it was
            if (Level.UpsideDownChair != null) Level.UpsideDownChair.SetPositionAndRotation(Level.UpsideDownHome, Level.UpsideDownHomeRot);
            if (Level.CafeDoor != null)
            {
                Level.CafeDoor.Close();
                Level.CafeDoor.Locked = false;
                Level.CafeDoor.SetAjar(-35f);
            }
            foreach (var h in Level.HideInMorning) if (h != null) h.SetActive(false);

            // ordinary staff
            var b = SpawnStaff("Barista", Level.BaristaLook, Level.EndBaristaStart);
            barista = b;
            var s = SpawnStaff("Server", Level.ServerLook, Level.ServerPost);
            s.transform.parent.rotation = Quaternion.Euler(0, 180f, 0);

            // the table: receipt, notebook, cup
            tableItems = new List<Transform>();
            var root = B.Group("MorningTable", B.Root);
            Vector3 c = Level.EndTableCenter;
            var receipt = B.Box("MorningReceipt", c + new Vector3(0.12f, 0.005f, -0.05f), new Vector3(0.1f, 0.004f, 0.2f), Pal.Paper, root, false, false, 1f, false, Quaternion.Euler(0, -14f, 0));
            B.Quad(receipt.transform, "Time", new Vector3(0, 0.003f, 0.055f), 0.07f, 0.07f * 56f / 160f,
                Mats.Lit(Color.white, 0.1f, 0, Tex.SevenSeg("08:24", new Color(0.12f, 0.12f, 0.12f), new Color(0.93f, 0.91f, 0.84f), 32, 56)), Quaternion.Euler(90, 0, 0));
            B.Quad(receipt.transform, "Marks", new Vector3(0, 0.003f, -0.045f), 0.08f, 0.04f,
                Mats.Lit(Color.white, 0.1f, 0, LevelBuilder.SymbolStrip(new[] { Symbol.Eye, Symbol.Spiral }, new Color(0.25f, 0.06f, 0.05f))), Quaternion.Euler(90, 0, 0));
            tableItems.Add(receipt.transform);

            var nb = B.Group("MorningNotebook", root, c + new Vector3(-0.25f, 0.0f, 0.02f), 8f);
            B.LBox(nb, "PageL", new Vector3(-0.105f, 0.006f, 0), new Vector3(0.2f, 0.012f, 0.28f), Pal.Paper);
            B.LBox(nb, "PageR", new Vector3(0.105f, 0.006f, 0), new Vector3(0.2f, 0.012f, 0.28f), Pal.Paper);
            B.LBox(nb, "Spine", new Vector3(0, 0.004f, 0), new Vector3(0.02f, 0.008f, 0.29f), Pal.Black);
            var ink = Mats.Lit(new Color(0.12f, 0.14f, 0.3f), 0.2f);
            for (int i = 0; i < 6; i++)
                B.LBox(nb, "Line", new Vector3(0.105f + (i % 2) * 0.01f, 0.0125f, 0.09f - i * 0.03f), new Vector3(0.15f - (i % 3) * 0.03f, 0.001f, 0.006f), ink);
            B.Quad(nb, "Crescent", new Vector3(0.105f, 0.0135f, -0.1f), 0.05f, 0.05f,
                Mats.Lit(Color.white, 0.1f, 0, Tex.SymbolTex(Symbol.Crescent, new Color(0.12f, 0.14f, 0.3f), new Color(0.93f, 0.91f, 0.84f), 64)), Quaternion.Euler(90, 0, 0));
            tableItems.Add(nb);

            var cup = B.Group("MorningCup", root, c + new Vector3(0.32f, 0, 0.12f));
            B.Prim(PrimitiveType.Cylinder, cup, "Cup", new Vector3(0, 0.05f, 0), new Vector3(0.08f, 0.05f, 0.08f), Mats.Lit(new Color(0.92f, 0.9f, 0.86f), 0.7f));
            B.Prim(PrimitiveType.Cylinder, cup, "Coffee", new Vector3(0, 0.098f, 0), new Vector3(0.07f, 0.002f, 0.07f), Mats.Lit(new Color(0.18f, 0.1f, 0.05f), 0.8f));
            B.Prim(PrimitiveType.Cylinder, cup, "Saucer", new Vector3(0, 0.005f, 0), new Vector3(0.15f, 0.005f, 0.15f), Mats.Lit(new Color(0.92f, 0.9f, 0.86f), 0.7f));
            tableItems.Add(cup);

            // the figure in the hallway: only a silhouette
            shadow = new GameObject("HallwayShadow");
            shadow.transform.SetParent(B.Root, false);
            shadow.transform.SetPositionAndRotation(Level.EndShadowFrom, Quaternion.LookRotation(Level.EndShadowTo - Level.EndShadowFrom));
            var srig = HumanoidRig.Build(shadow.transform, new HumanoidRig.Look { Skin = Color.black, Shirt = Color.black, Pants = Color.black, Hair = Color.black, Shoes = Color.black, Height = 1.04f });
            srig.MoveSpeed = 1.2f;
            foreach (var r in shadow.GetComponentsInChildren<Renderer>()) r.sharedMaterial = Pal.Void;
            shadow.SetActive(false);
        }

        HumanoidRig SpawnStaff(string name, HumanoidRig.Look look, Vector3 pos)
        {
            var go = new GameObject("Morning_" + name);
            go.transform.SetParent(B.Root, false);
            go.transform.position = pos;
            var rig = HumanoidRig.Build(go.transform, look);
            return rig;
        }
    }
}
