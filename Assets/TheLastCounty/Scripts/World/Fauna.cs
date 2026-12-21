using System;
using System.Collections.Generic;
using UnityEngine;

namespace TheLastCounty
{
    public enum Species { Deer, Wolf }

    /// <summary>A stretch of woods where a species lives. Animals are only put there while the player is near.</summary>
    public class FaunaZone
    {
        public string id, name; public Species species; public Vector2 c; public float r; public int cap;
        public float quietUntil;           // after a group is gone, the zone rests a while
        public int alive;                  // animals of this zone in the world now
    }

    /// <summary>
    /// Mundo Livre: the county's wildlife. Deer in clearings and forest edges, wolves in the deep woods, a few named
    /// zones far from the campaign's places. Animals are put in the world out of sight 90-230 m from the player and
    /// taken away beyond 300 m, so nothing is simulated far off: at most 8 deer and 4 wolves at once. They are not
    /// people (no NpcCharacter, no navmesh): a small state machine walks them on the ground height. Shot dead, an
    /// animal becomes a carcass (<see cref="Carcass"/>) with meat and hide for the bag (<see cref="Needs"/>), sold at
    /// the counters that buy them (<see cref="Shops"/>). Nothing here is saved: the woods fill again every session.
    /// </summary>
    public class FaunaDirector : MonoBehaviour
    {
        public static FaunaDirector I;
        /// <summary>Smoke tests run without animals unless a test asks for them.</summary>
        public static bool AllowInSmoke;
        public const int MaxDeer = 8, MaxWolves = 4;
        public const float SpawnMin = 90f, SpawnMax = 230f, DespawnAt = 300f;
        public static event Action<Animal> Killed;

        public readonly List<FaunaZone> Zones = new List<FaunaZone>();
        public readonly List<Animal> Animals = new List<Animal>();
        public int Spawned { get; private set; }
        Transform root;
        readonly Rng rng = new Rng(4411);
        float tick = 3f, howlT = 60f;
        public static AudioClip Snort;

        /// <summary>Campaign places animals keep away from (spawns at least 90 m off).</summary>
        static readonly Vector2[] Keep =
        {
            WorldMap.Cabin, WorldMap.Altar, WorldMap.HunterCabin, WorldMap.Ravine, new Vector2(-40f, 220f), WorldMap.Farm,
            WorldMap.Whitaker, WorldMap.VossEstate, WorldMap.ReedHouse, WorldMap.Sawmill, WorldMap.HollowCreek, WorldMap.Church,
        };

        public static FaunaDirector Create(Transform parent)
        {
            var go = new GameObject("Fauna");
            go.transform.SetParent(parent, false);
            return go.AddComponent<FaunaDirector>();
        }

        void Awake()
        {
            I = this;
            root = transform;
            void Z(string id, string name, Species s, float x, float z, float r, int cap) => Zones.Add(new FaunaZone { id = id, name = name, species = s, c = new Vector2(x, z), r = r, cap = cap });
            Z("cervos_norte", "as clareiras ao norte do Bosque dos Corvos", Species.Deer, 60f, 300f, 60f, 4);
            Z("cervos_lago", "a encosta a leste do lago", Species.Deer, 390f, 215f, 55f, 3);
            Z("lobos_passo", "a mata alta acima do Passo do Corvo", Species.Wolf, 460f, 330f, 50f, 3);
            Z("cervos_ashford", "a mata ao norte de Ashford", Species.Deer, 900f, 300f, 65f, 4);
            Z("lobos_serra", "a serra a leste de Ashford", Species.Wolf, 1120f, 330f, 45f, 3);
            Z("cervos_vale_oeste", "a mata oeste do Vale do Cedro", Species.Deer, -170f, -860f, 75f, 4);
            Z("lobos_vale_oeste", "o grotão a sudoeste do vale", Species.Wolf, -250f, -1080f, 55f, 3);
            Z("cervos_vale_leste", "a mata leste do Vale do Cedro", Species.Deer, 1100f, -700f, 70f, 4);
            Z("lobos_vale_leste", "a encosta funda a sudeste do vale", Species.Wolf, 1110f, -1080f, 50f, 3);
            try { Snort = MakeSnort(); } catch (Exception e) { Debug.LogWarning("[Fauna] som: " + e.Message); }
            // load both models now (a first spawn mid-game would hitch otherwise)
            FaunaModel.Get("deer"); FaunaModel.Get("wolf");
            Debug.Log("[Fauna] " + Zones.Count + " zonas; modelos: cervo=" + (FaunaModel.Get("deer") != null) + " lobo=" + (FaunaModel.Get("wolf") != null));
        }

        void OnDestroy() { if (I == this) I = null; GameEvents.NoiseMade -= OnNoise; }

        public FaunaZone Zone(string id) => Zones.Find(z => z.id == id);

        /// <summary>True while the world should have animals: a story is being played (not the menu, not a smoke test).</summary>
        public static bool Running
        {
            get
            {
                if (SmokeTest.Requested && !AllowInSmoke) return false;
                var gm = GameManager.I; var mm = MissionManager.I;
                return gm != null && mm != null && mm.Started && PlayerController.I != null && gm.State == GameState.Playing;
            }
        }

