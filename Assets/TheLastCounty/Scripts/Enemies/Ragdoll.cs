using System.Collections.Generic;
using UnityEngine;

namespace TheLastCounty
{
    /// <summary>
    /// A man who dies falls by physics from the pose he was in, pushed by the shot where it hit, instead of playing the same clip
    /// every time. Eleven bodies joined at the hips, chest, neck, shoulders, elbows and knees; stiff for the first half second (a body
    /// folds, it does not drop like a cloth) and then loose. Once still it is frozen: no rigidbodies, joints or colliders stay behind.
    /// </summary>
    public class Ragdoll : MonoBehaviour
    {
        struct Part { public Rigidbody rb; public Joint joint; public Collider col; public GameObject colGo; }
        readonly List<Part> parts = new List<Part>();
        HumanBody body; float t, still; bool frozen; float floorY;
        public bool Frozen => frozen;
        public System.Action<Vector3> onSettled;
        public static int Started, Settled; public static float WorstSpeed;

        /// <summary>Null when the skeleton lacks a bone: the caller plays the death clip instead.</summary>
        public static Ragdoll Begin(HumanBody body, Vector3 velocity, Vector3 hitPoint, Vector3 hitDir, float push)
        {
            if (body == null || body.root == null || body.spine == null || body.head == null || body.armR == null || body.armL == null || body.foreR == null || body.foreL == null
                || body.handR == null || body.handL == null || body.thighL == null || body.thighR == null || body.shinL == null || body.shinR == null || body.footL == null || body.footR == null) return null;
            var r = body.gameObject.AddComponent<Ragdoll>(); r.body = body;
            r.Build(velocity, hitPoint, hitDir, push);
            Started++;
            return r;
        }

        void Build(Vector3 velocity, Vector3 hitPoint, Vector3 hitDir, float push)
        {
            var b = body; int n = b.bones.Length;
            // the joints are made in the rest pose (arms out, legs straight), so their limits mean the same whatever he was doing; then the pose comes back
            var pose = new Quaternion[n]; Vector3 rootPos = b.root.localPosition;
            for (int i = 0; i < n; i++) pose[i] = b.bones[i].localRotation;
            for (int i = 0; i < n; i++) b.bones[i].localRotation = Quaternion.identity;
            Vector3 X = b.transform.right, Y = b.transform.up, Z = b.transform.forward;

            var hips = Add(b.root, 13f); Capsule(hips, X, 0.12f, 0.34f, Vector3.zero);
            var chest = Add(b.spine, 24f); { Vector3 up = b.head.position - b.spine.position; Capsule(chest, Y, 0.14f, up.magnitude * 0.95f, up * 0.42f); }
            var head = Add(b.head, 5f); Sphere(head, 0.105f, Y * 0.1f + Z * 0.02f);
            Link(chest, hips, X, Z, -30f, 45f, 25f);
            Link(head, chest, X, Z, -45f, 35f, 30f);
            foreach (bool right in new[] { true, false })
            {
                Transform arm = right ? b.armR : b.armL, fore = right ? b.foreR : b.foreL, hand = right ? b.handR : b.handL;
                Transform thigh = right ? b.thighR : b.thighL, shin = right ? b.shinR : b.shinL, foot = right ? b.footR : b.footL;
                Vector3 along = (hand.position - arm.position).normalized;
                var ua = Add(arm, 2.6f); Limb(ua, fore.position, 0.045f, 0f);
                var fa = Add(fore, 2.2f); Limb(fa, hand.position, 0.038f, 0.14f);
                Link(ua, chest, along, Y, -40f, 40f, 85f);
                Link(fa, ua, right ? -Y : Y, along, -125f, 0f, 6f);
                var th = Add(thigh, 8.5f); Limb(th, shin.position, 0.07f, 0f);
                var sh = Add(shin, 5f); Limb(sh, foot.position, 0.05f, 0.05f);
                Link(th, hips, X, Z, -25f, 85f, 32f);
                Link(sh, th, X, Z, -120f, 0f, 4f);
            }
            for (int i = 0; i < n; i++) b.bones[i].localRotation = pose[i];
            b.root.localPosition = rootPos;
            Physics.SyncTransforms();

            for (int i = 0; i < parts.Count; i++)
                for (int k = i + 1; k < parts.Count; k++) Physics.IgnoreCollision(parts[i].col, parts[k].col);
            var pl = PlayerController.I; if (pl != null && pl.cc != null) foreach (var p in parts) Physics.IgnoreCollision(p.col, pl.cc);
            if (b.smr != null) b.smr.updateWhenOffscreen = true;   // the body leaves the bounds it was standing in

            // the walk he had, plus the shot: a shove on the part that was hit and a little on the whole man
            Rigidbody hit = parts[1].rb; float best = float.MaxValue;
            foreach (var p in parts) { p.rb.linearVelocity = velocity * 0.8f + hitDir * push * 0.22f; float d = (p.col.ClosestPoint(hitPoint) - hitPoint).sqrMagnitude; if (d < best) { best = d; hit = p.rb; } }
            if (hitDir.sqrMagnitude > 0.01f) hit.AddForceAtPosition(hitDir.normalized * push * Mathf.Lerp(7f, 16f, hit.mass / 24f), hitPoint, ForceMode.Impulse);
            floorY = transform.position.y;
        }

