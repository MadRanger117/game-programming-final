using System.Collections.Generic;
using UnityEngine;

namespace ZombieEscape
{
    public enum ThrowKind { Cup, Block, Paperweight }

    /// <summary>
    /// A physics object that can be picked up, held, dropped and thrown. Hitting a zombie staggers it.
    /// Objects that fall out of the world respawn in the hallway drawer, so the window puzzle can't soft-lock.
    /// </summary>
    public class Throwable : MonoBehaviour, IInteractable
    {
        public static readonly List<Throwable> All = new List<Throwable>();

        public string DisplayName = "object";
        public ThrowKind Kind;
        public bool IsHeld { get; private set; }
        public float LastThrownTime { get; private set; } = -99f;
        public bool WasThrown => Time.time - LastThrownTime < 4f;

        Rigidbody rb;
        Collider[] cols;
        float lastImpactSound;
        Drawer drawer;
        bool hitZombieThisThrow;

        /// <summary>Extra radius around a flying object that still counts as a zombie hit (moving targets are hard to hit dead-on).</summary>
        public const float ZombieHitAssist = 0.28f;
        static readonly Collider[] overlap = new Collider[8];

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() { All.Clear(); mats = null; }

        void Awake()
        {
            rb = GetComponent<Rigidbody>();
            cols = GetComponentsInChildren<Collider>();
        }

        void OnEnable() => All.Add(this);
        void OnDisable() => All.Remove(this);

        public string Prompt => "pick up " + DisplayName;
        public bool CanInteract => !IsHeld;
        public void Interact(PlayerInteractor who) => who.PickUp(this);

        public Rigidbody Body => rb;

        public void PlaceInDrawer(Drawer d, Transform slot)
        {
            drawer = d;
            rb.isKinematic = true;
            rb.interpolation = RigidbodyInterpolation.None;
            transform.SetParent(slot, false);
            transform.localPosition = Vector3.zero;
            transform.localRotation = Quaternion.identity;
            foreach (var c in cols) c.enabled = true;
            B.SetLayerRecursive(gameObject, 0);
        }

        public void OnPickedUp(Transform holdPoint)
        {
            if (drawer != null) { drawer.Remove(this); drawer = null; }
            IsHeld = true;
            rb.isKinematic = true;
            rb.interpolation = RigidbodyInterpolation.None;
            foreach (var c in cols) c.enabled = false;
            transform.SetParent(holdPoint, false);
            transform.localPosition = Vector3.zero;
            transform.localRotation = Quaternion.Euler(10, -20, 0);
            B.SetLayerRecursive(gameObject, PlayerInteractor.IgnoreRaycastLayer);
        }

        public void Release(Vector3 pos, Vector3 velocity, Vector3 angular, bool thrown)
        {
            IsHeld = false;
            transform.SetParent(B.Root, true);
            transform.position = pos;
            B.SetLayerRecursive(gameObject, 0);
            foreach (var c in cols) c.enabled = true;
            rb.isKinematic = false;
            rb.interpolation = RigidbodyInterpolation.Interpolate;
            rb.linearVelocity = velocity;
            rb.angularVelocity = angular;
            if (thrown) LastThrownTime = Time.time;
            hitZombieThisThrow = false;
        }

        void FixedUpdate()
        {
            // forgiving hit test while in flight: a near-miss on a zombie still staggers it
            if (IsHeld || rb.isKinematic || hitZombieThisThrow || !WasThrown) return;
            Vector3 v = rb.linearVelocity;
            if (v.sqrMagnitude < 9f) return;
            int n = Physics.OverlapSphereNonAlloc(rb.position, ZombieHitAssist, overlap, ~(1 << PlayerInteractor.IgnoreRaycastLayer), QueryTriggerInteraction.Ignore);
            for (int i = 0; i < n; i++)
            {
                var z = overlap[i].GetComponentInParent<ZombieAI>();
                if (z == null) continue;
                HitZombie(z, v);
                rb.linearVelocity = -v * 0.25f + Vector3.up * 1.5f; // bounce off
                return;
            }
        }

        void HitZombie(ZombieAI z, Vector3 dir)
        {
            hitZombieThisThrow = true;
            z.Stagger(dir.normalized);
            AudioManager.At(Kind == ThrowKind.Block ? Sfx.ImpactWood : Sfx.ImpactCeramic, transform.position, 1f, Random.Range(0.75f, 0.9f), 20f);
        }

