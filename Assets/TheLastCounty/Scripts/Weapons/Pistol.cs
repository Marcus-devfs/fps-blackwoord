using UnityEngine;
using UnityEngine.Rendering;

namespace TheLastCounty
{
    /// <summary>
    /// .45 semi-automatic pistol with procedural viewmodel and animation: recoil, slide blowback,
    /// reload with magazine swap, aim down sights, sway/bob, sprint pose and pistol-whip melee.
    /// </summary>
    public class Pistol : MonoBehaviour, IFirearm
    {
        public int MagSize { get; set; } = 8;
        public int Mag { get; set; } = 8;
        public string DisplayName => WeaponCatalog.Names[WeaponCatalog.Pistol];
        public string AmmoName => ".45";
        public int Reserve => owner != null ? owner.Inv.AmmoReserve : 0;
        public bool Busy => Reloading || Meleeing || holstering || equipT > 0.05f;
        public bool Holstered => !gameObject.activeSelf;
        public GameObject Go => gameObject;
        bool holstering;
        Transform mountLight;
        public float Damage = 34f;
        public bool Aiming { get; private set; }
        public bool Reloading { get; private set; }
        public bool Meleeing => meleeT > 0f;

        PlayerController owner;
        Transform holder, gun, slide, mag, armR, armL, muzzle, sight;
        FpsArms arms; float leftAwayT;
        Transform slideGrab; bool rackOnReload; float triggerT;
        Vector3 moveLag;                   // body velocity in player space, smoothed: the gun trails strafes, jumps and landings
        Renderer flashQuad;
        Vector3 hipPos = new Vector3(0.125f, -0.115f, 0.315f);
        Vector3 adsPos;
        Vector3 posOffset, rotOffset;      // recoil springs
        Vector3 posVel, rotVel;
        float slideT, lastShot = -10f, reloadT, meleeT, meleeCooldown, flashT, aimT, sprintT, equipT = 1f;
        float spread;
        bool recordedReload;          // recorded magazine/slide foley instead of the synthesized reload
        Vector2 sway;
        bool slideLocked;
        float viewFovBase = 55f;
        int shellIdx; readonly GameObject[] shells = new GameObject[10];
        Material shellMat;
        const float ReloadTime = 1.55f;

        public void Init(PlayerController p, Transform holderT)
        {
            owner = p; holder = holderT;
            BuildModel();
            gameObject.SetLayerRecursive(Layers.Viewmodel);
            foreach (var r in GetComponentsInChildren<Renderer>()) { r.shadowCastingMode = ShadowCastingMode.Off; r.receiveShadows = false; }
            gun.localPosition = hipPos + new Vector3(0, -0.3f, 0);
        }

