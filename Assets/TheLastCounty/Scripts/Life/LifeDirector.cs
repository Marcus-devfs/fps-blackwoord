using System.Collections.Generic;
using UnityEngine;

namespace TheLastCounty
{
    /// <summary>
    /// Runs the routines of the people registered in <see cref="People"/> (Fase 3). Created at boot after the story
    /// cast exists, in every chapter: it only needs the valley places, never a chapter. Protected story characters
    /// are refused. A person is only spawned near the player (bubble 120 m in, 150 m out); when they come into the
    /// bubble, or the clock jumps (sleep, loading a save), they are put where the routine says they are now. While
    /// the player is around, they walk the whole way (out of the house, along the road, into the diner and back).
    /// </summary>
    public class LifeDirector : MonoBehaviour
    {
        public static LifeDirector I;
        public const float ShowWithin = 120f, HideBeyond = 150f;

        public class Actor
        {
            public PersonDef def; public PlaceDef home, work;
            public NpcCharacter npc;
            public List<Vector3> toWork, toHome;
            public float walkSeconds;                 // real seconds for the walk at the NPC's pace
            public Activity act = Activity.Asleep;
            public bool inBubble;
            public List<Vector3> path; public int idx = -1;   // walk in progress (null = standing / hidden)
            public bool atWork;                       // at the counter (or the stove) and serving
            public float idleT; public bool atAlt;
            // tests / diagnostics
            public int snaps, jumps; public float maxStep; public Vector3 lastPos;
            public string lastSnap;
        }

        readonly List<Actor> actors = new List<Actor>();
        public IReadOnlyList<Actor> Actors => actors;
        double lastAbsHour = -1;

        public static LifeDirector Create(Transform parent, WorldRefs refs)
        {
            PlacesContent.Register();
            if (!People.ProtectedRegistered) PeopleContent.Register();
            int resolved = refs != null ? PlacesContent.Resolve(refs) : 0;
            var go = new GameObject("LifeDirector");
            go.transform.SetParent(parent, false);
            Shops.Setup(go.transform);
            var d = go.AddComponent<LifeDirector>();
            I = d;
            foreach (var p in People.All)
            {
                if (string.IsNullOrEmpty(p.routine)) continue;
                if (p.storyProtected) { Debug.LogError("[Vida] " + p.id + " é personagem da história: rotinas não podem movê-lo"); continue; }
                var a = d.MakeActor(p);
                if (a != null) d.actors.Add(a);
            }
            Debug.Log("[Vida] " + People.Count + " pessoas (" + CountProtected() + " protegidas), " + resolved + "/" + Places.All.Count + " locais, " + d.actors.Count + " com rotina");
            return d;
        }

        static int CountProtected() { int n = 0; foreach (var p in People.All) if (p.storyProtected) n++; return n; }

        Actor MakeActor(PersonDef p)
        {
            var home = Places.Get(p.home); var work = Places.Get(p.work);
            if (home == null || work == null || !home.resolved || !work.resolved) { Debug.LogWarning("[Vida] " + p.id + ": casa ou trabalho não encontrados no mapa"); return null; }
            if (!CharacterModels.Has(p.model)) Debug.LogWarning("[Vida] " + p.id + ": modelo '" + p.model + "' ausente (usa o corpo genérico)");
            var a = new Actor { def = p, home = home, work = work };
            a.toWork = Places.Route(home, work);
            a.toHome = Places.Route(work, home);
            var npc = NpcCharacter.Create(transform, home.pathOut[0], home.staffYaw, p.displayName, new Color(0.8f, 0.78f, 0.72f), new Color(0.25f, 0.3f, 0.4f), new Color(0.8f, 0.66f, 0.54f), false, p.female, 1f, p.model);
            npc.gameObject.name = "Pessoa_" + p.id;
            a.npc = npc;
            a.walkSeconds = Places.Length(a.toWork) / Mathf.Max(0.5f, npc.moveSpeed);
            p.commuteHours = a.walkSeconds / Mathf.Max(1f, DayNight.I != null ? DayNight.I.NightSecondsPerHour : 42f);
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
            Debug.Log("[Vida] " + p.id + " (" + p.model + "): casa→trabalho " + Places.Length(a.toWork).ToString("0") + " m em " + a.toWork.Count + " pontos, ~" + a.walkSeconds.ToString("0") + " s a pé; " + (Routines.ShiftOf(p, out var sh) ? "sai às " + sh.leave.ToString("0.00") + "h, turno " + sh.start + "–" + sh.end + "h" : "sem turno"));
            return a;
        }

