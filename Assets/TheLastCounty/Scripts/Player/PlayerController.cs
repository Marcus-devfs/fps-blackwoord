using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace TheLastCounty
{
    public struct DamageInfo
    {
        public float amount; public Vector3 point, normal, direction; public bool headshot, melee; public GameObject source;
    }

    public interface IDamageable { void TakeDamage(DamageInfo info); }

    /// <summary>First-person controller: movement, look, crouch, sprint, footsteps, flashlight, interaction, health.</summary>
    [RequireComponent(typeof(CharacterController))]
    public class PlayerController : MonoBehaviour, IDamageable
    {
        public static PlayerController I;

        public CharacterController cc;
        public Camera cam;
        public Camera viewCam;
        public Transform head;       // pitch pivot
        public Transform camRig;     // bob/shake offset
        public Pistol pistol;
        public WeaponHub Weapons;
        /// <summary>0..1 extra camera zoom requested by a scoped weapon while aiming.</summary>
        public float ExtraZoom;
        /// <summary>Set by the vehicle while the player drives.</summary>
        public Vehicle InVehicleRef;
        public bool InVehicle => InVehicleRef != null;
        public Light flashlight;
        public Inventory Inv = new Inventory();

        public float health = 100f, maxHealth = 100f;
        public float stamina = 1f;
        public bool IsDead => health <= 0f;
        public bool InputEnabled = true;
        /// <summary>With InputEnabled off: the mouse still turns the head (fishing).</summary>
        public bool LookOnly;
        /// <summary>Living County 2.0: riding the horse (higher eye, faster, lighter on stamina). 0/1 on foot.</summary>
        public float MountLift; public float MountSpeed = 1f; public bool Mounted;
        /// <summary>Etapa 2: the horse's own motor (stick, sprint, dt) -> horizontal velocity; null = the old scaled walk.</summary>
        public System.Func<Vector2, bool, float, Vector3> MountMotor;
        /// <summary>Jump key on the horse: true when the horse answered it (rearing on the spot) and there is no jump.</summary>
        public System.Func<bool> MountJump;
        /// <summary>Eye offset while getting on or off (player space).</summary>
        public Vector3 MountShift;
        public void AddYaw(float deg) { yaw += deg; }
        public bool IsCrouching { get; private set; }
        /// <summary>Tests and captures: crouch or stand up as the crouch key would.</summary>
        public void SetCrouch(bool on) { if (!Mounted) IsCrouching = on; }
        public bool IsSprinting { get; private set; }
        public bool IsAiming => Weapons != null && Weapons.Current != null && Weapons.Current.Aiming;
        public bool IsIndoors { get; private set; }
        public Interactable Focus { get; private set; }
        public float Speed01 { get; private set; }
        public Vector3 Velocity => velocity;

        public float walkSpeed = 4.2f, runSpeed = 7f, crouchSpeed = 2.1f, jumpHeight = 1.0f, gravity = -20f;
        const float StandHeight = 1.8f, CrouchHeight = 1.15f, EyeStand = 1.65f, EyeCrouch = 1.0f;

        float yaw, pitch, recoilPitch, recoilYaw;
        Vector3 velocity;
        float stepDist, bobT, landDip, eye = EyeStand;
        float baseFov = 72f, fovKick;
        float trauma; float hurtCooldown, healT, healAmount;
        float noiseTimer, indoorTimer;
        bool grounded, wasGrounded;
        Light flashBounce, flashSpill;
        /// <summary>Full power of the torch (a modern police light), reached when the beam runs far; near surfaces get less.</summary>
        public const float FlashlightIntensity = 5200f, FlashSpillIntensity = 520f;
        /// <summary>The point in the world the beam ends at (under the crosshair) and its power 0..1 with flicker.</summary>
        public Vector3 FlashAim { get; private set; }
        public float FlashPower { get; private set; }
        Quaternion flashRot;
        public Vector3 SpawnPoint; public float SpawnYaw;

        public static PlayerController Create(Vector3 pos, float yawDeg)
        {
            var go = new GameObject("Player");
            go.layer = Layers.Player;
            go.transform.position = pos;
            var cc = go.AddComponent<CharacterController>();
            cc.height = StandHeight; cc.radius = 0.35f; cc.center = new Vector3(0, StandHeight * 0.5f, 0);
            cc.stepOffset = 0.42f; cc.slopeLimit = 50f; cc.skinWidth = 0.04f; cc.minMoveDistance = 0f;
            var p = go.AddComponent<PlayerController>();
            p.cc = cc;
            p.yaw = yawDeg;
            p.SpawnPoint = pos; p.SpawnYaw = yawDeg;

            p.head = go.transform.NewChild("Head", new Vector3(0, EyeStand, 0));
            p.camRig = p.head.NewChild("CamRig");
            var camGo = new GameObject("MainCamera");
            camGo.tag = "MainCamera";
            camGo.transform.SetParent(p.camRig, false);
            var cam = camGo.AddComponent<Camera>();
            cam.nearClipPlane = 0.05f; cam.farClipPlane = 1200f; cam.fieldOfView = p.baseFov;
            cam.cullingMask = ~(1 << Layers.Viewmodel);
            cam.allowHDR = true;
            camGo.AddComponent<AudioListener>();
            p.cam = cam;
            try
            {
                var data = cam.GetUniversalAdditionalCameraData();
                data.renderPostProcessing = true;
                data.antialiasing = AntialiasingMode.SubpixelMorphologicalAntiAliasing;
                data.antialiasingQuality = AntialiasingQuality.High;
                data.renderShadows = true;
            }
            catch (System.Exception e) { Debug.LogWarning("URP camera data unavailable: " + e.Message); }

            // viewmodel overlay camera (keeps the weapon from clipping into walls)
            var vgo = new GameObject("ViewmodelCamera");
            vgo.transform.SetParent(camGo.transform, false);
            var vcam = vgo.AddComponent<Camera>();
            vcam.nearClipPlane = 0.01f; vcam.farClipPlane = 5f; vcam.fieldOfView = 55f;
            vcam.cullingMask = 1 << Layers.Viewmodel;
            vcam.clearFlags = CameraClearFlags.Depth;
            bool stacked = false;
            try
            {
                var vdata = vcam.GetUniversalAdditionalCameraData();
                vdata.renderType = CameraRenderType.Overlay;
                vdata.renderShadows = false;
                cam.GetUniversalAdditionalCameraData().cameraStack.Add(vcam);
                stacked = true;
            }
            catch (System.Exception e) { Debug.LogWarning("Camera stacking unavailable: " + e.Message); }
            if (!stacked) { vcam.depth = cam.depth + 1; }
            p.viewCam = vcam;

            // flashlight
            var fgo = new GameObject("Flashlight");
            fgo.transform.SetParent(go.transform, false);
            var fl = fgo.AddComponent<Light>();
            // two lamps in one head, as a real torch: the reflector's tight throw to the crosshair, and the wide spill that lights
            // the ground, the trees and the walls all around it (a cookie ate the spill: only the far hot spot was left)
            fl.type = LightType.Spot; fl.range = 140f; fl.spotAngle = 38f; fl.innerSpotAngle = 5f;
            fl.intensity = 0f; fl.color = new Color(1f, 0.93f, 0.8f);
            fl.shadows = LightShadows.Soft; fl.shadowStrength = 0.85f;
            fl.shadowNearPlane = 0.3f;
            fl.enabled = false;
            p.flashlight = fl;
            var sgo = new GameObject("FlashSpill");
            sgo.transform.SetParent(fgo.transform, false);
            var sl = sgo.AddComponent<Light>();
            sl.type = LightType.Spot; sl.range = 70f; sl.spotAngle = 112f; sl.innerSpotAngle = 20f;
            sl.intensity = 0f; sl.color = new Color(1f, 0.92f, 0.79f);
            sl.shadows = LightShadows.Hard; sl.shadowStrength = 0.8f; sl.shadowNearPlane = 0.3f; sl.enabled = false;
            p.flashSpill = sl;
            // bounce: light reflected back from whatever the beam hits (keeps walls/hands from looking pasted on)
            var bgo = new GameObject("FlashBounce");
            bgo.transform.SetParent(go.transform, false);
            var bl = bgo.AddComponent<Light>();
            bl.type = LightType.Point; bl.range = 7f; bl.intensity = 0f; bl.color = new Color(1f, 0.9f, 0.78f);
            bl.shadows = LightShadows.None; bl.enabled = false;
            p.flashBounce = bl;

            // weapon
            var holder = camGo.transform.NewChild("WeaponHolder");
            p.Weapons = WeaponHub.Create(p, holder);
            FlashBeam.Attach(p);
            PlayerView.Attach(p);   // Harper's whole body (shadow in first person, visible in third)
            return p;
        }

        void Awake() { I = this; }

        /// <summary>Tests and captures: tilt the view (degrees, + looks down).</summary>
        public void SetPitch(float deg) { pitch = Mathf.Clamp(deg, -85f, 85f); }

        public void Teleport(Vector3 pos, float yawDeg)
        {
            if (InVehicleRef != null) InVehicleRef.Exit(false);
            cc.enabled = false;
            transform.position = pos;
            cc.enabled = true;
            yaw = yawDeg; pitch = 0f; velocity = Vector3.zero;
        }

        public void AddRecoil(float p, float y) { recoilPitch += p; recoilYaw += y; }
        public void Shake(float amount) { trauma = Mathf.Clamp01(trauma + amount); }

        void Update()
        {
            if (GameManager.I != null && GameManager.I.State != GameState.Playing) { UpdateFlashlight(); return; }
            if (InVehicle) { Focus = null; velocity = Vector3.zero; return; }   // the Vehicle drives the camera and the input
            float dt = Time.deltaTime;
            bool canAct = InputEnabled && !IsDead && !GameInput.BlockGameplay;

            // ---------------- look
            if (canAct || (LookOnly && !IsDead && !GameInput.BlockGameplay))
            {
                Vector2 look = GameInput.LookDelta * (IsAiming ? 0.6f : 1f);
                yaw += look.x;
                pitch = Mathf.Clamp(pitch - look.y, -85f, 85f);
            }
            float rp = recoilPitch * Mathf.Min(1f, dt * 12f);
            float ry = recoilYaw * Mathf.Min(1f, dt * 12f);
            pitch = Mathf.Clamp(pitch - rp, -85f, 85f); yaw += ry;
            recoilPitch -= rp; recoilYaw -= ry;
            transform.rotation = Quaternion.Euler(0, yaw, 0);
            head.localRotation = Quaternion.Euler(pitch, 0, 0);

            // ---------------- crouch
            if (canAct && GameInput.CrouchPressed && !Mounted) IsCrouching = !IsCrouching;
            if (canAct && GameInput.JumpPressed && IsCrouching) IsCrouching = false;
            if (!IsCrouching && cc.height < StandHeight - 0.01f)
            {
                // check headroom
                if (Physics.SphereCast(transform.position + Vector3.up * (cc.height - 0.3f), 0.3f, Vector3.up, out _, StandHeight - cc.height + 0.1f, Layers.ShootMask, QueryTriggerInteraction.Ignore))
                    IsCrouching = true;
            }
            float targetH = IsCrouching ? CrouchHeight : StandHeight;
            cc.height = Mathf.MoveTowards(cc.height, targetH, dt * 4f);
            cc.center = new Vector3(0, cc.height * 0.5f, 0);
            eye = Mathf.MoveTowards(eye, IsCrouching ? EyeCrouch : EyeStand, dt * 3.5f);

            // ---------------- move
            Vector2 mv = canAct ? GameInput.Move : Vector2.zero;
            bool wantSprint = canAct && GameInput.SprintHeld && mv.y > 0.1f && !IsCrouching && !IsAiming && (Weapons == null || Weapons.Current == null || !Weapons.Current.Reloading);
            IsSprinting = wantSprint && stamina > 0.05f;
            stamina = Mathf.Clamp01(stamina + (IsSprinting ? -dt / (Mounted ? 28f : 7f) : dt / 5f * Needs.StaminaRegenFactor));   // hunger only slows the recovery (factor 1 when fed or off)
            float speed = IsCrouching ? crouchSpeed : (IsSprinting ? runSpeed : walkSpeed);
            if (IsAiming) speed *= 0.6f;
            speed *= MountSpeed;
            Vector3 wish = (transform.right * mv.x + transform.forward * mv.y) * speed;
            grounded = cc.isGrounded;
            float accel = grounded ? 12f : 2.5f;
            velocity.x = Mathf.Lerp(velocity.x, wish.x, dt * accel);
            velocity.z = Mathf.Lerp(velocity.z, wish.z, dt * accel);
            if (Mounted && MountMotor != null) { Vector3 mvv = MountMotor(mv, IsSprinting, dt); velocity.x = mvv.x; velocity.z = mvv.z; }
            if (grounded && velocity.y < 0f) velocity.y = Mounted ? -5f : -3f;   // hold the ground downhill at a gallop
            if (canAct && grounded && GameInput.JumpPressed && !IsCrouching && !(Mounted && MountJump != null && MountJump())) velocity.y = Mathf.Sqrt(jumpHeight * -2f * gravity);
            velocity.y += gravity * dt;
            cc.Move(velocity * dt);
            if (!wasGrounded && cc.isGrounded) { landDip = Mathf.Min(0.12f, -velocity.y * 0.01f); Footstep(0.9f); }
            wasGrounded = cc.isGrounded;
            if (!WorldMap.InsideBounds(transform.position))
            {
                Vector3 p = WorldMap.ClampInside(transform.position);
                cc.enabled = false; transform.position = p; cc.enabled = true;
            }
            if (transform.position.y < -50f) Teleport(SpawnPoint, SpawnYaw);

            // ---------------- footsteps / bob
            Vector3 hv = new Vector3(velocity.x, 0, velocity.z);
            float hs = hv.magnitude;
            Speed01 = hs / runSpeed;
            if (cc.isGrounded && hs > 0.5f)
            {
                stepDist += hs * dt;
                float stride = IsSprinting ? 2.3f : (IsCrouching ? 1.25f : 1.75f);
                if (stepDist > stride) { stepDist = 0f; if (!Mounted) Footstep(IsCrouching ? 0.35f : (IsSprinting ? 1f : 0.7f)); }
                bobT += dt * hs * (IsSprinting ? 1.45f : 1.8f);
            }
            float bobAmt = cc.isGrounded ? Mathf.Clamp01(hs / walkSpeed) * (IsSprinting ? 0.055f : 0.03f) * (IsAiming ? 0.3f : 1f) : 0f;
            if (Mounted) bobAmt = 0f;                // the saddle moves the eyes (HorseDirector)
            if (PlayerView.Third) bobAmt *= 0.12f;   // the third-person camera follows the body; the head bob and roll are first-person only
            landDip = Mathf.MoveTowards(landDip, 0f, dt * 0.5f);
            Vector3 bob = new Vector3(Mathf.Cos(bobT) * bobAmt * 0.5f, Mathf.Abs(Mathf.Sin(bobT)) * bobAmt - landDip, 0f);

            // ---------------- noise for AI
            noiseTimer -= dt;
            if (noiseTimer <= 0f && hs > 0.5f)
            {
                noiseTimer = 0.5f;
                GameEvents.MakeNoise(transform.position, IsCrouching ? 2f : (IsSprinting ? 16f : 7f));
            }

            // ---------------- camera rig
            head.localPosition = new Vector3(0, eye + MountLift, 0) + (Mounted ? MountShift : Vector3.zero);
            trauma = Mathf.Max(0f, trauma - dt * 1.4f);
            float sh = trauma * trauma;
            Vector3 shake = new Vector3(Noise.Perlin(Time.time * 25f, 1f) - 0.5f, Noise.Perlin(Time.time * 25f, 2f) - 0.5f, Noise.Perlin(Time.time * 25f, 3f) - 0.5f) * sh * 6f;
            camRig.localPosition = bob;
            camRig.localRotation = Quaternion.Euler(shake.x + bob.y * 20f, shake.y, shake.z + Mathf.Cos(bobT) * bobAmt * 15f);
            // third person: the camera already moves in over the shoulder when aiming, so the zoom is a light one
            bool tp = PlayerView.Third && !InVehicle;
            float targetFov = (baseFov + (IsSprinting ? (tp ? 4f : 6f) : 0f) - (IsAiming ? (tp ? 9f : 20f) : 0f)) * (1f - ExtraZoom * (tp ? 0.45f : 1f));
            cam.fieldOfView = Mathf.Lerp(cam.fieldOfView, targetFov, dt * 10f);

            // ---------------- actions
            if (canAct)
            {
                if (GameInput.FlashlightPressed) ToggleFlashlight();
                if (GameInput.MedkitPressed) UseMedkit();
                UpdateInteraction();
            }
            else Focus = null;
            UpdateFlashlight();

            // healing over time
            if (healAmount > 0f)
            {
                float h = Mathf.Min(healAmount, dt * 40f);
                healAmount -= h; health = Mathf.Min(maxHealth, health + h);
            }
            hurtCooldown -= dt;

            indoorTimer -= dt;
            if (indoorTimer <= 0f)
            {
                indoorTimer = 0.4f;
                IsIndoors = Physics.Raycast(transform.position + Vector3.up * 1.5f, Vector3.up, 8f, Layers.ShootMask, QueryTriggerInteraction.Ignore);
            }
        }

        void Footstep(float vol)
        {
            Surface s = Surface.Grass;
            if (Physics.Raycast(transform.position + Vector3.up * 0.3f, Vector3.down, out var hit, 1.2f, Layers.ShootMask, QueryTriggerInteraction.Ignore))
            {
                if (hit.collider is TerrainCollider) s = TerrainBuilder.SurfaceAt(hit.point, out _);
                else s = SurfaceTag.Of(hit.collider);
            }
            if (SoundBank.I == null) return;
            if (SoundBank.I.Steps.TryGetValue(s, out var arr))
                AudioManager.At(AudioManager.Pick(arr), transform.position + Vector3.up * 0.1f, vol * (IsSprinting ? 0.85f : 0.62f), 0.07f, 1.5f, 16f);
        }

        static readonly Collider[] around = new Collider[32];
        /// <summary>A ray does not hit the box it starts in: a large spot (a stack of cargo) is still found by whoever stands inside it, facing it.</summary>
        static Interactable StandingIn(Ray ray)
        {
            int n = Physics.OverlapSphereNonAlloc(ray.origin, 0.05f, around, Layers.ShootMask, QueryTriggerInteraction.Collide);
            for (int i = 0; i < n; i++)
            {
                var c = around[i]; if (!c.isTrigger) continue;
                var it = c.GetComponentInParent<ExamineSpot>(); if (it == null || !it.CanInteract) continue;
                if (Vector3.Dot((c.bounds.center - ray.origin).Flat(), ray.direction.Flat()) > 0f) return it;
            }
            return null;
        }

        static readonly RaycastHit[] reach = new RaycastHit[48];
        void UpdateInteraction()
        {
            Focus = null;
            // third person: the reach is measured from Harper's eyes, not from the camera behind the shoulder
            var ray = new Ray(cam.transform.position + cam.transform.forward * PlayerView.EyeOffset(cam.transform), cam.transform.forward);
            var hits = reach; int n = Physics.RaycastNonAlloc(ray, hits, 2.7f, Layers.ShootMask, QueryTriggerInteraction.Collide);
            float best = float.MaxValue;
            float wallDist = float.MaxValue;
            for (int i = 0; i < n; i++)
                if (hits[i] is var h && !h.collider.isTrigger && h.collider.GetComponentInParent<Interactable>() == null) wallDist = Mathf.Min(wallDist, h.distance);
            for (int i = 0; i < n; i++)
            {
                var h = hits[i]; var it = h.collider.GetComponentInParent<Interactable>();
                if (it == null || !it.CanInteract) continue;
                if (h.distance > wallDist + 0.05f) continue;
                if (h.distance < best) { best = h.distance; Focus = it; }
            }
            if (Focus == null) Focus = StandingIn(ray);
            if (Focus != null && GameInput.InteractPressed) Focus.Interact(this);
        }

        public void ToggleFlashlight()
        {
            flashlight.enabled = !flashlight.enabled;
            FlashPower = 0f; flashlight.intensity = 0f;
            AudioManager.UI(SoundBank.I?.FlashClick, 0.5f);
        }

        public bool FlashlightOn => flashlight != null && flashlight.enabled;

        void UpdateFlashlight()
        {
            if (flashlight == null || cam == null) return;
            var t = flashlight.transform;
            flashRot = Quaternion.Slerp(flashRot, cam.transform.rotation, Time.deltaTime * 14f);
            t.rotation = flashRot;
            // The lamp sits ahead of the hands and the gun, at the muzzle, as a light held along the weapon: just under
            // the eyes it burnt the first-person arm and gun white (they are 0.3-0.5 m in front of it) and threw Harper's
            // own body shadow ahead. Against a wall it stays on the near side.
            // (in third person the camera is behind Harper: the lamp stays at his eyes, not at the camera)
            Vector3 eyeAt = PlayerView.Third && head != null ? head.position : cam.transform.position;
            Vector3 origin = eyeAt + cam.transform.right * 0.12f - cam.transform.up * 0.1f;
            if (!flashlight.enabled) { t.position = origin + t.forward * 0.7f; FlashPower = 0f; if (flashSpill != null) flashSpill.enabled = false; if (flashBounce != null) flashBounce.enabled = false; return; }
            // the beam ends exactly under the crosshair: aim from the lamp at the point the view rests on
            Vector3 vf = flashRot * Vector3.forward, from = cam.transform.position + vf * PlayerView.EyeOffset(cam.transform);
            float hitD = 60f; if (Physics.Raycast(from, vf, out var near, 60f, Layers.ShootMask, QueryTriggerInteraction.Ignore)) hitD = near.distance;
            FlashAim = from + vf * hitD;
            Vector3 dir = hitD > 0.8f ? (FlashAim - origin).normalized : vf; t.rotation = Quaternion.LookRotation(dir, cam.transform.up);
            float ahead = Mathf.Clamp(hitD - 0.15f, 0.05f, 0.7f);
            if (Physics.Raycast(origin, dir, out var nose, 0.85f, Layers.ShootMask, QueryTriggerInteraction.Ignore)) ahead = Mathf.Clamp(nose.distance - 0.15f, 0.05f, 0.7f);
            t.position = origin + dir * ahead;
            // The eye adapts, the lamp does not: at full power a wall at two metres would be a white disc. Each ray asks for the
            // power that lights its surface well, given distance and slant (a road seen at a low angle needs far more than a wall).
            float throwP = FlashNeed(from, flashRot * Vector3.forward, 1.35f, FlashlightIntensity) * 0.5f, spillP = 0f, least = FlashSpillIntensity;
            for (int i = 0; i < 2; i++) throwP += 0.25f * FlashNeed(from, flashRot * Quaternion.Euler(0f, i == 0 ? -4f : 4f, 0f) * Vector3.forward, 1.35f, FlashlightIntensity);
            for (int i = 0; i < 4; i++)
            {
                float need = FlashNeed(from, flashRot * Quaternion.Euler(i < 2 ? (i == 0 ? -6f : 12f) : 3f, i < 2 ? 0f : (i == 2 ? -17f : 17f), 0f) * Vector3.forward, 0.6f, FlashSpillIntensity);
                spillP += need * 0.25f; least = Mathf.Min(least, need);
            }
            spillP = Mathf.Lerp(spillP, least, 0.55f);
            float follow = 1f - Mathf.Exp(-Time.deltaTime * 7f);
            flashPowerI = Mathf.Lerp(flashPowerI, throwP, follow); flashSpillI = Mathf.Lerp(flashSpillI, spillP, follow);
            FlashPower = Mathf.Lerp(FlashPower, 1f, 1f - Mathf.Exp(-Time.deltaTime * 22f));
            flashlight.intensity = flashPowerI * FlashPower;
            if (flashSpill != null) { flashSpill.enabled = true; flashSpill.intensity = flashSpillI * FlashPower; }
            if (flashBounce != null)
            {
                // light thrown back by whatever the beam hits; in the open, by the ground and grass a few steps ahead
                flashBounce.enabled = FlashPower > 0.05f;
                float d = Mathf.Min(hitD, 14f), k = Mathf.Clamp01(1f - d / 14f);
                Vector3 target = cam.transform.position + (PlayerView.Third ? vf * PlayerView.EyeOffset(cam.transform) : Vector3.zero) + vf * Mathf.Clamp(d - 0.6f, 0.3f, 4.5f);
                flashBounce.transform.position = Vector3.Lerp(flashBounce.transform.position, target, Time.deltaTime * 12f);
                flashBounce.intensity = FlashPower * (0.9f + 1.3f * k * k);
                flashBounce.range = Mathf.Lerp(12f, 6f, k);
            }
        }
        float flashPowerI = 60f, flashSpillI = 40f;

        /// <summary>Lamp power that gives <paramref name="light"/> on whatever the ray meets (inverse square, slanted surfaces need more).</summary>
        static float FlashNeed(Vector3 from, Vector3 dir, float light, float max)
        {
            if (!Physics.Raycast(from, dir, out var h, 60f, Layers.ShootMask, QueryTriggerInteraction.Ignore)) return max;
            float d = Mathf.Max(0.5f, h.distance - 0.5f), cos = Mathf.Max(0.14f, -Vector3.Dot(h.normal, dir));
            return Mathf.Min(max, light * d * d / cos + 1.5f);
        }

        void UseMedkit()
        {
            if (Inv.Medkits <= 0) { UIManager.I?.Notify("Sem kits médicos"); return; }
            if (health >= maxHealth - 1f) { UIManager.I?.Notify("Vida já está cheia"); return; }
            Inv.Medkits--;
            healAmount += 55f;
            AudioManager.UI(SoundBank.I?.Medkit, 0.8f);
            UIManager.I?.Notify("Kit médico usado");
        }

        /// <summary>A kit used from the menu, where time stands still: it works at once.</summary>
        public void HealFromMenu()
        {
            float before = healAmount; UseMedkit(); float got = healAmount - before; if (got <= 0f) return;
            healAmount = before; health = Mathf.Min(maxHealth, health + got);
        }

        public void TakeDamage(DamageInfo info)
        {
            if (IsDead || (GameManager.I != null && GameManager.I.State != GameState.Playing)) return;
            float amt = info.amount * (GameManager.I != null ? GameManager.I.DamageTakenMultiplier : 1f);
            health -= amt;
            Shake(Mathf.Clamp(amt / 40f, 0.2f, 0.7f));
            AddRecoil(Random.Range(1f, 3f), Random.Range(-2f, 2f));
            UIManager.I?.DamageFlash(amt / 40f, info.point);
            if (hurtCooldown <= 0f) { AudioManager.UI(SoundBank.I?.PlayerHurt, 0.8f, Random.Range(0.9f, 1.1f)); hurtCooldown = 0.5f; }
            GameEvents.Add("damage_taken", Mathf.RoundToInt(amt));
            if (health <= 0f)
            {
                health = 0f;
                AudioManager.UI(SoundBank.I?.PlayerDeath, 1f);
                GameManager.I?.OnPlayerDied();
            }
        }

        public void Revive()
        {
            health = maxHealth; healAmount = 0f; trauma = 0f; stamina = 1f;
            if (Inv.AmmoReserve + (pistol != null ? pistol.Mag : 0) < 16) Inv.AmmoReserve = 16;
            if (Inv.Medkits < 1) Inv.Medkits = 1;
            IsCrouching = false;
            Teleport(SpawnPoint, SpawnYaw);
        }

        public float Yaw => yaw;
    }
}