        public static Vector3 PlayerPos
        {
            get
            {
                var p = PlayerController.I;
                if (p == null) return Vector3.zero;
                return p.InVehicle ? p.InVehicleRef.transform.position : p.transform.position;
            }
        }

        void Update()
        {
            tick -= Time.deltaTime;
            if (tick > 0f) return;
            tick = 1.5f;
            // the event bus is cleared on every new game or load: subscribe again (cheap, and never twice)
            GameEvents.NoiseMade -= OnNoise; GameEvents.NoiseMade += OnNoise;
            Vector3 pp = PlayerPos;
            // take away what is far and unseen (alive or not)
            for (int i = Animals.Count - 1; i >= 0; i--)
            {
                var a = Animals[i];
                if (a == null) { Animals.RemoveAt(i); continue; }
                float d = Vector3.Distance(a.transform.position, pp);
                if (d > DespawnAt || (!Running && d > SpawnMax)) Remove(a);
            }
            if (!Running) return;
            Spawn(pp);
            Howl(pp);
        }

        public void Remove(Animal a)
        {
            if (a == null) return;
            Animals.Remove(a);
            if (a.zone != null)
            {
                a.zone.alive = Mathf.Max(0, a.zone.alive - 1);
                if (a.zone.alive == 0) a.zone.quietUntil = Time.time + (a.Dead ? 420f : 150f);
            }
            Destroy(a.gameObject);
        }

        int Count(Species s) { int n = 0; foreach (var a in Animals) if (a != null && a.species == s && !a.Dead) n++; return n; }

        void Spawn(Vector3 pp)
        {
            var p2 = new Vector2(pp.x, pp.z);
            foreach (var z in Zones)
            {
                if (z.alive > 0 || Time.time < z.quietUntil) continue;
                float dz = Vector2.Distance(z.c, p2);
                if (dz - z.r > SpawnMax - 10f || dz + z.r < SpawnMin) continue;
                bool night = DayNight.I != null && DayNight.I.IsNight;
                int room = (z.species == Species.Deer ? MaxDeer : MaxWolves) - Count(z.species);
                if (room <= 0) continue;
                if (z.species == Species.Wolf && FightNearby(pp)) continue;
                int n;
                if (z.species == Species.Deer) { float r = rng.Value; n = r < 0.35f ? 1 : r < 0.75f ? 2 : 3; if (night) n = Mathf.Max(1, n - 1); }
                else n = night ? (rng.Chance(0.6f) ? 3 : 2) : (rng.Chance(0.55f) ? 1 : 2);
                n = Mathf.Min(n, Mathf.Min(room, z.cap));
                if (!FindSpot(z, pp, out Vector3 at)) { z.quietUntil = Time.time + 20f; continue; }
                SpawnGroup(z, at, n, night);
                return;   // one group per tick
            }
        }

        /// <summary>No wolves while the player is in a gunfight (the story's enemies are about).</summary>
        static bool FightNearby(Vector3 pp)
        {
            foreach (var e in EnemyBase.All) if (e != null && e.IsAlive && (e.transform.position - pp).sqrMagnitude < 200f * 200f) return true;
            return false;
        }

        /// <summary>A spot in the zone, out of the player's sight, on dry walkable ground away from roads and the campaign.</summary>
        public bool FindSpot(FaunaZone z, Vector3 pp, out Vector3 at, bool ignoreSight = false)
        {
            at = Vector3.zero;
            var cam = Camera.main;
            Vector3 fwd = cam != null ? cam.transform.forward : Vector3.forward; fwd.y = 0f; fwd.Normalize();
            for (int k = 0; k < 24; k++)
            {
                Vector2 q = z.c + rng.InsideCircle(z.r);
                Vector3 g = new Vector3(q.x, 0f, q.y);
                Vector3 to = g - pp; to.y = 0f;
                float d = to.magnitude;
                if (!ignoreSight)
                {
                    if (d < SpawnMin || d > SpawnMax) continue;
                    if (d < 170f && Vector3.Dot(fwd, to / d) > 0.35f) continue;   // in front of the player and close: no popping in
                }
                if (!Walkable(q, true)) continue;
                float f = WorldMap.ForestDensity(q.x, q.y);
                bool strict = k < 16;
                if (strict && (z.species == Species.Deer ? f < 0.05f || f > 0.9f : f < 0.15f)) continue;
                at = WorldMap.Ground(q);
                return true;
            }
            return false;
        }

