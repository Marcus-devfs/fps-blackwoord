using UnityEngine;

namespace TheLastCounty
{
    /// <summary>
    /// Harper's drivable pickup: rigidbody + four WheelColliders (rear-wheel drive), anti-roll bars, speed-dependent
    /// steering, brakes and handbrake, headlights, engine/tyre/impact audio, third- and first-person driving
    /// cameras with collision, flip recovery and a parked state (brakes on, physics asleep when far away).
    /// Keys while driving: W/S throttle-brake/reverse · A/D steer · Space handbrake · F headlights · V camera · E get out.
    /// </summary>
    public class Vehicle : MonoBehaviour
    {
        public static Vehicle PlayerTruck;
        /// <summary>Automated tests only: overrides the driver's W/S/A/D input.</summary>
        public static Vector2? DebugDrive;

        // ---- tuning
        const float Mass = 1750f, MotorTorque = 1150f, BrakeTorque = 3800f, HandbrakeTorque = 6000f, ReverseMax = 7f, TopSpeed = 33f;
        const float WheelRadius = 0.38f, Track = 0.8f, AxleFront = 1.55f, AxleRear = -1.6f, AntiRoll = 9000f;

        Rigidbody rb;
        WheelCollider[] wc = new WheelCollider[4];      // FL FR RL RR
        Transform[] wheelVis = new Transform[4];
        Light[] heads = new Light[2];
        Renderer[] headGlow = new Renderer[2], tailGlow = new Renderer[2];
        Material headOn, headOff, tailOn, tailIdle;
        AudioSource engIdle, engLoad, tyres;
        PlayerController driver;
        Vector3 camLocalPos; Quaternion camLocalRot;
        float enterT, exitT = -10f, steer, throttleSm, rpm01, flipT, camYaw, camPitch, camIdleT, crashCd, startT;
        bool firstPerson, lightsOn, playerWantsLights;
        Vector3 camPos; bool camInit;
        bool flashWasOn;

        public bool Driving => driver != null;
        public bool JustExited => Time.time - exitT < 0.6f;
        public float SpeedKmh => rb != null ? rb.linearVelocity.magnitude * 3.6f : 0f;
        public float ForwardSpeed => rb != null ? Vector3.Dot(rb.linearVelocity, transform.forward) : 0f;

        // ------------------------------------------------------------------ construction

        public static Vehicle Create(Transform parent, Vector3 pos, float yaw)
        {
            var go = new GameObject("PlayerTruck");
            go.transform.SetParent(parent, true);
            go.transform.SetPositionAndRotation(pos + Vector3.up * 0.15f, Quaternion.Euler(0, yaw, 0));
            var v = go.AddComponent<Vehicle>();
            v.Build();
            PlayerTruck = v;
            return v;
        }