        void BuildModel()
        {
            var metal = Mats.Lit(new Color(0.16f, 0.16f, 0.17f), ProceduralTextures.Concrete(new Color(0.5f, 0.5f, 0.52f), 41, out _), 8f, 0.55f, 0.6f);
            var metalDark = Mats.Lit(new Color(0.07f, 0.07f, 0.075f), null, 1f, 0.4f, 0.5f);
            var wood = Mats.Lit(new Color(0.55f, 0.3f, 0.16f), ProceduralTextures.FloorBoards(new Color(0.45f, 0.25f, 0.12f), 42, out _), 6f, 0.45f);
            var glove = Mats.Lit(new Color(0.16f, 0.11f, 0.08f), ProceduralTextures.Concrete(new Color(0.6f, 0.55f, 0.5f), 43, out _), 4f, 0.32f);
            var sleeve = Mats.Lit(new Color(0.42f, 0.36f, 0.24f), ProceduralTextures.Fabric(new Color(0.5f, 0.42f, 0.28f), new Color(0.38f, 0.3f, 0.2f), 44), 6f, 0.05f);
            var tritium = Mats.Emissive(new Color(0.2f, 1f, 0.4f), new Color(0.3f, 2.5f, 0.6f));
            shellMat = Mats.Lit(new Color(0.85f, 0.65f, 0.3f), null, 1f, 0.7f, 0.9f);

            gun = transform.NewChild("Gun");
            var body = new MeshBuilder();
            body.Box(metal, new Vector3(0, 0.0f, 0.02f), new Vector3(0.028f, 0.022f, 0.17f));                          // frame
            body.Box(metal, new Vector3(0, -0.055f, -0.048f), new Vector3(0.03f, 0.105f, 0.048f), Quaternion.Euler(14f, 0, 0)); // grip
            body.Box(wood, new Vector3(0.0165f, -0.055f, -0.048f), new Vector3(0.004f, 0.085f, 0.04f), Quaternion.Euler(14f, 0, 0));
            body.Box(wood, new Vector3(-0.0165f, -0.055f, -0.048f), new Vector3(0.004f, 0.085f, 0.04f), Quaternion.Euler(14f, 0, 0));
            body.Box(metal, new Vector3(0, -0.032f, 0.03f), new Vector3(0.008f, 0.005f, 0.05f));                       // trigger guard
            body.Box(metal, new Vector3(0, -0.02f, 0.055f), new Vector3(0.008f, 0.025f, 0.005f));
            body.Box(metalDark, new Vector3(0, -0.018f, 0.018f), new Vector3(0.005f, 0.02f, 0.006f), Quaternion.Euler(-10, 0, 0)); // trigger
            body.Box(metalDark, new Vector3(0, 0.03f, -0.075f), new Vector3(0.01f, 0.015f, 0.012f), Quaternion.Euler(-30, 0, 0)); // hammer
            var bmesh = body.Build("pistol");
            var bgo = new GameObject("Frame"); bgo.transform.SetParent(gun, false);
            bgo.AddComponent<MeshFilter>().sharedMesh = bmesh; bgo.AddComponent<MeshRenderer>().sharedMaterials = body.Materials.ToArray();

            slide = gun.NewChild("Slide");
            var sm = new MeshBuilder();
            sm.Box(metal, new Vector3(0, 0.028f, 0.03f), new Vector3(0.03f, 0.032f, 0.2f));
            for (int i = 0; i < 6; i++) sm.Box(metalDark, new Vector3(0, 0.028f, -0.05f + i * 0.008f), new Vector3(0.031f, 0.026f, 0.003f)); // serrations
            sm.Box(metalDark, new Vector3(0.008f, 0.048f, -0.062f), new Vector3(0.006f, 0.01f, 0.008f));  // rear sight
            sm.Box(metalDark, new Vector3(-0.008f, 0.048f, -0.062f), new Vector3(0.006f, 0.01f, 0.008f));
            sm.Box(metalDark, new Vector3(0, 0.048f, 0.118f), new Vector3(0.004f, 0.01f, 0.008f));         // front sight
            sm.Box(tritium, new Vector3(0, 0.052f, 0.114f), new Vector3(0.0035f, 0.0035f, 0.002f));
            sm.Box(tritium, new Vector3(0.008f, 0.05f, -0.067f), new Vector3(0.0035f, 0.0035f, 0.002f));
            sm.Box(tritium, new Vector3(-0.008f, 0.05f, -0.067f), new Vector3(0.0035f, 0.0035f, 0.002f));
            sm.Cylinder(metalDark, new Vector3(0, 0.022f, 0.128f), 0.004f, 0.008f, 0.008f, 10, true, Quaternion.Euler(90, 0, 0));
            var sgo = new GameObject("SlideMesh"); sgo.transform.SetParent(slide, false);
            sgo.AddComponent<MeshFilter>().sharedMesh = sm.Build("slide"); sgo.AddComponent<MeshRenderer>().sharedMaterials = sm.Materials.ToArray();

            mag = gun.NewChild("Mag");
            var mm = new MeshBuilder();
            mm.Box(metalDark, new Vector3(0, -0.06f, -0.05f), new Vector3(0.022f, 0.1f, 0.036f), Quaternion.Euler(14f, 0, 0));
            mm.Box(metal, new Vector3(0, -0.11f, -0.063f), new Vector3(0.028f, 0.008f, 0.044f), Quaternion.Euler(14f, 0, 0));
            var mgo = new GameObject("MagMesh"); mgo.transform.SetParent(mag, false);
            mgo.AddComponent<MeshFilter>().sharedMesh = mm.Build("mag"); mgo.AddComponent<MeshRenderer>().sharedMaterials = mm.Materials.ToArray();

            // hands
            armR = gun.NewChild("ArmR");
            var hr = new MeshBuilder();
            hr.Box(glove, new Vector3(0.006f, -0.06f, -0.055f), new Vector3(0.05f, 0.085f, 0.06f), Quaternion.Euler(14f, 0, 0));      // palm
            hr.Box(glove, new Vector3(0.0f, -0.058f, -0.016f), new Vector3(0.052f, 0.075f, 0.022f), Quaternion.Euler(14f, 0, 0));      // fingers
            hr.Box(glove, new Vector3(-0.012f, 0.008f, -0.02f), new Vector3(0.018f, 0.018f, 0.06f), Quaternion.Euler(0, 8f, 0));        // thumb
            hr.Box(glove, new Vector3(0.005f, -0.01f, 0.02f), new Vector3(0.016f, 0.016f, 0.05f), Quaternion.Euler(-5f, 0, 0));        // index finger along frame
            hr.Box(sleeve, new Vector3(0.03f, -0.16f, -0.26f), new Vector3(0.085f, 0.085f, 0.34f), Quaternion.Euler(28f, -12f, 0));
            hr.Box(sleeve, new Vector3(0.015f, -0.11f, -0.11f), new Vector3(0.07f, 0.07f, 0.08f), Quaternion.Euler(28f, -12f, 0));     // cuff
            var hgo = new GameObject("HandR"); hgo.transform.SetParent(armR, false);
            hgo.AddComponent<MeshFilter>().sharedMesh = hr.Build("handR"); hgo.AddComponent<MeshRenderer>().sharedMaterials = hr.Materials.ToArray();

            armL = gun.NewChild("ArmL");
            var hl = new MeshBuilder();
            hl.Box(glove, new Vector3(-0.03f, -0.065f, -0.035f), new Vector3(0.045f, 0.08f, 0.065f), Quaternion.Euler(14f, 0, 15f));
            hl.Box(glove, new Vector3(-0.012f, -0.075f, -0.005f), new Vector3(0.05f, 0.06f, 0.022f), Quaternion.Euler(14f, 0, 0));
            hl.Box(sleeve, new Vector3(-0.1f, -0.17f, -0.22f), new Vector3(0.085f, 0.085f, 0.34f), Quaternion.Euler(25f, 28f, 0));
            var lgo = new GameObject("HandL"); lgo.transform.SetParent(armL, false);
            lgo.AddComponent<MeshFilter>().sharedMesh = hl.Build("handL"); lgo.AddComponent<MeshRenderer>().sharedMaterials = hl.Materials.ToArray();

            bool real = UseRealModel(bgo, sgo, mgo);
            // real hands and sleeves (Harper's own model) replace the box hands when available
            arms = FpsArms.Create(transform, gun, Layers.Viewmodel);
            if (arms != null)
            {
                hgo.GetComponent<MeshRenderer>().enabled = false;
                lgo.GetComponent<MeshRenderer>().enabled = false;
                arms.magGrab = mag.NewChild("MagGrab", new Vector3(-0.012f, -0.15f, -0.09f));
                arms.magGrab.localRotation = FpsArms.HandFrame(false, new Vector3(0.3f, 0.8f, 0.5f), new Vector3(-1f, 0f, -0.2f));
                // empty-gun reload: the support hand comes over the top and racks the slide (rides the slide back)
                slideGrab = slide.NewChild("SlideGrab", new Vector3(-0.055f, 0.045f, -0.085f));
                slideGrab.localRotation = FpsArms.HandFrame(false, new Vector3(1f, -0.45f, 0.1f), new Vector3(-0.35f, 1f, -0.1f));
                arms.altL = slideGrab;
            }
            mountLight = gun.NewChild("MountedLight", new Vector3(0, -0.012f, 0.07f));
            {
                var lm = new MeshBuilder(); var cz = Quaternion.Euler(90, 0, 0);
                lm.Cylinder(metalDark, new Vector3(0, -0.006f, -0.035f), 0.07f, 0.011f, 0.012f, 10, true, cz);
                lm.Cylinder(Mats.Emissive(new Color(1f, 0.97f, 0.88f), new Color(2f, 1.9f, 1.5f)), new Vector3(0, -0.006f, 0.035f), 0.003f, 0.011f, 0.011f, 10, true, cz);
                var lgo2 = new GameObject("MountedLightMesh"); lgo2.transform.SetParent(mountLight, false);
                lgo2.AddComponent<MeshFilter>().sharedMesh = lm.Build("pistol_light"); lgo2.AddComponent<MeshRenderer>().sharedMaterials = lm.Materials.ToArray();
                mountLight.gameObject.SetActive(false);
            }
            muzzle = gun.NewChild("Muzzle", real ? new Vector3(0, 0.024f, 0.14f) : new Vector3(0, 0.022f, 0.15f));
            sight = gun.NewChild("Sight", real ? new Vector3(0, 0.049f, 0.0f) : new Vector3(0, 0.0535f, 0.0f));
            adsPos = new Vector3(-sight.localPosition.x, -sight.localPosition.y, 0.25f);
            if (ExternalFirearm.DressPistol(gun, slide, mag, muzzle, sight))
                adsPos = new Vector3(-sight.localPosition.x, -sight.localPosition.y, 0.25f);

            var fgo = new GameObject("MuzzleFlash");
            fgo.transform.SetParent(muzzle, false);
            fgo.transform.localPosition = new Vector3(0, 0, 0.03f);
            fgo.AddComponent<MeshFilter>().sharedMesh = Prim.Get(PrimitiveType.Quad);
            flashQuad = fgo.AddComponent<MeshRenderer>();
            flashQuad.sharedMaterial = Mats.ParticleAdditive(FX.I != null ? FX.I.flashTex : ProceduralTextures.MuzzleFlash(), new Color(1f, 0.8f, 0.55f, 1f));
            flashQuad.enabled = false;
        }

