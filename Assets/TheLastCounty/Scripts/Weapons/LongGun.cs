using UnityEngine;
using UnityEngine.Rendering;

namespace TheLastCounty
{
    /// <summary>
    /// Two-handed long guns: a pump-action 12-gauge (procedural model) and a scoped bolt-action hunting rifle
    /// (Poly Haven CC0 model). Shoulder-fired viewmodel held by Harper's arms (right hand on the wrist of the
    /// stock, left hand on the fore-end), aim down sights, recoil springs, action cycling after every shot and
    /// round-by-round reloads that can be interrupted by firing.
    /// </summary>
    public class LongGun : MonoBehaviour, IFirearm
    {
        public enum Kind { Shotgun, Rifle }
        public Kind kind;

        // ---- tuning (set per kind in Init)
        public int MagSize { get; private set; }
        public int Mag { get; set; }
        float damage, spreadHip, spreadAds, cycleTime, insertTime, range;
        int pellets;
        float adsFov, adsZoom;

        public string DisplayName => kind == Kind.Shotgun ? WeaponCatalog.Names[WeaponCatalog.Shotgun] : WeaponCatalog.Names[WeaponCatalog.Rifle];
        public string AmmoName => kind == Kind.Shotgun ? "cartuchos 12" : ".30-06";
        public int Reserve => owner == null ? 0 : (kind == Kind.Shotgun ? owner.Inv.Shells : owner.Inv.RifleRounds);
        void TakeReserve(int n) { if (kind == Kind.Shotgun) owner.Inv.Shells -= n; else owner.Inv.RifleRounds -= n; }

        public bool Aiming { get; private set; }
        public bool Reloading { get; private set; }
        public bool Busy => Reloading || cycleT > 0f || holstering || equipT > 0.05f;
        public bool Holstered => !gameObject.activeSelf;
        public GameObject Go => gameObject;

        PlayerController owner;
        Transform gun, action, muzzle, sight, mountLight;
        FpsArms arms;
        Renderer flashQuad;
        Vector3 hipPos, adsPos;
        Vector3 posOffset, rotOffset, posVel, rotVel;
        float equipT = 1f, aimT, sprintT, cycleT, reloadT, flashT, lastShot = -10f;
        bool holstering, pendingCycle;
        Vector2 sway;
        Material shellMat;
        int shellIdx; readonly GameObject[] shells = new GameObject[6];
        const float ViewFovBase = 55f;

        public void Init(PlayerController p, Kind k)
        {
            owner = p; kind = k;
            if (k == Kind.Shotgun)
            {
                MagSize = 6; damage = 11f; pellets = 9; spreadHip = 5.5f; spreadAds = 3.2f; cycleTime = 0.75f; insertTime = 0.52f; range = 60f;
                adsFov = 42f; adsZoom = 0f;
            }
            else
            {
                MagSize = 5; damage = 110f; pellets = 1; spreadHip = 2.6f; spreadAds = 0.05f; cycleTime = 1.05f; insertTime = 0.48f; range = 400f;
                adsFov = 30f; adsZoom = 0.55f;
            }
            Mag = MagSize;
            if (k == Kind.Shotgun) BuildShotgun(); else BuildRifle();
            muzzle.gameObject.SetActive(true);
            var fgo = new GameObject("MuzzleFlash");
            fgo.transform.SetParent(muzzle, false);
            fgo.transform.localPosition = new Vector3(0, 0, 0.04f);
            fgo.AddComponent<MeshFilter>().sharedMesh = Prim.Get(PrimitiveType.Quad);
            flashQuad = fgo.AddComponent<MeshRenderer>();
            flashQuad.sharedMaterial = Mats.ParticleAdditive(FX.I != null ? FX.I.flashTex : ProceduralTextures.MuzzleFlash(), new Color(1f, 0.8f, 0.55f, 1f));
            flashQuad.enabled = false;
            shellMat = k == Kind.Shotgun ? Mats.Lit(new Color(0.6f, 0.1f, 0.08f), null, 1f, 0.4f) : Mats.Lit(new Color(0.85f, 0.65f, 0.3f), null, 1f, 0.7f, 0.9f);
            gameObject.SetLayerRecursive(Layers.Viewmodel);
            foreach (var r in GetComponentsInChildren<Renderer>()) { r.shadowCastingMode = ShadowCastingMode.Off; r.receiveShadows = false; }
            gun.localPosition = hipPos + new Vector3(0, -0.35f, 0);
        }

