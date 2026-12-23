using System.Collections.Generic;
using UnityEngine;

namespace TheLastCounty
{
    public enum CritterKind { Cow, Hen, Rooster, Crow }

    /// <summary>
    /// Etapa 2: the tame side of the county's fauna. Cows in the pastures of the valley farms, hens and a rooster in the farm yards,
    /// crows on the ground of fields and roadsides. They exist only near the player (like the wild fauna, nothing is saved), keep
    /// hours (hens and crows sleep, the rooster crows at dawn, cows stand at night), and answer to what happens: hens run from feet
    /// and come for corn, cows look up and walk off, crows burst into the air at a step too close or at a shot.
    /// </summary>
    public class FarmDirector : MonoBehaviour
    {
        public static FarmDirector I;
        public static bool AllowInSmoke;
        const float ShowAt = 150f, HideAt = 190f;

        public class Yard
        {
            public string id, owner; public CritterKind kind; public Vector2 c; public float r; public int n; public System.Func<Rng, Vector2> spot;
            public readonly List<Critter> alive = new List<Critter>(); public int lost, lostDay; public StorySpot use;
        }
        /// <summary>Ground the hens have scratched short.</summary>
        public bool Scratched(Vector2 p) { foreach (var y in Yards) if (y.kind == CritterKind.Hen && Vector2.Distance(p, y.c) < y.r) return true; return false; }
        public readonly List<Yard> Yards = new List<Yard>(); public readonly List<Critter> Crows = new List<Critter>(); public readonly Rng rng = new Rng(907);
        float tick = 2f, crowT = 200f, cawAt; public Vector3 feed; public float feedUntil = -1f;

        void Awake() { I = this; }
        void OnDestroy() { if (I == this) I = null; GameEvents.NoiseMade -= Noise; }

        void Start()
        {
            foreach (var id in new[] { "miller", "dawson" })
            {
                var p = WorldMap.PoiById(id); if (p == null) continue; string own = id == "miller" ? "Miller" : "Dawson";
                Yards.Add(new Yard { id = "vacas_" + id, owner = own, kind = CritterKind.Cow, c = p.Local(2f, 32f), r = 26f, n = id == "miller" ? 5 : 4, spot = g => p.Local(g.Range(-23f, 27f), g.Range(23.5f, 41f)) });
                Yards.Add(new Yard { id = "galinhas_" + id, owner = own, kind = CritterKind.Hen, c = p.Local(-5f, 9f), r = 8f, n = 6, spot = g => p.Local(g.Range(-11f, 0f), g.Range(5f, 14f)) });
            }
            Yards.Add(new Yard { id = "galinhas_kowalski", owner = "Kowalski", kind = CritterKind.Hen, c = WorldMap.AshFarmA + new Vector2(8f, 9f), r = 7f, n = 5 });
            Yards.Add(new Yard { id = "galinhas_brennan", owner = "Brennan", kind = CritterKind.Hen, c = WorldMap.AshFarmB + new Vector2(9f, -6f), r = 7f, n = 6 });
            foreach (var y in Yards) if (y.kind == CritterKind.Hen) Coop(y);
            FaunaModel.Get("cow"); FaunaModel.Get("chicken"); FaunaModel.Get("rooster"); FaunaModel.Get("raven"); FarmSounds.Init();
        }

        /// <summary>The nest box of a yard: feed the hens (corn from the bag) and take the day's eggs.</summary>
        void Coop(Yard y)
        {
            Vector2 q = y.c + new Vector2(0.5f, -0.5f) * y.r * 0.8f; for (int i = 0; i < 16; i++) { Vector2 t = y.c + (Vector2)(Quaternion.Euler(0, 0, i * 137f) * Vector2.right) * y.r * (0.25f + 0.045f * i); if (!Physics.CheckSphere(WorldMap.Ground(t, 1.1f), 0.85f, ~0, QueryTriggerInteraction.Ignore)) { q = t; break; } }
            var k = Props.Standalone("Ninhos_" + y.owner, transform, q, 25f); for (int i = 0; i < 3; i++) { float x = (i - 1) * 0.42f; k.Box(WM.Hay, new Vector3(x, 0.55f, 0.02f), new Vector3(0.36f, 0.08f, 0.34f), false); }
            foreach (float x in new[] { -0.64f, -0.21f, 0.21f, 0.64f }) k.Box(WM.Plank, new Vector3(x, 0.72f, 0f), new Vector3(0.03f, 0.42f, 0.44f), false); k.Box(WM.Plank, new Vector3(0, 0.49f, 0f), new Vector3(1.32f, 0.03f, 0.46f)); k.Box(WM.Plank, new Vector3(0, 0.95f, -0.02f), new Vector3(1.42f, 0.03f, 0.62f), true, 0f, -14f); k.Box(WM.Plank, new Vector3(0, 0.7f, 0.22f), new Vector3(1.3f, 0.44f, 0.025f), false);
            foreach (float x in new[] { -0.6f, 0.6f }) foreach (float z in new[] { -0.17f, 0.17f }) k.Box(WM.Wood, new Vector3(x, 0.24f, z), new Vector3(0.05f, 0.48f, 0.05f), false); k.Finish();
            y.use = StorySpot.Create(k.root, k.World(new Vector3(0f, 0.7f, -0.3f)), "Galinhas dos " + y.owner, 1.3f, () => !LC.CampaignBusy(LC.PPos, 20f), () => Coops(y));
        }