        /// <summary>Dry, inside the map, off the roads, not steep, and (for spawns) away from the campaign's places.</summary>
        public static bool Walkable(Vector2 q, bool spawn)
        {
            if (q.x < WorldMap.PlayMinX + 15f || q.x > WorldMap.PlayMaxX - 15f || q.y < WorldMap.PlayMinZ + 15f || q.y > WorldMap.PlayMaxZ - 15f) return false;
            if (Vector2.Distance(q, WorldMap.Lake) < 62f) return false;
            if (WorldMap.DistanceToRiver(q, out _) < 16f) return false;
            foreach (var pd in WorldMap.Ponds) if (Vector2.Distance(q, pd.c) < pd.r + 6f) return false;
            if (q.y < -560f && WorldMap.DistanceToCreek(q, out _) < 5f) return false;
            if (spawn)
            {
                if (WorldMap.NearestRoad(q, out _) < 12f) return false;
                if (WorldMap.InValley(new Vector3(q.x, 0f, q.y)) && WorldMap.ValleyNearest(q, out _) < 14f) return false;
                foreach (var k in Keep) if (Vector2.Distance(q, k) < 90f) return false;
                float h0 = WorldMap.GroundHeight(q.x, q.y);
                if (Mathf.Abs(WorldMap.GroundHeight(q.x + 2f, q.y) - h0) > 1.3f || Mathf.Abs(WorldMap.GroundHeight(q.x, q.y + 2f) - h0) > 1.3f) return false;
            }
            return true;
        }

        /// <summary>Puts a herd or pack at a spot (z null: not from a zone, e.g. deer on the road; species then says which).</summary>
        public List<Animal> SpawnGroup(FaunaZone z, Vector3 at, int n, bool night, Species species = Species.Deer)
        {
            var list = new List<Animal>();
            Species sp = z != null ? z.species : species;
            var home = new FaunaGroup { home = at, zone = z, bold = sp == Species.Wolf && (night ? rng.Chance(0.85f) : rng.Chance(0.45f)) };
            for (int i = 0; i < n; i++)
            {
                Vector2 off = i == 0 ? Vector2.zero : rng.InsideCircle(6f);
                Vector3 p = WorldMap.Ground(new Vector2(at.x + off.x, at.z + off.y));
                var a = Animal.Create(root, sp, p, rng.Range(0f, 360f), home);
                if (a == null) break;
                a.zone = z; if (z != null) z.alive++;
                Animals.Add(a); list.Add(a); home.members.Add(a);
                Spawned++;
            }
            if (list.Count > 0) Debug.Log("[Fauna] " + list.Count + " " + (sp == Species.Deer ? "cervo(s)" : "lobo(s)") + " em " + (z != null ? z.id : "estrada") + " a " + Vector3.Distance(at, PlayerPos).ToString("0") + " m" + (home.bold ? " (alcateia ousada)" : ""));
            return list;
        }

        void OnNoise(Vector3 pos, float radius)
        {
            foreach (var a in Animals) if (a != null && !a.Dead) a.Heard(pos, radius);
        }

        void Howl(Vector3 pp)
        {
            howlT -= 1.5f;
            if (howlT > 0f) return;
            howlT = rng.Range(45f, 110f);
            if (DayNight.I == null || !DayNight.I.IsNight) return;
            foreach (var a in Animals)
                if (a != null && !a.Dead && a.species == Species.Wolf && !a.Engaged)
                {
                    AudioManager.I?.PlayAt(SoundBank.I?.Howl, a.transform.position + Vector3.up, 0.7f, rng.Range(0.92f, 1.08f), 30f, 450f);
                    return;
                }
        }

        public static void RaiseKilled(Animal a)
        {
            GameEvents.Add(a.species == Species.Deer ? "caca_cervos" : "caca_lobos");
            Killed?.Invoke(a);
        }

        /// <summary>A deer's alarm snort: two short breaths of filtered noise.</summary>
        static AudioClip MakeSnort()
        {
            int sr = Synth.SRLow; var d = new float[(int)(sr * 0.7f)];
            var r = new System.Random(5);
            for (int b = 0; b < 2; b++)
            {
                int s0 = (int)(b * 0.32f * sr);
                var bp = Biquad.BP(b == 0 ? 700f : 560f, 1.6f, sr);
                int len = (int)(sr * 0.24f);
                for (int i = 0; i < len && s0 + i < d.Length; i++)
                {
                    float t = i / (float)sr;
                    float env = Mathf.Min(1f, t * 90f) * Mathf.Exp(-t * 11f);
                    d[s0 + i] += bp.Process(Synth.Noise(r)) * env;
                }
            }
            return Synth.Clip("deer_snort", d, sr, 0.6f);
        }
    }

    /// <summary>A herd or a pack: where it lives, and whether a pack dares to come at the player.</summary>
    public class FaunaGroup
    {
        public Vector3 home; public FaunaZone zone; public bool bold;
        public float calmUntil;   // a pack that gave up stays away a while
        public readonly List<Animal> members = new List<Animal>();
    }

    /// <summary>
    /// One animal. Deer graze, look around and walk about the herd's spot; they look up at whoever comes near and bolt
    /// from closeness, noise and shots. Wolves roam their patch, stop to watch the player and, by day, usually slip away;
    /// a bold pack (mostly at night) comes on and bites, but always gives up past its territory, after ~20 s of chase,
    /// or when hurt. A shot animal dies and becomes a <see cref="Carcass"/>.
    /// </summary>
    public class Animal : MonoBehaviour, IDamageable
    {
        enum St { Idle, Graze, Walk, Alert, Flee, Watch, Stalk, Attack, Retreat, Dead }

