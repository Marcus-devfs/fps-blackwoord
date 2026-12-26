using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace TheLastCounty
{
    /// <summary>Firearm carried by an armed man. Same numbering as <see cref="WeaponCatalog"/>.</summary>
    public enum NpcGun { None = -1, Pistol = 0, Shotgun = 1, Rifle = 2 }

    /// <summary>
    /// World copies of the player's own three guns, so the men carry the same .45, double barrel and .30-06
    /// (the local 4K pistol/rifle when the Editor has them, the Poly Haven models otherwise) with the grip
    /// targets that the hands lab already fitted to the MakeHuman hand: GripR, GripL, MagGrab, SlideGrab,
    /// the bolt knob wrist and the loading port.
    /// </summary>
    public static class NpcGuns
    {
        static Transform holder;
        static readonly GameObject[] templates = new GameObject[3];
        public static string LastReport = "";

        public static GameObject Template(NpcGun kind)
        {
            int k = (int)kind;
            if (k < 0 || k >= templates.Length) return null;
            if (templates[k] != null) return templates[k];
            if (holder == null)
            {
                var h = new GameObject("NpcGunTemplates");
                h.SetActive(false);
                holder = h.transform;
            }
            var build = new GameObject("NpcGunBuild_" + kind);
            build.SetActive(false);   // the weapon scripts never run: they only build their model
            Transform gun = null;
            try
            {
                if (kind == NpcGun.Pistol) build.AddComponent<Pistol>().Init(null, build.transform);
                else build.AddComponent<LongGun>().Init(null, kind == NpcGun.Rifle ? LongGun.Kind.Rifle : LongGun.Kind.Shotgun);
                gun = build.transform.Find("Gun");
            }
            catch (System.Exception e) { Debug.LogError("[NpcGuns] " + kind + ": " + e.Message); }
            if (gun == null) { Kill(build); return null; }
            gun.SetParent(holder, false);
            gun.localPosition = Vector3.zero; gun.localRotation = Quaternion.identity; gun.localScale = Vector3.one;
            gun.name = "NpcGun_" + kind;
            Kill(build);
            Sanitize(gun);
            var info = gun.gameObject.AddComponent<NpcGunInfo>();
            info.Measure(kind);
            templates[k] = gun.gameObject;
            LastReport += kind + ": " + info.Describe() + "\n";
            return gun.gameObject;
        }

        static void Kill(Object o) { if (o == null) return; if (Application.isPlaying) Object.Destroy(o); else Object.DestroyImmediate(o); }

        /// <summary>Viewmodel → world object: default layer, shadows on, no scripts, lights, flashes or box hands.</summary>
        static void Sanitize(Transform gun)
        {
            var doomed = new List<GameObject>();
            foreach (var t in gun.GetComponentsInChildren<Transform>(true))
            {
                string n = t.name;
                if (n == "MuzzleFlash" || n == "MountedLight" || n == "ArmR" || n == "ArmL" || n == "RoundInHand" || n == "ShellInHand") doomed.Add(t.gameObject);
            }
            // off the tree at once: Destroy only acts at the end of the frame, and the first man copied his gun from the template within it,
            // flash card, torch and box hands included
            foreach (var g in doomed) { if (g == null) continue; g.SetActive(false); g.transform.SetParent(null, false); Kill(g); }
            foreach (var l in gun.GetComponentsInChildren<Light>(true)) Kill(l);
            foreach (var c in gun.GetComponentsInChildren<Collider>(true)) Kill(c);
            foreach (var a in gun.GetComponentsInChildren<AudioSource>(true)) Kill(a);
            foreach (var m in gun.GetComponentsInChildren<MonoBehaviour>(true)) Kill(m);
            gun.gameObject.SetLayerRecursive(Layers.Default);
            foreach (var r in gun.GetComponentsInChildren<Renderer>(true))
            {
                r.shadowCastingMode = ShadowCastingMode.On;
                r.receiveShadows = true;
            }
        }

        public static Transform Find(Transform root, string name)
        {
            if (root == null) return null;
            foreach (var t in root.GetComponentsInChildren<Transform>(true)) if (t.name == name) return t;
            return null;
        }
    }

    /// <summary>Gun-space measurements taken once on the template (+Z muzzle, +Y up).</summary>
    public class NpcGunInfo : MonoBehaviour
    {
        public NpcGun kind;
        public Vector3 sightLocal, muzzleLocal, gripRLocal;
        public Bounds bounds;
        public Vector3 buttLocal;

        public void Measure(NpcGun k)
        {
            kind = k;
            var t = transform;
            bool any = false; var b = new Bounds();
            foreach (var r in GetComponentsInChildren<Renderer>(true))
            {
                if (!r.enabled) continue;
                var mf = r.GetComponent<MeshFilter>();
                if (mf == null || mf.sharedMesh == null) continue;
                var lb = mf.sharedMesh.bounds;
                for (int i = 0; i < 8; i++)
                {
                    Vector3 c = lb.center + Vector3.Scale(lb.extents, new Vector3((i & 1) == 0 ? -1 : 1, (i & 2) == 0 ? -1 : 1, (i & 4) == 0 ? -1 : 1));
                    Vector3 p = t.InverseTransformPoint(r.transform.TransformPoint(c));
                    if (!any) { b = new Bounds(p, Vector3.zero); any = true; } else b.Encapsulate(p);
                }
            }
            bounds = any ? b : new Bounds(Vector3.zero, new Vector3(0.04f, 0.1f, k == NpcGun.Pistol ? 0.2f : 1f));
            var s = NpcGuns.Find(t, "Sight"); var m = NpcGuns.Find(t, "Muzzle"); var g = NpcGuns.Find(t, "GripR");
            sightLocal = s != null ? t.InverseTransformPoint(s.position) : new Vector3(0, bounds.max.y - 0.01f, 0);
            muzzleLocal = m != null ? t.InverseTransformPoint(m.position) : new Vector3(0, 0, bounds.max.z);
            gripRLocal = g != null ? t.InverseTransformPoint(g.position) : new Vector3(0.02f, -0.05f, k == NpcGun.Pistol ? -0.12f : -0.15f);
            // butt plate: rear end of the stock, a stock's drop below the line of sight (scope sits higher than a bead)
            float drop = k == NpcGun.Rifle ? 0.1f : 0.065f;
            buttLocal = new Vector3(sightLocal.x, Mathf.Max(bounds.min.y + 0.03f, sightLocal.y - drop), bounds.min.z + 0.01f);
        }

        public string Describe()
        {
            string V(Vector3 v) => "(" + v.x.ToString("0.000") + "," + v.y.ToString("0.000") + "," + v.z.ToString("0.000") + ")";
            return "comprimento=" + bounds.size.z.ToString("0.00") + "m mira=" + V(sightLocal) + " boca=" + V(muzzleLocal) + " coronha=" + V(buttLocal) + " punho=" + V(gripRLocal);
        }
    }

    /// <summary>
    /// How an armed man holds his gun. The gun is placed by the body, not by the wrist: a socket on the shoulder
    /// pocket (rifle, shotgun) or in front of the eyes (pistol), aimed along the line from the eye to the target,
    /// or lowered to low ready. Both hands then reach the gun's own grip targets with two-bone IK, so the grip
    /// is right whatever the mocap clip does with the wrist. Long guns blade the torso so the support hand reaches
    /// the fore-end; the head drops onto the stock. Fire kicks the gun (the hands follow), the rifle's right hand
    /// works the bolt after each shot, and an empty gun is reloaded (magazine from the belt, cartridges into the
    /// rifle's action, shells into the double barrel). AI, damage and hit chance stay in <see cref="EnemyBase"/>.
    /// Rest pose of the MakeHuman rig: identity rotations, arms along ±X, palms down, thumbs forward.
    /// </summary>
    [DefaultExecutionOrder(200)]   // after HumanAnimator's LateUpdate
    public class EnemyGunHold : MonoBehaviour
    {
        public NpcGun kind;
        public HumanBody body;
        public HumanAnimator anim;
        public Transform gun, muzzle;
        /// <summary>Set by the rig every frame: raise the gun to the eye (true) or carry it at low ready.</summary>
        public bool aim;
        /// <summary>What to aim at. Null: the player's eyes (or straight ahead without a player).</summary>
        public Transform aimAt;
        public Vector3 aimOffset = new Vector3(0f, -0.3f, 0f);
        public int capacity, rounds;
        /// <summary>Driven by the player (Harper in third person): no rounds of its own, no top-up reloads and no
        /// mechanism sounds (the first-person weapon already plays them); kicks and reloads come from the player's gun.</summary>
        public bool external;
        public bool Released => released;
        public bool Reloading => reloadT >= 0f;
        public bool Cycling => cycleT >= 0f;
        /// <summary>Smoke test: shots fired, how far each wrist ended from its grip, how far the bore points off the target.</summary>
        public int ShotsFired { get; private set; }
        public float AimBlend => aimBlend;
        public float HandErrorR => released || handR == null ? 0f : (handR.position - gripR.position).magnitude;
        public float HandErrorL => released || handL == null ? 0f : (handL.position - gripL.position).magnitude;
        public float AimError
        {
            get
            {
                if (released || muzzle == null) return 0f;
                var t = aimAt != null ? aimAt : (PlayerController.I != null && PlayerController.I.cam != null ? PlayerController.I.cam.transform : null);
                if (t == null) return 0f;
                return Vector3.Angle(gun.forward, t.position + aimOffset - muzzle.position);
            }
        }

        NpcGunInfo info;
        Transform gripR, gripL, slide, mag, magGrab, slideGrab, bolt, boltHand, port;
        Vector3 slideRest, magRest, boltRestPos; Quaternion boltRestRot;
        Transform spineLow, chest, neck, head, eyeR, clavL, armR, foreR, handR, armL, foreL, handL, twistUpR, twistForeR, twistUpL, twistForeL, hips;
        float lenUpR, lenForeR, lenUpL, lenForeL;
        Transform[] fingersR, fingersL;
        readonly List<Transform> cached = new List<Transform>();
        Quaternion[] cache;
        int cachedFrame = -1;
        float aimBlend, hold = 1f, kick, reloadT = -1f, reloadLen = 1f, cycleT = -1f, idleReloadT;
        bool released, roundsInit;
        Vector3 aimDirSmooth;
        int soundStep;

        public static EnemyGunHold Attach(GameObject owner, HumanBody body, HumanAnimator anim, NpcGun kind)
        {
            if (body == null || kind == NpcGun.None || body.armR == null || body.handR == null || body.armL == null || body.handL == null) return null;
            var tpl = NpcGuns.Template(kind);
            if (tpl == null) return null;
            var g = Object.Instantiate(tpl);
            g.name = "Gun_" + kind;
            g.transform.SetParent(owner.transform, false);
            var h = owner.AddComponent<EnemyGunHold>();
            h.kind = kind; h.body = body; h.anim = anim; h.gun = g.transform;
            h.info = tpl.GetComponent<NpcGunInfo>();
            h.Setup();
            return h;
        }

        void Setup()
        {
            muzzle = NpcGuns.Find(gun, "Muzzle");
            if (muzzle == null) { muzzle = gun.NewChild("Muzzle", info.muzzleLocal); }
            gripR = NpcGuns.Find(gun, "GripR"); gripL = NpcGuns.Find(gun, "GripL");
            if (gripR == null)
            {
                gripR = gun.NewChild("GripR", info.gripRLocal);
                gripR.localRotation = FpsArms.HandFrame(true, new Vector3(-0.1f, -0.35f, 1f), new Vector3(1f, 0.45f, 0f));
            }
            if (gripL == null)
            {
                gripL = gun.NewChild("GripL", kind == NpcGun.Pistol ? info.gripRLocal + new Vector3(-0.067f, -0.048f, 0.013f) : new Vector3(-0.03f, -0.05f, info.bounds.min.z + info.bounds.size.z * 0.62f));
                gripL.localRotation = kind == NpcGun.Pistol ? FpsArms.HandFrame(false, new Vector3(0.15f, 0.45f, 0.88f), new Vector3(-1f, -0.3f, 0f))
                                                            : FpsArms.HandFrame(false, new Vector3(0.5f, 0.12f, 0.86f), new Vector3(-0.2f, -1f, 0.1f));
            }
            slide = NpcGuns.Find(gun, "Slide"); mag = NpcGuns.Find(gun, "Mag");
            magGrab = NpcGuns.Find(gun, "MagGrab"); slideGrab = NpcGuns.Find(gun, "SlideGrab");
            bolt = kind == NpcGun.Rifle ? NpcGuns.Find(gun, "Bolt") : null;
            boltHand = kind == NpcGun.Rifle ? NpcGuns.Find(gun, "Wrist") : null;
            port = NpcGuns.Find(gun, "LoadingPort");
            if (slide != null) slideRest = slide.localPosition;
            if (mag != null) magRest = mag.localPosition;
            if (bolt != null) { boltRestPos = bolt.localPosition; boltRestRot = bolt.localRotation; }

            hips = body.root; spineLow = body.spine; chest = body.chest; neck = body.neck; head = body.head;
            eyeR = body.B("eye.R");
            clavL = body.B("clavicle.L");
            armR = body.armR; foreR = body.foreR; handR = body.handR; armL = body.armL; foreL = body.foreL; handL = body.handL;
            twistUpR = body.B("upperarm02.R"); twistForeR = body.B("lowerarm02.R"); twistUpL = body.B("upperarm02.L"); twistForeL = body.B("lowerarm02.L");
            lenUpR = (foreR.position - armR.position).magnitude; lenForeR = (handR.position - foreR.position).magnitude;
            lenUpL = (foreL.position - armL.position).magnitude; lenForeL = (handL.position - foreL.position).magnitude;
            fingersR = FpsArms.Fingers(body, "R"); fingersL = FpsArms.Fingers(body, "L");
            foreach (var t in body.bones)
            {
                string n = t.name;
                if ((n.StartsWith("spine0") && n != "spine05") || n.StartsWith("neck") || n == "head" || n.StartsWith("clavicle") || n.StartsWith("shoulder") ||
                    n.StartsWith("upperarm") || n.StartsWith("lowerarm") || n.StartsWith("wrist") || n.StartsWith("finger") || n.StartsWith("metacarpal"))
                    cached.Add(t);
            }
            cache = new Quaternion[cached.Count];
            capacity = kind == NpcGun.Pistol ? 7 : kind == NpcGun.Rifle ? 5 : 2;
            if (!roundsInit) { rounds = capacity; roundsInit = true; }
            aimDirSmooth = transform.forward;
        }

        // ------------------------------------------------------------------ AI hooks

        /// <summary>Called by EnemyBase when the man fires. Returns how long the gun is busy afterwards
        /// (rifle bolt, reload of an empty gun); the AI keeps its own cooldown and waits for the longer of the two.</summary>
        public float OnShot()
        {
            if (released) return 0f;
            if (reloadT >= 0f) { reloadT = -1f; rounds = capacity; RestoreParts(); }   // fired before finishing: the round was already in
            rounds = Mathf.Max(0, rounds - 1);
            ShotsFired++;
            kick = 1f; idleReloadT = 0f;
            if (rounds == 0) { BeginReload(0.35f); return reloadLen + 0.35f; }
            if (kind == NpcGun.Rifle) { cycleT = 0f; return CycleLen; }
            return 0f;
        }

        /// <summary>Player's shot (external hold): recoil, and the rifle's bolt is worked.</summary>
        public void Kick()
        {
            if (released) return;
            kick = 1f; ShotsFired++;
            if (kind == NpcGun.Rifle && reloadT < 0f) cycleT = 0f;
        }

        /// <summary>Player's reload (external hold): the hands go through the same reload, over the player's time.</summary>
        public void PlayerReload(float len)
        {
            if (released || reloadT >= 0f) return;
            BeginReload(0f); reloadLen = Mathf.Max(0.6f, len);
        }

        float CycleLen => 0.72f;
        float delayT;

        void BeginReload(float delay)
        {
            reloadLen = kind == NpcGun.Pistol ? 1.9f : kind == NpcGun.Rifle ? 3.1f : 2.3f;
            reloadT = 0f; delayT = delay; cycleT = -1f; soundStep = 0;
        }

        /// <summary>Test bench: start a reload now (tops the gun up; no effect while already reloading).</summary>
        public void LabReload() { if (!released && reloadT < 0f) { rounds = Mathf.Min(rounds, capacity - 1); BeginReload(0f); } }

        public void Release() => Release(Vector3.zero);
        public void Release(Vector3 shotDir)
        {
            if (released) return;
            released = true;
            RestoreParts();
            if (gun == null) return;
            gun.SetParent(null, true);
            gun.gameObject.SetLayerRecursive(2);   // ignore raycasts: shots and interaction pass through
            DroppedGun.Begin(gun, info.bounds, kind, transform.forward * 0.5f + shotDir * 0.7f + Vector3.up * 0.5f);
        }

        /// <summary>Hit: the gun is thrown off the target and takes a moment to come back.</summary>
        public void Flinch(float k) { if (released) return; kick = Mathf.Max(kick, 0.9f * k); aimBlend *= 1f - 0.7f * k; }

        void OnDestroy()
        {
            if (gun != null && !released) Destroy(gun.gameObject);
        }

        // ------------------------------------------------------------------ pose

        void LateUpdate()
        {
            if (released || body == null || gun == null) return;
            float dt = Time.deltaTime;
            if (anim != null && anim.Dead) { Release(); return; }

            // the animator writes every bone only on the frames it evaluates (distance LOD): keep its pose so the
            // edits below never stack on top of last frame's
            int ef = anim != null ? anim.evalFrame : Time.frameCount;
            if (ef == Time.frameCount || cachedFrame < 0) { for (int i = 0; i < cached.Count; i++) cache[i] = cached[i].localRotation; cachedFrame = ef; }
            else for (int i = 0; i < cached.Count; i++) cached[i].localRotation = cache[i];

            Tick(dt);
            Pose();
        }

        void Tick(float dt)
        {
            if (dt <= 0f) return;
            kick = Mathf.MoveTowards(kick * Mathf.Exp(-dt * 9f), 0f, dt * 0.5f);
            if (delayT > 0f) delayT -= dt;
            else if (reloadT >= 0f)
            {
                reloadT += dt / reloadLen;
                if (!external) ReloadSounds();
                if (reloadT >= 1f) { reloadT = -1f; rounds = capacity; RestoreParts(); }
            }
            if (cycleT >= 0f)
            {
                cycleT += dt / CycleLen;
                if (soundStep == 0 && cycleT > 0.3f && !external) { soundStep = 1; Mech(SoundBank.I != null ? SoundBank.I.NpcBolt() : null, 0.7f); }
                if (cycleT >= 1f) { cycleT = -1f; soundStep = 0; }
            }
            // top up a half-empty gun when there is a quiet moment
            if (!external && !aim && reloadT < 0f && cycleT < 0f && rounds < capacity)
            {
                idleReloadT += dt;
                if (idleReloadT > 4f) { idleReloadT = 0f; BeginReload(0f); }
            }
            else if (aim) idleReloadT = 0f;
            bool up = aim && reloadT < 0f;
            aimBlend = Mathf.MoveTowards(aimBlend, up ? 1f : 0f, dt * (up ? 4.5f : 3f));
        }

        void Pose()
        {
            Vector3 upW = Vector3.up;
            Quaternion bodyRot = transform.rotation;
            Vector3 fwd = (bodyRot * Vector3.forward).Flat().normalized;
            if (fwd.sqrMagnitude < 0.01f) fwd = Vector3.forward;
            Vector3 right = Vector3.Cross(upW, fwd);
            bool longGun = kind != NpcGun.Pistol;
            float rl = reloadT >= 0f && delayT <= 0f ? reloadT : -1f;
            float inReload = rl < 0f ? 0f : Mathf.Clamp01(Mathf.Min(rl / 0.1f, (1f - rl) / 0.1f));
            float ab = aimBlend * (1f - inReload);

            // target
            Vector3 eyeNow = eyeR != null ? eyeR.position : head.position + upW * 0.07f + fwd * 0.09f;
            Vector3 tgt;
            var aimT = aimAt != null ? aimAt : (PlayerController.I != null && PlayerController.I.cam != null ? PlayerController.I.cam.transform : null);
            tgt = aimT != null ? aimT.position + aimOffset : eyeNow + fwd * 20f;
            Vector3 toT = tgt - eyeNow;
            // yaw/pitch relative to the body, within what the spine and arms can do
            float yaw = Mathf.Clamp(Vector3.SignedAngle(fwd, toT.Flat(), upW), -55f, 55f);
            float pitch = Mathf.Clamp(Mathf.Atan2(toT.y, toT.Flat().magnitude) * Mathf.Rad2Deg, -55f, 50f);
            Vector3 wantDir = Quaternion.AngleAxis(yaw, upW) * Quaternion.AngleAxis(-pitch, right) * fwd;
            aimDirSmooth = Vector3.Slerp(aimDirSmooth, wantDir, Time.deltaTime > 0f ? 1f - Mathf.Exp(-Time.deltaTime * 14f) : 1f);
            Vector3 aimDir = aimDirSmooth.normalized;

            // ---- torso: turn toward the target, lean with the elevation, blade for a long gun
            float blade = longGun ? Mathf.Lerp(16f, 30f, ab) : Mathf.Lerp(0f, 6f, ab);
            float twist = yaw * ab * 0.85f + blade;
            float lean = -pitch * 0.45f * ab + kick * (longGun ? 4f : 2f);
            if (spineLow != null) spineLow.rotation = Quaternion.AngleAxis(twist * 0.5f, upW) * Quaternion.AngleAxis(lean * 0.4f, right) * spineLow.rotation;
            if (chest != null) chest.rotation = Quaternion.AngleAxis(twist * 0.5f, upW) * Quaternion.AngleAxis(lean * 0.6f, right) * chest.rotation;
            if (neck != null) neck.rotation = Quaternion.AngleAxis(-blade * 0.9f, upW) * neck.rotation;   // eyes stay on the target

            Quaternion chestRot = chest != null ? chest.rotation : bodyRot;
            Vector3 cF = (chestRot * Vector3.forward), cU = chestRot * Vector3.up, cR = chestRot * Vector3.right;
            Vector3 cFflat = cF.Flat().normalized;
            Vector3 cRflat = Vector3.Cross(upW, cFflat);
            eyeNow = eyeR != null ? eyeR.position : head.position + upW * 0.07f + cFflat * 0.09f;

            // ---- gun socket
            Vector3 gunPos; Quaternion gunRot;
            Quaternion aimRot = Quaternion.LookRotation(aimDir, upW);
            if (!longGun)
            {
                // aimed: two hands, sights 42 cm in front of the right eye; low ready: compressed at the chest, muzzle down
                Vector3 sightAt = eyeNow + aimDir * 0.42f;
                Vector3 pA = sightAt - aimRot * info.sightLocal;
                Vector3 lowDir = Quaternion.AngleAxis(-12f, upW) * Quaternion.AngleAxis(48f, cRflat) * cFflat;
                Quaternion rB = Quaternion.LookRotation(lowDir, upW);
                Vector3 gripAt = (chest != null ? chest.position : transform.position + upW * 1.35f) + cRflat * 0.07f - upW * 0.2f + cFflat * 0.27f;
                Vector3 pB = gripAt - rB * info.gripRLocal;
                gunRot = Quaternion.Slerp(rB, aimRot, ab);
                gunPos = Vector3.Lerp(pB, pA, ab);
            }
            else
            {
                // butt in the right shoulder pocket; aimed along the line of sight, or angled down across the body
                Vector3 pocket = armR.position - cRflat * 0.055f + cFflat * 0.05f - upW * 0.025f;
                Vector3 lowDir = Quaternion.AngleAxis(-28f, upW) * Quaternion.AngleAxis(36f, cRflat) * cFflat;
                Quaternion rB = Quaternion.LookRotation(lowDir, upW) * Quaternion.Euler(0, 0, -12f);
                Vector3 pocketLow = pocket - upW * 0.1f + cFflat * 0.03f - cRflat * 0.02f;
                gunRot = Quaternion.Slerp(rB, aimRot, ab);
                Vector3 at = Vector3.Lerp(pocketLow, pocket, ab);
                gunPos = at - gunRot * info.buttLocal;
            }
            // recoil: back and up, hands follow
            if (kick > 0.001f)
            {
                float back = kind == NpcGun.Pistol ? 0.045f : kind == NpcGun.Rifle ? 0.05f : 0.07f;
                float rise = kind == NpcGun.Pistol ? 16f : kind == NpcGun.Rifle ? 7f : 11f;
                Vector3 pivot = gunPos + gunRot * info.gripRLocal;
                Quaternion q = Quaternion.AngleAxis(-rise * kick, gunRot * Vector3.right);
                gunPos = pivot + q * (gunPos - pivot) - (gunRot * Vector3.forward) * back * kick;
                gunRot = q * gunRot;
            }
            // reload carriage: gun brought in and canted so the action faces the loading hand
            if (inReload > 0f)
            {
                Vector3 pivot = gunPos + gunRot * info.gripRLocal;
                Quaternion cant = kind == NpcGun.Pistol ? Quaternion.AngleAxis(28f * inReload, gunRot * Vector3.forward) * Quaternion.AngleAxis(-18f * inReload, gunRot * Vector3.right)
                                : kind == NpcGun.Rifle ? Quaternion.AngleAxis(-22f * inReload, gunRot * Vector3.forward)
                                : Quaternion.AngleAxis(14f * inReload, gunRot * Vector3.right);
                Vector3 pull = kind == NpcGun.Pistol ? (-cFflat * 0.1f + upW * 0.05f) : kind == NpcGun.Rifle ? (-upW * 0.04f) : (-upW * 0.08f + cFflat * 0.05f);
                gunPos = pivot + cant * (gunPos - pivot) + pull * inReload;
                gunRot = cant * gunRot;
            }
            gun.SetPositionAndRotation(gunPos, gunRot);

            // ---- moving parts
            AnimateParts(rl); SlideKick();

            // ---- head onto the stock / behind the sights
            if (longGun && ab > 0.01f && head != null)
            {
                float drop = 14f * ab;
                if (neck != null) neck.rotation = Quaternion.AngleAxis(drop * 0.4f, cRflat) * neck.rotation;
                head.rotation = Quaternion.AngleAxis(drop * 0.6f, cRflat) * Quaternion.AngleAxis(-9f * ab, cFflat) * head.rotation;
            }

            // ---- hands
            Vector3 rTarget = gripR.position; Quaternion rRot = gripR.rotation;
            Vector3 lTarget = gripL.position; Quaternion lRot = gripL.rotation;
            FpsArms.Grip styleR = FpsArms.Grip.Pistol, styleL = longGun ? FpsArms.Grip.ForeEnd : FpsArms.Grip.Pistol;
            float trigger = kick > 0.55f ? 1f : 0f;

            if (cycleT >= 0f && boltHand != null)
            {
                float w = Phase(cycleT, 0f, 0.22f) * (1f - Phase(cycleT, 0.78f, 1f));
                rTarget = Vector3.Lerp(rTarget, boltHand.position, w);
                rRot = Quaternion.Slerp(rRot, boltHand.rotation, w);
                if (w > 0.5f) styleR = FpsArms.Grip.Bolt;
            }
            if (rl >= 0f) ReloadHands(rl, cFflat, cRflat, ref rTarget, ref rRot, ref lTarget, ref lRot, ref styleR, ref styleL);

            // the support hand needs a bit of shoulder: protract the clavicle when the target is out of reach
            if (clavL != null)
            {
                float reach = lenUpL + lenForeL;
                float d = (lTarget - armL.position).magnitude;
                if (d > reach * 0.97f)
                {
                    Vector3 c = clavL.position, s = armL.position;
                    Vector3 axis = Vector3.Cross(s - c, lTarget - c);
                    if (axis.sqrMagnitude > 1e-6f)
                    {
                        float need = Mathf.Clamp((d - reach * 0.97f) / Mathf.Max(0.05f, (s - c).magnitude) * Mathf.Rad2Deg, 0f, 28f);
                        clavL.rotation = Quaternion.AngleAxis(need, axis.normalized) * clavL.rotation;
                    }
                }
            }

            Vector3 poleR = -upW * 1f + cRflat * 0.55f - cFflat * 0.15f;
            Vector3 poleL = -upW * 1f - cRflat * 0.55f - cFflat * (longGun ? 0f : 0.15f);
            Solve(armR, foreR, handR, twistUpR, twistForeR, lenUpR, lenForeR, rTarget, rRot, poleR, true);
            Solve(armL, foreL, handL, twistUpL, twistForeL, lenUpL, lenForeL, lTarget, lRot, poleL, false);
            float k = Time.deltaTime > 0f ? 1f - Mathf.Exp(-Time.deltaTime * 25f) : 1f;
            FpsArms.Curl(fingersR, -1f, true, styleR, trigger, k);
            FpsArms.Curl(fingersL, 1f, false, styleL, 0f, k);
        }

        static float Phase(float t, float a, float b) => Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((t - a) / Mathf.Max(0.0001f, b - a)));

        void AnimateParts(float rl)
        {
            if (bolt != null)
            {
                float open = 0f, lift = 0f;
                if (cycleT >= 0f)
                {
                    lift = Phase(cycleT, 0.22f, 0.32f) * (1f - Phase(cycleT, 0.62f, 0.72f));
                    open = Phase(cycleT, 0.32f, 0.45f) * (1f - Phase(cycleT, 0.48f, 0.6f));
                }
                else if (rl >= 0f)
                {
                    lift = Phase(rl, 0.08f, 0.14f) * (1f - Phase(rl, 0.86f, 0.92f));
                    open = Phase(rl, 0.14f, 0.2f) * (1f - Phase(rl, 0.78f, 0.86f));
                }
                bolt.localPosition = boltRestPos + new Vector3(0, 0, -0.075f * open);
                bolt.localRotation = boltRestRot * Quaternion.Euler(0, 0, -60f * lift);
            }
            if (kind == NpcGun.Pistol && rl >= 0f)
            {
                // empty magazine drops, a fresh one rides up into the grip with the hand, then the slide is racked
                if (mag != null)
                {
                    float gone = Phase(rl, 0.1f, 0.16f) * (1f - Phase(rl, 0.42f, 0.44f));
                    float seat = Phase(rl, 0.44f, 0.58f);
                    mag.gameObject.SetActive(gone < 0.99f);
                    mag.localPosition = magRest + new Vector3(0, -0.12f * (gone > 0f && seat <= 0f ? gone : 1f - seat), 0);
                }
                if (slide != null) slide.localPosition = slideRest + new Vector3(0, 0, -0.028f * Phase(rl, 0.68f, 0.72f) * (1f - Phase(rl, 0.74f, 0.78f)));
            }
        }

        /// <summary>The slide runs back and home on the shot (the reload and the empty gun keep their own positions).</summary>
        void SlideKick() { if (kind == NpcGun.Pistol && slide != null && reloadT < 0f) slide.localPosition = slideRest + new Vector3(0, 0, -0.042f * Mathf.Clamp01((kick - 0.55f) / 0.35f)); }

        void RestoreParts()
        {
            if (mag != null) { mag.gameObject.SetActive(true); mag.localPosition = magRest; }
            if (slide != null) slide.localPosition = slideRest;
            if (bolt != null) { bolt.localPosition = boltRestPos; bolt.localRotation = boltRestRot; }
        }

        /// <summary>Hand paths through each reload, in normalised reload time.</summary>
        void ReloadHands(float t, Vector3 f, Vector3 r, ref Vector3 rT, ref Quaternion rR, ref Vector3 lT, ref Quaternion lR, ref FpsArms.Grip sR, ref FpsArms.Grip sL)
        {
            Vector3 up = Vector3.up;
            Vector3 hip = hips != null ? hips.position : transform.position + up;
            if (kind == NpcGun.Pistol)
            {
                // left hand: grip → magazine pouch on the left hip → magazine well → over the slide → back on the grip
                Vector3 pouch = hip - r * 0.17f + f * 0.07f + up * 0.03f;
                Quaternion pouchRot = FpsArms.HandFrame(false, -up * 0.9f + f * 0.2f, -r);
                float toPouch = Phase(t, 0.1f, 0.3f), toWell = Phase(t, 0.36f, 0.5f), toSlide = Phase(t, 0.6f, 0.68f), back = Phase(t, 0.8f, 0.95f);
                Vector3 well = magGrab != null ? magGrab.position : gripL.position;
                Quaternion wellRot = magGrab != null ? magGrab.rotation : gripL.rotation;
                Vector3 rack = slideGrab != null ? slideGrab.position : gripL.position;
                Quaternion rackRot = slideGrab != null ? slideGrab.rotation : gripL.rotation;
                Vector3 p = Vector3.Lerp(gripL.position, pouch, toPouch); Quaternion q = Quaternion.Slerp(gripL.rotation, pouchRot, toPouch);
                p = Vector3.Lerp(p, well, toWell); q = Quaternion.Slerp(q, wellRot, toWell);
                p = Vector3.Lerp(p, rack, toSlide); q = Quaternion.Slerp(q, rackRot, toSlide);
                p = Vector3.Lerp(p, gripL.position, back); q = Quaternion.Slerp(q, gripL.rotation, back);
                lT = p; lR = q;
                sL = t > 0.25f && t < 0.6f ? FpsArms.Grip.Shell : FpsArms.Grip.Pistol;
            }
            else if (kind == NpcGun.Rifle)
            {
                // right hand: bolt up and back → cartridges from the belt pouch, pressed into the action → bolt home → grip
                Vector3 pouch = hip + r * 0.16f + f * 0.08f + up * 0.04f;
                Quaternion pouchRot = FpsArms.HandFrame(true, -up * 0.9f + f * 0.2f, r);
                Vector3 action = bolt != null ? gun.TransformPoint(bolt.localPosition + new Vector3(0.0f, 0.05f, 0.02f)) : gun.TransformPoint(info.sightLocal - new Vector3(0, 0.02f, 0));
                Quaternion actionRot = gun.rotation * FpsArms.HandFrame(true, new Vector3(-0.75f, -0.25f, 0.6f), new Vector3(0.45f, 0.85f, 0.1f));
                Vector3 knob = boltHand != null ? boltHand.position : gripR.position;
                Quaternion knobRot = boltHand != null ? boltHand.rotation : gripR.rotation;
                float toKnob = Phase(t, 0.0f, 0.08f) * (1f - Phase(t, 0.2f, 0.26f));
                float feed = Phase(t, 0.2f, 0.28f) * (1f - Phase(t, 0.72f, 0.76f));
                float trips = Mathf.Clamp01((t - 0.28f) / 0.44f) * 3f;                    // three trips to the pouch
                float tripK = trips >= 3f ? 0f : Mathf.Sin(Mathf.Repeat(trips, 1f) * Mathf.PI);
                float toKnob2 = Phase(t, 0.74f, 0.78f) * (1f - Phase(t, 0.9f, 0.97f));
                Vector3 feedP = Vector3.Lerp(action, pouch, tripK); Quaternion feedQ = Quaternion.Slerp(actionRot, pouchRot, tripK);
                Vector3 p = Vector3.Lerp(gripR.position, knob, Mathf.Max(toKnob, toKnob2)); Quaternion q = Quaternion.Slerp(gripR.rotation, knobRot, Mathf.Max(toKnob, toKnob2));
                p = Vector3.Lerp(p, feedP, feed); q = Quaternion.Slerp(q, feedQ, feed);
                rT = p; rR = q;
                sR = feed > 0.5f ? FpsArms.Grip.Shell : Mathf.Max(toKnob, toKnob2) > 0.5f ? FpsArms.Grip.Bolt : FpsArms.Grip.Pistol;
            }
            else
            {
                // double barrel (single mesh, the barrels do not open): two shells from the coat pocket into the breech
                Vector3 pocket = hip - r * 0.15f + f * 0.1f + up * 0.06f;
                Quaternion pocketRot = FpsArms.HandFrame(false, -up * 0.8f + f * 0.3f, -r);
                Vector3 breech = port != null ? port.position : gun.TransformPoint(new Vector3(-0.02f, 0.0f, info.gripRLocal.z + 0.12f));
                Quaternion breechRot = port != null ? port.rotation : gripL.rotation;
                float a1 = Phase(t, 0.08f, 0.24f), b1 = Phase(t, 0.3f, 0.42f), a2 = Phase(t, 0.48f, 0.6f), b2 = Phase(t, 0.66f, 0.78f), back = Phase(t, 0.84f, 0.97f);
                Vector3 p = Vector3.Lerp(gripL.position, pocket, a1); Quaternion q = Quaternion.Slerp(gripL.rotation, pocketRot, a1);
                p = Vector3.Lerp(p, breech, b1); q = Quaternion.Slerp(q, breechRot, b1);
                p = Vector3.Lerp(p, pocket, a2); q = Quaternion.Slerp(q, pocketRot, a2);
                p = Vector3.Lerp(p, breech, b2); q = Quaternion.Slerp(q, breechRot, b2);
                p = Vector3.Lerp(p, gripL.position, back); q = Quaternion.Slerp(q, gripL.rotation, back);
                lT = p; lR = q;
                sL = t > 0.15f && t < 0.84f ? FpsArms.Grip.Shell : FpsArms.Grip.ForeEnd;
            }
        }

        void ReloadSounds()
        {
            var sb = SoundBank.I;
            if (sb == null) return;
            float t = reloadT;
            if (kind == NpcGun.Pistol)
            {
                if (soundStep == 0 && t > 0.12f) { soundStep = 1; Mech(sb.NpcMagOut(), 0.6f); }
                else if (soundStep == 1 && t > 0.52f) { soundStep = 2; Mech(sb.NpcMagIn(), 0.7f); }
                else if (soundStep == 2 && t > 0.7f) { soundStep = 3; Mech(sb.NpcSlide(), 0.75f); }
            }
            else if (kind == NpcGun.Rifle)
            {
                if (soundStep == 0 && t > 0.15f) { soundStep = 1; Mech(sb.NpcBolt(), 0.65f); }
                else if (soundStep >= 1 && soundStep <= 3 && t > 0.3f + (soundStep - 1) * 0.147f) { soundStep++; Mech(sb.NpcRound(), 0.55f); }
                else if (soundStep == 4 && t > 0.8f) { soundStep = 5; Mech(sb.NpcBolt(), 0.7f); }
            }
            else
            {
                if (soundStep == 0 && t > 0.4f) { soundStep = 1; Mech(sb.NpcShell(), 0.6f); }
                else if (soundStep == 1 && t > 0.76f) { soundStep = 2; Mech(sb.NpcShell(), 0.6f); }
                else if (soundStep == 2 && t > 0.9f) { soundStep = 3; Mech(sb.NpcBreechClose(), 0.7f); }
            }
        }

        void Mech(AudioClip c, float vol)
        {
            if (c == null || gun == null) return;
            AudioManager.At(c, gun.position, vol, 0.06f, 1.5f, 22f);
        }

        /// <summary>Two-bone IK that works from the bones' current positions (any twist bones in between are respected),
        /// with the MakeHuman twist bones relaxed so the forearm does not candy-wrap.</summary>
        void Solve(Transform up, Transform fore, Transform hand, Transform twistUp, Transform twistFore, float a, float b, Vector3 target, Quaternion handRot, Vector3 pole, bool right)
        {
            if (twistUp != null) twistUp.localRotation = Quaternion.identity;
            if (twistFore != null) twistFore.localRotation = Quaternion.identity;
            Vector3 s = up.position;
            Vector3 toT = target - s;
            float d = Mathf.Clamp(toT.magnitude, Mathf.Abs(a - b) + 0.01f, a + b - 0.002f);
            Vector3 dir = toT.sqrMagnitude > 1e-8f ? toT.normalized : transform.forward;
            float x = (a * a - b * b + d * d) / (2f * d);
            float h = Mathf.Sqrt(Mathf.Max(0f, a * a - x * x));
            Vector3 pn = Vector3.ProjectOnPlane(pole, dir);
            if (pn.sqrMagnitude < 1e-4f) pn = Vector3.ProjectOnPlane(Vector3.down, dir);
            pn.Normalize();
            Vector3 elbow = s + dir * x + pn * h;
            Vector3 restAxis = right ? Vector3.right : Vector3.left;
            Vector3 bend = Vector3.Cross(elbow - s, s + dir * d - elbow);
            if (bend.sqrMagnitude < 1e-8f) bend = transform.forward;
            // upper arm: bone axis at the elbow, palm side toward the inside of the bend (same convention as FpsArms)
            Vector3 upDir = (elbow - s).normalized;
            Vector3 upUp = Vector3.Cross(bend, upDir).normalized * (right ? 1f : -1f);
            up.rotation = Aim(restAxis, upDir, -upUp);
            // the clip may leave the elbow off the bone axis (twist/shoulder bones): fix the residual
            Vector3 e = fore.position - s;
            if ((e.normalized - upDir).sqrMagnitude > 1e-6f) up.rotation = Quaternion.FromToRotation(e, elbow - s) * up.rotation;
            Vector3 reach = s + dir * d;
            Vector3 foreDir = (reach - fore.position).normalized;
            Vector3 handUp = handRot * Vector3.up;
            Vector3 foreUp = Vector3.ProjectOnPlane(Vector3.Slerp(-upUp, handUp, 0.5f), foreDir);
            if (foreUp.sqrMagnitude < 1e-6f) foreUp = -upUp;
            fore.rotation = Aim(restAxis, foreDir, foreUp.normalized);
            Vector3 w = hand.position - fore.position;
            if (w.sqrMagnitude > 1e-8f) fore.rotation = Quaternion.FromToRotation(w, reach - fore.position) * fore.rotation;
            hand.rotation = handRot;
        }

        static Quaternion Aim(Vector3 restAxis, Vector3 axis, Vector3 upHint)
        {
            return Quaternion.LookRotation(axis, upHint) * Quaternion.Inverse(Quaternion.LookRotation(restAxis, Vector3.up));
        }

        /// <summary>Hand-to-grip distances (lab/smoke): how far each wrist ended from its target.</summary>
        public string DebugReport()
        {
            if (released || gun == null) return kind + " solta";
            float mr = (handR.position - gripR.position).magnitude, ml = (handL.position - gripL.position).magnitude;
            Vector3 toT = (aimAt != null ? aimAt.position + aimOffset : gun.position + gun.forward) - muzzle.position;
            float aimErr = Vector3.Angle(gun.forward, toT);
            return kind + " mira=" + aimBlend.ToString("0.00") + " erroMaoD=" + mr.ToString("0.000") + "m erroMaoE=" + ml.ToString("0.000") + "m desvioDaMira=" + aimErr.ToString("0.0") + "graus balas=" + rounds + "/" + capacity;
        }
    }
}
