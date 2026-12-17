using UnityEngine;
using UnityEngine.Rendering;

namespace TheLastCounty
{
    public class Hitbox : MonoBehaviour
    {
        public bool isHead; public float multiplier = 1f; public Surface surface = Surface.Flesh;
    }

    /// <summary>Procedurally animated skeleton made of primitive parts (walk, crawl, attack, hurt, death).</summary>
    public class EnemyRig : MonoBehaviour
    {
        public Transform visual, hips, torso, neck, head, jaw, uArmL, lArmL, uArmR, lArmR, thighL, shinL, thighR, shinR, weapon;
        public float hipHeight = 1f;
        public float stride = 1f;
        public bool creature;
        public float twitch = 0.5f;
        float phase, twitchT; Vector3 headTwitch, headTwitchTarget;
        float hurtT; Vector3 hurtAxis;
        public float crawl;  // 0 upright .. 1 on all fours
        float deathT = -1f; float deathSide = 1f;
        Quaternion headBase;

        public HumanAnimator human;   // real skinned character (null = primitive body)
        public EnemyGunHold gun;      // real firearm held with both hands (skinned humans only)
        public Transform muzzle;      // where shots leave from (null = old estimate)

        public void Hurt(Vector3 dirLocal) { if (human != null) { human.Hurt(dirLocal); return; } hurtT = 1f; hurtAxis = new Vector3(dirLocal.z, 0, -dirLocal.x); }
        public void Die() { if (gun != null) gun.Release(); if (human != null) { human.Die(); return; } deathT = 0f; deathSide = Random.value < 0.5f ? 1f : -1f; }

        public void Animate(float speed, float attack, float dt, bool aiming = false)
        {
            if (human != null)
            {
                if (gun != null && !gun.Released)
                {
                    // the gun hold drives arms, torso and head: no melee swing clip, no generic mocap aim
                    gun.aim = aiming || attack > 0f;
                    human.AttackPhase(0f);
                    human.aiming = false;
                    return;
                }
                human.AttackPhase(attack);
                human.aiming = aiming && attack <= 0f;
                if (creature) human.leanForward = Mathf.Lerp(8f, 28f, crawl);
                return;
            }
            if (deathT >= 0f)
            {
                deathT += dt;
                float k = Mathf.Clamp01(deathT / 0.9f);
                float e = 1f - (1f - k) * (1f - k) * (1f - k);
                visual.localRotation = Quaternion.Euler(-85f * e * (creature ? 1f : 1f), 0, 12f * deathSide * e);
                visual.localPosition = new Vector3(0, -hipHeight * 0.05f * e, 0);
                Limp(uArmL, 40f * e, -30f); Limp(uArmR, 40f * e, 30f);
                Limp(thighL, -10f * e, -5f); Limp(thighR, 20f * e, 5f);
                if (head != null) head.localRotation = headBase * Quaternion.Euler(30f * e, 40f * deathSide * e, 0);
                return;
            }
            float spd = Mathf.Clamp01(speed);
            phase += dt * (2f + speed * 6.5f) / stride;
            float s = Mathf.Sin(phase), c = Mathf.Cos(phase);
            float amp = Mathf.Lerp(8f, 38f, spd);

            // hurt flinch
            hurtT = Mathf.MoveTowards(hurtT, 0f, dt * 4f);
            Quaternion hurtRot = Quaternion.AngleAxis(hurtT * 22f, hurtAxis == Vector3.zero ? Vector3.right : hurtAxis.normalized);

            // body
            float lean = Mathf.Lerp(4f, creature ? 18f : 10f, spd) + crawl * 55f;
            visual.localPosition = new Vector3(0, Mathf.Abs(c) * 0.05f * spd - crawl * hipHeight * 0.35f, 0);
            visual.localRotation = Quaternion.identity;
            if (hips != null) hips.localRotation = Quaternion.Euler(0, s * 6f * spd, 0);
            if (torso != null) torso.localRotation = hurtRot * Quaternion.Euler(lean + Mathf.Sin(Time.time * 1.7f) * 1.5f, -s * 8f * spd, c * 3f * spd);

            // legs
            Leg(thighL, shinL, s, amp);
            Leg(thighR, shinR, -s, amp);

            // arms
            float armSwing = amp * 0.8f;
            if (attack > 0f)
            {
                // windup 0..0.45, strike 0.45..0.65, recover
                float raise = attack < 0.45f ? attack / 0.45f : (attack < 0.65f ? 1f - (attack - 0.45f) / 0.2f * 1.6f : -0.6f * (1f - (attack - 0.65f) / 0.35f));
                float r = Mathf.Clamp(raise, -0.6f, 1f);
                if (uArmR != null) uArmR.localRotation = Quaternion.Euler(-150f * r - 20f, 20f, 25f);
                if (lArmR != null) lArmR.localRotation = Quaternion.Euler(-40f * Mathf.Abs(r), 0, 0);
                if (uArmL != null) uArmL.localRotation = Quaternion.Euler(-120f * r - 10f, -20f, -25f);
                if (lArmL != null) lArmL.localRotation = Quaternion.Euler(-30f * Mathf.Abs(r), 0, 0);
            }
            else if (aiming)
            {
                if (uArmR != null) uArmR.localRotation = Quaternion.Euler(-85f - lean, 0, 5f);
                if (lArmR != null) lArmR.localRotation = Quaternion.identity;
                if (uArmL != null) uArmL.localRotation = Quaternion.Euler(-70f - lean, 25f, -5f);
                if (lArmL != null) lArmL.localRotation = Quaternion.Euler(-30f, 0, 0);
            }
            else
            {
                float crawlArm = crawl * (-70f);
                if (uArmL != null) uArmL.localRotation = Quaternion.Euler(-s * armSwing + crawlArm - (creature ? 10f : 0f), 0, -6f - (creature ? 8f : 0f));
                if (uArmR != null) uArmR.localRotation = Quaternion.Euler(s * armSwing + crawlArm - (creature ? 10f : 0f), 0, 6f + (creature ? 8f : 0f));
                if (lArmL != null) lArmL.localRotation = Quaternion.Euler(-15f - Mathf.Max(0, s) * 25f * spd - (creature ? 25f : 0f), 0, 0);
                if (lArmR != null) lArmR.localRotation = Quaternion.Euler(-15f - Mathf.Max(0, -s) * 25f * spd - (creature ? 25f : 0f), 0, 0);
            }

            // twitchy head
            twitchT -= dt;
            if (twitchT <= 0f)
            {
                twitchT = Random.Range(0.08f, 1.2f) / Mathf.Max(0.2f, twitch);
                headTwitchTarget = Random.value < twitch * 0.5f ? new Vector3(Random.Range(-20f, 20f), Random.Range(-35f, 35f), Random.Range(-40f, 40f)) : Vector3.zero;
            }
            headTwitch = Vector3.Lerp(headTwitch, headTwitchTarget, dt * 25f);
            if (head != null) head.localRotation = headBase * Quaternion.Euler(headTwitch - new Vector3(crawl * 50f, 0, 0));
            if (jaw != null) jaw.localRotation = Quaternion.Euler(10f + (attack > 0f ? 35f * Mathf.Sin(attack * Mathf.PI) : Mathf.Abs(Mathf.Sin(Time.time * 3f)) * 6f), 0, 0);
        }

