using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEngine.Rendering;

namespace TheLastCounty
{
    /// <summary>
    /// Real human characters: MakeHuman (CC0) bodies with painted clothing, built offline into a compact
    /// skinned-mesh format (Resources/Characters/Meshes/*.bytes) and animated with retargeted CMU motion
    /// capture (Resources/Characters/Anim/*.bytes). Every character shares the same 77-bone skeleton,
    /// so every clip plays on every body.
    /// </summary>
    public static class CharacterModels
    {
        public class Def
        {
            public Mesh mesh; public Material[] mats; public string[] bones; public int[] parents; public Vector3[] heads; public float height;
            public bool[] subVisibleFirstPerson;
            /// <summary>Generated face bones (-1 when absent) and how far each upper lid rotates to close (degrees).</summary>
            public int lidL = -1, lidR = -1, browL = -1, browR = -1;
            public float lidCloseL = 30f, lidCloseR = 30f;
            /// <summary>Facial blendshape names (TLCC v2, Rocketbox): null for the MakeHuman bodies, whose faces are bone-driven.</summary>
            public string[] shapes;
            /// <summary>True when this body came from the Rocketbox cast (rb_&lt;id&gt;.bytes) instead of the original model.</summary>
            public bool rocketbox;
        }

        static readonly Dictionary<string, Def> cache = new Dictionary<string, Def>();
        static readonly Dictionary<string, Texture2D> texCache = new Dictionary<string, Texture2D>();
        static Material tpl, tplCut, tplSkin;
        public static bool Disabled;

        /// <summary>
        /// New cast (Microsoft Rocketbox, MIT): when on, an id with a converted body (Resources/Characters/Meshes/rb_&lt;id&gt;)
        /// loads that one; every other id, and any rb file that fails to load, uses the original model. Same ids, same
        /// skeleton names, same clips: routines, dialogue, voices and saves do not change. Pause > Opções switches it
        /// (applies when the story is loaded again); -tlcClassicCast / -tlcRocketboxCast force it for a run.
        /// </summary>
        public static bool NewCast
        {
            get
            {
                if (newCast < 0)
                {
                    newCast = PlayerPrefs.GetInt("tlc_cast_rb", 1);
                    foreach (var a in Environment.GetCommandLineArgs())
                    {
                        if (string.Equals(a, "-tlcClassicCast", StringComparison.OrdinalIgnoreCase)) newCast = 0;
                        if (string.Equals(a, "-tlcRocketboxCast", StringComparison.OrdinalIgnoreCase)) newCast = 1;
                    }
                }
                return newCast == 1;
            }
            set { newCast = value ? 1 : 0; PlayerPrefs.SetInt("tlc_cast_rb", newCast); PlayerPrefs.Save(); cache.Clear(); }
        }
        static int newCast = -1;

        /// <summary>Ids that currently load a Rocketbox body (for the smoke test and the log).</summary>
        public static bool IsRocketbox(string id) { var d = string.IsNullOrEmpty(id) || Disabled ? null : Get(id); return d != null && d.rocketbox; }

        public static bool Has(string id)
        {
            if (Disabled || string.IsNullOrEmpty(id)) return false;
            return Get(id) != null;
        }

        static Texture2D Tex(string name)
        {
            if (string.IsNullOrEmpty(name)) return null;
            if (texCache.TryGetValue(name, out var t)) return t;
            t = Resources.Load<Texture2D>("Characters/Tex/" + name);
            texCache[name] = t;
            return t;
        }

        public static Def Get(string id)
        {
            if (cache.TryGetValue(id, out var d)) return d;
            d = null;
            if (NewCast)
            {
                var rb = Resources.Load<TextAsset>("Characters/Meshes/rb_" + id);
                if (rb != null)
                {
                    try { d = Parse(rb.bytes, "rb_" + id); d.rocketbox = true; }
                    catch (Exception e) { Debug.LogError("[Humans] corpo novo rb_" + id + " inválido, usando o original: " + e.Message); d = null; }
                    Resources.UnloadAsset(rb);
                    if (d != null) { cache[id] = d; return d; }
                }
            }
            try
            {
                var ta = Resources.Load<TextAsset>("Characters/Meshes/" + id);
                if (ta != null) { d = Parse(ta.bytes, id); Resources.UnloadAsset(ta); }
                else Debug.LogWarning("[Humans] modelo ausente: " + id);
            }
            catch (Exception e) { Debug.LogError("[Humans] falha ao ler " + id + ": " + e.Message); d = null; }
            cache[id] = d;
            return d;
        }

        static string Str(BinaryReader r) { int n = r.ReadByte(); return n == 0 ? "" : System.Text.Encoding.ASCII.GetString(r.ReadBytes(n)); }

        static Def Parse(byte[] bytes, string id)
        {
            using (var r = new BinaryReader(new MemoryStream(bytes)))
            {
                if (new string(r.ReadChars(4)) != "TLCC") throw new Exception("formato inválido");
                int ver = r.ReadInt32(), nv = r.ReadInt32(), nb = r.ReadInt32(), ns = r.ReadInt32();
                var d = new Def { height = r.ReadSingle(), bones = new string[nb], parents = new int[nb], heads = new Vector3[nb] };
                for (int i = 0; i < nb; i++)
                {
                    d.parents[i] = r.ReadInt16();
                    d.heads[i] = new Vector3(r.ReadSingle(), r.ReadSingle(), r.ReadSingle());
                    d.bones[i] = Str(r);
                }
                var pos = new Vector3[nv]; var nrm = new Vector3[nv]; var uv = new Vector2[nv]; var bw = new BoneWeight[nv];
                for (int i = 0; i < nv; i++)
                {
                    pos[i] = new Vector3(r.ReadSingle(), r.ReadSingle(), r.ReadSingle());
                    nrm[i] = new Vector3(r.ReadSingle(), r.ReadSingle(), r.ReadSingle());
                    uv[i] = new Vector2(r.ReadSingle(), r.ReadSingle());
                    byte b0 = r.ReadByte(), b1 = r.ReadByte(), b2 = r.ReadByte(), b3 = r.ReadByte();
                    byte w0 = r.ReadByte(), w1 = r.ReadByte(), w2 = r.ReadByte(), w3 = r.ReadByte();
                    bw[i] = new BoneWeight { boneIndex0 = b0, boneIndex1 = b1, boneIndex2 = b2, boneIndex3 = b3, weight0 = w0 / 255f, weight1 = w1 / 255f, weight2 = w2 / 255f, weight3 = w3 / 255f };
                }
                var mesh = new Mesh { name = "Human_" + id, indexFormat = nv > 65000 ? IndexFormat.UInt32 : IndexFormat.UInt16 };
                mesh.vertices = pos; mesh.normals = nrm; mesh.uv = uv; mesh.boneWeights = bw;
                mesh.subMeshCount = ns;
                var subIdx = new int[ns][]; var subKind = new string[ns];
                d.mats = new Material[ns];
                d.subVisibleFirstPerson = new bool[ns];
                if (tpl == null) tpl = Resources.Load<Material>("Generated/Mat_PBR");
                if (tplCut == null) tplCut = Resources.Load<Material>("Generated/Mat_PBRCutout");
                if (tplSkin == null) tplSkin = Resources.Load<Material>("Generated/Mat_Skin");
                for (int s = 0; s < ns; s++)
                {
                    string kind = Str(r), tex = Str(r), ntex = Str(r), mtex = Str(r);
                    var col = new Color(r.ReadSingle(), r.ReadSingle(), r.ReadSingle(), r.ReadSingle());
                    float smooth = r.ReadSingle(), metal = r.ReadSingle(); byte flags = r.ReadByte();
                    var emis = new Color(r.ReadSingle(), r.ReadSingle(), r.ReadSingle());
                    int ni = r.ReadInt32();
                    var idx = new int[ni];
                    for (int k = 0; k < ni; k++) idx[k] = r.ReadInt32();
                    mesh.SetTriangles(idx, s, false);
                    subIdx[s] = idx; subKind[s] = kind;
                    d.mats[s] = MakeMat(kind, tex, ntex, mtex, col, smooth, metal, flags, emis);
                    d.subVisibleFirstPerson[s] = kind == "body" || kind == "cloth";
                }
                // v1 (MakeHuman): lids and brows are bones added here. v2 (Rocketbox): the face is blendshapes (TLBS block).
                if (ver < 2) FaceRig.Build(d, pos, bw, subIdx, subKind);
                mesh.boneWeights = bw;
                nb = d.bones.Length;
                var bind = new Matrix4x4[nb];
                for (int i = 0; i < nb; i++) bind[i] = Matrix4x4.Translate(-d.heads[i]);
                mesh.bindposes = bind;
                if (ver >= 2 && r.BaseStream.Length - r.BaseStream.Position >= 8 && new string(r.ReadChars(4)) == "TLBS")
                {
                    int nsh = r.ReadInt32();
                    d.shapes = new string[nsh];
                    var dv = new Vector3[nv]; var dn = new Vector3[nv];
                    for (int k = 0; k < nsh; k++)
                    {
                        d.shapes[k] = Str(r);
                        int cnt = r.ReadInt32();
                        var ix = new int[cnt];
                        for (int j = 0; j < cnt; j++) ix[j] = r.ReadInt32();
                        Array.Clear(dv, 0, nv); Array.Clear(dn, 0, nv);
                        for (int j = 0; j < cnt; j++) dv[ix[j]] = new Vector3(r.ReadSingle(), r.ReadSingle(), r.ReadSingle());
                        for (int j = 0; j < cnt; j++) dn[ix[j]] = new Vector3(r.ReadSingle(), r.ReadSingle(), r.ReadSingle());
                        mesh.AddBlendShapeFrame(d.shapes[k], 100f, dv, dn, null);
                    }
                }
                mesh.RecalculateBounds();
                mesh.RecalculateTangents();
                d.mesh = mesh;
                return d;
            }
        }

