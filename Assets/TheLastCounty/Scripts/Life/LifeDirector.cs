using System.Collections.Generic;
using UnityEngine;

namespace TheLastCounty
{
    /// <summary>
    /// Runs the routines of the people registered in <see cref="People"/> (Fase 3). Created at boot after the story
    /// cast exists, in every chapter. Protected story characters are refused. Valley people are only spawned near the
    /// player (bubble 120 m in, 150 m out); Ashford's people while the player is in Ashford (the same rule AshfordLife
    /// uses for its traffic). When someone comes into play, or the clock jumps (sleep, loading a save), they are put
    /// where the routine says they are now; while the player is around, they walk the whole way: out of the house
    /// (closing the door behind them), along the road or the sidewalks, into the place, and back in through the door.
    /// </summary>
    public class LifeDirector : MonoBehaviour
    {
        public static LifeDirector I;
        public const float ShowWithin = 120f, HideBeyond = 150f;
        /// <summary>Most residents drawn at once (the performance budget of the plan).</summary>
        public const int MaxVisible = 30;

        public class Actor
        {
            public PersonDef def; public PlaceDef home, work;
            public NpcCharacter npc;
            public List<Vector3> toWork, toHome;      // home to work and back (people with a job; tests)
            public float walkSeconds;                 // real seconds for the walk to work at the NPC's pace
            public Activity act = Activity.Asleep;
            public bool inBubble;                     // in play (near the player, or in Ashford with the player)
            public List<Vector3> path; public int idx = -1;   // walk in progress (null = standing / hidden)
            public PlaceDef at, dest;                 // where they are (null while walking) and where the walk goes
            public bool atWork;                       // at their job and working (serving, if it has a counter)
            public float idleT; public bool atAlt; public int beat;
            public PlaceDef spotPlace; public int spot = -1;   // the customer spot they hold
            public float enterT = -1f, hideAt = -1f;  // inside the front door: closing it, then going in
            public float showWait;                    // back rooms without a door: waiting for the player to look away
            public DoorInteractable closeBehind; public Vector3 closeAt;
            public float chatT; public bool chatting;
            public RoutineState st;
            // tests / diagnostics
            public int snaps, jumps, doorsClosed, entered; public float maxStep; public Vector3 lastPos;
            public string lastSnap;
            public bool Visible => npc != null && npc.gameObject.activeSelf;
        }

        readonly List<Actor> actors = new List<Actor>();
        public IReadOnlyList<Actor> Actors => actors;
        double lastAbsHour = -1;
        bool inAshford;
        float chatClock = 40f;
        public int VisibleCount { get; private set; }
        public int PeakVisible { get; private set; }
        public bool PlayerInAshford => inAshford;

        public static LifeDirector Create(Transform parent, WorldRefs refs)
        {
            PlacesContent.Register();
            if (!People.ProtectedRegistered) PeopleContent.Register();
            int resolved = refs != null ? PlacesContent.Resolve(refs) : 0;
            Walkways.Build();
            var go = new GameObject("LifeDirector");
            go.transform.SetParent(parent, false);
            var d = go.AddComponent<LifeDirector>();
            I = d;
            Shops.Setup(go.transform);
            foreach (var p in People.All)
            {
                if (string.IsNullOrEmpty(p.routine)) continue;
                if (p.storyProtected) { Debug.LogError("[Vida] " + p.id + " é personagem da história: rotinas não podem movê-lo"); continue; }
                var a = d.MakeActor(p);
                if (a != null) d.actors.Add(a);
            }
            Routines.InvalidateAll();
            Economy.GarageNote = d.GarageNote;
            Debug.Log("[Vida] " + People.Count + " pessoas (" + CountProtected() + " protegidas), " + resolved + "/" + Places.All.Count + " locais, " + d.actors.Count + " com rotina; calçadas: " + Walkways.NodeCount + " pontos");
            return d;
        }

        static int CountProtected() { int n = 0; foreach (var p in People.All) if (p.storyProtected) n++; return n; }