        public Species species; public FaunaZone zone; public FaunaGroup group;
        public FaunaRig rig;
        public float health, maxHealth;
        public bool Dead => st == St.Dead;
        /// <summary>Busy with the player (alert, fleeing, watching, attacking).</summary>
        public bool Engaged => st == St.Alert || st == St.Flee || st == St.Watch || st == St.Stalk || st == St.Attack || st == St.Retreat;
        public string State => st.ToString();

        St st = St.Idle;
        float stT, stDur, think, yaw, targetYaw, speed, targetSpeed, pitch, roll;
        Vector3 threat, walkTo; bool hasWalkTo;
        float chaseT, biteCd, hurtCalm, blockedT, obstacleT, sightT;
        bool bitThisSwing;
        bool standGround;          // a timid wolf that holds its ground: bites if the player comes too close
        float chaseLimit = 20f;    // seconds of chase before giving up (shorter for a defensive bite)
        float walkSpeed, runSpeed, turnWalk, turnRun, length;
        CapsuleCollider body;
        readonly System.Random rnd = new System.Random();
        float R(float a, float b) => a + (b - a) * (float)rnd.NextDouble();

        public static Animal Create(Transform parent, Species s, Vector3 pos, float yaw, FaunaGroup g)
        {
            var model = FaunaModel.Get(s == Species.Deer ? "deer" : "wolf");
            if (model == null) return null;
            var rig = model.Spawn(parent, s == Species.Deer ? "Cervo" : "Lobo");
            var go = rig.gameObject;
            go.transform.SetPositionAndRotation(pos, Quaternion.Euler(0f, yaw, 0f));
            var a = go.AddComponent<Animal>();
            a.species = s; a.group = g; a.rig = rig; a.yaw = a.targetYaw = yaw;
            a.Setup();
            return a;
        }

        void Setup()
        {
            bool deer = species == Species.Deer;
            maxHealth = health = deer ? 70f : 80f;
            walkSpeed = deer ? 1.25f : 1.35f; runSpeed = deer ? R(9f, 10.5f) : 7.4f;
            turnWalk = deer ? 80f : 110f; turnRun = deer ? 200f : 260f;
            length = deer ? 1.5f : 1.2f;
            // hit volumes on the enemies' layer: bullets and the interaction ray find them, the trucks (which ignore
            // that layer) and the gang's sight lines pass through
            gameObject.layer = EnemyBase.EnemyLayer;
            var rb = gameObject.AddComponent<Rigidbody>(); rb.isKinematic = true; rb.useGravity = false;
            body = gameObject.AddComponent<CapsuleCollider>();
            body.direction = 2;
            if (deer) { body.radius = 0.3f; body.height = 1.55f; body.center = new Vector3(0f, 0.98f, 0.2f); }
            else { body.radius = 0.26f; body.height = 1.15f; body.center = new Vector3(0f, 0.52f, 0.05f); }
            body.gameObject.AddComponent<Hitbox>().surface = Surface.Flesh;
            // the head follows the animation
            string headName = deer ? "Head" : "b_Head";
            foreach (var b in rig.bones)
                if (b.name == headName)
                {
                    var h = new GameObject("CabecaHit");
                    h.layer = EnemyBase.EnemyLayer;
                    h.transform.SetParent(b, false);
                    h.transform.localPosition = Vector3.zero;
                    var sc = h.AddComponent<SphereCollider>(); sc.radius = deer ? 0.16f : 0.15f;
                    sc.center = b.InverseTransformDirection(transform.forward) * (deer ? 0.08f : 0.1f);
                    var hb = h.AddComponent<Hitbox>(); hb.isHead = true; hb.multiplier = 2.5f; hb.surface = Surface.Flesh;
                    break;
                }
            Begin(deer ? St.Graze : St.Walk, R(3f, 8f));
            rig.Play(deer ? "graze" : "walk", 0.01f, true, true);
            rig.Apply();
        }

        // ------------------------------------------------------------------ senses

        float PlayerDist(out Vector3 pp)
        {
            pp = FaunaDirector.PlayerPos;
            return Vector3.Distance(pp, transform.position);
        }

        /// <summary>How far this animal notices the player (crouching halves it, sprinting or driving widens it).</summary>
        float NoticeRange()
        {
            var p = PlayerController.I;
            float r = species == Species.Deer ? 38f : 45f;
            if (p == null) return r;
            if (p.InVehicle) r *= 1.5f;
            else if (p.IsCrouching) r *= 0.5f;
            else if (p.IsSprinting) r *= 1.3f;
            if (DayNight.I != null && DayNight.I.IsNight) r *= species == Species.Deer ? 0.8f : 1.2f;
            return r;
        }

        public void Heard(Vector3 pos, float radius)
        {
            if (Dead) return;
            float d = Vector3.Distance(pos, transform.position);
            if (d > radius * 1.5f) return;
            if (species == Species.Deer) { Flee(pos, true); return; }
            // wolves: a shot sends a timid pack off; a bold one close by comes on
            bool shot = radius >= 60f;
            if (!shot) { if (st == St.Idle || st == St.Walk || st == St.Graze) Begin(St.Watch, R(6f, 10f)); return; }
            if (group != null && group.bold && d < 30f && hurtCalm <= 0f && Time.time > group.calmUntil) { chaseLimit = 20f; Begin(St.Stalk, 0f); }
            else Flee(pos, true);
        }

