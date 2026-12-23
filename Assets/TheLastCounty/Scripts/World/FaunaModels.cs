using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEngine.Rendering;

namespace TheLastCounty
{
    /// <summary>
    /// The skinned animals in Resources/Fauna (written by Tools/fauna/export_animal.py from CC0 models, see ASSET_CREDITS.md).
    /// One file per species: a flat skeleton in model space (metres, feet at y = 0, facing +Z), the skinned mesh, its
    /// textured parts and baked clips (every bone's local position and rotation per frame). Loaded once per species.
    /// </summary>
    public class FaunaModel
    {
        public string id; public float height;
        public string[] boneNames; public int[] parents;
        public Vector3[] restPos; public Quaternion[] restRot;
        public Mesh mesh; public Material[] mats;
        public readonly Dictionary<string, FaunaClip> clips = new Dictionary<string, FaunaClip>();
        public Bounds bounds;

        static readonly Dictionary<string, FaunaModel> cache = new Dictionary<string, FaunaModel>();
        static Material tpl;

        public static FaunaModel Get(string id)
        {
            if (cache.TryGetValue(id, out var m)) return m;
            m = null;
            try { m = Load(id); }
            catch (System.Exception e) { Debug.LogError("[Fauna] modelo " + id + ": " + e.Message); }
            cache[id] = m;
            return m;
        }

        static string Str(BinaryReader r) { int n = r.ReadByte(); return n == 0 ? "" : System.Text.Encoding.ASCII.GetString(r.ReadBytes(n)); }

        static FaunaModel Load(string id)
        {
            var ta = Resources.Load<TextAsset>("Fauna/" + id);
            if (ta == null) { Debug.LogWarning("[Fauna] sem Resources/Fauna/" + id); return null; }
            using (var r = new BinaryReader(new MemoryStream(ta.bytes)))
            {
                int ver = r.ReadInt32();
                if (ver != 1) throw new IOException("versão " + ver);
                int nb = r.ReadInt32(), nv = r.ReadInt32(), ns = r.ReadInt32(), nc = r.ReadInt32();
                var m = new FaunaModel { id = id, height = r.ReadSingle() };
                m.boneNames = new string[nb]; m.parents = new int[nb]; m.restPos = new Vector3[nb]; m.restRot = new Quaternion[nb];
                for (int i = 0; i < nb; i++)
                {
                    m.boneNames[i] = Str(r); m.parents[i] = r.ReadInt32();
                    m.restPos[i] = new Vector3(r.ReadSingle(), r.ReadSingle(), r.ReadSingle());
                    m.restRot[i] = Norm(new Quaternion(r.ReadSingle(), r.ReadSingle(), r.ReadSingle(), r.ReadSingle()));
                }
                var pos = new Vector3[nv]; var nrm = new Vector3[nv]; var uv = new Vector2[nv]; var bw = new BoneWeight[nv];
                for (int i = 0; i < nv; i++)
                {
                    pos[i] = new Vector3(r.ReadSingle(), r.ReadSingle(), r.ReadSingle());
                    nrm[i] = new Vector3(r.ReadSingle(), r.ReadSingle(), r.ReadSingle());
                    uv[i] = new Vector2(r.ReadSingle(), r.ReadSingle());
                    int b0 = r.ReadInt16(), b1 = r.ReadInt16(), b2 = r.ReadInt16(), b3 = r.ReadInt16();
                    float w0 = r.ReadSingle(), w1 = r.ReadSingle(), w2 = r.ReadSingle(), w3 = r.ReadSingle();
                    float sum = w0 + w1 + w2 + w3; if (sum < 1e-5f) { w0 = 1f; sum = 1f; }
                    bw[i] = new BoneWeight
                    {
                        boneIndex0 = Mathf.Clamp(b0, 0, nb - 1), boneIndex1 = Mathf.Clamp(b1, 0, nb - 1), boneIndex2 = Mathf.Clamp(b2, 0, nb - 1), boneIndex3 = Mathf.Clamp(b3, 0, nb - 1),
                        weight0 = w0 / sum, weight1 = w1 / sum, weight2 = w2 / sum, weight3 = w3 / sum
                    };
                }
                // a zero or broken normal turns into NaN in the shader (a white bloom blob): rebuild them if any is bad
                bool badNormals = false;
                for (int i = 0; i < nv && !badNormals; i++) { float l = nrm[i].sqrMagnitude; if (!(l > 0.25f && l < 4f)) badNormals = true; else nrm[i] /= Mathf.Sqrt(l); }
                var mesh = new Mesh { name = "Fauna_" + id, indexFormat = nv > 65000 ? IndexFormat.UInt32 : IndexFormat.UInt16 };
                mesh.vertices = pos; mesh.uv = uv; mesh.boneWeights = bw;
                if (!badNormals) mesh.normals = nrm;
                mesh.subMeshCount = ns;
                m.mats = new Material[ns];
                if (tpl == null) tpl = Resources.Load<Material>("Generated/Mat_PBR");
                for (int s = 0; s < ns; s++)
                {
                    string tex = Str(r);
                    var col = new Color(r.ReadSingle(), r.ReadSingle(), r.ReadSingle(), r.ReadSingle());
                    float smooth = r.ReadSingle();
                    int ni = r.ReadInt32();
                    var idx = new int[ni];
                    for (int k = 0; k < ni; k++) idx[k] = r.ReadInt32();
                    mesh.SetTriangles(idx, s, false);
                    m.mats[s] = MakeMat(id + "_" + s, tex, col, smooth);
                }
                var bind = new Matrix4x4[nb];
                for (int i = 0; i < nb; i++) bind[i] = Matrix4x4.TRS(m.restPos[i], m.restRot[i], Vector3.one).inverse;
                mesh.bindposes = bind;
                if (badNormals) { mesh.RecalculateNormals(); Debug.LogWarning("[Fauna] " + id + ": normais inválidas no arquivo, recalculadas"); }
                mesh.RecalculateBounds();
                mesh.RecalculateTangents();
                m.mesh = mesh;
                m.bounds = mesh.bounds;
                for (int c = 0; c < nc; c++)
                {
                    var clip = new FaunaClip { name = Str(r), fps = r.ReadSingle(), frames = r.ReadInt32() };
                    clip.loop = r.ReadByte() != 0;
                    clip.bones = nb;
                    clip.data = new float[clip.frames * nb * 7];
                    for (int k = 0; k < clip.data.Length; k++) clip.data[k] = r.ReadSingle();
                    if (clip.fps <= 0f) clip.fps = 24f;
                    m.clips[clip.name] = clip;
                }
                return m;
            }
        }