        void OnCollisionEnter(Collision c)
        {
            float speed = c.relativeVelocity.magnitude;
            if (speed > 1.2f && Time.time - lastImpactSound > 0.08f)
            {
                lastImpactSound = Time.time;
                var sfx = Kind == ThrowKind.Cup || Kind == ThrowKind.Paperweight ? Sfx.ImpactCeramic : Sfx.ImpactWood;
                AudioManager.At(sfx, transform.position, Mathf.Clamp01(speed / 10f), Random.Range(0.85f, 1.15f), 20f);
            }
            if (speed > 3f && !hitZombieThisThrow)
            {
                var z = c.collider.GetComponentInParent<ZombieAI>();
                if (z != null) HitZombie(z, c.relativeVelocity * -1f);
            }
        }

        void Update()
        {
            if (!IsHeld && transform.position.y < -25f) Respawn();
        }

        public void Respawn()
        {
            var gm = GameManager.I;
            if (gm != null && gm.Interactor != null) gm.Interactor.ForgetHeld(this);
            IsHeld = false;
            if (Drawer.Main != null) Drawer.Main.Store(this);
        }

        // ------------------------------------------------------------------ factory

        static Dictionary<string, Material> mats;

        static Material M(string key, Color c, float smooth)
        {
            if (mats == null) mats = new Dictionary<string, Material>();
            if (!mats.TryGetValue(key, out var m)) { m = Mats.Lit(c, smooth); mats[key] = m; }
            return m;
        }

        public static Throwable Create(ThrowKind kind, Vector3 pos, Transform parent = null)
        {
            var go = new GameObject(kind.ToString());
            go.transform.SetParent(parent != null ? parent : B.Root, false);
            go.transform.position = pos;
            var t = go.transform;
            string name;
            float mass;
            switch (kind)
            {
                case ThrowKind.Cup:
                {
                    var white = M("cup", new Color(0.93f, 0.91f, 0.86f), 0.8f);
                    var coffee = M("coffee", new Color(0.18f, 0.1f, 0.05f), 0.9f);
                    B.Prim(PrimitiveType.Cylinder, t, "Body", new Vector3(0, 0.05f, 0), new Vector3(0.085f, 0.05f, 0.085f), white);
                    B.Prim(PrimitiveType.Cylinder, t, "Coffee", new Vector3(0, 0.097f, 0), new Vector3(0.07f, 0.002f, 0.07f), coffee);
                    B.LBox(t, "Handle", new Vector3(0.055f, 0.055f, 0), new Vector3(0.02f, 0.05f, 0.012f), white);
                    var col = go.AddComponent<CapsuleCollider>();
                    col.center = new Vector3(0, 0.05f, 0); col.radius = 0.05f; col.height = 0.12f;
                    name = "coffee cup"; mass = 0.3f;
                    break;
                }
                case ThrowKind.Block:
                {
                    var wood = M("block", new Color(0.72f, 0.5f, 0.28f), 0.3f);
                    B.LBox(t, "Body", Vector3.zero, new Vector3(0.11f, 0.11f, 0.11f), wood);
                    go.AddComponent<BoxCollider>().size = new Vector3(0.11f, 0.11f, 0.11f);
                    name = "wooden block"; mass = 0.4f;
                    break;
                }
                default:
                {
                    var glass = M("paperweight", new Color(0.35f, 0.55f, 0.75f), 0.95f);
                    var bse = M("pwbase", new Color(0.2f, 0.2f, 0.22f), 0.6f);
                    B.Prim(PrimitiveType.Sphere, t, "Dome", new Vector3(0, 0.02f, 0), new Vector3(0.09f, 0.07f, 0.09f), glass);
                    B.Prim(PrimitiveType.Cylinder, t, "Base", new Vector3(0, -0.012f, 0), new Vector3(0.09f, 0.008f, 0.09f), bse);
                    var col = go.AddComponent<SphereCollider>();
                    col.radius = 0.048f;
                    name = "glass paperweight"; mass = 0.5f;
                    break;
                }
            }
            var rb = go.AddComponent<Rigidbody>();
            rb.mass = mass;
            rb.linearDamping = 0.05f;
            rb.angularDamping = 0.3f;
            rb.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
            rb.interpolation = RigidbodyInterpolation.Interpolate;
            var th = go.AddComponent<Throwable>();
            th.Kind = kind;
            th.DisplayName = name;
            return th;
        }
    }
}