        Actor MakeActor(PersonDef p)
        {
            var home = Places.Get(p.home); var work = Places.Get(p.work);
            if (home == null || !home.resolved || (p.work != null && (work == null || !work.resolved))) { Debug.LogWarning("[Vida] " + p.id + ": casa ou trabalho não encontrados no mapa"); return null; }
            // stops at places the map does not have are dropped (logged), the rest of the day stays
            foreach (var plan in new[] { p.plan, p.planOdd })
                if (plan != null)
                    plan.RemoveAll(s => { var pl = Places.Get(Routines.PlaceOf(p, s)); bool bad = pl == null || !pl.resolved; if (bad) Debug.LogWarning("[Vida] " + p.id + ": parada em " + s.place + " fora do mapa"); return bad; });
            if (!Routines.HasRoutine(p)) { Debug.LogWarning("[Vida] " + p.id + ": sem paradas no dia"); return null; }
            if (!CharacterModels.Has(p.model)) Debug.LogWarning("[Vida] " + p.id + ": modelo '" + p.model + "' ausente (usa o corpo genérico)");
            var a = new Actor { def = p, home = home, work = work };
            var skin = Color.Lerp(new Color(0.92f, 0.76f, 0.64f), new Color(0.45f, 0.3f, 0.22f), Mathf.Abs(p.id.GetHashCode() % 100) / 140f);
            var npc = NpcCharacter.Create(transform, home.pathOut[0], home.staffYaw, p.displayName, new Color(0.8f, 0.78f, 0.72f), new Color(0.25f, 0.3f, 0.4f), skin, false, p.female, 1f, p.model);
            npc.gameObject.name = "Pessoa_" + p.id;
            a.npc = npc;
            float speed = Mathf.Max(0.5f, npc.moveSpeed);
            if (work != null)
            {
                a.toWork = Places.Route(home, work);
                a.toHome = Places.Route(work, home);
                a.walkSeconds = Places.Length(a.toWork) / speed;
                p.commuteHours = a.walkSeconds / Mathf.Max(1f, DayNight.I != null ? DayNight.I.NightSecondsPerHour : 42f);
            }
            // how long each leg of the day takes on foot (the routine times the day with it)
            Measure(a, p.plan, p.legSeconds, speed);
            if (p.planOdd != null) Measure(a, p.planOdd, p.legSecondsOdd, speed);
            Routines.Invalidate(p);
            int turn = 0;
            npc.SetLines(() =>
            {
                var l = new List<DialogueLine>();
                if (turn == 0) { var gr = Reputation.Greeting(p.displayName); if (gr != null) l.Add(new DialogueLine(p.displayName, gr)); }
                l.Add(new DialogueLine(p.displayName, Line(a, turn)));
                turn++;
                return l.ToArray();
            });
            npc.gameObject.SetActive(false);
            var legs = new System.Text.StringBuilder();
            foreach (var s in p.legSeconds) legs.Append(s.ToString("0")).Append("s ");
            Debug.Log("[Vida] " + p.id + " (" + p.model + ", " + home.id + "): pernadas " + legs + (Routines.ShiftOf(p, out var sh) ? "; sai às " + sh.leave.ToString("0.00") + "h, turno " + sh.start + "–" + sh.end + "h" : ""));
            return a;
        }

        void Measure(Actor a, List<Stop> plan, List<float> legs, float speed)
        {
            legs.Clear();
            PlaceDef prev = a.home;
            foreach (var s in plan)
            {
                var pl = Places.Get(Routines.PlaceOf(a.def, s));
                legs.Add(Places.Length(PlanRoute(a, prev, pl)) / speed);
                prev = pl;
            }
            legs.Add(prev == a.home ? 0f : Places.Length(PlanRoute(a, prev, a.home)) / speed);
        }

        /// <summary>The walk between two stops as the timing sees it (customers from and to the first customer spot).</summary>
        List<Vector3> PlanRoute(Actor a, PlaceDef from, PlaceDef to)
        {
            Vector3? fs = null, ts = null;
            if (IsVisit(a, from)) fs = from.visitSpots.Count > 0 ? from.visitSpots[0].pos : from.pathOut[from.doorIdx];
            if (IsVisit(a, to)) ts = to.visitSpots.Count > 0 ? to.visitSpots[0].pos : to.pathOut[to.doorIdx];
            return RouteFor(a, from, fs, to, ts);
        }

        bool IsVisit(Actor a, PlaceDef pl) => pl != null && pl != a.home && pl != a.work;
        static bool Outside(PlaceDef pl) => pl.kind == PlaceKind.Workplace || pl.kind == PlaceKind.Outdoor;

