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
        // hands: rifle right hand works the bolt and feeds rounds; shotgun left hand fetches shells into the loading port
        Transform boltGrab, rhTarget, portGrab; Vector3 portBase, rhPortPos; Quaternion rhPortRot;
        GameObject roundR, shellL;
        float triggerT, boltOpen, rhPort; bool closing;
        Vector3 moveLag;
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
            // receiver: rounded slab with a slightly lower, narrower rear
            mb.Loft(metal, new[] { new Vector4(-0.105f, -0.016f, 0.02f, 0.03f), new Vector4(-0.08f, -0.013f, 0.021f, 0.033f), new Vector4(0.09f, -0.012f, 0.021f, 0.034f), new Vector4(0.105f, -0.014f, 0.019f, 0.03f) }, 6f, 20);
            mb.Box(dark, new Vector3(0.0215f, 0.0f, 0.02f), new Vector3(0.002f, 0.022f, 0.07f));                          // ejection port
            mb.Cylinder(metal, new Vector3(0, 0.008f, 0.1f), 0.52f, 0.0115f, 0.0105f, 20, true, cz);                       // barrel
            mb.Cylinder(dark, new Vector3(0, 0.008f, 0.6195f), 0.001f, 0.0085f, 0.0085f, 16, true, cz);                     // bore
            mb.Box(metal, new Vector3(0, 0.0215f, 0.36f), new Vector3(0.006f, 0.003f, 0.5f));                              // vent rib
            mb.Sphere(WM.Brass, new Vector3(0, 0.026f, 0.615f), Vector3.one * 0.003f, 6, 4);                              // bead sight
            mb.Cylinder(metal, new Vector3(0, -0.019f, 0.1f), 0.46f, 0.0105f, 0.0105f, 18, true, cz);                      // magazine tube
            mb.Cylinder(metal, new Vector3(0, -0.019f, 0.56f), 0.012f, 0.0118f, 0.0118f, 18, true, cz);                     // magazine cap
            mb.Box(metal, new Vector3(0, -0.006f, 0.565f), new Vector3(0.012f, 0.036f, 0.018f));                          // barrel clamp
            mb.Box(metal, new Vector3(0, -0.056f, -0.005f), new Vector3(0.012f, 0.006f, 0.06f));                          // trigger guard
            mb.Box(metal, new Vector3(0, -0.07f, -0.035f), new Vector3(0.012f, 0.03f, 0.006f), Quaternion.Euler(-20, 0, 0));
            mb.Box(dark, new Vector3(0, -0.052f, 0.0f), new Vector3(0.005f, 0.022f, 0.006f), Quaternion.Euler(-12, 0, 0)); // trigger
            // stock: one smooth piece from the receiver through the slim wrist (where the right hand sits) to the butt
            mb.Loft(wood, new[] {
                new Vector4(-0.1f, -0.017f, 0.019f, 0.029f), new Vector4(-0.13f, -0.03f, 0.0175f, 0.027f), new Vector4(-0.17f, -0.045f, 0.0165f, 0.026f),
                new Vector4(-0.22f, -0.056f, 0.019f, 0.036f), new Vector4(-0.3f, -0.064f, 0.0205f, 0.05f), new Vector4(-0.37f, -0.069f, 0.021f, 0.058f),
                new Vector4(-0.42f, -0.072f, 0.0212f, 0.062f) }, 2.8f, 20);
            mb.Loft(dark, new[] { new Vector4(-0.421f, -0.072f, 0.0214f, 0.0625f), new Vector4(-0.44f, -0.073f, 0.0214f, 0.063f) }, 2.8f, 20);   // recoil pad
            var go = new GameObject("Body"); go.transform.SetParent(g, false);
            go.AddComponent<MeshFilter>().sharedMesh = mb.Build("shotgun");
            go.AddComponent<MeshRenderer>().sharedMaterials = mb.Materials.ToArray();
            pump = g.NewChild("Pump", new Vector3(0, -0.019f, 0.3f));
            var pm = new MeshBuilder();
            // grooved fore-end: rounded body with alternating ribs
            var ribs = new Vector4[20];
            for (int i = 0; i < ribs.Length; i++)
            {
                float z = -0.09f + i * (0.18f / (ribs.Length - 1));
                bool rib = i > 1 && i < ribs.Length - 2 && i % 2 == 0;
                float taper = i == 0 || i == ribs.Length - 1 ? 0.88f : 1f;
                ribs[i] = new Vector4(z, -0.004f, (rib ? 0.0255f : 0.0235f) * taper, (rib ? 0.0215f : 0.0198f) * taper);
            }
            pm.Loft(wood, ribs, 2.6f, 20);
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
            if (arms != null)
            {
                // loading port under the receiver: palm up, thumb pushing the shell in
                portBase = new Vector3(-0.022f, -0.105f, -0.06f);
                portGrab = gun.NewChild("LoadingPort", portBase);
                portGrab.localRotation = FpsArms.HandFrame(false, new Vector3(0.15f, 0.45f, 0.88f), new Vector3(-0.3f, -1f, 0.15f));
                arms.altL = portGrab;
                shellL = Cartridge(arms.HandL, false, true);
            }
            if (ExternalFirearm.DressShotgun(gun, action, arms, muzzle, sight))
                adsPos = new Vector3(-sight.localPosition.x, -sight.localPosition.y, 0.2f);
        }

        /// <summary>A round held between thumb and index of a hand bone (rest hand: fingers along ±X, palm -Y, thumb +Z).</summary>
        GameObject Cartridge(Transform hand, bool right, bool shotshell)
        {
            if (hand == null) return null;
            var mb = new MeshBuilder();
            var along = Quaternion.Euler(0, 0, 90);   // cylinder axis along the fingers
            if (shotshell)
            {
                mb.Cylinder(shellMat ?? Mats.Lit(new Color(0.6f, 0.1f, 0.08f), null, 1f, 0.4f), Vector3.zero, 0.05f, 0.0105f, 0.0105f, 12, true, along);
                mb.Cylinder(WM.Brass, new Vector3(right ? -0.028f : 0.028f, 0, 0), 0.014f, 0.011f, 0.011f, 12, true, along);
            }
            else
            {
                mb.Cylinder(WM.Brass, Vector3.zero, 0.063f, 0.006f, 0.0045f, 10, true, along);
            }
            var go = new GameObject(shotshell ? "ShellInHand" : "RoundInHand");
            go.transform.SetParent(hand, false);
            go.transform.localPosition = new Vector3(right ? 0.075f : -0.075f, -0.018f, 0.03f);
            go.AddComponent<MeshFilter>().sharedMesh = mb.Build(go.name);
            go.AddComponent<MeshRenderer>().sharedMaterials = mb.Materials.ToArray();
            go.layer = Layers.Viewmodel;
            var mr = go.GetComponent<MeshRenderer>(); mr.shadowCastingMode = ShadowCastingMode.Off; mr.receiveShadows = false;
            go.SetActive(false);
            return go;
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
                // the bolt part's bounds include its handle, so the bore (and the scope above it) sits off x = 0
                float bore = (bmin.x + bmax.x) * 0.5f;
                muzzle = gun.NewChild("Muzzle", new Vector3(bore, 0f, front));
                sight = gun.NewChild("Sight", new Vector3(bore, top - 0.024f, 0f));   // scope axis
                Vector3 kmin = rot * bb.min - origin, kmax = rot * bb.max - origin;
                // bolt knob: end of the handle, low on the right of the bolt
                boltGrab = action.NewChild("BoltKnob", new Vector3(Mathf.Max(kmin.x, kmax.x) - 0.004f, Mathf.Min(kmin.y, kmax.y) + 0.004f, 0.013f));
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
                boltGrab = action.NewChild("BoltKnob", new Vector3(0.035f, -0.005f, -0.02f));
            }
            hipPos = new Vector3(0.13f, -0.15f, 0.3f);
            adsPos = new Vector3(-sight.localPosition.x, -sight.localPosition.y, 0.16f);
            mountLight = MountedLight(gun, new Vector3(0.026f, -0.012f, 0.34f));
            AttachArms(new Vector3(0.02f, -0.065f, -0.13f), new Vector3(0f, -0.045f, 0.24f), null);
            if (arms != null)
            {
                // right hand pose on the knob: wrist behind and right of it, fingers reaching in, back of the hand out
                Vector3 fd = new Vector3(-0.55f, 0.1f, 0.83f).normalized;
                boltGrab = boltGrab.NewChild("Wrist", -fd * 0.085f);
                boltGrab.localRotation = FpsArms.HandFrame(true, fd, new Vector3(0.6f, 0.75f, -0.1f));
                rhTarget = gun.NewChild("RightHandTarget");
                // feeding: hand comes in from the right under the scope, fingertips in the open action above the magazine
                rhPortPos = new Vector3(sight.localPosition.x + 0.066f, 0.029f, -0.011f);
                rhPortRot = FpsArms.HandFrame(true, new Vector3(-0.75f, -0.25f, 0.6f), new Vector3(0.45f, 0.85f, 0.1f));
                arms.altR = rhTarget;
                roundR = Cartridge(arms.HandR, true, false);
            }
            if (ExternalFirearm.DressRifle(gun, action, arms, muzzle, sight, boltGrab))
                adsPos = new Vector3(-sight.localPosition.x, -sight.localPosition.y, 0.16f);
        }

        void AttachArms(Vector3 rightWrist, Vector3 foreEnd, Transform leftParent)
        {
            arms = FpsArms.Create(transform, gun, Layers.Viewmodel);
            if (arms == null) return;
            // right hand wraps the wrist of the stock, index finger toward the trigger; back of the hand outward (+X)
            arms.gripR.localPosition = rightWrist + new Vector3(0.008f, 0.032f, 0f);   // up onto the wrist of the stock (it sat a hand's width below)
            arms.gripR.localRotation = FpsArms.HandFrame(true, new Vector3(-0.1f, -0.35f, 1f), new Vector3(1f, 0.45f, 0f));
            // left hand cradles the fore-end from below, fingers curling up the far side; rides the pump when present
            // (palm up under the wood, knuckle line across and forward; the fingers climb the right side, not over the top)
            if (leftParent != null) { arms.gripL.SetParent(leftParent, false); arms.gripL.localPosition = new Vector3(-0.032f, -0.02f, -0.10f); }
            else arms.gripL.localPosition = foreEnd + new Vector3(-0.032f, -0.005f, -0.06f);
            arms.shoulderShiftL = new Vector3(0.094f, -0.016f, 0.207f);   // bladed stance: left shoulder forward/in
            // heel of the palm under the left-bottom, knuckles just right of centre so the curled fingers hug the right side
            arms.gripL.localRotation = FpsArms.HandFrame(false, new Vector3(0.5f, 0.12f, 0.86f), new Vector3(-0.2f, -1f, 0.1f));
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
            closing = false; boltOpen = 0f; rhPort = 0f; triggerT = 0f;
            if (arms != null) { arms.altRW = 0f; arms.altLW = 0f; arms.leftAway = 0f; }
            if (shellL != null) shellL.SetActive(false);
            if (roundR != null) roundR.SetActive(false);
        }

        public void Holster() { if (gameObject.activeSelf) { holstering = true; Reloading = false; } }
        public void HolsterInstant() { holstering = false; Reloading = false; aimT = 0f; gameObject.SetActive(false); if (owner != null && owner.viewCam != null) owner.viewCam.fieldOfView = ViewFovBase; }
        public Transform MountLight => mountLight;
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
                if (Reloading && kind == Kind.Rifle && boltOpen > 0.05f && Mag > 0) { Reloading = false; CloseBolt(); }   // bolt is open: close it first
                else if (Mag > 0) { Reloading = false; Fire(); }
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
                else if (closing)
                {
                    // after loading: push the open bolt home, then turn the handle down
                    actionAmt = 1f - Mathf.SmoothStep(0f, 1f, k / 0.55f);
                    actionTwist = 1f - Mathf.SmoothStep(0f, 1f, (k - 0.55f) / 0.3f);
                    gunKick = actionAmt * 0.3f;
                }
                else
                {
                    float m = Mathf.Clamp01((k - 0.2f) / 0.65f);
                    actionTwist = Mathf.Clamp01(m * 4f) * Mathf.Clamp01((1f - m) * 4f);   // lift, then lower at the end
                    actionAmt = Mathf.Sin(m * Mathf.PI);
                    gunKick = actionAmt * 0.6f;
                }
                if (cycleT <= 0f) closing = false;
            }
            if (kind == Kind.Rifle)
            {
                // loading through the top: the bolt stays open (handle up, bolt back) while rounds go in
                boltOpen = Mathf.MoveTowards(boltOpen, Reloading ? 1f : 0f, dt * (Reloading ? 3.5f : 20f));
                if (Reloading) { actionTwist = Mathf.Clamp01(boltOpen * 2f); actionAmt = Mathf.Clamp01(boltOpen * 2f - 1f); }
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
                        AudioManager.UI(SoundBank.I != null ? SoundBank.I.PlayerShellIn(kind == Kind.Shotgun) : null, 0.6f, Random.Range(0.95f, 1.05f));
                    }
                    if (Mag >= MagSize || Reserve <= 0)
                    {
                        Reloading = false;
                        if (kind == Kind.Rifle) CloseBolt();
                    }
                }
            }

            if (action != null)
            {
                if (kind == Kind.Shotgun) action.localPosition = new Vector3(0, -0.019f, 0.3f - 0.085f * actionAmt);
                else action.localPosition = new Vector3(0, 0, -0.075f * actionAmt);
                if (kind == Kind.Rifle) action.localRotation = Quaternion.Euler(0, 0, -60f * actionTwist);
            }

            if (flashT > 0f) { flashT -= dt; flashQuad.enabled = flashT > 0f && !PlayerView.Third; }

            // ---- sway, bob, recoil springs
            Vector2 look = canAct ? GameInput.LookDelta : Vector2.zero;
            sway = Vector2.Lerp(sway, new Vector2(-look.x, -look.y) * 0.003f * (Aiming ? 0.2f : 1f), dt * 7f);
            float spd = owner.Speed01, t = Time.time;
            float bobAmp = (1f - aimT * 0.85f) * Mathf.Clamp01(spd * 1.5f);
            Vector3 bob = new Vector3(Mathf.Sin(t * (owner.IsSprinting ? 10f : 7.5f)) * 0.01f, Mathf.Abs(Mathf.Cos(t * (owner.IsSprinting ? 10f : 7.5f))) * 0.012f, 0f) * bobAmp;
            Vector3 breathe = new Vector3(Mathf.Sin(t * 0.8f) * 0.001f, Mathf.Sin(t * 1.4f) * 0.002f, 0) * (1f - aimT * 0.8f);
            // heavy gun trails the body: strafes roll it, jumps and landings lift and drop it
            Vector3 lv = owner.transform.InverseTransformDirection(owner.Velocity);
            lv.x = Mathf.Clamp(lv.x, -6f, 6f); lv.y = Mathf.Clamp(lv.y, -8f, 8f); lv.z = Mathf.Clamp(lv.z, -6f, 6f);
            moveLag = Vector3.Lerp(moveLag, lv, 1f - Mathf.Exp(-dt * 5f));
            float lagAmt = 1f - aimT * 0.8f;
            Vector3 lagPos = new Vector3(-moveLag.x * 0.004f, -moveLag.y * 0.005f, -moveLag.z * 0.002f) * lagAmt;
            posVel += (-posOffset * 120f - posVel * 16f) * dt; posOffset += posVel * dt;
            rotVel += (-rotOffset * 130f - rotVel * 14f) * dt; rotOffset += rotVel * dt;

            Vector3 basePos = Vector3.Lerp(hipPos, adsPos, aimT);
            Vector3 sprintPos = new Vector3(-0.02f, -0.05f, -0.04f) * sprintT;
            Vector3 reloadPos = new Vector3(-0.03f, -0.03f, 0f) * reloadTilt;
            gun.localPosition = basePos + sprintPos + reloadPos + bob + breathe + lagPos + posOffset + new Vector3(sway.x, sway.y, 0)
                                + new Vector3(0.05f * equipT, -0.32f * equipT, -0.05f * equipT) + new Vector3(0, -0.01f, -0.01f) * gunKick;
            gun.localRotation = Quaternion.Euler(rotOffset.x - sprintT * 18f + 45f * equipT + reloadTilt * -8f + gunKick * 4f + moveLag.y * 0.8f * lagAmt,
                                                 rotOffset.y - sprintT * 40f + sway.x * 160f - 25f * equipT,
                                                 rotOffset.z + sprintT * 15f + reloadTilt * 28f - moveLag.x * 1.6f * lagAmt);
            UpdateHands(dt, actionAmt + actionTwist);

            if (owner.viewCam != null) owner.viewCam.fieldOfView = Mathf.Lerp(ViewFovBase, adsFov, aimT);
            owner.ExtraZoom = adsZoom * aimT;
        }

        void CloseBolt()
        {
            closing = true; cycleT = cycleTime * 0.8f; pendingCycle = false;
            AudioManager.UI(SoundBank.I?.RifleBolt, 0.6f);
        }

        /// <summary>Hand choreography layered on the IK arms: trigger finger, bolt work, round/shell feeding.</summary>
        void UpdateHands(float dt, float actionMotion)
        {
            triggerT = Mathf.MoveTowards(triggerT, 0f, dt * 8f);
            if (arms == null) return;
            arms.trigger = triggerT;
            float ph = Reloading ? Mathf.Clamp01(reloadT / insertTime) : 0f;   // progress of the current round
            if (kind == Kind.Shotgun)
            {
                // per shell: hand drops to the belt, comes back to the port with a shell, thumbs it in
                arms.altLW = Mathf.MoveTowards(arms.altLW, Reloading ? 1f : 0f, dt * 5f);
                arms.leftAway = Reloading && reloadT > 0f ? 0.75f * Mathf.Sin(Mathf.Clamp01(ph / 0.45f) * Mathf.PI) : Mathf.MoveTowards(arms.leftAway, 0f, dt * 4f);
                arms.styleL = Reloading ? FpsArms.Grip.Shell : FpsArms.Grip.ForeEnd;
                if (portGrab != null) portGrab.localPosition = portBase + new Vector3(0f, 0.014f, 0.03f) * (Reloading ? Mathf.SmoothStep(0f, 1f, (ph - 0.62f) / 0.25f) : 0f);
                if (shellL != null) shellL.SetActive(Reloading && reloadT > 0f && ph > 0.25f && ph < 0.93f);
                arms.styleR = FpsArms.Grip.Pistol;
                return;
            }
            // rifle: right hand leaves the stock for the bolt knob whenever the bolt moves, and feeds rounds while it is open
            arms.styleL = FpsArms.Grip.ForeEnd;
            float onBolt = 0f;
            if (cycleT > 0f)
            {
                float k = 1f - cycleT / (closing ? cycleTime * 0.8f : cycleTime);
                onBolt = Mathf.SmoothStep(0f, 1f, (k - (closing ? 0f : 0.06f)) / 0.14f) * (1f - Mathf.SmoothStep(0f, 1f, (k - 0.86f) / 0.13f));
            }
            if (Reloading) onBolt = 1f;
            arms.altRW = Mathf.MoveTowards(arms.altRW, onBolt, dt * (onBolt > arms.altRW ? 9f : 6f));
            rhPort = Mathf.MoveTowards(rhPort, Reloading && boltOpen >= 0.99f ? 1f : 0f, dt * 5f);
            if (rhTarget != null && boltGrab != null)
            {
                Vector3 bp = gun.InverseTransformPoint(boltGrab.position);
                Quaternion br = Quaternion.Inverse(gun.rotation) * boltGrab.rotation;
                // thumb presses each round down into the magazine
                Vector3 push = new Vector3(0f, -0.018f, 0.006f) * (Reloading ? Mathf.SmoothStep(0f, 1f, (ph - 0.55f) / 0.25f) : 0f);
                rhTarget.localPosition = Vector3.Lerp(bp, rhPortPos + push, rhPort);
                rhTarget.localRotation = Quaternion.Slerp(br, rhPortRot, rhPort);
            }
            arms.styleR = rhPort > 0.5f ? FpsArms.Grip.Shell : arms.altRW > 0.5f ? FpsArms.Grip.Bolt : FpsArms.Grip.Pistol;
            if (roundR != null) roundR.SetActive(rhPort > 0.6f && ph > 0.08f && ph < 0.82f);
        }

        public void StartReload()
        {
            if (Reloading || Mag >= MagSize || Reserve <= 0) return;
            Reloading = true; reloadT = -0.15f;
        }

        void Fire()
        {
            Mag--; lastShot = Time.time; triggerT = 1f;
            GameEvents.Add("shots_fired");
            var cam = owner.cam.transform;
            float sp = Mathf.Lerp(spreadHip, spreadAds, aimT) + owner.Speed01 * (kind == Kind.Rifle ? 3f : 1.5f) * (1f - aimT * 0.6f);
            AudioManager.UI(SoundBank.I != null ? SoundBank.I.PlayerShot(kind == Kind.Shotgun ? NpcGun.Shotgun : NpcGun.Rifle) : null, 1f, Random.Range(0.98f, 1.02f));
            GameEvents.MakeNoise(owner.transform.position, kind == Kind.Shotgun ? 80f : 120f);
            flashT = 0.06f;
            flashQuad.transform.localRotation = Quaternion.Euler(0, 0, Random.Range(0, 360f));
            flashQuad.transform.localScale = Vector3.one * (kind == Kind.Shotgun ? Random.Range(0.24f, 0.32f) : Random.Range(0.18f, 0.24f));
            bool tp = PlayerView.ThirdMuzzle(out var tpMuzzle, out var tpFwd);
            flashQuad.enabled = !tp;
            FX.Flash(tp ? tpMuzzle + tpFwd * 0.05f : cam.position + cam.forward * 1f, 8f, 0.07f);
            FX.Smoke(tp ? tpMuzzle : cam.position + cam.forward * 1.1f - cam.up * 0.05f, tp ? tpFwd : cam.forward, 3, new Color(0.72f, 0.72f, 0.72f, 0.28f), 0.3f);
            if (tp) FX.WorldMuzzle(tpMuzzle, tpFwd);
            WeaponHub.NotifyFired(kind == Kind.Shotgun ? WeaponCatalog.Shotgun : WeaponCatalog.Rifle);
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
            if (PlayerView.ThirdMuzzle(out var tpM, out var tpF)) go.transform.position = tpM - tpF * 0.3f + Vector3.up * 0.03f;   // third person: from the gun's port
            go.transform.rotation = Random.rotation;
            var body = go.GetComponent<Rigidbody>();
            body.linearVelocity = owner.Velocity + cam.right * Random.Range(1.6f, 2.3f) + cam.up * Random.Range(0.8f, 1.5f);
            body.angularVelocity = Random.insideUnitSphere * 15f;
            go.GetComponent<ShellCasing>().Reset();
        }
    }
}