        // ------------------------------------------------------------------ models

        static Material Blued() => Mats.Named("gun_blued") ?? Mats.Register("gun_blued", Mats.Lit(new Color(0.12f, 0.12f, 0.13f), ProceduralTextures.Concrete(new Color(0.5f, 0.5f, 0.52f), 51, out _), 8f, 0.55f, 0.65f));
        static Material Walnut() => Mats.Named("gun_walnut") ?? Mats.Register("gun_walnut", Mats.Lit(new Color(0.5f, 0.3f, 0.17f), ProceduralTextures.FloorBoards(new Color(0.42f, 0.24f, 0.12f), 52, out _), 5f, 0.5f));

        /// <summary>Pump-action 12 gauge, gun space: +Z muzzle, +Y up, origin at the receiver (bore height).</summary>
        public static Transform ShotgunModel(Transform parent, out Transform pump)
        {
            var metal = Blued(); var wood = Walnut(); var dark = WM.Black;
            var g = parent.NewChild("ShotgunModel");
            var mb = new MeshBuilder();
            var cz = Quaternion.Euler(90, 0, 0);
            mb.Box(metal, new Vector3(0, -0.012f, 0.0f), new Vector3(0.042f, 0.068f, 0.21f));                              // receiver
            mb.Box(dark, new Vector3(0.0215f, 0.0f, 0.02f), new Vector3(0.002f, 0.022f, 0.07f));                          // ejection port
            mb.Cylinder(metal, new Vector3(0, 0.008f, 0.1f), 0.52f, 0.0115f, 0.0105f, 14, true, cz);                       // barrel
            mb.Box(metal, new Vector3(0, 0.0215f, 0.36f), new Vector3(0.006f, 0.003f, 0.5f));                              // vent rib
            mb.Sphere(WM.Brass, new Vector3(0, 0.026f, 0.615f), Vector3.one * 0.003f, 6, 4);                              // bead sight
            mb.Cylinder(metal, new Vector3(0, -0.019f, 0.1f), 0.46f, 0.0105f, 0.0105f, 12, true, cz);                      // magazine tube
            mb.Box(metal, new Vector3(0, -0.006f, 0.565f), new Vector3(0.012f, 0.036f, 0.018f));                          // barrel clamp
            mb.Box(metal, new Vector3(0, -0.056f, -0.005f), new Vector3(0.012f, 0.006f, 0.06f));                          // trigger guard
            mb.Box(metal, new Vector3(0, -0.07f, -0.035f), new Vector3(0.012f, 0.03f, 0.006f), Quaternion.Euler(-20, 0, 0));
            mb.Box(dark, new Vector3(0, -0.052f, 0.0f), new Vector3(0.005f, 0.022f, 0.006f), Quaternion.Euler(-12, 0, 0)); // trigger
            // stock: wrist (pistol-grip angle) and butt with recoil pad
            mb.Box(wood, new Vector3(0, -0.04f, -0.15f), new Vector3(0.036f, 0.056f, 0.12f), Quaternion.Euler(14, 0, 0));
            mb.Box(wood, new Vector3(0, -0.062f, -0.31f), new Vector3(0.04f, 0.11f, 0.24f), Quaternion.Euler(6, 0, 0));
            mb.Box(dark, new Vector3(0, -0.075f, -0.43f), new Vector3(0.042f, 0.125f, 0.02f), Quaternion.Euler(6, 0, 0));
            var go = new GameObject("Body"); go.transform.SetParent(g, false);
            go.AddComponent<MeshFilter>().sharedMesh = mb.Build("shotgun");
            go.AddComponent<MeshRenderer>().sharedMaterials = mb.Materials.ToArray();
            pump = g.NewChild("Pump", new Vector3(0, -0.019f, 0.3f));
            var pm = new MeshBuilder();
            for (int i = 0; i < 9; i++) pm.Box(wood, new Vector3(0, -0.004f, -0.08f + i * 0.02f), new Vector3(0.05f, 0.042f, 0.012f)); // grooved fore-end
            pm.Box(wood, new Vector3(0, -0.004f, 0f), new Vector3(0.046f, 0.038f, 0.18f));
            pm.Box(metal, new Vector3(0.018f, 0.01f, -0.16f), new Vector3(0.004f, 0.008f, 0.16f));                         // action bar
            var pgo = new GameObject("PumpMesh"); pgo.transform.SetParent(pump, false);
            pgo.AddComponent<MeshFilter>().sharedMesh = pm.Build("pump");
            pgo.AddComponent<MeshRenderer>().sharedMaterials = pm.Materials.ToArray();
            return g;
        }