        /// <summary>Swaps the procedural gun for the real service pistol model (frame, slide, hammer, trigger, magazine).</summary>
        bool UseRealModel(GameObject frameGo, GameObject slideGo, GameObject magGo)
        {
            if (!PH.Has("pistol")) return false;
            // model space: muzzle along -X, slide top at y=0.0785; rotate so the muzzle points +Z and align with the hands
            var pos = new Vector3(0f, -0.035f, -0.038f);
            var rot = Quaternion.Euler(0, 90f, 0);
            Transform Holder(Transform parent, string n)
            {
                var h = parent.NewChild(n);
                h.localPosition = pos; h.localRotation = rot;
                return h;
            }
            var tinted = new System.Collections.Generic.Dictionary<Material, Material>();
            bool Part(Transform parent, string part, Vector3 off)
            {
                var m = PH.GetMesh("pistol", part, out var mats);
                if (m == null) return false;
                // the scan's light-grey albedo plus a strong metal mask read as white plastic in first person: darken to blued steel
                for (int i = 0; i < mats.Length; i++)
                {
                    if (mats[i] == null || !mats[i].HasProperty("_BaseColor")) continue;
                    if (!tinted.TryGetValue(mats[i], out var t))
                    {
                        t = new Material(mats[i]) { name = mats[i].name + "_blued" };
                        t.SetColor("_BaseColor", new Color(0.24f, 0.24f, 0.27f, 1f));
                        if (t.HasProperty("_Smoothness")) t.SetFloat("_Smoothness", 0.55f);
                        tinted[mats[i]] = t;
                    }
                    mats[i] = t;
                }
                var go = new GameObject("PH_pistol_" + part);
                go.transform.SetParent(parent, false);
                go.transform.localPosition = off;
                go.AddComponent<MeshFilter>().sharedMesh = m;
                go.AddComponent<MeshRenderer>().sharedMaterials = mats;
                return true;
            }
            var fh = Holder(gun, "RealFrame");
            if (!Part(fh, "frame", Vector3.zero)) { Destroy(fh.gameObject); return false; }
            Part(fh, "hammer", Vector3.zero);
            Part(fh, "trigger", Vector3.zero);
            Part(Holder(slide, "RealSlide"), "slide", Vector3.zero);
            Part(Holder(mag, "RealMag"), "mag", new Vector3(-0.1f, 0f, 0f));
            Destroy(frameGo); Destroy(slideGo); Destroy(magGo);
            return true;
        }