        static Material MakeMat(string kind, string tex, string ntex, string mtex, Color col, float smooth, float metal, byte flags, Color emis)
        {
            bool cut = (flags & 8) != 0;   // alpha-tested cards (hair, eyebrows)
            Material src = cut && tplCut != null ? tplCut : kind == "body" && tplSkin != null ? tplSkin : tpl;
            Material m = src != null ? new Material(src) : new Material(Shader.Find("Universal Render Pipeline/Lit"));
            m.name = "Human_" + kind;
            if (cut)
            {
                m.SetFloat("_AlphaClip", 1f); m.SetFloat("_Cutoff", kind == "brows" ? 0.35f : 0.42f); m.EnableKeyword("_ALPHATEST_ON");
                m.renderQueue = (int)RenderQueue.AlphaTest;
            }
            bool tile = (flags & 4) != 0;
            var bt = Tex(string.IsNullOrEmpty(tex) ? null : tex + (tex.EndsWith("_d") ? "" : "_d"));
            if (bt != null) m.SetTexture("_BaseMap", bt); else m.SetTexture("_BaseMap", Texture2D.whiteTexture);
            m.SetColor("_BaseColor", new Color(col.r, col.g, col.b, 1f));
            if (kind == "body") m.SetColor("_BaseColor", Color.white);
            string nname = !string.IsNullOrEmpty(ntex) ? ntex : (tile && !string.IsNullOrEmpty(tex) ? tex + "_n" : null);
            var nt = Tex(nname);
            if (nt != null)
            {
                m.SetTexture("_BumpMap", nt); m.SetFloat("_BumpScale", kind == "body" ? 1f : 0.6f); m.EnableKeyword("_NORMALMAP");
            }
            var mt = Tex(mtex);
            if (mt != null)
            {
                m.SetTexture("_MetallicGlossMap", mt); m.SetTexture("_OcclusionMap", mt);
                // skin: lower gloss scale (the mask already holds the oily T-zone), so faces read as skin, not plastic
                m.SetFloat("_Smoothness", kind == "body" ? 0.36f : 0.6f); m.SetFloat("_OcclusionStrength", 1f); m.SetFloat("_Metallic", 0f);   // smoothness is also the fallback if the mask variant is stripped
                m.EnableKeyword("_METALLICSPECGLOSSMAP"); m.EnableKeyword("_OCCLUSIONMAP");
            }
            else
            {
                m.SetTexture("_MetallicGlossMap", null); m.DisableKeyword("_METALLICSPECGLOSSMAP"); m.DisableKeyword("_OCCLUSIONMAP");
                m.SetFloat("_Smoothness", smooth); m.SetFloat("_Metallic", metal);
            }
            if (kind == "body" && src == tplSkin && tplSkin != null)
            {
                // pores and mottling: one shared tiled detail over every character's own skin texture
                var dn = Tex("fab_skinpores_n"); var da = Tex("fab_skinmottle_d");
                if (dn != null) m.SetTexture("_DetailNormalMap", dn);
                if (da != null) m.SetTexture("_DetailAlbedoMap", da);
                m.SetTextureScale("_DetailAlbedoMap", new Vector2(12f, 12f));   // ~8 cm per tile: pores read up close, fade into the mips at distance
                m.SetFloat("_DetailNormalMapScale", 0.55f);
                m.EnableKeyword("_DETAIL_MULX2");
                m.SetFloat("_BumpScale", 1.15f);
            }
            if (cut) m.SetFloat("_Smoothness", Mathf.Min(m.GetFloat("_Smoothness"), kind == "brows" ? 0.15f : 0.3f));   // hair and brows: no helmet sheen
            if (tile && bt != null)
            {
                m.SetTextureScale("_BaseMap", Vector2.one);
            }
            if ((flags & 1) != 0) m.SetFloat("_Cull", 0f);
            if ((flags & 2) != 0)
            {
                m.EnableKeyword("_EMISSION");
                m.SetColor("_EmissionColor", emis * 4f);
                m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.None;
            }
            return m;
        }

        /// <summary>Instantiates a skinned character under parent (feet at parent's origin, facing +Z).</summary>
        public static HumanBody Spawn(string id, Transform parent, int layer = -1)
        {
            var d = Get(id);
            if (d == null) return null;
            var go = new GameObject("Human_" + id);
            go.transform.SetParent(parent, false);
            if (layer >= 0) go.layer = layer;
            var body = go.AddComponent<HumanBody>();
            body.id = id; body.def = d;
            var bones = new Transform[d.bones.Length];
            for (int i = 0; i < bones.Length; i++)
            {
                var b = new GameObject(d.bones[i]).transform;
                int p = d.parents[i];
                b.SetParent(p >= 0 ? bones[p] : go.transform, false);
                b.localPosition = p >= 0 ? d.heads[i] - d.heads[p] : d.heads[i];
                bones[i] = b;
            }
            var smrGo = new GameObject("Mesh");
            smrGo.transform.SetParent(go.transform, false);
            if (layer >= 0) smrGo.layer = layer;
            var smr = smrGo.AddComponent<SkinnedMeshRenderer>();
            smr.sharedMesh = d.mesh;
            smr.sharedMaterials = d.mats;
            smr.bones = bones;
            smr.rootBone = bones[0];
            var b0 = d.mesh.bounds;
            smr.localBounds = new Bounds(b0.center - d.heads[0], b0.size + new Vector3(1.6f, 0.6f, 1.6f));
            smr.updateWhenOffscreen = false;
            smr.quality = SkinQuality.Bone4;
            smr.shadowCastingMode = ShadowCastingMode.On;
            body.smr = smr;
            body.Init(bones);
            return body;
        }
    }