        void BuildShotgun()
        {
            gun = transform.NewChild("Gun");
            ShotgunModel(gun, out action);
            muzzle = gun.NewChild("Muzzle", new Vector3(0, 0.008f, 0.63f));
            sight = gun.NewChild("Sight", new Vector3(0, 0.028f, 0f));
            hipPos = new Vector3(0.13f, -0.135f, 0.3f);
            adsPos = new Vector3(0f, -sight.localPosition.y, 0.2f);
            mountLight = MountedLight(gun, new Vector3(0, -0.04f, 0.42f));
            AttachArms(new Vector3(0.02f, -0.07f, -0.165f), new Vector3(0f, -0.045f, 0.3f), action);
        }

        void BuildRifle()
        {
            gun = transform.NewChild("Gun");
            action = gun.NewChild("Bolt");
            bool real = PH.Has("rifle");
            if (real)
            {
                // model space: barrel along -X like the service pistol of the same collection; rotate so the muzzle points +Z
                var rot = Quaternion.Euler(0, 90f, 0);
                var bb = PH.PartBounds("rifle", "bolt");
                var body = PH.PartBounds("rifle", "body");
                Vector3 origin = rot * bb.center;               // receiver (bolt) at the gun origin
                var holder = gun.NewChild("RealRifle"); holder.localRotation = rot; holder.localPosition = -origin;
                var m = PH.GetMesh("rifle", "body", out var mats);
                var go = new GameObject("PH_rifle_body"); go.transform.SetParent(holder, false);
                go.AddComponent<MeshFilter>().sharedMesh = m; go.AddComponent<MeshRenderer>().sharedMaterials = mats;
                var bh = action.NewChild("RealBolt"); bh.localRotation = rot; bh.localPosition = -origin;
                var bm = PH.GetMesh("rifle", "bolt", out var bmats);
                var bgo = new GameObject("PH_rifle_bolt"); bgo.transform.SetParent(bh, false);
                bgo.AddComponent<MeshFilter>().sharedMesh = bm; bgo.AddComponent<MeshRenderer>().sharedMaterials = bmats;
                Vector3 bmin = rot * body.min - origin, bmax = rot * body.max - origin;
                float front = Mathf.Max(bmin.z, bmax.z), top = Mathf.Max(bmin.y, bmax.y);
                muzzle = gun.NewChild("Muzzle", new Vector3(0, 0f, front));
                sight = gun.NewChild("Sight", new Vector3(0, top - 0.024f, 0f));   // scope axis
            }
            else
            {
                var metal = Blued(); var wood = Walnut();
                var mb = new MeshBuilder(); var cz = Quaternion.Euler(90, 0, 0);
                mb.Box(metal, new Vector3(0, 0, 0.02f), new Vector3(0.03f, 0.04f, 0.2f));
                mb.Cylinder(metal, new Vector3(0, 0.005f, 0.12f), 0.56f, 0.009f, 0.007f, 12, true, cz);
                mb.Cylinder(WM.Black, new Vector3(0, 0.055f, -0.06f), 0.3f, 0.016f, 0.016f, 12, true, cz);
                mb.Box(wood, new Vector3(0, -0.02f, 0.25f), new Vector3(0.04f, 0.04f, 0.4f));
                mb.Box(wood, new Vector3(0, -0.045f, -0.14f), new Vector3(0.035f, 0.05f, 0.14f), Quaternion.Euler(12, 0, 0));
                mb.Box(wood, new Vector3(0, -0.065f, -0.33f), new Vector3(0.04f, 0.11f, 0.26f), Quaternion.Euler(5, 0, 0));
                var go = new GameObject("Body"); go.transform.SetParent(gun, false);
                go.AddComponent<MeshFilter>().sharedMesh = mb.Build("rifle"); go.AddComponent<MeshRenderer>().sharedMaterials = mb.Materials.ToArray();
                muzzle = gun.NewChild("Muzzle", new Vector3(0, 0.005f, 0.68f));
                sight = gun.NewChild("Sight", new Vector3(0, 0.055f, 0f));
            }
            hipPos = new Vector3(0.13f, -0.15f, 0.3f);
            adsPos = new Vector3(0f, -sight.localPosition.y, 0.16f);
            mountLight = MountedLight(gun, new Vector3(0.026f, -0.012f, 0.34f));
            AttachArms(new Vector3(0.02f, -0.065f, -0.13f), new Vector3(0f, -0.045f, 0.24f), null);
        }