        /// <summary>The walk from a place (from a given spot for customers and outdoor jobs) to a place (to a spot for customers).</summary>
        List<Vector3> RouteFor(Actor a, PlaceDef from, Vector3? fromPos, PlaceDef to, Vector3? toSpot)
        {
            if (fromPos.HasValue && Outside(from))
            {
                var r = new List<Vector3> { fromPos.Value };
                Places.Between(r, from, to);
                Places.Into(r, to, toSpot);
                return Places.Clean(r);
            }
            return Places.Route(from, fromPos, to, toSpot);
        }

        List<BeatPoint> BeatOf(Actor a) => a.def.beat != null && a.def.beat.Count > 0 && a.work != null && !a.work.HasCounter ? a.def.beat : (a.work != null ? a.work.staffBeat : null);

        // ------------------------------------------------------------------ lines

        static readonly string[] valleyTalk =
        {
            "Boa tarde, investigador. Pouca coisa acontece no vale, e quando acontece todo mundo fica sabendo.",
            "Hora do almoço. A Irene não deixa ninguém sair da Encruzilhada com fome.",
            "O caminhão da Voss passa aqui duas vezes por noite. A gente já nem acorda mais.",
        };

        static string Pick(string[] s, int turn) => s[Mathf.Abs(turn) % s.Length];

        static string Line(Actor a, int turn)
        {
            var d = a.def;
            switch (a.act)
            {
                case Activity.Working:
                    if (d.jobLines != null) return Pick(d.jobLines, turn);
                    if (d.ashfordWorker) { string own = AshfordLife.JobLine(d.model, turn); return turn % 3 == 2 ? (AshfordLife.Rumor(d.displayName) ?? own) : own; }
                    break;
                case Activity.ToWork:
                case Activity.Going:
                    if (d.walkLines != null) return Pick(d.walkLines, turn);
                    break;
                case Activity.ToHome:
                    if (d.homeLines != null) return Pick(d.homeLines, turn);
                    break;
            }
            if (a.home.region == Region.Ashford) return turn % 2 == 1 ? (AshfordLife.Rumor(d.displayName) ?? AshfordLife.Small(d.displayName, turn)) : AshfordLife.Small(d.displayName, turn);
            if (d.jobLines != null && a.act == Activity.Visiting) return Voice.Pick(d.displayName, valleyTalk, turn + 1);
            return Voice.Pick(d.displayName, valleyTalk, turn);
        }

        // ------------------------------------------------------------------ queries (shops, tests, smoke WorkersCheck)

        public Actor ActorOf(string personId) { foreach (var a in actors) if (a.def.id == personId) return a; return null; }

        /// <summary>The nine people at work Ashford had before the cadastro (smoke test WorkersCheck).</summary>
        public IEnumerable<NpcCharacter> AshfordWorkers { get { foreach (var a in actors) if (a.def.ashfordWorker && a.npc != null) yield return a.npc; } }

        readonly Dictionary<string, NpcCharacter> storyNpcs = new Dictionary<string, NpcCharacter>();

        NpcCharacter StoryNpc(string name)
        {
            if (storyNpcs.TryGetValue(name, out var n) && n != null) return n;
            foreach (var c in FindObjectsByType<NpcCharacter>(FindObjectsSortMode.None)) if (c.npcName == name) { storyNpcs[name] = c; return c; }
            return null;
        }

        /// <summary>Someone who serves at the place is inside it and at work right now (a resident, or a story character at their counter).</summary>
        public bool StaffPresent(PlaceDef place) => WhoServes(place) != null;

        /// <summary>The name and role of who is serving at the place now, or null.</summary>
        public string WhoServes(PlaceDef place)
        {
            if (place == null) return null;
            foreach (var a in actors)
                if (a.at == place && a.atWork && a.Visible && Ext.FlatDistance(a.npc.transform.position, place.center) < place.innerRadius + 2f)
                    return a.def.displayName + ", " + a.def.role;
            if (place.protectedStaff != null)
                foreach (var name in place.protectedStaff)
                {
                    var n = StoryNpc(name);
                    if (n != null && n.gameObject.activeInHierarchy && Ext.FlatDistance(n.transform.position, place.center) < place.innerRadius + 1f) return name;
                }
            return null;
        }

        public Actor StaffOf(PlaceDef place) { foreach (var a in actors) if (a.work == place) return a; return null; }