        void Build()
        {
            var paint = Mats.Named("truck_paint") ?? Mats.Register("truck_paint", Mats.Lit(Color.white, ProceduralTextures.Paint(new Color(0.42f, 0.16f, 0.11f), 61, out var pn), 1.2f, 0.5f, 0.25f, pn));
            var cream = Mats.Named("truck_cream") ?? Mats.Register("truck_cream", Mats.Lit(Color.white, ProceduralTextures.Paint(new Color(0.85f, 0.81f, 0.7f), 62, out var cn), 1.2f, 0.5f, 0.2f, cn));
            var chrome = WM.Chrome; var dark = WM.Black; var glass = WM.Glass;
            var seat = Mats.Named("truck_seat") ?? Mats.Register("truck_seat", Mats.Lit(new Color(0.35f, 0.26f, 0.18f), ProceduralTextures.Fabric(new Color(0.4f, 0.3f, 0.2f), new Color(0.3f, 0.22f, 0.15f), 63), 4f, 0.2f));
            headOff = Mats.Lit(new Color(0.85f, 0.85f, 0.8f), null, 1f, 0.9f, 0.3f);
            headOn = Mats.Emissive(new Color(1f, 0.97f, 0.88f), new Color(3f, 2.8f, 2.2f));
            tailIdle = Mats.Emissive(new Color(0.5f, 0.05f, 0.04f), new Color(0.25f, 0.01f, 0.01f));
            tailOn = Mats.Emissive(new Color(0.9f, 0.08f, 0.05f), new Color(2.5f, 0.1f, 0.05f));

            var mb = new MeshBuilder();
            void Bx(Material m, float x, float y, float z, float sx, float sy, float sz, float xr = 0f, float yr = 0f, float zr = 0f)
                => mb.Box(m, new Vector3(x, y, z), new Vector3(sx, sy, sz), Quaternion.Euler(xr, yr, zr));
            var cz = Quaternion.Euler(90, 0, 0);
            // chassis and running gear
            Bx(dark, 0, 0.42f, 0, 1.1f, 0.16f, 4.7f);
            Bx(dark, 0, 0.4f, AxleRear, 1.5f, 0.12f, 0.14f);
            Bx(dark, 0, 0.4f, AxleFront, 1.5f, 0.12f, 0.14f);
            // front end: fenders, hood, grille, round headlights, bumper
            Bx(paint, 0, 0.86f, 1.78f, 1.96f, 0.5f, 1.6f);
            Bx(paint, 0, 1.13f, 1.76f, 1.78f, 0.06f, 1.56f, 2.5f);
            Bx(paint, 0.92f, 1.03f, 1.78f, 0.14f, 0.12f, 1.58f);
            Bx(paint, -0.92f, 1.03f, 1.78f, 0.14f, 0.12f, 1.58f);
            Bx(chrome, 0, 0.88f, 2.585f, 1.74f, 0.44f, 0.05f);
            Bx(dark, 0, 0.88f, 2.605f, 1.1f, 0.3f, 0.02f);
            for (int i = 0; i < 5; i++) Bx(chrome, 0, 0.76f + i * 0.06f, 2.615f, 1.08f, 0.012f, 0.01f);
            Bx(chrome, 0, 0.55f, 2.68f, 2.02f, 0.17f, 0.12f);
            Bx(dark, 0, 0.49f, 2.62f, 1.8f, 0.06f, 0.06f);
            // cab: lower body, roof, pillars, windows, doors
            Bx(paint, 0, 0.87f, 0.2f, 1.96f, 0.5f, 1.52f);
            Bx(cream, 0, 1.84f, 0.16f, 1.82f, 0.06f, 1.22f);
            foreach (float sx in new[] { -1f, 1f })
            {
                Bx(paint, 0.885f * sx, 1.47f, 0.86f, 0.06f, 0.68f, 0.07f, -18f);          // A pillar
                Bx(paint, 0.885f * sx, 1.47f, -0.47f, 0.06f, 0.7f, 0.08f);                // B pillar
                Bx(paint, 0.94f * sx, 1.14f, 0.2f, 0.08f, 0.08f, 1.5f);                   // window sill
                Bx(dark, 0.982f * sx, 0.85f, 0.95f, 0.004f, 0.5f, 0.012f);                // door seams
                Bx(dark, 0.982f * sx, 0.85f, -0.46f, 0.004f, 0.5f, 0.012f);
                Bx(chrome, 0.99f * sx, 1.03f, -0.3f, 0.02f, 0.03f, 0.14f);                // door handle
                Bx(dark, 1.04f * sx, 1.42f, 0.9f, 0.18f, 0.03f, 0.03f);                   // mirror arm
                Bx(chrome, 1.13f * sx, 1.46f, 0.9f, 0.04f, 0.16f, 0.12f);                 // mirror
                mb.Box(glass, new Vector3(0.89f * sx, 1.49f, 0.2f), new Vector3(0.015f, 0.6f, 1.25f), Quaternion.identity);
            }
            mb.Box(glass, new Vector3(0, 1.48f, 0.83f), new Vector3(1.7f, 0.66f, 0.02f), Quaternion.Euler(-18f, 0, 0));      // windshield
            Bx(paint, 0, 1.48f, -0.53f, 1.82f, 0.7f, 0.05f);                                                             // back wall
            mb.Box(glass, new Vector3(0, 1.52f, -0.505f), new Vector3(1.2f, 0.36f, 0.02f), Quaternion.identity);
            // bed: floor, sides over the rear wheels, tailgate, tail lights, bumper
            Bx(dark, 0, 0.74f, -1.62f, 1.76f, 0.05f, 2.1f);
            foreach (float sx in new[] { -1f, 1f })
            {
                Bx(paint, 0.94f * sx, 0.95f, -1.62f, 0.08f, 0.62f, 2.12f);
                Bx(cream, 0.94f * sx, 1.27f, -1.62f, 0.12f, 0.04f, 2.12f);
            }
            Bx(paint, 0, 0.95f, -2.66f, 1.96f, 0.62f, 0.07f);
            Bx(cream, 0, 1.27f, -2.66f, 1.96f, 0.04f, 0.1f);
            Bx(chrome, 0, 0.55f, -2.76f, 1.98f, 0.15f, 0.12f);
            Bx(dark, 0, 0.58f, -0.55f, 1.9f, 0.08f, 0.06f);
            mb.Cylinder(dark, new Vector3(0.55f, 0.36f, -2.5f), 0.4f, 0.03f, 0.03f, 8, true, cz);                          // exhaust
            // interior: bench seat, dashboard, steering wheel
            Bx(seat, 0, 0.98f, -0.15f, 1.66f, 0.16f, 0.55f);
            Bx(seat, 0, 1.3f, -0.42f, 1.66f, 0.55f, 0.12f, -8f);
            Bx(dark, 0, 1.17f, 0.72f, 1.78f, 0.24f, 0.32f);
            Bx(cream, 0, 1.3f, 0.66f, 1.78f, 0.04f, 0.22f);
            Bx(dark, -0.38f, 1.26f, 0.57f, 0.34f, 0.12f, 0.02f);                                                         // gauges
            mb.Cylinder(dark, new Vector3(-0.38f, 1.24f, 0.62f), 0.2f, 0.025f, 0.03f, 8, true, Quaternion.Euler(-58f, 0, 0)); // column
            mb.Cylinder(dark, new Vector3(-0.38f, 1.3f, 0.43f), 0.025f, 0.19f, 0.19f, 18, true, Quaternion.Euler(-58f + 90f, 0, 0) * Quaternion.Euler(90, 0, 0));

            var body = new GameObject("Body");
            body.transform.SetParent(transform, false);
            body.AddComponent<MeshFilter>().sharedMesh = mb.Build("truck");
            body.AddComponent<MeshRenderer>().sharedMaterials = mb.Materials.ToArray();

            // lights (separate renderers so they can switch material)
            for (int i = 0; i < 2; i++)
            {
                float sx = i == 0 ? -1f : 1f;
                var h = Prim.Part(transform, PrimitiveType.Cylinder, new Vector3(0.68f * sx, 0.9f, 2.6f), new Vector3(0.17f, 0.02f, 0.17f), headOff, null, "headlamp", false);
                h.transform.localRotation = Quaternion.Euler(90, 0, 0);
                headGlow[i] = h.GetComponent<Renderer>();
                var tl = Prim.Part(transform, PrimitiveType.Cube, new Vector3(0.87f * sx, 1.05f, -2.7f), new Vector3(0.14f, 0.22f, 0.03f), tailIdle, null, "taillamp", false);
                tailGlow[i] = tl.GetComponent<Renderer>();
                var lgo = new GameObject("Headlight");
                lgo.transform.SetParent(transform, false);
                lgo.transform.localPosition = new Vector3(0.68f * sx, 0.9f, 2.7f);
                lgo.transform.localRotation = Quaternion.Euler(4.5f, 0, 0);
                var l = lgo.AddComponent<Light>();
                l.type = LightType.Spot; l.range = 80f; l.spotAngle = 68f; l.innerSpotAngle = 30f; l.intensity = 140f;
                l.color = new Color(1f, 0.95f, 0.82f); l.shadows = i == 0 ? LightShadows.Soft : LightShadows.None; l.enabled = false;
                heads[i] = l;
            }

            // physics
            rb = gameObject.AddComponent<Rigidbody>();
            rb.mass = Mass; rb.linearDamping = 0.04f; rb.angularDamping = 0.6f;
            rb.interpolation = RigidbodyInterpolation.Interpolate;
            rb.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
            Box(new Vector3(0, 0.88f, 0f), new Vector3(1.94f, 0.55f, 5.3f));
            Box(new Vector3(0, 1.48f, 0.18f), new Vector3(1.8f, 0.72f, 1.42f));
            Box(new Vector3(0, 1.2f, -1.62f), new Vector3(1.94f, 0.12f, 2.1f));
            rb.centerOfMass = new Vector3(0, 0.5f, 0.15f);

            for (int i = 0; i < 4; i++)
            {
                bool front = i < 2; float sx = i % 2 == 0 ? -1f : 1f;
                var wgo = new GameObject(front ? "WheelF" : "WheelR");
                wgo.transform.SetParent(transform, false);
                wgo.transform.localPosition = new Vector3(Track * sx, WheelRadius + 0.12f, front ? AxleFront : AxleRear);
                var w = wgo.AddComponent<WheelCollider>();
                w.radius = WheelRadius; w.mass = 30f; w.suspensionDistance = 0.24f; w.forceAppPointDistance = 0.15f; w.wheelDampingRate = 0.6f;
                w.suspensionSpring = new JointSpring { spring = 42000f, damper = 4300f, targetPosition = 0.5f };
                w.forwardFriction = new WheelFrictionCurve { extremumSlip = 0.4f, extremumValue = 1f, asymptoteSlip = 0.8f, asymptoteValue = 0.6f, stiffness = 1.6f };
                w.sidewaysFriction = new WheelFrictionCurve { extremumSlip = 0.25f, extremumValue = 1f, asymptoteSlip = 0.5f, asymptoteValue = 0.75f, stiffness = 2.1f };
                wc[i] = w;
                var vis = new GameObject("WheelVis").transform;
                vis.SetParent(transform, false);
                var wm = new MeshBuilder(); var cx = Quaternion.Euler(0, 0, 90);
                wm.Cylinder(WM.Tire, new Vector3(0.13f, 0, 0), 0.26f, WheelRadius, WheelRadius, 18, true, cx);
                wm.Cylinder(cream, new Vector3(0.135f * sx * sx, 0, 0), 0.012f, 0.22f, 0.22f, 14, true, cx);      // steel wheel
                wm.Cylinder(chrome, new Vector3(0.15f, 0, 0), 0.02f, 0.09f, 0.07f, 10, true, cx);                    // hub cap
                var wv = new GameObject("Tyre"); wv.transform.SetParent(vis, false);
                wv.transform.localRotation = Quaternion.Euler(0, sx > 0 ? 0f : 180f, 0);
                wv.AddComponent<MeshFilter>().sharedMesh = wm.Build("wheel");
                wv.AddComponent<MeshRenderer>().sharedMaterials = wm.Materials.ToArray();
                wheelVis[i] = vis;
            }
            wc[0].ConfigureVehicleSubsteps(5f, 12, 15);

            foreach (var c in GetComponentsInChildren<Collider>()) if (!(c is WheelCollider)) c.gameObject.AddComponent<SurfaceTag>().surface = Surface.Metal;

            // audio
            engIdle = Src("EngineIdle", SoundBank.I?.EngineIdle, true);
            engLoad = Src("EngineLoad", SoundBank.I?.EngineLoad, true);
            tyres = Src("Tyres", SoundBank.I?.TireRoll, true);

            // entry
            var entry = gameObject.AddComponent<VehicleEntry>();
            entry.vehicle = this;
            entry.EnsureTrigger(new Vector3(2.8f, 2.2f, 5.8f), new Vector3(0, 1.1f, 0));
            Park();
        }

