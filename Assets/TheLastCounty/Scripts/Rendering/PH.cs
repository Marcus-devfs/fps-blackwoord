using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEngine.Rendering;

namespace TheLastCounty
{
    /// <summary>
    /// Runtime loader for the real 3D models shipped in Resources/PH (Poly Haven, CC0).
    /// Meshes are stored in a compact binary format (.bytes, already in Unity's left-handed
    /// space, metres, pivot at bottom-centre) and materials are rebuilt as URP Lit PBR
    /// (base colour + normal + mask map R=metal G=occlusion A=smoothness).
    /// Every caller keeps a procedural fallback, so a missing asset never breaks the world.
    /// </summary>
    public static class PH
    {
        [Serializable] class Manifest { public AssetDef[] assets; }
        [Serializable] class AssetDef { public string name; public string source; public string[] authors; public PartDef[] parts; public MatDef[] mats; }
        [Serializable] class PartDef { public string name; public float[] min; public float[] max; public int tris; }
        [Serializable] class MatDef { public string key; public float[] color; public float metal; public float rough; public bool blend; public bool cutout; public float cutoff; public string d; public string n; public string m; }

        class Loaded { public AssetDef def; public Dictionary<string, Mesh> meshes = new Dictionary<string, Mesh>(); public Material[] matList; }

        static Dictionary<string, AssetDef> defs;
        static readonly Dictionary<string, Loaded> cache = new Dictionary<string, Loaded>();
        static Material tpl, tplCut;
        public static bool Disabled;
        public static int Spawned;

        static void Init()
        {
            if (defs != null) return;
            defs = new Dictionary<string, AssetDef>();
            try
            {
                var ta = Resources.Load<TextAsset>("PH/ph_manifest");
                if (ta == null) { Debug.LogWarning("[PH] manifest ausente — usando geometria procedural"); return; }
                var man = JsonUtility.FromJson<Manifest>(ta.text);
                foreach (var a in man.assets) defs[a.name] = a;
                tpl = Resources.Load<Material>("Generated/Mat_PBR");
                tplCut = Resources.Load<Material>("Generated/Mat_PBRCutout");
                Debug.Log("[PH] " + defs.Count + " modelos disponíveis (template PBR " + (tpl != null ? "ok" : "ausente") + ")");
            }
            catch (Exception e) { Debug.LogError("[PH] manifest inválido: " + e.Message); defs.Clear(); }
        }

        public static bool Has(string name) { if (Disabled) return false; Init(); return defs.ContainsKey(name); }

        public static Bounds PartBounds(string name, string part = null)
        {
            Init();
            if (!defs.TryGetValue(name, out var a)) return new Bounds();
            var p = FindPart(a, part);
            var mn = new Vector3(p.min[0], p.min[1], p.min[2]); var mx = new Vector3(p.max[0], p.max[1], p.max[2]);
            return new Bounds((mn + mx) * 0.5f, mx - mn);
        }

        public static int PartCount(string name) { Init(); return defs.TryGetValue(name, out var a) ? a.parts.Length : 0; }
        public static string PartName(string name, int i) { Init(); return defs.TryGetValue(name, out var a) && a.parts.Length > 0 ? a.parts[Mathf.Abs(i) % a.parts.Length].name : null; }

        static PartDef FindPart(AssetDef a, string part)
        {
            if (part != null) foreach (var p in a.parts) if (p.name == part) return p;
            return a.parts[0];
        }

        static Loaded Get(string name)
        {
            if (cache.TryGetValue(name, out var l)) return l;
            Init();
            if (!defs.TryGetValue(name, out var def)) return null;
            l = new Loaded { def = def };
            try
            {
                var ta = Resources.Load<TextAsset>("PH/Meshes/" + name);
                if (ta == null) throw new Exception("malha ausente");
                Parse(ta.bytes, l);
                Resources.UnloadAsset(ta);
                l.matList = new Material[def.mats.Length];
                for (int i = 0; i < def.mats.Length; i++) l.matList[i] = MakeMat(def.mats[i]);
            }
            catch (Exception e) { Debug.LogError("[PH] falha ao carregar '" + name + "': " + e.Message); l = null; }
            cache[name] = l;
            return l;
        }

        /// <summary>Meshes of a TLCM container outside the PH set (e.g. World/Trees/oak_a), by part name. Null when missing.</summary>
        public static Dictionary<string, Mesh> ReadContainer(string resource)
        {
            var ta = Resources.Load<TextAsset>(resource); if (ta == null) return null;
            var l = new Loaded { def = new AssetDef { name = ta.name } };
            try { Parse(ta.bytes, l); } catch (Exception e) { Debug.LogError("[PH] " + resource + ": " + e.Message); return null; }
            finally { Resources.UnloadAsset(ta); }
            return l.meshes;
        }

