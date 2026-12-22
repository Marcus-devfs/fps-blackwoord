using System.Collections.Generic;
using UnityEngine;

namespace TheLastCounty
{
    /// <summary>
    /// Material factory. Clones template materials that the editor setup script stores in
    /// Resources/Generated (this guarantees the URP shader variants are included in builds).
    /// Falls back to Shader.Find when templates are missing.
    /// </summary>
    public static class Mats
    {
        static Material tPbr, tPbrCut, tWater, tLit, tLitNormal, tEmissive, tCutout, tTransparent, tUnlit, tPartAdd, tPartAlpha, tSkybox, tTerrain;
        static bool loaded;
        static readonly Dictionary<string, Material> named = new Dictionary<string, Material>();

        public static void Reset() { named.Clear(); worldTex.Clear(); loaded = false; }

        static void Load()
        {
            if (loaded) return;
            loaded = true;
            tLit = Resources.Load<Material>("Generated/Mat_Lit");
            tLitNormal = Resources.Load<Material>("Generated/Mat_LitNormal");
            tEmissive = Resources.Load<Material>("Generated/Mat_LitEmissive");
            tCutout = Resources.Load<Material>("Generated/Mat_LitCutout");
            tTransparent = Resources.Load<Material>("Generated/Mat_LitTransparent");
            tUnlit = Resources.Load<Material>("Generated/Mat_Unlit");
            tPartAdd = Resources.Load<Material>("Generated/Mat_ParticleAdd");
            tPartAlpha = Resources.Load<Material>("Generated/Mat_ParticleAlpha");
            tSkybox = Resources.Load<Material>("Generated/Mat_Skybox");
            tTerrain = Resources.Load<Material>("Generated/Mat_Terrain");
            tPbr = Resources.Load<Material>("Generated/Mat_PBR");
            tPbrCut = Resources.Load<Material>("Generated/Mat_PBRCutout");
            tWater = Resources.Load<Material>("Generated/Mat_Water");

            Shader lit = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
            if (tLit == null) tLit = new Material(lit);
            if (tLitNormal == null) { tLitNormal = new Material(tLit); tLitNormal.EnableKeyword("_NORMALMAP"); }
            if (tEmissive == null) { tEmissive = new Material(tLit); tEmissive.EnableKeyword("_EMISSION"); }
            if (tCutout == null) { tCutout = new Material(tLit); tCutout.EnableKeyword("_ALPHATEST_ON"); tCutout.SetFloat("_AlphaClip", 1f); tCutout.SetFloat("_Cull", 0f); }
            if (tTransparent == null) { tTransparent = new Material(tLit); }
            Shader unlit = Shader.Find("Universal Render Pipeline/Unlit") ?? Shader.Find("Unlit/Color");
            if (tUnlit == null) tUnlit = new Material(unlit);
            Shader part = Shader.Find("Universal Render Pipeline/Particles/Unlit") ?? Shader.Find("Particles/Standard Unlit");
            if (tPartAdd == null) tPartAdd = new Material(part);
            if (tPartAlpha == null) tPartAlpha = new Material(part);
            if (tSkybox == null) tSkybox = new Material(Shader.Find("Skybox/Procedural"));
        }

        static void SetTex(Material m, Texture tex, float tile)
        {
            if (tex == null) return;
            if (m.HasProperty("_BaseMap")) { m.SetTexture("_BaseMap", tex); m.SetTextureScale("_BaseMap", new Vector2(tile, tile)); }
            if (m.HasProperty("_MainTex")) { m.SetTexture("_MainTex", tex); m.SetTextureScale("_MainTex", new Vector2(tile, tile)); }
        }

        static void SetColor(Material m, Color c)
        {
            if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", c);
            if (m.HasProperty("_Color")) m.SetColor("_Color", c);
        }

        /// <param name="tile">texture repeats per meter (UVs are in meters)</param>
        public static Material Lit(Color c, Texture2D tex = null, float tile = 1f, float smooth = 0.15f, float metal = 0f, Texture2D normal = null, float normalScale = 1f)
        {
            Load();
            var m = new Material(normal != null ? tLitNormal : tLit);
            SetColor(m, c);
            SetTex(m, tex, tile);
            if (normal != null && m.HasProperty("_BumpMap"))
            {
                m.SetTexture("_BumpMap", normal);
                m.SetTextureScale("_BumpMap", new Vector2(tile, tile));
                m.SetFloat("_BumpScale", normalScale);
                m.EnableKeyword("_NORMALMAP");
            }
            if (m.HasProperty("_Smoothness")) m.SetFloat("_Smoothness", smooth);
            if (m.HasProperty("_Glossiness")) m.SetFloat("_Glossiness", smooth);
            if (m.HasProperty("_Metallic")) m.SetFloat("_Metallic", metal);
            m.enableInstancing = true;
            return m;
        }

        // ------------------------------------------------------------------ world texture set (Etapa 2)

        static readonly Dictionary<string, Texture2D> worldTex = new Dictionary<string, Texture2D>();
        static Texture2D flatMask;

        /// <summary>Texture of the world set (Resources/World/Tex), e.g. WorldTex("brick", 'd'). Null when missing.</summary>
        public static Texture2D WorldTex(string key, char map)
        {
            string id = "World/Tex/w_" + key + "_" + map;
            if (!worldTex.TryGetValue(id, out var t)) { t = Resources.Load<Texture2D>(id); worldTex[id] = t; }
            return t;
        }