        void Box(Vector3 c, Vector3 s)
        {
            var go = new GameObject("col"); go.transform.SetParent(transform, false); go.transform.localPosition = c;
            go.AddComponent<BoxCollider>().size = s;
        }

        AudioSource Src(string n, AudioClip c, bool loop)
        {
            var go = new GameObject(n); go.transform.SetParent(transform, false); go.transform.localPosition = new Vector3(0, 0.8f, 1.6f);
            var s = go.AddComponent<AudioSource>();
            s.clip = c; s.loop = loop; s.spatialBlend = 1f; s.minDistance = 4f; s.maxDistance = 90f; s.dopplerLevel = 0.3f; s.volume = 0f; s.playOnAwake = false;
            return s;
        }

        /// <summary>Loading a save: parks the truck where it was left.</summary>
        public void PlaceAt(Vector3 pos, float yaw)
        {
            if (driver != null) Exit(false);
            bool kin = rb.isKinematic;
            SetKinematic(true);
            transform.SetPositionAndRotation(pos + Vector3.up * 0.1f, Quaternion.Euler(0f, yaw, 0f));
            Physics.SyncTransforms();
            SetKinematic(kin);
            if (!rb.isKinematic) { rb.linearVelocity = Vector3.zero; rb.angularVelocity = Vector3.zero; }
            Park();
        }