        /// <summary>Everyone who works at a place (residents and story characters), for the "nobody at the counter" message.</summary>
        public string StaffNames(PlaceDef place)
        {
            var l = new List<string>();
            foreach (var a in actors) if (a.work == place) l.Add(a.def.displayName);
            if (place.protectedStaff != null) l.AddRange(place.protectedStaff);
            return string.Join(", ", l);
        }

        /// <summary>The Oficina do Dutch: where the mechanic is (repair and tow stay available whatever it says).</summary>
        string GarageNote(Transform garage)
        {
            var R = WorldBuilder.I != null ? WorldBuilder.I.Refs : null;
            if (R == null || garage != R.ruralGarage) return null;
            var a = ActorOf("dutch_kessler");
            if (a == null) return null;
            float h = DayNight.I != null ? DayNight.I.hour : 12f;
            var st = Routines.Resolve(a.def, DayNight.I != null ? DayNight.I.day : 0, h);
            string tail = " O conserto e o guincho atendem a qualquer hora: o telefone da parede toca nos fundos, onde ele mora.";
            if (st.activity == Activity.Working) return "<i>Dutch Kessler está na oficina (aberta das 07:00 às 18:00).</i>";
            if (st.activity == Activity.Going || st.activity == Activity.Visiting) return "<i>Recado na porta: \"Fui almoçar na Encruzilhada. Volto logo.\"</i>" + tail;
            return "<i>Oficina fechada (07:00 às 18:00).</i>" + tail;
        }

        // ------------------------------------------------------------------ customer spots

        readonly Dictionary<PlaceDef, Actor[]> taken = new Dictionary<PlaceDef, Actor[]>();

        Vector3? Reserve(Actor a, PlaceDef pl)
        {
            if (a.spotPlace == pl && a.spot >= 0) return pl.visitSpots[a.spot].pos;
            Release(a);
            if (pl.visitSpots.Count == 0) return Jitter(pl.pathOut[pl.doorIdx], a);
            if (!taken.TryGetValue(pl, out var arr)) { arr = new Actor[pl.visitSpots.Count]; taken[pl] = arr; }
            int start = Mathf.Abs(a.def.id.GetHashCode() + (DayNight.I != null ? DayNight.I.day : 0)) % arr.Length;
            for (int k = 0; k < arr.Length; k++)
            {
                int i = (start + k) % arr.Length;
                if (arr[i] == null) { arr[i] = a; a.spotPlace = pl; a.spot = i; return pl.visitSpots[i].pos; }
            }
            return Jitter(pl.pathOut[pl.doorIdx], a);   // full: stands by the door
        }

        static Vector3 Jitter(Vector3 p, Actor a)
        {
            float t = Mathf.Abs(a.def.id.GetHashCode() % 628) / 100f;
            return p + new Vector3(Mathf.Cos(t), 0f, Mathf.Sin(t)) * 0.6f;
        }

        void Release(Actor a)
        {
            if (a.spotPlace != null && taken.TryGetValue(a.spotPlace, out var arr) && a.spot >= 0 && a.spot < arr.Length && arr[a.spot] == a) arr[a.spot] = null;
            a.spotPlace = null; a.spot = -1;
        }

        // ------------------------------------------------------------------ update

