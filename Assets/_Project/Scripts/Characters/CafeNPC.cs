using System.Collections;
using UnityEngine;

namespace ZombieEscape
{
    /// <summary>
    /// One of the two "employees" behind the counter. Dialogue follows the story, not the clock:
    /// early (friendly, with the clues about the order and the opening time), middle (after the register
    /// opens or the first zombie wave: repeated questions, warnings), late (after the hallway power comes
    /// back: they know). Head tracking gets too precise and pauses grow longer as it goes. They turn when
    /// the secret shelf opens - and even then, if you get close, they still whisper.
    /// </summary>
    public class CafeNPC : MonoBehaviour, IInteractable
    {
        public string Speaker = "Barista";
        public string[][] LinesByStage;   // [0] early, [1] middle, [2] late
        public string RepeatLine;          // optional line said every other time in the early stage
        public HumanoidRig Rig;
        public float BaseYaw;
        public bool Revealed { get; private set; }

        int lineIdx, talkCount;
        bool talking;
        float stareTimer, stareYaw, glanceTimer;
        float headYaw, headPitch, snapUntil, nextMurmur;
        Transform cam;

        /// <summary>Story stage for dialogue: 0 early, 1 middle, 2 late.</summary>
        public static int StoryStage
        {
            get
            {
                if (Progression.Has(Flag.HallPowerRestored)) return 2;
                if (Progression.Has(Flag.RegisterOpened) || Progression.Has(Flag.CoverKnocked) || Progression.Has(Flag.EnteredHallway)) return 1;
                return 0;
            }
        }

        /// <summary>Scripted: snap the head to the player and hold it, unblinking.</summary>
        public void SnapStare(float seconds) { snapUntil = Time.time + seconds; }

        public string Prompt => Revealed ? null : "talk to the " + Speaker.ToLowerInvariant();
        public bool CanInteract => !Revealed && !talking;

        void Start()
        {
            var gm = GameManager.I;
            if (gm != null && gm.Player != null) cam = gm.Player.Cam.transform;
        }

        int Stage => StoryStage;

        public void Interact(PlayerInteractor who)
        {
            Progression.Set(Flag.TalkedToNpc);
            StartCoroutine(Speak());
        }

        IEnumerator Speak()
        {
            talking = true;
            int stage = Mathf.Min(Stage, LinesByStage.Length - 1);
            var lines = LinesByStage[stage];
            string line;
            if (stage == 0 && RepeatLine != null && talkCount % 2 == 0) line = RepeatLine;
            else { line = lines[lineIdx % lines.Length]; lineIdx++; }
            talkCount++;

            // unsettling pause before answering
            float pause = stage == 0 ? (Random.value < 0.35f ? 1.4f : 0.25f) : 1.2f + stage * 0.6f;
            if (pause > 0.5f) UIManager.I?.Subtitle(Speaker, "...", pause);
            yield return new WaitForSeconds(pause);

            UIManager.I?.Subtitle(Speaker, line, 2.2f + line.Length * 0.045f);
            Rig.Talking = true;
            int blips = Mathf.Clamp(line.Length / 4, 3, 22);
            float basePitch = Speaker == "Barista" ? 1.15f : 0.85f;
            for (int i = 0; i < blips; i++)
            {
                AudioManager.At(Sfx.Blip, Rig.Head.position, 0.45f, basePitch * Random.Range(0.85f, 1.15f) - stage * 0.08f, 12f);
                yield return new WaitForSeconds(0.075f + Random.value * 0.05f);
            }
            Rig.Talking = false;
            yield return new WaitForSeconds(0.5f);
            talking = false;
        }

