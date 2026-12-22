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
        static readonly Vector3 Shoulder = new Vector3(0.42f, 0.18f, -2.35f), ShoulderAim = new Vector3(0.48f, 0.1f, -1.25f);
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
            if (fpR != null) foreach (var r in fpR) if (r != null) r.enabled = !show && !p.InVehicle && !p.Mounted;
            if (p.viewCam != null) p.viewCam.enabled = !show;
            if (!show && p.cam != null) p.cam.transform.localPosition = Vector3.zero;
        }

        bool lastVeh, lastMounted;
        void LateUpdate()
        {
            if (p == null) return;
            if (GameInput.ViewPressed && !GameInput.BlockGameplay && !p.InVehicle && !p.IsDead) Toggle();
            if (p.InVehicle != lastVeh) { lastVeh = p.InVehicle; Apply(); }
            if (anim != null)
            {
                anim.crouched = p.IsCrouching || p.Mounted;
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
                body.transform.localPosition = new Vector3(0f, p.Mounted ? p.MountLift : 0f, p.Mounted ? -0.1f : 0f);
                if (fpAnim != null)
                {
                    fpAnim.crouched = anim.crouched; fpAnim.aiming = anim.aiming;
                    // a little behind the eyes, so the chest is in front of the camera when looking down, never around it
                    fpBody.transform.localPosition = new Vector3(0f, 0f, p.IsCrouching ? -0.32f : -0.2f);
                    if (p.Mounted != lastMounted) { lastMounted = p.Mounted; Apply(); }
                }
            }
            if (!Third || p.InVehicle || p.cam == null) { dist = 0f; return; }
            // over the shoulder, closer when aiming, pulled in by whatever stands behind
            bool aimNow = p.IsAiming;
            Vector3 want = aimNow ? ShoulderAim : Shoulder;
            var head = p.head;
            Vector3 dir = head.TransformDirection(want);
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
