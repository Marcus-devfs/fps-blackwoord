using UnityEngine;

namespace TheLastCounty
{
    /// <summary>
    /// Living County 2.0: a horse (Quaternius CC0 model, see ASSET_CREDITS). Old Miller sells his mare "Canela" at the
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
        bool placed;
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
            var model = FaunaModel.Get("horse");
            if (model == null) { Debug.LogWarning("[Cavalo] modelo 'horse' ausente"); return; }
            Rig = model.Spawn(transform, "Cavalo_" + Name);
            Vector3 at = home; yaw = homeYaw;
            if (Owned && (GameEvents.Count("cavalo_x") != 0 || GameEvents.Count("cavalo_z") != 0))
                at = LC.G(new Vector2(GameEvents.Count("cavalo_x"), GameEvents.Count("cavalo_z")));
            Rig.transform.SetPositionAndRotation(at, Quaternion.Euler(0f, yaw, 0f));
            Rig.Play("idle", 0.01f, true, true);
            body = Rig.gameObject.AddComponent<BoxCollider>();
            body.center = new Vector3(0f, 1.1f, 0f); body.size = new Vector3(0.7f, 1.3f, 2.0f);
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
                          "\n\n<size=18><color=#9a9284>E no cavalo: montar / seguir / ficar. Montada: B desmonta. A pé: B assobia e ela vem (até 250 m).</color></size>",
                    (gift ? "Aceitar a Canela" : "Comprar por $250", () =>
                    {
                        if (price > 0 && !Economy.Spend(price, "cavalo")) { UIManager.I?.Notify("Dinheiro insuficiente."); return; }
                        GameEvents.SetFlag(Flag); LC.SetCount("cavalo_segue", 0);
                        Persist();
                        AudioManager.At(whinny, Rig.transform.position, 0.8f);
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

        void Mount()
        {
            var p = LC.P; if (p == null || p.InVehicle || p.IsIndoors) return;
            Riding = true;
            p.Mounted = true; p.MountLift = 0.95f; p.MountSpeed = 1.9f;
            body.enabled = false;
            // sit where the horse stands
            Vector3 at = Rig.transform.position;
            p.Teleport(new Vector3(at.x, Ext.StandHeight(at, at.y + 1f), at.z), Rig.transform.eulerAngles.y);
            AudioManager.At(whinny, at, 0.5f);
            GameEvents.Add("cavalo_montadas");
        }

        public void Dismount(bool quiet = false)
        {
            if (!Riding) return;
            Riding = false;
            var p = LC.P;
            if (p != null) { p.Mounted = false; p.MountLift = 0f; p.MountSpeed = 1f; }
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
            bool near = d < 160f || (Owned && FollowMode);
            if (Rig.enabled != near) Rig.enabled = near;
            if (!near) return;
            Vector3 goal = hp; float want = 0f;
            if (Owned && FollowMode && !p.InVehicle)
            {
                if (d > 5f) { goal = pp - p.transform.forward * 3f + p.transform.right * 2f; want = d > 40f ? 12f : d > 14f ? 5.5f : 1.8f; }
                if (d > 260f && !LC.Visible(hp, 150f) && LC.BehindSpot(40f, rng, out var at)) { Rig.transform.position = at; Persist(); }
            }
            else if (!Owned && d > 120f && LC.Flat(hp, home) > 3f && !LC.Visible(hp, 100f)) { Rig.transform.position = home; }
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
            AudioManager.At(whinny, Rig.transform.position, 1f, 0.05f, 6f, 260f);
            LC.Think(d < 10f ? Name + " está do meu lado." : "Assobiei. " + Name + " vem a galope.", 2f);
        }

        void MoveTo(Vector3 goal, float want, float dt)
        {
            var t = Rig.transform;
            Vector3 to = goal - t.position; to.y = 0f;
            float dist = to.magnitude;
            if (dist < 1f) want = 0f;
            speed = Mathf.MoveTowards(speed, want, dt * (want > speed ? 4f : 7f));
            if (speed > 0.05f && dist > 0.01f)
            {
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
                if (stuckT > 5f && !LC.Visible(t.position, 80f) && LC.BehindSpot(12f, rng, out var at)) { t.position = at; stuckT = 0f; best = float.MaxValue; }
            }
            else { best = float.MaxValue; stuckT = 0f; }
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
            speed = Mathf.Lerp(speed, v.magnitude, dt * 6f);
            yaw = Mathf.MoveTowardsAngle(yaw, p.transform.eulerAngles.y, dt * 240f);
            t.SetPositionAndRotation(new Vector3(pp.x, pp.y, pp.z), Quaternion.Euler(0f, yaw, 0f));
            Animate(speed, dt);
        }

        void Animate(float spd, float dt)
        {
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