        static Quaternion Norm(Quaternion q)
        {
            float n = Mathf.Sqrt(q.x * q.x + q.y * q.y + q.z * q.z + q.w * q.w);
            return n < 1e-6f ? Quaternion.identity : new Quaternion(q.x / n, q.y / n, q.z / n, q.w / n);
        }

        static Material MakeMat(string name, string tex, Color col, float smooth)
        {
            Material m = tpl != null ? new Material(tpl) : new Material(Shader.Find("Universal Render Pipeline/Lit"));
            m.name = "Fauna_" + name;
            var t = string.IsNullOrEmpty(tex) ? null : Resources.Load<Texture2D>("Fauna/" + tex);
            if (t == null && !string.IsNullOrEmpty(tex))
            {
                var any = Resources.Load("Fauna/" + tex);
                Debug.LogWarning("[Fauna] textura Fauna/" + tex + " não é Texture2D (" + (any != null ? any.GetType().Name : "ausente") + ")");
            }
            m.SetTexture("_BaseMap", t != null ? (Texture)t : Texture2D.whiteTexture);
            m.SetColor("_BaseColor", new Color(col.r, col.g, col.b, 1f));
            // fur is matte, never metallic. The keywords stay as the template has them (_NORMALMAP, _METALLICSPECGLOSSMAP,
            // _OCCLUSIONMAP): a material with them off needs a shader variant the build strips, and the animal then
            // renders untextured white. Same recipe as PH: a flat normal map and a tiny mask (R metal 0, G occlusion 1,
            // A smoothness) instead of the template's white map (which made the whole animal metal).
            var nrm = string.IsNullOrEmpty(tex) ? null : Resources.Load<Texture2D>("Fauna/" + tex + "_n");
            if (m.HasProperty("_BumpMap")) { m.SetTexture("_BumpMap", nrm != null ? nrm : Texture2D.normalTexture); m.SetFloat("_BumpScale", 1f); }
            m.EnableKeyword("_NORMALMAP");
            m.SetTexture("_MetallicGlossMap", Mask(smooth > 0.6f ? 0.7f : 0.15f));
            m.SetTexture("_OcclusionMap", Mask(smooth > 0.6f ? 0.7f : 0.15f));
            if (tex.StartsWith("horse2"))
            {
                m.SetTexture("_MetallicGlossMap", Mask(smooth)); m.SetTexture("_OcclusionMap", Mask(smooth));
                if (m.HasProperty("_Cull")) m.SetFloat("_Cull", tex == "horse2_coat" ? 2f : 0f);   // locks of hair and tack are sheets
            }
            m.SetFloat("_Smoothness", 0.85f);
            m.SetFloat("_OcclusionStrength", 1f);
            m.SetFloat("_Metallic", 0f);
            m.EnableKeyword("_METALLICSPECGLOSSMAP");
            m.EnableKeyword("_OCCLUSIONMAP");
            m.DisableKeyword("_EMISSION");
            return m;
        }

