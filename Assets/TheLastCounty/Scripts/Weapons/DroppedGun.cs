using UnityEngine;

namespace TheLastCounty
{
    /// <summary>
    /// The gun of a man who fell: it drops with weight, knocks on the ground, settles and stays still. What is left in it is taken
    /// from the gun itself (E), with no box beside it and no blinking light over it.
    /// </summary>
    public class DroppedGun : MonoBehaviour
    {
        public NpcGun kind; public PickupItem loot;
        public static int Dropped, AtRest;
        Rigidbody rb; float t, still, knockT; int knocks; bool rest;

        public static DroppedGun Begin(Transform gun, Bounds b, NpcGun kind, Vector3 velocity)
        {
            var d = gun.gameObject.AddComponent<DroppedGun>(); d.kind = kind; Dropped++;
            var bc = gun.gameObject.AddComponent<BoxCollider>();
            // a little thinner than the model: it lies on its side, not on an invisible box
            bc.center = b.center; bc.size = Vector3.Max(Vector3.Scale(b.size, new Vector3(0.85f, 0.9f, 0.97f)), new Vector3(0.025f, 0.03f, 0.05f));
            bc.sharedMaterial = Steel();
            var pl = PlayerController.I; if (pl != null && pl.cc != null) Physics.IgnoreCollision(bc, pl.cc);
            var rb = gun.gameObject.AddComponent<Rigidbody>(); d.rb = rb;
            rb.mass = kind == NpcGun.Pistol ? 1.1f : 3.6f; rb.linearDamping = 0.05f; rb.angularDamping = 0.6f; rb.maxAngularVelocity = 12f; rb.maxDepenetrationVelocity = 2f;
            rb.interpolation = RigidbodyInterpolation.Interpolate; rb.collisionDetectionMode = CollisionDetectionMode.ContinuousSpeculative;
            rb.linearVelocity = velocity + Random.insideUnitSphere * 0.25f;
            rb.angularVelocity = Random.insideUnitSphere * 3f;
            return d;
        }
        static PhysicsMaterial steel;
        static PhysicsMaterial Steel()
        {
            if (steel == null) steel = new PhysicsMaterial("dropped_gun") { dynamicFriction = 0.6f, staticFriction = 0.7f, bounciness = 0.12f, bounceCombine = PhysicsMaterialCombine.Minimum };
            return steel;
        }

        /// <summary>Rounds left in the gun and the pockets.</summary>
        public void Fill(int amount)
        {
            if (loot != null) return;
            var pl = PlayerController.I; bool shells = kind == NpcGun.Shotgun && pl != null && pl.Weapons != null && pl.Weapons.Owns(WeaponCatalog.Shotgun);
            var go = new GameObject("GunLoot"); go.layer = Layers.Default;
            go.transform.SetParent(transform, false);
            loot = go.AddComponent<PickupItem>();
            loot.kind = shells ? ItemKind.Shells : ItemKind.Ammo; loot.itemId = shells ? "shells" : "ammo"; loot.amount = shells ? Mathf.Clamp(amount / 2, 2, 4) : amount;
            loot.displayName = shells ? "cartuchos da escopeta (" + loot.amount + ")" : "munição (" + loot.amount + ")";
            var s = go.AddComponent<SphereCollider>(); s.isTrigger = true; s.radius = 0.32f; s.center = new Vector3(0f, 0f, kind == NpcGun.Pistol ? 0f : 0.15f);
        }

        void OnCollisionEnter(Collision c)
        {
            float v = c.relativeVelocity.magnitude;
            if (knocks >= 3 || v < 0.7f || Time.time < knockT) return;
            knocks++; knockT = Time.time + 0.09f;
            var sb = SoundBank.I; if (sb == null) return;
            AudioManager.At(AudioManager.Pick(sb.GunDrop != null && sb.GunDrop.Length > 0 ? sb.GunDrop : sb.MetalHits), transform.position, Mathf.Clamp(v * 0.2f, 0.15f, 0.7f) / knocks, 0.08f, 2f, 28f);
        }

        void FixedUpdate()
        {
            if (rest || rb == null) return;
            t += Time.fixedDeltaTime;
            still = rb.linearVelocity.sqrMagnitude < 0.004f && rb.angularVelocity.sqrMagnitude < 0.05f ? still + Time.fixedDeltaTime : 0f;
            if (still < 0.25f && t < 8f) return;
            // at rest for good: a body kept awake by its own contacts trembled on uneven ground
            rest = true; AtRest++; rb.interpolation = RigidbodyInterpolation.None; rb.isKinematic = true; Destroy(rb);
            var bc = GetComponent<BoxCollider>(); if (bc != null) Destroy(bc);
        }

        float age;
        void Update()
        {
            age += Time.deltaTime;
            if (age > 75f && loot == null || transform.position.y < -80f) Destroy(gameObject);
        }
    }
}