        void Coops(Yard y)
        {
            string key = "ovos_" + y.id; bool eggs = GameEvents.Count(key) != LC.Day; int corn = Needs.Count(Food.CornBait.id); var o = new List<(string, System.Action)>();
            if (corn > 0) o.Add(("Jogar milho  (tem " + corn + ")", () =>
            {
                Needs.Remove(Food.CornBait.id, 1); feed = LC.PPos + LC.P.transform.forward * 1.6f; feedUntil = Time.time + 25f; FX.Smoke(feed + Vector3.up * 0.5f, Vector3.down, 3, new Color(0.9f, 0.75f, 0.3f, 0.4f), 0.12f);
                if (GameEvents.Count("milho_dia_" + y.id) != LC.Day) { LC.SetCount("milho_dia_" + y.id, LC.Day); Reputation.Change(1, "tratou das galinhas dos " + y.owner); }
            }
            ));
            if (eggs) o.Add(("Recolher os ovos", () => { LC.SetCount(key, LC.Day); int n = rng.Range(2, 5); Needs.Add(Food.Egg.id, n); LC.Note("+" + n + " ovos"); AudioManager.UI(SoundBank.I?.Pickup, 0.5f); SaveSystem.RequestAutosave(); }));
            o.Add(("Deixar as galinhas em paz", () => { }));
            LC.Choose("Galinheiro dos " + y.owner, eggs ? "Três ninhos com palha. Há ovos frescos — \"quem trata das galinhas pode levar\", diz a tabuleta." : "Ninhos vazios. As galinhas já fizeram a parte delas hoje.", o.ToArray());
        }

        public static bool Running
        {
            get { if (SmokeTest.Requested && !AllowInSmoke) return false; var g = GameManager.I; return g != null && PlayerController.I != null && g.State == GameState.Playing; }
        }

        static bool Awake(CritterKind k) { float h = LC.Hour; return k == CritterKind.Cow || (h > 5.2f && h < 20.2f); }

        void Update()
        {
            tick -= Time.deltaTime; if (tick > 0f) return; tick = 1f; GameEvents.NoiseMade -= Noise; GameEvents.NoiseMade += Noise;
            Vector3 pp = FaunaDirector.PlayerPos; bool run = Running;
            foreach (var y in Yards)
            {
                y.alive.RemoveAll(a => a == null); float d = Vector2.Distance(LC.V2(pp), y.c);
                if (y.lostDay != LC.Day) { y.lost = 0; y.lostDay = LC.Day; }
                if (!run || d > HideAt || !Awake(y.kind)) { for (int i = y.alive.Count - 1; i >= 0; i--) if (!run || d > HideAt || !LC.Visible(y.alive[i].transform.position, 90f)) { Destroy(y.alive[i].gameObject); y.alive.RemoveAt(i); } continue; }
                if (d > ShowAt) continue; int want = y.n - y.lost;
                for (int i = y.alive.Count; i < want; i++)
                {
                    if (!Spot(y, out Vector3 at) || (d < 60f && LC.Visible(at, 70f))) continue;
                    var a = Critter.Create(transform, y.kind == CritterKind.Hen && i == 0 ? CritterKind.Rooster : y.kind, at, rng.Range(0f, 360f), y); if (a == null) break; y.alive.Add(a);
                }
            }
            CrowTick(pp, run);
        }

        public bool Spot(Yard y, out Vector3 at)
        {
            bool cow = y.kind == CritterKind.Cow;
            for (int i = 0; i < 24; i++)
            {
                Vector2 q = y.spot != null ? y.spot(rng) : y.c + rng.InsideCircle(y.r); at = WorldMap.Ground(q); bool near = false;
                if (cow) foreach (var o in y.alive) if (o != null && LC.Flat(o.transform.position, at) < 3f) near = true;   // room for a whole cow: nose to tail and beside the others
                if (!near && !Physics.CheckSphere(at + Vector3.up * (cow ? 1.75f : 0.5f), cow ? 1.35f : 0.25f, LC.SightMask, QueryTriggerInteraction.Ignore)) return true;
            }
            at = Vector3.zero; return false;
        }

        // ---- crows: a small flock once in a long while (five to twelve minutes), by day, in the fields and the woods, never in the towns

        /// <summary>One voice for the whole flock, now and then and only close by: seven crows cawing on their own clocks, heard from 90 to 140 m, covered everything else.</summary>
        public void Caw(Vector3 at, bool alarm) { if (Time.time < cawAt - (alarm ? 22f : 0f)) return; cawAt = Time.time + rng.Range(28f, 60f); FarmSounds.Play(FarmSounds.Caw, at, alarm ? 0.26f : 0.18f, rng.Range(0.9f, 1.08f), alarm ? 42f : 34f); }