    /// <summary>A retargeted motion-capture clip (local bone rotations at 30 fps + root offset in hip-heights).</summary>
    /// <summary>
    /// The MakeHuman game skeleton has no eyelid or brow bones, so characters stared without blinking. At load time
    /// this adds four bones under the head (upper lid and brow per eye, pivot at the eyeball centre) and re-skins the
    /// lid skin, eyelashes and brow skin to them with smooth falloffs. Lid rotation about +X closes the eye; the
    /// angle is measured per character from the gap between the upper and lower lid margins.
    /// </summary>
    static class FaceRig
    {
        static float Smooth(float a, float b, float x) { float t = Mathf.Clamp01((x - a) / (b - a)); return t * t * (3f - 2f * t); }

        public static void Build(CharacterModels.Def d, Vector3[] pos, BoneWeight[] bw, int[][] subIdx, string[] subKind)
        {
            int eL = Array.IndexOf(d.bones, "eye.L"), eR = Array.IndexOf(d.bones, "eye.R"), head = Array.IndexOf(d.bones, "head");
            if (eL < 0 || eR < 0 || head < 0) return;
            // vertex class: 1 = body skin, 2 = eyelashes
            var cls = new byte[pos.Length];
            for (int s = 0; s < subIdx.Length; s++)
            {
                byte c = subKind[s] == "body" ? (byte)1 : subKind[s] == "lashes" ? (byte)2 : subKind[s] == "brows" ? (byte)3 : (byte)0;
                if (c == 0 || subIdx[s] == null) continue;
                foreach (int i in subIdx[s]) cls[i] = c;
            }
            int nb0 = d.bones.Length;
            Array.Resize(ref d.bones, nb0 + 4); Array.Resize(ref d.parents, nb0 + 4); Array.Resize(ref d.heads, nb0 + 4);
            string[] names = { "lid.L", "lid.R", "brow.L", "brow.R" };
            for (int k = 0; k < 4; k++) { d.bones[nb0 + k] = names[k]; d.parents[nb0 + k] = head; d.heads[nb0 + k] = d.heads[k % 2 == 0 ? eL : eR]; }
            d.lidL = nb0; d.lidR = nb0 + 1; d.browL = nb0 + 2; d.browR = nb0 + 3;
            for (int e = 0; e < 2; e++)
            {
                Vector3 c = d.heads[e == 0 ? eL : eR];
                // lid margins: innermost skin ring in front of the eye, above and below the opening
                float up = 8f, lo = -22f; bool fu = false, fl = false;
                for (int i = 0; i < pos.Length; i++)
                {
                    if (cls[i] != 1) continue;
                    Vector3 q = pos[i] - c; float r = q.magnitude;
                    if (r > 0.0155f || q.z <= 0f || Mathf.Abs(Mathf.Atan2(q.x, q.z) * Mathf.Rad2Deg) > 12f) continue;
                    float el = Mathf.Asin(Mathf.Clamp(q.y / Mathf.Max(r, 1e-6f), -1f, 1f)) * Mathf.Rad2Deg;
                    if (el > -8f) { if (!fu || el < up) up = el; fu = true; }
                    else { if (!fl || el > lo) lo = el; fl = true; }
                }
                float close = Mathf.Clamp(up - lo - 1f, 12f, 45f), mid = (up + lo) * 0.5f;
                if (e == 0) d.lidCloseL = close; else d.lidCloseR = close;
                int lidB = e == 0 ? d.lidL : d.lidR, browB = e == 0 ? d.browL : d.browR;
                for (int i = 0; i < pos.Length; i++)
                {
                    if (cls[i] == 0) continue;
                    Vector3 q = pos[i] - c; float r = q.magnitude;
                    if (r > 0.05f || r < 1e-5f) continue;
                    float az = Mathf.Abs(Mathf.Atan2(q.x, q.z) * Mathf.Rad2Deg);
                    float el = Mathf.Asin(Mathf.Clamp(q.y / r, -1f, 1f)) * Mathf.Rad2Deg;
                    float wl = 0f, wb = 0f;
                    if (el > mid && q.z > -0.002f && cls[i] != 3)
                        wl = (1f - Smooth(up + 5f, up + 40f, el)) * (1f - Smooth(0.017f, 0.023f, r)) * (1f - Smooth(30f, 65f, az));
                    if ((cls[i] == 1 || cls[i] == 3) && q.z > 0f)
                        wb = Mathf.Min(1f - wl, Smooth(0.018f, 0.024f, r) * (1f - Smooth(0.034f, 0.048f, r)) * Smooth(up + 15f, up + 35f, el) * (1f - Smooth(25f, 60f, az)));
                    if (wl > 0.005f) Add(ref bw[i], lidB, wl);
                    if (wb > 0.005f) Add(ref bw[i], browB, wb);
                }
            }
        }

        /// <summary>Gives bone a share w of the vertex, scaling the other influences down (4 slots, sorted, normalised).</summary>
        static void Add(ref BoneWeight b, int bone, float w)
        {
            var ib = new int[5] { b.boneIndex0, b.boneIndex1, b.boneIndex2, b.boneIndex3, bone };
            var iw = new float[5] { b.weight0 * (1f - w), b.weight1 * (1f - w), b.weight2 * (1f - w), b.weight3 * (1f - w), w };
            Array.Sort(iw, ib); Array.Reverse(iw); Array.Reverse(ib);
            float sum = iw[0] + iw[1] + iw[2] + iw[3];
            if (sum <= 1e-6f) return;
            b.boneIndex0 = ib[0]; b.boneIndex1 = ib[1]; b.boneIndex2 = ib[2]; b.boneIndex3 = ib[3];
            b.weight0 = iw[0] / sum; b.weight1 = iw[1] / sum; b.weight2 = iw[2] / sum; b.weight3 = iw[3] / sum;
        }
    }

    public class HumanClip
    {
        public string name; public int frames, bones; public float fps; public bool loop, hold; public float speed;
        public Vector3[] root; public Quaternion[] rot;
        public float Length => frames / fps;

        static readonly Dictionary<string, HumanClip> cache = new Dictionary<string, HumanClip>();

        public static HumanClip Get(string name)
        {
            if (cache.TryGetValue(name, out var c)) return c;
            c = null;
            try
            {
                var ta = Resources.Load<TextAsset>("Characters/Anim/" + name);
                if (ta != null) { c = Parse(ta.bytes); c.name = name; Resources.UnloadAsset(ta); }
                else Debug.LogWarning("[Humans] clipe ausente: " + name);
            }
            catch (Exception e) { Debug.LogError("[Humans] clipe inválido " + name + ": " + e.Message); }
            cache[name] = c;
            return c;
        }

        static HumanClip Parse(byte[] b)
        {
            using (var r = new BinaryReader(new MemoryStream(b)))
            {
                if (new string(r.ReadChars(4)) != "TLCA") throw new Exception("formato");
                r.ReadInt32();
                var c = new HumanClip { bones = r.ReadInt32(), frames = r.ReadInt32(), fps = r.ReadSingle() };
                int flags = r.ReadInt32(); c.speed = r.ReadSingle();
                c.loop = (flags & 1) != 0; c.hold = (flags & 2) != 0;
                c.root = new Vector3[c.frames]; c.rot = new Quaternion[c.frames * c.bones];
                const float k = 1f / 32767f;
                for (int f = 0; f < c.frames; f++)
                {
                    c.root[f] = new Vector3(r.ReadSingle(), r.ReadSingle(), r.ReadSingle());
                    for (int j = 0; j < c.bones; j++)
                        c.rot[f * c.bones + j] = new Quaternion(r.ReadInt16() * k, r.ReadInt16() * k, r.ReadInt16() * k, r.ReadInt16() * k);
                }
                return c;
            }
        }

