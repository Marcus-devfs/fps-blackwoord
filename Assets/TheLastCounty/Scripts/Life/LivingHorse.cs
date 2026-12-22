using UnityEngine;

namespace TheLastCounty
{
    /// <summary>
    /// Living County 2.0: a horse ("Bay Horse" by vinish.dev, CC BY 4.0, moved by HorseMotion; the older Quaternius model is the fallback). Old Miller sells his mare "Canela" at the
    /// farm in the valley ($250; free once the county knows Harper helps people). E on the horse: ride, follow me, stay.
    /// Riding raises the eye and the pace (walk, trot, gallop by speed) and spares the stamina; B gets off. On foot, B
    /// whistles: within 250 m she comes at a gallop and follows. She never enters buildings (riding into one, or into a
    /// vehicle, gets Harper off first), cannot be hurt, and catches up out of sight when stuck.
    /// Saved as flag lc_cavalo and counters cavalo_x/cavalo_z/cavalo_segue.
    /// </summary>
    public class HorseDirector : MonoBehaviour
    {
        public static HorseDirector I;
        public const string Flag = "lc_cavalo", Name = "Canela";
        public FaunaRig Rig { get; private set; }
        public bool Owned => GameEvents.Has(Flag);
        public bool Riding { get; private set; }
        public bool FollowMode => GameEvents.Count("cavalo_segue") == 1;
        Vector3 home; float homeYaw; float yaw, speed, saveT, stuckT, best, hoofT, called;
        BoxCollider body; ActionInteractable use; AudioClip hoof, whinny;
        bool placed, grazing; float grazeT = 6f;
        Vector3 lastPos;
        readonly Rng rng = new Rng(System.Environment.TickCount ^ 0x3a);

        void Awake() { I = this; }
        void OnDestroy() { if (I == this) I = null; }

        void Place()
        {
            placed = true;
            var miller = WorldMap.PoiById("miller");
            home = miller != null ? LC.G(miller.Local(-20f, 8f)) : LC.G(new Vector2(100f, -820f));
            homeYaw = miller != null ? miller.yaw + 90f : 0f;
            var model = FaunaModel.Get("horse2") ?? FaunaModel.Get("horse");
            if (model == null) { Debug.LogWarning("[Cavalo] modelo 'horse' ausente"); return; }
            Rig = model.Spawn(transform, "Cavalo_" + Name);
            Vector3 at = home; yaw = homeYaw;
            if (Owned && (GameEvents.Count("cavalo_x") != 0 || GameEvents.Count("cavalo_z") != 0))
                at = LC.G(new Vector2(GameEvents.Count("cavalo_x"), GameEvents.Count("cavalo_z")));
            Rig.transform.SetPositionAndRotation(at, Quaternion.Euler(0f, yaw, 0f));
            Rig.Play("idle", 0.01f, true, true);
            Motion = HorseMotion.Attach(Rig);
            body = Rig.gameObject.AddComponent<BoxCollider>();
            body.center = new Vector3(0f, 1.1f, 0f); body.size = new Vector3(0.7f, 1.3f, 2.0f);
            Rig.gameObject.AddComponent<SurfaceTag>().surface = Surface.Flesh;
            var go = new GameObject("UsarCavalo"); go.transform.SetParent(Rig.transform, false); go.transform.localPosition = new Vector3(0f, 1.2f, 0f);
            use = go.AddComponent<ActionInteractable>();
            use.promptFunc = () => Riding ? "" : Owned ? Name + " (montar, seguir, ficar)" : "Cavalo do Miller";
            use.action = Interact;
            use.EnsureTrigger(new Vector3(1.4f, 1.6f, 2.4f));
            hoof = MakeHoof(); whinny = MakeWhinny();
            lastPos = Rig.transform.position;
            Debug.Log("[Cavalo] " + Name + " em " + Mathf.RoundToInt(at.x) + "," + Mathf.RoundToInt(at.z) + (Owned ? " (da Harper)" : " (à venda)"));
        }

