using System.Collections;
using UnityEngine;

namespace ZombieEscape
{
    /// <summary>
    /// The café's stopped long-case clock (optional side puzzle). Three symbols are painted on its face:
    /// an eye at 11, a star at 4 and a spiral at 8. Clues elsewhere say which hand points at which symbol:
    /// the closing note (eye - short hand), a carving on a café bookshelf (star - long hand) and a child's
    /// drawing in the hallway (spiral - thin hand). Setting 11 / 4 / 8 starts the clock and opens the case,
    /// revealing a radio station card. Afterwards the clock misbehaves (runs backwards, stops) - purely
    /// cosmetic, the puzzle stays solved.
    /// </summary>
    public class WallClock : MonoBehaviour, IInteractable
    {
        public Transform HourHand, MinuteHand, SecondHand;
        public Transform CaseDoorPivot;
        public Readable Card;
        public Transform Pendulum;

        /// <summary>Positions in twelfths of a turn (0 = 12 o'clock).</summary>
        public readonly int[] Steps = { 3, 3, 7 };
        public static readonly int[] Solution = { 11, 4, 8 };
        static readonly string[] HandNames = { "short hand", "long hand", "thin hand" };
        static readonly string[] HandColours = { "#E0A640", "#5B7FE0", "#E0473A" };
        static readonly string[] ColourNames = { "gold", "blue", "red" };

        public bool Solved { get; private set; }
        float[] shown = new float[3];       // displayed angle in steps (animated)
        bool running, backwards, stopped;
        float runSeconds;
        AudioSource tickLoop;
        float followTickUntil, nextFollowTick;
        bool horrorDone;
        float solvedAt;

        public string Prompt => "look at the clock";
        public bool CanInteract => true;

        void Start()
        {
            for (int i = 0; i < 3; i++) shown[i] = Steps[i];
            Apply();
            if (Card != null) Card.enabled = false;
            tickLoop = AudioManager.MakeLoop(transform, Sfx.ClockTick, 0.5f, 9f, false);
        }

        public void Interact(PlayerInteractor who)
        {
            Progression.Set(Flag.ClockInspected);
            AudioManager.At(Sfx.Tick, transform.position, 0.5f);
            string msg;
            if (!Solved)
                msg = "The clock has stopped. Three marks are painted on the face: an eye, a star and a spiral. The three keys under the face are painted gold, blue and red, like the hands they turn.";
            else if (stopped)
                msg = "It has stopped again. You can still hear it ticking.";
            else if (backwards)
                msg = "The hands are turning backwards.";
            else
                msg = "It's running now. The case door hangs open.";
            UIManager.I?.Toast(msg, 5f);
        }

        public string HandName(int hand) => HandNames[hand];

        /// <summary>"short hand (gold)" in that hand's colour, for prompts.</summary>
        public string HandLabel(int hand) => $"<color={HandColours[hand]}>{HandNames[hand]} ({ColourNames[hand]})</color>";

        /// <summary>The hour the hand currently points at, 1-12.</summary>
        public int HandHour(int hand) => Steps[hand] == 0 ? 12 : Steps[hand];

        public void Step(int hand, int dir)
        {
            if (Solved) return;
            Steps[hand] = (Steps[hand] + dir + 12) % 12;
            AudioManager.At(Sfx.Tick, transform.position, 0.7f, hand == 0 ? 0.8f : hand == 1 ? 1f : 1.25f, 10f);
            Progression.Set(Flag.ClockInspected);
            if (Steps[0] == Solution[0] && Steps[1] == Solution[1] && Steps[2] == Solution[2])
                StartCoroutine(SolveRoutine());
        }

