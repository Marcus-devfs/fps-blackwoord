using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace TheLastCounty
{
    /// <summary>
    /// Realism &amp; Immersion 1.0: Harper's whole body, and the choice of first or third person (key X, GameInput.ViewPressed).
    /// The same body is used in both views: in first person it only casts Harper's shadow (the arms and gun stay on the
    /// viewmodel camera); in third person the camera sits over the right shoulder of the pitch pivot, pulled in by walls,
    /// and the body holds the gun the way armed NPCs do (<see cref="EnemyGunHold"/>: third-person gun model, both hands on it
    /// by IK, low ready or raised to the eye, recoil, bolt and reload). Position, inventory, weapons and health are the controller's own,
    /// so nothing is duplicated: only what is drawn changes.
    /// </summary>
    public class PlayerView : MonoBehaviour
    {
        public static PlayerView I;
        public static bool Third { get; private set; }
        public HumanAnimator Anim => anim;
        PlayerController p;
        HumanBody body; HumanAnimator anim;
        Renderer[] bodyR;
        // first person: a second copy of the body, drawn without head and arms (the viewmodel arms are Harper's own),
        // so looking down shows the torso, legs and boots; the full body above only casts the shadow
        HumanBody fpBody; HumanAnimator fpAnim; Renderer[] fpR;
        float dist;                                  // current camera pull-back (eased)
        // third person: one gun hold per weapon kind, the current one enabled
        readonly Dictionary<NpcGun, EnemyGunHold> holds = new Dictionary<NpcGun, EnemyGunHold>();
        EnemyGunHold hold; Transform aimPoint;
        float lastShot = -10f; bool wasReloading;
        // over the right shoulder: a little further out and higher than before, closer and tighter when aiming,
        // pulled back a touch when sprinting; lower when crouched (the pivot already drops with the eyes)
        static readonly Vector3 Shoulder = new Vector3(0.5f, 0.16f, -2.6f), ShoulderAim = new Vector3(0.58f, 0.07f, -1.45f),
                                ShoulderSprint = new Vector3(0.42f, 0.2f, -2.95f), ShoulderCrouch = new Vector3(0.52f, 0.22f, -2.2f);
        Vector3 camOff; float bodyYaw; bool camInit;
        const int CamMask = ~((1 << Layers.Player) | (1 << Layers.Viewmodel) | (1 << 2));

        public static void Attach(PlayerController pc)
        {
            if (pc == null || pc.GetComponent<PlayerView>() != null) return;
            I = pc.gameObject.AddComponent<PlayerView>();
            I.p = pc;
            Third = PlayerPrefs.GetInt("view3p", 0) == 1;
        }

        void Start()
        {
            if (!CharacterModels.Has("harper")) return;
            body = CharacterModels.Spawn("harper", transform);
            if (body == null) return;
            body.name = "HarperCorpo";
            anim = HumanAnimator.Attach(body, transform);
            anim.SetClips("idle", "walk", "run");
            bodyR = body.GetComponentsInChildren<Renderer>(true);
            fpBody = CharacterModels.Spawn("harper", transform);
            if (fpBody != null)
            {
                fpBody.name = "HarperCorpoPrimeiraPessoa";
                fpAnim = HumanAnimator.Attach(fpBody, transform);
                fpAnim.SetClips("idle", "walk", "run");
                foreach (var n in new[] { "head", "upperarm01.L", "upperarm01.R" })
                {
                    var b = fpBody.B(n);
                    if (b != null) b.localScale = Vector3.one * 0.001f;   // collapses the head (hair, eyes) and both arms
                }
                fpR = fpBody.GetComponentsInChildren<Renderer>(true);
                foreach (var r in fpR) { r.shadowCastingMode = ShadowCastingMode.Off; r.receiveShadows = true; }
            }
            Apply();
            WeaponHub.Fired += OnFired;
        }

        void OnDestroy() { WeaponHub.Fired -= OnFired; }

        void OnFired(int slot)
        {
            lastShot = Time.time;
            if (hold != null && hold.enabled) hold.Kick();
        }

        static NpcGun KindOf(int slot) => slot == WeaponCatalog.Pistol ? NpcGun.Pistol : slot == WeaponCatalog.Shotgun ? NpcGun.Shotgun
                                         : slot == WeaponCatalog.Rifle ? NpcGun.Rifle : NpcGun.None;

        /// <summary>Third person with a gun in hand: where the muzzle of the gun Harper holds is (flash, smoke and shells
        /// come out there instead of in front of the camera).</summary>
        public static bool ThirdMuzzle(out Vector3 pos, out Vector3 fwd)
        {
            pos = fwd = Vector3.zero;
            if (!Third || I == null || I.hold == null || !I.hold.enabled || I.hold.muzzle == null || !I.hold.gun.gameObject.activeInHierarchy) return false;
            pos = I.hold.muzzle.position; fwd = I.hold.gun.forward;
            return true;
        }

        /// <summary>Smoke test: the hold Harper's third-person body uses now (null in first person or unarmed).</summary>
        public EnemyGunHold Hold => hold != null && hold.enabled ? hold : null;

        /// <summary>Something else in the right hand of the body (the fishing rod, by its handle).</summary>
        public static Transform HandProp;
        /// <summary>The body's chest bone, and the body itself (its axes).</summary>
        public static Transform BodyChest(out Transform b) { b = I != null && I.body != null ? I.body.transform : null; return b != null ? I.body.chest : null; }

        // third person, no gun drawn: the torch Harper holds at chest height, along the beam
        Transform torch, torchLens;
        void HoldTorch(bool on)
        {
            if (on && torch == null && body.chest != null)
            {
                torch = new GameObject("LanternaNaMao").transform; torch.SetParent(transform, false); HandLight.Mesh(torch);
                torchLens = torch.NewChild("Lens"); torchLens.localPosition = new Vector3(0f, 0f, 0.1f);
            }
            if (torch == null) { anim.holdR = HandProp; return; }
            if (torch.gameObject.activeSelf != on) torch.gameObject.SetActive(on);
            anim.holdR = HandProp != null ? HandProp : on ? torch : null;
            if (!on) return;
            var b = body.transform; Vector3 at = body.chest.position + b.forward * 0.36f + b.right * 0.2f - b.up * 0.06f, to = p.FlashAim - at;
            Vector3 dir = to.sqrMagnitude > 0.5f ? to.normalized : p.cam.transform.forward; if (Vector3.Angle(b.forward, dir) > 80f) dir = Vector3.RotateTowards(b.forward, dir, 80f * Mathf.Deg2Rad, 0f);
            torch.SetPositionAndRotation(at, Quaternion.LookRotation(dir));
        }

        /// <summary>Third person: the lens of the torch in Harper's hand.</summary>
        public static bool TorchLens(out Vector3 at)
        {
            at = Vector3.zero; if (!Third || I == null || I.torch == null || !I.torch.gameObject.activeInHierarchy) return false;
            at = I.torchLens.position; return true;
        }

        void SetHold(NpcGun kind)
        {
            if (hold != null && hold.kind == kind && hold.enabled) return;
            if (hold != null) { hold.enabled = false; if (hold.gun != null) hold.gun.gameObject.SetActive(false); }
            hold = null;
            if (kind == NpcGun.None || body == null) return;
            if (holds.TryGetValue(kind, out hold) && hold != null && hold.Released) { Destroy(hold); hold = null; }   // dropped when Harper fell
            if (hold == null)
            {
                hold = EnemyGunHold.Attach(body.gameObject, body, anim, kind);
                if (hold == null) return;
                hold.external = true;
                if (aimPoint == null) aimPoint = new GameObject("MiraTerceiraPessoa").transform;
                hold.aimAt = aimPoint; hold.aimOffset = Vector3.zero;
                foreach (var r in hold.gun.GetComponentsInChildren<Renderer>(true)) r.shadowCastingMode = ShadowCastingMode.On;
                holds[kind] = hold;
            }
            hold.enabled = true; hold.gun.gameObject.SetActive(true);
        }

        /// <summary>Distance from the camera to Harper's eyes along the view (interaction rays start there in third person).</summary>
        public static float EyeOffset(Transform cam)
        {
            if (!Third || I == null || I.p == null || I.p.head == null) return 0f;
            return Mathf.Max(0f, Vector3.Dot(I.p.head.position - cam.position, cam.forward));
        }

        public void Toggle()
        {
            Third = !Third;
            PlayerPrefs.SetInt("view3p", Third ? 1 : 0);
            UIManager.I?.Notify(Third ? "Câmera: terceira pessoa (X alterna)" : "Câmera: primeira pessoa");
            Apply();
        }

        void Apply()
        {
            bool show = Third && !p.InVehicle;
            if (bodyR != null)
                foreach (var r in bodyR)
                {
                    if (r == null) continue;
                    r.enabled = !p.InVehicle;
                    r.shadowCastingMode = show ? ShadowCastingMode.On : ShadowCastingMode.ShadowsOnly;   // first person: only the shadow
                }
            if (fpR != null) foreach (var r in fpR) if (r != null) r.enabled = !show && !p.InVehicle;
            if (p.viewCam != null) p.viewCam.enabled = !show;
            if (!show && p.cam != null) p.cam.transform.localPosition = Vector3.zero;
        }

        bool lastVeh, lastMounted;

        /// <summary>Third person: Harper turns toward where he walks (moving left, right or back turns the whole body, as in
        /// open-world games) instead of sliding sideways with a forward walk. Aiming or just after a shot he faces the crosshair:
        /// side steps turn the legs up to 45 degrees (the gun hold twists the torso back onto the target) and backing away
        /// plays the walk backwards. First person and the saddle keep the body straight.</summary>
        void FaceMovement(bool armed)
        {
            Vector3 v = p.Velocity; v.y = 0f;
            Vector3 local = transform.InverseTransformDirection(v);
            float sp = local.magnitude;
            bool facing = hold != null && hold.aim || (armed && hold == null && p.IsAiming);
            float want = 0f, sign = 1f;
            if (Third && !p.Mounted && !p.InVehicle && sp > 0.6f)
            {
                float ang = Mathf.Atan2(local.x, local.z) * Mathf.Rad2Deg;
                if (!facing) want = ang;
                else if (Mathf.Abs(ang) > 115f) { sign = -1f; want = Mathf.Clamp(Mathf.DeltaAngle(180f, ang), -35f, 35f); }
                else want = Mathf.Clamp(ang, -45f, 45f);
            }
            else if (Third && bodyYaw != 0f && sp <= 0.6f && !facing)
                want = bodyYaw;   // stopped: stay facing where he was walking (turning in place only when he aims)
            float rate = facing ? 720f : (sp > 3.5f ? 420f : 540f);
            bodyYaw = Mathf.MoveTowardsAngle(bodyYaw, want, rate * Time.deltaTime);
            if (Mathf.Abs(Mathf.DeltaAngle(bodyYaw, want)) > 1f) bodyYaw = Mathf.LerpAngle(bodyYaw, want, 1f - Mathf.Exp(-Time.deltaTime * 10f));
            if (!Third || p.Mounted || p.InVehicle) bodyYaw = 0f;
            body.transform.localRotation = Quaternion.Euler(0f, bodyYaw, 0f);
            anim.locoSign = sign;
        }
        Transform fpHead; Vector3 fpOff;

        /// <summary>First person: the headless body is kept behind and below the eyes, measured from where its neck really is
        /// (the squat, the walk bob and the lean move it), so looking ahead never shows the chest or shoulders in front of the
        /// camera, and looking down still shows the torso, knees and boots.</summary>
        void FitFirstPersonBody()
        {
            if (fpHead == null) fpHead = fpBody.B("head");
            if (fpHead == null || p.head == null) { fpBody.transform.localPosition = new Vector3(0f, 0f, p.IsCrouching ? -0.32f : -0.2f); return; }
            Vector3 neck = transform.InverseTransformPoint(fpHead.position) - fpBody.transform.localPosition;   // neck relative to the body origin
            float eye = p.head.localPosition.y;
            float back = p.IsCrouching ? 0.3f : 0.22f;
            Vector3 want = new Vector3(0f, Mathf.Min(0f, eye + 0.1f - neck.y), -back - neck.z);
            want.y = Mathf.Max(want.y, -0.18f);
            if (fpOff == Vector3.zero) fpOff = want;
            fpOff = Vector3.Lerp(fpOff, want, 1f - Mathf.Exp(-Time.deltaTime * 14f));
            fpBody.transform.localPosition = fpOff;
        }
        void LateUpdate()
        {
            if (p == null) return;
            if (GameInput.ViewPressed && !GameInput.BlockGameplay && !p.InVehicle && !p.IsDead) Toggle();
            if (p.InVehicle != lastVeh) { lastVeh = p.InVehicle; Apply(); }
            if (anim != null)
            {
                // the saddle keeps the old kneel pose; crouching on foot is the squat built on the walk cycle
                var hm = p.Mounted && HorseDirector.I != null ? HorseDirector.I.Motion : null;
                anim.crouched = p.Mounted && hm == null;
                anim.ride = hm; anim.rideT = HorseDirector.MountT; anim.rideHands = hold == null || !hold.enabled; if (hm != null) anim.speedOverride = 0f; else anim.speedOverride = -1f;
                anim.crouchWalk = p.IsCrouching && !p.Mounted;
                anim.crouchDepth = 0.3f;
                var w = p.Weapons != null ? p.Weapons.Current : null;
                bool armed = w != null && !w.Holstered;
                bool held = armed && Third && !p.InVehicle;
                SetHold(held ? KindOf(p.Weapons.CurrentSlot) : NpcGun.None);
                // the gun hold drives arms, torso and head (as for armed NPCs); the generic mocap aim only without it
                anim.aiming = armed && hold == null;
                if (hold != null)
                {
                    // raised to the eye when aiming or shooting, low ready otherwise (and while sprinting)
                    hold.aim = (p.IsAiming || Time.time - lastShot < 1.6f) && !p.IsSprinting;
                    bool rl = w.Reloading;
                    if (rl && !wasReloading) hold.PlayerReload(hold.kind == NpcGun.Pistol ? 1.55f : hold.kind == NpcGun.Rifle ? 3.1f : 2.3f);
                    else if (rl && !hold.Reloading) hold.PlayerReload(hold.kind == NpcGun.Shotgun ? 1.1f : 1.2f);   // shells one at a time
                    wasReloading = rl;
                }
                body.transform.localPosition = new Vector3(0f, p.Mounted && hm == null ? p.MountLift : 0f, p.Mounted && hm == null ? -0.1f : 0f);
                FaceMovement(armed);
                if (hm != null) body.transform.SetPositionAndRotation(hm.Model.position, hm.Model.rotation);
                HoldTorch(HandProp == null && Third && !armed && p.FlashlightOn && !p.InVehicle && !p.IsDead);
                if (fpAnim != null)
                {
                    fpAnim.crouched = anim.crouched; fpAnim.aiming = anim.aiming; fpAnim.crouchWalk = anim.crouchWalk; fpAnim.crouchDepth = 0.4f;
                    fpAnim.ride = hm; fpAnim.rideT = HorseDirector.MountT; fpAnim.rideHands = false; fpAnim.rideBack = 0.16f; fpAnim.speedOverride = anim.speedOverride;
                    if (hm != null) fpBody.transform.SetPositionAndRotation(hm.Model.position, hm.Model.rotation); else { fpBody.transform.localRotation = Quaternion.identity; FitFirstPersonBody(); }
                    if (p.Mounted != lastMounted) { lastMounted = p.Mounted; Apply(); }
                }
            }
            if (!Third || p.InVehicle || p.cam == null) { dist = 0f; camInit = false; return; }
            // over the shoulder, closer when aiming, pulled in by whatever stands behind
            bool aimNow = p.IsAiming;
            Vector3 want = aimNow ? ShoulderAim : p.IsSprinting ? ShoulderSprint : p.IsCrouching ? ShoulderCrouch : Shoulder;
            if (p.Mounted) want = aimNow ? new Vector3(0.7f, 0.15f, -2.1f) : new Vector3(0.28f, 0.42f, p.IsSprinting ? -5.1f : -4.3f);
            // the offset itself eases between states (it used to jump when aiming started or stopped)
            if (!camInit) { camOff = want; camInit = true; }
            camOff = Vector3.Lerp(camOff, want, 1f - Mathf.Exp(-Time.unscaledDeltaTime * (aimNow ? 12f : 6f)));
            var head = p.head;
            Vector3 dir = head.TransformDirection(camOff);
            float len = dir.magnitude;
            float allowed = len;
            if (Physics.SphereCast(head.position, 0.22f, dir / len, out var hit, len, CamMask, QueryTriggerInteraction.Ignore))
                allowed = Mathf.Max(0.15f, hit.distance - 0.05f);
            float k = 1f - Mathf.Exp(-Time.unscaledDeltaTime * (allowed < dist ? 30f : 7f));
            dist = Mathf.Lerp(dist <= 0f ? allowed : dist, allowed, k);
            p.cam.transform.position = head.position + dir / len * dist;
            // too close to the body (tight corners): hide it rather than look through it
            bool near = dist < 0.75f;
            if (bodyR != null) foreach (var r in bodyR) if (r != null) r.shadowCastingMode = near ? ShadowCastingMode.ShadowsOnly : ShadowCastingMode.On;
            if (hold != null && hold.gun != null)
                foreach (var r in hold.gun.GetComponentsInChildren<Renderer>()) r.shadowCastingMode = near ? ShadowCastingMode.ShadowsOnly : ShadowCastingMode.On;
            // the gun in Harper's hands points where the crosshair is (the point the camera ray hits, as the shot does)
            if (aimPoint != null)
            {
                Vector3 aimAt = p.cam.transform.position + p.cam.transform.forward * 60f;
                if (Physics.Raycast(p.cam.transform.position + p.cam.transform.forward * dist, p.cam.transform.forward, out var ah, 200f, CamMask, QueryTriggerInteraction.Ignore)) aimAt = ah.point;
                aimPoint.position = aimAt;
            }
        }
    }
}
