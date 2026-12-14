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
        }

        static readonly Dictionary<string, Def> cache = new Dictionary<string, Def>();
        static readonly Dictionary<string, Texture2D> texCache = new Dictionary<string, Texture2D>();
        static Material tpl;
        public static bool Disabled;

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
                d.mats = new Material[ns];
                d.subVisibleFirstPerson = new bool[ns];
                if (tpl == null) tpl = Resources.Load<Material>("Generated/Mat_PBR");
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
                    d.mats[s] = MakeMat(kind, tex, ntex, mtex, col, smooth, metal, flags, emis);
                    d.subVisibleFirstPerson[s] = kind == "body";
                }
                var bind = new Matrix4x4[nb];
                for (int i = 0; i < nb; i++) bind[i] = Matrix4x4.Translate(-d.heads[i]);
                mesh.bindposes = bind;
                mesh.RecalculateBounds();
                mesh.RecalculateTangents();
                d.mesh = mesh;
                return d;
            }
        }

        static Material MakeMat(string kind, string tex, string ntex, string mtex, Color col, float smooth, float metal, byte flags, Color emis)
        {
            Material m = tpl != null ? new Material(tpl) : new Material(Shader.Find("Universal Render Pipeline/Lit"));
            m.name = "Human_" + kind;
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
                m.SetFloat("_Smoothness", kind == "body" ? 0.45f : 0.6f); m.SetFloat("_OcclusionStrength", 1f); m.SetFloat("_Metallic", 0f);   // smoothness is also the fallback if the mask variant is stripped
                m.EnableKeyword("_METALLICSPECGLOSSMAP"); m.EnableKeyword("_OCCLUSIONMAP");
            }
            else
            {
                m.SetTexture("_MetallicGlossMap", null); m.DisableKeyword("_METALLICSPECGLOSSMAP"); m.DisableKeyword("_OCCLUSIONMAP");
                m.SetFloat("_Smoothness", smooth); m.SetFloat("_Metallic", metal);
            }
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
    /// overlays (talk, aim, attack, death), with procedural head look, jaw while talking and hit flinches.
    /// </summary>
    [RequireComponent(typeof(HumanBody))]
    public class HumanAnimator : MonoBehaviour
    {
        public HumanBody body;
        public string idleClip = "idle", walkClip = "walk", runClip = "run";
        public float walkScale = 1f, runScale = 1f;      // playback multipliers
        public Transform mover;                          // transform whose motion drives locomotion (defaults to parent)
        public float speedOverride = -1f;
        public bool talking, aiming, crouched, scared;
        public Transform lookTarget; public float lookWeight;
        public float leanForward;                        // extra spine bend (creatures)
        public float headTwitch;                         // 0..1 erratic head motion (possessed)

        HumanClip idle, walk, run, talk, aim, attack, die, kneel, scaredClip;
        float tIdle, tWalk, tRun, tTalk, tAim, tKneel, tScared, attackT = -1f, attackLen = 1f, dieT = -1f;
        float wTalk, wAim, wKneel, wScared, wAttack, wDie;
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
            int sp = body.Index("spine03");
            for (int i = 0; i < n; i++)
            {
                string nm = body.bones[i].name;
                upper[i] = nm.StartsWith("spine0") && nm != "spine05" || nm.StartsWith("neck") || nm == "head" || nm.StartsWith("clavicle") || nm.StartsWith("shoulder") ||
                           nm.StartsWith("upperarm") || nm.StartsWith("lowerarm") || nm.StartsWith("wrist") || nm.StartsWith("finger") || nm.StartsWith("metacarpal");
            }
            eyeLI = body.Index("eye.L"); eyeRI = body.Index("eye.R"); seed = UnityEngine.Random.value * 100f;
            jawI = body.Index("jaw"); headI = body.Index("head"); neckI = body.Index("neck01"); spineI = sp; chestI = body.Index("spine01");
            tIdle = UnityEngine.Random.value * 10f; tTalk = UnityEngine.Random.value * 10f; tWalk = UnityEngine.Random.value;
        }

        public void Load()
        {
            idle = HumanClip.Get(idleClip); walk = HumanClip.Get(walkClip); run = HumanClip.Get(runClip);
            talk = HumanClip.Get(UnityEngine.Random.value < 0.5f ? "talk" : "talk2"); aim = HumanClip.Get("aim"); attack = HumanClip.Get("attack"); die = HumanClip.Get("die");
            kneel = HumanClip.Get("kneel"); scaredClip = HumanClip.Get("scared");
        }

        public void SetClips(string idleName, string walkName, string runName)
        {
            idleClip = idleName; walkClip = walkName; runClip = runName;
            if (pose != null) Load();
        }

        public void Hurt(Vector3 dirLocal) { hurtT = 1f; hurtAxis = new Vector3(dirLocal.z, 0, -dirLocal.x); if (hurtAxis.sqrMagnitude < 0.01f) hurtAxis = Vector3.right; }
        public void Die() { if (dieT < 0f) dieT = 0f; }
        public bool Dead => dieT >= 0f;

        /// <summary>Drive the attack clip by normalised phase (0..1); pass 0 when not attacking.</summary>
        public void AttackPhase(float p)
        {
            if (p > 0f) { attackT = p; }
            else attackT = -1f;
        }

        void LateUpdate()
        {
            float dt = Time.deltaTime;
            if (body == null || idle == null || pose == null) return;
            bool worldPaused = dt <= 0f;
            if (worldPaused && talking) dt = Time.unscaledDeltaTime;   // dialogue pauses the world, not the speaker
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

            // cheap LOD: far or invisible characters update less often
            accDt += dt;
            var cam = Camera.main;
            float dist = cam != null ? (cam.transform.position - p).magnitude : 0f;
            int every = body.smr != null && !body.smr.isVisible ? 8 : (dist > 60f ? 4 : dist > 30f ? 2 : 1);
            if (!posed) every = 1;
            if (dieT >= 0f && dieT > 4f) every = Mathf.Max(every, 6);
            if (++frameSkip < every) return;
            frameSkip = 0; dt = accDt; accDt = 0f;
            Evaluate(dt);
        }

        void Evaluate(float dt)
        {
            posed = true;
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
                nw += dt * rate;
                tWalk = nw * walk.Length; tRun = nw * run.Length;
            }

            // overlay weights
            float k = 1f - Mathf.Exp(-dt * 6f);
            wTalk = Mathf.Lerp(wTalk, talking && speed < 0.3f ? 1f : 0f, k);
            wAim = Mathf.Lerp(wAim, aiming ? 1f : 0f, 1f - Mathf.Exp(-dt * 10f));
            wKneel = Mathf.Lerp(wKneel, crouched ? 1f : 0f, k);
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
            if (headTwitch > 0f && headI >= 0 && dieT < 0f)
            {
                twitchClock -= dt;
                if (twitchClock <= 0f)
                {
                    twitchClock = UnityEngine.Random.Range(0.1f, 1.4f);
                    twitchTarget = UnityEngine.Random.value < headTwitch * 0.6f ? new Vector3(UnityEngine.Random.Range(-15f, 15f), UnityEngine.Random.Range(-30f, 30f), UnityEngine.Random.Range(-30f, 30f)) : Vector3.zero;
                }
                twitch = Vector3.Lerp(twitch, twitchTarget, 1f - Mathf.Exp(-dt * 20f));
                pose[headI] = pose[headI] * Quaternion.Euler(twitch);
            }

            // apply
            var bones = body.bones;
            for (int i = 0; i < n; i++) bones[i].localRotation = pose[i];
            bones[rootI].localPosition = body.restPos[rootI] + ro * body.hipHeight;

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
                if (talking) { talkPhase += dt * 9f; open = Mathf.Max(0f, Mathf.Sin(talkPhase) * Mathf.Sin(talkPhase * 0.37f + 1f)) * 9f; }
                bones[jawI].localRotation = Quaternion.Euler(open, 0, 0);
            }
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
