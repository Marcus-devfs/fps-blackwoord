using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace TheLastCounty
{
    /// <summary>Pooled particle effects, decals, tracers and flashes.</summary>
    public class FX : MonoBehaviour
    {
        public static FX I;
        ParticleSystem dust, sparks, blood, smoke, embers, splinters;
        readonly List<Transform> decals = new List<Transform>();
        int decalIdx;
        Material holeMat, bloodMat, tracerMat;
        public Texture2D softDot, smokeTex, flashTex;
        readonly List<Light> flashLights = new List<Light>();

        public void Init()
        {
            I = this;
            softDot = ProceduralTextures.SoftDot();
            smokeTex = ProceduralTextures.Smoke(5);
            flashTex = ProceduralTextures.MuzzleFlash();
            var dotAlpha = Mats.ParticleAlpha(softDot, Color.white);
            var dotAdd = Mats.ParticleAdditive(softDot, Color.white);
            var smokeMat = Mats.ParticleAlpha(smokeTex, Color.white);
            tracerMat = Mats.ParticleAdditive(softDot, new Color(0.62f, 0.5f, 0.34f, 0.5f));

            dust = MakeSystem("Dust", smokeMat, 0.6f, 1.2f, ParticleSystemRenderMode.Billboard);
            sparks = MakeSystem("Sparks", dotAdd, 0.2f, 0.4f, ParticleSystemRenderMode.Stretch);
            blood = MakeSystem("Blood", dotAlpha, 0.5f, 0.9f, ParticleSystemRenderMode.Billboard);
            smoke = MakeSystem("Smoke", smokeMat, 2f, 4f, ParticleSystemRenderMode.Billboard);
            embers = MakeSystem("Embers", dotAdd, 1f, 2.5f, ParticleSystemRenderMode.Billboard);
            splinters = MakeSystem("Splinters", dotAlpha, 0.5f, 0.8f, ParticleSystemRenderMode.Stretch);
            SetGravity(sparks, 1.2f); SetGravity(blood, 1.5f); SetGravity(splinters, 1.8f); SetGravity(dust, -0.03f); SetGravity(smoke, -0.05f); SetGravity(embers, -0.15f);

            holeMat = Mats.Cutout(ProceduralTextures.BulletHole(), Color.white, 0.3f);
            var splat = ProceduralTextures.BloodSplat(3);
            bloodMat = Mats.Cutout(splat, new Color(0.35f, 0.02f, 0.02f), 0.4f, 0.6f);
            for (int i = 0; i < 3; i++)
            {
                var lgo = new GameObject("FlashLight" + i);
                lgo.transform.SetParent(transform, false);
                var l = lgo.AddComponent<Light>();
                l.type = LightType.Point; l.range = 12f; l.color = new Color(1f, 0.7f, 0.4f); l.intensity = 0f; l.enabled = false;
                l.shadows = LightShadows.None;
                flashLights.Add(l);
            }
        }

        ParticleSystem MakeSystem(string name, Material mat, float lifeMin, float lifeMax, ParticleSystemRenderMode mode)
        {
            var go = new GameObject(name);
            go.transform.SetParent(transform, false);
            var ps = go.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = ps.main;
            main.loop = true; main.playOnAwake = false; main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.maxParticles = 2000;
            main.startLifetime = new ParticleSystem.MinMaxCurve(lifeMin, lifeMax);
            main.startSpeed = 0f;
            var em = ps.emission; em.enabled = false;
            var sh = ps.shape; sh.enabled = false;
            var col = ps.colorOverLifetime; col.enabled = true;
            var g = new Gradient();
            g.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                      new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(0.8f, 0.6f), new GradientAlphaKey(0f, 1f) });
            col.color = new ParticleSystem.MinMaxGradient(g);
            var sol = ps.sizeOverLifetime; sol.enabled = true;
            sol.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0f, 0.6f, 1f, 1.4f));
            var r = go.GetComponent<ParticleSystemRenderer>();
            r.sharedMaterial = mat; r.renderMode = mode;
            r.shadowCastingMode = ShadowCastingMode.Off; r.receiveShadows = false;
            if (mode == ParticleSystemRenderMode.Stretch) { r.velocityScale = 0.04f; r.lengthScale = 1.5f; }
            ps.Play();
            return ps;
        }

        static void SetGravity(ParticleSystem ps, float g) { var m = ps.main; m.gravityModifier = g; }

        static void Emit(ParticleSystem ps, Vector3 pos, Vector3 dir, float spread, float speedMin, float speedMax, float sizeMin, float sizeMax, Color c, int count, float life = -1f)
        {
            if (ps == null) return;
            var ep = new ParticleSystem.EmitParams();
            for (int i = 0; i < count; i++)
            {
                Vector3 d = (dir + Random.insideUnitSphere * spread).normalized;
                ep.position = pos;
                ep.velocity = d * Random.Range(speedMin, speedMax);
                ep.startSize = Random.Range(sizeMin, sizeMax);
                ep.startColor = c;
                if (life > 0f) ep.startLifetime = life * Random.Range(0.7f, 1.3f);
                ep.rotation = Random.Range(0f, 360f);
                ps.Emit(ep, 1);
            }
        }

        // ------------------------------------------------------------------ public api

        public static void Impact(Vector3 pos, Vector3 normal, Surface s, Collider col)
        {
            if (I == null) return;
            var sb = SoundBank.I;
            switch (s)
            {
                case Surface.Flesh:
                    // a short dark mist off the cloth and a few small drops; no red balls
                    Emit(I.dust, pos, normal, 0.35f, 0.4f, 1.3f, 0.10f, 0.24f, new Color(0.30f, 0.025f, 0.02f, 0.55f), 4, 0.28f);
                    Emit(I.blood, pos, normal, 0.55f, 1.2f, 3.6f, 0.012f, 0.035f, new Color(0.32f, 0.01f, 0.01f, 1f), 12, 0.6f);
                    Emit(I.blood, pos, -normal + Vector3.up * 0.2f, 0.4f, 1.5f, 4.2f, 0.012f, 0.03f, new Color(0.32f, 0.01f, 0.01f, 1f), 7, 0.6f);
                    AudioManager.At(AudioManager.Pick(sb.ImpactFlesh), pos, 0.9f);
                    I.BodySplat(pos, normal, I.bloodMat, 0.32f, col);
                    return;
                case Surface.Metal:
                    Emit(I.sparks, pos, normal, 0.5f, 3f, 9f, 0.02f, 0.05f, new Color(1f, 0.7f, 0.3f, 1f), 14);
                    AudioManager.At(AudioManager.Pick(sb.ImpactMetal), pos, 0.9f);
                    if (Random.value < 0.4f) AudioManager.At(sb.Ricochet(), pos, 0.5f, 0.12f, 2f, 45f);
                    break;
                case Surface.Wood:
                case Surface.Hay:
                    Emit(I.splinters, pos, normal, 0.5f, 2f, 5f, 0.02f, 0.05f, new Color(0.45f, 0.33f, 0.2f, 1f), 10);
                    Emit(I.dust, pos, normal, 0.3f, 0.3f, 1f, 0.2f, 0.45f, new Color(0.5f, 0.42f, 0.32f, 0.5f), 3);
                    AudioManager.At(AudioManager.Pick(sb.ImpactWood), pos, 0.9f);
                    break;
                case Surface.Concrete:
                    Emit(I.dust, pos, normal, 0.35f, 0.4f, 1.5f, 0.2f, 0.5f, new Color(0.6f, 0.58f, 0.55f, 0.6f), 5);
                    Emit(I.sparks, pos, normal, 0.6f, 2f, 5f, 0.015f, 0.03f, new Color(1f, 0.8f, 0.5f, 1f), 3);
                    AudioManager.At(AudioManager.Pick(sb.ImpactConcrete), pos, 0.9f);
                    if (Random.value < 0.2f) AudioManager.At(sb.Ricochet(), pos, 0.4f, 0.12f, 2f, 40f);
                    break;
                default:
                    Emit(I.dust, pos, normal, 0.4f, 0.5f, 2f, 0.25f, 0.6f, new Color(0.36f, 0.29f, 0.2f, 0.65f), 6);
                    AudioManager.At(AudioManager.Pick(sb.ImpactDirt), pos, 0.9f);
                    break;
            }
            if (!(col is TerrainCollider) && OnSurface(col, ref pos, ref normal)) I.Decal(pos, normal, I.holeMat, 0.12f, col, false);
        }

        static readonly Dictionary<Mesh, (Vector3[] v, int[] t)> shells = new Dictionary<Mesh, (Vector3[], int[])>();
        /// <summary>Small objects collide as a plain box: the hole goes on the real surface behind that point, and where the bullet
        /// found only air (between the bars of a hand truck) there is no hole at all.</summary>
        static bool OnSurface(Collider col, ref Vector3 pos, ref Vector3 normal)
        {
            if (!(col is BoxCollider || col is CapsuleCollider) || col.bounds.size.sqrMagnitude > 16f) return true;
            float best = 2f; Vector3 bn = normal; bool any = false;
            foreach (var f in col.GetComponentsInChildren<MeshFilter>())
            {
                var m = f.sharedMesh; if (m == null || !m.isReadable || f.name == "Decal" || !f.TryGetComponent<MeshRenderer>(out var r) || !r.enabled) continue;
                if (!shells.TryGetValue(m, out var s)) { if (m.vertexCount > 40000) return true; if (shells.Count > 60) shells.Clear(); shells[m] = s = (m.vertices, m.triangles); }
                any = true; var tf = f.transform; Vector3 o = tf.InverseTransformPoint(pos + normal * 0.03f), d = tf.InverseTransformVector(-normal);   // not normalized: distances stay in metres
                for (int i = 0; i + 2 < s.t.Length; i += 3)
                {
                    Vector3 a = s.v[s.t[i]], e1 = s.v[s.t[i + 1]] - a, e2 = s.v[s.t[i + 2]] - a, p = Vector3.Cross(d, e2); float det = Vector3.Dot(e1, p);
                    if (Mathf.Abs(det) < 1e-12f) continue;
                    Vector3 q = o - a; float u = Vector3.Dot(q, p) / det; if (u < 0f || u > 1f) continue;
                    Vector3 w = Vector3.Cross(q, e1); float v = Vector3.Dot(d, w) / det; if (v < 0f || u + v > 1f) continue;
                    float t = Vector3.Dot(e2, w) / det; if (t < 0f || t >= best) continue;
                    best = t; bn = tf.TransformDirection(Vector3.Cross(e1, e2)).normalized;
                }
            }
            if (!any) return true;
            if (best >= 2f) return false;
            pos += normal * (0.03f - best); normal = Vector3.Dot(bn, normal) < 0f ? -bn : bn; return true;
        }

        /// <summary>
        /// A hit on a body: a flat decal cannot sit on a person (it hung in the air on the hit capsule as a dark disc),
        /// so the blood lands where it would really go, on the wall or ground just behind the body, if one is close.
        /// </summary>
        void BodySplat(Vector3 pos, Vector3 normal, Material mat, float size, Collider col)
        {
            bool body = col != null && (col.GetComponentInParent<IDamageable>() != null || col.GetComponentInParent<NpcCharacter>() != null
                || col is CapsuleCollider || col is CharacterController);
            if (!body) { Decal(pos, normal, mat, size * 1.5f, col, true); return; }
            Vector3 dir = (-normal + Vector3.down * 0.35f).normalized;
            Transform skip = col.attachedRigidbody != null ? col.attachedRigidbody.transform : col.transform.root;
            RaycastHit best = default; float bd = float.MaxValue;
            foreach (var h in Physics.RaycastAll(pos, dir, 2.5f, ~0, QueryTriggerInteraction.Ignore))
            {
                if (h.collider == null || h.distance >= bd || h.collider.transform.IsChildOf(skip) || h.collider.GetComponentInParent<IDamageable>() != null
                    || h.collider.GetComponentInParent<NpcCharacter>() != null) continue;
                best = h; bd = h.distance;
            }
            if (bd < float.MaxValue) Decal(best.point, best.normal, mat, size, best.collider, true);
        }

        /// <summary>Blood that spreads slowly under a body once it has stopped.</summary>
        public static void BloodPool(Vector3 at)
        {
            if (I == null || !Physics.Raycast(at + Vector3.up * 0.3f, Vector3.down, out var h, 1.6f, Layers.ShootMask & ~(1 << EnemyBase.EnemyLayer), QueryTriggerInteraction.Ignore) || h.normal.y < 0.7f) return;
            I.Decal(h.point, h.normal, I.bloodMat, 0.6f, h.collider, true);
            var t = I.decals[I.decals.Count < 80 ? I.decals.Count - 1 : (I.decalIdx + I.decals.Count - 1) % I.decals.Count];
            I.StartCoroutine(I.Spread(t));
        }
        System.Collections.IEnumerator Spread(Transform t)
        {
            Vector3 full = t.localScale, at = t.position; float k = 0f;
            while (k < 1f && t != null && (t.position - at).sqrMagnitude < 0.0001f) { k = Mathf.Min(1f, k + Time.deltaTime / 9f); t.localScale = full * Mathf.Lerp(0.3f, 1f, 1f - (1f - k) * (1f - k)); yield return null; }
        }

        void Decal(Vector3 pos, Vector3 normal, Material mat, float size, Collider col, bool randomScale)
        {
            Transform t;
            if (decals.Count < 80)
            {
                var go = new GameObject("Decal");
                go.AddComponent<MeshFilter>().sharedMesh = Prim.Get(PrimitiveType.Quad);
                var mr = go.AddComponent<MeshRenderer>();
                mr.shadowCastingMode = ShadowCastingMode.Off;
                t = go.transform; decals.Add(t);
            }
            else { t = decals[decalIdx]; decalIdx = (decalIdx + 1) % decals.Count; }
            t.GetComponent<MeshRenderer>().sharedMaterial = mat;
            t.SetParent(null);
            t.position = pos + normal * 0.012f;
            t.rotation = Quaternion.LookRotation(-normal) * Quaternion.Euler(0, 0, Random.Range(0f, 360f));
            t.localScale = Vector3.one * size * (randomScale ? Random.Range(0.7f, 1.6f) : Random.Range(0.85f, 1.15f));
            // follow moving objects (doors, enemies) but avoid inheriting non-uniform scale
            if (col != null && !(col is TerrainCollider) && col.attachedRigidbody == null && col.transform.lossyScale == Vector3.one) t.SetParent(col.transform, true);
            t.gameObject.SetActive(true);
        }

        public static void Smoke(Vector3 pos, Vector3 dir, int count, Color c, float size = 0.4f)
        {
            if (I == null) return;
            Emit(I.smoke, pos, dir, 0.4f, 0.2f, 0.8f, size * 0.6f, size * 1.4f, c, count);
        }

        public static void Embers(Vector3 pos, int count, float spread = 0.3f)
        {
            if (I == null) return;
            Emit(I.embers, pos + Random.insideUnitSphere * spread, Vector3.up, 0.5f, 0.5f, 2f, 0.03f, 0.08f, new Color(1f, 0.5f, 0.15f, 1f), count);
        }

        public static void Flash(Vector3 pos, float intensity = 7f, float duration = 0.06f)
        {
            if (I == null) return;
            I.StartCoroutine(I.FlashRoutine(pos, intensity, duration));
        }

        System.Collections.IEnumerator FlashRoutine(Vector3 pos, float intensity, float duration)
        {
            Light l = null;
            foreach (var fl in flashLights) if (!fl.enabled) { l = fl; break; }
            if (l == null) l = flashLights[0];
            l.transform.position = pos; l.enabled = true;
            float t = 0f;
            while (t < duration)
            {
                l.intensity = intensity * (1f - t / duration);
                t += Time.deltaTime; yield return null;
            }
            l.enabled = false;
        }

        public static void Tracer(Vector3 from, Vector3 to)
        {
            if (I == null) return;
            I.StartCoroutine(I.TracerRoutine(from, to));
        }

        System.Collections.IEnumerator TracerRoutine(Vector3 from, Vector3 to)
        {
            var go = new GameObject("Tracer");
            var lr = go.AddComponent<LineRenderer>();
            lr.sharedMaterial = tracerMat;
            lr.positionCount = 2;
            lr.startWidth = 0.004f; lr.endWidth = 0.014f;
            lr.shadowCastingMode = ShadowCastingMode.Off;
            float t = 0f, len = Vector3.Distance(from, to);
            Vector3 dir = (to - from).normalized;
            float life = Mathf.Clamp(len / 380f, 0.03f, 0.12f);   // a glint that crosses the air, not a beam of light
            while (t < life)
            {
                float a = t / life;
                lr.SetPosition(0, from + dir * len * a);
                lr.SetPosition(1, from + dir * Mathf.Min(len, len * a + 2.2f));
                t += Time.deltaTime; yield return null;
            }
            Destroy(go);
        }

        /// <summary>Muzzle flash quad for enemy weapons.</summary>
        public static void WorldMuzzle(Vector3 pos, Vector3 dir, NpcGun kind = NpcGun.Pistol)
        {
            if (I == null) return;
            bool big = kind == NpcGun.Shotgun || kind == NpcGun.Rifle;
            MuzzleBlast.InWorld(I.transform, pos, dir, big ? 0.34f : 0.22f, big ? 0.55f : 0.32f);
            Flash(pos + dir * 0.45f, big ? 3f : 2f, 0.05f);
            Emit(I.smoke, pos + dir * 0.08f, dir, 0.25f, 0.5f, 1.4f, 0.07f, 0.16f, new Color(0.72f, 0.72f, 0.74f, 0.22f), big ? 3 : 2, 0.9f);
        }

        /// <summary>Creates a looping fire effect (flames + embers + smoke + flickering light + sound).</summary>
        public static GameObject Fire(Transform parent, Vector3 worldPos, float scale, bool withSound = true)
        {
            var root = new GameObject("Fire");
            root.transform.SetParent(parent, true);
            root.transform.position = worldPos;
            // tongues of flame (Tools/world/make_flame.py: 16 frames), not soft dots
            var sheet = Resources.Load<Texture2D>("World/Tex/fx_flame"); bool tongues = sheet != null;
            var flameMat = tongues ? Mats.ParticleAdditive(sheet, Color.white) : Mats.ParticleAdditive(I.softDot, new Color(1f, 0.55f, 0.18f, 1f));
            var ps = root.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = ps.main; main.loop = true; main.startLifetime = new ParticleSystem.MinMaxCurve(0.5f, 1.0f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(0.8f * scale, 1.8f * scale);
            main.startSize = new ParticleSystem.MinMaxCurve(0.35f * scale, 0.8f * scale);
            main.startColor = new ParticleSystem.MinMaxGradient(new Color(1f, 0.6f, 0.2f), new Color(1f, 0.35f, 0.08f));
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.maxParticles = 300;
            var em = ps.emission; em.rateOverTime = 45f * scale;
            var sh = ps.shape; sh.shapeType = ParticleSystemShapeType.Cone; sh.angle = 8f; sh.radius = 0.35f * scale; sh.rotation = new Vector3(-90, 0, 0);
            var col = ps.colorOverLifetime; col.enabled = true;
            var g = new Gradient();
            g.SetKeys(new[] { new GradientColorKey(new Color(1f, 0.9f, 0.6f), 0f), new GradientColorKey(new Color(1f, 0.4f, 0.1f), 0.5f), new GradientColorKey(new Color(0.4f, 0.1f, 0.05f), 1f) },
                new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, 0.15f), new GradientAlphaKey(0f, 1f) });
            col.color = new ParticleSystem.MinMaxGradient(g);
            var sol = ps.sizeOverLifetime; sol.enabled = true; sol.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0, 1f, 1, 0.3f));
            var r = root.GetComponent<ParticleSystemRenderer>(); r.sharedMaterial = flameMat; r.shadowCastingMode = ShadowCastingMode.Off;
            if (tongues)
            {
                main.startLifetime = new ParticleSystem.MinMaxCurve(0.55f, 1.05f); main.startSpeed = new ParticleSystem.MinMaxCurve(0.25f * scale, 0.7f * scale);
                main.startSize3D = true; main.startSizeX = new ParticleSystem.MinMaxCurve(0.7f * scale, 1.25f * scale); main.startSizeY = new ParticleSystem.MinMaxCurve(1.1f * scale, 2f * scale); main.startSizeZ = 1f;
                main.startColor = new ParticleSystem.MinMaxGradient(new Color(1f, 0.92f, 0.85f), new Color(1f, 0.72f, 0.55f)); em.rateOverTime = 15f; sh.radius = 0.3f * scale;
                var tsa = ps.textureSheetAnimation; tsa.enabled = true; tsa.numTilesX = tsa.numTilesY = 4; tsa.animation = ParticleSystemAnimationType.WholeSheet; tsa.startFrame = new ParticleSystem.MinMaxCurve(0f, 0.99f); tsa.frameOverTime = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0f, 0f, 1f, 0.99f));
                g.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(new Color(1f, 0.8f, 0.65f), 0.6f), new GradientColorKey(new Color(1f, 0.45f, 0.25f), 1f) }, new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(0.75f, 0.2f), new GradientAlphaKey(0.6f, 0.6f), new GradientAlphaKey(0f, 1f) });
                col.color = new ParticleSystem.MinMaxGradient(g); sol.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0f, 0.7f, 1f, 1f)); r.alignment = ParticleSystemRenderSpace.View; r.renderMode = ParticleSystemRenderMode.VerticalBillboard; r.pivot = new Vector3(0f, 0.38f, 0f);
            }
            ps.Play();

            var lgo = new GameObject("FireLight");
            lgo.transform.SetParent(root.transform, false);
            lgo.transform.localPosition = Vector3.up * 0.8f * scale;
            var l = lgo.AddComponent<Light>();
            l.type = LightType.Point; l.color = new Color(1f, 0.55f, 0.2f); l.range = 9f * scale; l.intensity = 3f * scale;
            l.shadows = LightShadows.None;
            var fl = lgo.AddComponent<LightFlicker>(); fl.strength = 0.35f;
            root.AddComponent<FireEmbers>().scale = scale;
            if (withSound && SoundBank.I != null)
            {
                var a = root.AddComponent<AudioSource>();
                a.clip = SoundBank.I.FireLoop; a.loop = true; a.spatialBlend = 1f; a.minDistance = 1.5f * scale; a.maxDistance = 20f; a.volume = 0.7f;
                a.Play();
            }
            return root;
        }
    }

    public class FireEmbers : MonoBehaviour
    {
        public float scale = 1f; float t;
        void Update()
        {
            t -= Time.deltaTime;
            if (t <= 0f) { t = 0.15f; FX.Embers(transform.position + Vector3.up * 0.5f * scale, 1, 0.3f * scale); if (Random.value < 0.3f) FX.Smoke(transform.position + Vector3.up * 1.4f * scale, Vector3.up, 1, new Color(0.15f, 0.14f, 0.13f, 0.35f), 0.8f * scale); }
        }
    }
}