        /// <summary>
        /// PBR material from the world set: base colour x tint, normal and mask (R metal, G occlusion, A smoothness).
        /// tile = repeats per metre; smooth scales the mask's smoothness. Returns null when the texture is missing,
        /// so callers can keep the old procedural material.
        /// </summary>
        public static Material Pbr(string key, Color tint, float tile, float smooth = 1f, float bump = 1f)
        {
            Load();
            var d = WorldTex(key, 'd');
            if (d == null) return null;
            var m = new Material(tPbr != null ? tPbr : tLitNormal);
            SetColor(m, tint);
            SetTex(m, d, tile);
            if (m.HasProperty("_BumpMap"))
            {
                var n = WorldTex(key, 'n');
                m.SetTexture("_BumpMap", n != null ? n : Texture2D.normalTexture);
                m.SetFloat("_BumpScale", bump);
                m.EnableKeyword("_NORMALMAP");
            }
            if (tPbr != null)
            {
                var k = WorldTex(key, 'm');
                if (k == null)
                {
                    if (flatMask == null)
                    {
                        flatMask = new Texture2D(2, 2, TextureFormat.RGBA32, false, true) { name = "flat_mask" };
                        var px = new Color(0f, 1f, 0f, 0.25f); flatMask.SetPixels(new[] { px, px, px, px }); flatMask.Apply(false, true);
                    }
                    k = flatMask;
                }
                m.SetTexture("_MetallicGlossMap", k); m.SetTexture("_OcclusionMap", k);
                m.SetFloat("_OcclusionStrength", 1f); m.SetFloat("_Metallic", 0f); m.SetFloat("_Smoothness", smooth);
                m.EnableKeyword("_METALLICSPECGLOSSMAP"); m.EnableKeyword("_OCCLUSIONMAP");
            }
            else if (m.HasProperty("_Smoothness")) m.SetFloat("_Smoothness", 0.15f * smooth);
            m.enableInstancing = true;
            return m;
        }

        /// <summary>Alpha-tested foliage / decal with the PBR keyword set (smoothness kept low, two-sided).</summary>
        public static Material PbrCutout(Texture2D tex, Color tint, float cutoff = 0.4f)
        {
            var m = Cutout(tex, tint, cutoff, 0.12f);
            return m;
        }

        /// <summary>Transparent surface with a scrolling ripple normal map (lake, river, creeks, ponds).</summary>
        public static Material WaterSurface(Color c, float smooth)
        {
            Load();
            var n = WorldTex("water", 'n');
            if (tWater == null || n == null) return Transparent(c, smooth);
            var m = new Material(tWater);
            SetColor(m, c);
            m.SetTexture("_BumpMap", n); m.SetTextureScale("_BaseMap", new Vector2(0.06f, 0.06f)); m.SetFloat("_BumpScale", 0.13f);   // calm pond: stronger ripples turned the whole sheet into white foam
            m.EnableKeyword("_NORMALMAP");
            m.SetFloat("_Smoothness", smooth); m.SetFloat("_Metallic", 0f);
            return m;
        }

        public static Material Emissive(Color baseC, Color emission, Texture2D tex = null, float tile = 1f)
        {
            Load();
            var m = new Material(tEmissive);
            SetColor(m, baseC);
            SetTex(m, tex, tile);
            m.EnableKeyword("_EMISSION");
            if (m.HasProperty("_EmissionColor")) m.SetColor("_EmissionColor", emission);
            if (m.HasProperty("_Smoothness")) m.SetFloat("_Smoothness", 0.4f);
            m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
            return m;
        }

        public static Material Cutout(Texture2D tex, Color c, float cutoff = 0.5f, float smooth = 0.1f)
        {
            Load();
            var m = new Material(tCutout);
            SetColor(m, c);
            SetTex(m, tex, 1f);
            if (m.HasProperty("_Cutoff")) m.SetFloat("_Cutoff", cutoff);
            if (m.HasProperty("_Smoothness")) m.SetFloat("_Smoothness", smooth);
            m.enableInstancing = true;
            return m;
        }

        public static Material Transparent(Color c, float smooth = 0.9f)
        {
            Load();
            var m = new Material(tTransparent);
            SetColor(m, c);
            if (m.HasProperty("_Smoothness")) m.SetFloat("_Smoothness", smooth);
            return m;
        }

        public static Material Unlit(Color c, Texture2D tex = null)
        {
            Load();
            var m = new Material(tUnlit);
            SetColor(m, c);
            SetTex(m, tex, 1f);
            return m;
        }

        public static Material ParticleAdditive(Texture2D tex, Color c)
        {
            Load();
            var m = new Material(tPartAdd);
            SetColor(m, c);
            SetTex(m, tex, 1f);
            return m;
        }

        static Shader glow;
        /// <summary>Additive, fogless (Resources/Shaders/TLC_Glow): beams and halos; sky = stars and moon behind everything.</summary>
        public static Material Glow(Texture2D tex, Color c, bool sky = false)
        {
            if (glow == null) glow = Resources.Load<Shader>("Shaders/TLC_Glow");
            if (glow == null || !glow.isSupported) return ParticleAdditive(tex, c);
            var m = new Material(glow) { mainTexture = tex }; m.SetColor("_BaseColor", c); m.SetFloat("_Sky", sky ? 1f : 0f);
            return m;
        }

        public static Material ParticleAlpha(Texture2D tex, Color c)
        {
            Load();
            var m = new Material(tPartAlpha);
            SetColor(m, c);
            SetTex(m, tex, 1f);
            return m;
        }

        public static Material Skybox() { Load(); return new Material(tSkybox); }
        public static Material TerrainTemplate() { Load(); return tTerrain != null ? new Material(tTerrain) : null; }

        public static void SetEmission(Material m, Color e)
        {
            if (m != null && m.HasProperty("_EmissionColor")) m.SetColor("_EmissionColor", e);
        }

        public static Material Named(string key) => named.TryGetValue(key, out var m) ? m : null;
        public static Material Register(string key, Material m) { m.name = key; named[key] = m; return m; }
    }
}