        /// <summary>Samples bone j at time t (seconds) into q; root offset (hip-height units) into rootOff.</summary>
        public void Frame(float t, out int f0, out int f1, out float a)
        {
            float x = t * fps;
            if (loop) { x %= frames; if (x < 0) x += frames; f0 = (int)x; f1 = (f0 + 1) % frames; a = x - f0; }
            else { x = Mathf.Clamp(x, 0, frames - 1); f0 = (int)x; f1 = Mathf.Min(f0 + 1, frames - 1); a = x - f0; }
        }
    }

    /// <summary>Bone map + handy references for a spawned character.</summary>
    public class HumanBody : MonoBehaviour
    {
        public string id; public CharacterModels.Def def; public SkinnedMeshRenderer smr;
        public Transform[] bones; public Vector3[] restPos;
        public Transform root, spine, chest, neck, head, jaw, handR, handL, armR, armL, foreR, foreL, thighL, thighR, shinL, shinR, footL, footR;
        public float hipHeight;
        readonly Dictionary<string, int> index = new Dictionary<string, int>();

        public void Init(Transform[] b)
        {
            bones = b; restPos = new Vector3[b.Length];
            for (int i = 0; i < b.Length; i++) { restPos[i] = b[i].localPosition; index[b[i].name] = i; }
            root = B("root"); spine = B("spine03"); chest = B("spine01"); neck = B("neck01"); head = B("head"); jaw = B("jaw");
            handR = B("wrist.R"); handL = B("wrist.L"); armR = B("upperarm01.R"); armL = B("upperarm01.L"); foreR = B("lowerarm01.R"); foreL = B("lowerarm01.L");
            thighL = B("upperleg01.L"); thighR = B("upperleg01.R"); shinL = B("lowerleg01.L"); shinR = B("lowerleg01.R"); footL = B("foot.L"); footR = B("foot.R");
            hipHeight = Mathf.Max(0.4f, def.heads[0].y);
        }

        public Transform B(string n) => index.TryGetValue(n, out var i) ? bones[i] : null;
        public int Index(string n) => index.TryGetValue(n, out var i) ? i : -1;
    }

    /// <summary>
    /// Pose blender: locomotion (idle/walk/run by measured ground speed) plus full-body or upper-body
    /// overlays (talk, aim, attack, death), with procedural head look, jaw while talking, blinking lids, brows and hit flinches.
    /// </summary>
    [RequireComponent(typeof(HumanBody))]
    public class HumanAnimator : MonoBehaviour
    {
        public HumanBody body;
        public string idleClip = "idle", walkClip = "walk", runClip = "run";
        public float walkScale = 1f, runScale = 1f;      // playback multipliers
        public Transform mover;                          // transform whose motion drives locomotion (defaults to parent)
        public float speedOverride = -1f;
        public float stepInPlace;                        // >0: feet step (walk blend) while turning on the spot
        public bool talking, aiming, crouched, scared;
        /// <summary>Harper's crouch: a low squat built on the live idle/walk cycle (hips lowered, feet kept where the cycle puts them
        /// by leg IK, knees forward, back leaning in), so crouch-walking keeps real steps. <see cref="crouched"/> is the static kneel.</summary>
        public bool crouchWalk;
        /// <summary>How deep the crouch squat is, as a share of the hip height.</summary>
        public float crouchDepth = 0.4f;
        public float KneelGap { get; private set; }   // how high the recorded kneel left this body, before it was lowered
        /// <summary>-1 plays the walk/run cycle backwards (backing away while aiming); eased, so the feet never snap.</summary>
        public float locoSign = 1f;
        /// <summary>Riding: seat, legs and hands follow this horse's saddle. rideT 0..1 plays getting on (and, backwards, off).</summary>
        public HorseMotion ride; public float rideT = 1f; public bool rideHands = true; public float rideBack;
        /// <summary>The right hand holds this (third-person torch): arm solved to it after everything else.</summary>
        public Transform holdR;
        /// <summary>The same for the left hand; and how the elbows go when both hands work (1: out to the sides, 0: down).</summary>
        public Transform holdL;
        /// <summary>Stands in one place: "idle2" wanders a metre to the side and turns by 90 degrees and more, away from a tool or from whoever they talk to.</summary>
        public bool steady, stayPut, film; float wSteady;   // film: a close-up, where the big gestures of the talking clip leave the frame
        HumanClip calm;
        float locoS = 1f;
        public Transform lookTarget; public float lookWeight;
        public float leanForward;                        // extra spine bend

        HumanClip idle, walk, run, talk, aim, attack, die, kneel, scaredClip;
        float tIdle, tWalk, tRun, tTalk, tAim, tKneel, tScared, attackT = -1f, attackLen = 1f, dieT = -1f;
        float wTalk, wAim, wKneel, wScared, wAttack, wDie, wCrouch;
        int thighLI = -1, shinLI = -1, footLI = -1, thighRI = -1, shinRI = -1, footRI = -1, spineLowI = -1;
        float speed; Vector3 lastPos; bool hasLast;
        float hurtT; Vector3 hurtAxis = Vector3.right;
        Quaternion[] pose, tmp; Vector3 rootOff;
        bool[] upper;
        int jawI = -1, headI = -1, neckI = -1, spineI = -1, chestI = -1, rootI = 0;
        Vector3 twitch, twitchTarget; float twitchClock;
        int frameSkip; float accDt; bool posed;
        // eyes & idle life: gaze with saccades, head drift, weight shifts, nods while talking
        int eyeLI = -1, eyeRI = -1;
        Vector2 gaze, gazeTarget; float saccadeT, seed;
        public float talkPhase;
        // face: blinks (with the odd double blink), lids that follow the gaze, brows that lift on emphasis
        int lidLI = -1, lidRI = -1, browLI = -1, browRI = -1;
        float blinkClock, blinkT = -1f, lid, brow;
        bool doubleBlink;
        /// <summary>0 = neutral, &gt;0 lifts the brows (surprise, emphasis), &lt;0 lowers them (frown). Scripts may set it.</summary>
        public float browBias;
        /// <summary>Tests and captures: holds the lids at this closure (0..1); negative = automatic blinks.</summary>
        public float lidOverride = -1f;
        /// <summary>Facial expression (MakeHuman face rig). Scripts set mood/moodAmount; fear, pain and lip sync are automatic.</summary>
        public Mood mood; public float moodAmount;
        public FaceDriver face;
        /// <summary>Blendshape face (Rocketbox bodies): blinks, brows, moods, visemes. Null on bone-driven faces.</summary>
        public BlendFace blend;
        /// <summary>Frame of the last pose evaluation (the distance LOD skips frames); IK layers on top use it.</summary>
        public int evalFrame = -1;

        // lip sync from a playing voice clip (VoiceDirector feeds it every frame the voice is heard)
        float lipLevel, lipSmooth; int lipShape = -1, lipFrame = -10;
        public void Lip(float level, int shape) { lipLevel = level; lipShape = shape; lipFrame = Time.frameCount; }
        public bool LipActive => Time.frameCount - lipFrame <= 2;

        public static HumanAnimator Attach(HumanBody b, Transform mover)
        {
            var a = b.gameObject.AddComponent<HumanAnimator>();
            a.body = b; a.mover = mover;
            return a;
        }

