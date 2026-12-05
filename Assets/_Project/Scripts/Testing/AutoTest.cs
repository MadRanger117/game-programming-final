using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace ZombieEscape
{
    /// <summary>
    /// Automated end-to-end play-test. Runs only when the game is launched with -zeAutoTest
    /// (see Editor/AutoTestLauncher). Drives the full puzzle route through the real gameplay APIs:
    /// raycast focus, physics throws, NavMesh zombies, stairs traversal, power panel, exit, restart.
    /// Writes Logs/autotest_report.txt and screenshots to Logs/AutoTestShots/.
    /// </summary>
    public class AutoTest : MonoBehaviour
    {
        static int phase;
        static readonly StringBuilder log = new StringBuilder();
        static int failures, passes;

        GameManager gm;
        LevelRefs lv;
        FirstPersonController fpc;
        PlayerInteractor inter;
        string shotDir;
        float frameTimeAcc; int frames;

        void Start()
        {
            shotDir = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "Logs", "AutoTestShots"));
            Directory.CreateDirectory(shotDir);
            StartCoroutine(phase == 0 ? Run() : RunAfterRestart());
            StartCoroutine(Watchdog());
        }

        void Update()
        {
            frameTimeAcc += Time.unscaledDeltaTime;
            frames++;
        }

        IEnumerator Watchdog()
        {
            yield return new WaitForSecondsRealtime(600f);
            Fail("Watchdog timeout");
            Finish();
        }

        void Check(string what, bool ok, string detail = "")
        {
            if (ok) passes++; else failures++;
            string line = (ok ? "PASS  " : "FAIL  ") + what + (string.IsNullOrEmpty(detail) ? "" : "   [" + detail + "]");
            log.AppendLine(line);
            Debug.Log("[AutoTest] " + line);
        }

        void Fail(string what) => Check(what, false);
        void Info(string s) { log.AppendLine("INFO  " + s); Debug.Log("[AutoTest] " + s); }

        IEnumerator W(float sec) { yield return new WaitForSeconds(sec); }

        string RayDiag()
        {
            var c = fpc.Cam.transform;
            var hits = Physics.RaycastAll(c.position, c.forward, 6f, ~(1 << PlayerInteractor.IgnoreRaycastLayer), QueryTriggerInteraction.Ignore);
            System.Array.Sort(hits, (a, b) => a.distance.CompareTo(b.distance));
            var sb = new System.Text.StringBuilder($"cam {c.position} fwd {c.forward}; hits:");
            for (int i = 0; i < Mathf.Min(4, hits.Length); i++)
                sb.Append($" {hits[i].collider.name}@{hits[i].distance:F2}");
            return sb.ToString();
        }

        void Look(Vector3 target)
        {
            var cam = fpc.Cam.transform.position;
            var d = target - cam;
            float yaw = Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg;
            float pitch = -Mathf.Atan2(d.y, new Vector2(d.x, d.z).magnitude) * Mathf.Rad2Deg;
            fpc.SetLook(yaw, pitch);
        }

        void Tp(Vector3 pos, float yaw, float pitch = 0)
        {
            fpc.Teleport(pos, yaw, pitch);
        }

        bool AimBallistic(Vector3 target)
        {
            Look(target);
            float g = -Physics.gravity.y, v = inter.ThrowSpeed;
            for (int i = 0; i < 3; i++)
            {
                var origin = inter.ThrowOrigin(fpc.Cam.transform.forward);
                var d = target - origin;
                var dh = new Vector3(d.x, 0, d.z);
                float dx = dh.magnitude, dy = d.y;
                float disc = v * v * v * v - g * (g * dx * dx + 2 * dy * v * v);
                if (disc < 0) return false;
                float ang = Mathf.Atan((v * v - Mathf.Sqrt(disc)) / (g * dx));
                fpc.SetLook(Mathf.Atan2(dh.x, dh.z) * Mathf.Rad2Deg, -ang * Mathf.Rad2Deg);
            }
            return true;
        }

        void Shot(string name)
        {
            var cam = fpc.Cam;
            var rt = RenderTexture.GetTemporary(1280, 720, 24, RenderTextureFormat.ARGB32);
            bool done = false;
            try
            {
                var req = new UniversalRenderPipeline.SingleCameraRequest { destination = rt };
                if (RenderPipeline.SupportsRenderRequest(cam, req))
                {
                    RenderPipeline.SubmitRenderRequest(cam, req);
                    done = true;
                }
            }
            catch (System.Exception e) { Info("render request failed: " + e.Message); }
            if (!done)
            {
                var prev = cam.targetTexture;
                cam.targetTexture = rt;
                cam.Render();
                cam.targetTexture = prev;
            }
            var prevActive = RenderTexture.active;
            RenderTexture.active = rt;
            var tex = new Texture2D(rt.width, rt.height, TextureFormat.RGB24, false);
            tex.ReadPixels(new Rect(0, 0, rt.width, rt.height), 0, 0);
            tex.Apply();
            RenderTexture.active = prevActive;
            RenderTexture.ReleaseTemporary(rt);
            File.WriteAllBytes(Path.Combine(shotDir, name + ".png"), tex.EncodeToPNG());
            Destroy(tex);
        }

        PanelSwitch Switch(Symbol s)
        {
            foreach (var sw in lv.Panel.Switches) if (sw.Mark == s) return sw;
            return null;
        }

        IEnumerator FocusOn(Vector3 standAt, float yaw, Vector3 lookAt)
        {
            Tp(standAt, yaw);
            yield return null;
            // Head bob / camera shake settle over a few frames after a teleport, which can push the ray off
            // small targets (register keys). Re-aim each frame until the camera stops moving.
            Vector3 last = fpc.Cam.transform.position;
            for (int i = 0; i < 20; i++)
            {
                Look(lookAt);
                yield return null;
                Vector3 now = fpc.Cam.transform.position;
                if (i >= 2 && (now - last).sqrMagnitude < 1e-6f) break;
                last = now;
            }
            Look(lookAt);
            yield return null;
        }

        /// <summary>Waits until head bob / camera shake stop moving the camera after a teleport.</summary>
        IEnumerator Settle()
        {
            Vector3 last = fpc.Cam.transform.position;
            for (int i = 0; i < 30; i++)
            {
                yield return null;
                Vector3 now = fpc.Cam.transform.position;
                if (i >= 2 && (now - last).sqrMagnitude < 1e-6f) break;
                last = now;
            }
        }

        IEnumerator Read(Readable r)
        {
            if (r == null) { Fail("missing readable"); yield break; }
            r.Interact(inter);
            yield return null;
            gm.EndReading();
            yield return null;
        }

        IEnumerator WaitFor(System.Func<bool> cond, float timeout)
        {
            float t0 = Time.time;
            while (!cond() && Time.time - t0 < timeout) yield return null;
        }

        static T Find<T>(System.Predicate<T> pred = null) where T : Object
        {
            foreach (var o in Object.FindObjectsByType<T>()) if (pred == null || pred(o)) return o;
            return null;
        }

        static Readable Doc(string title) => Find<Readable>(r => r.Title == title);

        IEnumerator Walk(Vector2 input, float seconds)
        {
            fpc.ScriptedMove = input;
            yield return W(seconds);
            fpc.ScriptedMove = Vector2.zero;
        }

        IEnumerator Run()
        {
            yield return null;
            gm = GameManager.I;
            lv = GameBootstrap.Current.Level;
            fpc = gm.Player;
            inter = gm.Interactor;
            gm.Health.GodMode = true;
            Info("Unity " + Application.unityVersion + ", graphics " + SystemInfo.graphicsDeviceType);

            yield return W(0.5f);
            Check("Main menu shown on launch", gm.State == GameState.Menu);
            Check("Title screen is silent", !AudioManager.I.MusicAudible);
            CheckMenuLayout();
            Shot("00_menu_background");
            gm.StartGame();
            UIManager.I.FadeIn(0.1f);
            yield return W(1f);
            Check("Game starts in Playing state", gm.State == GameState.Playing);
            Check("Music fades in once the game starts", AudioManager.I.MusicAudible);
            Check("NavMesh baked (café)", NavMesh.SamplePosition(new Vector3(10, 0, 5), out _, 0.5f, NavMesh.AllAreas));
            Check("NavMesh baked (bunker)", NavMesh.SamplePosition(new Vector3(16, -4, 40), out _, 0.5f, NavMesh.AllAreas));
            Check("NavMesh baked (memory room)", NavMesh.SamplePosition(new Vector3(16.25f, -4, 55.5f), out _, 0.5f, NavMesh.AllAreas));
            Check("Two NPCs behind the counter", lv.Npcs.Count == 2 && lv.Npcs.TrueForAll(n => n.transform.position.z > 9.9f));
            Check("Starts in café", Progression.I.CurrentArea == Area.Cafe);
            Check("Objective set", !string.IsNullOrEmpty(Progression.Objective), Progression.Objective);
            Check("Café door is wooden and locked", lv.CafeDoor.Locked && lv.CafeDoor.RequiredKey == KeyItem.HallKey);
            Shot("01_cafe_start");

            // movement
            var p0 = fpc.transform.position;
            yield return Walk(new Vector2(0, 1), 1.0f);
            Check("Player moves with input", Vector3.Distance(p0, fpc.transform.position) > 2f, $"moved {Vector3.Distance(p0, fpc.transform.position):F2}m");

            // the locked café door
            yield return FocusOn(new Vector3(1.75f, 0, 10.8f), 0, new Vector3(1.75f, 1.2f, 12f));
            Check("Raycast focuses café door", inter.Focus is Door, inter.FocusPrompt ?? "none");
            lv.CafeDoor.Interact(inter);
            yield return W(0.6f);
            Check("Café door stays locked without the key", lv.CafeDoor.Locked && !lv.CafeDoor.IsOpen);

            // NPC dialogue (early stage)
            yield return FocusOn(new Vector3(8.6f, 0, 8.5f), 0, lv.Npcs[0].transform.position + Vector3.up * 1.4f);
            Check("Raycast focuses NPC", inter.Focus is CafeNPC, inter.FocusPrompt ?? ("none; " + RayDiag()));
            Shot("02_counter_npcs");
            if (inter.Focus != null) inter.Focus.Interact(inter);
            yield return W(2.5f);
            Check("Talked to NPC", Progression.Has(Flag.TalkedToNpc));
            Check("NPCs are in the early story stage", CafeNPC.StoryStage == 0);

            // hint system
            Check("Hint (level 3) for the register gives the code", HintSystem.Peek(2).Contains("0-8-2-4"), HintSystem.Peek(2));
            Check("Hints 1 and 2 for the register don't give the code away", !HintSystem.Peek(0).Contains("08") && !HintSystem.Peek(1).Contains("08") && !HintSystem.Peek(1).Contains("receipt"), HintSystem.Peek(1));
            HintSystem.I.RequestHint();
            Check("Asking for a hint does not pause the game", gm.State == GameState.Playing && Time.timeScale > 0.5f);

            // receipt
            yield return FocusOn(new Vector3(7.85f, 0, 8.55f), 0, lv.Receipt.transform.position);
            Check("Raycast focuses receipt", inter.Focus is Readable, inter.FocusPrompt ?? "none");
            lv.Receipt.Interact(inter);
            yield return null;
            Check("Reading a document enters Reading state", gm.State == GameState.Reading);
            Check("Receipt added to journal", Journal.Entries.Exists(e => e.Title == "Receipt"));
            gm.EndReading();
            yield return null;

            // ---------------- register (0824)
            var reg = Find<RegisterLock>();
            Check("Register exists with 4 dials", reg != null && reg.Dials.Count == 4);
            Check("Register contents hidden while locked", reg.KeyInside != null && !reg.KeyInside.Available && !reg.PaperInside.isActiveAndEnabled);
            yield return FocusOn(new Vector3(7.3f, 0, 8.55f), 0, reg.Dials[1].KeyCap.position);
            Check("Raycast focuses a register key", inter.Focus is RegisterDial, inter.FocusPrompt ?? ("none; " + RayDiag()));
            Check("Focused register key is highlighted", reg.Dials[1].KeyCap.GetComponent<Renderer>().HasPropertyBlock());
            Shot("03_register");
            var totalKey = Find<RegisterEnter>();
            yield return FocusOn(new Vector3(7.3f, 0, 8.55f), 0, totalKey.KeyCap.position);
            Check("Raycast focuses the TOTAL key", inter.Focus is RegisterEnter, inter.FocusPrompt ?? ("none; " + RayDiag()));
            Check("Highlight moves off the digit key", !reg.Dials[1].KeyCap.GetComponent<Renderer>().HasPropertyBlock());
            // wrong code first: 1234
            int[] wrong = { 1, 2, 3, 4 };
            for (int i = 0; i < 4; i++) for (int k = 0; k < wrong[i]; k++) reg.Dials[i].Adjust(1);
            Find<RegisterEnter>().Interact(inter);
            yield return W(0.8f);
            Check("Wrong code keeps the drawer shut", !reg.Opened && reg.Attempts == 1, reg.Entered);
            // correct: 0824 (use RMB/back on some dials)
            int[] code = { 0, 8, 2, 4 };
            for (int i = 0; i < 4; i++) { while (reg.Dials[i].Value != code[i]) reg.Dials[i].Adjust(reg.Dials[i].Value > code[i] ? -1 : 1); }
            Check("Dials show 0824", reg.Entered == "0824", reg.Entered);
            Find<RegisterEnter>().Interact(inter);
            yield return WaitFor(() => Progression.Has(Flag.RegisterOpened), 4f);
            Check("Code 0824 opens the register drawer", reg.Opened && Progression.Has(Flag.RegisterOpened));
            Check("Small key becomes available", reg.KeyInside != null && reg.KeyInside.Available);
            Shot("04_register_open");
            yield return Read(reg.PaperInside);
            Check("Torn paper readable", Progression.Has(Flag.TornPageRead));
            reg.KeyInside.Interact(inter);
            Check("Small key in inventory", Inventory.Has(KeyItem.SmallKey));
            yield return W(0.5f);
            Check("NPCs move to the middle story stage", CafeNPC.StoryStage == 1);

            // ---------------- staff cupboard
            var cup = Find<StorageCupboard>();
            yield return FocusOn(new Vector3(15.7f, 0, 10.9f), -90, cup.transform.position + new Vector3(0.35f, 0.5f, 0));
            Check("Raycast focuses the staff cupboard", inter.Focus is StorageCupboard, inter.FocusPrompt ?? ("none; " + RayDiag()));
            cup.Interact(inter);
            yield return WaitFor(() => Progression.Has(Flag.StorageOpened), 3f);
            Check("Small key opens the staff cupboard", Progression.Has(Flag.StorageOpened) && !Inventory.Has(KeyItem.SmallKey));
            yield return W(0.8f);
            Shot("05_cupboard_open");
            foreach (var c in cup.Contents) if (c != null && c.Available) c.Interact(inter);
            yield return null;
            Check("Took the hall key and the fuse", Inventory.Has(KeyItem.HallKey) && Inventory.Has(KeyItem.Fuse) && Progression.Has(Flag.HallKeyTaken) && Progression.Has(Flag.FuseTaken));

            // ---------------- the long-case clock
            var clock = Find<WallClock>();
            yield return FocusOn(new Vector3(1.7f, 0, 6.0f), -90, clock.transform.position + Vector3.up * 1.5f + Vector3.right * 0.45f);
            Check("Raycast focuses a clock key", inter.Focus is ClockKnob, inter.FocusPrompt ?? ("none; " + RayDiag()));
            Check("Clock key prompt names the hand's colour and position", inter.FocusPrompt != null && inter.FocusPrompt.Contains("now at") && inter.FocusPrompt.Contains("("), inter.FocusPrompt ?? "none");
            Shot("06_clock");
            yield return Read(Doc("Closing Note"));
            yield return Read(Doc("Scratches on the Shelf"));
            Check("Clock clues readable", Progression.Has(Flag.ClockClueHour) && Progression.Has(Flag.ClockClueMinute));
            var knobs = new List<ClockKnob>(Object.FindObjectsByType<ClockKnob>());
            ClockKnob K(int h) => knobs.Find(k => k.Hand == h);
            K(1).Adjust(1);           // a wrong attempt first
            yield return W(0.3f);
            Check("Wrong hands keep the clock stopped", !clock.Solved);
            K(1).Adjust(-1);
            for (int i = 0; i < 4; i++) K(0).Adjust(-1);   // 3 -> 11
            K(1).Adjust(1);                                 // 3 -> 4
            K(2).Adjust(1);                                 // 7 -> 8
            yield return WaitFor(() => Progression.Has(Flag.ClockSolved), 5f);
            Check("Clock solved at 11 / 4 / 8", clock.Solved && Progression.Has(Flag.ClockSolved));
            Check("Station card revealed", clock.Card != null && clock.Card.isActiveAndEnabled);
            yield return Read(clock.Card);
            Check("Station card read", Progression.Has(Flag.StationCardRead));
            Shot("07_clock_open");
            yield return Read(Doc("Maintenance Note"));
            yield return Read(Doc("Faded Receipt"));

            // ---------------- café door with the key
            yield return FocusOn(new Vector3(1.75f, 0, 10.8f), 0, new Vector3(1.75f, 1.2f, 12f));
            Check("Prompt offers to unlock", inter.FocusPrompt != null && inter.FocusPrompt.Contains("unlock"), inter.FocusPrompt ?? "none");
            lv.CafeDoor.Interact(inter);
            yield return W(0.4f);
            Check("Hall key unlocks the café door", !lv.CafeDoor.Locked && Progression.Has(Flag.CafeDoorUnlocked) && !Inventory.Has(KeyItem.HallKey));
            lv.CafeDoor.Interact(inter);
            yield return W(1.2f);
            Check("Café door opens", lv.CafeDoor.IsOpen);

            // the pocket between the open café door and the corner must not be a safe spot
            Tp(new Vector3(0.5f, 0, 11.4f), 90);
            yield return W(0.3f);
            int hitsBefore = gm.Health.HitsTaken;
            NavMesh.SamplePosition(new Vector3(4f, 0, 8f), out var zh, 2f, NavMesh.AllAreas);
            var pocketZ = ZombieAI.Spawn(zh.position, -45f, 4242);
            yield return WaitFor(() => gm.Health.HitsTaken > hitsBefore, 20f);
            Check("A zombie can reach you behind the open café door", gm.Health.HitsTaken > hitsBefore,
                $"zombie at {pocketZ.transform.position}, player at {fpc.transform.position}");
            Destroy(pocketZ.gameObject);
            yield return null;
            Check("Café door is still open", lv.CafeDoor.IsOpen);
            Tp(new Vector3(1.75f, 0, 10.8f), 0);
            yield return W(0.3f);
            yield return Walk(new Vector2(0, 1), 1.2f);
            Check("Walked through café door into hallway", Progression.I.CurrentArea == Area.Hallway, "z=" + fpc.transform.position.z.ToString("F2"));

            // ---------------- hallway: clues
            yield return Read(Doc("A Child's Drawing"));
            Check("Child's drawing gives the third clock clue", Progression.Has(Flag.ClockClueSecond));
            yield return Read(Doc("Notebook Page"));
            yield return FocusOn(new Vector3(6f, 0, 14.2f), 0, lv.FuseBox.transform.position);
            Shot("08_fuse_box");

            // ---------------- drawer
            yield return FocusOn(new Vector3(18.6f, 0, 13.75f), 90, lv.Drawer.transform.position + Vector3.up * 0.75f);
            Check("Raycast focuses drawer", inter.Focus is Drawer, inter.FocusPrompt ?? "none");
            lv.Drawer.Interact(inter);
            yield return W(1f);
            Check("Drawer opened", Progression.Has(Flag.DrawerOpened) && lv.Drawer.IsOpen);
            Check("Drawer holds >= 2 throwables", lv.Drawer.Contents.Count >= 2, "count " + lv.Drawer.Contents.Count);
            var first = lv.Drawer.Contents[0];
            Look(first.transform.position);
            yield return null; yield return null;
            Check("Raycast focuses throwable in drawer", inter.Focus == (IInteractable)first, inter.FocusPrompt ?? "none");
            inter.PickUp(first);
            Check("Holding throwable", inter.Held == first);

            // ---------------- window + throws
            Tp(new Vector3(2.1f, 0, LevelLayout.WindowZ), 90);
            yield return W(0.4f);
            Check("Window noticed", Progression.Has(Flag.WindowSeen));
            Shot("09_window_view");
            Check("Ballistic aim at cover possible", AimBallistic(lv.Cover.transform.position));
            inter.Throw();
            yield return W(2f);
            Check("Throw through the wooden window knocks the cover off", lv.Cover.Knocked);
            Check("Wave 1 triggered by cover", WaveDirector.I.Stage == 1);
            Check("Button not pressed by the first throw", !lv.Button.Pressed);

            Tp(new Vector3(18.6f, 0, 13.75f), 90);
            yield return null;
            lv.Drawer.Interact(inter);
            yield return W(0.5f);
            lv.Drawer.Interact(inter);
            yield return W(0.8f);
            Check("Drawer refills to >= 2", lv.Drawer.Contents.Count >= 2, "count " + lv.Drawer.Contents.Count);
            inter.PickUp(lv.Drawer.Contents[0]);
            Tp(new Vector3(2.1f, 0, LevelLayout.WindowZ), 90);
            yield return null;
            AimBallistic(lv.Cover.transform.position + new Vector3(1.5f, 0.5f, 2.5f));
            inter.Throw();
            yield return W(1.5f);
            Check("Missed throw does not press button", !lv.Button.Pressed);

            Tp(new Vector3(18.6f, 0, 13.75f), 90);
            yield return null;
            if (lv.Drawer.Contents.Count == 0) { lv.Drawer.Interact(inter); yield return W(0.4f); lv.Drawer.Interact(inter); yield return W(0.6f); }
            inter.PickUp(lv.Drawer.Contents[0]);
            Tp(new Vector3(2.1f, 0, LevelLayout.WindowZ), 90);
            yield return Settle();
            AimBallistic(lv.Button.transform.TransformPoint(new Vector3(0, 0, -0.12f)));
            yield return null;
            AimBallistic(lv.Button.transform.TransformPoint(new Vector3(0, 0, -0.12f)));
            inter.Throw();
            yield return W(2f);
            Check("Throw hits exposed button", lv.Button.Pressed);
            Check("Bookstore door unlocked", !lv.BookstoreDoor.Locked);
            Shot("10_button_pressed");

            // ---------------- zombies
            float t0 = Time.time;
            while (ZombieAI.All.Count == 0 && Time.time - t0 < 15f) yield return null;
            Check("Wave 1 zombie spawned", ZombieAI.All.Count >= 1, "count " + ZombieAI.All.Count);
            if (ZombieAI.All.Count > 0)
            {
                var z = ZombieAI.All[0];
                yield return W(1.5f);
                Check("Zombie is on the NavMesh", z.GetComponent<NavMeshAgent>().isOnNavMesh);
                float d0 = Vector3.Distance(z.transform.position, fpc.transform.position);
                yield return W(4f);
                float d1 = Vector3.Distance(z.transform.position, fpc.transform.position);
                Check("Zombie approaches the player", d1 < d0 - 0.5f, $"{d0:F1}m -> {d1:F1}m");
                Tp(z.transform.position - z.transform.forward * 4f + Vector3.up * 0.05f, 0);
                yield return null;
                var spare = Throwable.Create(ThrowKind.Block, fpc.transform.position + Vector3.up * 3f);
                inter.PickUp(spare);
                AimBallistic(z.transform.position + Vector3.up * 1.2f);
                inter.Throw();
                float ts = Time.time;
                bool staggered = false;
                while (Time.time - ts < 1.5f) { if (z.IsStaggered) staggered = true; yield return null; }
                Check("Thrown object staggers zombie", staggered);
                yield return W(2.5f);
                Check("Zombie recovers (cannot be killed)", z != null && z.isActiveAndEnabled && !z.IsStaggered);
                Shot("11_zombie");
            }
            gm.Health.GodMode = false;
            float hp0 = gm.Health.Current;
            gm.Health.TakeDamage(10, Vector3.zero);
            Check("Player takes damage", gm.Health.Current < hp0);
            gm.Health.GodMode = true;

            // ---------------- bookstore (dark)
            Tp(new Vector3(LevelLayout.BookDoorX, 0, 14.2f), 0);
            yield return null;
            lv.BookstoreDoor.Interact(inter);
            yield return W(1.2f);
            Check("Bookstore door opens", lv.BookstoreDoor.IsOpen);
            yield return Walk(new Vector2(0, 1), 1.0f);
            yield return null;
            Check("Entered bookstore through the door", Progression.Has(Flag.BookstoreEntered), "z=" + fpc.transform.position.z.ToString("F2"));
            Check("Bookstore lights are off before the fuse box", lv.HallPowered.TrueForAll(l => l.PoweredOff));
            Shot("12_bookstore_dark");
            yield return FocusOn(new Vector3(16.3f, 0, 24.4f), 0, lv.CorrectBook.transform.position);
            lv.CorrectBook.Interact(inter);
            yield return W(1.5f);
            Check("Crescent book without power: shelf stays shut", !lv.Shelf.IsOpen && Progression.Has(Flag.ShelfNeedsPower));
            yield return FocusOn(new Vector3(16.6f, 0, 16.6f), 0, lv.BookClue.transform.position);
            yield return Read(lv.BookClue);
            Check("Clue read", Progression.Has(Flag.ClueRead));
            yield return Read(Doc("Shop Wiring Diagram"));
            yield return Read(Doc("Radio Listings"));
            yield return Read(Doc("Torn Page"));
            Check("Bookstore clues read", Progression.Has(Flag.WiringRead) && Progression.Has(Flag.RadioListingRead));
            yield return Read(Doc("Visitor's Log"));
            Check("Visitor's log read", Progression.Has(Flag.VisitorLogRead));

            // ---------------- fuse box
            yield return FocusOn(new Vector3(6f, 0, 14.3f), 0, lv.FuseBox.Breakers[0].transform.position);
            Check("Raycast focuses a breaker", inter.Focus is Breaker, inter.FocusPrompt ?? ("none; " + RayDiag()));
            Breaker Br(Symbol s) => lv.FuseBox.Breakers.Find(b => b.Mark == s);
            Br(Symbol.Bulb).Interact(inter);
            yield return W(0.3f);
            Check("Breakers do nothing without a fuse", !Br(Symbol.Bulb).On);
            Find<FuseSlot>().Interact(inter);
            yield return W(0.5f);
            Check("Fuse inserted", Progression.Has(Flag.FuseInserted) && !Inventory.Has(KeyItem.Fuse));
            Br(Symbol.Bolt).Interact(inter);
            yield return W(2.2f);
            Check("Wrong breaker order trips the panel", !Progression.Has(Flag.HallPowerRestored) && lv.FuseBox.Breakers.TrueForAll(b => !b.On));
            foreach (var s in lv.FuseBox.Solution) { Br(s).Interact(inter); yield return W(0.25f); }
            yield return W(0.5f);
            Check("Bulb, book, gear, bolt restores hall power", Progression.Has(Flag.HallPowerRestored));
            yield return W(2.5f);
            Check("Hall and bookstore lights come on", lv.HallPowered.TrueForAll(l => !l.PoweredOff));
            Check("Wave 2 triggered by hall power", WaveDirector.I.Stage == 2);
            Check("NPCs reach the late story stage", CafeNPC.StoryStage == 2);
            Shot("13_fuse_box_on");

            // ---------------- the shelf
            yield return FocusOn(new Vector3(16.3f, 0, 24.4f), 0, lv.CorrectBook.transform.position);
            Check("Raycast focuses the crescent book", inter.Focus == (IInteractable)lv.CorrectBook, inter.FocusPrompt ?? "none");
            Shot("14_bookstore_lit");
            var wrongBook = lv.WrongBooks[0];
            wrongBook.Interact(inter);
            yield return W(1f);
            Check("Wrong book does not open the shelf", !lv.Shelf.IsOpen);
            lv.CorrectBook.Interact(inter);
            yield return W(5f);
            Check("Correct book opens the secret shelf", Progression.Has(Flag.ShelfOpened));
            Check("Wave 3 triggered", WaveDirector.I.Stage == 3);
            yield return W(2.5f);
            Check("NPCs revealed as zombies", Progression.Has(Flag.NpcsRevealed) && lv.Npcs.TrueForAll(n => n.GetComponent<ZombieAI>() != null));
            Tp(new Vector3(16.25f, 0, 23.5f), 0);
            yield return null;
            Shot("15_secret_shelf_open");

            if (!lv.BookstoreDoor.IsOpen) { Info("Bookstore door had swung shut (scripted event) - reopening for the path check"); lv.BookstoreDoor.Open(new Vector3(LevelLayout.BookDoorX, 0, 14f)); yield return W(1.2f); }
            var path = new NavMeshPath();
            NavMesh.CalculatePath(new Vector3(18f, 0, 3f), new Vector3(16f, -4f, 40f), NavMesh.AllAreas, path);
            Check("Zombies can path café -> bunker once doors are open", path.status == NavMeshPathStatus.PathComplete, path.status.ToString());

            Tp(new Vector3(16.25f, 0, 25.0f), 0);
            fpc.ScriptedMove = new Vector2(0, 1);
            t0 = Time.time;
            while (Time.time - t0 < 6f && fpc.transform.position.z < 36f) yield return null;
            fpc.ScriptedMove = Vector2.zero;
            Check("Walked through the secret passage and down the stairs", fpc.transform.position.y < -3.5f && Progression.Has(Flag.BunkerEntered), $"pos {fpc.transform.position}");
            Shot("16_bunker");

            // ---------------- power panel is locked out until the radio
            PanelSwitch Sw(Symbol s) { foreach (var sw in lv.Panel.Switches) if (sw.Mark == s) return sw; return null; }
            yield return FocusOn(new Vector3(21.5f, -4f, 40f), 90, Sw(Symbol.Cup).transform.position);
            Check("Raycast focuses a panel switch", inter.Focus is PanelSwitch, inter.FocusPrompt ?? "none");
            Sw(Symbol.Cup).Interact(inter);
            yield return W(0.5f);
            Check("Panel locked out before the radio", !Sw(Symbol.Cup).On && !Progression.Has(Flag.PowerRestored));

            // ---------------- radio 104.7
            yield return Read(Doc("Scrawl Above the Radio"));
            Check("Bunker frequency clue read", Progression.Has(Flag.BunkerFreqRead));
            yield return FocusOn(new Vector3(21.5f, -4f, 43.7f), 0, lv.Radio.Knob.position);
            Check("Raycast focuses the radio", inter.Focus is RadioTuner, inter.FocusPrompt ?? ("none; " + RayDiag()));
            Shot("17_radio");
            while (lv.Radio.Freq < 1060) lv.Radio.Adjust(1);   // sweep past it
            yield return W(1f);
            Check("Sweeping past 104.7 does nothing", !Progression.Has(Flag.RadioTuned));
            while (lv.Radio.Freq > RadioTuner.Target) lv.Radio.Adjust(-1);
            yield return WaitFor(() => Progression.Has(Flag.RadioTuned), 25f);
            Check("Holding 104.7 plays the transmission and releases the panel", Progression.Has(Flag.RadioTuned));
            yield return Read(Doc("Research Notes"));
            yield return Read(Doc("Photograph"));
            yield return Read(Doc("Maintenance Log"));
            yield return Read(Doc("Tape 7 (transcript)"));
            Check("All 7 memories collected", Journal.CollectibleCount == Journal.CollectibleTotal && Progression.Has(Flag.AllCollectibles), $"{Journal.CollectibleCount}/{Journal.CollectibleTotal}");

            // ---------------- power panel
            yield return FocusOn(new Vector3(21.5f, -4f, 40f), 90, Sw(Symbol.Cup).transform.position);
            Sw(Symbol.Key).Interact(inter);
            Sw(Symbol.Cup).Interact(inter);
            Sw(Symbol.Crescent).Interact(inter);
            yield return W(2.2f);
            Check("Wrong order does not restore power", !Progression.Has(Flag.PowerRestored));
            Check("Wrong order resets switches", lv.Panel.Switches.TrueForAll(s => !s.On));
            lv.ExitConsole.Interact(inter);
            Check("Exit needs power", !Progression.Has(Flag.ExitOpened));
            Sw(Symbol.Cup).Interact(inter);
            Sw(Symbol.Crescent).Interact(inter);
            Sw(Symbol.Key).Interact(inter);
            yield return W(1.2f);
            Check("Correct order (cup, crescent, key) restores power", Progression.Has(Flag.PowerRestored));
            Check("Wave 4 triggered", WaveDirector.I.Stage == 4);
            yield return W(1f);
            Shot("18_power_on");

            yield return FocusOn(new Vector3(18.6f, -4f, 44.4f), 0, lv.ExitConsole.transform.position + Vector3.up);
            Check("Raycast focuses exit lever", inter.Focus is ExitConsole, inter.FocusPrompt ?? "none");
            lv.ExitConsole.Interact(inter);
            yield return W(5f);
            Check("Blast door opened", Progression.Has(Flag.ExitOpened));

            // ---------------- the memory room
            Tp(new Vector3(16.25f, -4f, 44.8f), 0);
            fpc.ScriptedMove = new Vector2(0, 1);
            t0 = Time.time;
            while (Time.time - t0 < 8f && fpc.transform.position.z < 55.2f) yield return null;
            fpc.ScriptedMove = Vector2.zero;
            Check("Walked through the blast door into the memory room", Progression.Has(Flag.MemoryRoomEntered), $"pos {fpc.transform.position}");
            var table = lv.MemoryTable;
            Check("Memory table has 5 places and 6 objects", table.Slots.Count == 5 && table.Objects.Count == 6);
            Check("Final door locked", table.FinalDoor.Locked);
            Tp(new Vector3(14.2f, -4f, 57f), -90);
            yield return null;
            var keysObj = table.Objects.Find(o => o.Noun == "keys");
            Look(keysObj.transform.position);
            yield return null; yield return null;
            Check("Raycast focuses a memory object", inter.Focus is MemoryObject, inter.FocusPrompt ?? ("none; " + RayDiag()));
            Shot("19_memory_room");
            MemoryObject O(string noun) => table.Objects.Find(o => o.Noun == noun);
            // wrong: the photograph in place 5
            string[] wrongOrder = { "keys", "receipt", "cup", "notebook", "photograph" };
            for (int i = 0; i < 5; i++) { O(wrongOrder[i]).Interact(inter); table.Slots[i].Interact(inter); yield return W(0.15f); }
            yield return W(3f);
            Check("Wrong order is rejected and reset", !table.Solved && table.Attempts == 1 && table.Slots.TrueForAll(s => s.Occupant == null));
            Check("Hint for the memory table gives the order", HintSystem.Peek(2).Contains("Keys, receipt, cup, notebook, clock"), HintSystem.Peek(2));
            string[] right = { "keys", "receipt", "cup", "notebook", "small clock" };
            Tp(new Vector3(16.25f, -4f, 55.9f), 0);
            yield return null;
            for (int i = 0; i < 5; i++) { O(right[i]).Interact(inter); table.Slots[i].Interact(inter); yield return W(0.15f); }
            yield return WaitFor(() => Progression.Has(Flag.MemorySolved), 3f);
            Check("Keys, receipt, cup, notebook, clock solves the memory", Progression.Has(Flag.MemorySolved));
            yield return W(0.5f);
            Check("Zombies fall silent", ZombieAI.Silenced && WaveDirector.I.Silenced);
            yield return W(0.3f);
            Check("Silenced zombies no longer block movement", ZombieAI.All.TrueForAll(z => { var c = z.GetComponent<CapsuleCollider>(); return c == null || c.isTrigger; }), "zombies " + ZombieAI.All.Count);
            Shot("20_memory_solved");
            yield return WaitFor(() => table.FinalDoor.IsOpen, 8f);
            Check("Final door opens onto white", !table.FinalDoor.Locked && table.FinalDoor.IsOpen);
            yield return W(5f);
            Shot("21_white_corridor");

            // ---------------- the ending
            Tp(new Vector3(16.25f, -4f, 60.0f), 0);
            yield return null;
            fpc.ScriptedMove = new Vector2(0, 1);
            yield return WaitFor(() => Progression.Has(Flag.EndingStarted), 5f);
            fpc.ScriptedMove = Vector2.zero;
            Check("Walking into the light starts the ending", Progression.Has(Flag.EndingStarted) && gm.CinematicLock);
            var before = fpc.transform.position;
            fpc.ScriptedMove = new Vector2(0, 1);
            yield return W(1.5f);
            fpc.ScriptedMove = Vector2.zero;
            Check("Player cannot walk away during the ending", Vector3.Distance(before, fpc.transform.position) < 0.3f);
            yield return WaitFor(() => Progression.I.CurrentArea == Area.Cafe, 20f);
            yield return W(3.5f);
            Check("Wakes up in the café", Progression.I.CurrentArea == Area.Cafe && ZombieAI.All.Count == 0);
            Shot("22_morning_cafe");
            yield return W(6f);
            Shot("23_morning_table");
            yield return W(6f);
            Shot("24_morning_door");
            yield return WaitFor(() => gm.State == GameState.Victory, 40f);
            Check("Ending finishes with the victory screen", gm.State == GameState.Victory && Progression.Has(Flag.Escaped));
            Check("Completion time recorded", gm.ElapsedTime > 1f && GameSettings.BestTime > 0, GameSettings.FormatTime(gm.ElapsedTime));
            Info($"Spawned by director: {WaveDirector.I.TotalSpawned}, hits taken (god mode): {gm.Health.HitsTaken}, hints used: {HintSystem.I.HintsUsed}");
            Info($"Average frame time: {frameTimeAcc / Mathf.Max(1, frames) * 1000f:F1} ms over {frames} frames");

            phase = 1;
            gm.Restart();
        }

        IEnumerator RunAfterRestart()
        {
            yield return null;
            yield return W(1f);
            gm = GameManager.I;
            lv = GameBootstrap.Current.Level;
            fpc = gm.Player;
            Check("Restart goes straight into gameplay", gm.State == GameState.Playing);
            Check("Restart resets progression", !Progression.Has(Flag.PowerRestored) && !Progression.Has(Flag.RegisterOpened) && !Progression.Has(Flag.EndingStarted));
            Check("Restart re-locks the doors", lv.BookstoreDoor.Locked && lv.CafeDoor.Locked);
            Check("Restart empties the inventory", Inventory.Items.Count == 0);
            Check("Restart resets the register", !Find<RegisterLock>().Opened);
            Check("Restart resets the secret shelf", !lv.Shelf.IsOpen);
            Check("Restart resets waves and silence", WaveDirector.I.Stage == 0 && ZombieAI.All.Count == 0 && !ZombieAI.Silenced);
            Check("Restart restores health", Mathf.Approximately(gm.Health.Current, gm.Health.Max));
            Check("Restart restores drawer items", lv.Drawer.Contents.Count == 3);
            Check("Restart resets collectibles", Journal.CollectibleCount == 0);
            Check("Restart puts the player back in the café", Progression.I.CurrentArea == Area.Cafe);
            Check("Restart clears the cinematic lock", !gm.CinematicLock && !fpc.Cinematic);
            Finish();
        }

        /// <summary>The Play/Settings/Quit buttons must not cover the title or tagline (playtest feedback).</summary>
        void CheckMenuLayout()
        {
            Rect R(string path)
            {
                var go = GameObject.Find(path);
                if (go == null) return new Rect();
                var c = new Vector3[4];
                ((RectTransform)go.transform).GetWorldCorners(c);
                return Rect.MinMaxRect(c[0].x, c[0].y, c[2].x, c[2].y);
            }
            const string root = "UI/Canvas/MainMenu/Content/";
            var title = R(root + "Title");
            var tag = R(root + "Tagline");
            var buttons = R(root + "Buttons");
            var note = R(root + "Note");
            var canvas = R("UI/Canvas/MainMenu");
            Check("Menu elements found", title.width > 0 && tag.width > 0 && buttons.width > 0 && note.width > 0);
            Check("Menu buttons sit below the title and tagline", buttons.yMax < tag.yMin && tag.yMax <= title.yMin + 1f,
                $"screen {Screen.width}x{Screen.height}, title {title}, tagline {tag}, buttons {buttons}");
            Check("Menu buttons sit above the bottom notes", buttons.yMin > note.yMax, $"buttons {buttons}, note {note}");
            Check("Menu fits on screen", title.yMax <= canvas.yMax + 1f && note.yMin >= canvas.yMin - 1f, $"canvas {canvas}");
        }

        void Finish()
        {
            log.AppendLine($"\nRESULT: {passes} passed, {failures} failed");
            var path = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "Logs", "autotest_report.txt"));
            File.WriteAllText(path, log.ToString());
            Debug.Log("[AutoTest] Report written to " + path);
#if UNITY_EDITOR
            UnityEditor.EditorApplication.Exit(failures == 0 ? 0 : 1);
#else
            Application.Quit(failures == 0 ? 0 : 1);
#endif
        }
    }
}