        void Interact()
        {
            if (!Owned)
            {
                bool gift = GameEvents.Count("lc_ajudas") >= 3;
                int price = gift ? 0 : 250;
                LC.Choose("Fazenda Miller", "O velho Miller encosta na cerca. \"Essa é a Canela. Mansa, aguenta estrada de terra o dia inteiro. Eu não monto mais, e ela precisa andar.\"\n\n" +
                          (gift ? "\"Ouvi o que você anda fazendo nas estradas. Leva ela. É minha forma de agradecer.\"" : "\"Duzentos e cinquenta e ela é sua. Com a sela.\"") +
                          "\n\n<size=18><color=#9a9284>E no cavalo: montar / seguir / ficar. Montada: W trota, Shift galopa, C passo, S freia, Espaço salta (parada, ela empina), B desmonta. A pé: B assobia e ela vem (até 250 m).</color></size>",
                    (gift ? "Aceitar a Canela" : "Comprar por $250", () =>
                    {
                        if (price > 0 && !Economy.Spend(price, "cavalo")) { UIManager.I?.Notify("Dinheiro insuficiente."); return; }
                        GameEvents.SetFlag(Flag); LC.SetCount("cavalo_segue", 0);
                        Persist();
                        HorseAudio.Whinny(Rig.transform.position + Vector3.up * 2f, 0.8f);
                        LC.Note(Name + " agora é sua. E para montar, B para chamar.");
                        SaveSystem.RequestAutosave();
                    }),
                    ("Agora não", () => { }));
                return;
            }
            LC.Choose(Name, "A égua bufa e encosta o focinho no seu ombro.",
                ("Montar", Mount),
                ("Siga-me", () => { LC.SetCount("cavalo_segue", 1); LC.Think(Name + " vem atrás de mim.", 2f); }),
                ("Fique aqui", () => { LC.SetCount("cavalo_segue", 0); Persist(); LC.Think(Name + " fica aqui.", 2f); }));
        }

        /// <summary>0 = standing beside the horse, 1 = in the saddle (played over a second both ways).</summary>
        public static float MountT { get; private set; } = 1f;
        public HorseMotion Motion { get; private set; }
        float ySpeed, yRate; bool walkPace, leaving;
        /// <summary>Riding at a walk (C toggles it).</summary>
        public bool WalkPace { get => walkPace; set => walkPace = value; }

        /// <summary>Lab: points her this way at once.</summary>
        public void Face(float deg) { yaw = deg; ySpeed = 0f; }

        public void Mount()
        {
            var p = LC.P; if (p == null || p.InVehicle || p.IsIndoors) return;
            Riding = true; leaving = false; walkPace = false;
            p.Mounted = true; p.MountLift = 0.85f; p.MountSpeed = 1.9f;
            body.enabled = false;
            // sit where the horse stands
            Vector3 at = Rig.transform.position; ySpeed = yRate = 0f;
            if (Motion != null)
            {
                Motion.graze = false; Motion.follow = p.transform; MountT = 0f;
                p.MountMotor = Drive; p.MountJump = () => { if (Motion.speed > 2.2f) return false; Motion.Rear(); return true; };
            }
            else MountT = 1f;
            p.Teleport(new Vector3(at.x, Ext.StandHeight(at, at.y + 1f), at.z), Rig.transform.eulerAngles.y);
            lastPos = p.transform.position;
            if (Motion != null) HorseAudio.Snort(at + Vector3.up * 1.9f + Rig.transform.forward * 1.3f, 0.5f); else AudioManager.At(whinny, at, 0.5f);
            GameEvents.Add("cavalo_montadas");
        }