        void CrowTick(Vector3 pp, bool run)
        {
            Crows.RemoveAll(c => c == null); for (int i = Crows.Count - 1; i >= 0; i--) { float d = LC.Flat(Crows[i].transform.position, pp); if (!run || d > 170f || (!Awake(CritterKind.Crow) && d > 60f)) { Destroy(Crows[i].gameObject); Crows.RemoveAt(i); } }
            if (!run || Crows.Count > 0 || !Awake(CritterKind.Crow)) return; crowT -= 1f; if (crowT > 0f || LC.P == null || LC.P.IsIndoors || LC.InTown(pp) || LC.AreaOf(pp) == CountyArea.Ashford) return; crowT = Flock(pp, 42f, 80f, rng.Range(3, 6), false) ? rng.Range(320f, 700f) : 30f;
        }

        public bool Flock(Vector3 near, float a, float b, int n, bool force)
        {
            for (int i = 0; i < 20; i++)
            {
                Vector2 q = LC.V2(near) + (Vector2)(Quaternion.Euler(0, 0, rng.Range(0f, 360f)) * Vector2.right) * rng.Range(a, b); if (!FaunaDirector.Walkable(q, false) || WorldMap.ForestDensity(q.x, q.y) > 0.35f) continue; Vector3 w = WorldMap.Ground(q); if (!force && (Critter.Blocked(w, 1.2f) || LC.Visible(w, 120f))) continue;
                var y = new Yard { id = "corvos", kind = CritterKind.Crow, c = q, r = 3.2f };
                for (int k = 0; k < n; k++) { Vector3 at = WorldMap.Ground(q + rng.InsideCircle(3.2f)); if (Critter.Blocked(at, 0.4f)) continue; var c = Critter.Create(transform, CritterKind.Crow, at, rng.Range(0f, 360f), y); if (c == null) return false; Crows.Add(c); y.alive.Add(c); }
                return Crows.Count > 0;
            }
            return false;
        }

        void Noise(Vector3 pos, float radius)
        {
            foreach (var c in Crows) if (c != null) c.Heard(pos, radius); foreach (var y in Yards) foreach (var a in y.alive) if (a != null) a.Heard(pos, radius);
        }

        public static void Lost(Critter c)
        {
            if (c.kind == CritterKind.Crow || c.yard == null) return; c.yard.lost++; GameEvents.Add("animais_fazenda_mortos");
            Reputation.Change(c.kind == CritterKind.Cow ? -6 : -2, "matou " + (c.kind == CritterKind.Cow ? "uma vaca" : "uma galinha") + (string.IsNullOrEmpty(c.yard.owner) ? "" : " dos " + c.yard.owner));
        }
    }

    /// <summary>One tame animal: a small state machine over the baked clips, walking on the ground height within its yard.</summary>
    public class Critter : MonoBehaviour, IDamageable
    {
        enum St { Idle, Eat, Walk, Alert, Run, Fly, Glide, Dead }
        public CritterKind kind; public FarmDirector.Yard yard; public FaunaRig rig; St st; float t, dur, yaw, wantYaw, sp, wantSp, hp, think, soundT, pitchT, scale = 1f; Vector3 goal, from; readonly Rng rng = new Rng(Random.Range(1, 99999));
        // flight
        Vector3 vel, centre; float height, circle, flyT, flap; bool landing; Transform model;
        /// <summary>Led by someone (the loose cow of a road occurrence): walks to this point, whatever is near.</summary>
        public Vector3? lead; public System.Action onLed;
        public bool Flying => st == St.Fly || st == St.Glide; public bool Dead => st == St.Dead; public string State => st.ToString(); bool Bird => kind != CritterKind.Cow; bool Fowl => kind == CritterKind.Hen || kind == CritterKind.Rooster;

        public static bool Blocked(Vector3 at, float r) => Physics.CheckSphere(at + Vector3.up * (r + 0.25f), r, LC.SightMask, QueryTriggerInteraction.Ignore);

        public static readonly List<Critter> Cows = new List<Critter>();
        void OnDestroy() { Cows.Remove(this); }
        public static Critter Create(Transform parent, CritterKind k, Vector3 pos, float yaw, FarmDirector.Yard y)
        {
            var m = FaunaModel.Get(k == CritterKind.Cow ? "cow" : k == CritterKind.Hen ? "chicken" : k == CritterKind.Rooster ? "rooster" : "raven"); if (m == null) return null;
            var rig = m.Spawn(parent, k == CritterKind.Cow ? "Vaca" : k == CritterKind.Hen ? "Galinha" : k == CritterKind.Rooster ? "Galo" : "Corvo"); var c = rig.gameObject.AddComponent<Critter>(); c.kind = k; if (k == CritterKind.Cow) Cows.Add(c); c.yard = y; c.rig = rig; c.yaw = c.wantYaw = yaw; c.model = rig.transform.GetChild(0);
            rig.transform.SetPositionAndRotation(pos, Quaternion.Euler(0f, yaw, 0f)); c.scale = c.rng.Range(0.93f, 1.06f) * (k == CritterKind.Crow ? 1.25f : 1f); rig.transform.localScale = Vector3.one * c.scale;
            c.gameObject.layer = EnemyBase.EnemyLayer; var rb = c.gameObject.AddComponent<Rigidbody>(); rb.isKinematic = true; rb.useGravity = false;
            if (k == CritterKind.Cow) { c.hp = 160f; var b = c.gameObject.AddComponent<BoxCollider>(); b.center = new Vector3(0f, 0.95f, 0f); b.size = new Vector3(0.62f, 0.85f, 2f); var solid = new GameObject("Corpo"); solid.transform.SetParent(c.transform, false); var cc = solid.AddComponent<CapsuleCollider>(); cc.direction = 2; cc.center = new Vector3(0f, 0.8f, 0.1f); cc.radius = 0.36f; cc.height = 2.1f; }
            else { c.hp = 8f; var b = c.gameObject.AddComponent<SphereCollider>(); b.center = new Vector3(0f, 0.22f, 0f); b.radius = 0.17f; }
            c.gameObject.AddComponent<Hitbox>().surface = Surface.Flesh; c.soundT = c.rng.Range(3f, 25f); c.Calm(); c.t = c.rng.Range(0f, c.dur * 0.7f); return c;
        }

