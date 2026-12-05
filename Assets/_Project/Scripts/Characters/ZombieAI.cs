using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

namespace ZombieEscape
{
    /// <summary>
    /// NavMesh zombie: hunts the player's general position, chases on line of sight, bashes closed doors
    /// (see Door), attacks at close range. Cannot be killed - thrown objects stagger and slow it briefly.
    /// Speeds come from WaveDirector, so zombies get more dangerous the longer the player takes.
    /// </summary>
    [RequireComponent(typeof(NavMeshAgent))]
    public class ZombieAI : MonoBehaviour
    {
        public static readonly List<ZombieAI> All = new List<ZombieAI>();

        public HumanoidRig Rig;
        public float Damage = 20f;
        public float AttackRange = 1.55f;
        public float SightRange = 18f;
        public float EmergeTime = 1.2f;

        NavMeshAgent agent;
        Transform player, cam;
        PlayerHealth health;
        float staggerT, slowT, attackCd, windup, losTimer, repathT, growlT, stepAcc, emergeT;
        bool hasLos;
        Vector3 lastKnown;
        float lastSeen = -99f;
        bool windupHit;

        const float WindupTime = 0.55f;

        /// <summary>Set when the memory puzzle is solved: every zombie stops where it stands, silent.</summary>
        public static bool Silenced;
        CapsuleCollider bodyCol;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() { All.Clear(); Silenced = false; }

        public bool IsActiveHunter => isActiveAndEnabled && emergeT <= 0 && staggerT <= 0;
        public bool IsStaggered => staggerT > 0;
        public bool HasLineOfSight => hasLos;

        void OnEnable() => All.Add(this);
        void OnDisable() => All.Remove(this);

        void Awake()
        {
            agent = GetComponent<NavMeshAgent>();
            agent.radius = 0.3f;
            agent.height = 1.8f;
            agent.acceleration = 10f;
            agent.angularSpeed = 300f;
            agent.stoppingDistance = 1.1f;
            agent.autoBraking = true;
            agent.obstacleAvoidanceType = ObstacleAvoidanceType.MedQualityObstacleAvoidance;
            agent.avoidancePriority = Random.Range(30, 70);
        }

        void Start()
        {
            var gm = GameManager.I;
            player = gm.Player.transform;
            cam = gm.Player.Cam.transform;
            health = gm.Health;
            emergeT = EmergeTime;
            growlT = Random.Range(1f, 4f);
            lastKnown = player.position;
        }

        /// <summary>Spawns a new zombie at a NavMesh position.</summary>
        public static ZombieAI Spawn(Vector3 pos, float yaw, int seed)
        {
            var go = new GameObject("Zombie");
            go.transform.SetParent(B.Root, false);
            go.transform.SetPositionAndRotation(pos, Quaternion.Euler(0, yaw, 0));
            var rnd = new System.Random(seed);
            Color Rc(float r, float g, float b, float v) => new Color(r + (float)rnd.NextDouble() * v, g + (float)rnd.NextDouble() * v, b + (float)rnd.NextDouble() * v);
            var look = new HumanoidRig.Look
            {
                Skin = Rc(0.36f, 0.43f, 0.32f, 0.08f),
                Shirt = Rc(0.18f, 0.18f, 0.2f, 0.25f),
                Pants = Rc(0.12f, 0.12f, 0.14f, 0.1f),
                Hair = Rc(0.05f, 0.04f, 0.03f, 0.1f),
                Shoes = new Color(0.08f, 0.07f, 0.06f),
                LongHair = rnd.NextDouble() < 0.4,
                Height = 0.94f + (float)rnd.NextDouble() * 0.12f
            };
            var rig = HumanoidRig.Build(go.transform, look);
            rig.ZombieBlend = 1f;
            rig.SetEyes(new Color(1f, 0.05f, 0.02f) * 4f);
            var col = go.AddComponent<CapsuleCollider>();
            col.center = new Vector3(0, 0.9f, 0);
            col.height = 1.8f;
            col.radius = 0.3f;
            return Convert(go, rig, col);
        }