        // ------------------------------------------------------------------ enter / exit

        public bool CanEnter(PlayerController p) => driver == null && p != null && !p.IsDead;

        public void Enter(PlayerController p)
        {
            if (!CanEnter(p)) return;
            driver = p;
            p.Weapons?.HolsterNow();
            flashWasOn = p.FlashlightOn;
            if (flashWasOn) p.ToggleFlashlight();
            p.cc.enabled = false;
            p.InVehicleRef = this;
            camLocalPos = p.cam.transform.localPosition; camLocalRot = p.cam.transform.localRotation;
            camYaw = 0f; camPitch = 12f; camInit = false;
            enterT = Time.time; startT = 0.9f;
            SetKinematic(false); rb.WakeUp();
            AudioManager.At(SoundBank.I?.CarDoorOpen, transform.position, 0.7f, 0.05f, 2f, 30f);
            AudioManager.At(SoundBank.I?.CarDoorClose, transform.position + Vector3.up * 0.01f, 0.8f, 0.05f, 2f, 30f);
            AudioManager.At(SoundBank.I?.EngineStart, transform.position, 0.8f, 0.03f, 3f, 60f);
            foreach (var s in new[] { engIdle, engLoad, tyres }) if (s != null && s.clip != null && !s.isPlaying) { s.time = Random.Range(0f, s.clip.length * 0.9f); s.Play(); }
            lightsOn = playerWantsLights || (DayNight.I != null && DayNight.I.IsNight);
            UIManager.I?.Notify("W/S acelerar · A/D direção · Espaço freio de mão · F faróis · V câmera · E sair");
            GameEvents.SetFlag("drove_truck");
        }