        void Start()
        {
            if (body == null) body = GetComponent<HumanBody>();
            if (mover == null) mover = transform.parent != null ? transform.parent : transform;
            Load();
            int n = body.bones.Length;
            pose = new Quaternion[n]; tmp = new Quaternion[n]; upper = new bool[n];
            for (int i = 0; i < n; i++) pose[i] = Quaternion.identity;   // bones past the clips' skeleton (face rig) start at rest
            int sp = body.Index("spine03");
            for (int i = 0; i < n; i++)
            {
                string nm = body.bones[i].name;
                upper[i] = nm.StartsWith("spine0") && nm != "spine05" || nm.StartsWith("neck") || nm == "head" || nm.StartsWith("clavicle") || nm.StartsWith("shoulder") ||
                           nm.StartsWith("upperarm") || nm.StartsWith("lowerarm") || nm.StartsWith("wrist") || nm.StartsWith("finger") || nm.StartsWith("metacarpal");
            }
            eyeLI = body.Index("eye.L"); eyeRI = body.Index("eye.R"); seed = UnityEngine.Random.value * 100f;
            lidLI = body.def.lidL; lidRI = body.def.lidR; browLI = body.def.browL; browRI = body.def.browR;
            if (lidLI >= n || lidRI >= n) lidLI = lidRI = -1;
            if (browLI >= n || browRI >= n) browLI = browRI = -1;
            blinkClock = UnityEngine.Random.Range(0.5f, 4f);
            jawI = body.Index("jaw"); headI = body.Index("head"); neckI = body.Index("neck01"); spineI = sp; chestI = body.Index("spine01");
            thighLI = body.Index("upperleg01.L"); shinLI = body.Index("lowerleg01.L"); footLI = body.Index("foot.L");
            thighRI = body.Index("upperleg01.R"); shinRI = body.Index("lowerleg01.R"); footRI = body.Index("foot.R"); spineLowI = body.Index("spine05");
            tIdle = UnityEngine.Random.value * 10f; tTalk = UnityEngine.Random.value * 10f; tWalk = UnityEngine.Random.value;
            if (body.def.shapes != null && body.def.shapes.Length > 0 && body.smr != null) blend = new BlendFace(body);
            else { var fd = new FaceDriver(body); if (fd.Valid) face = fd; }
        }

        public void Load()
        {
            calm = HumanClip.Get("idle"); idle = HumanClip.Get(idleClip); walk = HumanClip.Get(walkClip); run = HumanClip.Get(runClip);
            talk = HumanClip.Get(UnityEngine.Random.value < 0.5f ? "talk" : "talk2"); aim = HumanClip.Get("aim"); attack = HumanClip.Get("attack"); die = HumanClip.Get("die");
            kneel = HumanClip.Get("kneel"); scaredClip = HumanClip.Get("scared");
        }

        public void SetClips(string idleName, string walkName, string runName)
        {
            idleClip = idleName; walkClip = walkName; runClip = runName;
            if (pose != null) Load();
        }

        public void Hurt(Vector3 dirLocal) { if (face != null) face.pain = 1f; if (blend != null) blend.pain = 1f; hurtT = 1f; hurtAxis = new Vector3(dirLocal.z, 0, -dirLocal.x); if (hurtAxis.sqrMagnitude < 0.01f) hurtAxis = Vector3.right; }
        public void Die() { if (dieT < 0f) dieT = 0f; }
        public bool Dead => dieT >= 0f;
        /// <summary>Physics has the body (or had it, and left it lying): only the face is still animated here.</summary>
        public Ragdoll ragdoll;
        public bool Posed => posed;

        /// <summary>Drive the attack clip by normalised phase (0..1); pass 0 when not attacking.</summary>
        public void AttackPhase(float p)
        {
            if (p > 0f) { attackT = p; }
            else attackT = -1f;
        }

        bool farShadow;
        void LateUpdate()
        {
            float dt = Time.deltaTime;
            if (body == null || idle == null || pose == null) return;
            bool worldPaused = dt <= 0f;
            if (worldPaused && (talking || LipActive)) dt = Time.unscaledDeltaTime;   // dialogue pauses the world, not the speaker
            if (dt <= 0f) { if (!posed) Evaluate(0f); return; }   // paused: still leave the bind pose
            // measure speed from the mover
            Vector3 p = mover.position;
            if (worldPaused) speed = Mathf.Lerp(speed, 0f, 1f - Mathf.Exp(-dt * 8f));
            else if (hasLast)
            {
                Vector3 v = (p - lastPos) / dt; v.y = 0f;
                float s = v.magnitude; if (s > 15f) s = 0f;  // teleports
                speed = Mathf.Lerp(speed, s, 1f - Mathf.Exp(-dt * 8f));
            }
            lastPos = p; hasLast = true;
            if (speedOverride >= 0f) speed = speedOverride;
            else if (stepInPlace > 0f) speed = Mathf.Max(speed, stepInPlace);

            // cheap LOD: far or invisible characters update less often
            accDt += dt;
            var cam = Camera.main;
            float dist = cam != null ? (cam.transform.position - p).magnitude : 0f;
            int every = body.smr != null && !body.smr.isVisible ? 8 : (dist > 60f ? 4 : dist > 30f ? 2 : 1);
            if (!posed || LabLive) every = 1;
            if (dieT >= 0f && dieT > 4f) every = Mathf.Max(every, 6);
            // a person's shadow 50 m away is a smudge, and skins the whole body again for every cascade
            if (body.smr != null && body.smr.shadowCastingMode != UnityEngine.Rendering.ShadowCastingMode.ShadowsOnly && !LabLive)
            {
                float reach = GraphicsQuality.Pick(24f, 42f, 62f, 85f); bool on = body.smr.shadowCastingMode == UnityEngine.Rendering.ShadowCastingMode.On;
                if (on && dist > reach + 3f) { body.smr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; farShadow = true; } else if (!on && farShadow && dist < reach) { body.smr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On; farShadow = false; }
            }
            if (++frameSkip < every) return;
            frameSkip = 0; dt = accDt; accDt = 0f;
            Evaluate(dt);
        }

        /// <summary>Lab only: people are posed every frame even with no camera on them (the photographs use a camera of their own).</summary>
        public static bool LabLive;