        void Leg(Transform thigh, Transform shin, float s, float amp)
        {
            if (thigh == null) return;
            thigh.localRotation = Quaternion.Euler(s * amp - crawl * 40f, 0, 0);
            if (shin != null) shin.localRotation = Quaternion.Euler(Mathf.Max(0f, -s) * amp * 1.4f + 5f + crawl * 60f + (creature ? 15f : 0f), 0, 0);
        }

        static void Limp(Transform t, float x, float z) { if (t != null) t.localRotation = Quaternion.Euler(x, 0, z); }

        public void CaptureBase() { if (head != null) headBase = head.localRotation; }
    }

    /// <summary>Builds the visual body of each enemy type from primitives.</summary>
    public static class EnemyBodies
    {
        static Material creatureSkin, creatureClaw, eyeGlow, possessedSkin, jeans, flannelRed, flannelGreen, boots, hair, hatMat, gunMetal, bossCracks, eyeDim;

        static void EnsureMats()
        {
            if (creatureSkin != null) return;
            creatureSkin = Mats.Lit(new Color(0.42f, 0.4f, 0.38f), ProceduralTextures.Skin(new Color(0.42f, 0.38f, 0.36f), new Color(0.08f, 0.05f, 0.05f), 61), 1.5f, 0.35f);
            creatureClaw = Mats.Lit(new Color(0.75f, 0.7f, 0.6f), null, 1f, 0.5f);
            eyeGlow = Mats.Emissive(new Color(1f, 0.4f, 0.1f), new Color(6f, 1.6f, 0.3f));
            eyeDim = Mats.Emissive(new Color(0.02f, 0.02f, 0.02f), new Color(0.6f, 0.05f, 0.02f));
            possessedSkin = Mats.Lit(new Color(0.75f, 0.68f, 0.64f), ProceduralTextures.Skin(new Color(0.7f, 0.64f, 0.6f), new Color(0.15f, 0.1f, 0.2f), 62), 2f, 0.3f);
            jeans = Mats.Lit(new Color(0.3f, 0.35f, 0.48f), ProceduralTextures.Fabric(new Color(0.35f, 0.4f, 0.55f), new Color(0.28f, 0.32f, 0.45f), 63), 4f, 0.05f);
            flannelRed = Mats.Lit(Color.white, ProceduralTextures.Fabric(new Color(0.55f, 0.08f, 0.06f), new Color(0.08f, 0.06f, 0.05f), 64), 3f, 0.05f);
            flannelGreen = Mats.Lit(Color.white, ProceduralTextures.Fabric(new Color(0.15f, 0.3f, 0.15f), new Color(0.1f, 0.1f, 0.08f), 65), 3f, 0.05f);
            boots = Mats.Lit(new Color(0.22f, 0.15f, 0.1f), null, 1f, 0.35f);
            hair = Mats.Lit(new Color(0.15f, 0.12f, 0.1f), null, 1f, 0.2f);
            hatMat = Mats.Lit(new Color(0.4f, 0.3f, 0.2f), null, 1f, 0.15f);
            gunMetal = Mats.Lit(new Color(0.12f, 0.12f, 0.13f), null, 1f, 0.5f, 0.6f);
            bossCracks = Mats.Emissive(new Color(0.15f, 0.08f, 0.06f), new Color(3f, 0.7f, 0.1f), ProceduralTextures.Skin(new Color(0.2f, 0.18f, 0.17f), new Color(1f, 0.5f, 0.1f), 66), 1.2f);
        }