        static string Line(Actor a, int turn)
        {
            string[] s;
            switch (a.act)
            {
                case Activity.ToWork: s = new[] { "Bom dia. A chapa não esquenta sozinha, e às seis tem caminhoneiro batendo na porta.", "Café primeiro, conversa depois. Passa lá na lanchonete." }; break;
                case Activity.Working:
                    s = a.atWork
                        ? new[] { "O que vai ser? Os pedidos são no balcão.", "Sanduíche de presunto saindo. A torta de nozes é de ontem, mas ainda é a melhor do vale.", "Fecho às três. Depois disso, só amanhã." }
                        : new[] { "Já vou, já vou. O balcão é ali." };
                    break;
                case Activity.ToHome: s = new[] { "Turno encerrado. Amanhã às seis tem mais.", "Doze horas em pé. Agora é casa e sofá." }; break;
                default: s = new[] { "Boa noite." }; break;
            }
            return s[turn % s.Length];
        }

        // ------------------------------------------------------------------ queries (shops, tests)

        public Actor ActorOf(string personId) { foreach (var a in actors) if (a.def.id == personId) return a; return null; }

        /// <summary>Someone who works at the place is inside it and serving right now.</summary>
        public bool StaffPresent(PlaceDef place)
        {
            foreach (var a in actors)
                if (a.work == place && a.atWork && a.npc != null && a.npc.gameObject.activeInHierarchy) return true;
            return false;
        }

        public Actor StaffOf(PlaceDef place) { foreach (var a in actors) if (a.work == place) return a; return null; }

        // ------------------------------------------------------------------ update

        void Update()
        {
            var dn = DayNight.I; var pc = PlayerController.I; var gm = GameManager.I;
            if (dn == null || pc == null || gm == null || gm.State == GameState.Loading || gm.State == GameState.Menu) return;
            double abs = dn.day * 24.0 + dn.hour;
            bool jump = lastAbsHour >= 0 && (abs < lastAbsHour - 0.01 || abs - lastAbsHour > 0.2);
            lastAbsHour = abs;
            Vector3 pp = pc.transform.position;
            foreach (var a in actors)
            {
                var st = Routines.Resolve(a.def, dn.day, dn.hour);
                Vector3 anchor = a.npc.gameObject.activeSelf ? a.npc.transform.position : Expected(a, st, dn.hour);
                float d = Ext.FlatDistance(pp, anchor);
                bool want = a.inBubble ? d < HideBeyond : d < ShowWithin;
                if (want != a.inBubble)
                {
                    a.inBubble = want;
                    if (want) Snap(a, st, dn.hour, "entrou na área");
                    else Hide(a);
                }
                else if (a.inBubble && jump) Snap(a, st, dn.hour, "salto no relógio");
                else if (a.inBubble) Step(a, st);
                if (a.npc.gameObject.activeSelf)
                {
                    Vector3 p = a.npc.transform.position;
                    float step = Ext.FlatDistance(p, a.lastPos);
                    if (step > a.maxStep) a.maxStep = step;
                    // more than a walking step can cover this frame: a teleport (NpcCharacter's stuck rescue, or a bug)
                    if (step > a.npc.moveSpeed * Time.deltaTime * 1.5f + 1f) { a.jumps++; Debug.Log("[Vida] " + a.def.id + " pulou " + step.ToString("0.0") + " m (" + a.act + ")"); }
                    a.lastPos = p;
                }
            }
        }

        /// <summary>Where the routine puts the person now (used for the bubble test while they are not spawned).</summary>
        Vector3 Expected(Actor a, RoutineState st, float hour)
        {
            switch (st.activity)
            {
                case Activity.Working: return a.work.staffSpot;
                case Activity.ToWork: return Along(a.toWork, Fraction(a, st, hour));
                case Activity.ToHome: return Along(a.toHome, Fraction(a, st, hour));
                default: return a.home.pathOut[0];
            }
        }

        float Fraction(Actor a, RoutineState st, float hour)
        {
            float realSecs = Mathf.Max(0f, hour - st.since) * Routines.SecondsPerHourAt(hour);
            return Mathf.Clamp01(realSecs / Mathf.Max(1f, a.walkSeconds));
        }

        static Vector3 Along(List<Vector3> pts, float f) => Along(pts, f, out _);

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

        /// <summary>Puts the person where the routine says, without walking (entering the bubble, clock jumps).</summary>
        void Snap(Actor a, RoutineState st, float hour, string why)
        {
            a.snaps++; a.lastSnap = why + " " + st;
            a.act = st.activity; a.path = null; a.idx = -1; a.atWork = false; a.atAlt = false;
            switch (st.activity)
            {
                case Activity.Asleep:
                case Activity.AtHome:
                    a.npc.gameObject.SetActive(false);
                    break;
                case Activity.Working:
                    Show(a, a.work.staffSpot, a.work.staffYaw);
                    a.atWork = true; a.idleT = Random.Range(20f, 40f);
                    break;
                case Activity.ToWork:
                case Activity.ToHome:
                {
                    var pts = st.activity == Activity.ToWork ? a.toWork : a.toHome;
                    float f = Fraction(a, st, hour);
                    if (f >= 1f)
                    {
                        // the walk is over already: at work, or home (hidden)
                        if (st.activity == Activity.ToWork) { Show(a, a.work.staffSpot, a.work.staffYaw); a.atWork = true; a.idleT = Random.Range(20f, 40f); }
                        else a.npc.gameObject.SetActive(false);
                        break;
                    }
                    Vector3 p = Along(pts, f, out int next);
                    Vector3 to = pts[Mathf.Min(next, pts.Count - 1)];
                    Show(a, p, Mathf.Atan2(to.x - p.x, to.z - p.z) * Mathf.Rad2Deg);
                    Walk(a, pts, next);
                    break;
                }
            }
            Debug.Log("[Vida] " + a.def.id + " posicionada (" + why + "): " + st + (a.npc.gameObject.activeSelf ? " em " + a.npc.transform.position.ToString("0.0") : " (dentro de casa)"));
        }

