using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace ZombieEscape
{
    /// <summary>One breaker lever on the bunker power panel, marked with a symbol.</summary>
    public class PanelSwitch : MonoBehaviour, IInteractable
    {
        public Symbol Mark;
        public PowerPanel Panel;
        public Transform Handle;
        public Renderer Lamp;
        public bool On { get; private set; }
        float angle;

        public string Prompt => On ? null : (Progression.Has(Flag.RadioTuned) ? $"throw the {Tex.SymbolName(Mark)} switch" : $"throw the {Tex.SymbolName(Mark)} switch (locked out)");
        public bool CanInteract => !On && Panel != null && (Panel.AcceptingInput || !Progression.Has(Flag.RadioTuned));

        public void Interact(PlayerInteractor who) => Panel.OnSwitch(this);

        public void Set(bool on)
        {
            On = on;
            SetLamp(on ? new Color(1f, 0.75f, 0.2f) * 2.5f : Color.black);
        }

        public void SetLamp(Color emission)
        {
            if (Lamp != null) Mats.SetEmission(Lamp.material, emission);
        }

        void Update()
        {
            angle = Mathf.MoveTowards(angle, On ? 50f : -50f, Time.deltaTime * 400f); // up = on
            if (Handle != null) Handle.localRotation = Quaternion.Euler(angle, 0, 0);
        }
    }

    /// <summary>
    /// Bunker power: three switches must be thrown in the order shown on the café receipt
    /// (cup, crescent, key). The panel is locked out until the radio picks up the signal (104.7).
    /// A wrong full sequence sparks and resets; it never locks the player out.
    /// </summary>
    public class PowerPanel : MonoBehaviour
    {
        public readonly Symbol[] Solution = { Symbol.Cup, Symbol.Crescent, Symbol.Key };
        public List<PanelSwitch> Switches = new List<PanelSwitch>();
        public Renderer MainLamp;
        public Renderer LockoutLamp;
        public Transform SparkPoint;
        public bool Solved { get; private set; }
        public bool AcceptingInput => !Solved && !resetting && Progression.Has(Flag.RadioTuned);

        void Start()
        {
            if (Progression.I != null) Progression.I.FlagSet += f =>
            {
                if (f == Flag.RadioTuned && LockoutLamp != null) Mats.SetEmission(LockoutLamp.material, Color.black);
            };
        }
        public int Attempts { get; private set; }

        readonly List<Symbol> entered = new List<Symbol>();
        bool resetting;

        public void OnSwitch(PanelSwitch s)
        {
            if (!Solved && !Progression.Has(Flag.RadioTuned))
            {
                AudioManager.At(Sfx.Locked, s.transform.position, 0.6f, 1.4f);
                UIManager.I?.Toast("The switches won't move. A lit plate above them reads: LOCKOUT - RELEASE ON SIGNAL.", 4.5f);
                return;
            }
            if (!AcceptingInput || s.On) return;
            s.Set(true);
            entered.Add(s.Mark);
            AudioManager.At(Sfx.Lever, s.transform.position, 0.9f, Random.Range(0.95f, 1.05f));
            if (entered.Count < Solution.Length) return;

            bool ok = true;
            for (int i = 0; i < Solution.Length; i++) if (entered[i] != Solution[i]) ok = false;
            if (ok) StartCoroutine(Solve());
            else StartCoroutine(Fail());
        }

        IEnumerator Fail()
        {
            resetting = true;
            Attempts++;
            yield return new WaitForSeconds(0.35f);
            AudioManager.At(Sfx.Buzzer, transform.position, 1f);
            AudioManager.At(Sfx.Spark, SparkPoint != null ? SparkPoint.position : transform.position, 1f);
            Sparks.Burst((SparkPoint != null ? SparkPoint.position : transform.position) + transform.forward * -0.2f + Vector3.up * 0.3f, -transform.forward, 34);
            foreach (var s in Switches) s.SetLamp(new Color(1f, 0.05f, 0.05f) * 3f);
            UIManager.I?.Toast(Attempts == 1
                ? "The panel sparks and every breaker snaps back. Wrong order."
                : "Wrong order again. Think about the order it was served.");
            yield return new WaitForSeconds(1.2f);
            foreach (var s in Switches) s.Set(false);
            entered.Clear();
            resetting = false;
        }

        IEnumerator Solve()
        {
            Solved = true;
            yield return new WaitForSeconds(0.3f);
            foreach (var s in Switches) s.SetLamp(new Color(0.1f, 1f, 0.3f) * 3f);
            if (MainLamp != null) Mats.SetEmission(MainLamp.material, new Color(0.1f, 1f, 0.3f) * 4f);
            AudioManager.At(Sfx.PowerUp, transform.position, 1f, 1f, 40f);
            Progression.Set(Flag.PowerRestored);
            UIManager.I?.Toast("Power restored. Somewhere a heavy lock disengages.");
        }
    }

    /// <summary>The blast door that sinks into the floor once the exit console is used.</summary>
    public class BlastDoor : MonoBehaviour
    {
        public float Drop = 2.75f;
        public bool Opening { get; private set; }

        public void Open()
        {
            if (Opening) return;
            Opening = true;
            StartCoroutine(OpenRoutine());
        }

        IEnumerator OpenRoutine()
        {
            AudioManager.At(Sfx.ShelfGrind, transform.position + Vector3.up, 1f, 0.6f, 40f);
            var start = transform.position;
            var end = start + Vector3.down * Drop;
            const float dur = 4.5f;
            for (float t = 0; t < dur; t += Time.deltaTime)
            {
                transform.position = Vector3.Lerp(start, end, Mathf.SmoothStep(0, 1, t / dur));
                if (Random.value < 0.05f && GameManager.I != null) GameManager.I.Player.AddShake(0.15f);
                yield return null;
            }
            transform.position = end;
        }
    }

    /// <summary>The lever beside the blast door. Needs power from the panel.</summary>
    public class ExitConsole : MonoBehaviour, IInteractable
    {
        public BlastDoor Door;
        public Renderer Lamp;
        public Transform Handle;
        bool used;

        void Start()
        {
            if (Progression.I != null) Progression.I.FlagSet += OnFlag;
        }

        void OnDestroy()
        {
            if (Progression.I != null) Progression.I.FlagSet -= OnFlag;
        }

        void OnFlag(Flag f)
        {
            if (f == Flag.PowerRestored && Lamp != null) Mats.SetEmission(Lamp.material, new Color(0.1f, 1f, 0.3f) * 4f);
        }

        public string Prompt => used ? null : (Progression.Has(Flag.PowerRestored) ? "pull the exit lever" : "pull the exit lever (no power)");
        public bool CanInteract => !used;

        public void Interact(PlayerInteractor who)
        {
            if (!Progression.Has(Flag.PowerRestored))
            {
                AudioManager.At(Sfx.Wrong, transform.position, 0.8f);
                UIManager.I?.Toast("The lever moves, but nothing happens. The exit has no power.");
                return;
            }
            used = true;
            if (Handle != null) Handle.localRotation = Quaternion.Euler(-60, 0, 0);
            AudioManager.At(Sfx.Lever, transform.position, 1f, 0.8f);
            Door.Open();
            Progression.Set(Flag.ExitOpened);
        }
    }

    /// <summary>Legacy trigger at the end of the old exit corridor (no longer placed - the memory room follows).</summary>
    public class VictoryZone : MonoBehaviour
    {
        void OnTriggerEnter(Collider other)
        {
            var gm = GameManager.I;
            if (gm == null || other.GetComponent<FirstPersonController>() == null) return;
            if (!Progression.Has(Flag.ExitOpened)) return;
            Progression.Set(Flag.Escaped);
            AudioManager.Play2D(Sfx.Victory, 0.9f);
            gm.Victory();
        }
    }
}