        void AttachArms(Vector3 rightWrist, Vector3 foreEnd, Transform leftParent)
        {
            arms = FpsArms.Create(transform, gun, Layers.Viewmodel);
            if (arms == null) return;
            // right hand wraps the wrist of the stock, index finger toward the trigger; back of the hand outward (+X)
            arms.gripR.localPosition = rightWrist;
            arms.gripR.localRotation = FpsArms.HandFrame(true, new Vector3(0f, -0.25f, 1f), new Vector3(1f, 0.2f, 0f));
            // left hand cradles the fore-end from below, fingers curling up the far side; rides the pump when present
            if (leftParent != null) { arms.gripL.SetParent(leftParent, false); arms.gripL.localPosition = new Vector3(-0.012f, -0.03f, 0f); }
            else arms.gripL.localPosition = foreEnd + new Vector3(-0.012f, -0.012f, 0f);
            arms.gripL.localRotation = FpsArms.HandFrame(false, new Vector3(0.75f, 0.55f, 0.35f), new Vector3(-0.35f, -1f, 0f));
        }

        static Transform MountedLight(Transform gun, Vector3 at)
        {
            var t = gun.NewChild("MountedLight", at);
            var mb = new MeshBuilder(); var cz = Quaternion.Euler(90, 0, 0);
            mb.Cylinder(WM.Black, new Vector3(0, 0, -0.05f), 0.1f, 0.012f, 0.014f, 10, true, cz);
            mb.Cylinder(Mats.Emissive(new Color(1f, 0.97f, 0.88f), new Color(2f, 1.9f, 1.5f)), new Vector3(0, 0, 0.05f), 0.003f, 0.013f, 0.013f, 10, true, cz);
            mb.Box(WM.Black, new Vector3(0, 0.014f, 0f), new Vector3(0.01f, 0.012f, 0.03f));
            var go = new GameObject("MountedLightMesh"); go.transform.SetParent(t, false);
            go.AddComponent<MeshFilter>().sharedMesh = mb.Build("mountlight");
            go.AddComponent<MeshRenderer>().sharedMaterials = mb.Materials.ToArray();
            t.gameObject.SetActive(false);
            return t;
        }

        // ------------------------------------------------------------------ equip

        public void Draw()
        {
            gameObject.SetActive(true);
            holstering = false; equipT = 1f; Reloading = false; cycleT = 0f;
        }

        public void Holster() { if (gameObject.activeSelf) { holstering = true; Reloading = false; } }
        public void HolsterInstant() { holstering = false; Reloading = false; aimT = 0f; gameObject.SetActive(false); if (owner != null && owner.viewCam != null) owner.viewCam.fieldOfView = ViewFovBase; }
        public void SetMountedLight(bool on) { if (mountLight != null && mountLight.gameObject.activeSelf != on) mountLight.gameObject.SetActive(on); }
        public void RefillOnRespawn() { if (Mag < MagSize) Mag = MagSize; Reloading = false; cycleT = 0f; }

        void OnDisable() { Aiming = false; aimT = 0f; if (owner != null) { owner.ExtraZoom = 0f; if (owner.viewCam != null) owner.viewCam.fieldOfView = ViewFovBase; } }

        // ------------------------------------------------------------------ update