        void Update()
        {
            if (owner == null) return;
            float dt = Time.deltaTime;
            bool playing = GameManager.I == null || GameManager.I.State == GameState.Playing;
            bool canAct = playing && owner.InputEnabled && !owner.IsDead && !GameInput.BlockGameplay;

            if (holstering)
            {
                canAct = false;
                equipT = Mathf.MoveTowards(equipT, 1f, dt * 3.5f);
                if (equipT >= 1f) { HolsterInstant(); return; }
            }
            else equipT = Mathf.MoveTowards(equipT, 0f, dt * 2.5f);
            meleeCooldown -= dt;

            // ---- aim
            Aiming = canAct && GameInput.AimHeld && !Reloading && !Meleeing && !owner.IsSprinting;
            aimT = Mathf.MoveTowards(aimT, Aiming ? 1f : 0f, dt * 7f);
            sprintT = Mathf.MoveTowards(sprintT, owner.IsSprinting ? 1f : 0f, dt * 5f);

            // ---- fire
            if (canAct && GameInput.FirePressed && !Reloading && !Meleeing && sprintT < 0.5f && equipT <= 0.01f)
            {
                if (Mag > 0 && Time.time - lastShot > 0.13f) Fire();
                else if (Mag <= 0)
                {
                    AudioManager.UI(SoundBank.I?.DryFire, 0.7f);
                    if (owner.Inv.AmmoReserve > 0) StartReload();
                    else UIManager.I?.Notify("Sem munição");
                }
            }
            if (canAct && GameInput.ReloadPressed && !Reloading && Mag < MagSize && owner.Inv.AmmoReserve > 0 && !Meleeing) StartReload();
            if (canAct && GameInput.MeleePressed && meleeCooldown <= 0f && !Reloading) StartMelee();

            // ---- reload
            float reloadRoll = 0f, reloadDrop = 0f;
            if (Reloading)
            {
                reloadT += dt;
                float k = reloadT / ReloadTime;
                reloadRoll = Mathf.Sin(Mathf.Clamp01(k * 1.15f) * Mathf.PI) * 28f;
                reloadDrop = Mathf.Sin(Mathf.Clamp01(k * 1.15f) * Mathf.PI) * 0.04f;
                // magazine out 0.12-0.45s, new magazine in 0.55-0.8s
                float magY = 0f;
                if (reloadT > 0.12f && reloadT < 0.5f) magY = -Mathf.SmoothStep(0f, 0.25f, (reloadT - 0.12f) / 0.3f);
                else if (reloadT >= 0.5f && reloadT < 0.8f) magY = -Mathf.SmoothStep(0.25f, 0f, (reloadT - 0.5f) / 0.3f);
                mag.localPosition = new Vector3(0, magY, magY * 0.25f);
                mag.gameObject.SetActive(!(reloadT > 0.45f && reloadT < 0.52f));
                if (recordedReload && reloadT > 0.62f && reloadT - dt <= 0.62f) AudioManager.UI(AudioManager.Pick(SoundBank.I.MagIn), 0.85f);
                if (recordedReload && rackOnReload && SoundBank.I.SlideRack.Length > 0 && reloadT > 1.08f && reloadT - dt <= 1.08f) AudioManager.UI(AudioManager.Pick(SoundBank.I.SlideRack), 0.8f);
                if (reloadT > 0.8f && reloadT - dt <= 0.8f)
                {
                    int need = MagSize - Mag;
                    int take = Mathf.Min(need, owner.Inv.AmmoReserve);
                    Mag += take; owner.Inv.AmmoReserve -= take;
                }
                if (reloadT > 1.12f && reloadT < 1.32f) { slideT = 1f; slideLocked = false; }
                if (reloadT >= ReloadTime) { Reloading = false; mag.localPosition = Vector3.zero; mag.gameObject.SetActive(true); }
            }

            // ---- melee
            float meleeYaw = 0f, meleePitch = 0f; Vector3 meleePos = Vector3.zero;
            if (meleeT > 0f)
            {
                float prev = meleeT;
                meleeT -= dt;
                float k = 1f - meleeT / 0.55f; // 0..1
                float swing = k < 0.25f ? Mathf.SmoothStep(0f, 1f, k / 0.25f) : Mathf.SmoothStep(1f, 0f, (k - 0.25f) / 0.75f);
                meleeYaw = -55f * swing; meleePitch = 25f * swing; meleePos = new Vector3(-0.1f, 0.03f, 0.12f) * swing;
                if (prev > 0.55f - 0.13f && meleeT <= 0.55f - 0.13f) MeleeHit();
            }

            // ---- hands: trigger finger, slide rack
            triggerT = Mathf.MoveTowards(triggerT, 0f, dt * 9f);
            if (arms != null)
            {
                arms.trigger = triggerT;
                arms.altLW = rackOnReload && Reloading ? Mathf.SmoothStep(0f, 1f, (reloadT - 0.9f) / 0.14f) * (1f - Mathf.SmoothStep(0f, 1f, (reloadT - 1.26f) / 0.16f)) : 0f;
            }

            // ---- slide
            if (!slideLocked) slideT = Mathf.MoveTowards(slideT, 0f, dt * 14f);
            slide.localPosition = new Vector3(0, 0, -0.045f * slideT);

            // ---- flash
            if (flashT > 0f) { flashT -= dt; flashQuad.enabled = flashT > 0f && !PlayerView.Third; }

            // ---- sway & bob
            Vector2 look = canAct ? GameInput.LookDelta : Vector2.zero;
            sway = Vector2.Lerp(sway, new Vector2(-look.x, -look.y) * 0.0025f * (Aiming ? 0.25f : 1f), dt * 8f);
            float spd = owner.Speed01;
            float t = Time.time;
            float bobAmp = (1f - aimT * 0.85f) * Mathf.Clamp01(spd * 1.5f);
            Vector3 bob = new Vector3(Mathf.Sin(t * (owner.IsSprinting ? 11f : 8f)) * 0.008f, Mathf.Abs(Mathf.Cos(t * (owner.IsSprinting ? 11f : 8f))) * 0.01f, 0f) * bobAmp;
            Vector3 breathe = new Vector3(0, Mathf.Sin(t * 1.6f) * 0.0015f, 0) * (1f - aimT * 0.7f);
            Vector3 lv = owner.transform.InverseTransformDirection(owner.Velocity);
            lv.x = Mathf.Clamp(lv.x, -6f, 6f); lv.y = Mathf.Clamp(lv.y, -8f, 8f); lv.z = Mathf.Clamp(lv.z, -6f, 6f);
            moveLag = Vector3.Lerp(moveLag, lv, 1f - Mathf.Exp(-dt * 6f));
            float lagAmt = 1f - aimT * 0.8f;
            Vector3 lagPos = new Vector3(-moveLag.x * 0.0035f, -moveLag.y * 0.004f, -moveLag.z * 0.0015f) * lagAmt;

            // recoil springs
            posVel += (-posOffset * 140f - posVel * 18f) * dt;
            posOffset += posVel * dt;
            rotVel += (-rotOffset * 160f - rotVel * 16f) * dt;
            rotOffset += rotVel * dt;

            Vector3 basePos = Vector3.Lerp(hipPos, adsPos, aimT);
            Vector3 sprintPos = new Vector3(0.02f, -0.04f, -0.02f) * sprintT;
            Vector3 crouchPos = owner.IsCrouching ? new Vector3(-0.01f, 0.005f, 0) * (1f - aimT) : Vector3.zero;
            gun.localPosition = basePos + sprintPos + crouchPos + bob + breathe + lagPos + posOffset + meleePos
                                + new Vector3(sway.x, sway.y, 0) + new Vector3(0.03f * equipT, -0.28f * equipT - reloadDrop, -0.06f * equipT);
            // draw/holster: the gun comes up from the hip holster, muzzle rising, instead of popping in
            gun.localRotation = Quaternion.Euler(rotOffset.x - sprintT * 22f + meleePitch + reloadDrop * 300f + 55f * equipT + moveLag.y * 0.7f * lagAmt,
                                                 rotOffset.y - sprintT * 28f + sway.x * 200f + meleeYaw - 20f * equipT,
                                                 -reloadRoll + sprintT * 12f + rotOffset.z + 25f * equipT - moveLag.x * 1.4f * lagAmt);
            armL.gameObject.SetActive(!(Reloading && reloadT > 0.1f && reloadT < 1.4f) && meleeT <= 0f);
            if (arms != null)
            {
                arms.leftOnMag = Reloading ? Mathf.SmoothStep(0f, 1f, (reloadT - 0.04f) / 0.12f) * (1f - Mathf.SmoothStep(0f, 1f, (reloadT - 0.86f) / 0.22f)) : 0f;
                leftAwayT = Mathf.MoveTowards(leftAwayT, meleeT > 0f || sprintT > 0.6f ? 1f : 0f, dt * 6f);
                arms.leftAway = leftAwayT;
            }

            if (owner.viewCam != null) owner.viewCam.fieldOfView = Mathf.Lerp(viewFovBase, 38f, aimT);

            // spread recovery
            spread = Mathf.MoveTowards(spread, 0f, dt * 6f);
        }

