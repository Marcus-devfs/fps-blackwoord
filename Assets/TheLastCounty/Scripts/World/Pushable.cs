using System.Collections.Generic;
using UnityEngine;

namespace TheLastCounty
{
    /// <summary>
    /// Light outdoor props (trash cans, barrels, crates, buckets, benches...) that a vehicle can push or throw.
    /// They stay kinematic (free for the physics engine) until a vehicle is about to touch them; then they become
    /// a light dynamic body, so the car shoves them aside instead of stopping dead against an immovable box.
    /// </summary>
    public class Pushable : MonoBehaviour
    {
        public static readonly List<Pushable> All = new List<Pushable>();
        public Rigidbody rb;
        public bool Released => rb != null && !rb.isKinematic;
        public float mass;

        static readonly Dictionary<string, float> LightProps = new Dictionary<string, float>
        {
            { "PH_trashcan", 14f }, { "PH_barrel", 45f }, { "PH_barrel3", 45f }, { "PH_crate2", 22f }, { "PH_crate", 22f },
            { "PH_bucket", 3f }, { "PH_box", 6f }, { "PH_bench", 35f }, { "PH_barrels", 70f },
        };

        /// <summary>Called once after the world is built: turns the outdoor light props into pushables.</summary>
        public static int SetupWorld()
        {
            All.Clear();
            Physics.SyncTransforms();
            int mask = Layers.ShootMask;
            foreach (var bc in Object.FindObjectsByType<BoxCollider>(FindObjectsSortMode.None))
            {
                var go = bc.gameObject;
                string n = go.name;
                int cut = n.IndexOf("_", 3);
                string key = cut > 0 ? n.Substring(0, cut) : n;
                if (!LightProps.TryGetValue(n, out float m) && !LightProps.TryGetValue(key, out m)) continue;
                if (go.GetComponent<Rigidbody>() != null || go.GetComponentInParent<Interactable>() != null) continue;
                // outdoors only: nothing above it (interiors keep their furniture where it is)
                Vector3 top = bc.bounds.center + Vector3.up * (bc.bounds.extents.y + 0.05f);
                bool roofed = false;
                foreach (var h in Physics.RaycastAll(top, Vector3.up, 12f, mask, QueryTriggerInteraction.Ignore))
                    if (!h.collider.transform.IsChildOf(go.transform)) { roofed = true; break; }
                if (roofed) continue;
                var p = go.AddComponent<Pushable>();
                p.mass = m;
                p.rb = go.AddComponent<Rigidbody>();
                p.rb.mass = m; p.rb.isKinematic = true; p.rb.interpolation = RigidbodyInterpolation.None;
                p.rb.collisionDetectionMode = CollisionDetectionMode.Discrete;   // cheap while it stands still (kinematic)
                p.rb.linearDamping = 0.15f; p.rb.angularDamping = 0.4f;
                All.Add(p);
            }
            return All.Count;
        }

        /// <summary>Lets the physics take the prop (a vehicle is about to hit it).</summary>
        public void Release()
        {
            if (rb == null || !rb.isKinematic) return;
            rb.isKinematic = false;
            rb.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
            rb.WakeUp();
        }

        void OnCollisionEnter(Collision c)
        {
            if (!Released) return;
            float v = c.relativeVelocity.magnitude;
            if (v > 3f) AudioManager.At(SoundBank.I?.CarCrash, transform.position, Mathf.Clamp01(v / 25f) * 0.5f, 0.15f, 2f, 40f);
        }
    }
}