        void Go(St s, float d) { st = s; t = 0f; dur = d; }

        void Calm()
        {
            float r = rng.Range(0f, 1f); bool night = LC.Night; wantSp = 0f;
            if (kind == CritterKind.Cow) { if (r < (night ? 0.15f : 0.55f)) { Go(St.Eat, rng.Range(14f, 34f)); rig.Play("graze", 0.9f, false, true); } else if (r < (night ? 0.95f : 0.8f)) { Go(St.Idle, rng.Range(8f, 18f)); rig.Play("idle", 0.8f, false, true); } else Stroll(); }
            else if (Fowl) { if (r < 0.5f) { Go(St.Eat, rng.Range(2.5f, 7f)); rig.Play("peck", 0.2f, false, true); } else if (r < 0.68f) { Go(St.Idle, rng.Range(1.5f, 5f)); rig.Play("idle", 0.25f, false, true); } else Stroll(); }
            else { rig.Play("stand", 0.2f); if (r < 0.6f) Go(St.Eat, rng.Range(1.5f, 4f)); else if (r < 0.8f) Go(St.Idle, rng.Range(1f, 4f)); else Stroll(); }
        }

        void Stroll()
        {
            Vector3 g = transform.position; var f = FarmDirector.I;
            if (yard != null && f != null && !f.Spot(yard, out g)) g = transform.position; Vector3 d = g - transform.position; d.y = 0f; float max = kind == CritterKind.Cow ? 14f : Fowl ? 5f : 1.6f; if (d.magnitude > max && LC.Flat(transform.position, new Vector3(yard.c.x, 0f, yard.c.y)) < yard.r) g = transform.position + d.normalized * max;
            goal = g; Go(St.Walk, kind == CritterKind.Cow ? 25f : 7f); if (kind != CritterKind.Crow) rig.Play("walk", 0.3f);
        }

        public void Heard(Vector3 pos, float radius)
        {
            if (Dead || lead.HasValue) return; float d = LC.Flat(pos, transform.position); if (d > radius * 1.4f) return;
            if (kind == CritterKind.Crow) { if (!Flying) TakeOff(pos); } else if (radius > 30f || d < 8f) Bolt(pos, kind == CritterKind.Cow ? rng.Range(3f, 6f) : rng.Range(1.5f, 3f));
        }

        void Bolt(Vector3 threat, float d) { if (Dead) return; bool was = st == St.Run; from = threat; Go(St.Run, d); rig.Play(kind == CritterKind.Cow ? "run" : "walk", 0.15f); if (!was && Fowl) FarmSounds.Play(FarmSounds.Squawk, transform.position, 0.5f, rng.Range(0.92f, 1.1f), 35f); }

        public void TakeDamage(DamageInfo i)
        {
            if (Dead) return; hp -= i.amount; Vector3 src = i.source != null ? i.source.transform.position : transform.position - i.direction * 5f;
            if (hp > 0f) { FarmSounds.Play(FarmSounds.Moo, transform.position, 0.9f, 1.25f, 90f); Bolt(src, 8f); return; }
            bool air = Flying; Go(St.Dead, 0f); sp = wantSp = 0f; if (Bird) { FX.Smoke(transform.position + Vector3.up * 0.2f, Vector3.up * 0.6f, 5, kind == CritterKind.Crow ? new Color(0.05f, 0.05f, 0.06f, 0.6f) : new Color(0.55f, 0.3f, 0.15f, 0.6f), 0.18f); FarmSounds.Play(FarmSounds.Squawk, transform.position, 0.6f, 1.2f, 40f); }
            if (rig.Has("die")) rig.Play("die", 0.1f, true); else if (!air) model.localRotation = Quaternion.Euler(0f, 0f, 95f); foreach (var c in GetComponentsInChildren<Collider>()) Destroy(c); FarmDirector.Lost(this); Destroy(gameObject, 90f);
            if (kind == CritterKind.Crow) foreach (var o in FarmDirector.I.Crows) if (o != null && o != this && !o.Flying) o.TakeOff(src);
        }

