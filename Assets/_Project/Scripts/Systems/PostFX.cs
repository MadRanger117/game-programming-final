using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace ZombieEscape
{
    /// <summary>Global URP volume: bloom, vignette, grain, saturation and the red damage pulse.</summary>
    public class PostFX : MonoBehaviour
    {
        public static PostFX I { get; private set; }

        Vignette vig;
        ColorAdjustments color;
        ChromaticAberration chroma;
        FilmGrain grain;
        LensDistortion lens;
        float damage, distortPulse;

        public float TargetVignette = 0.28f;
        public float TargetSaturation = 0f;
        public float TargetChroma = 0f;
        public float TargetExposure = 0f;
        public float TargetDistortion = 0f;
        public float TargetGrain = 0.18f;

        const float MinEffect = 0.002f;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() { I = null; }

        void Awake()
        {
            I = this;
            var vol = gameObject.AddComponent<Volume>();
            vol.isGlobal = true;
            vol.priority = 10;
            var p = ScriptableObject.CreateInstance<VolumeProfile>();

            var bloom = p.Add<Bloom>(true);
            bloom.intensity.Override(0.7f);
            bloom.threshold.Override(1.0f);
            bloom.scatter.Override(0.65f);

            vig = p.Add<Vignette>(true);
            vig.intensity.Override(0.28f);
            vig.smoothness.Override(0.45f);
            vig.color.Override(Color.black);

            color = p.Add<ColorAdjustments>(true);
            color.saturation.Override(0f);
            color.postExposure.Override(GameSettings.Brightness);
            color.contrast.Override(8f);

            var tone = p.Add<Tonemapping>(true);
            tone.mode.Override(TonemappingMode.Neutral);

            grain = p.Add<FilmGrain>(true);
            grain.type.Override(FilmGrainLookup.Medium2);
            grain.intensity.Override(0.18f);

            // Chromatic aberration and lens distortion are never fully zero. At zero URP strips their shader
            // keywords, so the first damage pulse or hallucination needs a new post-processing variant. In the
            // editor that variant compiles asynchronously and the whole screen flashes cyan for a frame
            // (playtest: "the screen flashed blue when the zombie first showed"). A tiny floor keeps the
            // variant in use from the first frame of the menu, so it is compiled before play starts.
            chroma = p.Add<ChromaticAberration>(true);
            chroma.intensity.Override(MinEffect);

            lens = p.Add<LensDistortion>(true);
            lens.intensity.Override(MinEffect);
            lens.scale.Override(1f);

            vol.sharedProfile = p;
        }

        void OnDestroy() { if (I == this) I = null; }

        public void DamagePulse() { damage = 1f; }

        /// <summary>A short warp of the image (hallucination beats).</summary>
        public void Distort(float amount = 0.5f) { distortPulse = Mathf.Max(distortPulse, amount); }

        void Update()
        {
            float dt = Time.unscaledDeltaTime;
            damage = Mathf.MoveTowards(damage, 0, dt * 1.2f);
            var gm = GameManager.I;
            float low = gm != null && gm.Health != null ? Mathf.Clamp01((0.45f - gm.Health.Health01) / 0.45f) : 0f;
            float red = Mathf.Max(damage, low * (0.55f + 0.15f * Mathf.Sin(Time.unscaledTime * 5f)));
            vig.intensity.value = Mathf.Lerp(vig.intensity.value, TargetVignette, dt * 2f) * (1 - red) + red * 0.5f;
            vig.color.value = Color.Lerp(Color.black, new Color(0.55f, 0f, 0f), red);
            color.saturation.value = Mathf.Lerp(color.saturation.value, TargetSaturation - red * 20f, dt * 2f);
            color.postExposure.value = Mathf.Lerp(color.postExposure.value, TargetExposure + GameSettings.Brightness, dt * 2f);
            distortPulse = Mathf.MoveTowards(distortPulse, 0, dt * 0.6f);
            chroma.intensity.value = Mathf.Max(MinEffect, Mathf.Lerp(chroma.intensity.value, TargetChroma + damage * 0.6f + distortPulse * 0.8f, dt * 4f));
            float wob = distortPulse * Mathf.Sin(Time.unscaledTime * 7f);
            float li = Mathf.Lerp(lens.intensity.value, TargetDistortion + wob * 0.6f, dt * 6f);
            lens.intensity.value = Mathf.Abs(li) < MinEffect ? MinEffect : li;
            grain.intensity.value = Mathf.Lerp(grain.intensity.value, TargetGrain, dt * 2f);
        }
    }
}
