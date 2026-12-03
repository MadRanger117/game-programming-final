using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

namespace ZombieEscape
{
    public class SpawnPoint
    {
        public Vector3 Position;
        public float Yaw;
        public string Name;
        public bool RequiresFlag;
        public Flag Required;
        public bool Available => !RequiresFlag || Progression.Has(Required);
    }

    /// <summary>
    /// The zombie "countdown". Stages advance with puzzle progress; within a stage the allowed number of
    /// zombies and their speed keep creeping up with time, so taking longer is what makes it dangerous.
    /// Stage 0: none (early - the café still feels normal). 1: first warning (cover knocked).
    /// 2: pressure (hallway power restored). 3: hunt (secret shelf opened - the staff turn).
    /// 4: final (bunker power restored). When the memory puzzle is solved, everything stops: silence.
    /// </summary>
    public class WaveDirector : MonoBehaviour
    {
        [Serializable]
        public struct StageDef
        {
            public int StartCap;          // zombies allowed when the stage begins
            public int MaxCap;            // hard cap for the stage
            public float EscalateEvery;   // seconds per +1 cap
            public float SpawnInterval;   // min seconds between spawns (recovery window)
            public float FirstDelay;      // grace after the warning cue
            public float HuntSpeed, ChaseSpeed;
            public string Warning;
        }

        public static WaveDirector I { get; private set; }

        public StageDef[] Stages =
        {
            new StageDef { StartCap = 0, MaxCap = 0, EscalateEvery = 999, SpawnInterval = 999, FirstDelay = 0, HuntSpeed = 1.2f, ChaseSpeed = 2.4f, Warning = "" },
            new StageDef { StartCap = 1, MaxCap = 2, EscalateEvery = 80, SpawnInterval = 22, FirstDelay = 7, HuntSpeed = 1.3f, ChaseSpeed = 2.55f, Warning = "A low groan echoes from somewhere close." },
            new StageDef { StartCap = 2, MaxCap = 4, EscalateEvery = 60, SpawnInterval = 18, FirstDelay = 9, HuntSpeed = 1.45f, ChaseSpeed = 2.75f, Warning = "The lights hum. Something answers from the dark." },
            new StageDef { StartCap = 4, MaxCap = 6, EscalateEvery = 45, SpawnInterval = 13, FirstDelay = 8, HuntSpeed = 1.65f, ChaseSpeed = 3.0f, Warning = "Behind you, the café has gone silent." },
            new StageDef { StartCap = 5, MaxCap = 8, EscalateEvery = 25, SpawnInterval = 7, FirstDelay = 4, HuntSpeed = 1.95f, ChaseSpeed = 3.4f, Warning = "Footsteps above you. Many of them." },
        };

        public List<SpawnPoint> Points = new List<SpawnPoint>();
        public int Stage { get; private set; }
        public float StageTime { get; private set; }
        public int TotalSpawned { get; private set; }
        public event Action<int> StageChanged;
        /// <summary>True once the memory puzzle is solved: no more spawns, zombies freeze.</summary>
        public bool Silenced { get; private set; }

        float nextSpawn;
        int spawnCuesShown;
        /// <summary>If the player dawdles in the opening, the first wave arrives anyway.</summary>
        public float OpeningFallback = 360f;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() { I = null; }

        void Awake() { I = this; }
        void OnDestroy() { if (I == this) I = null; }

        void Start()
        {
            Progression.I.FlagSet += OnFlag;
        }

        void OnFlag(Flag f)
        {
            switch (f)
            {
                case Flag.CoverKnocked: SetStage(1); break;
                case Flag.HallPowerRestored: SetStage(2); break;
                case Flag.ShelfOpened: SetStage(3); break;
                case Flag.PowerRestored: SetStage(4); break;
                case Flag.MemorySolved: Silence(); break;
            }
        }

        StageDef Def => Stages[Mathf.Clamp(Stage, 0, Stages.Length - 1)];