        void Evaluate(float dt)
        {
            bool fresh = !posed; posed = true;
            evalFrame = Time.frameCount;
            float hh = body.hipHeight * Mathf.Abs(transform.lossyScale.y);
            float walkNative = walk != null ? Mathf.Max(0.3f, walk.speed * hh) : 1.4f;
            float runNative = run != null ? Mathf.Max(1f, run.speed * hh) : 3.5f;
            // locomotion weights
            float wWalk = Mathf.Clamp01((speed - 0.12f) / Mathf.Max(0.1f, walkNative * 0.6f));
            float wRun = Mathf.Clamp01((speed - walkNative) / Mathf.Max(0.2f, runNative - walkNative));
            tIdle += dt;
            float rateW = Mathf.Clamp(speed / walkNative, 0.55f, 1.7f) * walkScale;
            float rateR = Mathf.Clamp(speed / runNative, 0.7f, 1.6f) * runScale;
            // keep walk/run phase-locked (normalised time)
            if (walk != null && run != null)
            {
                float nw = tWalk / walk.Length;
                float rate = Mathf.Lerp(rateW / walk.Length, rateR / run.Length, wRun);
                locoS = Mathf.MoveTowards(locoS, locoSign < 0f ? -1f : 1f, dt * 4f);
                nw += dt * rate * locoS;
                tWalk = nw * walk.Length; tRun = nw * run.Length;
            }

            // overlay weights
            float k = 1f - Mathf.Exp(-dt * 6f);
            wTalk = Mathf.Lerp(wTalk, talking && speed < 0.3f ? (film ? 0.16f : 1f) : 0f, k);
            wAim = Mathf.Lerp(wAim, aiming ? 1f : 0f, 1f - Mathf.Exp(-dt * 10f));
            wKneel = Mathf.Lerp(wKneel, crouched ? 1f : 0f, k);
            wCrouch = Mathf.Lerp(wCrouch, crouchWalk && !crouched ? 1f : 0f, 1f - Mathf.Exp(-dt * 7f));
            wScared = Mathf.Lerp(wScared, scared && !crouched ? 1f : 0f, k);
            wAttack = Mathf.Lerp(wAttack, attackT > 0f ? 1f : 0f, 1f - Mathf.Exp(-dt * 14f));
            if (dieT >= 0f) { dieT += dt; wDie = Mathf.Clamp01(dieT / 0.15f); }
            if (wTalk > 0.01f) tTalk += dt;
            if (wAim > 0.01f) tAim += dt;
            if (wKneel > 0.01f) tKneel += dt;
            if (wScared > 0.01f) tScared += dt;

            int n = pose.Length;
            Vector3 ro = Vector3.zero;
            Sample(idle, tIdle, pose, ref ro, 1f, null, true);
            wSteady = Mathf.MoveTowards(wSteady, (steady || stayPut || film) && idle != calm ? 1f : 0f, fresh ? 1f : dt * 2.2f);
            if (wSteady > 0.001f && calm != null) Sample(calm, tIdle, pose, ref ro, Mathf.SmoothStep(0f, 1f, wSteady), null, false);
            if (wWalk > 0.001f && walk != null) Sample(walk, tWalk, pose, ref ro, wWalk, null, false);
            if (wRun > 0.001f && run != null) Sample(run, tRun, pose, ref ro, wRun, null, false);
            if (wScared > 0.001f && scaredClip != null) Sample(scaredClip, tScared, pose, ref ro, wScared * (1f - wWalk), null, false);
            if (wKneel > 0.001f && kneel != null) Sample(kneel, tKneel, pose, ref ro, wKneel, null, false);
            if (wTalk > 0.001f && talk != null) Sample(talk, tTalk, pose, ref ro, wTalk * 0.9f, null, false);
            if (wAim > 0.001f && aim != null) Sample(aim, tAim, pose, ref ro, wAim, upper, false);
            if (wAttack > 0.001f && attack != null) Sample(attack, Mathf.Clamp01(attackT) * attack.Length, pose, ref ro, wAttack, speed > 0.8f ? upper : null, false);
            if (wDie > 0.001f && die != null) Sample(die, dieT, pose, ref ro, wDie, null, false);

            // procedural layers
            hurtT = Mathf.MoveTowards(hurtT, 0f, dt * 4f);
            if (hurtT > 0f && spineI >= 0) pose[spineI] = Quaternion.AngleAxis(hurtT * 20f, hurtAxis) * pose[spineI];
            if (leanForward != 0f && spineI >= 0) pose[spineI] = Quaternion.Euler(leanForward, 0, 0) * pose[spineI];
            float breathe = Mathf.Sin(Time.time * 1.6f + tIdle) * 0.8f * (1f - wDie);
            if (chestI >= 0) pose[chestI] = pose[chestI] * Quaternion.Euler(-breathe, 0, 0);
            if (dieT < 0f)
            {
                float tt = Time.time * 0.35f + seed;
                float still = (1f - wWalk) * (1f - wAim) * (1f - wAttack);
                // slow weight shift through the spine and an idle head drift (nobody stands perfectly still)
                if (spineI >= 0) pose[spineI] = pose[spineI] * Quaternion.Euler(0f, (Mathf.PerlinNoise(tt, 1.3f) - 0.5f) * 4f * still, (Mathf.PerlinNoise(tt * 0.7f, 7.1f) - 0.5f) * 5f * still);
                if (neckI >= 0) pose[neckI] = pose[neckI] * Quaternion.Euler((Mathf.PerlinNoise(tt * 1.6f, 3.7f) - 0.5f) * 6f * still, (Mathf.PerlinNoise(tt * 1.3f, 9.2f) - 0.5f) * 10f * still * (1f - lookWeight), 0f);
                // speaking: small emphatic nods and tilts
                if (wTalk > 0.01f && headI >= 0)
                    pose[headI] = pose[headI] * Quaternion.Euler(Mathf.Sin(talkPhase * 0.31f) * Mathf.Max(0f, Mathf.Sin(talkPhase * 0.11f + seed)) * 5f * wTalk,
                        Mathf.Sin(talkPhase * 0.07f + seed) * 4f * wTalk, Mathf.Sin(talkPhase * 0.05f) * 3f * wTalk);
            }
            // eyelids: relaxed droop, lids follow a downward gaze, blinks every few seconds; dead eyes half shut
            if (lidLI >= 0 || blend != null)
            {
                float blink = 0f;
                if (dieT < 0f && dt > 0f)
                {
                    blinkClock -= dt;
                    if (blinkClock <= 0f && blinkT < 0f)
                    {
                        blinkT = 0f;
                        bool engaged = talking || (lookTarget != null && lookWeight > 0.3f);
                        blinkClock = doubleBlink ? 0.18f : (engaged ? UnityEngine.Random.Range(1.6f, 4.2f) : UnityEngine.Random.Range(2.2f, 6.5f));
                        doubleBlink = !doubleBlink && UnityEngine.Random.value < 0.15f;
                    }
                    if (blinkT >= 0f)
                    {
                        blinkT += dt;
                        // ~70 ms to close, brief hold, ~130 ms to reopen
                        blink = blinkT < 0.07f ? blinkT / 0.07f : blinkT < 0.1f ? 1f : 1f - (blinkT - 0.1f) / 0.13f;
                        if (blinkT > 0.23f) { blinkT = -1f; blink = 0f; }
                    }
                }
                float rest = scared ? 0f : 0.12f + Mathf.Max(0f, -gaze.y) * 0.025f;
                float want = dieT >= 0f ? Mathf.Lerp(rest, 0.72f, Mathf.Clamp01(dieT * 2f)) : Mathf.Max(Mathf.Clamp01(rest), Mathf.Clamp01(blink));
                lid = blink > 0f ? want : Mathf.Lerp(lid, want, dt > 0f ? 1f - Mathf.Exp(-dt * 12f) : 1f);
                if (lidOverride >= 0f) lid = lidOverride;
                if (lidLI >= 0)
                {
                    pose[lidLI] = Quaternion.Euler(body.def.lidCloseL * lid, 0f, 0f);
                    pose[lidRI] = Quaternion.Euler(body.def.lidCloseR * lid, 0f, 0f);
                }
                if (blend != null) blend.lid = lid;
            }
            if (browLI >= 0 || blend != null)
            {
                float emph = wTalk * Mathf.Max(0f, Mathf.Sin(talkPhase * 0.31f)) * Mathf.Max(0f, Mathf.Sin(talkPhase * 0.11f + seed));
                float wantB = dieT >= 0f ? 0f : Mathf.Clamp(browBias + emph * 0.9f + (scared ? 0.8f : 0f) + (lookTarget != null ? lookWeight * 0.15f : 0f), -1f, 1f);
                brow = Mathf.Lerp(brow, wantB, dt > 0f ? 1f - Mathf.Exp(-dt * 8f) : 1f);
                if (browLI >= 0) pose[browLI] = pose[browRI] = Quaternion.identity;
            }

            if (blend != null)
            {
                blend.mood = scared ? Mood.Afraid : mood; blend.moodAmount = scared ? 0.85f : moodAmount;
                blend.lipLevel = LipActive ? lipLevel : -1f; blend.lipShape = lipShape; blend.brow = brow;
                blend.Evaluate(dt, talking || LipActive, dieT >= 0f);
            }
            else if (face != null)
            {
                face.mood = scared ? Mood.Afraid : mood; face.moodAmount = scared ? 0.85f : moodAmount;
                face.lipLevel = LipActive ? lipLevel : -1f; face.lipShape = lipShape;
                face.Evaluate(pose, dt, talking || LipActive, dieT >= 0f);
            }
            // crouch: the back leans into the squat (more when moving), the neck takes it back so the eyes stay on the horizon
            if (wCrouch > 0.001f && dieT < 0f)
            {
                float lean = (13f + 6f * wWalk) * wCrouch;   // the chest over the knees
                if (spineLowI >= 0) pose[spineLowI] = Quaternion.Euler(lean * 0.6f, 0, 0) * pose[spineLowI];
                if (spineI >= 0) pose[spineI] = Quaternion.Euler(lean * 0.5f, 0, 0) * pose[spineI];
                if (neckI >= 0) pose[neckI] = Quaternion.Euler(-lean * 0.8f, 0, 0) * pose[neckI];
            }
            // apply
            var bones = body.bones;
            if (ragdoll != null) return;
            for (int i = 0; i < n; i++) bones[i].localRotation = pose[i];
            if (browLI >= 0)
            {
                Vector3 lift = new Vector3(0f, 0.0032f * brow, 0.0006f * Mathf.Max(0f, brow));
                bones[browLI].localPosition = body.restPos[browLI] + lift;
                bones[browRI].localPosition = body.restPos[browRI] + lift;
            }
            bones[rootI].localPosition = body.restPos[rootI] + ro * body.hipHeight;
            if (wCrouch > 0.001f && dieT < 0f && thighLI >= 0 && shinLI >= 0 && footLI >= 0 && thighRI >= 0 && shinRI >= 0 && footRI >= 0) Crouch(bones);

            if (wKneel > 0.01f && dieT < 0f && ride == null && shinLI >= 0 && shinRI >= 0 && footLI >= 0 && footRI >= 0)
            {
                // the kneel was recorded on another body: lower the hips until the knee or the sole that is lowest rests on the ground
                float sc = Mathf.Abs(transform.lossyScale.y), low = Mathf.Min(bones[shinLI].position.y, bones[shinRI].position.y) - 0.055f * sc;
                low = Mathf.Min(low, Mathf.Min(bones[footLI].position.y - body.def.heads[footLI].y * sc, bones[footRI].position.y - body.def.heads[footRI].y * sc)) - transform.position.y;
                bones[rootI].position -= Vector3.up * (Mathf.Clamp(low, -0.12f, 0.3f) * wKneel); KneelGap = low;
            }
            if (ride != null && dieT < 0f && thighLI >= 0 && footLI >= 0) Ride(bones);
            if (holdR != null && dieT < 0f && body.armR != null && body.foreR != null && body.handR != null)
            {
                Leg(body.armR, body.foreR, body.handR, holdR.position - holdR.forward * 0.05f, -transform.up - transform.forward * 0.35f + transform.right * 0.45f);
                body.handR.rotation = Quaternion.FromToRotation(body.handR.position - body.foreR.position, holdR.forward) * body.handR.rotation;
            }

            if (holdL != null && dieT < 0f && body.armL != null && body.foreL != null && body.handL != null)
            {
                Leg(body.armL, body.foreL, body.handL, holdL.position - holdL.forward * 0.05f, -transform.up - transform.forward * 0.35f - transform.right * 0.45f);
                body.handL.rotation = Quaternion.FromToRotation(body.handL.position - body.foreL.position, holdL.forward) * body.handL.rotation;
            }

            // look-at on neck + head (after the pose so it is relative to the animated body)
            if (lookTarget != null && lookWeight > 0.01f && headI >= 0 && dieT < 0f)
            {
                var h = bones[headI];
                Vector3 to = lookTarget.position + Vector3.up * 1.55f - h.position;
                Vector3 fwd = transform.forward;
                float yaw = Mathf.Clamp(Vector3.SignedAngle(Vector3.ProjectOnPlane(fwd, Vector3.up), Vector3.ProjectOnPlane(to, Vector3.up), Vector3.up), -65f, 65f);
                float pitch = Mathf.Clamp(-Mathf.Atan2(to.y, new Vector2(to.x, to.z).magnitude) * Mathf.Rad2Deg, -25f, 25f);
                var q = Quaternion.AngleAxis(yaw * lookWeight * 0.5f, Vector3.up);
                if (neckI >= 0) bones[neckI].rotation = q * bones[neckI].rotation;
                h.rotation = Quaternion.AngleAxis(yaw * lookWeight * 0.5f, Vector3.up) * Quaternion.AngleAxis(pitch * lookWeight, h.parent.right) * h.rotation;
                // the clip bows and turns the head on its own: bring most of that back, or only the eyes hold the gaze and roll up into the lids
                Vector3 hf = h.forward; float flat = new Vector2(hf.x, hf.z).magnitude;
                if (flat > 0.2f)
                {
                    float hold = lookWeight * (film ? 0.85f : 0.65f), now = -Mathf.Atan2(hf.y, flat) * Mathf.Rad2Deg, off = Vector3.SignedAngle(Vector3.ProjectOnPlane(hf, Vector3.up), Vector3.ProjectOnPlane(fwd, Vector3.up), Vector3.up) + yaw;
                    h.rotation = Quaternion.AngleAxis(Mathf.Clamp(Mathf.DeltaAngle(0f, off), -30f, 30f) * hold * 0.7f, Vector3.up) * Quaternion.AngleAxis(Mathf.Clamp(pitch - now, -30f, 30f) * hold, Vector3.Cross(Vector3.up, hf).normalized) * h.rotation;
                }
            }
            // eyes: follow the look target (with small saccades) or wander around the forward direction
            if (eyeLI >= 0 && eyeRI >= 0 && headI >= 0 && dieT < 0f && dt > 0f)
            {
                var h = bones[headI];
                saccadeT -= dt;
                if (saccadeT <= 0f)
                {
                    bool engaged = lookTarget != null && lookWeight > 0.3f;
                    saccadeT = engaged ? UnityEngine.Random.Range(0.4f, 1.8f) : UnityEngine.Random.Range(0.8f, 3.2f);
                    gazeTarget = engaged ? new Vector2(UnityEngine.Random.Range(-2.5f, 2.5f), UnityEngine.Random.Range(-1.5f, 1.5f))
                                         : new Vector2(UnityEngine.Random.Range(-14f, 14f), UnityEngine.Random.Range(-8f, 5f));
                }
                gaze = Vector2.Lerp(gaze, gazeTarget, 1f - Mathf.Exp(-dt * 25f));   // saccades are fast
                Vector3 fwd = h.forward;
                Vector3 want = Quaternion.AngleAxis(gaze.x, h.up) * Quaternion.AngleAxis(-gaze.y, h.right) * fwd;
                if (lookTarget != null && lookWeight > 0.01f)
                {
                    Vector3 to = (lookTarget.position + Vector3.up * 1.6f - h.position).normalized;
                    float ang = Vector3.Angle(fwd, to);
                    if (ang > 28f) to = Vector3.Slerp(fwd, to, 28f / ang);
                    want = Vector3.Slerp(want, Quaternion.AngleAxis(gaze.x * 0.3f, h.up) * to, lookWeight);
                }
                // never so far that the iris goes under the lid
                Vector3 el = Quaternion.Inverse(h.rotation) * want; float ey = Mathf.Clamp(Mathf.Atan2(el.x, el.z) * Mathf.Rad2Deg, -26f, 26f), ep = Mathf.Clamp(Mathf.Asin(Mathf.Clamp(el.y, -1f, 1f)) * Mathf.Rad2Deg, -14f, 9f);
                want = h.rotation * (Quaternion.Euler(-ep, ey, 0f) * Vector3.forward);
                for (int e = 0; e < 2; e++)
                {
                    var eb = bones[e == 0 ? eyeLI : eyeRI];
                    eb.rotation = Quaternion.FromToRotation(eb.forward, want) * eb.rotation;
                }
            }
            // jaw while talking
            if (jawI >= 0)
            {
                float open = 0f;
                if (LipActive)
                {
                    // the voice itself opens the jaw: quick to open, a touch slower to close
                    float want = lipLevel * 13f;
                    lipSmooth = Mathf.Lerp(lipSmooth, want, 1f - Mathf.Exp(-dt * (want > lipSmooth ? 30f : 16f)));
                    open = lipSmooth;
                }
                else if (talking) { talkPhase += dt * 9f; open = Mathf.Max(0f, Mathf.Sin(talkPhase) * Mathf.Sin(talkPhase * 0.37f + 1f)) * 9f; lipSmooth = 0f; }
                else lipSmooth = 0f;
                // blendshape faces open the mouth with the visemes and JawOpen; the jaw bone only follows a little
                bones[jawI].localRotation = blend != null ? Quaternion.Euler(open * 0.3f, 0, 0) : Quaternion.Euler(open, 0, 0) * (face != null ? face.jawExtra : Quaternion.identity);
            }
        }