        void Update()
        {
            float dt = Time.deltaTime; if (dt <= 0f) return; t += dt;
            if (Dead) { Fall(dt); return; }
            if (Flying) { Fly(dt); return; }
            think -= dt; if (think <= 0f) { think = 0.25f; Think(); }
            Step(dt); Voice(dt);
        }

        void Think()
        {
            var p = LC.P; Vector3 pp = FaunaDirector.PlayerPos; float d = p != null ? Vector3.Distance(pp, transform.position) : 999f; bool car = p != null && p.InVehicle, fast = p != null && (car || p.IsSprinting || p.Mounted), low = p != null && p.IsCrouching; var fd = FarmDirector.I;
            if (lead.HasValue)
            {
                Vector3 to = lead.Value - transform.position; to.y = 0f; if (to.magnitude < 1.6f) { lead = null; var a = onLed; onLed = null; a?.Invoke(); Calm(); return; }
                if (st != St.Walk) { Go(St.Walk, 99f); rig.Play("walk", 0.3f); } goal = lead.Value; t = 0f; wantYaw = LC.Yaw(LC.V2(to)); wantSp = 1.35f; return;
            }
            if (kind == CritterKind.Crow) { if (d < (car ? 24f : fast ? 14f : low ? 5f : 9.5f)) { TakeOff(pp); foreach (var o in fd.Crows) if (o != null && o != this && !o.Flying && !o.Dead) o.Invoke(nameof(Follow), rng.Range(0.05f, 0.8f)); return; } }
            else if (Fowl)
            {
                bool feeding = fd != null && Time.time < fd.feedUntil && LC.Flat(fd.feed, transform.position) < 25f;
                if (st != St.Run && !feeding && d < (fast ? 4.2f : low ? 1.1f : 2f)) { Bolt(pp, rng.Range(1f, 2.2f)); return; }
                if (feeding && st != St.Run)
                {
                    float f = LC.Flat(fd.feed, transform.position); if (f > 0.9f) { goal = fd.feed + new Vector3(Mathf.Sin(GetInstanceID()), 0f, Mathf.Cos(GetInstanceID())) * 0.6f; if (st != St.Walk) Go(St.Walk, 9f); rig.Play("walk", 0.15f); hurry = true; if (LC.Flat(goal, transform.position) < 0.3f) goto eat; goto move; }
                    eat: if (st != St.Eat) { Go(St.Eat, 5f); rig.Play("peck", 0.15f, false, true); wantSp = 0f; } return;
                }
            }
            else if (st != St.Run && st != St.Alert && d < (car ? 16f : fast ? 9f : 5.5f)) { from = pp; Go(St.Alert, rng.Range(2.5f, 5f)); rig.Play("alert", 0.5f); }
            hurry = false;
            move:
            switch (st)
            {
                case St.Alert:
                    wantSp = 0f; wantYaw = LC.Yaw(LC.V2(pp - transform.position)); if (Mathf.Abs(Mathf.DeltaAngle(yaw, wantYaw)) < 70f) wantYaw = yaw;
                    if (d < (fast ? 5f : 2f)) Bolt(pp, rng.Range(2f, 3.5f)); else if (t > dur) { if (d < 4f) Stroll(); else Calm(); } break;
                case St.Run:
                    wantYaw = LC.Yaw(LC.V2(transform.position - from)) + Mathf.Sin(t * 2.3f + GetInstanceID()) * 30f; wantSp = kind == CritterKind.Cow ? 4.6f : 2.9f;
                    if (yard != null && kind == CritterKind.Cow && LC.Flat(transform.position, new Vector3(yard.c.x, 0f, yard.c.y)) > yard.r * 0.8f) wantYaw = LC.Yaw(yard.c - LC.V2(transform.position)); if (t > dur) Calm(); break;
                case St.Walk:
                    Vector3 to = goal - transform.position; to.y = 0f; if (to.magnitude < (kind == CritterKind.Cow ? 1.2f : 0.25f) || t > dur) { Calm(); break; } wantYaw = LC.Yaw(LC.V2(to)); wantSp = kind == CritterKind.Cow ? 0.95f : Fowl ? (hurry ? 2.1f : 0.5f) : 0.7f; break;
                default: wantSp = 0f; if (t > dur) Calm(); break;
            }
        }
        bool hurry; void Follow() { if (!Dead && !Flying) TakeOff(LC.PPos); }