        float CurrentSpread()
        {
            float s = Mathf.Lerp(1.5f, 0.25f, aimT) + spread;
            s += owner.Speed01 * 2f * (1f - aimT * 0.7f);
            if (owner.IsCrouching) s *= 0.7f;
            return s;
        }

        void Fire()
        {
            Mag--; lastShot = Time.time; triggerT = 1f;
            GameEvents.Add("shots_fired");
            var cam = owner.cam.transform;
            float sp = CurrentSpread();
            Vector3 dir = Quaternion.Euler(Random.Range(-sp, sp) * 0.5f, Random.Range(-sp, sp) * 0.5f, 0) * cam.forward;
            spread = Mathf.Min(spread + 1.2f, 4f);

            AudioManager.UI(SoundBank.I != null ? SoundBank.I.PlayerShot(NpcGun.Pistol) : null, 0.95f, Random.Range(0.97f, 1.03f));
            GameEvents.MakeNoise(owner.transform.position, 70f);
            slideT = 1f;
            if (Mag == 0) slideLocked = true;
            flashT = 0.045f;
            flashQuad.transform.localRotation = Quaternion.Euler(0, 0, Random.Range(0, 360f));
            flashQuad.transform.localScale = Vector3.one * Random.Range(0.12f, 0.18f);
            // third person: the flash and smoke come out of the gun in Harper's hands, not in front of the camera
            bool tp = PlayerView.ThirdMuzzle(out var tpMuzzle, out var tpFwd);
            flashQuad.enabled = !tp;
            FX.Flash(tp ? tpMuzzle + tpFwd * 0.05f : cam.position + cam.forward * 0.8f, 6f, 0.06f);
            FX.Smoke(tp ? tpMuzzle : cam.position + cam.forward * 0.9f + cam.right * 0.1f - cam.up * 0.05f, tp ? tpFwd : cam.forward, 2, new Color(0.7f, 0.7f, 0.7f, 0.25f), 0.25f);
            if (tp) FX.WorldMuzzle(tpMuzzle, tpFwd);
            WeaponHub.NotifyFired(WeaponCatalog.Pistol);

            posVel += new Vector3(Random.Range(-0.15f, 0.15f), 0.25f, -1.6f) * (Aiming ? 0.6f : 1f);
            rotVel += new Vector3(-180f, Random.Range(-40f, 40f), Random.Range(-30f, 30f)) * (Aiming ? 0.5f : 1f);
            owner.AddRecoil(Aiming ? 1.1f : 1.8f, Random.Range(-0.4f, 0.4f));
            owner.Shake(0.12f);
            EjectShell();

            if (Physics.Raycast(cam.position, dir, out var hit, 200f, Layers.ShootMask, QueryTriggerInteraction.Ignore))
            {
                var hb = hit.collider.GetComponent<Hitbox>();
                var dmg = hit.collider.GetComponentInParent<IDamageable>();
                Surface surf = SurfaceTag.Of(hit.collider);
                if (hit.collider is TerrainCollider) surf = TerrainBuilder.SurfaceAt(hit.point, out _) == Surface.Concrete ? Surface.Concrete : Surface.Dirt;
                if (hb != null) surf = hb.surface;
                FX.Impact(hit.point, hit.normal, surf, hit.collider);
                if (dmg != null && !(dmg is PlayerController))
                {
                    bool head = hb != null && hb.isHead;
                    float mult = hb != null ? hb.multiplier : 1f;
                    float falloff = Mathf.Lerp(1f, 0.6f, Mathf.InverseLerp(30f, 120f, hit.distance));
                    dmg.TakeDamage(new DamageInfo { amount = Damage * mult * falloff, point = hit.point, normal = hit.normal, direction = dir, headshot = head, source = owner.gameObject });
                    UIManager.I?.HitMarker(head);
                    GameEvents.Add("shots_hit");
                }
                if (hit.rigidbody != null) hit.rigidbody.AddForceAtPosition(dir * 6f, hit.point, ForceMode.Impulse);
            }
        }