        /// <summary>Gets the driver out beside the driver's door (or the passenger side / roof if blocked).</summary>
        public void Exit(bool placeOutside = true)
        {
            var p = driver;
            if (p == null) return;
            driver = null;
            exitT = Time.time;
            p.InVehicleRef = null;
            p.cam.transform.localPosition = camLocalPos; p.cam.transform.localRotation = camLocalRot;
            if (placeOutside)
            {
                Vector3 spot = transform.position + Vector3.up * 0.3f;
                foreach (var off in new[] { new Vector3(-1.75f, 0, 0.2f), new Vector3(1.75f, 0, 0.2f), new Vector3(0, 0, -3.6f), new Vector3(0, 0, 3.6f) })
                {
                    Vector3 c = transform.TransformPoint(off); c.y = transform.position.y + 0.1f;
                    if (Physics.Raycast(c + Vector3.up * 3f, Vector3.down, out var gh, 8f, Layers.ShootMask, QueryTriggerInteraction.Ignore)) c.y = gh.point.y + 0.05f;
                    if (!Physics.CheckCapsule(c + Vector3.up * 0.45f, c + Vector3.up * 1.4f, 0.34f, Layers.ShootMask, QueryTriggerInteraction.Ignore)) { spot = c; break; }
                    spot = transform.position + Vector3.up * 2.1f;   // fallback: on the roof
                }
                p.Teleport(spot, transform.eulerAngles.y + 90f * 0f);
            }
            p.cc.enabled = true;
            if (flashWasOn && !p.FlashlightOn) p.ToggleFlashlight();
            AudioManager.At(SoundBank.I?.CarDoorClose, transform.position, 0.8f, 0.05f, 2f, 30f);
            Park();
        }

        void SetKinematic(bool k)
        {
            if (k) { rb.collisionDetectionMode = CollisionDetectionMode.ContinuousSpeculative; rb.isKinematic = true; }
            else { rb.isKinematic = false; rb.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic; }
        }

        void Park()
        {
            for (int i = 0; i < 4; i++) { if (wc[i] == null) continue; wc[i].motorTorque = 0f; wc[i].brakeTorque = HandbrakeTorque; }
            if (heads[0] != null) SetLights(false);
        }