        /// <summary>Turns any humanoid (e.g. a revealed café NPC) into a zombie.</summary>
        public static ZombieAI Convert(GameObject go, HumanoidRig rig, CapsuleCollider col)
        {
            if (col == null) col = go.AddComponent<CapsuleCollider>();
            col.center = new Vector3(0, 0.9f, 0);
            col.height = 1.8f;
            col.radius = 0.3f;
            var rb = go.GetComponent<Rigidbody>();
            if (rb == null) rb = go.AddComponent<Rigidbody>();
            rb.isKinematic = true;
            rb.useGravity = false;
            if (NavMesh.SamplePosition(go.transform.position, out var hit, 2f, NavMesh.AllAreas))
                go.transform.position = hit.position;
            go.AddComponent<NavMeshAgent>();
            var z = go.AddComponent<ZombieAI>();
            z.Rig = rig;
            rig.ZombieBlend = 1f;
            return z;
        }

        void Update()
        {
            var gm = GameManager.I;
            if (gm == null || !gm.IsWorldActive || !agent.isOnNavMesh || Silenced)
            {
                if (agent.isOnNavMesh) agent.isStopped = true;
                Rig.MoveSpeed = 0;
                if (Silenced)
                {
                    Rig.Twitch = 0f; Rig.AttackT = 0f; Rig.HeadPitch = Mathf.Lerp(Rig.HeadPitch, 25f, Time.deltaTime);
                    // a frozen zombie must never block the way to the final door: the player walks through it
                    if (bodyCol == null) bodyCol = GetComponent<CapsuleCollider>();
                    if (bodyCol != null && !bodyCol.isTrigger) bodyCol.isTrigger = true;
                }
                return;
            }
            float dt = Time.deltaTime;
            var wd = WaveDirector.I;

            if (emergeT > 0)
            {
                emergeT -= dt;
                agent.isStopped = true;
                Rig.Twitch = 0.8f;
                return;
            }
            Rig.Twitch = 0.15f;

            Vector3 pp = player.position;
            float dist = Vector3.Distance(transform.position, pp);

            losTimer -= dt;
            if (losTimer <= 0)
            {
                losTimer = 0.2f;
                hasLos = CheckLos(dist);
                if (hasLos) { lastKnown = pp; lastSeen = Time.time; }
            }

            // growls / footsteps
            growlT -= dt;
            if (growlT <= 0)
            {
                growlT = Random.Range(3.5f, 8f);
                var g = Random.value < 0.33f ? Sfx.Growl1 : (Random.value < 0.5f ? Sfx.Growl2 : Sfx.Growl3);
                AudioManager.At(g, transform.position + Vector3.up * 1.6f, hasLos ? 0.9f : 0.6f, Random.Range(0.8f, 1.15f), 22f);
            }

            if (staggerT > 0)
            {
                staggerT -= dt;
                agent.isStopped = true;
                Rig.Stagger = Mathf.Clamp01(staggerT / 0.8f);
                Rig.MoveSpeed = 0;
                windup = 0;
                return;
            }
            Rig.Stagger = Mathf.MoveTowards(Rig.Stagger, 0, dt * 3f);

            // attack wind-up in progress
            if (windup > 0)
            {
                windup -= dt;
                agent.isStopped = true;
                FaceTowards(pp, dt);
                Rig.AttackT = 1f - windup / WindupTime;
                Rig.MoveSpeed = 0;
                if (windup <= 0)
                {
                    Rig.AttackT = 0;
                    attackCd = 1.3f;
                    float hitReach = (reachAround != null ? AttackRange + 0.5f : AttackRange) + 0.45f;
                    if (!windupHit && Vector3.Distance(transform.position, player.position) < hitReach && hasLos)
                    {
                        windupHit = true;
                        health.TakeDamage(Damage, transform.position);
                    }
                }
                return;
            }

            if (attackCd > 0) attackCd -= dt;
            // reaching around the edge of an open door gives a little extra reach
            float reach = reachAround != null ? AttackRange + 0.5f : AttackRange;
            if (dist < reach && hasLos && attackCd <= 0 && Mathf.Abs(pp.y - transform.position.y) < 1.4f)
            {
                windup = WindupTime;
                windupHit = false;
                AudioManager.At(Sfx.ZombieAttack, transform.position + Vector3.up * 1.5f, 1f, Random.Range(0.9f, 1.1f), 20f);
                if (reachAround != null) reachAround.Shove();
                return;
            }

            bool chasing = hasLos || Time.time - lastSeen < 2.5f;
            float speed = wd != null ? (chasing ? wd.ChaseSpeed : wd.HuntSpeed) : 2f;
            if (slowT > 0) { slowT -= dt; speed *= 0.45f; }
            agent.speed = speed;
            agent.isStopped = false;

            repathT -= dt;
            if (repathT <= 0)
            {
                Vector3 target;
                if (chasing) { target = pp; repathT = 0.25f; }
                else if (dist < 4f) { target = pp; repathT = 0.5f; }   // this close, they can smell you
                else if (Time.time - lastSeen < 8f) { target = lastKnown; repathT = 1f; }
                else
                {
                    // They always drift toward you, but imprecisely when they can't see you.
                    Vector2 r = Random.insideUnitCircle * 3.5f;
                    target = pp + new Vector3(r.x, 0, r.y);
                    repathT = 2.5f;
                }
                if (NavMesh.SamplePosition(target, out var hit, 4f, NavMesh.AllAreas))
                {
                    // If the player is somewhere the NavMesh doesn't reach (e.g. tucked behind an open door),
                    // walk right up to the nearest reachable point instead of stopping a metre short of it.
                    Vector3 off = hit.position - pp; off.y = 0;
                    agent.stoppingDistance = off.sqrMagnitude > 0.35f * 0.35f ? 0.1f : 1.1f;
                    agent.SetDestination(hit.position);
                }
            }

            float v = agent.velocity.magnitude;
            Rig.MoveSpeed = v;
            stepAcc += v * dt;
            if (stepAcc > 1.1f)
            {
                stepAcc = 0;
                AudioManager.At(Sfx.ZombieStep, transform.position, 0.5f, Random.Range(0.8f, 1.1f), 16f);
            }
            if (dist < 3f) FaceTowards(pp, dt);
        }