        void Step(float dt)
        {
            sp = Mathf.MoveTowards(sp, wantSp, dt * (kind == CritterKind.Cow ? 2.2f : 6f)); yaw = Mathf.MoveTowardsAngle(yaw, wantYaw, dt * (kind == CritterKind.Cow ? (st == St.Run ? 110f : 48f) : 320f) * (kind == CritterKind.Cow ? Mathf.Clamp01(sp * 1.3f + 0.1f) : 1f)); Vector3 pos = transform.position;
            if (sp > 0.02f)
            {
                Vector3 f = Quaternion.Euler(0f, yaw, 0f) * Vector3.forward; float ahead = kind == CritterKind.Cow ? 1.5f : 0.35f, rad = kind == CritterKind.Cow ? 0.4f : 0.12f; Vector3 o = pos + Vector3.up * (kind == CritterKind.Cow ? 0.95f : 0.28f) + f * (kind == CritterKind.Cow ? 0.75f : 0f);
                if (!lead.HasValue && Physics.SphereCast(o, rad, f, out var h, ahead, LC.SightMask, QueryTriggerInteraction.Ignore) && !h.collider.transform.IsChildOf(transform)) { sp = 0f; if (st == St.Walk) Calm(); else { from = h.point; wantYaw = yaw + (rng.Range(0f, 1f) < 0.5f ? 110f : -110f); yaw = Mathf.MoveTowardsAngle(yaw, wantYaw, dt * 220f); } }
                else pos += f * sp * dt;
            }
            if (kind == CritterKind.Crow)
            {
                // the rig only has a standing pose: hops while it moves, and bows to peck
                float hop = sp > 0.1f ? Mathf.Abs(Mathf.Sin(t * 9f)) * 0.07f : 0f, bow = st == St.Eat ? Mathf.Max(0f, Mathf.Sin(t * 3.4f)) * 46f : 0f; model.localRotation = Quaternion.Lerp(model.localRotation, Quaternion.Euler(bow, st == St.Idle ? Mathf.Sin(t * 1.7f) * 14f : 0f, 0f), dt * 16f); model.localPosition = Vector3.up * hop;
            }
            pos.y = WorldMap.GroundHeight(pos.x, pos.z); float tilt = 0f; if (kind == CritterKind.Cow) { Vector3 f = Quaternion.Euler(0f, yaw, 0f) * Vector3.forward * 0.8f; tilt = Mathf.Atan2(WorldMap.GroundHeight(pos.x - f.x, pos.z - f.z) - WorldMap.GroundHeight(pos.x + f.x, pos.z + f.z), 1.6f) * Mathf.Rad2Deg; pitchT = Mathf.Lerp(pitchT, tilt, dt * 4f); }
            transform.SetPositionAndRotation(pos, Quaternion.Euler(pitchT, yaw, 0f)); if (st == St.Walk || st == St.Run) rig.speed = kind == CritterKind.Cow ? (st == St.Run ? Mathf.Clamp(sp / 4.6f, 0.6f, 1.2f) : Mathf.Clamp(sp / 0.95f, 0.5f, 1.5f)) : Mathf.Clamp(sp / 0.42f, 0.5f, kind == CritterKind.Rooster ? 3f : 5f); else rig.speed = 1f;
        }

        void Voice(float dt)
        {
            soundT -= dt; if (soundT > 0f) return; float h = LC.Hour;
            if (kind == CritterKind.Cow) { soundT = rng.Range(28f, 95f); FarmSounds.Play(FarmSounds.Moo, transform.position + Vector3.up, 0.75f, rng.Range(0.86f, 1.08f), 120f); }
            else if (kind == CritterKind.Hen) { soundT = rng.Range(4f, 15f); FarmSounds.Play(FarmSounds.Cluck, transform.position, 0.3f, rng.Range(0.9f, 1.15f), 22f); }
            else if (kind == CritterKind.Rooster) { bool dawn = h > 5f && h < 8.2f; soundT = dawn ? rng.Range(14f, 38f) : rng.Range(80f, 200f); if (st != St.Run) { Go(St.Idle, 3f); wantSp = 0f; rig.Play("crow", 0.2f, true); FarmSounds.Play(FarmSounds.Crow, transform.position + Vector3.up * 0.4f, 0.85f, rng.Range(0.95f, 1.05f), 160f); } }
            else { soundT = rng.Range(9f, 30f); FarmDirector.I?.Caw(transform.position + Vector3.up * 0.3f, false); }
        }

        // ---- flight

        public void TakeOff(Vector3 threat)
        {
            if (kind != CritterKind.Crow || Dead) return; Vector3 a = transform.position - threat; a.y = 0f; if (a.sqrMagnitude < 0.01f) a = transform.forward; a = Quaternion.Euler(0f, rng.Range(-40f, 40f), 0f) * a.normalized; vel = a * 3.4f + Vector3.up * 3.6f; centre = transform.position + a * rng.Range(26f, 42f); height = rng.Range(12f, 21f); circle = rng.Range(9f, 18f) * (rng.Range(0f, 1f) < 0.5f ? 1f : -1f); flyT = rng.Range(16f, 40f); landing = false; Go(St.Fly, 0f); rig.Play("fly", 0.12f); rig.speed = 1.5f; model.localRotation = Quaternion.identity; model.localPosition = Vector3.zero;
            FarmDirector.I?.Caw(transform.position + Vector3.up, true); FarmSounds.Play(FarmSounds.Wings, transform.position, 0.22f, rng.Range(0.9f, 1.15f), 18f);
        }