        static readonly Dictionary<float, Texture2D> masks = new Dictionary<float, Texture2D>();

        /// <summary>2×2 linear mask: no metal, full occlusion, the given smoothness in alpha.</summary>
        static Texture2D Mask(float smooth)
        {
            if (masks.TryGetValue(smooth, out var t) && t != null) return t;
            t = new Texture2D(2, 2, TextureFormat.RGBA32, false, true) { name = "Fauna_mask_" + smooth };
            var px = new Color(0f, 1f, 0f, smooth);
            t.SetPixels(new[] { px, px, px, px }); t.Apply(false, true);
            masks[smooth] = t;
            return t;
        }

        /// <summary>A rigged instance under <paramref name="parent"/>: bones are flat children of the model root.</summary>
        public FaunaRig Spawn(Transform parent, string name)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var model = new GameObject("Modelo");
            model.transform.SetParent(go.transform, false);
            var bones = new Transform[restPos.Length];
            for (int i = 0; i < bones.Length; i++)
            {
                var b = new GameObject(boneNames[i]).transform;
                b.SetParent(model.transform, false);
                b.localPosition = restPos[i]; b.localRotation = restRot[i];
                bones[i] = b;
            }
            var meshGo = new GameObject("Pele");
            meshGo.transform.SetParent(model.transform, false);
            var smr = meshGo.AddComponent<SkinnedMeshRenderer>();
            smr.sharedMesh = mesh; smr.bones = bones; smr.rootBone = model.transform;
            smr.sharedMaterials = mats;
            smr.updateWhenOffscreen = false;
            var b2 = bounds; b2.Expand(new Vector3(0.6f, 0.4f, 0.6f));
            smr.localBounds = b2;
            smr.shadowCastingMode = ShadowCastingMode.On;
            smr.skinnedMotionVectors = false;
            smr.quality = id == "horse2" || id == "cow" ? SkinQuality.Bone4 : SkinQuality.Bone2;
            var rig = go.AddComponent<FaunaRig>();
            rig.Init(this, bones, smr);
            return rig;
        }
    }

    public class FaunaClip
    {
        public string name; public float fps; public int frames; public bool loop; public int bones;
        public float[] data;
        public float Length => frames / fps;

        /// <summary>Bone b's pose at time t (seconds; wraps if looping, holds the last frame otherwise).</summary>
        public void Sample(float t, int b, out Vector3 p, out Quaternion q)
        {
            float f = t * fps;
            int f0, f1; float k;
            if (frames <= 1) { f0 = f1 = 0; k = 0f; }
            else if (loop)
            {
                f = Mathf.Repeat(f, frames);
                f0 = (int)f; f1 = (f0 + 1) % frames; k = f - f0;
            }
            else
            {
                f = Mathf.Clamp(f, 0f, frames - 1);
                f0 = (int)f; f1 = Mathf.Min(f0 + 1, frames - 1); k = f - f0;
            }
            int i0 = (f0 * bones + b) * 7, i1 = (f1 * bones + b) * 7;
            var d = data;
            p = new Vector3(Mathf.LerpUnclamped(d[i0], d[i1], k), Mathf.LerpUnclamped(d[i0 + 1], d[i1 + 1], k), Mathf.LerpUnclamped(d[i0 + 2], d[i1 + 2], k));
            var q0 = new Quaternion(d[i0 + 3], d[i0 + 4], d[i0 + 5], d[i0 + 6]);
            var q1 = new Quaternion(d[i1 + 3], d[i1 + 4], d[i1 + 5], d[i1 + 6]);
            q = Quaternion.Slerp(q0, q1, k);
        }
    }

    /// <summary>
    /// Plays an animal's baked clips with a short crossfade. Far or unseen animals are updated less often
    /// (and not at all when culled), so a herd costs little.
    /// </summary>
    public class FaunaRig : MonoBehaviour
    {
        public FaunaModel model; public Transform[] bones; public SkinnedMeshRenderer skin;
        FaunaClip cur, prev; float tCur, tPrev, fade = 1f, fadeLen = 0.25f;
        public float speed = 1f;
        /// <summary>Another component writes the bones (HorseMotion): the clips of this one stay off.</summary>
        public bool external;
        public string Current => cur != null ? cur.name : "";
        public float CurrentTime => tCur;
        public bool Finished => cur != null && !cur.loop && tCur >= cur.Length;
        float accum; int frameSkip; bool shadowOn = true, posed;

        public void Init(FaunaModel m, Transform[] b, SkinnedMeshRenderer s)
        {
            model = m; bones = b; skin = s;
            frameSkip = Random.Range(0, 3);
        }

        public bool Has(string clip) => model != null && model.clips.ContainsKey(clip);

        /// <summary>Starts a clip (no-op if it is already playing, unless restart). Randomises the phase of loops.</summary>
        public void Play(string clip, float fadeTime = 0.25f, bool restart = false, bool randomPhase = false)
        {
            if (model == null || !model.clips.TryGetValue(clip, out var c)) return;
            if (c == cur && !restart) return;
            prev = cur; tPrev = tCur;
            cur = c; tCur = randomPhase && c.loop ? Random.Range(0f, c.Length) : 0f;
            fadeLen = Mathf.Max(0.01f, fadeTime); fade = prev == null ? 1f : 0f;
        }

        void LateUpdate()
        {
            if (cur == null || external) return;
            float dt = Time.deltaTime * speed;
            tCur += dt; tPrev += dt; fade = Mathf.Min(1f, fade + dt / fadeLen);
            accum += Time.deltaTime;
            // budget: skip pose work when nobody sees it or it is far away
            if (skin != null && !skin.isVisible && posed && !HumanAnimator.LabLive) return;   // (the first pose always: never seen in the bind pose)
            var cam = Camera.main;
            float d = cam != null ? (cam.transform.position - transform.position).sqrMagnitude : 0f;
            int every = d > 120f * 120f ? 4 : d > 60f * 60f ? 2 : 1;
            // shadows only up close (a far animal's shadow is a few pixels but costs a full shadow pass draw)
            bool sh = d < 70f * 70f;
            if (sh != shadowOn) { shadowOn = sh; skin.shadowCastingMode = sh ? ShadowCastingMode.On : ShadowCastingMode.Off; }
            frameSkip++;
            if (posed && frameSkip % every != 0 && fade >= 1f) return;
            Apply();
        }

        public void Apply()
        {
            if (cur == null) return; posed = true;
            bool blend = prev != null && fade < 1f;
            for (int b = 0; b < bones.Length; b++)
            {
                cur.Sample(tCur, b, out var p, out var q);
                if (blend)
                {
                    prev.Sample(tPrev, b, out var p0, out var q0);
                    p = Vector3.LerpUnclamped(p0, p, fade); q = Quaternion.Slerp(q0, q, fade);
                }
                bones[b].localPosition = p; bones[b].localRotation = q;
            }
        }
    }
}