        void Flee(Vector3 from, bool tellGroup)
        {
            if (Dead) return;
            threat = from;
            if (st != St.Flee)
            {
                Begin(St.Flee, R(10f, 15f));
                if (species == Species.Deer && FaunaDirector.Snort != null && rnd.NextDouble() < 0.6) AudioManager.I?.PlayAt(FaunaDirector.Snort, transform.position + Vector3.up * 1.3f, 0.6f, R(0.9f, 1.1f), 3f, 70f);
            }
            if (tellGroup && group != null)
                foreach (var m in group.members) if (m != null && m != this && !m.Dead && (m.transform.position - transform.position).sqrMagnitude < 45f * 45f) m.Flee(from, false);
        }

        void Begin(St s, float dur)
        {
            st = s; stT = 0f; stDur = dur; hasWalkTo = false; bitThisSwing = false;
            if (s == St.Stalk || s == St.Attack) { } else chaseT = 0f;
        }

        // ------------------------------------------------------------------ damage

        public void TakeDamage(DamageInfo info)
        {
            if (Dead) return;
            health -= info.amount;
            Vector3 from = info.source != null ? info.source.transform.position : transform.position - info.direction * 10f;
            if (health <= 0f) { Die(info.direction); return; }
            if (species == Species.Deer)
            {
                if (FaunaDirector.Snort != null) AudioManager.I?.PlayAt(FaunaDirector.Snort, transform.position + Vector3.up, 0.8f, 1.35f, 3f, 60f);
                Flee(from, true);
            }
            else
            {
                AudioManager.I?.PlayAt(SoundBank.I?.DogBark, transform.position + Vector3.up * 0.6f, 0.55f, 1.35f, 3f, 70f);
                if (health < maxHealth * 0.55f || group == null || !group.bold) { hurtCalm = 90f; Flee(from, false); }
                else if (st != St.Attack) { chaseLimit = 20f; Begin(St.Stalk, 0f); }
            }
        }

        void Die(Vector3 dir)
        {
            Begin(St.Dead, 0f);
            targetSpeed = 0f; speed = 0f;
            rig.Play("die", 0.12f, true);
            if (species == Species.Wolf) AudioManager.I?.PlayAt(SoundBank.I?.CreaturePain, transform.position + Vector3.up * 0.5f, 0.5f, 0.62f, 3f, 60f);
            // the body lies on the ground: a low capsule
            body.center = new Vector3(0f, species == Species.Deer ? 0.32f : 0.24f, 0f);
            body.radius = species == Species.Deer ? 0.34f : 0.26f;
            foreach (var c in GetComponentsInChildren<SphereCollider>()) Destroy(c.gameObject);
            var carcass = gameObject.AddComponent<Carcass>();
            carcass.animal = this;
            if (species == Species.Deer) { carcass.meat = 2; carcass.hide = 1; } else { carcass.meat = 1; carcass.hide = 1; }
            if (!GameEvents.Has("fauna_primeiro_abate"))
            {
                GameEvents.SetFlag("fauna_primeiro_abate");
                UIManager.I?.Thought(species == Species.Deer ? "Abati um cervo. Dá para aproveitar a carne e o couro — o Mercado Lane e o Mercadinho Cedro compram." : "Um lobo a menos. A pele vale um bom dinheiro no Mercado Lane.", 5f);
            }
            if (group != null)
                foreach (var m in group.members)
                    if (m != null && m != this && !m.Dead)
                    {
                        if (m.species == Species.Deer || !group.bold || rnd.NextDouble() < 0.5) m.Flee(transform.position, false);
                    }
            FaunaDirector.RaiseKilled(this);
        }

        // ------------------------------------------------------------------ behaviour

        float lodDt; int lodFrame;

        void Update()
        {
            float dt = Time.deltaTime;
            if (dt <= 0f) return;
            // far away and out of sight: think and move every 4th frame with the time gathered meanwhile
            if (!Engaged && rig != null && rig.skin != null && !rig.skin.isVisible
                && (FaunaDirector.PlayerPos - transform.position).sqrMagnitude > 110f * 110f)
            {
                lodDt += dt;
                if (++lodFrame % 4 != 0) return;
                dt = Mathf.Min(lodDt, 0.25f); lodDt = 0f;
            }
            else lodDt = 0f;
            if (Dead) { Settle(dt); return; }
            stT += dt; biteCd -= dt; hurtCalm -= dt;
            think -= dt;
            if (think <= 0f) { think = 0.2f; Think(); }
            Move(dt);
            Roadkill();
        }