        void EjectShell()
        {
            var cam = owner.cam.transform;
            var go = shells[shellIdx];
            if (go == null)
            {
                go = new GameObject("Shell");
                var mf = go.AddComponent<MeshFilter>();
                var mb = new MeshBuilder();
                mb.Cylinder(shellMat, new Vector3(0, -0.011f, 0), 0.022f, 0.0058f, 0.0058f, 8, true);
                mf.sharedMesh = mb.Build("shell");
                go.AddComponent<MeshRenderer>().sharedMaterial = shellMat;
                var col = go.AddComponent<CapsuleCollider>(); col.radius = 0.006f; col.height = 0.022f;
                var rb = go.AddComponent<Rigidbody>(); rb.mass = 0.01f; rb.collisionDetectionMode = CollisionDetectionMode.ContinuousSpeculative;
                go.AddComponent<ShellCasing>();
                Physics.IgnoreCollision(col, owner.cc);
                shells[shellIdx] = go;
            }
            shellIdx = (shellIdx + 1) % shells.Length;
            go.SetActive(true);
            go.transform.position = cam.position + cam.forward * 0.35f + cam.right * 0.12f - cam.up * 0.08f;
            if (PlayerView.ThirdMuzzle(out var tpM, out var tpF)) go.transform.position = tpM - tpF * 0.12f + Vector3.up * 0.03f;   // third person: from the gun's port
            go.transform.rotation = Random.rotation;
            var body = go.GetComponent<Rigidbody>();
            body.linearVelocity = owner.Velocity + cam.right * Random.Range(1.8f, 2.6f) + cam.up * Random.Range(1.2f, 2f) - cam.forward * 0.3f;
            body.angularVelocity = Random.insideUnitSphere * 25f;
            go.GetComponent<ShellCasing>().Reset();
        }