        Rigidbody Add(Transform bone, float mass)
        {
            var rb = bone.gameObject.GetComponent<Rigidbody>(); if (rb == null) rb = bone.gameObject.AddComponent<Rigidbody>();
            rb.mass = mass; rb.linearDamping = 0.15f; rb.angularDamping = 7f; rb.maxAngularVelocity = 14f; rb.maxDepenetrationVelocity = 2f;
            rb.interpolation = RigidbodyInterpolation.Interpolate; rb.collisionDetectionMode = CollisionDetectionMode.ContinuousSpeculative; rb.solverIterations = 16; rb.solverVelocityIterations = 4;
            return rb;
        }

        GameObject Holder(Rigidbody rb, Vector3 worldOffset, Quaternion rot)
        {
            var go = new GameObject("Rag"); go.layer = Layers.IgnoreRaycast;
            go.transform.SetParent(rb.transform, false); go.transform.SetPositionAndRotation(rb.transform.position + worldOffset, rot);
            return go;
        }
        void Keep(Rigidbody rb, Collider c) { c.sharedMaterial = Skin(); parts.Add(new Part { rb = rb, col = c, colGo = c.gameObject }); }
        void Capsule(Rigidbody rb, Vector3 dir, float radius, float height, Vector3 off)
        {
            var c = Holder(rb, off, Quaternion.FromToRotation(Vector3.up, dir)).AddComponent<CapsuleCollider>(); c.radius = radius; c.height = Mathf.Max(height, radius * 2f); Keep(rb, c);
        }
        void Sphere(Rigidbody rb, float radius, Vector3 off) { var c = Holder(rb, off, Quaternion.identity).AddComponent<SphereCollider>(); c.radius = radius; Keep(rb, c); }
        void Limb(Rigidbody rb, Vector3 end, float radius, float extra)
        {
            Vector3 d = end - rb.transform.position; float len = d.magnitude + extra; Capsule(rb, d.normalized, radius, len, d.normalized * len * 0.5f);
        }
        static PhysicsMaterial skin;
        static PhysicsMaterial Skin()
        {
            if (skin == null) skin = new PhysicsMaterial("ragdoll") { dynamicFriction = 0.85f, staticFriction = 0.9f, bounciness = 0f, frictionCombine = PhysicsMaterialCombine.Maximum, bounceCombine = PhysicsMaterialCombine.Minimum };
            return skin;
        }

        void Link(Rigidbody rb, Rigidbody to, Vector3 axis, Vector3 swing, float lo, float hi, float sw)
        {
            var j = rb.gameObject.AddComponent<CharacterJoint>();
            j.axis = rb.transform.InverseTransformDirection(axis); j.swingAxis = rb.transform.InverseTransformDirection(swing);
            j.connectedBody = to; j.enableProjection = true; j.projectionDistance = 0.04f; j.projectionAngle = 20f; j.enablePreprocessing = false;
            j.lowTwistLimit = new SoftJointLimit { limit = lo }; j.highTwistLimit = new SoftJointLimit { limit = hi };
            j.swing1Limit = new SoftJointLimit { limit = sw }; j.swing2Limit = new SoftJointLimit { limit = sw };
            for (int i = 0; i < parts.Count; i++) if (parts[i].rb == rb) { var p = parts[i]; p.joint = j; parts[i] = p; }
        }

        void FixedUpdate()
        {
            if (frozen) return;
            t += Time.fixedDeltaTime;
            float drag = Mathf.Lerp(7f, 0.9f, Mathf.Clamp01((t - 0.12f) / 0.5f)), v = 0f; bool lost = false;
            foreach (var p in parts)
            {
                if (p.rb == null) { lost = true; continue; }
                p.rb.angularDamping = drag; if (t > 2.5f) p.rb.linearDamping = (t - 2.5f) * 4f;   // half on a kerb it would creep for seconds
                float s = p.rb.linearVelocity.magnitude; v = Mathf.Max(v, s);
                if (s > 9f && t > 0.05f) p.rb.linearVelocity *= 9f / s;      // never a flying body
            }
            WorstSpeed = Mathf.Max(WorstSpeed, v);
            still = v < 0.12f + Mathf.Max(0f, t - 2f) * 0.12f ? still + Time.fixedDeltaTime : 0f;
            if (lost || still > 0.4f || t > 4.5f || body.root.position.y < floorY - 30f) Freeze();
        }

        void Freeze()
        {
            if (frozen) return;
            frozen = true; Settled++;
            foreach (var p in parts) { if (p.joint != null) Destroy(p.joint); if (p.colGo != null) Destroy(p.colGo); }
            foreach (var p in parts) if (p.rb != null) { p.rb.isKinematic = true; Destroy(p.rb); }
            parts.Clear();
            onSettled?.Invoke(body.spine.position);
        }
    }
}