        static Transform Seg(Transform parent, string name, Vector3 pos) => parent.NewChild(name, pos);

        static GameObject Hit(Transform t, PrimitiveType type, Vector3 pos, Vector3 scale, bool head, Surface surf, float mult = 1f)
        {
            var go = new GameObject(head ? "HeadHitbox" : "Hitbox");
            go.layer = EnemyBase.EnemyLayer;
            go.transform.SetParent(t, false);
            go.transform.localPosition = pos;
            Collider c;
            if (type == PrimitiveType.Sphere) { var sc = go.AddComponent<SphereCollider>(); sc.radius = scale.x * 0.5f; c = sc; }
            else if (type == PrimitiveType.Capsule) { var cc = go.AddComponent<CapsuleCollider>(); cc.radius = scale.x * 0.5f; cc.height = scale.y * 2f; c = cc; }
            else { var bc = go.AddComponent<BoxCollider>(); bc.size = scale; c = bc; }
            var hb = go.AddComponent<Hitbox>(); hb.isHead = head; hb.surface = surf; hb.multiplier = head ? 2.6f : mult;
            return go;
        }

        /// <summary>Real skinned human/creature (MakeHuman CC0 + CMU mocap). Returns null when the model is missing.</summary>
        public static EnemyRig BuildHuman(Transform root, string id, float scale, bool creature, bool gunner, bool boss, bool criminal = false, NpcGun gunKind = NpcGun.Pistol)
        {
            if (!CharacterModels.Has(id)) return null;
            EnsureMats();
            var vis = Seg(root, "Visual", Vector3.zero); vis.localScale = Vector3.one * scale;
            var body = CharacterModels.Spawn(id, vis);
            if (body == null) { Object.Destroy(vis.gameObject); return null; }
            var anim = HumanAnimator.Attach(body, root);
            var rig = root.gameObject.AddComponent<EnemyRig>();
            rig.human = anim; rig.visual = vis; rig.creature = creature;
            rig.hipHeight = body.hipHeight * scale; rig.stride = scale;
            rig.hips = body.root; rig.torso = body.spine; rig.neck = body.neck; rig.head = body.head; rig.jaw = body.jaw;
            rig.uArmL = body.armL; rig.lArmL = body.foreL; rig.uArmR = body.armR; rig.lArmR = body.foreR;
            rig.thighL = body.thighL; rig.shinL = body.shinL; rig.thighR = body.thighR; rig.shinR = body.shinR;
            if (creature) { anim.SetClips("prowl", "zombie", "run"); anim.headTwitch = boss ? 0.4f : 0.8f; anim.runScale = 1.15f; }
            else if (gunner || criminal) anim.SetClips("idle", "walk", "run");
            else { anim.SetClips("look", "zombie", "run2"); anim.headTwitch = 0.6f; }
            var surf = creature ? Surface.Creature : Surface.Flesh;
            HitCap(body.head, new Vector3(0, 0.1f, 0.02f), 0.125f, 0f, 1, true, surf, 1f);
            HitCap(body.spine, new Vector3(0, 0.18f, 0f), 0.18f, 0.62f, 1, false, surf, 1f);
            HitCap(body.root, new Vector3(0, -0.02f, 0f), 0.17f, 0.42f, 0, false, surf, 0.8f);
            foreach (var (a, b) in new[] { (body.thighL, body.shinL), (body.thighR, body.shinR), (body.shinL, body.footL), (body.shinR, body.footR) })
                if (a != null && b != null) HitCap(a, b.localPosition * 0.5f, 0.075f, b.localPosition.magnitude + 0.1f, 1, false, surf, 0.75f);
            foreach (var (a, b) in new[] { (body.armL, body.foreL), (body.armR, body.foreR), (body.foreL, body.handL), (body.foreR, body.handR) })
                if (a != null && b != null) HitCap(a, b.localPosition * 0.5f, 0.06f, b.localPosition.magnitude + 0.08f, 0, false, surf, 0.75f);
            if (gunner && body.handR != null && !creature)
            {
                rig.gun = EnemyGunHold.Attach(root.gameObject, body, anim, gunKind);
                if (rig.gun != null) { rig.weapon = rig.gun.gun; rig.muzzle = rig.gun.muzzle; }
            }
            if (gunner && body.handR != null && rig.gun == null)
            {
                rig.weapon = Seg(body.handR, "Revolver", new Vector3(0.075f, -0.03f, 0.01f));
                rig.weapon.localRotation = Quaternion.LookRotation(Vector3.right, Vector3.forward);
                Prim.Part(rig.weapon, PrimitiveType.Cube, new Vector3(0, 0.02f, 0.06f), new Vector3(0.028f, 0.035f, 0.2f), gunMetal);
                Prim.Part(rig.weapon, PrimitiveType.Cylinder, new Vector3(0, 0.02f, 0.0f), new Vector3(0.045f, 0.022f, 0.045f), gunMetal, Quaternion.Euler(90, 0, 0));
                Prim.Part(rig.weapon, PrimitiveType.Cube, new Vector3(0, -0.04f, -0.035f), new Vector3(0.026f, 0.08f, 0.035f), hatMat, Quaternion.Euler(-15, 0, 0));
            }
            if (criminal && !gunner && body.handR != null)
            {
                // a length of iron pipe / crowbar for the melee thugs
                rig.weapon = Seg(body.handR, "Crowbar", new Vector3(0.06f, -0.03f, 0.01f));
                rig.weapon.localRotation = Quaternion.LookRotation(Vector3.right, Vector3.forward);
                Prim.Part(rig.weapon, PrimitiveType.Cylinder, new Vector3(0, 0, 0.18f), new Vector3(0.025f, 0.3f, 0.025f), gunMetal, Quaternion.Euler(90, 0, 0));
                Prim.Part(rig.weapon, PrimitiveType.Cube, new Vector3(0, 0.03f, 0.47f), new Vector3(0.022f, 0.08f, 0.03f), gunMetal, Quaternion.Euler(-30, 0, 0));
            }
            if (creature && body.head != null)
            {
                // antler-like bone growths: the creature reads as something that used to be a man
                for (int side = -1; side <= 1; side += 2)
                {
                    var a = Seg(body.head, "Antler", new Vector3(0.06f * side, 0.2f, -0.01f));
                    a.localRotation = Quaternion.Euler(-20f, 0, -28f * side);
                    Prim.Part(a, PrimitiveType.Capsule, new Vector3(0, 0.12f, 0), new Vector3(0.025f, 0.13f, 0.025f), creatureClaw);
                    var b = Seg(a, "Tine", new Vector3(0, 0.2f, 0)); b.localRotation = Quaternion.Euler(-10f, 0, 35f * side);
                    Prim.Part(b, PrimitiveType.Capsule, new Vector3(0, 0.08f, 0), new Vector3(0.02f, 0.09f, 0.02f), creatureClaw);
                    var c = Seg(a, "Tine2", new Vector3(0, 0.12f, 0)); c.localRotation = Quaternion.Euler(-35f, 0, -30f * side);
                    Prim.Part(c, PrimitiveType.Capsule, new Vector3(0, 0.06f, 0), new Vector3(0.018f, 0.07f, 0.018f), creatureClaw);
                }
            }
            rig.CaptureBase();
            return rig;
        }