        /// <summary>The horse under the player: W trots and then canters, Shift gallops, C keeps her at a walk, S brakes and backs up,
        /// A/D and the camera steer. She turns in an arc that opens with speed and refuses walls and fences.</summary>
        Vector3 Drive(Vector2 mv, bool sprint, float dt)
        {
            var p = LC.P; if (p == null) return Vector3.zero;
            if (MountT < 1f || leaving || Motion.Rearing) { ySpeed = Mathf.MoveTowards(ySpeed, 0f, dt * 9f); yRate = 0f; return Fwd() * ySpeed; }
            if (GameInput.CrouchPressed && !GameInput.BlockGameplay) { walkPace = !walkPace; UIManager.I?.Notify(walkPace ? Name + ": passo" : Name + ": trote e galope"); }
            float v = Mathf.Abs(ySpeed), turn = Mathf.Lerp(125f, 58f, v / 13f);
            if (Mathf.Abs(mv.x) > 0.1f) p.AddYaw(mv.x * turn * 0.85f * dt);
            bool go = mv.y > 0.1f, back = mv.y < -0.1f, steer = go || back || v > 0.6f || Mathf.Abs(mv.x) > 0.1f;
            float delta = steer ? Mathf.DeltaAngle(yaw, p.transform.eulerAngles.y) : 0f;
            yRate = Mathf.MoveTowards(yRate, Mathf.Clamp(delta * 4.2f, -turn, turn), dt * 330f); yaw += yRate * dt;
            float want = go ? (walkPace ? 1.55f : sprint ? 13.3f : p.IsAiming ? 4f : 8f) : back ? (ySpeed > 0.6f ? 0f : -1.1f) : 0f;
            Vector3 f = Fwd(), o = p.transform.position + Vector3.up * 1.15f;
            // tight curves are taken slower; a wall ahead is refused
            want *= Mathf.Lerp(1f, 0.55f, Mathf.InverseLerp(35f, 110f, Mathf.Abs(delta)));
            float rate = want > ySpeed ? (v < 2f ? 2.4f : v < 5.5f ? 3f : sprint ? 4.2f : 3.2f) : back ? 7.5f : go ? 4f : 3.2f;
            if (ySpeed > 0.2f || go)
            {
                float look = 1.35f + v * 0.34f;
                if (Physics.SphereCast(o, 0.32f, f, out var hit, look, LC.SightMask, QueryTriggerInteraction.Ignore) && hit.normal.y < 0.45f && !hit.collider.transform.IsChildOf(Rig.transform))
                { want = Mathf.Min(want, Mathf.Max(0f, (hit.distance - 1.05f) * 2.2f)); if (want < ySpeed) rate = 11f; if (hit.distance < 1.05f) ySpeed = Mathf.Min(ySpeed, 0f); }
            }
            ySpeed = Mathf.MoveTowards(ySpeed, want, dt * rate);
            return f * ySpeed;
        }

        Vector3 Fwd() => Quaternion.Euler(0f, yaw, 0f) * Vector3.forward;

        public void Dismount(bool quiet = false)
        {
            if (!Riding) return;
            var p = LC.P;
            if (!quiet && Motion != null && !leaving) { leaving = true; return; }      // swings down first (Ride ends it)
            Riding = false; leaving = false; MountT = 1f;
            if (p != null) { p.Mounted = false; p.MountLift = 0f; p.MountSpeed = 1f; p.MountMotor = null; p.MountJump = null; p.MountShift = Vector3.zero; }
            if (Motion != null) { Motion.follow = null; Motion.speed = 0f; Motion.yawRate = 0f; Motion.airborne = false; } speed = 0f;
            body.enabled = true;
            if (p != null)
            {
                // step off to the left, where there is room
                Vector3 side = Rig.transform.position - Rig.transform.right * 1.3f;
                if (!p.InVehicle) p.Teleport(new Vector3(side.x, Ext.StandHeight(side, side.y + 1f), side.z), p.transform.eulerAngles.y);
            }
            Persist();
            if (!quiet) GameEvents.Add("cavalo_desmontadas");
        }

        void Persist()
        {
            if (Rig == null) return;
            LC.SetCount("cavalo_x", Mathf.RoundToInt(Rig.transform.position.x));
            LC.SetCount("cavalo_z", Mathf.RoundToInt(Rig.transform.position.z));
        }