        void Show(Actor a, Vector3 pos, float yaw)
        {
            if (!a.npc.gameObject.activeSelf) a.npc.gameObject.SetActive(true);
            a.npc.Teleport(pos, yaw);
            a.lastPos = a.npc.transform.position;
        }

        void Hide(Actor a)
        {
            a.path = null; a.idx = -1; a.atWork = false;
            if (a.npc.gameObject.activeSelf) a.npc.gameObject.SetActive(false);
        }

        void Walk(Actor a, List<Vector3> pts, int from)
        {
            a.path = pts; a.idx = Mathf.Clamp(from, 0, pts.Count - 1);
            a.npc.WalkTo(pts[a.idx]);
        }

        /// <summary>Normal play inside the bubble: transitions happen in sight, by walking.</summary>
        void Step(Actor a, RoutineState st)
        {
            if (a.npc.talk != null && a.npc.talk.talking) return;
            // routine moved on (by the clock running normally)
            if (st.activity != a.act)
            {
                var prev = a.act; a.act = st.activity;
                if (st.activity == Activity.ToWork && (prev == Activity.AtHome || prev == Activity.Asleep))
                {
                    Show(a, a.toWork[0], a.home.staffYaw);   // steps out from inside the house
                    Walk(a, a.toWork, 1);
                    Debug.Log("[Vida] " + a.def.id + " saiu de casa às " + DayNight.I.ClockText());
                }
                else if (st.activity == Activity.ToHome)
                {
                    a.atWork = false;
                    if (!a.npc.gameObject.activeSelf) Show(a, a.toHome[0], a.work.staffYaw);
                    // leaves from wherever she is in the diner: straight to the first point of the way home
                    Walk(a, a.toHome, a.atAlt ? 0 : 1);
                    Debug.Log("[Vida] " + a.def.id + " saiu do trabalho às " + DayNight.I.ClockText());
                }
                else if (st.activity == Activity.Working && a.path == null && !a.atWork)
                    Snap(a, st, DayNight.I.hour, "turno sem caminhada");
                else if ((st.activity == Activity.AtHome || st.activity == Activity.Asleep) && a.path == null)
                    Hide(a);
            }
            // walking: next point on arrival (NpcCharacter calls back at 0.3 m)
            if (a.path != null)
            {
                if (!a.npc.IsMoving)
                {
                    a.idx++;
                    if (a.idx < a.path.Count) a.npc.WalkTo(a.path[a.idx]);
                    else Arrived(a);
                }
                return;
            }
            // at the diner: mostly at the counter, now and then a few steps to the stove
            if (a.atWork && a.npc.gameObject.activeSelf && !a.npc.IsMoving)
            {
                a.idleT -= Time.deltaTime;
                bool playerAtCounter = PlayerController.I != null && Ext.FlatDistance(PlayerController.I.transform.position, a.work.counter) < 3.5f;
                if (a.atAlt && playerAtCounter) a.idleT = 0f;   // someone at the counter: back to serve
                if (a.idleT <= 0f)
                {
                    a.atAlt = !a.atAlt && !playerAtCounter;
                    var spot = a.atAlt ? a.work.altSpot : a.work.staffSpot;
                    float yaw = a.atAlt ? a.work.altYaw : a.work.staffYaw;
                    a.npc.WalkTo(spot, () => a.npc.Face(yaw));
                    a.idleT = a.atAlt ? Random.Range(8f, 14f) : Random.Range(25f, 45f);
                }
            }
        }

        void Arrived(Actor a)
        {
            bool goingHome = a.path == a.toHome;
            a.path = null; a.idx = -1;
            if (goingHome)
            {
                a.npc.gameObject.SetActive(false);   // inside, door closed behind her
                Debug.Log("[Vida] " + a.def.id + " chegou em casa às " + DayNight.I.ClockText());
            }
            else
            {
                a.atWork = true; a.atAlt = false; a.idleT = Random.Range(25f, 45f);
                a.npc.Face(a.work.staffYaw);
                Debug.Log("[Vida] " + a.def.id + " chegou ao trabalho às " + DayNight.I.ClockText());
            }
        }
    }
}