        void Update()
        {
            var dn = DayNight.I; var pc = PlayerController.I; var gm = GameManager.I;
            if (dn == null || pc == null || gm == null || gm.State == GameState.Loading || gm.State == GameState.Menu) return;
            double abs = dn.day * 24.0 + dn.hour;
            bool jump = lastAbsHour >= 0 && (abs < lastAbsHour - 0.01 || abs - lastAbsHour > 0.2);
            lastAbsHour = abs;
            Vector3 pp = pc.transform.position;
            // Ashford is in play while the player is in it (AshfordLife's own rule, with a little hysteresis)
            float margin = inAshford ? 10f : 0f;
            inAshford = pp.x >= WorldMap.AshfordWest - 120f - margin && pp.z >= WorldMap.CoreMinZ - 30f - margin;
            int visible = 0;
            foreach (var a in actors) if (a.Visible) visible++;
            float dt = Time.deltaTime;
            foreach (var a in actors)
            {
                var st = Routines.Resolve(a.def, dn.day, dn.hour);
                a.st = st;
                bool want;
                if (a.home.region == Region.Ashford) want = inAshford;
                else
                {
                    Vector3 anchor = a.Visible ? a.npc.transform.position : Expected(a, st);
                    float d = Ext.FlatDistance(pp, anchor);
                    want = a.inBubble ? d < HideBeyond : d < ShowWithin;
                }
                // the budget: past it, nobody new comes into play (they stay inside, or out of sight)
                if (want && !a.inBubble && visible >= MaxVisible) want = false;
                if (want != a.inBubble)
                {
                    a.inBubble = want;
                    if (want) { Snap(a, st, dn.hour, "entrou na área"); if (a.Visible) visible++; }
                    else { if (a.Visible) visible--; Hide(a); a.at = null; }
                }
                else if (a.inBubble && jump) Snap(a, st, dn.hour, "salto no relógio");
                else if (a.inBubble) Step(a, st, dt);
                if (a.Visible)
                {
                    Vector3 p = a.npc.transform.position;
                    float step = Ext.FlatDistance(p, a.lastPos);
                    if (step > a.maxStep) a.maxStep = step;
                    // more than a walking step can cover this frame: a teleport (NpcCharacter's stuck rescue, or a bug)
                    if (step > a.npc.moveSpeed * Time.deltaTime * 1.5f + 1f) { a.jumps++; Debug.Log("[Vida] " + a.def.id + " pulou " + step.ToString("0.0") + " m (" + a.act + ")"); }
                    a.lastPos = p;
                }
            }
            visible = 0;
            foreach (var a in actors) if (a.Visible) visible++;
            VisibleCount = visible;
            if (visible > PeakVisible) PeakVisible = visible;
            if (inAshford) Chats(dt, pp);
        }

        /// <summary>Roughly where the routine puts someone now (the bubble test while they are not spawned).</summary>
        Vector3 Expected(Actor a, RoutineState st)
        {
            var pl = Places.Get(st.place) ?? a.home;
            if (!st.Walking) return pl.center;
            var o = Places.Get(st.origin) ?? a.home;
            float secs = Ext.FlatDistance(o.center, pl.center) * 1.3f / Mathf.Max(0.5f, a.npc.moveSpeed);
            float f = secs > 0.5f ? Mathf.Clamp01(Routines.SecondsBetween(st.since, st.since + st.elapsed) / secs) : 1f;
            return Vector3.Lerp(o.center, pl.center, f);
        }

        static Vector3 Along(List<Vector3> pts, float f, out int next)
        {
            next = pts.Count;
            if (pts.Count == 0) return Vector3.zero;
            float total = Places.Length(pts), want = f * total, run = 0f;
            for (int i = 1; i < pts.Count; i++)
            {
                float seg = Ext.FlatDistance(pts[i - 1], pts[i]);
                if (run + seg >= want) { next = i; return Vector3.Lerp(pts[i - 1], pts[i], seg > 0f ? (want - run) / seg : 0f); }
                run += seg;
            }
            return pts[pts.Count - 1];
        }

        /// <summary>Puts the person where the routine says, without walking (coming into play, clock jumps).</summary>
        void Snap(Actor a, RoutineState st, float hour, string why)
        {
            a.snaps++; a.lastSnap = why + " " + st;
            Release(a);
            a.act = st.activity; a.path = null; a.idx = -1; a.atWork = false; a.atAlt = false; a.beat = 0;
            a.enterT = -1f; a.hideAt = -1f; a.closeBehind = null; a.chatT = 0f; a.chatting = false; a.showWait = 0f; a.dest = null;
            a.npc.ambientTalk = false;
            var want = Places.Get(st.place) ?? a.home;
            if (st.Walking)
            {
                var origin = Places.Get(st.origin) ?? a.home;
                Vector3? fs = IsVisit(a, origin) ? origin.pathOut[origin.doorIdx] : (Outside(origin) && origin == a.work ? origin.pathOut[0] : (Vector3?)null);
                Vector3? ts = IsVisit(a, want) ? Reserve(a, want) : null;
                var route = RouteFor(a, origin, fs, want, ts);
                float secs = Places.Length(route) / Mathf.Max(0.5f, a.npc.moveSpeed);
                float f = secs > 0.5f ? Routines.SecondsBetween(st.since, st.since + st.elapsed) / secs : 1f;
                if (f < 1f && route.Count >= 2)
                {
                    Vector3 p = Along(route, f, out int next);
                    Vector3 to = route[Mathf.Min(next, route.Count - 1)];
                    Show(a, p, Mathf.Atan2(to.x - p.x, to.z - p.z) * Mathf.Rad2Deg);
                    a.dest = want; a.at = null;
                    Walk(a, route, next);
                    Debug.Log("[Vida] " + a.def.id + " posicionada (" + why + "): " + st + " em " + a.npc.transform.position.ToString("0.0"));
                    return;
                }
            }
            PlaceAt(a, want, st);
            Debug.Log("[Vida] " + a.def.id + " posicionada (" + why + "): " + st + (a.Visible ? " em " + a.npc.transform.position.ToString("0.0") : " (dentro de casa)"));
        }