        void Update()
        {
            if (GameManager.I == null || GameManager.I.State != GameState.Playing || SaveSystem.Restoring) return;
            var p = LC.P; if (p == null) return;
            if (!placed) { Place(); return; }
            if (Rig == null) return;
            float dt = Time.deltaTime;
            if (Riding) { Ride(p, dt); return; }

            if (Owned && GameInput.HorsePressed && !GameInput.BlockGameplay && !p.InVehicle) Call(p);
            Vector3 hp = Rig.transform.position, pp = p.transform.position;
            float d = LC.Flat(hp, pp);
            // far away and standing: no skinning, no sound (the mesh is culled anyway)
            if (Motion != null && Motion.enabled != (d < 170f)) Motion.enabled = d < 170f;
            bool near = d < 160f || (Owned && FollowMode);
            if (Rig.enabled != near) Rig.enabled = near;
            if (!near) return;
            Vector3 goal = hp; float want = 0f;
            if (Owned && FollowMode && !p.InVehicle)
            {
                if (d > 5f) { goal = pp - p.transform.forward * 3f + p.transform.right * 2f; want = d > 40f ? 12.5f : d > 14f ? 8f : d > 8f ? 4f : 1.5f; }
                if (d > 260f && !LC.Visible(hp, 150f) && LC.BehindSpot(40f, rng, out var at)) { Rig.transform.position = at; Persist(); }
            }
            else if (!Owned && d > 120f && LC.Flat(hp, home) > 3f && !LC.Visible(hp, 100f)) { Rig.transform.position = home; }
            if (Motion != null) { Motion.lookAt = p.transform; grazeT -= dt; if (grazeT <= 0f) { grazeT = rng.Range(14f, 34f); grazing = !grazing; } Motion.graze = grazing && want <= 0f && d > 5f; }
            MoveTo(goal, want, dt);
            saveT -= dt;
            if (saveT <= 0f && Owned) { saveT = 10f; Persist(); }
        }

        void Call(PlayerController p)
        {
            float d = LC.Flat(Rig.transform.position, p.transform.position);
            if (d > 250f) { LC.Think("Assobiei. Longe demais — ela não ouviu.", 2.5f); return; }
            LC.SetCount("cavalo_segue", 1);
            called = 8f;
            HorseAudio.Whinny(Rig.transform.position + Vector3.up * 2f, 1f);
            LC.Think(d < 10f ? Name + " está do meu lado." : "Assobiei. " + Name + " vem a galope.", 2f);
        }

        float moveRate;
        void MoveTo(Vector3 goal, float want, float dt)
        {
            var t = Rig.transform;
            Vector3 to = goal - t.position; to.y = 0f;
            float dist = to.magnitude;
            if (dist < 1f) want = 0f;
            speed = Mathf.MoveTowards(speed, want, dt * (want > speed ? 4f : 7f));
            if (speed > 0.05f && dist > 0.01f)
            {
                float y0 = yaw;
                float wantYaw = Mathf.Atan2(to.x, to.z) * Mathf.Rad2Deg;
                yaw = Mathf.MoveTowardsAngle(yaw, wantYaw, dt * (speed > 6f ? 160f : 110f));
                Vector3 fwd = Quaternion.Euler(0f, yaw, 0f) * Vector3.forward;
                Vector3 np = t.position + fwd * speed * dt;
                if (Physics.SphereCast(t.position + Vector3.up * 1f, 0.4f, fwd, out _, 1.4f, LC.SightMask, QueryTriggerInteraction.Ignore))
                {
                    np = t.position; stuckT += dt;
                    yaw += 90f * dt;   // feel around the obstacle
                }
                else if (dist < best - 0.3f) { best = dist; stuckT = 0f; } else stuckT += dt * 0.25f;
                np.y = Ext.StandHeight(np, t.position.y + 0.8f, t);
                t.SetPositionAndRotation(np, Quaternion.Euler(0f, yaw, 0f));
                moveRate = Mathf.Lerp(moveRate, Mathf.DeltaAngle(y0, yaw) / Mathf.Max(dt, 0.001f), dt * 6f);
                if (stuckT > 5f && !LC.Visible(t.position, 80f) && LC.BehindSpot(12f, rng, out var at)) { t.position = at; stuckT = 0f; best = float.MaxValue; }
            }
            else { best = float.MaxValue; stuckT = 0f; moveRate = 0f; }
            Animate(speed, dt);
        }