        void FaceTowards(Vector3 p, float dt)
        {
            Vector3 d = p - transform.position; d.y = 0;
            if (d.sqrMagnitude < 0.01f) return;
            transform.rotation = Quaternion.RotateTowards(transform.rotation, Quaternion.LookRotation(d), 360f * dt);
        }

        static readonly RaycastHit[] losHits = new RaycastHit[16];

        /// <summary>The open door between this zombie and the player at the last sight check, if any.</summary>
        Door reachAround;

        bool CheckLos(float dist)
        {
            reachAround = null;
            if (dist > SightRange) return false;
            Vector3 eye = transform.position + Vector3.up * 1.6f;
            Vector3 to = cam.position - eye;
            float d = to.magnitude;
            int n = Physics.RaycastNonAlloc(eye, to / d, losHits, d, ~(1 << PlayerInteractor.IgnoreRaycastLayer), QueryTriggerInteraction.Ignore);
            for (int i = 0; i < n; i++)
            {
                var col = losHits[i].collider;
                // our own collider is never hit (ray starts inside it); other zombies don't block either
                if (col.GetComponentInParent<ZombieAI>() != null) continue;
                // An open door panel doesn't hide you from a zombie standing right next to it: it can reach
                // around the edge. Without this, the pocket between an open door and the wall was a safe spot
                // (the panel carves the NavMesh shut, so zombies could neither see nor reach you there).
                var door = col.GetComponentInParent<Door>();
                if (door != null && door.IsOpen && !door.Locked && dist < AttackRange + 0.8f) { reachAround = door; continue; }
                return false;
            }
            return true;
        }

        public void Stagger(Vector3 dir)
        {
            if (emergeT > 0) return;
            staggerT = 2.2f;
            slowT = 3.5f;
            windup = 0;
            Rig.AttackT = 0;
            AudioManager.At(Sfx.Growl3, transform.position + Vector3.up * 1.6f, 1f, 1.3f, 20f);
            if (agent.isOnNavMesh) agent.Move(new Vector3(dir.x, 0, dir.z).normalized * 0.25f);
        }

        /// <summary>Zombies are not killable - this just makes it pause (used by the end screens / tests).</summary>
        public void Freeze() { staggerT = 9999f; }
    }
}