        /// <summary>At a place, settled: home (inside, hidden), at work (on the beat), or a customer at their spot.</summary>
        void PlaceAt(Actor a, PlaceDef pl, RoutineState st)
        {
            a.at = pl;
            if (pl == a.home) { Hide(a); return; }
            if (pl == a.work)
            {
                var b = BeatOf(a);
                int k = 0;
                if (b != null && b.Count > 1 && !pl.HasCounter) { k = Random.Range(0, b.Count); if (b[k].waitMax <= 0f) k = 0; }
                var bp = b != null && b.Count > 0 ? b[k] : new BeatPoint { pos = pl.staffSpot, yaw = pl.staffYaw, waitMin = 20f, waitMax = 40f };
                Show(a, bp.pos, bp.yaw);
                a.beat = k; a.atWork = true; a.atAlt = k != 0; a.idleT = Random.Range(bp.waitMin, bp.waitMax);
                return;
            }
            var spot = Reserve(a, pl);
            float yaw = a.spot >= 0 ? pl.visitSpots[a.spot].yaw : pl.staffYaw;
            Show(a, spot.Value, yaw);
            Settle(a, pl);
        }

        void Settle(Actor a, PlaceDef pl)
        {
            float h = DayNight.I != null ? DayNight.I.hour : 12f;
            // the night owls at the diner chat among themselves
            a.npc.ambientTalk = pl.kind == PlaceKind.Diner && (h >= 20f || h < 5f);
        }

        void Show(Actor a, Vector3 pos, float yaw)
        {
            if (!a.npc.gameObject.activeSelf) a.npc.gameObject.SetActive(true);
            a.npc.Teleport(pos, yaw);
            a.lastPos = a.npc.transform.position;
        }

        void Hide(Actor a)
        {
            Release(a);
            a.path = null; a.idx = -1; a.atWork = false; a.enterT = -1f; a.hideAt = -1f; a.chatT = 0f; a.chatting = false;
            if (a.npc.gameObject.activeSelf) a.npc.gameObject.SetActive(false);
        }

        void Walk(Actor a, List<Vector3> pts, int from)
        {
            a.path = pts; a.idx = Mathf.Clamp(from, 0, pts.Count - 1);
            a.npc.WalkTo(pts[a.idx]);
        }

        /// <summary>The player could see this point (close, in front of the camera): nobody pops in or out there.</summary>
        static bool PlayerSees(Vector3 p)
        {
            var cam = Camera.main;
            if (cam == null) return false;
            Vector3 d = p + Vector3.up - cam.transform.position;
            if (d.magnitude > 35f) return false;
            return Vector3.Dot(cam.transform.forward, d.normalized) > 0.35f;
        }

        bool SomeoneAt(Vector3 p, float r, Actor self)
        {
            if (PlayerController.I != null && Ext.FlatDistance(PlayerController.I.transform.position, p) < r) return true;
            foreach (var o in actors) if (o != self && o.Visible && Ext.FlatDistance(o.npc.transform.position, p) < r) return true;
            return false;
        }

        static void CloseDoor(DoorInteractable d)
        {
            if (d == null) return;
            d.SetOpen(false);
            if (d.partner != null) d.partner.SetOpen(false);
        }