        static void Parse(byte[] bytes, Loaded l)
        {
            using (var br = new BinaryReader(new MemoryStream(bytes)))
            {
                if (new string(br.ReadChars(4)) != "TLCM") throw new Exception("formato inválido");
                br.ReadInt32();
                int parts = br.ReadInt32();
                for (int p = 0; p < parts; p++)
                {
                    string pname = new string(br.ReadChars(br.ReadInt32()));
                    int vc = br.ReadInt32();
                    var v = new Vector3[vc]; var n = new Vector3[vc]; var uv = new Vector2[vc];
                    for (int i = 0; i < vc; i++) v[i] = new Vector3(br.ReadSingle(), br.ReadSingle(), br.ReadSingle());
                    for (int i = 0; i < vc; i++) n[i] = new Vector3(br.ReadSingle(), br.ReadSingle(), br.ReadSingle());
                    for (int i = 0; i < vc; i++) uv[i] = new Vector2(br.ReadSingle(), br.ReadSingle());
                    int sc = br.ReadInt32();
                    var mesh = new Mesh { name = l.def.name + "_" + pname };
                    if (vc > 65000) mesh.indexFormat = IndexFormat.UInt32;
                    mesh.vertices = v; mesh.normals = n; mesh.uv = uv;
                    mesh.subMeshCount = sc;
                    var matIdx = new int[sc];
                    for (int s = 0; s < sc; s++)
                    {
                        matIdx[s] = br.ReadInt32();
                        int ic = br.ReadInt32();
                        var idx = new int[ic];
                        for (int i = 0; i < ic; i++) idx[i] = (int)br.ReadUInt32();
                        mesh.SetTriangles(idx, s, false);
                    }
                    mesh.RecalculateBounds();
                    mesh.RecalculateTangents();
                    // no UploadMeshData(true): non-readable runtime meshes rendered as garbage on Metal (seen in the CI captures)
                    l.meshes[pname] = mesh;
                    idxMap[mesh] = matIdx;
                }
            }
        }
        static readonly Dictionary<Mesh, int[]> idxMap = new Dictionary<Mesh, int[]>();

        static Texture2D Tex(string key) => string.IsNullOrEmpty(key) ? null : Resources.Load<Texture2D>("PH/Tex/" + key);

        static Material MakeMat(MatDef d)
        {
            var c = new Color(d.color[0], d.color[1], d.color[2], d.color.Length > 3 ? d.color[3] : 1f);
            if (d.blend) return Mats.Transparent(new Color(Mathf.Lerp(c.r, 0.7f, 0.5f), Mathf.Lerp(c.g, 0.75f, 0.5f), Mathf.Lerp(c.b, 0.75f, 0.5f), 0.22f), 0.95f);
            Material m;
            var baseTpl = d.cutout ? tplCut : tpl;
            if (baseTpl != null) m = new Material(baseTpl);
            else m = d.cutout ? Mats.Cutout(null, Color.white, d.cutoff) : Mats.Lit(Color.white);
            m.name = "PH_" + d.key;
            m.SetColor("_BaseColor", c);
            var bt = Tex(d.d);
            if (bt != null) m.SetTexture("_BaseMap", bt);
            var nt = Tex(d.n);
            if (m.HasProperty("_BumpMap"))
            {
                m.SetTexture("_BumpMap", nt != null ? nt : Texture2D.normalTexture);
                m.SetFloat("_BumpScale", 1f);
                m.EnableKeyword("_NORMALMAP");
            }
            var mt = Tex(d.m);
            if (mt == null)
            {
                mt = new Texture2D(2, 2, TextureFormat.RGBA32, false, true);
                var px = new Color(Mathf.Clamp01(d.metal), 1f, 0f, 1f - Mathf.Clamp01(d.rough));
                mt.SetPixels(new[] { px, px, px, px }); mt.Apply(false, true);
            }
            m.SetTexture("_MetallicGlossMap", mt);
            m.SetTexture("_OcclusionMap", mt);
            m.SetFloat("_Smoothness", 0.85f);
            m.SetFloat("_OcclusionStrength", 1f);
            m.SetFloat("_Metallic", 0f);   // ignored while the metallic map is active; keeps a stripped variant from turning everything into black chrome
            m.EnableKeyword("_METALLICSPECGLOSSMAP");
            m.EnableKeyword("_OCCLUSIONMAP");
            if (d.cutout)
            {
                m.SetFloat("_AlphaClip", 1f); m.SetFloat("_Cutoff", Mathf.Max(0.3f, d.cutoff)); m.SetFloat("_Cull", 0f);
                m.EnableKeyword("_ALPHATEST_ON");
                m.renderQueue = (int)RenderQueue.AlphaTest;
            }
            m.enableInstancing = true;
            return m;
        }