        /// <summary>Lowers the hips and bends both legs (two-bone IK) so each foot stays where the idle/walk cycle put it:
        /// knees pointing forward and a little out, feet flat as the clip had them.</summary>
        void Crouch(Transform[] bones)
        {
            float sc = Mathf.Abs(transform.lossyScale.y);
            float drop = crouchDepth * body.hipHeight * sc * wCrouch;
            Transform fl = bones[footLI], fr = bones[footRI];
            Vector3 tl = fl.position, tr = fr.position;
            Quaternion ql = fl.rotation, qr = fr.rotation;
            // a tactical crouch, not a kneel: a slightly wider stance, the left foot a little ahead and the right one
            // behind (the lab showed the hips sitting on the heels with both feet level and a deeper drop)
            Vector3 side = transform.right * (0.05f * sc * wCrouch), fwd = transform.forward * (sc * wCrouch);
            tl += -side + fwd * 0.08f; tr += side - fwd * 0.14f;
            bones[rootI].position += Vector3.down * drop + transform.forward * (0.06f * sc * wCrouch);
            Leg(bones[thighLI], bones[shinLI], fl, tl, transform.forward - transform.right * 0.25f);
            Leg(bones[thighRI], bones[shinRI], fr, tr, transform.forward + transform.right * 0.25f);
            fl.rotation = ql; fr.rotation = qr;
        }

