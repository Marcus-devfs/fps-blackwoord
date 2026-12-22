using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace TheLastCounty
{
    /// <summary>
    /// First-person arms: Harper's own skinned model (coat sleeves, shirt cuffs, real hands) reduced to the arm
    /// triangles, posed every frame with analytic two-bone IK so both hands stay on the pistol through recoil,
    /// sprint, melee and reload (the left hand fetches the magazine).
    /// </summary>
    public class FpsArms : MonoBehaviour
    {
        public Transform gripR, gripL, magGrab;
        public float leftOnMag;      // 0 = support grip, 1 = hand on the magazine
        public float leftAway;       // 0..1 left hand drops out of view (melee)
        /// <summary>Long guns: the body blades toward the target, bringing the left shoulder forward and in (arms space).
        /// Without it the support hand cannot reach a fore-end ~0.85 m from the shoulder (the arm is ~0.57 m).</summary>
        public Vector3 shoulderShiftL;
        Vector3 upLRest; bool upLRestSet;
        /// <summary>How each hand's fingers close: on a pistol grip / stock wrist, cradling a fore-end, a fist round a torch, pinching a cartridge, on a bolt knob.</summary>
        public enum Grip { Pistol, ForeEnd, Fist, Shell, Bolt }
        public Grip styleR = Grip.Pistol, styleL = Grip.Pistol;
        public float trigger;                    // 0..1 right index finger squeezes the trigger
        public Transform altR, altL;             // secondary IK targets (bolt handle, loading port, slide...)
        public float altRW, altLW;               // blend toward them
        HumanBody body;
        Transform upR, foreR, handR, upL, foreL, handL;
        public Transform HandR => handR;
        public Transform HandL => handL;
        float lenUpR, lenForeR, lenUpL, lenForeL;
        Transform[] fingersR, fingersL;

        static Mesh armsMesh; static Material[] armsMats; static CharacterModels.Def armsDef;

        public static FpsArms Create(Transform parent, Transform gun, int layer)
        {
            if (!CharacterModels.Has("harper")) return null;
            var body = CharacterModels.Spawn("harper", parent, layer);
            if (body == null) return null;
            var def = body.def;
            if (armsMesh == null || armsDef != def) { armsMesh = BuildArmsMesh(def, out armsMats); armsDef = def; }   // the cast can be switched between stories
            body.smr.sharedMesh = armsMesh;
            body.smr.sharedMaterials = armsMats;
            body.smr.shadowCastingMode = ShadowCastingMode.Off;
            body.smr.receiveShadows = false;
            body.smr.updateWhenOffscreen = true;
            body.smr.gameObject.layer = layer;
            // put the eyes at the camera
            int eye = body.Index("eye.L");
            Vector3 e = eye >= 0 ? (def.heads[eye] + def.heads[body.Index("eye.R")]) * 0.5f : new Vector3(0, def.height - 0.12f, 0.08f);
            body.transform.localPosition = -e + new Vector3(0, 0.02f, -0.06f);
            body.transform.localRotation = Quaternion.identity;
            var a = body.gameObject.AddComponent<FpsArms>();
            a.body = body;
            a.upR = body.armR; a.foreR = body.foreR; a.handR = body.handR;
            a.upL = body.armL; a.foreL = body.foreL; a.handL = body.handL;
            a.lenUpR = (a.foreR.position - a.upR.position).magnitude; a.lenForeR = (a.handR.position - a.foreR.position).magnitude;
            a.lenUpL = (a.foreL.position - a.upL.position).magnitude; a.lenForeL = (a.handL.position - a.foreL.position).magnitude;
            a.fingersR = Fingers(body, "R"); a.fingersL = Fingers(body, "L");
            // grip targets on the gun (gun space: +Z muzzle, +Y up). Rest hands: fingers along ±X, palm -Y, thumb +Z.
            // Right hand: wrist behind the backstrap, knuckles on the front strap, back of the hand facing out (+X).
            a.gripR = gun.NewChild("GripR", new Vector3(0.024f, -0.046f, -0.138f));
            a.gripR.localRotation = HandFrame(true, new Vector3(0f, 0.2f, 1f), Vector3.right);
            // Left (support) hand: palm on the left panel, fingers wrapping the right hand from below, thumb forward.
            a.gripL = gun.NewChild("GripL", new Vector3(-0.043f, -0.094f, -0.125f));
            a.gripL.localRotation = HandFrame(false, new Vector3(0.15f, 0.45f, 0.88f), new Vector3(-1f, -0.3f, 0f));
            return a;
        }

        /// <summary>Smoke/hands lab: reach of each arm (shoulder→target vs arm length), IK miss and hand axes, in the space of `space`.</summary>
        public string DebugReport(Transform space)
        {
            string V(Vector3 v) => "(" + v.x.ToString("0.000") + "," + v.y.ToString("0.000") + "," + v.z.ToString("0.000") + ")";
            string Arm(string n, Transform up, Transform hand, Transform grip, float a, float b, bool right)
            {
                Vector3 sp = space.InverseTransformPoint(up.position), tp = space.InverseTransformPoint(grip.position), hp = space.InverseTransformPoint(hand.position);
                Vector3 fd = space.InverseTransformDirection(hand.rotation * (right ? Vector3.right : Vector3.left));
                Vector3 bk = space.InverseTransformDirection(hand.rotation * Vector3.up);
                return n + " shoulder=" + V(sp) + " target=" + V(tp) + " hand=" + V(hp) + " reach=" + (tp - sp).magnitude.ToString("0.000") + "/" + (a + b).ToString("0.000") +
                       " miss=" + (hp - tp).magnitude.ToString("0.000") + " fingers=" + V(fd) + " back=" + V(bk);
            }
            return Arm("R", upR, handR, gripR, lenUpR, lenForeR, true) + " | " + Arm("L", upL, handL, gripL, lenUpL, lenForeL, false);
        }

        /// <summary>Rotation that points the rest hand's fingers along fingerDir with the back of the hand toward backDir.</summary>
        public static Quaternion HandFrame(bool right, Vector3 fingerDir, Vector3 backDir)
        {
            return Quaternion.LookRotation(fingerDir.normalized, backDir.normalized) * Quaternion.Inverse(Quaternion.LookRotation(right ? Vector3.right : Vector3.left, Vector3.up));
        }

        public static Transform[] Fingers(HumanBody b, string s)
        {
            var l = new List<Transform>();
            foreach (var t in b.bones) if (t.name.EndsWith("." + s) && (t.name.StartsWith("finger"))) l.Add(t);
            return l.ToArray();
        }

        /// <summary>Copy of the character mesh keeping only upper-arm/forearm/hand triangles of the skin and of the
        /// garments (real sleeves), one submesh each.</summary>
        static Mesh BuildArmsMesh(CharacterModels.Def d, out Material[] mats)
        {
            var src = d.mesh;
            var bw = src.boneWeights;
            var keep = new bool[d.bones.Length];
            for (int i = 0; i < d.bones.Length; i++)
            {
                string n = d.bones[i];
                keep[i] = n.StartsWith("upperarm") || n.StartsWith("lowerarm") || n.StartsWith("wrist") || n.StartsWith("finger") || n.StartsWith("metacarpal");
            }
            var subs = new List<List<int>>(); var ml = new List<Material>();
            for (int s = 0; s < src.subMeshCount; s++)
            {
                if (d.subVisibleFirstPerson == null || s >= d.subVisibleFirstPerson.Length || !d.subVisibleFirstPerson[s]) continue;
                var tris = src.GetTriangles(s);
                var outT = new List<int>(tris.Length / 3);
                for (int t = 0; t < tris.Length; t += 3)
                {
                    bool ok = true;
                    for (int k = 0; k < 3 && ok; k++)
                    {
                        var w = bw[tris[t + k]];
                        float sum = (keep[w.boneIndex0] ? w.weight0 : 0) + (keep[w.boneIndex1] ? w.weight1 : 0) + (keep[w.boneIndex2] ? w.weight2 : 0) + (keep[w.boneIndex3] ? w.weight3 : 0);
                        ok = sum > 0.6f;
                    }
                    if (ok) { outT.Add(tris[t]); outT.Add(tris[t + 1]); outT.Add(tris[t + 2]); }
                }
                if (outT.Count == 0) continue;
                subs.Add(outT); ml.Add(d.mats[s]);
            }
            var m = Object.Instantiate(src) as Mesh;
            m.name = "FpsArms";
            m.subMeshCount = subs.Count;
            for (int i = 0; i < subs.Count; i++) m.SetTriangles(subs[i], i);
            m.RecalculateBounds();
            mats = ml.ToArray();
            return m;
        }

        void LateUpdate()
        {
            if (gripR == null) return;
            if (!upLRestSet) { upLRest = upL.localPosition; upLRestSet = true; }
            upL.localPosition = upLRest + (shoulderShiftL != Vector3.zero && upL.parent != null ? upL.parent.InverseTransformVector(transform.TransformVector(shoulderShiftL)) : Vector3.zero);
            Vector3 down = -transform.up;
            Vector3 rp = gripR.position; Quaternion rr = gripR.rotation;
            if (altR != null && altRW > 0f) { rp = Vector3.Lerp(rp, altR.position, altRW); rr = Quaternion.Slerp(rr, altR.rotation, altRW); }
            SolveArm(upR, foreR, handR, lenUpR, lenForeR, rp, rr, (down + transform.right * 0.6f).normalized, true);
            Vector3 lp = gripL.position; Quaternion lr = gripL.rotation;
            if (magGrab != null && leftOnMag > 0f)
            {
                lp = Vector3.Lerp(lp, magGrab.position, leftOnMag);
                lr = Quaternion.Slerp(lr, magGrab.rotation, leftOnMag);
            }
            if (altL != null && altLW > 0f) { lp = Vector3.Lerp(lp, altL.position, altLW); lr = Quaternion.Slerp(lr, altL.rotation, altLW); }
            if (leftAway > 0f) lp = Vector3.Lerp(lp, upL.position + (-transform.up * 0.5f + transform.forward * 0.1f), leftAway);
            SolveArm(upL, foreL, handL, lenUpL, lenForeL, lp, lr, (down - transform.right * 0.6f).normalized, false);
            // fingers ease between grips (~40 ms) instead of snapping
            float dt = Time.deltaTime;
            float k = dt > 0f ? 1f - Mathf.Exp(-dt * 25f) : 1f;
            Curl(fingersR, -1f, true, styleR, Mathf.Clamp01(trigger), k);
            Curl(fingersL, 1f, false, styleL, 0f, k);
        }

        public static void Curl(Transform[] f, float sign, bool right, Grip style, float pull, float k)
        {
            // pistol angles were fitted offline against the real pistol: right thumb along the left side of the frame,
            // left thumb forward under it; the other grips are variations of the same hand
            foreach (var t in f)
            {
                string n = t.name; int finger = n[6] - '0'; int seg = n[8] - '0';
                Quaternion q;
                if (finger == 1)
                {
                    if (seg == 1)
                    {
                        if (right) q = style == Grip.Fist ? Quaternion.Euler(-25f, 25f, 0f) : style == Grip.Bolt ? Quaternion.Euler(-35f, 10f, 0f) : Quaternion.Euler(0f, 20f, 0f);
                        else q = style == Grip.ForeEnd ? Quaternion.Euler(-60f, -30f, 0f) : style == Grip.Shell ? Quaternion.Euler(-55f, -25f, 0f) : Quaternion.Euler(-80f, -40f, 0f);
                    }
                    else q = Quaternion.Euler(0f, sign * -10f, sign * (style == Grip.Shell || style == Grip.Bolt ? 25f : 15f));
                }
                else
                {
                    float a1, a2, a3;
                    switch (style)
                    {
                        case Grip.ForeEnd: a1 = 62f; a2 = 74f; a3 = 50f; break;   // closed enough to hug a pump / fore-end
                        case Grip.Fist: a1 = 78f; a2 = 92f; a3 = 62f; break;
                        case Grip.Shell:
                        case Grip.Bolt:
                            if (finger <= 3) { a1 = finger == 2 ? 40f : 48f; a2 = finger == 2 ? 45f : 55f; a3 = 32f; }
                            else { a1 = 78f; a2 = 92f; a3 = 62f; }
                            break;
                        default: a1 = 70f; a2 = 85f; a3 = 55f; break;
                    }
                    if (right && finger == 2 && style == Grip.Pistol)
                    {
                        // index finger on the trigger; squeezing curls it further
                        a1 = 35f + 18f * pull; a2 = 45f + 24f * pull; a3 = 20f + 14f * pull;
                    }
                    q = Quaternion.Euler(0, 0, sign * (seg == 1 ? a1 : seg == 2 ? a2 : a3));
                }
                t.localRotation = Quaternion.Slerp(t.localRotation, q, k);
            }
        }

        /// <summary>Two-bone IK. Rest pose has identity rotations with the arm along ±X, palm down (-Y).</summary>
        void SolveArm(Transform up, Transform fore, Transform hand, float a, float b, Vector3 target, Quaternion handRot, Vector3 pole, bool right)
        {
            Vector3 s = up.position;
            Vector3 toT = target - s;
            float d = Mathf.Clamp(toT.magnitude, Mathf.Abs(a - b) + 0.01f, a + b - 0.002f);
            Vector3 dir = toT.normalized;
            // elbow position on the circle, biased toward the pole
            float x = (a * a - b * b + d * d) / (2f * d);
            float h = Mathf.Sqrt(Mathf.Max(0f, a * a - x * x));
            Vector3 pn = Vector3.ProjectOnPlane(pole, dir).normalized;
            if (pn.sqrMagnitude < 0.01f) pn = Vector3.ProjectOnPlane(Vector3.down, dir).normalized;
            Vector3 elbow = s + dir * x + pn * h;
            Vector3 restAxis = right ? Vector3.right : Vector3.left;
            Vector3 bend = Vector3.Cross(elbow - s, target - elbow);   // normal of the arm plane
            if (bend.sqrMagnitude < 1e-6f) bend = transform.forward;
            // upper arm: aim the bone axis at the elbow, rest "down" (-Y, palm side) toward the inside of the bend
            Vector3 upDir = (elbow - s).normalized;
            Vector3 upUp = Vector3.Cross(bend, upDir).normalized * (right ? 1f : -1f);
            up.rotation = Aim(restAxis, Vector3.up, upDir, -upUp);
            Vector3 foreDir = (target - elbow).normalized;
            // forearm twist: follow the hand's up halfway to avoid candy-wrapping
            Vector3 handUp = handRot * Vector3.up;
            Vector3 foreUp = Vector3.ProjectOnPlane(Vector3.Slerp(-upUp, handUp, 0.5f), foreDir).normalized;
            fore.rotation = Aim(restAxis, Vector3.up, foreDir, foreUp);
            hand.rotation = handRot;
        }

        static Quaternion Aim(Vector3 restAxis, Vector3 restUp, Vector3 axis, Vector3 upHint)
        {
            var target = Quaternion.LookRotation(axis, upHint);
            var rest = Quaternion.LookRotation(restAxis, restUp);
            return target * Quaternion.Inverse(rest);
        }
    }
    /// <summary>
    /// The viewmodel is drawn by an overlay camera without shadows, so under a roof or a tree the hands and the gun
    /// were still lit by the full sun. This probes the sun direction from around the camera and dims the viewmodel's
    /// base colour toward the ambient-only level when it is in shade (per-renderer property blocks, cleared in sun).
    /// </summary>
    public class ViewmodelShade : MonoBehaviour
    {
        Transform cam;
        float shade = 1f, target = 1f, probeT, scanT;
        Renderer[] rends = new Renderer[0];
        readonly Dictionary<Renderer, Color[]> baseCols = new Dictionary<Renderer, Color[]>();
        MaterialPropertyBlock mpb;
        bool applied;
        static readonly int BaseColor = Shader.PropertyToID("_BaseColor");
        static readonly Vector3[] Probes = { new Vector3(0.14f, -0.14f, 0.32f), new Vector3(-0.12f, -0.16f, 0.3f), new Vector3(0f, 0.05f, 0f) };

        public void Init(Transform camera) { cam = camera; mpb = new MaterialPropertyBlock(); }

        void LateUpdate()
        {
            if (cam == null) return;
            float dt = Time.deltaTime;
            scanT -= dt;
            if (scanT <= 0f) { scanT = 1f; Scan(); }
            probeT -= dt;
            if (probeT <= 0f) { probeT = 0.1f; target = Probe(); }
            shade = Mathf.Lerp(shade, target, dt > 0f ? 1f - Mathf.Exp(-dt * 6f) : 1f);
            if (shade > 0.985f) { if (applied) Clear(); return; }
            Apply();
        }

        float Probe()
        {
            var sun = RenderSettings.sun;
            if (sun == null || !sun.isActiveAndEnabled || sun.intensity <= 0.01f) return 1f;
            Vector3 toSun = -sun.transform.forward;
            if (toSun.y <= 0.02f) return 1f;
            int hits = 0;
            int mask = ~((1 << Layers.Player) | (1 << Layers.Viewmodel) | (1 << 2));
            foreach (var o in Probes)
                if (Physics.Raycast(cam.TransformPoint(o), toSun, 80f, mask, QueryTriggerInteraction.Ignore)) hits++;
            if (hits == 0) return 1f;
            // shaded surfaces keep only the ambient share of their light
            float sunL = sun.intensity * sun.color.grayscale * Mathf.Clamp01(toSun.y * 1.5f + 0.3f);
            float amb = RenderSettings.ambientSkyColor.grayscale * 0.5f + RenderSettings.ambientEquatorColor.grayscale * 0.5f;
            amb *= Mathf.Max(0.2f, RenderSettings.ambientIntensity);
            float ambientOnly = Mathf.Clamp(amb / Mathf.Max(0.001f, amb + sunL * 0.6f), 0.32f, 1f);
            return Mathf.Lerp(1f, ambientOnly, hits / (float)Probes.Length);
        }

        void Scan()
        {
            rends = GetComponentsInChildren<Renderer>(true);
            foreach (var r in rends)
            {
                if (r == null || baseCols.ContainsKey(r)) continue;
                var mats = r.sharedMaterials;
                var cols = new Color[mats.Length];
                for (int i = 0; i < mats.Length; i++)
                {
                    var m = mats[i];
                    // skip flashes, lenses and other transparent/unlit materials
                    bool lit = m != null && m.HasProperty(BaseColor) && m.renderQueue < 2500 && m.shader != null && m.shader.name.Contains("Lit") && !m.shader.name.Contains("Unlit");
                    cols[i] = lit ? m.GetColor(BaseColor) : new Color(-1f, 0f, 0f, 0f);
                }
                baseCols[r] = cols;
            }
        }

        void Apply()
        {
            applied = true;
            foreach (var r in rends)
            {
                if (r == null || !r.enabled || !r.gameObject.activeInHierarchy || !baseCols.TryGetValue(r, out var cols)) continue;
                for (int i = 0; i < cols.Length; i++)
                {
                    if (cols[i].r < 0f) continue;
                    var c = cols[i];
                    mpb.Clear();
                    mpb.SetColor(BaseColor, new Color(c.r * shade, c.g * shade, c.b * shade, c.a));
                    r.SetPropertyBlock(mpb, i);
                }
            }
        }

        void Clear()
        {
            applied = false;
            foreach (var r in rends)
            {
                if (r == null || !baseCols.TryGetValue(r, out var cols)) continue;
                for (int i = 0; i < cols.Length; i++) if (cols[i].r >= 0f) r.SetPropertyBlock(null, i);
            }
        }
    }
}