        static void HitCap(Transform t, Vector3 center, float radius, float height, int dir, bool head, Surface surf, float mult)
        {
            if (t == null) return;
            var go = new GameObject(head ? "HeadHitbox" : "Hitbox");
            go.layer = EnemyBase.EnemyLayer;
            go.transform.SetParent(t, false);
            go.transform.localPosition = center;
            if (height <= 0f) { var sc = go.AddComponent<SphereCollider>(); sc.radius = radius; }
            else { var cc = go.AddComponent<CapsuleCollider>(); cc.radius = radius; cc.height = height; cc.direction = dir; }
            var hb = go.AddComponent<Hitbox>(); hb.isHead = head; hb.surface = surf; hb.multiplier = head ? 2.6f : mult;
        }

        public static EnemyRig BuildCreature(Transform root, float scale, bool boss)
        {
            EnsureMats();
            var skin = boss ? bossCracks : creatureSkin;
            var rig = root.gameObject.AddComponent<EnemyRig>();
            rig.creature = true; rig.twitch = boss ? 0.6f : 1f; rig.hipHeight = 1.25f * scale; rig.stride = 1.2f * scale;
            var vis = Seg(root, "Visual", Vector3.zero); vis.localScale = Vector3.one * scale;
            rig.visual = vis;
            rig.hips = Seg(vis, "Hips", new Vector3(0, 1.25f, 0));
            Prim.Part(rig.hips, PrimitiveType.Sphere, Vector3.zero, new Vector3(0.38f, 0.26f, 0.3f), skin);
            rig.torso = Seg(rig.hips, "Torso", new Vector3(0, 0.08f, 0));
            Prim.Part(rig.torso, PrimitiveType.Capsule, new Vector3(0, 0.45f, 0.02f), new Vector3(0.36f, 0.42f, 0.26f), skin);
            for (int i = 0; i < 4; i++) Prim.Part(rig.torso, PrimitiveType.Capsule, new Vector3(0, 0.35f + i * 0.09f, 0.11f), new Vector3(0.05f, 0.17f, 0.05f), skin, Quaternion.Euler(0, 0, 90));
            Prim.Part(rig.torso, PrimitiveType.Sphere, new Vector3(0, 0.82f, -0.05f), new Vector3(0.48f, 0.22f, 0.3f), skin); // hunched shoulders
            Hit(rig.torso, PrimitiveType.Capsule, new Vector3(0, 0.45f, 0), new Vector3(0.45f, 0.5f, 0.45f), false, Surface.Creature);
            rig.neck = Seg(rig.torso, "Neck", new Vector3(0, 0.9f, 0.08f));
            Prim.Part(rig.neck, PrimitiveType.Capsule, new Vector3(0, 0.08f, 0.04f), new Vector3(0.1f, 0.12f, 0.1f), skin, Quaternion.Euler(40, 0, 0));
            rig.head = Seg(rig.neck, "Head", new Vector3(0, 0.18f, 0.12f));
            Prim.Part(rig.head, PrimitiveType.Sphere, new Vector3(0, 0.02f, 0.06f), new Vector3(0.22f, 0.24f, 0.36f), skin);
            Prim.Part(rig.head, PrimitiveType.Sphere, new Vector3(0, -0.02f, 0.2f), new Vector3(0.14f, 0.12f, 0.22f), creatureClaw); // skull snout
            Prim.Part(rig.head, PrimitiveType.Sphere, new Vector3(0.055f, 0.05f, 0.17f), Vector3.one * 0.045f, eyeGlow, null, "eye", false);
            Prim.Part(rig.head, PrimitiveType.Sphere, new Vector3(-0.055f, 0.05f, 0.17f), Vector3.one * 0.045f, eyeGlow, null, "eye", false);
            rig.jaw = Seg(rig.head, "Jaw", new Vector3(0, -0.07f, 0.05f));
            Prim.Part(rig.jaw, PrimitiveType.Cube, new Vector3(0, -0.02f, 0.12f), new Vector3(0.1f, 0.03f, 0.22f), creatureClaw);
            for (int i = 0; i < 5; i++) Prim.Part(rig.jaw, PrimitiveType.Cube, new Vector3(-0.04f + i * 0.02f, 0.01f, 0.2f), new Vector3(0.008f, 0.04f, 0.008f), creatureClaw, null, "tooth", false);
            // antlers
            int tines = boss ? 4 : 2;
            foreach (float side in new[] { -1f, 1f })
            {
                var a = Seg(rig.head, "Antler", new Vector3(0.07f * side, 0.1f, 0.02f));
                a.localRotation = Quaternion.Euler(-25f, 0, -30f * side);
                float len = boss ? 0.6f : 0.3f;
                Prim.Part(a, PrimitiveType.Cylinder, new Vector3(0, len * 0.5f, 0), new Vector3(0.025f, len * 0.5f, 0.025f), creatureClaw);
                for (int t = 0; t < tines; t++)
                    Prim.Part(a, PrimitiveType.Cylinder, new Vector3(0, len * (0.4f + t * 0.18f), 0.03f), new Vector3(0.015f, 0.09f, 0.015f), creatureClaw, Quaternion.Euler(50f, 0, side * 20f));
            }
            Hit(rig.head, PrimitiveType.Sphere, new Vector3(0, 0, 0.08f), Vector3.one * 0.3f, true, Surface.Creature);
            var eyeL = new GameObject("EyeLight").AddComponent<Light>();
            eyeL.transform.SetParent(rig.head, false); eyeL.transform.localPosition = new Vector3(0, 0.05f, 0.35f);
            eyeL.type = LightType.Point; eyeL.color = new Color(1f, 0.35f, 0.1f); eyeL.range = boss ? 5f : 2.2f; eyeL.intensity = boss ? 2f : 0.8f; eyeL.shadows = LightShadows.None;

            // arms: long, ending in claws
            BuildArm(rig.torso, new Vector3(0.24f, 0.78f, 0), 1f, skin, true, out rig.uArmR, out rig.lArmR);
            BuildArm(rig.torso, new Vector3(-0.24f, 0.78f, 0), -1f, skin, true, out rig.uArmL, out rig.lArmL);
            // digitigrade legs
            BuildLeg(rig.hips, new Vector3(0.14f, -0.05f, 0), skin, creatureClaw, 0.62f, 0.7f, out rig.thighR, out rig.shinR, true);
            BuildLeg(rig.hips, new Vector3(-0.14f, -0.05f, 0), skin, creatureClaw, 0.62f, 0.7f, out rig.thighL, out rig.shinL, true);
            Hit(rig.hips, PrimitiveType.Capsule, new Vector3(0, -0.4f, 0), new Vector3(0.4f, 0.45f, 0.4f), false, Surface.Creature, 0.8f);
            rig.CaptureBase();
            return rig;
        }