        /// <summary>In the saddle: hips on the seat, boots in the stirrups with the knees along the flaps, hands on the reins.
        /// Getting on: left boot to the stirrup, the hips rise beside the horse, the right leg swings over the croup.</summary>
        void Ride(Transform[] bones)
        {
            var h = ride.Model; Vector3 up = h.up, fwd = h.forward, right = h.right; float t = Mathf.Clamp01(rideT);
            Vector3 seat = ride.Saddle(HorseMotion.Seat) + up * 0.1f - fwd * rideBack, beside = h.TransformPoint(new Vector3(-0.78f, body.hipHeight, -0.05f)), top = h.TransformPoint(new Vector3(-0.42f, 1.72f, -0.1f));
            float a = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.12f, 0.6f, t)), b = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.55f, 0.95f, t));
            bones[rootI].position = Vector3.Lerp(Vector3.Lerp(beside, top, a), seat, b);
            // a rider's back: upright, a little forward at speed
            float lean = Mathf.Clamp(ride.speed * 1.1f, 0f, 14f) * t; if (spineLowI >= 0) bones[spineLowI].rotation = Quaternion.AngleAxis(lean, right) * bones[spineLowI].rotation; if (neckI >= 0) bones[neckI].rotation = Quaternion.AngleAxis(-lean * 0.8f, right) * bones[neckI].rotation;
            Vector3 sl = ride.Saddle(HorseMotion.StirrupL) + up * 0.075f - fwd * 0.05f, sr = ride.Saddle(HorseMotion.StirrupR) + up * 0.075f - fwd * 0.05f;
            Vector3 gl = h.TransformPoint(new Vector3(-0.7f, 0.09f, 0f)), gr = h.TransformPoint(new Vector3(-0.86f, 0.09f, -0.1f)), over = h.TransformPoint(new Vector3(-0.05f, 1.95f, -0.75f));
            float fl = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0f, 0.2f, t)), r1 = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.22f, 0.66f, t)), r2 = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.62f, 1f, t));
            Leg(bones[thighLI], bones[shinLI], bones[footLI], Vector3.Lerp(gl, sl, fl), fwd * 0.9f - right * 0.55f + up * 0.35f);
            Leg(bones[thighRI], bones[shinRI], bones[footRI], Vector3.Lerp(Vector3.Lerp(gr, over, r1), sr, r2), fwd * 0.9f + right * 0.55f + up * 0.35f);
            if (rideHands && body.armL != null && body.foreL != null && body.handL != null && body.armR != null && body.foreR != null && body.handR != null)
            {
                Vector3 back = -fwd - up * 0.9f;
                Leg(body.armL, body.foreL, body.handL, ride.Saddle(HorseMotion.HandL), back - right * 0.5f); Leg(body.armR, body.foreR, body.handR, ride.Saddle(HorseMotion.HandR), back + right * 0.5f);
            }
        }

        static void Leg(Transform thigh, Transform shin, Transform foot, Vector3 target, Vector3 pole)
        {
            Vector3 s = thigh.position, kp = shin.position;
            float a = (kp - s).magnitude, b = (foot.position - kp).magnitude;
            if (a < 1e-4f || b < 1e-4f) return;
            Vector3 toT = target - s;
            float d = Mathf.Clamp(toT.magnitude, Mathf.Abs(a - b) + 0.01f, a + b - 0.003f);
            Vector3 dir = toT.normalized;
            float x = (a * a - b * b + d * d) / (2f * d);
            float h = Mathf.Sqrt(Mathf.Max(0f, a * a - x * x));
            Vector3 pn = Vector3.ProjectOnPlane(pole, dir);
            if (pn.sqrMagnitude < 1e-5f) return;
            Vector3 knee = s + dir * x + pn.normalized * h;
            thigh.rotation = Quaternion.FromToRotation(shin.position - s, knee - s) * thigh.rotation;
            Vector3 reach = s + dir * d;
            shin.rotation = Quaternion.FromToRotation(foot.position - shin.position, reach - shin.position) * shin.rotation;
        }

        void Sample(HumanClip c, float t, Quaternion[] dst, ref Vector3 rootOff, float w, bool[] mask, bool overwrite)
        {
            if (c == null) return;
            c.Frame(c.hold || !c.loop ? Mathf.Min(t, c.Length - 0.001f) : t, out int f0, out int f1, out float a);
            int nb = Mathf.Min(c.bones, dst.Length);
            int o0 = f0 * c.bones, o1 = f1 * c.bones;
            for (int j = 0; j < nb; j++)
            {
                if (mask != null && !mask[j]) continue;
                var q = Quaternion.Slerp(c.rot[o0 + j], c.rot[o1 + j], a);
                dst[j] = overwrite ? q : Quaternion.Slerp(dst[j], q, w);
            }
            if (mask == null)
            {
                Vector3 r = Vector3.Lerp(c.root[f0], c.root[f1], a);
                rootOff = overwrite ? r : Vector3.Lerp(rootOff, r, w);
            }
        }
    }
}
