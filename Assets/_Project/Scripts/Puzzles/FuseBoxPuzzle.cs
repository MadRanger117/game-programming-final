using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace ZombieEscape
{
    /// <summary>
    /// Hallway electrical panel. First the spare fuse (from the café's staff cupboard) goes into the empty
    /// holder, then four breakers marked with symbols must be thrown in the right order:
    /// BULB (lights first - café maintenance note) -> BOOK -> GEAR (bookstore wiring diagram: the shop
    /// circuit before the lift motor) -> BOLT (MAIN always last - maintenance note).
    /// A wrong order trips everything back off; nothing is ever lost.
    /// Success: hallway and bookstore lights come on, the secret-shelf mechanism gets power, a new wave.
    /// </summary>
    public class FuseBox : MonoBehaviour
    {
        public readonly Symbol[] Solution = { Symbol.Bulb, Symbol.Book, Symbol.Gear, Symbol.Bolt };
        public List<Breaker> Breakers = new List<Breaker>();
        public GameObject FuseVisual;        // shown once inserted
        public Renderer PilotLamp;
        public Transform SparkPoint;
        public bool FuseIn { get; private set; }
        public bool Solved { get; private set; }
        public int Attempts { get; private set; }
        public bool AcceptingInput => FuseIn && !Solved && !resetting;

        readonly List<Symbol> entered = new List<Symbol>();
        bool resetting;

        void Start()
        {
            if (FuseVisual != null) FuseVisual.SetActive(false);
        }

        public void InsertFuse()
        {
            if (FuseIn) return;
            FuseIn = true;
            Inventory.Remove(KeyItem.Fuse);
            if (FuseVisual != null) FuseVisual.SetActive(true);
            AudioManager.At(Sfx.Unlatch, transform.position, 0.8f, 1.4f);
            AudioManager.At(Sfx.Hum, transform.position, 0.25f, 1.3f, 8f);
            if (PilotLamp != null) Mats.SetEmission(PilotLamp.material, new Color(1f, 0.6f, 0.15f) * 2f);
            Progression.Set(Flag.FuseInserted);
            UIManager.I?.Toast("The fuse clicks into place. A faint hum. The breakers have current now.", 4f);
        }

        public void OnBreaker(Breaker b)
        {
            if (!FuseIn)
            {
                AudioManager.At(Sfx.Lever, b.transform.position, 0.5f, 1.2f);
                UIManager.I?.Toast("The breaker flops back. Nothing. The fuse holder at the top is empty.", 4f);
                return;
            }
            if (!AcceptingInput || b.On) return;
            b.Set(true);
            entered.Add(b.Mark);
            AudioManager.At(Sfx.Lever, b.transform.position, 0.8f, Random.Range(1.05f, 1.2f));
            // wrong as soon as the prefix diverges - quicker feedback, same rule
            int i = entered.Count - 1;
            if (entered[i] != Solution[i]) { StartCoroutine(Trip()); return; }
            if (entered.Count == Solution.Length) StartCoroutine(Solve());
        }

        IEnumerator Trip()
        {
            resetting = true;
            Attempts++;
            yield return new WaitForSeconds(0.3f);
            AudioManager.At(Sfx.Spark, SparkPoint != null ? SparkPoint.position : transform.position, 1f, 1.1f);
            Sparks.Burst(SparkPoint != null ? SparkPoint.position : transform.position, -transform.forward);
            foreach (var br in Breakers) br.Flash();
            UIManager.I?.Toast(Attempts == 1
                ? "A crack and a spark - every breaker trips back off. Wrong order."
                : "It trips again. Something has to go first, and something has to go last.", 4f);
            yield return new WaitForSeconds(1.0f);
            foreach (var br in Breakers) br.Set(false);
            entered.Clear();
            resetting = false;
        }

        IEnumerator Solve()
        {
            Solved = true;
            yield return new WaitForSeconds(0.4f);
            AudioManager.At(Sfx.PowerUp, transform.position, 1f, 1.15f, 35f);
            if (PilotLamp != null) Mats.SetEmission(PilotLamp.material, new Color(0.3f, 1f, 0.4f) * 2.5f);
            foreach (var br in Breakers) br.SetLamp(new Color(0.3f, 1f, 0.4f) * 2.5f);
            Progression.Set(Flag.HallPowerRestored);
            UIManager.I?.Toast("Lights shudder on down the hallway - and through the bookstore. Somewhere behind a wall, a motor whirs.", 5f);
        }
    }

    /// <summary>The empty fuse holder at the top of the hallway panel.</summary>
    public class FuseSlot : MonoBehaviour, IInteractable
    {
        public FuseBox Box;
        public string Prompt => Box.FuseIn ? null : (Inventory.Has(KeyItem.Fuse) ? "insert the fuse" : "look at the empty fuse holder");
        public bool CanInteract => !Box.FuseIn;

        public void Interact(PlayerInteractor who)
        {
            if (Inventory.Has(KeyItem.Fuse)) { Box.InsertFuse(); return; }
            AudioManager.At(Sfx.Wrong, transform.position, 0.4f);
            UIManager.I?.Toast("The fuse holder is empty. Without a fuse none of these breakers will do anything.", 4.5f);
        }
    }

    /// <summary>One labelled breaker on the hallway panel.</summary>
    public class Breaker : MonoBehaviour, IInteractable
    {
        public Symbol Mark;
        public FuseBox Box;
        public Transform Handle;
        public Renderer Lamp;
        public bool On { get; private set; }
        float angle = -35f;

        public string Prompt => On ? null : $"throw the {Tex.SymbolName(Mark)} breaker";
        public bool CanInteract => !On && !Box.Solved;

        public void Interact(PlayerInteractor who) => Box.OnBreaker(this);

        public void Set(bool on)
        {
            On = on;
            SetLamp(on ? new Color(1f, 0.7f, 0.25f) * 2f : Color.black);
        }

        public void SetLamp(Color c) { if (Lamp != null) Mats.SetEmission(Lamp.material, c); }

        public void Flash() => SetLamp(new Color(1f, 0.1f, 0.05f) * 3f);

        void Update()
        {
            angle = Mathf.MoveTowards(angle, On ? 35f : -35f, Time.deltaTime * 350f);
            if (Handle != null) Handle.localRotation = Quaternion.Euler(-angle, 0, 0);
        }
    }

    /// <summary>Tiny procedural spark burst (no particle assets needed).</summary>
    public static class Sparks
    {
        static Material mat;

        public static void Burst(Vector3 pos, Vector3 dir, int count = 26)
        {
            if (mat == null) mat = Mats.Emissive(new Color(1f, 0.8f, 0.4f), new Color(1f, 0.65f, 0.25f) * 6f);
            var go = new GameObject("Sparks");
            go.transform.position = pos;
            var ps = go.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = ps.main;
            main.duration = 0.3f;
            main.loop = false;
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.25f, 0.6f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(1.5f, 4f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.015f, 0.035f);
            main.gravityModifier = 1.2f;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.stopAction = ParticleSystemStopAction.Destroy;
            var em = ps.emission;
            em.rateOverTime = 0;
            em.SetBursts(new[] { new ParticleSystem.Burst(0f, (short)count) });
            var sh = ps.shape;
            sh.shapeType = ParticleSystemShapeType.Cone;
            sh.angle = 50f;
            sh.radius = 0.02f;
            go.transform.rotation = Quaternion.LookRotation(dir.sqrMagnitude > 0.01f ? dir : Vector3.up);
            var r = go.GetComponent<ParticleSystemRenderer>();
            r.sharedMaterial = mat;
            r.renderMode = ParticleSystemRenderMode.Stretch;
            r.velocityScale = 0.04f;
            r.lengthScale = 1f;
            var l = go.AddComponent<Light>();
            l.type = LightType.Point;
            l.color = new Color(1f, 0.7f, 0.35f);
            l.range = 3f;
            l.intensity = 2.5f;
            go.AddComponent<SparkLightFade>();
            ps.Play();
        }
    }

    public class SparkLightFade : MonoBehaviour
    {
        Light l; float t;
        void Awake() { l = GetComponent<Light>(); }
        void Update() { t += Time.deltaTime; if (l != null) l.intensity = Mathf.Max(0, 2.5f * (1 - t / 0.25f)); }
    }
}