        static void BuildArm(Transform torso, Vector3 shoulder, float side, Material skin, bool claws, out Transform upper, out Transform lower)
        {
            upper = Seg(torso, "UpperArm", shoulder);
            Prim.Part(upper, PrimitiveType.Capsule, new Vector3(0, -0.32f, 0), new Vector3(0.09f, 0.34f, 0.09f), skin);
            lower = Seg(upper, "LowerArm", new Vector3(0, -0.66f, 0));
            Prim.Part(lower, PrimitiveType.Capsule, new Vector3(0, -0.36f, 0), new Vector3(0.07f, 0.38f, 0.07f), skin);
            Prim.Part(lower, PrimitiveType.Sphere, new Vector3(0, -0.76f, 0.02f), new Vector3(0.1f, 0.12f, 0.06f), skin);
            if (claws)
            {
                var cm = creatureClaw ?? skin;
                for (int i = 0; i < 4; i++)
                    Prim.Part(lower, PrimitiveType.Cylinder, new Vector3(-0.035f + i * 0.023f, -0.9f, 0.04f), new Vector3(0.012f, 0.1f, 0.012f), cm, Quaternion.Euler(-25f, 0, 0), "claw", false);
            }
        }

        static void BuildLeg(Transform hips, Vector3 at, Material skin, Material foot, float thighLen, float shinLen, out Transform thigh, out Transform shin, bool digitigrade)
        {
            thigh = Seg(hips, "Thigh", at);
            Prim.Part(thigh, PrimitiveType.Capsule, new Vector3(0, -thighLen * 0.5f, 0), new Vector3(0.14f, thighLen * 0.5f, 0.14f), skin);
            shin = Seg(thigh, "Shin", new Vector3(0, -thighLen, 0));
            Prim.Part(shin, PrimitiveType.Capsule, new Vector3(0, -shinLen * 0.5f, digitigrade ? -0.05f : 0f), new Vector3(0.1f, shinLen * 0.5f, 0.1f), skin, digitigrade ? Quaternion.Euler(-12, 0, 0) : (Quaternion?)null);
            Prim.Part(shin, PrimitiveType.Cube, new Vector3(0, -shinLen + 0.03f, 0.06f), new Vector3(0.11f, 0.06f, 0.24f), foot);
        }

