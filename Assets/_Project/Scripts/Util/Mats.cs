using UnityEngine;

namespace ZombieEscape
{
    /// <summary>
    /// Material factory for URP Lit. Template materials live in Resources/ so the Lit shader
    /// (and its emission variant) are always included in player builds.
    /// </summary>
    public static class Mats
    {
        static Material litBase, emisBase, glassBase;

        static readonly int BaseColor = Shader.PropertyToID("_BaseColor");
        static readonly int BaseMap = Shader.PropertyToID("_BaseMap");
        static readonly int Smoothness = Shader.PropertyToID("_Smoothness");
        static readonly int Metallic = Shader.PropertyToID("_Metallic");
        static readonly int EmissionColor = Shader.PropertyToID("_EmissionColor");
        static readonly int EmissionMap = Shader.PropertyToID("_EmissionMap");

        public static void Init()
        {
            litBase = Resources.Load<Material>("ZE_Lit");
            if (litBase == null)
            {
                var sh = Shader.Find("Universal Render Pipeline/Lit");
                litBase = new Material(sh);
            }
            emisBase = Resources.Load<Material>("ZE_LitEmissive");
            if (emisBase == null)
            {
                emisBase = new Material(litBase);
                emisBase.EnableKeyword("_EMISSION");
            }
            glassBase = Resources.Load<Material>("ZE_Glass");
            if (glassBase == null)
            {
                glassBase = new Material(litBase);
                MakeTransparent(glassBase);
            }
        }

        /// <summary>Configures a URP Lit material for alpha-blended transparency (also used by the editor setup).</summary>
        public static void MakeTransparent(Material m)
        {
            m.SetFloat("_Surface", 1f);
            m.SetFloat("_Blend", 0f);
            m.SetFloat("_SrcBlend", (float)UnityEngine.Rendering.BlendMode.SrcAlpha);
            m.SetFloat("_DstBlend", (float)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
            m.SetFloat("_SrcBlendAlpha", (float)UnityEngine.Rendering.BlendMode.One);
            m.SetFloat("_DstBlendAlpha", (float)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
            m.SetFloat("_ZWrite", 0f);
            m.SetFloat("_AlphaClip", 0f);
            m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            m.DisableKeyword("_ALPHATEST_ON");
            m.SetOverrideTag("RenderType", "Transparent");
            m.renderQueue = (int)UnityEngine.Rendering.RenderQueue.Transparent;
            m.SetShaderPassEnabled("ShadowCaster", false);
            m.SetShaderPassEnabled("DepthOnly", false);
        }

        /// <summary>Clear, reflective glass. Alpha controls how see-through it is.</summary>
        public static Material Glass(Color tint, float alpha = 0.18f, float smooth = 0.96f)
        {
            if (glassBase == null) Init();
            var m = new Material(glassBase);
            tint.a = alpha;
            m.SetColor(BaseColor, tint);
            m.SetFloat(Smoothness, smooth);
            m.SetFloat(Metallic, 0f);
            return m;
        }

        public static Material Lit(Color c, float smooth = 0.25f, float metal = 0f, Texture tex = null)
        {
            if (litBase == null) Init();
            var m = new Material(litBase);
            m.SetColor(BaseColor, c);
            m.SetFloat(Smoothness, smooth);
            m.SetFloat(Metallic, metal);
            if (tex != null) m.SetTexture(BaseMap, tex);
            return m;
        }

        public static Material Emissive(Color baseColor, Color emission, Texture tex = null)
        {
            if (emisBase == null) Init();
            var m = new Material(emisBase);
            m.SetColor(BaseColor, baseColor);
            m.SetFloat(Smoothness, 0.5f);
            m.SetFloat(Metallic, 0f);
            if (tex != null)
            {
                m.SetTexture(BaseMap, tex);
                m.SetTexture(EmissionMap, tex);
            }
            SetEmission(m, emission);
            return m;
        }

        public static void SetEmission(Material m, Color emission)
        {
            m.EnableKeyword("_EMISSION");
            m.SetColor(EmissionColor, emission);
            m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
        }

        public static void SetColor(Material m, Color c) => m.SetColor(BaseColor, c);
        public static Color GetColor(Material m) => m.GetColor(BaseColor);
    }
}