        /// <summary>Normal play: transitions happen in sight, by walking.</summary>
        void Step(Actor a, RoutineState st, float dt)
        {
            if (a.npc.talk != null && a.npc.talk.talking) return;
            if (a.chatting)
            {
                a.chatT -= dt;
                if (a.chatT > 0f) return;
                a.chatting = false; a.npc.ambientTalk = false;
                if (a.path != null && a.idx >= 0 && a.idx < a.path.Count) a.npc.WalkTo(a.path[a.idx]);
                else if (a.at != null && a.spot >= 0 && a.spotPlace == a.at) { var sp = a.at.visitSpots[a.spot]; a.npc.WalkTo(sp.pos, () => a.npc.Face(sp.yaw)); }
                return;
            }
            // going in: the door is closed behind (when nobody stands in it), then the person is inside
            if (a.enterT >= 0f)
            {
                a.enterT += dt;
                var h = a.home;
                if (a.hideAt >= 0f) { if (Time.time >= a.hideAt) { Hide(a); a.entered++; Debug.Log("[Vida] " + a.def.id + " entrou em casa às " + DayNight.I.ClockText()); } return; }
                if (h.door != null)
                {
                    if (!h.door.isOpen) { a.hideAt = Time.time + 0.35f; return; }
                    if (!SomeoneAt(h.doorPos, 1.2f, a)) { CloseDoor(h.door); a.doorsClosed++; a.hideAt = Time.time + 0.75f; return; }
                    if (a.enterT > 8f) a.hideAt = Time.time;   // someone keeps standing in the door: in anyway, door left as it is
                    return;
                }
                if (!PlayerSees(a.npc.transform.position) || a.enterT > 20f) a.hideAt = Time.time;
                return;
            }
            // just out of the house: the door is closed behind, as it was
            if (a.closeBehind != null && a.Visible)
            {
                float d = Ext.FlatDistance(a.npc.transform.position, a.closeAt);
                if (d > 1.6f && !SomeoneAt(a.closeAt, 1.2f, a)) { CloseDoor(a.closeBehind); a.doorsClosed++; a.closeBehind = null; }
                else if (d > 10f) a.closeBehind = null;
            }
            // walking: next point on arrival (NpcCharacter calls back at 0.3 m)
            if (a.path != null)
            {
                a.act = st.activity;
                if (!a.npc.IsMoving)
                {
                    a.idx++;
                    if (a.idx < a.path.Count) a.npc.WalkTo(a.path[a.idx]);
                    else Arrived(a, st);
                }
                return;
            }
            a.act = st.activity;
            var want = Places.Get(st.place) ?? a.home;
            if (a.at == null) { Snap(a, st, DayNight.I.hour, "sem lugar"); return; }
            if (a.at != want) { Depart(a, want, dt); return; }
            if (a.at == a.work && a.atWork) WorkBeat(a, dt);
        }

        /// <summary>Sets off from where they are to the place the routine wants now.</summary>
        void Depart(Actor a, PlaceDef to, float dt)
        {
            var from = a.at;
            var pre = new List<Vector3>();
            Vector3? fromPos = null;
            if (from == a.home)
            {
                if (!a.Visible)
                {
                    // a back room without a door: steps out when the player is not looking (or after a while)
                    if (from.door == null && from.cluster != null && PlayerSees(from.pathOut[0]) && a.showWait < 20f) { a.showWait += dt; return; }
                    a.showWait = 0f;
                    Vector3 p0 = from.pathOut[0], p1 = from.pathOut.Count > 1 ? from.pathOut[1] : p0 + Vector3.forward;
                    Show(a, p0, Mathf.Atan2(p1.x - p0.x, p1.z - p0.z) * Mathf.Rad2Deg);
                    if (from.door != null && !from.door.isOpen) { a.closeBehind = from.door; a.closeAt = from.doorPos; }
                    Debug.Log("[Vida] " + a.def.id + " saiu de casa às " + DayNight.I.ClockText() + " para " + to.id);
                }
            }
            else if (from == a.work)
            {
                if (Outside(from)) fromPos = a.npc.transform.position;
                else
                {
                    // finish the beat back to the post first (the beat goes round the counter, never through it)
                    var b = BeatOf(a);
                    if (b != null && a.beat > 0) for (int k = a.beat + 1; k < b.Count; k++) pre.Add(b[k].pos);
                }
                Debug.Log("[Vida] " + a.def.id + " saiu do trabalho às " + DayNight.I.ClockText() + " para " + to.id);
            }
            else fromPos = a.npc.transform.position;   // a customer leaves from their spot
            Release(a);
            Vector3? ts = IsVisit(a, to) ? Reserve(a, to) : null;
            var route = RouteFor(a, from, fromPos, to, ts);
            pre.AddRange(route);
            a.at = null; a.dest = to; a.atWork = false; a.atAlt = false; a.npc.ambientTalk = false;
            int start = pre.Count > 1 && Ext.FlatDistance(a.npc.transform.position, pre[0]) < 0.5f ? 1 : 0;
            if (pre.Count == 0) { Arrive(a, to); return; }
            Walk(a, pre, start);
        }