        public static EnemyRig BuildPossessed(Transform root, int variant, bool gunner)
        {
            EnsureMats();
            var rig = root.gameObject.AddComponent<EnemyRig>();
            rig.creature = false; rig.twitch = 0.7f; rig.hipHeight = 0.95f; rig.stride = 0.9f;
            var vis = Seg(root, "Visual", Vector3.zero);
            rig.visual = vis;
            var shirt = variant % 2 == 0 ? flannelRed : flannelGreen;
            rig.hips = Seg(vis, "Hips", new Vector3(0, 0.95f, 0));
            Prim.Part(rig.hips, PrimitiveType.Cube, Vector3.zero, new Vector3(0.34f, 0.18f, 0.2f), jeans);
            rig.torso = Seg(rig.hips, "Torso", new Vector3(0, 0.08f, 0));
            Prim.Part(rig.torso, PrimitiveType.Capsule, new Vector3(0, 0.3f, 0), new Vector3(0.4f, 0.3f, 0.24f), shirt);
            Hit(rig.torso, PrimitiveType.Capsule, new Vector3(0, 0.3f, 0), new Vector3(0.45f, 0.33f, 0.45f), false, Surface.Flesh);
            rig.neck = Seg(rig.torso, "Neck", new Vector3(0, 0.6f, 0));
            Prim.Part(rig.neck, PrimitiveType.Cylinder, new Vector3(0, 0.04f, 0), new Vector3(0.1f, 0.05f, 0.1f), possessedSkin);
            rig.head = Seg(rig.neck, "Head", new Vector3(0, 0.17f, 0));
            Prim.Part(rig.head, PrimitiveType.Sphere, new Vector3(0, 0.02f, 0), new Vector3(0.2f, 0.25f, 0.22f), possessedSkin);
            Prim.Part(rig.head, PrimitiveType.Sphere, new Vector3(0, 0.08f, -0.015f), new Vector3(0.21f, 0.15f, 0.22f), hair);
            Prim.Part(rig.head, PrimitiveType.Sphere, new Vector3(0.045f, 0.03f, 0.095f), Vector3.one * 0.035f, eyeDim, null, "eye", false);
            Prim.Part(rig.head, PrimitiveType.Sphere, new Vector3(-0.045f, 0.03f, 0.095f), Vector3.one * 0.035f, eyeDim, null, "eye", false);
            Prim.Part(rig.head, PrimitiveType.Cube, new Vector3(0, -0.04f, 0.1f), new Vector3(0.025f, 0.05f, 0.03f), possessedSkin); // nose
            rig.jaw = Seg(rig.head, "Jaw", new Vector3(0, -0.07f, 0.02f));
            Prim.Part(rig.jaw, PrimitiveType.Cube, new Vector3(0, -0.02f, 0.05f), new Vector3(0.13f, 0.04f, 0.1f), possessedSkin);
            if (gunner)
            {
                var hat = Seg(rig.head, "Hat", new Vector3(0, 0.13f, 0));
                Prim.Part(hat, PrimitiveType.Cylinder, Vector3.zero, new Vector3(0.42f, 0.01f, 0.42f), hatMat);
                Prim.Part(hat, PrimitiveType.Cylinder, new Vector3(0, 0.07f, 0), new Vector3(0.22f, 0.07f, 0.22f), hatMat);
            }
            Hit(rig.head, PrimitiveType.Sphere, new Vector3(0, 0.02f, 0), Vector3.one * 0.26f, true, Surface.Flesh);

            BuildHumanArm(rig.torso, new Vector3(0.23f, 0.52f, 0), shirt, out rig.uArmR, out rig.lArmR);
            BuildHumanArm(rig.torso, new Vector3(-0.23f, 0.52f, 0), shirt, out rig.uArmL, out rig.lArmL);
            BuildLeg(rig.hips, new Vector3(0.1f, -0.05f, 0), jeans, boots, 0.45f, 0.45f, out rig.thighR, out rig.shinR, false);
            BuildLeg(rig.hips, new Vector3(-0.1f, -0.05f, 0), jeans, boots, 0.45f, 0.45f, out rig.thighL, out rig.shinL, false);
            Hit(rig.hips, PrimitiveType.Capsule, new Vector3(0, -0.35f, 0), new Vector3(0.35f, 0.45f, 0.35f), false, Surface.Flesh, 0.75f);
            if (gunner)
            {
                rig.weapon = Seg(rig.lArmR, "Revolver", new Vector3(0, -0.36f, 0.05f));
                Prim.Part(rig.weapon, PrimitiveType.Cube, new Vector3(0, 0, 0.08f), new Vector3(0.03f, 0.04f, 0.2f), gunMetal);
                Prim.Part(rig.weapon, PrimitiveType.Cube, new Vector3(0, -0.05f, -0.01f), new Vector3(0.03f, 0.08f, 0.04f), hatMat, Quaternion.Euler(15, 0, 0));
            }
            rig.CaptureBase();
            return rig;
        }