        public static Mesh GetMesh(string name, string part, out Material[] mats)
        {
            mats = null;
            if (Disabled) return null;
            var l = Get(name);
            if (l == null) return null;
            string pn = part ?? l.def.parts[0].name;
            if (!l.meshes.TryGetValue(pn, out var mesh)) return null;
            var idx = idxMap[mesh];
            mats = new Material[idx.Length];
            for (int i = 0; i < idx.Length; i++) mats[i] = l.matList[idx[i]];
            return mesh;
        }

        /// <summary>
        /// Spawns a model under <paramref name="parent"/> (local position/yaw). Returns null when unavailable.
        /// collide: adds a box collider from the bounds. cull: relative screen height under which it is culled.
        /// </summary>
        public static GameObject Spawn(string name, Transform parent, Vector3 localPos, float yRot, float scale = 1f, string part = null,
            bool collide = true, Surface surf = Surface.Wood, float cull = 0.012f, bool shadows = true)
            => SpawnScaled(name, parent, localPos, yRot, Vector3.one * scale, part, collide, surf, cull, shadows);

        /// <summary>Spawns a model stretched to an exact size (x = width, y = height, z = depth in model space).</summary>
        public static GameObject Stretch(string name, Transform parent, Vector3 localPos, float yRot, Vector3 size, string part = null, bool collide = true, Surface surf = Surface.Wood)
        {
            if (!Has(name)) return null;
            var b = PartBounds(name, part);
            var s = new Vector3(size.x > 0 ? size.x / Mathf.Max(b.size.x, 0.001f) : 1f, size.y > 0 ? size.y / Mathf.Max(b.size.y, 0.001f) : 1f, size.z > 0 ? size.z / Mathf.Max(b.size.z, 0.001f) : 1f);
            return SpawnScaled(name, parent, localPos, yRot, s, part, collide, surf);
        }

        public static GameObject SpawnScaled(string name, Transform parent, Vector3 localPos, float yRot, Vector3 scale, string part = null,
            bool collide = true, Surface surf = Surface.Wood, float cull = 0.012f, bool shadows = true)
        {
            var mesh = GetMesh(name, part, out var mats);
            if (mesh == null) return null;
            var go = new GameObject("PH_" + name + (part != null ? "_" + part : ""));
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            go.transform.localRotation = Quaternion.Euler(0, yRot, 0);
            go.transform.localScale = scale;
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var r = go.AddComponent<MeshRenderer>();
            r.sharedMaterials = mats;
            var b = mesh.bounds;
            float size = Vector3.Scale(b.size, scale).magnitude;
            r.shadowCastingMode = shadows && size > 0.35f ? ShadowCastingMode.On : ShadowCastingMode.Off;
            if (collide && size > 0.3f)
            {
                var bc = go.AddComponent<BoxCollider>();
                bc.center = b.center; bc.size = b.size;
                go.AddComponent<SurfaceTag>().surface = surf;
            }
            if (cull > 0f)
            {
                var lod = go.AddComponent<LODGroup>();
                lod.SetLODs(new[] { new LOD(cull, new Renderer[] { r }) });
                lod.RecalculateBounds();
            }
            Spawned++;
            return go;
        }

        /// <summary>Spawns a model scaled so that its footprint/height fits the given size (keeps proportions).</summary>
        public static GameObject Fit(string name, Transform parent, Vector3 localPos, float yRot, Vector3 target, string part = null, bool collide = true, Surface surf = Surface.Wood)
        {
            if (!Has(name)) return null;
            var b = PartBounds(name, part);
            float s = float.MaxValue;
            if (target.x > 0 && b.size.x > 0.001f) s = Mathf.Min(s, target.x / b.size.x);
            if (target.y > 0 && b.size.y > 0.001f) s = Mathf.Min(s, target.y / b.size.y);
            if (target.z > 0 && b.size.z > 0.001f) s = Mathf.Min(s, target.z / b.size.z);
            if (s == float.MaxValue) s = 1f;
            return Spawn(name, parent, localPos, yRot, s, part, collide, surf);
        }
    }
}
