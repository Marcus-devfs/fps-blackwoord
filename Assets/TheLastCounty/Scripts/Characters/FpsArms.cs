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
        HumanBody body;
        Transform upR, foreR, handR, upL, foreL, handL;
        float lenUpR, lenForeR, lenUpL, lenForeL;
        Transform[] fingersR, fingersL;

        static Mesh armsMesh;

        public static FpsArms Create(Transform parent, Transform gun, int layer)
        {
            if (!CharacterModels.Has("harper")) return null;
            var body = CharacterModels.Spawn("harper", parent, layer);
            if (body == null) return null;
            var def = body.def;
            if (armsMesh == null) armsMesh = BuildArmsMesh(def);
            body.smr.sharedMesh = armsMesh;
            body.smr.sharedMaterials = new[] { def.mats[0] };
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

        /// <summary>Rotation that points the rest hand's fingers along fingerDir with the back of the hand toward backDir.</summary>
        public static Quaternion HandFrame(bool right, Vector3 fingerDir, Vector3 backDir)
        {
            return Quaternion.LookRotation(fingerDir.normalized, backDir.normalized) * Quaternion.Inverse(Quaternion.LookRotation(right ? Vector3.right : Vector3.left, Vector3.up));
        }

        static Transform[] Fingers(HumanBody b, string s)
        {
            var l = new List<Transform>();
            foreach (var t in b.bones) if (t.name.EndsWith("." + s) && (t.name.StartsWith("finger"))) l.Add(t);
            return l.ToArray();
        }

        /// <summary>Copy of the character mesh keeping only forearm/hand/upper-arm triangles of the body submesh.</summary>
        static Mesh BuildArmsMesh(CharacterModels.Def d)
        {
            var src = d.mesh;
            var bw = src.boneWeights;
            var keep = new bool[d.bones.Length];
            for (int i = 0; i < d.bones.Length; i++)
            {
                string n = d.bones[i];
                keep[i] = n.StartsWith("upperarm") || n.StartsWith("lowerarm") || n.StartsWith("wrist") || n.StartsWith("finger") || n.StartsWith("metacarpal");
            }
            var tris = src.GetTriangles(0);
            var outT = new List<int>(tris.Length / 3);
            for (int t = 0; t < tris.Length; t += 3)
            {
                bool ok = true;
                for (int k = 0; k < 3 && ok; k++)
                {
                    var w = bw[tris[t + k]];
                    float s = (keep[w.boneIndex0] ? w.weight0 : 0) + (keep[w.boneIndex1] ? w.weight1 : 0) + (keep[w.boneIndex2] ? w.weight2 : 0) + (keep[w.boneIndex3] ? w.weight3 : 0);
                    ok = s > 0.6f;
                }
                if (ok) { outT.Add(tris[t]); outT.Add(tris[t + 1]); outT.Add(tris[t + 2]); }
            }
            var m = Object.Instantiate(src) as Mesh;
            m.name = "FpsArms";
            m.subMeshCount = 1;
            m.SetTriangles(outT, 0);
            m.RecalculateBounds();
            return m;
        }

        void LateUpdate()
        {
            if (gripR == null) return;
            Vector3 down = -transform.up;
            SolveArm(upR, foreR, handR, lenUpR, lenForeR, gripR.position, gripR.rotation, (down + transform.right * 0.6f).normalized, true);
            Vector3 lp = gripL.position; Quaternion lr = gripL.rotation;
            if (magGrab != null && leftOnMag > 0f)
            {
                lp = Vector3.Lerp(lp, magGrab.position, leftOnMag);
                lr = Quaternion.Slerp(lr, magGrab.rotation, leftOnMag);
            }
            if (leftAway > 0f) lp = Vector3.Lerp(lp, upL.position + (-transform.up * 0.5f + transform.forward * 0.1f), leftAway);
            SolveArm(upL, foreL, handL, lenUpL, lenForeL, lp, lr, (down - transform.right * 0.6f).normalized, false);
            // grip: right index finger rests on the trigger guard, the rest wrap the grip
            Curl(fingersR, -1f, true);
            Curl(fingersL, 1f, false);
        }

        static void Curl(Transform[] f, float sign, bool trigger)
        {
            // fitted offline against the real pistol: right thumb along the left side of the frame, left thumb forward under it
            foreach (var t in f)
            {
                string n = t.name; int finger = n[6] - '0'; int seg = n[8] - '0';
                if (finger == 1)
                {
                    t.localRotation = seg == 1 ? (trigger ? Quaternion.Euler(0f, 20f, 0f) : Quaternion.Euler(-80f, -40f, 0f)) : Quaternion.Euler(0f, sign * -10f, sign * 15f);
                    continue;
                }
                float ang = (finger == 2 && trigger) ? (seg == 1 ? 35f : seg == 2 ? 45f : 20f) : (seg == 1 ? 70f : seg == 2 ? 85f : 55f);
                t.localRotation = Quaternion.Euler(0, 0, sign * ang);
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
}