        static void BuildHumanArm(Transform torso, Vector3 shoulder, Material sleeve, out Transform upper, out Transform lower)
        {
            upper = Seg(torso, "UpperArm", shoulder);
            Prim.Part(upper, PrimitiveType.Capsule, new Vector3(0, -0.15f, 0), new Vector3(0.11f, 0.17f, 0.11f), sleeve);
            lower = Seg(upper, "LowerArm", new Vector3(0, -0.3f, 0));
            Prim.Part(lower, PrimitiveType.Capsule, new Vector3(0, -0.13f, 0), new Vector3(0.09f, 0.15f, 0.09f), sleeve);
            Prim.Part(lower, PrimitiveType.Sphere, new Vector3(0, -0.31f, 0.01f), new Vector3(0.08f, 0.1f, 0.05f), possessedSkin);
        }

        /// <summary>Friendly NPC body (sheriff, bartender, survivor).</summary>
        public static EnemyRig BuildCivilian(Transform root, Color shirt, Color pants, Color skinTone, bool hat, bool female)
        {
            EnsureMats();
            var rig = root.gameObject.AddComponent<EnemyRig>();
            rig.twitch = 0.05f; rig.hipHeight = 0.95f;
            var shirtM = Mats.Lit(shirt, ProceduralTextures.Fabric(shirt, shirt * 0.85f, 70), 4f, 0.05f);
            var pantsM = Mats.Lit(pants, null, 1f, 0.05f);
            var skinM = Mats.Lit(skinTone, null, 1f, 0.3f);
            var vis = Seg(root, "Visual", Vector3.zero); rig.visual = vis;
            rig.hips = Seg(vis, "Hips", new Vector3(0, 0.95f, 0));
            Prim.Part(rig.hips, PrimitiveType.Cube, Vector3.zero, new Vector3(0.34f, 0.18f, 0.2f), pantsM);
            rig.torso = Seg(rig.hips, "Torso", new Vector3(0, 0.08f, 0));
            Prim.Part(rig.torso, PrimitiveType.Capsule, new Vector3(0, 0.3f, 0), new Vector3(female ? 0.36f : 0.4f, 0.3f, 0.24f), shirtM);
            rig.neck = Seg(rig.torso, "Neck", new Vector3(0, 0.6f, 0));
            Prim.Part(rig.neck, PrimitiveType.Cylinder, new Vector3(0, 0.04f, 0), new Vector3(0.1f, 0.05f, 0.1f), skinM);
            rig.head = Seg(rig.neck, "Head", new Vector3(0, 0.17f, 0));
            Prim.Part(rig.head, PrimitiveType.Sphere, Vector3.zero, new Vector3(0.2f, 0.25f, 0.22f), skinM);
            Prim.Part(rig.head, PrimitiveType.Sphere, new Vector3(0, 0.06f, -0.02f), new Vector3(0.215f, female ? 0.2f : 0.15f, 0.225f), hair);
            if (female) Prim.Part(rig.head, PrimitiveType.Capsule, new Vector3(0, -0.06f, -0.09f), new Vector3(0.14f, 0.12f, 0.08f), hair);
            Prim.Part(rig.head, PrimitiveType.Sphere, new Vector3(0.045f, 0.03f, 0.095f), Vector3.one * 0.03f, Mats.Lit(new Color(0.1f, 0.08f, 0.06f), null, 1f, 0.8f), null, "eye", false);
            Prim.Part(rig.head, PrimitiveType.Sphere, new Vector3(-0.045f, 0.03f, 0.095f), Vector3.one * 0.03f, Mats.Lit(new Color(0.1f, 0.08f, 0.06f), null, 1f, 0.8f), null, "eye", false);
            Prim.Part(rig.head, PrimitiveType.Cube, new Vector3(0, -0.03f, 0.1f), new Vector3(0.025f, 0.05f, 0.03f), skinM);
            if (hat)
            {
                var h = Seg(rig.head, "Hat", new Vector3(0, 0.12f, 0));
                Prim.Part(h, PrimitiveType.Cylinder, Vector3.zero, new Vector3(0.44f, 0.01f, 0.44f), hatMat);
                Prim.Part(h, PrimitiveType.Cylinder, new Vector3(0, 0.07f, 0), new Vector3(0.23f, 0.07f, 0.23f), hatMat);
            }
            BuildCivArm(rig.torso, new Vector3(0.23f, 0.52f, 0), shirtM, skinM, out rig.uArmR, out rig.lArmR);
            BuildCivArm(rig.torso, new Vector3(-0.23f, 0.52f, 0), shirtM, skinM, out rig.uArmL, out rig.lArmL);
            BuildLeg(rig.hips, new Vector3(0.1f, -0.05f, 0), pantsM, boots, 0.45f, 0.45f, out rig.thighR, out rig.shinR, false);
            BuildLeg(rig.hips, new Vector3(-0.1f, -0.05f, 0), pantsM, boots, 0.45f, 0.45f, out rig.thighL, out rig.shinL, false);
            var col = root.gameObject.AddComponent<CapsuleCollider>(); col.center = new Vector3(0, 0.9f, 0); col.height = 1.8f; col.radius = 0.3f;
            rig.CaptureBase();
            return rig;
        }

        static void BuildCivArm(Transform torso, Vector3 shoulder, Material sleeve, Material skin, out Transform upper, out Transform lower)
        {
            upper = Seg(torso, "UpperArm", shoulder);
            Prim.Part(upper, PrimitiveType.Capsule, new Vector3(0, -0.15f, 0), new Vector3(0.11f, 0.17f, 0.11f), sleeve);
            lower = Seg(upper, "LowerArm", new Vector3(0, -0.3f, 0));
            Prim.Part(lower, PrimitiveType.Capsule, new Vector3(0, -0.13f, 0), new Vector3(0.09f, 0.15f, 0.09f), sleeve);
            Prim.Part(lower, PrimitiveType.Sphere, new Vector3(0, -0.31f, 0.01f), new Vector3(0.08f, 0.1f, 0.05f), skin);
        }

        public static void DisableShadowsOnSmallParts(Transform root)
        {
            foreach (var r in root.GetComponentsInChildren<Renderer>())
                if (r.bounds.size.magnitude < 0.08f) r.shadowCastingMode = ShadowCastingMode.Off;
        }
    }
}