        void SetLights(bool on)
        {
            lightsOn = on;
            for (int i = 0; i < 2; i++)
            {
                if (heads[i] != null) heads[i].enabled = on;
                if (headGlow[i] != null) headGlow[i].sharedMaterial = on ? headOn : headOff;
            }
        }

        // ------------------------------------------------------------------ driving

        void Update()
        {
            var p = PlayerController.I;
            // sleep when parked far away; wake when the player approaches
            if (driver == null && p != null)
            {
                float d = (p.transform.position - transform.position).sqrMagnitude;
                bool far = d > 140f * 140f;
                if (far != rb.isKinematic) SetKinematic(far);
            }
            if (driver == null)
            {
                FadeAudio(0f, 0f, 0f);
                return;
            }
            if (driver.IsDead) { Exit(false); return; }
            bool playing = GameManager.I == null || GameManager.I.State == GameState.Playing;
            if (!playing) return;
            if (GameInput.InteractPressed && Time.time - enterT > 0.5f && SpeedKmh < 12f) { Exit(); return; }
            if (GameInput.FlashlightPressed) { playerWantsLights = !lightsOn; SetLights(!lightsOn); AudioManager.UI(SoundBank.I?.FlashClick, 0.5f); }
            else if (lightsOn != heads[0].enabled) SetLights(lightsOn);
            if (GameInput.MeleePressed) firstPerson = !firstPerson;
            if (GameInput.SleepPressed)
            {
                if (SpeedKmh > 3f) UIManager.I?.Notify("Pare a caminhonete para dormir");
                else SleepSystem.TrySleep("na caminhonete");
            }

            // flip recovery
            if (Vector3.Dot(transform.up, Vector3.up) < 0.35f && rb.linearVelocity.magnitude < 2f) flipT += Time.deltaTime; else flipT = 0f;
            if (flipT > 1.5f)
            {
                UIManager.I?.Thought("[R] desvirar a caminhonete", 0.2f);
                if (GameInput.ReloadPressed)
                {
                    transform.SetPositionAndRotation(transform.position + Vector3.up * 1.6f, Quaternion.Euler(0, transform.eulerAngles.y, 0));
                    rb.linearVelocity = Vector3.zero; rb.angularVelocity = Vector3.zero; flipT = 0f;
                }
            }
        }

        void FixedUpdate()
        {
            if (rb.isKinematic) return;
            float dt = Time.fixedDeltaTime;
            float spd = ForwardSpeed, aspd = Mathf.Abs(spd);
            Vector2 mv = driver != null && GameManager.I != null && GameManager.I.State == GameState.Playing && !GameInput.BlockGameplay ? GameInput.Move : Vector2.zero;
            if (driver != null && DebugDrive.HasValue) mv = DebugDrive.Value;
            startT -= dt;
            if (startT > 0f) mv.y = 0f;   // the engine is still catching
            throttleSm = Mathf.MoveTowards(throttleSm, mv.y, dt * 3f);

            // steering: quick but limited at speed
            float maxSteer = Mathf.Lerp(34f, 11f, aspd / 28f);
            steer = Mathf.MoveTowards(steer, mv.x * maxSteer, dt * 70f);
            wc[0].steerAngle = steer; wc[1].steerAngle = steer;

            float motor = 0f, brake = 0f;
            if (driver == null) brake = HandbrakeTorque;
            else if (throttleSm > 0.05f)
            {
                if (spd < -0.6f) brake = BrakeTorque * throttleSm;
                else motor = MotorTorque * throttleSm * Mathf.Clamp01(1f - spd / TopSpeed);
            }
            else if (throttleSm < -0.05f)
            {
                if (spd > 0.6f) brake = BrakeTorque * -throttleSm;
                else motor = MotorTorque * 0.6f * throttleSm * Mathf.Clamp01(1f + spd / ReverseMax);
            }
            else brake = aspd < 0.5f ? 900f : 120f;     // engine braking; holds the truck when stopped
            bool hand = driver != null && GameInput.HandbrakeHeld;
            for (int i = 0; i < 4; i++)
            {
                bool rear = i >= 2;
                wc[i].motorTorque = rear ? motor : 0f;
                wc[i].brakeTorque = brake * (rear ? 0.8f : 1f) + (hand && rear ? HandbrakeTorque : 0f);
            }
            AntiRollBar(wc[0], wc[1]); AntiRollBar(wc[2], wc[3]);
            rb.AddForce(-transform.up * rb.linearVelocity.sqrMagnitude * 3.5f);    // a little downforce keeps it planted
            bool braking = driver != null && (brake > 1000f || hand);
            for (int i = 0; i < 2; i++) if (tailGlow[i] != null) tailGlow[i].sharedMaterial = braking ? tailOn : tailIdle;

            // pseudo RPM through four gears for the engine sound
            if (driver != null)
            {
                float[] top = { 7f, 14f, 22f, 34f };
                int g = 0; while (g < 3 && aspd > top[g]) g++;
                float lo = g == 0 ? 0f : top[g - 1];
                float inGear = Mathf.Clamp01((aspd - lo) / (top[g] - lo));
                float target = Mathf.Max(0.12f + Mathf.Abs(throttleSm) * 0.18f, 0.18f + inGear * 0.75f) * (startT > 0f ? 0.6f : 1f);
                rpm01 = Mathf.Lerp(rpm01, target, dt * 4f);
            }
        }