        IEnumerator SolveRoutine()
        {
            Solved = true;
            yield return new WaitForSeconds(0.6f);
            AudioManager.At(Sfx.Chime, transform.position + Vector3.up * 0.4f, 1f, 1f, 30f);
            yield return new WaitForSeconds(1.2f);
            running = true;
            solvedAt = Time.time;
            if (tickLoop != null) tickLoop.Play();
            AudioManager.At(Sfx.Unlatch, CaseDoorPivot != null ? CaseDoorPivot.position : transform.position, 0.9f, 1.2f);
            if (CaseDoorPivot != null) yield return Anim.Rotate(CaseDoorPivot, Quaternion.Euler(0, 110f, 0), 1.1f);
            if (Card != null) Card.enabled = true;
            Progression.Set(Flag.ClockSolved);
            UIManager.I?.Toast("The clock starts ticking. The case door swings open - a card is tucked behind the pendulum.", 5f);
        }

        void Update()
        {
            float dt = Time.deltaTime;
            if (running && !stopped)
            {
                // ticking: the thin hand jumps once per second
                runSeconds += backwards ? -dt * 14f : dt;
                float sec = Mathf.Floor(runSeconds);
                shown[2] = Solution[2] + sec / 5f;
                shown[1] = Solution[1] + sec / 300f;
                shown[0] = Solution[0] + sec / 3600f;
                if (Pendulum != null) Pendulum.localRotation = Quaternion.Euler(0, 0, Mathf.Sin(Time.time * Mathf.PI) * 7f);

                // scripted: some time after you've solved it, while you're not looking, it starts running backwards...
                if (!horrorDone && !backwards && Time.time - solvedAt > 25f && !PlayerLooking())
                {
                    backwards = true;
                    if (tickLoop != null) tickLoop.pitch = 1.6f;
                }
                // ...and then stops dead. The ticking does not.
                if (backwards && Time.time - solvedAt > 33f)
                {
                    stopped = true;
                    horrorDone = true;
                    if (tickLoop != null) tickLoop.Stop();
                    followTickUntil = Time.time + 45f;
                }
            }
            else if (!running)
            {
                for (int i = 0; i < 3; i++) shown[i] = Mathf.MoveTowards(shown[i], ShortestTarget(shown[i], Steps[i]), dt * 10f);
            }
            Apply();

            // the "phantom" ticking follows the player for a while (2D, quiet)
            if (stopped && Time.time < followTickUntil && Time.time >= nextFollowTick)
            {
                nextFollowTick = Time.time + 1f;
                var gm = GameManager.I;
                if (gm != null && gm.IsWorldActive && !gm.CinematicLock)
                    AudioManager.Play2D(Sfx.Tick, 0.22f * Mathf.Clamp01((followTickUntil - Time.time) / 10f), 0.9f);
            }
        }

        static float ShortestTarget(float cur, int target)
        {
            float t = target;
            while (t - cur > 6f) t -= 12f;
            while (cur - t > 6f) t += 12f;
            return t;
        }

        bool PlayerLooking()
        {
            var gm = GameManager.I;
            if (gm == null || gm.Player == null) return true;
            var cam = gm.Player.Cam.transform;
            Vector3 to = transform.position - cam.position;
            return to.magnitude < 15f && Vector3.Dot(cam.forward, to.normalized) > 0.4f;
        }

        void Apply()
        {
            if (HourHand != null) HourHand.localRotation = Quaternion.Euler(0, 0, -shown[0] * 30f);
            if (MinuteHand != null) MinuteHand.localRotation = Quaternion.Euler(0, 0, -shown[1] * 30f);
            if (SecondHand != null) SecondHand.localRotation = Quaternion.Euler(0, 0, -shown[2] * 30f);
        }
    }

    /// <summary>One of the three brass winding keys under the clock face; each turns one hand.</summary>
    public class ClockKnob : MonoBehaviour, IAdjustable
    {
        public WallClock Clock;
        public int Hand;
        public Transform Knob;

        public string Prompt => Clock.Solved ? null
            : $"turn the {Clock.HandLabel(Hand)}, now at {Clock.HandHour(Hand)}   <size=20>right click: back</size>";
        public bool CanInteract => !Clock.Solved;
        public bool Repeat => false;

        public void Interact(PlayerInteractor who) => Adjust(1);

        public void Adjust(int dir)
        {
            Clock.Step(Hand, dir);
            if (Knob != null) Knob.localRotation *= Quaternion.Euler(0, 0, -dir * 30f);
        }
    }
}