        public void StartReload()
        {
            if (Reloading || Mag >= MagSize || owner.Inv.AmmoReserve <= 0) return;
            Reloading = true; reloadT = 0f; rackOnReload = slideLocked;
            recordedReload = SoundBank.I != null && SoundBank.I.HasRecordedPistolReload;
            if (recordedReload) AudioManager.UI(AudioManager.Pick(SoundBank.I.MagOut), 0.8f);
            else AudioManager.UI(SoundBank.I?.Reload, 0.85f);
        }

        void StartMelee()
        {
            meleeT = 0.55f; meleeCooldown = 0.75f;
            AudioManager.UI(SoundBank.I?.PunchWhoosh, 0.8f, Random.Range(0.9f, 1.1f));
        }

        void MeleeHit()
        {
            var cam = owner.cam.transform;
            var hits = Physics.SphereCastAll(cam.position, 0.45f, cam.forward, 1.7f, Layers.ShootMask, QueryTriggerInteraction.Ignore);
            IDamageable best = null; RaycastHit bestHit = default; float bd = float.MaxValue;
            foreach (var h in hits)
            {
                var d = h.collider.GetComponentInParent<IDamageable>();
                if (d == null || d is PlayerController) continue;
                if (h.distance < bd) { bd = h.distance; best = d; bestHit = h; }
            }
            if (best != null)
            {
                Vector3 p = bestHit.point == Vector3.zero ? cam.position + cam.forward : bestHit.point;
                best.TakeDamage(new DamageInfo { amount = 40f, point = p, normal = -cam.forward, direction = cam.forward, melee = true, source = owner.gameObject });
                AudioManager.At(SoundBank.I?.PunchHit, p, 1f);
                owner.Shake(0.25f);
                UIManager.I?.HitMarker(false);
                var hb = bestHit.collider != null ? bestHit.collider.GetComponent<Hitbox>() : null;
                FX.Impact(p, -cam.forward, hb != null ? hb.surface : Surface.Flesh, null);
            }
            else if (Physics.Raycast(cam.position, cam.forward, out var wh, 1.6f, Layers.ShootMask, QueryTriggerInteraction.Ignore))
            {
                AudioManager.At(SoundBank.I?.DoorThud, wh.point, 0.6f);
                owner.Shake(0.1f);
            }
        }