        void AntiRollBar(WheelCollider l, WheelCollider r)
        {
            float tl = 1f, tr = 1f;
            bool gl = l.GetGroundHit(out var hl), gr = r.GetGroundHit(out var hr);
            if (gl) tl = (-l.transform.InverseTransformPoint(hl.point).y - l.radius) / l.suspensionDistance;
            if (gr) tr = (-r.transform.InverseTransformPoint(hr.point).y - r.radius) / r.suspensionDistance;
            float f = (tl - tr) * AntiRoll;
            if (gl) rb.AddForceAtPosition(l.transform.up * -f, l.transform.position);
            if (gr) rb.AddForceAtPosition(r.transform.up * f, r.transform.position);
        }

        void LateUpdate()
        {
            for (int i = 0; i < 4; i++)
            {
                if (wc[i] == null) continue;
                wc[i].GetWorldPose(out var pos, out var rot);
                wheelVis[i].SetPositionAndRotation(pos, rot);
            }
            if (driver == null) return;

            // keep the player with the truck (seat), drive the main camera
            var p = driver;
            Vector3 seat = transform.TransformPoint(new Vector3(-0.38f, 0.75f, -0.1f));
            p.transform.position = seat;
            float dt = Time.deltaTime;
            Vector2 look = GameManager.I != null && GameManager.I.State == GameState.Playing ? GameInput.LookDelta : Vector2.zero;
            camYaw += look.x; camPitch = Mathf.Clamp(camPitch - look.y, firstPerson ? -40f : -10f, firstPerson ? 40f : 45f);
            if (look.sqrMagnitude > 0.01f) camIdleT = 0f; else camIdleT += dt;
            var cam = p.cam.transform;
            if (firstPerson)
            {
                camYaw = Mathf.Clamp(camYaw, -110f, 110f);
                if (camIdleT > 2.5f) { camYaw = Mathf.Lerp(camYaw, 0f, dt * 2f); camPitch = Mathf.Lerp(camPitch, 4f, dt * 2f); }
                Vector3 eye = transform.TransformPoint(new Vector3(-0.38f, 1.62f, -0.12f));
                cam.SetPositionAndRotation(eye, transform.rotation * Quaternion.Euler(camPitch, camYaw, 0));
                p.cam.fieldOfView = Mathf.Lerp(p.cam.fieldOfView, 72f, dt * 4f);
                camInit = false;
            }
            else
            {
                if (camIdleT > 2f) { camYaw = Mathf.LerpAngle(camYaw, 0f, dt * 1.5f); camPitch = Mathf.Lerp(camPitch, 12f, dt * 1.5f); }
                float flatYaw = transform.eulerAngles.y + camYaw;
                Quaternion orbit = Quaternion.Euler(camPitch, flatYaw, 0);
                Vector3 pivot = transform.position + Vector3.up * 1.7f;
                float dist = 7.2f + Mathf.Clamp01(SpeedKmh / 100f) * 1.5f;
                Vector3 want = pivot - orbit * Vector3.forward * dist;
                Vector3 dirC = (want - pivot).normalized; float best = dist;
                foreach (var h in Physics.SphereCastAll(pivot, 0.3f, dirC, dist, Layers.ShootMask, QueryTriggerInteraction.Ignore))
                    if (h.distance > 0f && h.distance < best && !h.collider.transform.IsChildOf(transform) && h.collider.attachedRigidbody != rb) best = h.distance;
                if (best < dist) want = pivot + dirC * Mathf.Max(1.5f, best - 0.2f);
                camPos = camInit ? Vector3.Lerp(camPos, want, 1f - Mathf.Exp(-dt * 10f)) : want;
                camInit = true;
                cam.SetPositionAndRotation(camPos, Quaternion.LookRotation(pivot + transform.forward * 1.5f - camPos));
                p.cam.fieldOfView = Mathf.Lerp(p.cam.fieldOfView, 64f + Mathf.Clamp01(SpeedKmh / 110f) * 8f, dt * 3f);
            }

            float idleV = 0.55f * (1f - Mathf.Clamp01(Mathf.Abs(throttleSm)) * 0.6f), loadV = 0.15f + Mathf.Abs(throttleSm) * 0.6f;
            FadeAudio(idleV, loadV, Mathf.Clamp01(SpeedKmh / 60f) * 0.6f * (IsGrounded() ? 1f : 0f));
            float pitch = 0.75f + rpm01 * 1.9f;
            if (engIdle != null) engIdle.pitch = pitch;
            if (engLoad != null) engLoad.pitch = pitch;
            if (tyres != null) tyres.pitch = 0.7f + Mathf.Clamp01(SpeedKmh / 100f) * 0.6f;
            crashCd -= dt;
        }