        void Think()
        {
            bool deer = species == Species.Deer;
            float d = PlayerDist(out Vector3 pp);
            var p = PlayerController.I;
            bool playerOk = FaunaDirector.Running && p != null && !p.IsDead;
            float notice = NoticeRange();
            Vector3 home = group != null ? group.home : transform.position;
            float fromHome = Vector3.Distance(transform.position, home);
            switch (st)
            {
                case St.Idle: case St.Graze: case St.Walk:
                {
                    if (playerOk && d < notice)
                    {
                        if (deer) { threat = pp; if (d < notice * 0.5f) Flee(pp, true); else Begin(St.Alert, R(2.5f, 4.5f)); break; }
                        if (Time.time > (group?.calmUntil ?? 0f)) { threat = pp; standGround = rnd.NextDouble() < 0.55; Begin(St.Watch, R(6f, 12f)); if (d < 35f) Growl(); break; }
                    }
                    targetSpeed = 0f;
                    if (st == St.Walk)
                    {
                        if (!hasWalkTo) { Vector2 o = UnityEngine.Random.insideUnitCircle * (deer ? 28f : 40f); walkTo = home + new Vector3(o.x, 0f, o.y); hasWalkTo = true; }
                        Vector3 to = walkTo - transform.position; to.y = 0f;
                        if (to.magnitude < 1.5f || stT > stDur) NextCalm(deer);
                        else { targetYaw = Mathf.Atan2(to.x, to.z) * Mathf.Rad2Deg; targetSpeed = walkSpeed; }
                    }
                    else if (stT > stDur) NextCalm(deer);
                    if (fromHome > 60f && st != St.Walk) { Begin(St.Walk, 25f); walkTo = home; hasWalkTo = true; }
                    break;
                }
                case St.Alert:
                {
                    targetSpeed = 0f; FaceTo(pp);
                    // the player comes closer, runs or drives at it: off it goes
                    if (!playerOk || d > notice * 1.15f) { if (stT > stDur) NextCalm(true); break; }
                    if (d < notice * 0.55f || (p != null && (p.IsSprinting || p.InVehicle) && d < notice * 0.8f)) { Flee(pp, true); break; }
                    if (stT > stDur) { if (d < notice * 0.85f) Flee(pp, true); else NextCalm(true); }
                    break;
                }
                case St.Flee:
                {
                    Vector3 away = transform.position - threat; away.y = 0f;
                    if (away.sqrMagnitude < 0.01f) away = transform.forward;
                    float baseYaw = Mathf.Atan2(away.x, away.z) * Mathf.Rad2Deg;
                    targetYaw = baseYaw + Mathf.Sin(stT * 1.3f + GetInstanceID() * 0.37f) * (deer ? 22f : 12f) + blockedT;
                    targetSpeed = runSpeed;
                    float far = Vector3.Distance(transform.position, threat);
                    if (stT > stDur && far > (deer ? 85f : 60f))
                    {
                        // settle somewhere new: the herd's spot moves with it
                        if (group != null && (group.members.Count == 1 || group.members[0] == this || group.members[0] == null || group.members[0].Dead)) group.home = transform.position;
                        if (!deer && group != null) group.calmUntil = Time.time + 45f;
                        Begin(St.Walk, R(4f, 8f)); hasWalkTo = true; walkTo = transform.position + transform.forward * 6f;
                    }
                    break;
                }
                case St.Watch:
                {
                    targetSpeed = 0f; FaceTo(pp);
                    if (!playerOk) { Begin(St.Retreat, R(8f, 12f)); break; }
                    bool bold = group != null && group.bold && hurtCalm <= 0f && Time.time > group.calmUntil && !p.InVehicle;
                    if (bold && d < (DayNight.I != null && DayNight.I.IsNight ? 32f : 24f)) { chaseLimit = 20f; Begin(St.Stalk, 0f); Growl(); break; }
                    if (!bold)
                    {
                        // a timid wolf either slips away or holds its ground, growling, and bites whoever comes too close
                        bool canBite = hurtCalm <= 0f && !p.InVehicle;
                        if (standGround && canBite && d < 20f) { if (d < 9f) { chaseLimit = 7f; Begin(St.Stalk, 0f); Growl(); } else if (d < 16f && stT > 2.5f && rnd.NextDouble() < 0.08) Growl(); stT = Mathf.Min(stT, stDur - 0.5f); break; }
                        if (d < 20f) { Begin(St.Retreat, R(10f, 15f)); threat = pp; break; }
                    }
                    if (d > notice * 1.2f || stT > stDur) NextCalm(false);
                    break;
                }
                case St.Stalk:
                {
                    chaseT += 0.2f;
                    if (!playerOk || p.InVehicle) { Begin(St.Retreat, R(8f, 12f)); threat = pp; break; }
                    // never a chase across the county: territory, time and wounds end it
                    if (fromHome > 75f || chaseT > chaseLimit || hurtCalm > 0f)
                    {
                        if (group != null) group.calmUntil = Time.time + 60f;
                        Begin(St.Retreat, R(12f, 16f)); threat = pp; break;
                    }
                    FaceTo(pp);
                    targetSpeed = d > 14f ? 4.2f : runSpeed;
                    if (d < 2.3f && biteCd <= 0f) { Begin(St.Attack, 0.8f); chaseT = Mathf.Max(chaseT, 0f); }
                    break;
                }
                case St.Attack:
                {
                    targetSpeed = 0f; FaceTo(pp);
                    if (!bitThisSwing && stT > 0.3f)
                    {
                        bitThisSwing = true;
                        if (playerOk && d < 2.8f)
                        {
                            p.TakeDamage(new DamageInfo { amount = R(8f, 13f), point = pp + Vector3.up, normal = (pp - transform.position).normalized, direction = (pp - transform.position).normalized, melee = true, source = gameObject });
                            AudioManager.I?.PlayAt(SoundBank.I?.CreatureAttack, transform.position + Vector3.up * 0.6f, 0.55f, 1.45f, 3f, 40f);
                        }
                    }
                    if (stT > stDur) { biteCd = R(1.2f, 1.8f); Begin(St.Stalk, 0f); }
                    break;
                }
                case St.Retreat:
                {
                    Vector3 to = home - transform.position; to.y = 0f;
                    Vector3 away = transform.position - threat; away.y = 0f;
                    Vector3 dir = to.magnitude > 15f ? to.normalized + away.normalized * 0.6f : away;
                    if (dir.sqrMagnitude < 0.01f) dir = transform.forward;
                    targetYaw = Mathf.Atan2(dir.x, dir.z) * Mathf.Rad2Deg + blockedT;
                    targetSpeed = stT < 3f ? runSpeed * 0.85f : 3.2f;
                    if (stT > stDur && d > 40f) NextCalm(false);
                    break;
                }
            }
        }