        void Update()
        {
            if (owner == null) return;
            float dt = Time.deltaTime;
            bool playing = GameManager.I == null || GameManager.I.State == GameState.Playing;
            bool canAct = playing && owner.InputEnabled && !owner.IsDead && !GameInput.BlockGameplay && !holstering;

            if (holstering)
            {
                equipT = Mathf.MoveTowards(equipT, 1f, dt * 3.2f);
                if (equipT >= 1f) { HolsterInstant(); return; }
            }
            else equipT = Mathf.MoveTowards(equipT, 0f, dt * 2.2f);

            Aiming = canAct && GameInput.AimHeld && !Reloading && !owner.IsSprinting && equipT < 0.3f;
            aimT = Mathf.MoveTowards(aimT, Aiming ? 1f : 0f, dt * (kind == Kind.Rifle ? 5f : 6.5f));
            sprintT = Mathf.MoveTowards(sprintT, owner.IsSprinting ? 1f : 0f, dt * 5f);

            // ---- fire (also interrupts a round-by-round reload)
            if (canAct && GameInput.FirePressed && sprintT < 0.5f && equipT <= 0.05f && cycleT <= 0f)
            {
                if (Mag > 0) { Reloading = false; Fire(); }
                else
                {
                    AudioManager.UI(SoundBank.I?.DryFire, 0.7f);
                    if (Reserve > 0) StartReload(); else UIManager.I?.Notify("Sem munição (" + AmmoName + ")");
                }
            }
            if (canAct && GameInput.ReloadPressed && !Reloading && Mag < MagSize && Reserve > 0 && cycleT <= 0f) StartReload();

            // ---- action cycling (pump back and forward / bolt up-back-forward-down)
            float actionAmt = 0f, actionTwist = 0f, gunKick = 0f;
            if (cycleT > 0f)
            {
                cycleT -= dt;
                float k = 1f - cycleT / cycleTime;
                if (pendingCycle && k > 0.25f) { pendingCycle = false; AudioManager.UI(kind == Kind.Shotgun ? SoundBank.I?.ShotgunPump : SoundBank.I?.RifleBolt, 0.75f); EjectShell(); }
                if (kind == Kind.Shotgun)
                {
                    float m = Mathf.Clamp01((k - 0.25f) / 0.5f);
                    actionAmt = Mathf.Sin(m * Mathf.PI);                // back then forward
                    gunKick = actionAmt * 0.5f;
                }
                else
                {
                    float m = Mathf.Clamp01((k - 0.2f) / 0.65f);
                    actionTwist = Mathf.Clamp01(m * 4f) * Mathf.Clamp01((1f - m) * 4f);   // lift, then lower at the end
                    actionAmt = Mathf.Sin(m * Mathf.PI);
                    gunKick = actionAmt * 0.6f;
                }
            }

            // ---- reload: rounds go in one at a time
            float reloadTilt = 0f;
            if (Reloading)
            {
                reloadT += dt;
                reloadTilt = Mathf.Clamp01(reloadT * 5f);
                if (reloadT >= insertTime)
                {
                    reloadT = 0f;
                    if (Mag < MagSize && Reserve > 0)
                    {
                        Mag++; TakeReserve(1);
                        AudioManager.UI(SoundBank.I?.ShellInsert, 0.6f, Random.Range(0.95f, 1.05f));
                    }
                    if (Mag >= MagSize || Reserve <= 0)
                    {
                        Reloading = false;
                        if (kind == Kind.Rifle) { cycleT = cycleTime * 0.8f; pendingCycle = false; AudioManager.UI(SoundBank.I?.RifleBolt, 0.6f); }
                    }
                }
            }

            if (action != null)
            {
                if (kind == Kind.Shotgun) action.localPosition = new Vector3(0, -0.019f, 0.3f - 0.085f * actionAmt);
                else action.localPosition = new Vector3(0, 0, -0.075f * actionAmt);
                if (kind == Kind.Rifle) action.localRotation = Quaternion.Euler(0, 0, -60f * actionTwist);
            }

            if (flashT > 0f) { flashT -= dt; flashQuad.enabled = flashT > 0f; }

            // ---- sway, bob, recoil springs
            Vector2 look = canAct ? GameInput.LookDelta : Vector2.zero;
            sway = Vector2.Lerp(sway, new Vector2(-look.x, -look.y) * 0.003f * (Aiming ? 0.2f : 1f), dt * 7f);
            float spd = owner.Speed01, t = Time.time;
            float bobAmp = (1f - aimT * 0.85f) * Mathf.Clamp01(spd * 1.5f);
            Vector3 bob = new Vector3(Mathf.Sin(t * (owner.IsSprinting ? 10f : 7.5f)) * 0.01f, Mathf.Abs(Mathf.Cos(t * (owner.IsSprinting ? 10f : 7.5f))) * 0.012f, 0f) * bobAmp;
            Vector3 breathe = new Vector3(Mathf.Sin(t * 0.8f) * 0.001f, Mathf.Sin(t * 1.4f) * 0.002f, 0) * (1f - aimT * 0.8f);
            posVel += (-posOffset * 120f - posVel * 16f) * dt; posOffset += posVel * dt;
            rotVel += (-rotOffset * 130f - rotVel * 14f) * dt; rotOffset += rotVel * dt;

            Vector3 basePos = Vector3.Lerp(hipPos, adsPos, aimT);
            Vector3 sprintPos = new Vector3(-0.02f, -0.05f, -0.04f) * sprintT;
            Vector3 reloadPos = new Vector3(-0.03f, -0.03f, 0f) * reloadTilt;
            gun.localPosition = basePos + sprintPos + reloadPos + bob + breathe + posOffset + new Vector3(sway.x, sway.y, 0)
                                + new Vector3(0.05f * equipT, -0.32f * equipT, -0.05f * equipT) + new Vector3(0, -0.01f, -0.01f) * gunKick;
            gun.localRotation = Quaternion.Euler(rotOffset.x - sprintT * 18f + 45f * equipT + reloadTilt * -8f + gunKick * 4f,
                                                 rotOffset.y - sprintT * 40f + sway.x * 160f - 25f * equipT,
                                                 rotOffset.z + sprintT * 15f + reloadTilt * 28f);
            if (arms != null) arms.leftAway = Mathf.MoveTowards(arms.leftAway, Reloading && kind == Kind.Shotgun ? 0.35f : 0f, dt * 4f);

            if (owner.viewCam != null) owner.viewCam.fieldOfView = Mathf.Lerp(ViewFovBase, adsFov, aimT);
            owner.ExtraZoom = adsZoom * aimT;
        }

