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
        Material headOn, headOff, tailOn, tailIdle, tailLit;
        Light fill, tailLight;
        // the Ford's own lamp meshes (when the F-150 model is drawn): original materials and the lit ones
        class LampSet { public Renderer r; public Material[] off, lit, brake; }
        readonly System.Collections.Generic.List<LampSet> fordFront = new System.Collections.Generic.List<LampSet>(), fordRear = new System.Collections.Generic.List<LampSet>();
        int tailState = -1;   // 0 off, 1 lit with the headlights, 2 braking
        /// <summary>Low beam: range (m) and intensity of each headlight spot.</summary>
        public const float HeadRange = 95f, HeadIntensity = 190f;
        AudioSource engIdle, engLoad, tyres;
        PlayerController driver;
        Vector3 camLocalPos; Quaternion camLocalRot;
        float enterT, exitT = -10f, steer, throttleSm, rpm01, flipT, camYaw, camPitch, camIdleT, crashCd, startT;
        bool firstPerson, lightsOn, playerWantsLights;
        // camera modes, V cycles: far chase (the default) -> close chase -> inside the cab -> far chase
        int camMode = 1;   // 0 inside, 1 far, 2 close
        float fpBlend, camDistSm = -1f, camHeightSm = -1f; int lastExtMode = 1;
        Vector3 camPos; bool camInit;
        bool flashWasOn;

        // ---- fuel (0..100 %) and condition (0..100 %): saved with the game, refilled at the pumps, repaired by a mechanic
        public float Fuel = 100f, Condition = 100f;
        /// <summary>% of the tank per metre driven and per second with the engine running.</summary>
        public const float FuelPerMetre = 0.0045f, FuelIdle = 0.004f;   // ~22 km on a tank (was ~8.7 km)
        public bool EngineDead => Fuel <= 0f || Condition <= 0f;
        public float TotalDamageTaken { get; private set; }
        float smokeT, stutterT, stutterCut; bool warnedFuel, warnedDead;
        Renderer bodyR; MaterialPropertyBlock bodyMpb;
        static readonly Collider[] probe = new Collider[24];
        readonly System.Collections.Generic.Dictionary<NpcCharacter, float> lastHit = new System.Collections.Generic.Dictionary<NpcCharacter, float>();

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
            Props.ParkedCars.Add(new Props.CarSpot { c = new Vector2(pos.x, pos.z), yaw = yaw, halfLen = 2.75f, halfW = 1f, name = "PlayerTruck" });
            PlayerTruck = v; RoadVehicle.Tag(go, 5.9f, 1.02f);
            return v;
        }

        void Build()
        {
            var paint = Mats.Named("truck_paint") ?? Mats.Register("truck_paint", Mats.Lit(Color.white, ProceduralTextures.Paint(new Color(0.42f, 0.16f, 0.11f), 61, out var pn), 1.2f, 0.5f, 0.25f, pn));
            var cream = Mats.Named("truck_cream") ?? Mats.Register("truck_cream", Mats.Lit(Color.white, ProceduralTextures.Paint(new Color(0.85f, 0.81f, 0.7f), 62, out var cn), 1.2f, 0.5f, 0.2f, cn));
            var chrome = WM.Chrome;
            headOff = Mats.Lit(new Color(0.85f, 0.85f, 0.8f), null, 1f, 0.9f, 0.3f);
            headOn = Mats.Emissive(new Color(1f, 0.97f, 0.88f), new Color(3f, 2.8f, 2.2f));
            tailIdle = Mats.Emissive(new Color(0.5f, 0.05f, 0.04f), new Color(0.25f, 0.01f, 0.01f));
            tailOn = Mats.Emissive(new Color(0.9f, 0.08f, 0.05f), new Color(2.5f, 0.1f, 0.05f));
            tailLit = Mats.Emissive(new Color(0.75f, 0.06f, 0.04f), new Color(1.1f, 0.04f, 0.02f));

            // lofted pickup body (same generator as the parked cars), two-tone with a cream roof
            var spec = CarBody.Pickup(AxleFront, AxleRear, WheelRadius, Track);
            var mb = new MeshBuilder();
            CarBody.Build(mb, spec, paint, cream, false, false, true);

            var body = new GameObject("Body");
            body.transform.SetParent(transform, false);
            body.AddComponent<MeshFilter>().sharedMesh = mb.Build("truck");
            bodyR = body.AddComponent<MeshRenderer>();
            bodyR.sharedMaterials = mb.Materials.ToArray();

            // lights (separate renderers so they can switch material)
            for (int i = 0; i < 2; i++)
            {
                float sx = i == 0 ? -1f : 1f;
                var h = Prim.Part(transform, PrimitiveType.Cylinder, new Vector3(spec.headX * sx, spec.headY, spec.FrontZ + 0.012f), new Vector3(0.17f, 0.02f, 0.17f), headOff, null, "headlamp", false);
                h.transform.localRotation = Quaternion.Euler(90, 0, 0);
                headGlow[i] = h.GetComponent<Renderer>();
                var tl = Prim.Part(transform, PrimitiveType.Cube, new Vector3((spec.halfW - 0.07f) * sx, spec.tailY, -spec.len * 0.5f - 0.012f), new Vector3(0.12f, 0.3f, 0.02f), tailIdle, null, "taillamp", false);
                tailGlow[i] = tl.GetComponent<Renderer>();
                var lgo = new GameObject("Headlight");
                lgo.transform.SetParent(transform, false);
                lgo.transform.localPosition = new Vector3(spec.headX * sx, spec.headY, spec.FrontZ + 0.1f);
                lgo.transform.localRotation = Quaternion.Euler(4.5f, 0, 0);
                var l = lgo.AddComponent<Light>();
                l.type = LightType.Spot; l.range = HeadRange; l.spotAngle = 68f; l.innerSpotAngle = 30f; l.intensity = HeadIntensity;
                l.color = new Color(1f, 0.95f, 0.82f); l.shadows = i == 0 ? LightShadows.Soft : LightShadows.None; l.enabled = false;
                heads[i] = l;
            }
            // a wide, short fill under the beams: the road, its shoulders and the ditch right ahead of the truck
            {
                var fgo = new GameObject("HeadlightFill");
                fgo.transform.SetParent(transform, false);
                fgo.transform.localPosition = new Vector3(0f, spec.headY, spec.FrontZ + 0.15f);
                fgo.transform.localRotation = Quaternion.Euler(16f, 0f, 0f);
                fill = fgo.AddComponent<Light>();
                fill.type = LightType.Spot; fill.range = 32f; fill.spotAngle = 120f; fill.innerSpotAngle = 60f; fill.intensity = 45f;
                fill.color = new Color(1f, 0.95f, 0.84f); fill.shadows = LightShadows.None; fill.enabled = false;
                // the red glow of the tail lamps on the road behind
                var tgo = new GameObject("TailGlow");
                tgo.transform.SetParent(transform, false);
                tgo.transform.localPosition = new Vector3(0f, spec.tailY, -spec.len * 0.5f - 0.4f);
                tailLight = tgo.AddComponent<Light>();
                tailLight.type = LightType.Point; tailLight.range = 6f; tailLight.intensity = 2.5f;
                tailLight.color = new Color(1f, 0.08f, 0.04f); tailLight.shadows = LightShadows.None; tailLight.enabled = false;
            }

            // physics
            rb = gameObject.AddComponent<Rigidbody>();
            rb.mass = Mass; rb.linearDamping = 0.04f; rb.angularDamping = 0.6f;
            rb.interpolation = RigidbodyInterpolation.Interpolate;
            rb.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
            Box(new Vector3(0, 0.88f, 0f), new Vector3(1.94f, 0.55f, 5.3f));
            Box(new Vector3(0, 1.48f, 0.18f), new Vector3(1.8f, 0.72f, 1.42f));
            Box(new Vector3(0, 1.2f, -1.62f), new Vector3(1.94f, 0.12f, 2.1f));
            // bumpers: the F-150's bumpers come down to ~0.42 m (measured on the model), lower than the body box,
            // so low props (a bucket, a box) are hit by the bumper instead of slipping under the truck. They end 5 cm
            // inside the body's ends, so in a wall crash the body takes the hit and the whole impulse counts as damage.
            Box(new Vector3(0, 0.63f, 2.40f), new Vector3(1.9f, 0.38f, 0.4f));
            Box(new Vector3(0, 0.65f, -2.40f), new Vector3(1.9f, 0.38f, 0.4f));
            rb.centerOfMass = new Vector3(0, 0.5f, 0.15f);
            // Gang members are walked by their NavMeshAgent and their hitboxes follow the bones: none of it has a body,
            // so a man pressing against the truck (the player hiding beside it) was a wall of infinite mass moving
            // into it. PhysX pushed the truck out every step, it shook, every shove read as a crash and the truck was
            // wrecked in seconds. The hitboxes stay for shots and raycasts but no longer touch the truck physically
            // (running a man over is handled by ImpactAssist), and the parked truck is carved out of the navmesh, so
            // they walk around it instead of into it.
            Physics.IgnoreLayerCollision(EnemyBase.EnemyLayer, gameObject.layer, true);
            var obstacle = gameObject.AddComponent<UnityEngine.AI.NavMeshObstacle>();
            obstacle.shape = UnityEngine.AI.NavMeshObstacleShape.Box;
            obstacle.center = new Vector3(0f, 1.0f, 0f);
            obstacle.size = new Vector3(2.2f, 2.0f, 5.6f);
            obstacle.carving = true;
            obstacle.carveOnlyStationary = true;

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
            ExternalPlayerTruck.Apply(this);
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
            // a teleport: the body's own pose moves too, and interpolation is off until a physics step has run there.
            // Moving only the transform let an interpolated body that turned kinematic again before the next physics
            // step (the far-away sleep in Update: a tow to the garage, a save loaded far from the truck) be drawn
            // back to its previous pose: the CI saw the truck put at the pumps and found 134 m away, where it was before
            Vector3 p = pos + Vector3.up * 0.1f; Quaternion q = Quaternion.Euler(0f, yaw, 0f);
            rb.interpolation = RigidbodyInterpolation.None; interpBackIn = 2;
            SetKinematic(true);
            rb.position = p; rb.rotation = q;
            transform.SetPositionAndRotation(p, q);
            Physics.SyncTransforms();
            SetKinematic(false);   // a free body again: it settles on its wheels, and SettleParked holds it once still
            rb.linearVelocity = Vector3.zero; rb.angularVelocity = Vector3.zero;
            Park();
        }

        // ------------------------------------------------------------------ enter / exit

        public bool CanEnter(PlayerController p) => driver == null && p != null && !p.IsDead;
        /// <summary>Tests and captures: 0 inside the cab, 1 far chase, 2 close chase (V cycles them while driving).</summary>
        public void SetCameraMode(int mode) { camMode = Mathf.Clamp(mode, 0, 2); firstPerson = camMode == 0; camYaw = 0f; camPitch = firstPerson ? 4f : camMode == 2 ? 7f : 12f; }
        public int CameraMode => camMode;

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
            camYaw = 0f; camPitch = firstPerson ? 4f : camMode == 2 ? 7f : 12f; camInit = false;
            fpBlend = firstPerson ? 1f : 0f; camDistSm = camHeightSm = -1f;
            enterT = Time.time; startT = 0.9f;
            SetKinematic(false); rb.WakeUp();
            AudioManager.At(SoundBank.I?.CarDoorOpen, transform.position, 0.7f, 0.05f, 2f, 30f);
            AudioManager.At(SoundBank.I?.CarDoorClose, transform.position + Vector3.up * 0.01f, 0.8f, 0.05f, 2f, 30f);
            AudioManager.At(SoundBank.I?.EngineStart, transform.position, 0.8f, 0.03f, 3f, 60f);
            foreach (var s in new[] { engIdle, engLoad, tyres }) if (s != null && s.clip != null && !s.isPlaying) { s.time = Random.Range(0f, s.clip.length * 0.9f); s.Play(); }
            lightsOn = playerWantsLights || (DayNight.I != null && DayNight.I.IsNight);
            UIManager.I?.Notify("W/S acelerar · A/D direção · Espaço freio de mão · F faróis · V câmera · E sair");
            if (Fuel <= 0f) UIManager.I?.Thought("O motor gira e morre. Tanque vazio — preciso de gasolina (posto ou um galão).", 5f);
            else if (Condition <= 0f) UIManager.I?.Thought("O motor não pega. Está destruído — só um mecânico (ou um reboque) resolve.", 5f);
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

        /// <summary>
        /// A parked truck with nobody in it, standing still on its wheels for a second, is held in place (kinematic):
        /// people and props moved by hand (townsfolk walking, a script) can no longer shove it, shake it or wreck it.
        /// Getting in, or placing it anywhere, makes it a free body again.
        /// </summary>
        float restT;
        bool farAsleep;   // kinematic only because the player is far away (Update)
        public bool ParkedFrozen => rb != null && rb.isKinematic && driver == null;
        /// <summary>Tests: why a parked truck is not held yet.</summary>
        public string ParkDebug => "kin=" + (rb != null && rb.isKinematic) + " driver=" + (driver != null) + " rest=" + restT.ToString("0.00") + "s sleeping=" + (rb != null && rb.IsSleeping())
            + " v=" + (rb != null ? rb.linearVelocity.magnitude.ToString("0.000") : "-") + " w=" + (rb != null ? rb.angularVelocity.magnitude.ToString("0.000") : "-") + " ground=" + GroundBelow();
        bool GroundBelow()
        {
            int n = Physics.RaycastNonAlloc(transform.position + Vector3.up * 1.2f, Vector3.down, groundHits, 2.6f, ~0, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < n; i++) if (groundHits[i].collider != null && groundHits[i].collider.attachedRigidbody != rb) return true;
            return false;
        }
        static readonly RaycastHit[] groundHits = new RaycastHit[8];
        void SettleParked()
        {
            if (driver != null || rb.isKinematic) { restT = 0f; return; }
            // all but stopped for half a second: under 15 cm/s. A parked truck creeps a few cm/s on its wheels after it
            // settles (the wheels' ground flags and the body's sleep state both proved unreliable), and a man pressing
            // the player against it must not find it free in that time (the shelter check saw it pushed 10 m that way)
            bool still = rb.linearVelocity.sqrMagnitude < 0.0225f && rb.angularVelocity.sqrMagnitude < 0.0225f;
            restT = still ? restT + Time.fixedDeltaTime : 0f;
            if (restT > 0.5f && GroundBelow()) { SetKinematic(true); restT = 0f; }
        }

        void SetKinematic(bool k)
        {
            farAsleep = false;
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
            if (fill != null) fill.enabled = on;
            foreach (var l in fordFront) if (l.r != null) l.r.sharedMaterials = on ? l.lit : l.off;
            UpdateTail(false);
        }

        /// <summary>Tail lamps: dim red with the headlights on, bright red when braking (on the old body and on the Ford).</summary>
        void UpdateTail(bool braking)
        {
            int st = braking ? 2 : lightsOn ? 1 : 0;
            if (st == tailState) return;
            tailState = st;
            for (int i = 0; i < 2; i++) if (tailGlow[i] != null) tailGlow[i].sharedMaterial = st == 2 ? tailOn : st == 1 ? tailLit : tailIdle;
            foreach (var l in fordRear) if (l.r != null) l.r.sharedMaterials = st == 2 ? l.brake : st == 1 ? l.lit : l.off;
            if (tailLight != null)
            {
                tailLight.enabled = lightsOn;
                tailLight.intensity = st == 2 ? 6f : 2.5f;
            }
        }

        /// <summary>
        /// The F-150 model's own lamp meshes (its "Light" material): the front ones glow with the headlights, the rear
        /// ones with the headlights (dim) and the brakes (bright). The lamp texture is the emission mask, so chrome and
        /// lenses shine, the amber markers glow amber and the red lenses red.
        /// </summary>
        public void SetExternalLamps(System.Collections.Generic.IEnumerable<Renderer> front, System.Collections.Generic.IEnumerable<Renderer> rear)
        {
            Material Lit(Material src, Color emission)
            {
                Texture2D tex = null;
                if (src != null && src.HasProperty("_BaseMap")) tex = src.GetTexture("_BaseMap") as Texture2D;
                if (tex == null && src != null && src.HasProperty("_MainTex")) tex = src.GetTexture("_MainTex") as Texture2D;
                var m = Mats.Emissive(Color.white, emission, tex);
                if (tex != null && m.HasProperty("_EmissionMap")) m.SetTexture("_EmissionMap", tex);
                return m;
            }
            bool IsLamp(Material m)
            {
                if (m == null) return false;
                string n = m.name; int c = n.LastIndexOf(':'); if (c >= 0) n = n.Substring(c + 1);   // "Raptor:Light" in some imports
                return n.StartsWith("Light") && !n.ToLowerInvariant().Contains("glass");
            }
            LampSet Make(Renderer r, Color lit, Color brake)
            {
                var off = r.sharedMaterials;
                var a = (Material[])off.Clone(); var b = (Material[])off.Clone();
                bool any = false;
                for (int i = 0; i < off.Length; i++)
                    if (IsLamp(off[i])) { a[i] = Lit(off[i], lit); b[i] = Lit(off[i], brake); any = true; }
                return any ? new LampSet { r = r, off = off, lit = a, brake = b } : null;
            }
            fordFront.Clear(); fordRear.Clear();
            foreach (var r in front) { var l = Make(r, new Color(2.6f, 2.45f, 2.1f), new Color(2.6f, 2.45f, 2.1f)); if (l != null) fordFront.Add(l); }
            foreach (var r in rear) { var l = Make(r, new Color(1.4f, 0.05f, 0.03f), new Color(4f, 0.12f, 0.06f)); if (l != null) fordRear.Add(l); }
            tailState = -1;
            SetLights(lightsOn);
        }

        /// <summary>Tests: lamp meshes of the drawn F-150 (front, rear) and whether they are lit now.</summary>
        public int ExternalFrontLamps => fordFront.Count;
        public int ExternalRearLamps => fordRear.Count;
        public bool FrontLampsLit => Showing(fordFront, false);
        public bool RearLampsLit => Showing(fordRear, true);
        static bool Showing(System.Collections.Generic.List<LampSet> set, bool brakeToo)
        {
            if (set.Count == 0) return false;
            foreach (var l in set)
            {
                if (l.r == null) return false;
                var now = l.r.sharedMaterials;
                bool lit = false;
                for (int i = 0; i < now.Length; i++)
                    if (l.off[i] != l.lit[i] && (now[i] == l.lit[i] || brakeToo && now[i] == l.brake[i])) lit = true;
                if (!lit) return false;
            }
            return true;
        }
        public bool LightsOn => lightsOn;
        /// <summary>Tests: switch the lights as the F key does.</summary>
        public void DebugSetLights(bool on) { playerWantsLights = on; SetLights(on); }

        // ------------------------------------------------------------------ driving

        void Update()
        {
            var p = PlayerController.I;
            // sleep when parked far away; wake when the player approaches
            if (driver == null && p != null)
            {
                float d = (p.transform.position - transform.position).sqrMagnitude;
                bool far = d > 140f * 140f;
                // the far sleep is its own state: before, coming near cleared ANY kinematic hold, so the parked hold
                // (SettleParked) was undone every frame the player stood beside the truck, and a man shoving the player
                // against it pushed it about. Coming back near now frees only a truck put to sleep for being far
                // (a parked truck already held stays held)
                if (far && !rb.isKinematic) { SetKinematic(true); farAsleep = true; }
                else if (!far && farAsleep) SetKinematic(false);
            }
            DamageEffects();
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
            if (GameInput.MeleePressed)
            {
                camMode = camMode == 1 ? 2 : camMode == 2 ? 0 : 1;
                firstPerson = camMode == 0;
                if (firstPerson) { camYaw = 0f; camPitch = 4f; }
                else camPitch = camMode == 2 ? 7f : 12f;
                UIManager.I?.Notify(camMode == 0 ? "Câmera: dentro do veículo (V alterna)" : camMode == 1 ? "Câmera: externa distante (V alterna)" : "Câmera: externa próxima (V alterna)");
            }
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

        int interpBackIn;   // physics steps until interpolation is back on after a teleport (PlaceAt)
        void FixedUpdate()
        {
            if (interpBackIn > 0 && --interpBackIn == 0) rb.interpolation = RigidbodyInterpolation.Interpolate;
            CloseCrash();
            preVel = rb.linearVelocity;   // the velocity entering this physics step (a crash found in it starts from here)
            rollingT = preVel.sqrMagnitude > 4f ? rollingT + Time.fixedDeltaTime : 0f;
            SettleParked();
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
            // a beaten engine loses power and, near the end, misfires; no fuel or a dead engine: no drive at all
            float power = Condition >= 60f ? 1f : Mathf.Lerp(0.45f, 1f, Condition / 60f);
            if (driver != null && Condition < 25f && !EngineDead)
            {
                stutterT -= dt;
                if (stutterT <= 0f) { stutterT = Random.Range(1.5f, 4f); stutterCut = 0.35f; }
                if (stutterCut > 0f) { stutterCut -= dt; power = 0f; }
            }
            if (EngineDead) power = 0f;
            if (driver == null) brake = HandbrakeTorque;
            else if (throttleSm > 0.05f)
            {
                if (spd < -0.6f) brake = BrakeTorque * throttleSm;
                else motor = MotorTorque * power * throttleSm * Mathf.Clamp01(1f - spd / (TopSpeed * Mathf.Lerp(0.7f, 1f, power)));
            }
            else if (throttleSm < -0.05f)
            {
                if (spd > 0.6f) brake = BrakeTorque * -throttleSm;
                else motor = MotorTorque * power * 0.6f * throttleSm * Mathf.Clamp01(1f + spd / ReverseMax);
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
            if (driver != null && !EngineDead)
            {
                Fuel = Mathf.Max(0f, Fuel - (rb.linearVelocity.magnitude * dt * FuelPerMetre + dt * FuelIdle));
                if (Fuel <= 0f && !warnedFuel) { warnedFuel = true; UIManager.I?.Thought("O motor engasga e apaga. Acabou a gasolina.", 5f); }
            }
            if (Fuel > 0f) warnedFuel = false;
            ImpactAssist();
            rb.AddForce(-transform.up * rb.linearVelocity.sqrMagnitude * 3.5f);    // a little downforce keeps it planted
            bool braking = driver != null && (brake > 1000f || hand);
            UpdateTail(braking);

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
            Vector3 seat = transform.TransformPoint(new Vector3(-0.40f, 0.72f, 0.22f));
            p.transform.position = seat;
            float dt = Time.deltaTime;
            Vector2 look = GameManager.I != null && GameManager.I.State == GameState.Playing ? GameInput.LookDelta : Vector2.zero;
            camYaw += look.x; camPitch = Mathf.Clamp(camPitch - look.y, firstPerson ? -40f : -10f, firstPerson ? 40f : 45f);
            if (look.sqrMagnitude > 0.01f) camIdleT = 0f; else camIdleT += dt;
            var cam = p.cam.transform;
            // 0..1 toward the cab view; eased so the change of mode is a short move (over the roof), not a cut
            fpBlend = Mathf.MoveTowards(fpBlend, firstPerson ? 1f : 0f, dt / 0.35f);
            float fb = Mathf.SmoothStep(0f, 1f, fpBlend);
            Vector3 eye = transform.TransformPoint(new Vector3(-0.40f, 1.58f, 0.42f));
            Quaternion eyeRot;
            if (firstPerson)
            {
                camYaw = Mathf.Clamp(camYaw, -110f, 110f);
                if (camIdleT > 2.5f) { camYaw = Mathf.Lerp(camYaw, 0f, dt * 2f); camPitch = Mathf.Lerp(camPitch, 4f, dt * 2f); }
            }
            else
            {
                float restPitch = camMode == 2 ? 7f : 12f;
                if (camIdleT > 2f) { camYaw = Mathf.LerpAngle(camYaw, 0f, dt * 1.5f); camPitch = Mathf.Lerp(camPitch, restPitch, dt * 1.5f); }
            }
            eyeRot = transform.rotation * Quaternion.Euler(camPitch, camYaw, 0);
            // chase cameras: far (as before) and close behind the tailgate, lower, the truck big in the frame and the road ahead
            if (camMode != 0) lastExtMode = camMode;
            bool close = lastExtMode == 2;   // in the cab the outside view kept for the blend is the last one used
            float wantDist = close ? 4.5f + Mathf.Clamp01(SpeedKmh / 100f) * 0.9f : 7.2f + Mathf.Clamp01(SpeedKmh / 100f) * 1.5f;
            float wantHeight = close ? 1.45f : 1.7f;
            if (camDistSm < 0f) { camDistSm = wantDist; camHeightSm = wantHeight; }
            camDistSm = Mathf.Lerp(camDistSm, wantDist, 1f - Mathf.Exp(-dt * 4f));
            camHeightSm = Mathf.Lerp(camHeightSm, wantHeight, 1f - Mathf.Exp(-dt * 4f));
            Vector3 extPos = camPos; Quaternion extRot = cam.rotation;
            if (fb < 0.999f)
            {
                float flatYaw = transform.eulerAngles.y + camYaw;
                Quaternion orbit = Quaternion.Euler(firstPerson ? 12f : camPitch, flatYaw, 0);
                Vector3 pivot = transform.position + Vector3.up * camHeightSm;
                float dist = camDistSm;
                Vector3 want = pivot - orbit * Vector3.forward * dist;
                Vector3 dirC = (want - pivot).normalized; float best = dist;
                int hitN = Physics.SphereCastNonAlloc(pivot, 0.3f, dirC, Ext.Hits, dist, Layers.ShootMask, QueryTriggerInteraction.Ignore);
                for (int hi = 0; hi < hitN; hi++)
                    if (Ext.Hits[hi] is var h && h.distance > 0f && h.distance < best && !h.collider.transform.IsChildOf(transform) && h.collider.attachedRigidbody != rb) best = h.distance;
                if (best < dist) want = pivot + dirC * Mathf.Max(1.5f, best - 0.2f);
                camPos = camInit ? Vector3.Lerp(camPos, want, 1f - Mathf.Exp(-dt * 10f)) : want;
                camInit = true;
                extPos = camPos;
                extRot = Quaternion.LookRotation(pivot + transform.forward * (close ? 3f : 1.5f) - camPos);
            }
            else camInit = false;
            if (fb <= 0.001f) cam.SetPositionAndRotation(extPos, extRot);
            else if (fb >= 0.999f) cam.SetPositionAndRotation(eye, eyeRot);
            else
            {
                // over the roof between the two, never through the cab
                Vector3 pos = Vector3.Lerp(extPos, eye, fb) + transform.up * Mathf.Sin(fb * Mathf.PI) * 1.1f;
                cam.SetPositionAndRotation(pos, Quaternion.Slerp(extRot, eyeRot, fb));
            }
            float extFov = (close ? 66f : 64f) + Mathf.Clamp01(SpeedKmh / 110f) * (close ? 10f : 8f);
            p.cam.fieldOfView = Mathf.Lerp(p.cam.fieldOfView, Mathf.Lerp(extFov, 72f, fb), dt * 4f);

            float idleV = 0.55f * (1f - Mathf.Clamp01(Mathf.Abs(throttleSm)) * 0.6f), loadV = 0.15f + Mathf.Abs(throttleSm) * 0.6f;
            if (EngineDead) { idleV = 0f; loadV = 0f; }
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

        // ------------------------------------------------------------------ fuel, damage, service

        string damageCause;
        static int smokeLog = -1;
        float smallSum; int smallHits;
        public void ApplyDamage(float amount)
        {
            float before = Condition;
            Condition = Mathf.Clamp(Condition - amount, 0f, 100f);
            TotalDamageTaken += before - Condition;
            // where the truck's damage comes from (in the smoke test's log too: a story run once left it wrecked)
            // small knocks add up too: they are logged once they reach 10% together, with the last one's cause
            if (amount < 5f) { smallSum += amount; smallHits++; }
            if (amount >= 5f || smallSum >= 10f)
            {
                if (smokeLog < 0) smokeLog = SmokeTest.Requested ? 1 : 0;
                string what = amount >= 5f ? amount.ToString("0.0") + "%" : smallSum.ToString("0.0") + "% in " + smallHits + " small hits, the last";
                Debug.Log((smokeLog == 1 ? "TLC_SMOKE truck damage " : "[Veículo] dano ") + what + " -> " + Condition.ToString("0") + "% at " + transform.position.ToString("0")
                    + " " + (damageCause ?? "outra causa") + " driver=" + (driver != null) + " kinematic=" + rb.isKinematic);
                if (amount < 5f) { smallSum = 0f; smallHits = 0; }
            }
            if (driver == null) return;
            if (before >= 60f && Condition < 60f) UIManager.I?.Notify("A caminhonete está avariada: perdeu potência");
            if (before >= 25f && Condition < 25f) UIManager.I?.Notify("Motor falhando — procure um mecânico");
            if (Condition <= 0f && !warnedDead) { warnedDead = true; UIManager.I?.Thought("Vapor saindo do capô. O motor morreu de vez.", 5f); }
        }

        public void Refuel(float pct) { Fuel = Mathf.Clamp(Fuel + pct, 0f, 100f); warnedFuel = false; }
        public void Repair() { Condition = 100f; warnedDead = false; ApplyLook(); }
        /// <summary>Loading a save (or a new game).</summary>
        public void SetState(float fuel, float condition) { Fuel = Mathf.Clamp(fuel, 0f, 100f); Condition = Mathf.Clamp(condition, 0f, 100f); warnedFuel = Fuel <= 0f; warnedDead = Condition <= 0f; ApplyLook(); }

        void ApplyLook()
        {
            if (bodyR == null) return;
            if (bodyMpb == null) bodyMpb = new MaterialPropertyBlock();
            float wear = Mathf.Clamp01((100f - Condition) / 100f);
            // per material: darken each one's own colour (one shared colour turned the glass, trims and tyres white)
            var mats = bodyR.sharedMaterials;
            for (int i = 0; i < mats.Length; i++)
            {
                bodyMpb.Clear();
                var m = mats[i];
                if (wear > 0.02f && m != null && m.HasProperty("_BaseColor") && m.renderQueue < 3000)
                {
                    Color c = m.GetColor("_BaseColor");
                    Color t = Color.Lerp(c, new Color(c.r * 0.5f, c.g * 0.46f, c.b * 0.42f, c.a), wear);
                    bodyMpb.SetColor("_BaseColor", t);
                }
                bodyR.SetPropertyBlock(bodyMpb, i);
            }
            // a front-end crash takes out a headlight
            if (headGlow[1] != null && heads[1] != null)
            {
                bool broken = Condition < 30f;
                heads[1].intensity = broken ? 0f : HeadIntensity;
                if (broken) headGlow[1].sharedMaterial = headOff;
            }
        }

        float lookCondition = -1f;
        void DamageEffects()
        {
            if (Mathf.Abs(lookCondition - Condition) > 2f) { lookCondition = Condition; ApplyLook(); }
            if (Condition >= 50f) return;
            smokeT -= Time.deltaTime;
            if (smokeT > 0f) return;
            float bad = 1f - Condition / 50f;
            smokeT = Mathf.Lerp(0.45f, 0.08f, bad) * (driver != null ? 1f : 2.5f);
            var c = Color.Lerp(new Color(0.75f, 0.75f, 0.75f, 0.35f), new Color(0.08f, 0.08f, 0.08f, 0.6f), bad);
            FX.Smoke(transform.TransformPoint(new Vector3(0f, 1.15f, 2.0f)), Vector3.up + transform.forward * 0.2f, 1, c, Mathf.Lerp(0.5f, 1.1f, bad));
        }

        /// <summary>Just before contact: light props become dynamic (so they are pushed), people fall out of the way.</summary>
        readonly System.Collections.Generic.Dictionary<EnemyBase, float> lastFoeHit = new System.Collections.Generic.Dictionary<EnemyBase, float>();
        void ImpactAssist()
        {
            float sp = rb.linearVelocity.magnitude;
            if (sp < 1.2f) return;
            Vector3 fwd = Vector3.Dot(rb.linearVelocity, transform.forward) >= 0f ? Vector3.forward : Vector3.back;
            float reach = 0.6f + sp * 0.07f;
            Vector3 c = transform.TransformPoint(new Vector3(0f, 1.0f, fwd.z * (2.7f + reach)));
            int n = Physics.OverlapBoxNonAlloc(c, new Vector3(1.15f, 0.95f, reach), probe, transform.rotation, ~0, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < n; i++)
            {
                var col = probe[i];
                if (col == null || col.attachedRigidbody == rb) continue;
                var pu = col.GetComponent<Pushable>();
                if (pu != null) { pu.Release(); continue; }
                var foe = col.GetComponentInParent<EnemyBase>();
                if (foe != null)
                {
                    if (foe.IsAlive && sp > 5f && driver != null && (!lastFoeHit.TryGetValue(foe, out float tf) || Time.time - tf > 1f))
                    {
                        lastFoeHit[foe] = Time.time;
                        foe.TakeDamage(new DamageInfo { amount = sp * 6f, point = col.bounds.center, normal = -transform.forward * fwd.z, direction = rb.linearVelocity.normalized, source = gameObject });
                        rb.linearVelocity *= 0.9f;
                        AudioManager.At(SoundBank.I?.CarCrash, col.bounds.center, Mathf.Clamp01(sp / 20f) * 0.6f, 0.1f, 2f, 40f);
                    }
                    continue;
                }
                var npc = col.GetComponentInParent<NpcCharacter>();
                if (npc != null && sp > 2.2f && !npc.KnockedDown)
                {
                    npc.Knock(rb.linearVelocity, sp * 3.6f);
                    rb.linearVelocity *= 0.93f;
                    AudioManager.At(SoundBank.I?.CarCrash, npc.transform.position + Vector3.up, Mathf.Clamp01(sp / 20f) * 0.6f, 0.1f, 2f, 40f);
                    damageCause = "atropelou " + npc.npcName + " a " + (sp * 3.6f).ToString("0") + "km/h";
                    ApplyDamage(Mathf.Max(0f, sp - 6f) * 0.6f);
                    damageCause = null;
                    if (driver != null && (!lastHit.TryGetValue(npc, out float t0) || Time.time - t0 > 60f))
                    {
                        lastHit[npc] = Time.time;
                        Reputation.Change(-3, "atropelou " + npc.npcName);
                    }
                }
            }
        }

        // One crash = every contact with the same obstacle over 0.1 s. PhysX spreads a wall hit over the body box, the
        // bumper and a few steps; the first contact alone can carry too little impulse to count (the wall-crash test
        // read 0% after the bumpers came in). The formula and its tuning are unchanged.
        float crashWin, crashImp; Collider crashCol; bool crashLight;
        Vector3 preVel, crashV0, crashN;
        /// <summary>Closing speed (km/h) of the last crash that opened a damage window.</summary>
        public float LastCrashKmh { get; set; }
        /// <summary>How hard the last crash stopped the truck (m/s), and the damage it did (tests).</summary>
        public float LastCrashDv { get; private set; }
        public float LastCrashHurt { get; private set; }

        /// <summary>Tests: when set, every collider touching the truck is counted here by name and layer.</summary>
        public static System.Collections.Generic.Dictionary<string, int> DebugContacts;
        static void Note(Collision c)
        {
            if (DebugContacts == null || c.collider is TerrainCollider) return;
            var t = c.collider.transform;
            string k = (t.parent != null ? t.parent.name + "/" : "") + t.name + " L" + t.gameObject.layer + (c.rigidbody != null ? (c.rigidbody.isKinematic ? " kin" : " dyn") : "");
            DebugContacts.TryGetValue(k, out int n); DebugContacts[k] = n + 1;
        }

        void OnCollisionStay(Collision c)
        {
            Note(c);
            if (crashWin > 0f && c.collider == crashCol && !Person(c.collider)) Accumulate(c);
        }

        void Accumulate(Collision c)
        {
            // damage follows how hard the truck itself was stopped (impulse / mass): a trash can barely counts, a pole or a wall a lot
            float imp = c.impulse.magnitude;
            var other = c.rigidbody;
            if (other != null && !other.isKinematic && other.mass < 120f) imp *= 0.3f;
            crashImp += imp;
        }

        void CloseCrash()
        {
            if (crashWin <= 0f) return;
            crashWin -= Time.fixedDeltaTime;
            if (crashWin > 0f) return;
            // how hard the truck was stopped: the impulse PhysX reports over the window, or the truck's own change of
            // velocity along the contact normal over it, whichever is larger. The reported impulse alone came in too
            // small on some frame rates (the Linux software preview read 0% for a 23 km/h wall hit).
            float dvImp = crashImp / Mathf.Max(1f, rb.mass);
            float dvVel = crashN.sqrMagnitude > 0.5f ? Mathf.Abs(Vector3.Dot(crashV0 - rb.linearVelocity, crashN)) : 0f;
            float dv = Mathf.Max(dvImp, dvVel);
            float hurt = Mathf.Max(0f, dv - 3f) * 4.5f;   // ~17% at 25 km/h into a wall, ~50% at 50, a wreck at 80
            LastCrashDv = dv; LastCrashHurt = hurt;
            damageCause = "batida em " + (crashCol != null ? crashCol.name + (crashCol.transform.parent != null ? "/" + crashCol.transform.parent.name : "") : "?") + " dv=" + dv.ToString("0.0") + "m/s";
            if (hurt > 0.5f) ApplyDamage(hurt);
            damageCause = null;
            crashImp = 0f; crashCol = null;
        }

        static Vector3 ContactNormal(Collision c)
        {
            Vector3 nrm = Vector3.zero;
            for (int i = 0; i < c.contactCount; i++) nrm += c.GetContact(i).normal;
            return nrm.sqrMagnitude < 1e-6f ? Vector3.zero : nrm.normalized;
        }

        static float ClosingSpeed(Collision c)
        {
            Vector3 nrm = ContactNormal(c);
            if (nrm == Vector3.zero) return c.relativeVelocity.magnitude;
            return Mathf.Abs(Vector3.Dot(c.relativeVelocity, nrm));
        }

        static bool LightBody(Collision c) => c.rigidbody != null && !c.rigidbody.isKinematic && c.rigidbody.mass < 120f;

        /// <summary>A person (gang member, townsperson or the player): knocked down or hurt, never a crash for the truck.</summary>
        static bool Person(Collider c) => c.GetComponentInParent<EnemyBase>() != null || c.GetComponentInParent<NpcCharacter>() != null || c.GetComponentInParent<PlayerController>() != null;

        /// <summary>
        /// Seconds the truck has been really moving on its own. A parked truck with nobody in it can only be shoved by
        /// something moved by hand (a walker, a script): that is no crash and does no damage.
        /// </summary>
        float rollingT;

        void OnCollisionEnter(Collision c)
        {
            Note(c);
            if (c.collider is TerrainCollider) return;
            if (Person(c.collider))
            {
                // hitting a person hurts them (as before); the truck itself takes nothing from it
                var hurt = c.collider.GetComponentInParent<IDamageable>();
                float vp = ClosingSpeed(c);
                if (hurt != null && !(hurt is PlayerController) && driver != null && vp > 5f)
                    hurt.TakeDamage(new DamageInfo { amount = vp * 6f, point = c.GetContact(0).point, normal = c.GetContact(0).normal, direction = rb.linearVelocity.normalized, source = gameObject });
                return;
            }
            if (driver == null && rollingT < 0.5f) return;
            bool light = LightBody(c);
            if (crashWin > 0f)
            {
                if (c.collider == crashCol) { Accumulate(c); return; }
                // a bucket or a box right in front of a wall: the wall is the crash, not the prop
                if (!crashLight || light) return;
                crashWin = 0f; crashImp = 0f; crashCol = null; crashCd = 0f;
            }
            if (crashCd > 0f) return;
            // closing speed along the contact normal: rolling onto the seam of a road mesh at 50 km/h is no crash
            // (the full relative speed counted it as one, and the wall hit right after fell in its window and cooldown)
            float v = ClosingSpeed(c);
            if (v < 2.5f) return;
            crashCd = light ? 0f : 0.4f;   // a light prop knocked away does not hide what comes right after it
            crashWin = 0.1f; crashImp = 0f; crashCol = c.collider; crashLight = light;
            crashV0 = preVel; crashN = ContactNormal(c);
            LastCrashKmh = v * 3.6f;
            Accumulate(c);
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
        bool UseCan(PlayerController p) => vehicle != null && vehicle.Fuel < 75f && p != null && p.Inv.HasItem(Economy.JerricanId);
        public override string Prompt => UseCan(PlayerController.I) ? "Abastecer com o galão de gasolina" : "Dirigir a caminhonete";
        public override bool CanInteract => base.CanInteract && vehicle != null && !vehicle.Driving && !vehicle.JustExited;
        public override void Interact(PlayerController p)
        {
            if (UseCan(p))
            {
                p.Inv.RemoveItem(Economy.JerricanId);
                vehicle.Refuel(Economy.JerricanFuel);
                AudioManager.At(SoundBank.I?.CarDoorClose, vehicle.transform.position, 0.4f, 0.1f, 2f, 20f);
                UIManager.I?.Notify("+" + Mathf.RoundToInt(Economy.JerricanFuel) + "% de combustível (galão)");
                return;
            }
            vehicle.Enter(p);
        }
    }
}