        void Fly(float dt)
        {
            Vector3 pos = transform.position, want; float gy = WorldMap.GroundHeight(pos.x, pos.z);
            if (!landing && t > flyT)
            {
                // somewhere else to land, away from the player; if there is none, off over the trees
                for (int i = 0; i < 6 && !landing; i++) { Vector2 q = LC.V2(centre) + rng.InsideCircle(45f); Vector3 w = WorldMap.Ground(q); if (FaunaDirector.Walkable(q, false) && WorldMap.ForestDensity(q.x, q.y) < 0.35f && LC.Flat(w, LC.PPos) > 22f && !Blocked(w, 0.5f)) { goal = w; landing = true; if (yard != null) yard.c = q; } } if (!landing) flyT = t + 8f;
            }
            if (landing) { Vector3 to = goal - pos; float d = LC.Flat(goal, pos); want = new Vector3(to.x, 0f, to.z).normalized * Mathf.Lerp(1.4f, 8.5f, Mathf.Clamp01(d / 14f)); want.y = Mathf.Clamp((goal.y + Mathf.Min(14f, d * 0.55f) - pos.y) * 1.3f, -4f, 3f); if (d < 0.7f && pos.y - goal.y < 0.5f) { transform.position = goal; vel = Vector3.zero; pitchT = 0f; sp = 0f; yaw = wantYaw = transform.eulerAngles.y; Calm(); return; } }
            else
            {
                Vector3 r = pos - centre; r.y = 0f; float R = Mathf.Abs(circle), d = Mathf.Max(0.1f, r.magnitude); Vector3 tan = Vector3.Cross(Vector3.up, r / d) * Mathf.Sign(circle); want = (tan - r / d * Mathf.Clamp((d - R) / R, -1f, 1.4f)).normalized * 8.5f; want.y = Mathf.Clamp((gy + height - pos.y) * 0.8f, -2f, 3.6f); soundT -= dt; if (soundT < 0f) { soundT = rng.Range(5f, 16f); FarmDirector.I?.Caw(pos, false); }
            }
            vel = Vector3.Lerp(vel, want, 1f - Mathf.Exp(-dt * 1.7f)); pos += vel * dt; if (!landing) pos.y = Mathf.Max(pos.y, gy + 0.3f); Vector3 flat = new Vector3(vel.x, 0f, vel.z); float ny = flat.sqrMagnitude > 0.05f ? LC.Yaw(LC.V2(flat)) : yaw, bank = Mathf.Clamp(-Mathf.DeltaAngle(yaw, ny) / Mathf.Max(dt, 0.001f) * 0.45f, -38f, 38f); yaw = Mathf.LerpAngle(yaw, ny, 1f - Mathf.Exp(-dt * 6f)); flap = Mathf.Lerp(flap, bank, dt * 4f); pitchT = Mathf.Lerp(pitchT, -Mathf.Atan2(vel.y, Mathf.Max(1f, flat.magnitude)) * Mathf.Rad2Deg * 0.6f, dt * 5f);
            transform.SetPositionAndRotation(pos, Quaternion.Euler(pitchT, yaw, flap)); rig.speed = Mathf.Lerp(rig.speed, landing && LC.Flat(goal, pos) < 5f ? 2f : vel.y > 0.6f ? 1.6f : 0.95f, dt * 3f);
        }

        void Fall(float dt) { Vector3 p = transform.position; float g = WorldMap.GroundHeight(p.x, p.z); if (p.y <= g + 0.02f) return; vel += Vector3.down * 9.8f * dt; vel.x *= 0.99f; vel.z *= 0.99f; p += vel * dt; transform.Rotate(0f, 0f, 420f * dt); if (p.y <= g) { p.y = g; transform.rotation = Quaternion.Euler(0f, yaw, 90f); p.y += 0.08f; } transform.position = p; if (p.y <= g + 0.09f) { enabled = false; } }
    }

    /// <summary>Voices of the farm, synthesised: a buzzing source through moving formants.</summary>
    public static class FarmSounds
    {
        public static AudioClip[] Moo, Cluck, Crow, Caw, Squawk, Wings; const int R = 22050;
        public static void Play(AudioClip[] c, Vector3 at, float vol, float pitch, float max) { if (c == null || c.Length == 0 || AudioManager.I == null || (LC.PPos - at).sqrMagnitude > max * max) return; AudioManager.I.PlayAt(c[Random.Range(0, c.Length)], at, vol, pitch, Mathf.Max(1.5f, max * 0.06f), max); }

        /// <summary>f0(t), loudness(t), formants (Hz, width, gain) scaled by open(t), breath.</summary>
        static AudioClip Voice(string n, float sec, System.Func<float, float> f0, System.Func<float, float> amp, System.Func<float, float> open, float[] form, float breath, float rough, int seed)
        {
            var d = Synth.Buf(sec, R); var r = new System.Random(seed); int k = form.Length / 3; var b = new Biquad[k]; for (int i = 0; i < k; i++) b[i] = Biquad.BP(form[i * 3], form[i * 3 + 1], R); float ph = 0f, jit = 0f;
            for (int i = 0; i < d.Length; i++)
            {
                float t = i / (float)R; jit += (Synth.Noise(r) - jit) * 0.02f; ph += f0(t) * (1f + jit * rough) / R; float src = Synth.Saw(ph) * (1f + rough * 0.6f * Mathf.Sin(ph * Mathf.PI)) + Synth.Noise(r) * breath, o = open(t); if (i % 64 == 0) for (int q = 0; q < k; q++) b[q].SetBP(form[q * 3] * o, form[q * 3 + 1], R);
                float y = 0f; for (int q = 0; q < k; q++) y += b[q].Process(src) * form[q * 3 + 2]; d[i] = y * amp(t);
            }
            Synth.SoftClip(d, 1.4f); Synth.FadeOut(d, 0.03f, R); return Synth.Clip(n, d, R, 0.8f);
        }
        static float Env(float t, float a, float len, float rel) => Mathf.Clamp01(t / a) * Mathf.Clamp01((len - t) / rel);