        public void StartReload()
        {
            if (Reloading || Mag >= MagSize || Reserve <= 0) return;
            Reloading = true; reloadT = -0.15f;
        }

        void Fire()
        {
            Mag--; lastShot = Time.time;
            GameEvents.Add("shots_fired");
            var cam = owner.cam.transform;
            float sp = Mathf.Lerp(spreadHip, spreadAds, aimT) + owner.Speed01 * (kind == Kind.Rifle ? 3f : 1.5f) * (1f - aimT * 0.6f);
            AudioManager.UI(kind == Kind.Shotgun ? SoundBank.I?.ShotgunBlast : SoundBank.I?.RifleShot, 1f, Random.Range(0.96f, 1.04f));
            GameEvents.MakeNoise(owner.transform.position, kind == Kind.Shotgun ? 80f : 120f);
            flashT = 0.06f;
            flashQuad.transform.localRotation = Quaternion.Euler(0, 0, Random.Range(0, 360f));
            flashQuad.transform.localScale = Vector3.one * (kind == Kind.Shotgun ? Random.Range(0.24f, 0.32f) : Random.Range(0.18f, 0.24f));
            flashQuad.enabled = true;
            FX.Flash(cam.position + cam.forward * 1f, 8f, 0.07f);
            FX.Smoke(cam.position + cam.forward * 1.1f - cam.up * 0.05f, cam.forward, 3, new Color(0.72f, 0.72f, 0.72f, 0.28f), 0.3f);
            float kick = kind == Kind.Shotgun ? 1f : 0.85f;
            posVel += new Vector3(Random.Range(-0.1f, 0.1f), 0.15f, -2.4f) * kick * (Aiming ? 0.7f : 1f);
            rotVel += new Vector3(-260f, Random.Range(-40f, 40f), Random.Range(-25f, 25f)) * kick * (Aiming ? 0.6f : 1f);
            owner.AddRecoil((kind == Kind.Shotgun ? 4.2f : 3.4f) * (Aiming ? 0.75f : 1f), Random.Range(-0.6f, 0.6f));
            owner.Shake(kind == Kind.Shotgun ? 0.3f : 0.22f);
            cycleT = cycleTime; pendingCycle = Mag > 0 || kind == Kind.Rifle;

            for (int i = 0; i < pellets; i++)
            {
                Vector2 r = Random.insideUnitCircle * sp * 0.5f;
                Vector3 dir = Quaternion.Euler(r.y, r.x, 0) * cam.forward;
                if (!Physics.Raycast(cam.position, dir, out var hit, range, Layers.ShootMask, QueryTriggerInteraction.Ignore)) continue;
                var hb = hit.collider.GetComponent<Hitbox>();
                var dmg = hit.collider.GetComponentInParent<IDamageable>();
                Surface surf = SurfaceTag.Of(hit.collider);
                if (hit.collider is TerrainCollider) surf = TerrainBuilder.SurfaceAt(hit.point, out _) == Surface.Concrete ? Surface.Concrete : Surface.Dirt;
                if (hb != null) surf = hb.surface;
                if (i < 4 || hb != null) FX.Impact(hit.point, hit.normal, surf, hit.collider);
                if (dmg != null && !(dmg is PlayerController))
                {
                    bool head = hb != null && hb.isHead;
                    float mult = hb != null ? hb.multiplier : 1f;
                    float falloff = kind == Kind.Shotgun ? Mathf.Lerp(1f, 0.15f, Mathf.InverseLerp(8f, 40f, hit.distance)) : 1f;
                    dmg.TakeDamage(new DamageInfo { amount = damage * mult * falloff, point = hit.point, normal = hit.normal, direction = dir, headshot = head, source = owner.gameObject });
                    UIManager.I?.HitMarker(head);
                    GameEvents.Add("shots_hit");
                }
                if (hit.rigidbody != null) hit.rigidbody.AddForceAtPosition(dir * (kind == Kind.Shotgun ? 3f : 9f), hit.point, ForceMode.Impulse);
            }
        }

