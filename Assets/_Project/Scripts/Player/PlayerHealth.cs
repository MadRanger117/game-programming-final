using System;
using UnityEngine;

namespace ZombieEscape
{
    /// <summary>Health, damage feedback, slow regeneration and the death state.</summary>
    public class PlayerHealth : MonoBehaviour
    {
        public float Max = 100f;
        public float Current { get; private set; }
        public bool Dead { get; private set; }
        public float RegenDelay = 7f;
        public float RegenRate = 5f;

        public event Action<float> Damaged;
        public bool GodMode;
        public int HitsTaken { get; private set; }

        float lastHit = -99f;
        AudioSource heartbeat;

        void Awake()
        {
            Current = Max;
        }

        void Start()
        {
            heartbeat = AudioManager.MakeLoop(transform, Sfx.Heartbeat, 0f, 5f);
            heartbeat.spatialBlend = 0f;
        }

        public float Health01 => Current / Max;

        public void TakeDamage(float amount, Vector3 from)
        {
            var gm = GameManager.I;
            if (Dead || gm == null || !gm.IsWorldActive) return;
            HitsTaken++;
            if (GodMode) return; // automated tests only
            if (gm.State == GameState.Reading) gm.EndReading(); // being hit snaps you out of a note
            Current = Mathf.Max(0, Current - amount);
            lastHit = Time.time;
            AudioManager.Play2D(Sfx.Hurt, 0.9f, UnityEngine.Random.Range(0.9f, 1.1f));
            gm.Player.AddShake(0.8f);
            PostFX.I?.DamagePulse();
            Damaged?.Invoke(amount);
            if (Current <= 0)
            {
                Dead = true;
                AudioManager.Play2D(Sfx.Death, 1f);
                gm.GameOver();
            }
        }

        void Update()
        {
            if (Dead) { if (heartbeat) heartbeat.volume = 0; return; }
            if (Time.time - lastHit > RegenDelay && Current < Max)
                Current = Mathf.Min(Max, Current + RegenRate * Time.deltaTime);
            if (heartbeat)
            {
                float low = Mathf.Clamp01((0.5f - Health01) / 0.4f);
                heartbeat.volume = low * 0.8f;
                heartbeat.pitch = 1f + low * 0.4f;
            }
        }
    }
}