        bool IsGrounded() { foreach (var w in wc) if (w != null && w.isGrounded) return true; return false; }

        void FadeAudio(float idle, float load, float tyre)
        {
            float k = Time.deltaTime * 3f, vol = AudioManager.SfxVolume;
            if (engIdle != null) { engIdle.volume = Mathf.MoveTowards(engIdle.volume, idle * vol, k); if (engIdle.volume <= 0f && engIdle.isPlaying && driver == null) engIdle.Stop(); }
            if (engLoad != null) { engLoad.volume = Mathf.MoveTowards(engLoad.volume, load * vol * (idle > 0f ? 1f : 0f), k); if (engLoad.volume <= 0f && engLoad.isPlaying && driver == null) engLoad.Stop(); }
            if (tyres != null) { tyres.volume = Mathf.MoveTowards(tyres.volume, tyre * vol, k); if (tyres.volume <= 0f && tyres.isPlaying && driver == null) tyres.Stop(); }
        }

        void OnCollisionEnter(Collision c)
        {
            if (crashCd > 0f || c.collider is TerrainCollider) return;
            float v = c.relativeVelocity.magnitude;
            if (v < 2.5f) return;
            crashCd = 0.4f;
            AudioManager.At(SoundBank.I?.CarCrash, c.GetContact(0).point, Mathf.Clamp01(v / 14f), 0.1f, 3f, 70f);
            if (driver != null) driver.Shake(Mathf.Clamp01(v / 20f) * 0.6f);
            // hitting a person or a gang member hurts them; the driver takes a knock in heavy crashes
            var dmg = c.collider.GetComponentInParent<IDamageable>();
            if (dmg != null && !(dmg is PlayerController) && v > 5f)
                dmg.TakeDamage(new DamageInfo { amount = v * 6f, point = c.GetContact(0).point, normal = c.GetContact(0).normal, direction = rb.linearVelocity.normalized, source = gameObject });
            if (driver != null && v > 16f) driver.TakeDamage(new DamageInfo { amount = (v - 16f) * 3f, point = transform.position, direction = -transform.forward, source = gameObject });
        }
    }

    /// <summary>"Dirigir a caminhonete" prompt on the truck.</summary>
    public class VehicleEntry : Interactable
    {
        public Vehicle vehicle;
        public override string Prompt => "Dirigir a caminhonete";
        public override bool CanInteract => base.CanInteract && vehicle != null && !vehicle.Driving && !vehicle.JustExited;
        public override void Interact(PlayerController p) => vehicle.Enter(p);
    }
}