        void Arrived(Actor a, RoutineState st) => Arrive(a, a.dest ?? (Places.Get(st.place) ?? a.home));

        void Arrive(Actor a, PlaceDef pl)
        {
            a.path = null; a.idx = -1; a.dest = null; a.at = pl;
            if (pl == a.home)
            {
                a.enterT = 0f; a.hideAt = -1f;
                Debug.Log("[Vida] " + a.def.id + " chegou à porta de casa às " + DayNight.I.ClockText());
                return;
            }
            if (pl == a.work)
            {
                var b = BeatOf(a);
                a.atWork = true; a.atAlt = false; a.beat = 0;
                if (b != null && b.Count > 0) { a.idleT = Random.Range(b[0].waitMin, b[0].waitMax); a.npc.Face(b[0].yaw); }
                else { a.idleT = 30f; a.npc.Face(pl.staffYaw); }
                Debug.Log("[Vida] " + a.def.id + " chegou ao trabalho às " + DayNight.I.ClockText());
                return;
            }
            if (a.spotPlace == pl && a.spot >= 0) a.npc.Face(pl.visitSpots[a.spot].yaw);
            Settle(a, pl);
        }

        /// <summary>At work: the beat (counter and stove, shelves, a sidewalk). Counter staff come back when the player is at the counter.</summary>
        void WorkBeat(Actor a, float dt)
        {
            var b = BeatOf(a);
            if (b == null || b.Count < 2 || !a.Visible || a.npc.IsMoving) return;
            bool called = a.work.HasCounter && PlayerController.I != null && Ext.FlatDistance(PlayerController.I.transform.position, a.work.counter) < 3.5f;
            if (called && a.beat == 0) { a.idleT = Mathf.Max(a.idleT, 2f); return; }
            a.idleT -= dt;
            if (called) a.idleT = 0f;
            if (a.idleT > 0f) return;
            a.beat = (a.beat + 1) % b.Count;
            var bp = b[a.beat];
            a.npc.WalkTo(bp.pos, () => { if (bp.waitMax > 0f) a.npc.Face(bp.yaw); });
            a.idleT = called ? 0f : Random.Range(bp.waitMin, bp.waitMax);
            a.atAlt = a.beat != 0;
        }

        /// <summary>Small street scenes: two people who meet on the sidewalk or at the square stop for a chat.</summary>
        void Chats(float dt, Vector3 pp)
        {
            chatClock -= dt;
            if (chatClock > 0f) return;
            chatClock = Random.Range(50f, 110f);
            float h = DayNight.I != null ? DayNight.I.hour : 12f;
            if (h < 6.5f || h >= 21.5f) return;
            Actor best1 = null, best2 = null; float bd = 7f;
            foreach (var x in actors)
            {
                if (!Chatty(x) || Ext.FlatDistance(x.npc.transform.position, pp) > 45f) continue;
                foreach (var y in actors)
                {
                    if (y == x || !Chatty(y)) continue;
                    float d = Ext.FlatDistance(x.npc.transform.position, y.npc.transform.position);
                    if (d < bd) { bd = d; best1 = x; best2 = y; }
                }
            }
            if (best1 == null) return;
            Vector3 pa = best1.npc.transform.position, pb = best2.npc.transform.position;
            Vector3 mid = (pa + pb) * 0.5f, off = pa - pb; off.y = 0f;
            if (off.sqrMagnitude < 0.01f) off = Vector3.right;
            off = off.normalized * 0.75f;
            best1.npc.WalkTo(mid + off); best2.npc.WalkTo(mid - off);
            foreach (var c in new[] { best1, best2 }) { c.chatting = true; c.chatT = 16f; c.npc.ambientTalk = true; }
            if (Random.value < 0.4f) { best1.npc.Express(Mood.Angry, 0.6f, 14f); best2.npc.Express(Mood.Doubt, 0.5f, 14f); }
            else { best1.npc.Express(Mood.Smile, 0.5f, 14f); best2.npc.Express(Mood.Smile, 0.4f, 14f); }
        }

        static bool Chatty(Actor a) =>
            a.Visible && !a.chatting && a.enterT < 0f && a.home.region == Region.Ashford && (a.npc.talk == null || !a.npc.talk.talking)
            && ((a.path != null && a.act == Activity.Going) || (a.path == null && a.act == Activity.Visiting && a.at != null && a.at.kind == PlaceKind.Outdoor));
    }
}