        void EjectShell()
        {
            var cam = owner.cam.transform;
            var go = shells[shellIdx];
            if (go == null)
            {
                go = new GameObject("Shell");
                var mb = new MeshBuilder();
                if (kind == Kind.Shotgun)
                {
                    mb.Cylinder(shellMat, new Vector3(0, -0.03f, 0), 0.05f, 0.0105f, 0.0105f, 10, true);
                    mb.Cylinder(WM.Brass, new Vector3(0, -0.033f, 0), 0.016f, 0.011f, 0.011f, 10, true);
                }
                else mb.Cylinder(shellMat, new Vector3(0, -0.032f, 0), 0.063f, 0.006f, 0.0045f, 8, true);
                go.AddComponent<MeshFilter>().sharedMesh = mb.Build("shell_" + kind);
                go.AddComponent<MeshRenderer>().sharedMaterials = mb.Materials.ToArray();
                var col = go.AddComponent<CapsuleCollider>(); col.radius = 0.01f; col.height = 0.06f;
                var rb = go.AddComponent<Rigidbody>(); rb.mass = 0.02f; rb.collisionDetectionMode = CollisionDetectionMode.ContinuousSpeculative;
                go.AddComponent<ShellCasing>();
                Physics.IgnoreCollision(col, owner.cc);
                shells[shellIdx] = go;
            }
            shellIdx = (shellIdx + 1) % shells.Length;
            go.SetActive(true);
            go.transform.position = cam.position + cam.forward * 0.4f + cam.right * 0.12f - cam.up * 0.1f;
            go.transform.rotation = Random.rotation;
            var body = go.GetComponent<Rigidbody>();
            body.linearVelocity = owner.Velocity + cam.right * Random.Range(1.6f, 2.3f) + cam.up * Random.Range(0.8f, 1.5f);
            body.angularVelocity = Random.insideUnitSphere * 15f;
            go.GetComponent<ShellCasing>().Reset();
        }
    }
}