        public static void Init()
        {
            if (Moo != null) return; Moo = new AudioClip[3]; Cluck = new AudioClip[3]; Crow = new AudioClip[1]; Caw = new AudioClip[3]; Squawk = new AudioClip[2]; Wings = new AudioClip[1];
            for (int v = 0; v < 3; v++)
            {
                float L = 1.5f + v * 0.35f, bf = 118f + v * 14f; int s = v; Moo[v] = Voice("vaca" + v, L, t => bf * (0.82f + 0.36f * Mathf.Sin(Mathf.Clamp01(t / L) * Mathf.PI * 0.85f)), t => Env(t, 0.16f, L, 0.45f), t => Mathf.Lerp(0.62f, 1.05f, Mathf.SmoothStep(0f, 1f, t / (L * 0.4f))), new[] { 290f, 3.2f, 1f, 760f, 4f, 0.75f, 2150f, 6f, 0.22f }, 0.12f, 0.5f, 11 + s);
                var c = Synth.Buf(0.95f, R); int n = 3 + v; for (int i = 0; i < n; i++) { float f = 470f + 60f * Mathf.Sin(i * 2.1f + v), len = i == n - 1 && v == 2 ? 0.3f : 0.075f; int at = (int)(R * (0.02f + i * 0.17f)); float ph = 0f; for (int k = 0; k < len * R && at + k < c.Length; k++) { float t = k / (float)R, u = t / len; ph += f * (0.8f + 0.5f * Mathf.Sin(u * Mathf.PI)) / R; c[at + k] += (Synth.Saw(ph) * 0.5f + Mathf.Sin(ph * 4f * Mathf.PI) * 0.5f) * Mathf.Pow(Mathf.Sin(u * Mathf.PI), 1.5f); } } var lp = Biquad.BP(1150f, 1.1f, R); for (int i = 0; i < c.Length; i++) c[i] = lp.Process(c[i]); Cluck[v] = Synth.Clip("galinha" + v, c, R, 0.6f);
                float cl = 0.36f + 0.06f * v, cb = 395f + 25f * v; int reps = v == 1 ? 3 : 2; float per = cl + 0.16f; Caw[v] = Voice("corvo" + v, per * reps, t => { float u = (t % per) / cl; return cb * (1.12f - 0.3f * u); }, t => { float u = t % per; return u < cl ? Env(u, 0.03f, cl, 0.14f) : 0f; }, t => 1.12f - 0.25f * (t % per) / cl, new[] { 1150f, 2.6f, 1f, 1750f, 3.2f, 0.8f, 3100f, 4f, 0.3f }, 0.7f, 3.2f, 31 + v);
            }
            for (int v = 0; v < 2; v++) { int s = v; Squawk[v] = Voice("galinha_susto" + v, 0.55f, t => 720f + 260f * Mathf.Sin(t * 23f + s), t => Mathf.Abs(Mathf.Sin(t * (15f + s * 3f))) * Env(t, 0.02f, 0.55f, 0.15f), t => 1f, new[] { 1300f, 2f, 1f, 2600f, 3f, 0.6f }, 0.35f, 1.5f, 51 + v); }
            // co-co-ri-cooo: three short notes and a long falling one
            System.Func<float, float> a = t => t < 0.17f ? Env(t, 0.03f, 0.17f, 0.05f) * 0.6f : t < 0.36f ? Env(t - 0.2f, 0.03f, 0.16f, 0.05f) * 0.75f : t < 0.68f ? Env(t - 0.38f, 0.04f, 0.3f, 0.06f) : t < 1.95f ? Env(t - 0.7f, 0.05f, 1.22f, 0.5f) : 0f; Crow[0] = Voice("galo", 2f, t => t < 0.18f ? 470f : t < 0.37f ? 560f : t < 0.69f ? Mathf.Lerp(700f, 890f, (t - 0.38f) / 0.3f) : Mathf.Lerp(840f, 520f, Mathf.Pow(Mathf.Clamp01((t - 0.7f) / 1.2f), 1.6f)), a, t => t < 0.69f ? 0.95f : 1.08f, new[] { 1050f, 2f, 1f, 1900f, 3f, 0.75f, 3200f, 4f, 0.35f }, 0.18f, 0.8f, 77);
            var w = Synth.Buf(1f, R); var rr = new System.Random(5); for (int i = 0; i < 8; i++) Synth.AddNoiseBurst(w, (int)(R * i * 0.11f), R, 0.6f - i * 0.05f, 30f, 1900f, 180f, rr, 0.02f); Wings[0] = Synth.Clip("asas", w, R, 0.6f);
        }
    }
}