        void Ride(PlayerController p, float dt)
        {
            if (GameInput.HorsePressed && !GameInput.BlockGameplay) { Dismount(); return; }
            if (p.InVehicle || p.IsDead || p.IsIndoors) { Dismount(true); return; }
            var t = Rig.transform;
            Vector3 pp = p.transform.position;
            Vector3 v = (pp - lastPos) / Mathf.Max(dt, 0.0001f); v.y = 0f;
            lastPos = pp;
            if (v.magnitude > 30f) v = Vector3.zero;
            speed = Mathf.Lerp(speed, v.magnitude, dt * 6f);
            if (Motion != null)
            {
                // what really happened under the hooves: running along a wall slows the legs too
                if (v.magnitude < Mathf.Abs(ySpeed) * 0.45f) ySpeed = Mathf.MoveTowards(ySpeed, 0f, dt * 14f);
                MountT = Mathf.MoveTowards(MountT, leaving ? 0f : 1f, dt / (leaving ? 0.8f : 1.05f));
                Motion.speed = speed * (ySpeed < -0.05f ? -1f : 1f); Motion.yawRate = yRate; moveRate = yRate; Motion.lookAt = null;
                bool ground = Physics.Raycast(pp + Vector3.up * 0.5f, Vector3.down, 1.15f, LC.SightMask, QueryTriggerInteraction.Ignore); Motion.airborne = !ground;
                t.SetPositionAndRotation(pp, Quaternion.Euler(0f, yaw, 0f));
                // the eyes ride the saddle
                float e = Mathf.SmoothStep(0f, 1f, MountT), seat = Motion.Saddle(HorseMotion.Seat).y - pp.y;
                p.MountLift = Mathf.Lerp(p.MountLift, Mathf.Lerp(0f, seat - 0.86f, e), MountT < 1f ? 1f : 1f - Mathf.Exp(-dt * 13f));
                Vector3 side = Quaternion.Inverse(p.transform.rotation) * (-t.right * 0.85f); p.MountShift = side * (1f - e);
                if (leaving && MountT <= 0f) Dismount(false);
                return;
            }
            yaw = Mathf.MoveTowardsAngle(yaw, p.transform.eulerAngles.y, dt * 240f);
            t.SetPositionAndRotation(new Vector3(pp.x, pp.y, pp.z), Quaternion.Euler(0f, yaw, 0f));
            Animate(speed, dt);
        }

        void Animate(float spd, float dt)
        {
            if (Motion != null) { Motion.speed = spd; Motion.yawRate = moveRate; called -= dt; return; }
            string clip = spd < 0.3f ? "idle" : spd < 4.5f ? "walk" : spd < 9f ? "trot" : "run";
            if (!Rig.Has(clip)) clip = Rig.Has("walk") ? "walk" : "idle";
            Rig.Play(clip, 0.25f);
            Rig.speed = clip == "idle" ? 1f : clip == "walk" ? Mathf.Clamp(spd / 1.8f, 0.6f, 2.2f) : clip == "trot" ? Mathf.Clamp(spd / 6f, 0.7f, 1.6f) : Mathf.Clamp(spd / 12f, 0.7f, 1.4f);
            if (spd > 0.6f)
            {
                hoofT -= dt * spd;
                if (hoofT <= 0f) { hoofT = spd > 9f ? 2.2f : 1.4f; AudioManager.At(hoof, Rig.transform.position, Riding ? 0.45f : 0.6f, 0.15f, 2f, 40f); }
            }
            called -= dt;
        }

        static AudioClip MakeHoof()
        {
            int rate = 22050, n = rate / 8; var d = new float[n]; var r = new System.Random(4);
            for (int i = 0; i < n; i++) { float t = i / (float)rate; d[i] = ((float)r.NextDouble() * 2f - 1f) * Mathf.Exp(-t * 60f) * 0.8f + Mathf.Sin(t * 2f * Mathf.PI * 160f) * Mathf.Exp(-t * 40f) * 0.5f; }
            return Synth.Clip("hoof", d, rate);
        }

        static AudioClip MakeWhinny()
        {
            int rate = 22050, n = (int)(rate * 1.1f); var d = new float[n]; float ph = 0f;
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)rate;
                float f = 520f + 380f * Mathf.Sin(t * 3.1f) * Mathf.Exp(-t * 0.8f) + 60f * Mathf.Sin(t * 2f * Mathf.PI * 9f);
                ph += f / rate;
                float env = Mathf.Clamp01(t * 12f) * Mathf.Exp(-t * 2.2f);
                d[i] = env * (0.6f * Mathf.Sin(ph * 2f * Mathf.PI) + 0.25f * Mathf.Sin(ph * 4f * Mathf.PI + 0.4f) + 0.1f * Mathf.Sin(ph * 6f * Mathf.PI));
            }
            return Synth.Clip("whinny", d, rate);
        }
    }
}