        /// <summary>Speed creeps up the longer a stage lasts (+0.1 m/s per 45 s, max +0.45).</summary>
        float TimeBonus => Mathf.Min(0.45f, StageTime / 45f * 0.1f);
        public float HuntSpeed => Def.HuntSpeed + TimeBonus;
        public float ChaseSpeed => Def.ChaseSpeed + TimeBonus;

        public int CurrentCap
        {
            get
            {
                var d = Def;
                if (Stage == 0) return 0;
                return Mathf.Min(d.MaxCap, d.StartCap + Mathf.FloorToInt(StageTime / d.EscalateEvery));
            }
        }

        public void SetStage(int s)
        {
            if (s <= Stage) return;
            Stage = s;
            StageTime = 0;
            var d = Def;
            nextSpawn = Time.time + d.FirstDelay;
            if (!string.IsNullOrEmpty(d.Warning))
            {
                AudioManager.Play2D(Sfx.WaveWarning, 0.85f);
                UIManager.I?.WaveWarning(d.Warning);
            }
            if (s == 3) RevealNpcs();
            StageChanged?.Invoke(s);
        }

        /// <summary>The end of the nightmare: no more spawns, every zombie stops where it stands.</summary>
        public void Silence()
        {
            Silenced = true;
            ZombieAI.Silenced = true;
        }

        void RevealNpcs()
        {
            foreach (var npc in FindObjectsByType<CafeNPC>()) npc.Reveal();
            Progression.Set(Flag.NpcsRevealed);
        }

        void Update()
        {
            var gm = GameManager.I;
            if (gm == null || gm.State != GameState.Playing || Silenced) return;

            if (Stage == 0)
            {
                if (gm.ElapsedTime > OpeningFallback) SetStage(1);
                return;
            }
            StageTime += Time.deltaTime;
            if (Time.time < nextSpawn) return;
            if (ZombieAI.All.Count >= CurrentCap) { nextSpawn = Time.time + 1f; return; }
            nextSpawn = Time.time + (TrySpawn() ? Def.SpawnInterval : 2f);
        }

        public bool TrySpawn()
        {
            var gm = GameManager.I;
            Vector3 pp = gm.Player.transform.position;
            Vector3 camPos = gm.Player.Cam.transform.position;
            var candidates = new List<(SpawnPoint p, float score)>();
            foreach (var sp in Points)
            {
                if (!sp.Available) continue;
                float d = Vector3.Distance(sp.Position, pp);
                if (d < 8f) continue; // never spawn on top of the player
                if (!NavMesh.SamplePosition(sp.Position, out _, 1.5f, NavMesh.AllAreas)) continue;
                bool visible = !Physics.Linecast(camPos, sp.Position + Vector3.up * 1.2f, ~(1 << PlayerInteractor.IgnoreRaycastLayer), QueryTriggerInteraction.Ignore);
                // prefer reasonably close, unseen spawn points so pressure is felt but readable
                float score = (visible ? 0.3f : 1f) * (1f / (1f + Mathf.Abs(d - 16f) * 0.1f)) * UnityEngine.Random.Range(0.6f, 1.4f);
                candidates.Add((sp, score));
            }
            if (candidates.Count == 0) return false;
            candidates.Sort((a, b) => b.score.CompareTo(a.score));
            var pick = candidates[0].p;
            NavMesh.SamplePosition(pick.Position, out var hit, 1.5f, NavMesh.AllAreas);
            ZombieAI.Spawn(hit.position, pick.Yaw, 777 + TotalSpawned * 31);
            TotalSpawned++;
            AudioManager.At(Sfx.Growl2, hit.position + Vector3.up * 1.5f, 1f, 0.85f, 45f);
            if (spawnCuesShown < 3)
            {
                spawnCuesShown++;
                UIManager.I?.Toast("You hear something drag itself out of the dark. " + pick.Name + ".", 3.5f);
            }
            return true;
        }
    }
}
