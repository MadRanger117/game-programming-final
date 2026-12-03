using UnityEngine;

namespace ZombieEscape
{
    /// <summary>
    /// Scripted light instability. Chance is driven globally by the AtmosphereDirector.
    /// Never drops below MinFactor, so clues stay readable.
    /// </summary>
    public class FlickerLight : MonoBehaviour
    {
        public static float GlobalChance;  // flickers per second per light
        public static float GlobalDim = 1f;

        public float BaseIntensity;
        public Color BaseColor;
        public float MinFactor = 0.3f;
        public float ExtraChance;           // per-light bias (e.g. the faulty hallway light)
        public Renderer Bulb;               // optional emissive bulb that follows the light
        public Color BulbEmission;
        public bool PoweredOff;             // bunker main lights before the puzzle

        Light l;
        float flickerT, factor = 1f, target = 1f, nextChange;
        Material bulbMat;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() { GlobalChance = 0; GlobalDim = 1f; }

        void Awake()
        {
            l = GetComponent<Light>();
            BaseIntensity = l.intensity;
            BaseColor = l.color;
            if (Bulb != null) bulbMat = Bulb.material;
        }

        /// <summary>Forces a flicker burst now (scripted events).</summary>
        public void Kick(float duration) { flickerT = Mathf.Max(flickerT, duration); }

        public void SetBulb(Renderer r, Color emission)
        {
            Bulb = r;
            BulbEmission = emission;
            bulbMat = r != null ? r.material : null;
        }

        void Update()
        {
            float dt = Time.deltaTime;
            if (PoweredOff)
            {
                l.enabled = false;
                if (bulbMat != null) Mats.SetEmission(bulbMat, Color.black);
                return;
            }
            l.enabled = true;

            if (flickerT > 0)
            {
                flickerT -= dt;
                if (Time.time >= nextChange)
                {
                    nextChange = Time.time + Random.Range(0.03f, 0.12f);
                    target = Random.value < 0.5f ? Random.Range(MinFactor, 0.6f) : Random.Range(0.85f, 1.1f);
                }
                factor = target;
            }
            else
            {
                factor = Mathf.MoveTowards(factor, 1f, dt * 4f);
                if (Random.value < (GlobalChance + ExtraChance) * dt)
                {
                    flickerT = Random.Range(0.15f, 0.9f);
                    if (Random.value < 0.3f) AudioManager.At(Sfx.Tick, transform.position, 0.4f, Random.Range(0.6f, 1.2f), 10f);
                }
            }
            float f = factor * GlobalDim;
            l.intensity = BaseIntensity * f;
            if (bulbMat != null) Mats.SetEmission(bulbMat, BulbEmission * f);
        }
    }
}