        void Update()
        {
            if (Rig == null) return;
            if (Revealed) { Murmur(); return; }
            float dt = Time.deltaTime;
            int stage = Stage;
            Rig.MoveSpeed = 0;

            // head tracking - natural with lag at first, then perfectly locked and over-rotated
            float targetYaw = 0, targetPitch = 0;
            bool tracking = false;
            if (cam != null)
            {
                Vector3 to = cam.position - Rig.Head.position;
                if (to.magnitude < 9f)
                {
                    Vector3 local = transform.InverseTransformDirection(to);
                    targetYaw = Mathf.Atan2(local.x, local.z) * Mathf.Rad2Deg;
                    targetPitch = -Mathf.Atan2(local.y, new Vector2(local.x, local.z).magnitude) * Mathf.Rad2Deg;
                    float limit = stage == 0 ? 70f : 150f;
                    tracking = Mathf.Abs(targetYaw) < limit;
                    targetYaw = Mathf.Clamp(targetYaw, -limit, limit);
                }
            }

            glanceTimer -= dt;
            if (stage == 0 && glanceTimer <= 0)
            {
                // at stage 0 they occasionally look away "normally" - or stare at nothing together
                glanceTimer = Random.Range(3f, 7f);
                stareTimer = Random.value < 0.35f ? Random.Range(1.5f, 3f) : 0f;
                stareYaw = Random.Range(-50f, 50f);
            }
            stareTimer -= dt;
            if (stage == 0 && stareTimer > 0) { targetYaw = stareYaw; targetPitch = 8f; tracking = true; }
            if (!tracking) { targetYaw = 0; targetPitch = 6f; }

            if (Time.time < snapUntil && cam != null) { tracking = true; }
            float follow = Time.time < snapUntil ? 60f : (stage == 0 ? 3f : 30f);
            headYaw = Mathf.LerpAngle(headYaw, targetYaw, dt * follow);
            headPitch = Mathf.Lerp(headPitch, Mathf.Clamp(targetPitch, -30f, 30f), dt * follow);
            Rig.HeadYaw = headYaw;
            Rig.HeadPitch = headPitch;
            Rig.HeadRoll = stage >= 2 ? 14f : (stage == 1 ? 5f : 0f);
            Rig.Twitch = stage >= 2 ? 0.25f : (stage == 1 ? 0.06f : 0f);
        }

        /// <summary>After they turn: if you come close, they still talk - quietly.</summary>
        void Murmur()
        {
            if (cam == null || Time.time < nextMurmur || LinesByStage == null || LinesByStage.Length < 3) return;
            if (ZombieAI.Silenced || Progression.Has(Flag.EndingStarted)) return;
            if (Vector3.Distance(cam.position, Rig.Head.position) > 3.5f) return;
            nextMurmur = Time.time + Random.Range(9f, 14f);
            var late = LinesByStage[2];
            string line = late[Random.Range(0, late.Length)];
            UIManager.I?.Subtitle(Speaker, "<i>" + line + "</i>", 3f);
            AudioManager.At(Sfx.Whisper, Rig.Head.position, 0.45f, 0.8f, 8f);
        }

        public void Reveal()
        {
            if (Revealed) return;
            Revealed = true;
            StartCoroutine(RevealRoutine());
        }

        IEnumerator RevealRoutine()
        {
            AudioManager.At(Sfx.Stinger, Rig.Head.position, 1f, 0.9f, 40f);
            for (float t = 0; t < 1.8f; t += Time.deltaTime)
            {
                Rig.Twitch = 1f;
                Rig.ZombieBlend = Mathf.Clamp01(t / 1.8f);
                yield return null;
            }
            Rig.SetSkin(new Color(0.42f, 0.5f, 0.38f));
            Rig.DarkenClothes(0.45f);
            Rig.SetEyes(new Color(1f, 0.05f, 0.02f) * 4f);
            Rig.Twitch = 0.2f;
            AudioManager.At(Sfx.Growl2, Rig.Head.position, 1f, 0.9f, 35f);
            var col = GetComponent<CapsuleCollider>();
            ZombieAI.Convert(gameObject, Rig, col);
            nextMurmur = Time.time + 6f;
        }
    }
}