        void NextCalm(bool deer)
        {
            float r = R(0f, 1f);
            if (deer)
            {
                if (r < 0.45f) Begin(St.Graze, R(6f, 14f));
                else if (r < 0.7f) Begin(St.Idle, R(4f, 9f));
                else Begin(St.Walk, R(8f, 16f));
            }
            else
            {
                if (r < 0.55f) Begin(St.Walk, R(8f, 18f));
                else if (r < 0.8f) Begin(St.Graze, R(4f, 8f));   // wolves: nose to the ground (sniff)
                else Begin(St.Idle, R(3f, 7f));
            }
        }

        void Growl()
        {
            AudioManager.I?.PlayAt(SoundBank.I?.CreatureGrowl, transform.position + Vector3.up * 0.6f, 0.45f, R(1.45f, 1.6f), 3f, 45f);
        }

        void FaceTo(Vector3 p)
        {
            Vector3 to = p - transform.position; to.y = 0f;
            if (to.sqrMagnitude > 0.01f) targetYaw = Mathf.Atan2(to.x, to.z) * Mathf.Rad2Deg;
        }

        void Move(float dt)
        {
            float accel = targetSpeed > speed ? (species == Species.Deer ? 9f : 7f) : 6f;
            speed = Mathf.MoveTowards(speed, targetSpeed, accel * dt);
            float turn = speed > 3f ? turnRun : turnWalk;
            if (speed < 0.2f) turn *= 0.7f;
            yaw = Mathf.MoveTowardsAngle(yaw, targetYaw, turn * dt);
            Vector3 fwd = new Vector3(Mathf.Sin(yaw * Mathf.Deg2Rad), 0f, Mathf.Cos(yaw * Mathf.Deg2Rad));
            Vector3 pos = transform.position;
            if (speed > 0.05f)
            {
                obstacleT -= dt;
                if (obstacleT <= 0f) { obstacleT = 0.25f; Avoid(fwd); }
                Vector3 next = pos + fwd * speed * dt;
                if (!FaunaDirector.Walkable(new Vector2(next.x, next.z), false))
                {
                    // water or the map's edge: turn back the way it came
                    targetYaw = yaw + 150f; blockedT = 0f;
                    speed *= 0.5f;
                    if (st == St.Walk) hasWalkTo = false;
                }
                else pos = next;
                blockedT = Mathf.MoveTowards(blockedT, 0f, 40f * dt);
            }
            // feet on the ground, body along the slope
            float half = length * 0.5f;
            float hf = WorldMap.GroundHeight(pos.x + fwd.x * half, pos.z + fwd.z * half);
            float hb = WorldMap.GroundHeight(pos.x - fwd.x * half, pos.z - fwd.z * half);
            pos.y = WorldMap.GroundHeight(pos.x, pos.z);
            float targetPitch = Mathf.Clamp(Mathf.Atan2(hb - hf, length) * Mathf.Rad2Deg, -22f, 22f);
            pitch = Mathf.Lerp(pitch, targetPitch, 1f - Mathf.Exp(-6f * dt));
            transform.SetPositionAndRotation(pos, Quaternion.Euler(pitch, yaw, 0f));
            Animate();
        }

        /// <summary>Something solid ahead (a tree, a fence, a house): steer round it.</summary>
        void Avoid(Vector3 fwd)
        {
            Vector3 o = transform.position + Vector3.up * (species == Species.Deer ? 0.8f : 0.5f);
            float reach = 1.2f + speed * 0.35f;
            if (!Blocked(o, fwd, reach)) return;
            Vector3 l = Quaternion.Euler(0f, -50f, 0f) * fwd, r = Quaternion.Euler(0f, 50f, 0f) * fwd;
            bool bl = Blocked(o, l, reach), br = Blocked(o, r, reach);
            float side = bl && !br ? 1f : br && !bl ? -1f : (GetInstanceID() & 1) == 0 ? 1f : -1f;
            if (bl && br) side *= 2f;
            if (st == St.Flee || st == St.Retreat) blockedT = Mathf.Clamp(blockedT + side * 55f, -110f, 110f);
            else { targetYaw = yaw + side * 70f; hasWalkTo = false; }
        }