        public void Draw() { gameObject.SetActive(true); holstering = false; equipT = 1f; Reloading = false; meleeT = 0f; }
        public void Holster() { if (gameObject.activeSelf) { holstering = true; Reloading = false; mag.localPosition = Vector3.zero; mag.gameObject.SetActive(true); } }
        public void HolsterInstant()
        {
            holstering = false; Reloading = false; meleeT = 0f; aimT = 0f; Aiming = false;
            if (mag != null) { mag.localPosition = Vector3.zero; mag.gameObject.SetActive(true); }
            if (owner != null && owner.viewCam != null) owner.viewCam.fieldOfView = viewFovBase;
            gameObject.SetActive(false);
        }
        public Transform MountLight => mountLight;
        public void SetMountedLight(bool on) { if (mountLight != null && mountLight.gameObject.activeSelf != on) mountLight.gameObject.SetActive(on); }

        public void RefillOnRespawn() { if (Mag < MagSize) Mag = MagSize; Reloading = false; slideLocked = false; mag.localPosition = Vector3.zero; mag.gameObject.SetActive(true); }
    }

    public class ShellCasing : MonoBehaviour
    {
        float life; bool clinked;
        public void Reset() { life = 4f; clinked = false; }
        void Update() { life -= Time.deltaTime; if (life <= 0f) gameObject.SetActive(false); }
        void OnCollisionEnter(Collision c)
        {
            if (clinked) return; clinked = true;
            AudioManager.At(SoundBank.I?.ShellTink, transform.position, 0.35f, 0.15f, 0.5f, 10f);
        }
    }
}