        static readonly RaycastHit[] hitBuf = new RaycastHit[16];

        bool Blocked(Vector3 o, Vector3 dir, float reach)
        {
            int n = Physics.SphereCastNonAlloc(o, 0.3f, dir, hitBuf, reach, ~((1 << Layers.Player) | (1 << Layers.Viewmodel)), QueryTriggerInteraction.Ignore);
            for (int i = 0; i < n; i++)
            {
                var h = hitBuf[i];
                if (h.collider is TerrainCollider || h.collider.transform.IsChildOf(transform)) continue;
                if (h.collider.GetComponentInParent<Animal>() != null && h.distance > 0.5f) return true;
                if (h.collider.GetComponentInParent<Animal>() != null) continue;
                return true;
            }
            return false;
        }

        void Animate()
        {
            bool deer = species == Species.Deer;
            if (speed > 3f) { rig.Play("run", 0.2f); rig.speed = Mathf.Clamp(speed / (deer ? 9.5f : 6.8f), 0.7f, 1.4f); return; }
            if (speed > 0.25f) { rig.Play("walk", 0.25f); rig.speed = Mathf.Clamp(speed / (deer ? 1.25f : 1.35f), 0.6f, 1.6f); return; }
            rig.speed = 1f;
            switch (st)
            {
                case St.Attack: rig.Play("attack", 0.08f); break;
                case St.Alert: rig.Play(deer ? "alert" : "idle", 0.3f); break;
                case St.Graze: rig.Play(deer ? "graze" : "sniff", 0.4f, false, true); break;
                case St.Watch: rig.Play("idle", 0.3f); break;
                default: rig.Play("idle", 0.35f, false, true); break;
            }
        }

        /// <summary>The player's truck coming through at speed (trucks do not touch this layer physically).</summary>
        void Roadkill()
        {
            var p = PlayerController.I;
            if (p == null || !p.InVehicle) return;
            var v = p.InVehicleRef;
            if (v == null || (v.transform.position - transform.position).sqrMagnitude > 12f * 12f) return;
            var rb = v.GetComponent<Rigidbody>();
            if (rb == null) return;
            float sp = rb.linearVelocity.magnitude;
            if (sp < 6f) return;
            Vector3 local = v.transform.InverseTransformPoint(transform.position + Vector3.up * 0.6f);
            if (Mathf.Abs(local.x) < 1.3f && Mathf.Abs(local.z) < 3.2f && local.y > -0.5f && local.y < 2.2f)
                TakeDamage(new DamageInfo { amount = sp * 9f, point = transform.position + Vector3.up * 0.8f, direction = rb.linearVelocity.normalized, source = v.gameObject });
        }

        /// <summary>Dead: the clip plays out, then the body stays still on the ground.</summary>
        void Settle(float dt)
        {
            Vector3 pos = transform.position;
            float y = WorldMap.GroundHeight(pos.x, pos.z);
            if (Mathf.Abs(pos.y - y) > 0.01f) transform.position = new Vector3(pos.x, Mathf.MoveTowards(pos.y, y, dt * 2f), pos.z);
        }
    }

    /// <summary>A dead animal: take its meat and hide (or pelt) into the bag. What does not fit stays for later.</summary>
    public class Carcass : Interactable
    {
        public Animal animal; public int meat, hide;
        bool Deer => animal == null || animal.species == Species.Deer;
        FoodDef MeatDef => Deer ? Food.Venison : Food.WolfMeat;
        FoodDef HideDef => Deer ? Food.DeerHide : Food.WolfPelt;

        public override bool CanInteract => base.CanInteract && meat + hide > 0;
        public override string Prompt => Deer ? "Aproveitar o cervo (carne e couro)" : "Aproveitar o lobo (carne e pele)";

        public override void Interact(PlayerController p)
        {
            if (meat + hide <= 0) return;
            int gotMeat = 0, gotHide = 0;
            while (meat > 0 && Needs.Add(MeatDef.id)) { meat--; gotMeat++; }
            while (hide > 0 && Needs.Add(HideDef.id)) { hide--; gotHide++; }
            if (gotMeat + gotHide == 0)
            {
                UIManager.I?.Thought("A bolsa está cheia. Vendo o que tenho no Mercado Lane ou no Mercadinho Cedro e volto.", 4f);
                return;
            }
            var parts = new List<string>();
            if (gotMeat > 0) parts.Add("+" + gotMeat + " " + (gotMeat == 1 ? MeatDef.name.ToLowerInvariant() : MeatDef.plural));
            if (gotHide > 0) parts.Add("+" + gotHide + " " + (gotHide == 1 ? HideDef.name.ToLowerInvariant() : HideDef.plural));
            UIManager.I?.Notify(string.Join(", ", parts) + (meat + hide > 0 ? "  (a bolsa encheu: o resto fica aqui)" : ""));
            AudioManager.UI(SoundBank.I?.UIClick, 0.5f);
            GameEvents.Add("caca_aproveitadas");
            if (meat + hide == 0) used = true;
            SaveSystem.RequestAutosave();
        }
    }
}
