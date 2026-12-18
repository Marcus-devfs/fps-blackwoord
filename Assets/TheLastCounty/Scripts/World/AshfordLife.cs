using System;
using System.Collections.Generic;
using UnityEngine;

namespace TheLastCounty
{
    /// <summary>
    /// Ashford going about its day without Harper: people on the sidewalks of Main Street and Elm Street (home at night,
    /// a couple of night owls at the diner), deputy Ortega walking his beat, cars on Route 9 (one stops at the pumps),
    /// a pickup working the railway street, a patrol car at night, and small street scenes. Cars stop for the player.
    /// Everything sleeps when Harper is far away; <see cref="RegionStreamer"/> hides the far town's renderers.
    /// </summary>
    public class AshfordLife : MonoBehaviour
    {
        public static AshfordLife I;
        static bool F(string f) => GameEvents.Has(f);

        class Walker
        {
            public NpcCharacter npc; public Vector3[] route; public int idx; public float wait; public bool nightOwl, hidden;
            public Vector3 owlSpot; public float owlYaw;
            public float waitMin = 1.5f, waitMax = 9f;   // workers stop longer: they are at their job
            public string job;
        }
        class RoadCar
        {
            public GameObject go; public Vector3[] pts; public float[] waits; public int idx; public float speed, cur, wait, yaw;
            public Func<bool> active; public AudioSource engine;
            public Light head; public GameObject glow;   // night headlights, made the first time it gets dark
        }

        /// <summary>Traffic cars light up from dusk: one spot light per car (only near the camera) and glowing lamps.</summary>
        static void Headlights(RoadCar c, bool on)
        {
            if (c.head == null)
            {
                if (!on) return;
                // the front of the car, from the meshes it is drawn with (the pack shells are fitted to the car root)
                float front = 2.2f, top = 0.7f, half = 0.8f;
                bool any = false;
                foreach (var mf in c.go.GetComponentsInChildren<MeshFilter>())
                {
                    var r = mf.GetComponent<Renderer>();
                    if (r == null || !r.enabled || mf.sharedMesh == null) continue;
                    var b = mf.sharedMesh.bounds;
                    for (int i = 0; i < 8; i++)
                    {
                        Vector3 corner = b.center + Vector3.Scale(b.extents, new Vector3((i & 1) == 0 ? -1 : 1, (i & 2) == 0 ? -1 : 1, (i & 4) == 0 ? -1 : 1));
                        Vector3 l = c.go.transform.InverseTransformPoint(mf.transform.TransformPoint(corner));
                        if (!any) { front = l.z; half = Mathf.Abs(l.x); any = true; }
                        else { front = Mathf.Max(front, l.z); half = Mathf.Max(half, Mathf.Abs(l.x)); }
                    }
                }
                if (!any || front < 1.2f || front > 3.5f) front = 2.2f;
                half = Mathf.Clamp(half, 0.6f, 1.1f);
                var lgo = new GameObject("TrafficHeadlight");
                lgo.transform.SetParent(c.go.transform, false);
                lgo.transform.localPosition = new Vector3(0f, top, front + 0.15f);
                lgo.transform.localRotation = Quaternion.Euler(6f, 0f, 0f);
                var l2 = lgo.AddComponent<Light>();
                l2.type = LightType.Spot; l2.range = 30f; l2.spotAngle = 75f; l2.innerSpotAngle = 35f; l2.intensity = 45f;
                l2.color = new Color(1f, 0.93f, 0.78f); l2.shadows = LightShadows.None;
                c.head = l2;
                c.glow = new GameObject("TrafficLampGlow");
                c.glow.transform.SetParent(c.go.transform, false);
                foreach (float sx in new[] { -1f, 1f })
                {
                    Prim.Part(c.glow.transform, PrimitiveType.Cube, new Vector3(sx * (half - 0.25f), top, front + 0.01f), new Vector3(0.26f, 0.12f, 0.03f), WM.Headlight, null, "headlamp", false);
                }
            }
            if (c.glow.activeSelf != on) c.glow.SetActive(on);
            bool lit = on;
            var cam = Camera.main;
            if (lit && cam != null) lit = (cam.transform.position - c.go.transform.position).sqrMagnitude < DayNight.LampLightRange * DayNight.LampLightRange;
            if (c.head.enabled != lit) c.head.enabled = lit;
        }

        readonly List<Walker> walkers = new List<Walker>();
        readonly List<RoadCar> cars = new List<RoadCar>();
        Func<bool> ortegaFree; NpcCharacter ortega; Action ortegaBack;
        readonly Vector3[] beat = new Vector3[4]; int beatIdx; float beatWait; bool onBeat;
        float sceneT = 40f, sceneLeft; Walker sceneA, sceneB;
        bool asleep;
        public bool OrtegaOnBeat => onBeat;
        /// <summary>Waypoints of every traffic car (smoke test: lanes must not cross parked cars).</summary>
        public IEnumerable<Vector3[]> TrafficPaths { get { foreach (var c in cars) yield return c.pts; } }
        /// <summary>Tests: the traffic cars themselves.</summary>
        public IEnumerable<GameObject> TrafficCars { get { foreach (var c in cars) if (c.go != null) yield return c.go; } }
        Rng rng = new Rng(9091);

        public void Init(NpcCharacter ortegaNpc, Func<bool> ortegaAllowed, Action returnOrtega)
        {
            I = this;
            ortega = ortegaNpc; ortegaFree = ortegaAllowed; ortegaBack = returnOrtega;
            beat[0] = G(852f, 14.6f); beat[1] = G(905f, 14.6f); beat[2] = G(958f, 14.6f); beat[3] = G(905f, 25.4f);

            // ---------------- people (only Ashford's own faces; the important characters live in Chapter3.cs)
            string[] men = { "Hal Hutchins", "Rudy Okoro", "Ned Simms", "Marcus Bell" };
            string[] women = { "Darlene Fisk", "Ivy Moreau", "Betty Lund" };
            Walk(men[0], "ash_m0", false, new[] { G(840f, 26.6f), G(880f, 26.6f), G(925f, 26.6f), G(960f, 26.6f) }, false);
            Walk(men[1], "ash_m2", false, new[] { G(965f, 13.4f), G(920f, 13.4f), G(870f, 13.4f), G(835f, 13.4f) }, true, G(866f, 27.4f), 200f);
            Walk(women[0], "ash_f1", true, new[] { G(870f, 13.4f), G(900f, 13.4f), G(940f, 13.4f), G(985f, 18f), G(985.5f, 60f) }, false);
            Walk(men[2], "ash_m0", false, new[] { G(984f, 48f), G(985f, 90f), G(986f, 128f), G(985f, 90f) }, false);
            Walk(women[1], "ash_f1", true, new[] { G(997f, 130f), G(997f, 90f), G(996f, 48f), G(990f, 26.6f), G(950f, 26.6f) }, true, G(868f, 27.6f), 160f);
            Walk(men[3], "ash_m2", false, new[] { G(1003f, -70f), G(980f, -78f), G(968f, -40f), G(966f, 8f) }, false);
            Walk(women[2], "ash_f1", true, new[] { G(820f, 13.4f), G(806f, 8f), G(820f, 13.4f), G(850f, 13.4f) }, false);

            // ---------------- people at work (built with the same MakeHuman + CMU motion pipeline as everyone else)
            Work("Frank Delaney", "ash_butcher", false, "açougueiro do mercado", 8f, 22f, G(912.5f, 26.7f), G(917.5f, 26.7f), G(915f, 25.6f));
            Work("Roy Tanner", "ash_carpenter", false, "carpinteiro da loja de ferragens", 6f, 18f, G(893f, 26.7f), G(898.5f, 26.7f), G(896f, 25.4f), G(889f, 26.7f));
            Work("Owen Park", "ash_clerk", false, "atendente do Copper Kettle", 6f, 16f, G(875f, 26.7f), G(880f, 26.7f), G(877.5f, 25.6f));
            Work("Andre Wallace", "ash_guard", false, "segurança do cinema", 10f, 25f, G(911f, 13.3f), G(917f, 13.3f));
            Work("Loretta Banks", "ash_guardf", true, "segurança do fórum", 10f, 25f, G(933.5f, 13.3f), G(939.5f, 13.3f), G(936.5f, 14.4f));
            Work("Claire Dunmore", "ash_traveler", true, "hóspede da pensão", 4f, 12f, G(858f, 13.4f), G(845f, 13.4f), G(858f, 13.4f), G(872f, 13.4f));
            Work("Mel Tucker", "ash_postman", false, "carteiro", 3f, 7f, G(842f, 26.7f), G(856f, 26.7f), G(877f, 26.7f), G(896f, 26.7f), G(915f, 26.7f),
                G(940f, 26.7f), G(940f, 13.3f), G(914f, 13.3f), G(880f, 13.3f), G(858f, 13.3f), G(842f, 13.3f));
            // farm hands on the Mill Road farms (Walt Kowalski and Mae Brennan stay in Chapter3.cs, untouched)
            var fa = WorldMap.AshFarmA; var fb = WorldMap.AshFarmB;
            Work("Hector Ruiz", "ash_farmer", false, "peão do Sítio Kowalski", 8f, 20f, G(fa.x + 9f, fa.y + 4f), G(fa.x + 11f, fa.y + 14f), G(fa.x - 6f, fa.y + 11f), G(fa.x + 20f, fa.y - 8f));
            Work("Carol Brennan", "ash_farmwife", true, "nora da Mae Brennan", 8f, 20f, G(fb.x + 8f, fb.y - 10f), G(fb.x + 12f, fb.y + 2f), G(fb.x - 8f, fb.y - 9f));

            // ---------------- traffic
            var r9 = WorldMap.Roads[0];
            var east = Lane(r9, 712f, 1130f, true, 2.0f);
            var west = Lane(r9, 712f, 1130f, false, 2.0f);
            var loop = new List<Vector3>(east); loop.AddRange(west);
            AddCar(loop.ToArray(), null, 11f, WM.CarBlue, false, false, 0, () => true);
            // two more daytime cars on the same loop, spaced out (they stop behind each other, never overtake)
            AddCar(loop.ToArray(), null, 9.5f, WM.CarWhite, false, false, loop.Count * 2 / 3, () => DayNight.I == null || !DayNight.I.IsNight);
            AddCar(loop.ToArray(), null, 8.5f, WM.CarRed, false, true, loop.Count / 2, () => DayNight.I == null || !DayNight.I.IsNight);
            // the second car stops at the Ashford Fuel pumps on its way east
            var fuelLoop = new List<Vector3>(); var fuelWaits = new List<float>();
            foreach (var p in west) { fuelLoop.Add(p); fuelWaits.Add(0f); }
            foreach (var p in east)
            {
                if (p.x > 790f && fuelLoop.Count > 0 && fuelLoop[fuelLoop.Count - 1].x <= 790f)
                {
                    fuelLoop.Add(G(796f, 18.2f)); fuelWaits.Add(0f);
                    fuelLoop.Add(G(801f, 11.4f)); fuelWaits.Add(0f);
                    fuelLoop.Add(G(806f, 11.2f)); fuelWaits.Add(14f);   // filling up beside the pumps
                    fuelLoop.Add(G(812f, 11.6f)); fuelWaits.Add(0f);
                    fuelLoop.Add(G(816f, 17.8f)); fuelWaits.Add(0f);
                }
                fuelLoop.Add(p); fuelWaits.Add(0f);
            }
            AddCar(fuelLoop.ToArray(), fuelWaits.ToArray(), 10f, WM.CarRed, false, true, fuelLoop.Count / 2, () => DayNight.I == null || !DayNight.I.IsNight);
            // night patrol (state police loan to Ashford, or Mercer's own car)
            AddCar(loop.ToArray(), null, 8f, WM.CarPolice, true, false, loop.Count / 3, () => DayNight.I != null && DayNight.I.IsNight && (!F("c3_siege_started") || F("mission_done_c3_siege")));
            // the yard pickup on the railway street
            var rail = WorldMap.Roads.Find(r => r.name == "Rua da Ferrovia");
            if (rail != null)
            {
                var a = Lane(rail, -1e4f, 1e4f, true, 1.7f, true); var b = Lane(rail, -1e4f, 1e4f, false, 1.7f, true);
                var path = new List<Vector3>(a); path.AddRange(b);
                var w = new float[path.Count]; w[a.Count - 1] = 20f; w[path.Count - 1] = 12f;
                AddCar(path.ToArray(), w, 7f, WM.CarWhite, false, true, 0, () => DayNight.I == null || !DayNight.I.IsNight);
            }
            // realistic shells (sedans, SUVs, pickups) on the moving cars: looks only, routes and colliders stay
            Physics.SyncTransforms();
            ExternalWorldDressing.DressTraffic(transform);
        }

        static Vector3 G(float x, float z) => WorldMap.Ground(new Vector2(x, z));

        void Walk(string name, string model, bool female, Vector3[] route, bool owl, Vector3 owlSpot = default, float owlYaw = 0f)
        {
            var skin = Color.Lerp(new Color(0.92f, 0.76f, 0.64f), new Color(0.45f, 0.3f, 0.22f), Mathf.Abs(name.GetHashCode() % 100) / 140f);
            Physics.SyncTransforms();
            for (int i = 0; i < route.Length; i++) route[i].y = Ext.StandHeight(route[i], route[i].y);
            var npc = NpcCharacter.Create(transform, route[0], 0f, name, new Color(0.4f, 0.4f, 0.4f), new Color(0.25f, 0.25f, 0.3f), skin, false, female, 1f, model);
            int turn = 0;
            npc.SetLines(() =>
            {
                var l = new List<DialogueLine>();
                if (turn == 0) { var gr = Reputation.Greeting(name); if (gr != null) l.Add(new DialogueLine(name, gr)); }
                l.Add(new DialogueLine(name, turn % 2 == 1 ? (Rumor() ?? Small(name, turn)) : Small(name, turn)));
                turn++;
                return l.ToArray();
            });
            walkers.Add(new Walker { npc = npc, route = route, idx = 1, wait = rng.Range(0f, 6f), nightOwl = owl, owlSpot = owlSpot, owlYaw = owlYaw });
        }

        /// <summary>A townsperson at their job: a short beat near the workplace with long stops, home at night.</summary>
        void Work(string name, string model, bool female, string job, float waitMin, float waitMax, params Vector3[] route)
        {
            Walk(name, model, female, route, false);
            var w = walkers[walkers.Count - 1];
            w.waitMin = waitMin; w.waitMax = waitMax; w.job = job;
            w.wait = rng.Range(0f, waitMax);
            int turn = 0;
            w.npc.SetLines(() =>
            {
                var l = new List<DialogueLine>();
                if (turn == 0) { var gr = Reputation.Greeting(name); if (gr != null) l.Add(new DialogueLine(name, gr)); }
                string own = JobLine(model, turn);
                l.Add(new DialogueLine(name, turn % 3 == 2 ? (Rumor() ?? own) : own));
                turn++;
                return l.ToArray();
            });
        }

        static string JobLine(string model, int turn)
        {
            string[] s;
            switch (model)
            {
                case "ash_butcher": s = new[] { "Carne chega de Millbrook terça e sexta. Depois disso, só o que sobrou.", "Se quiser costela, chegue cedo. O pessoal do pátio leva tudo." }; break;
                case "ash_carpenter": s = new[] { "Tô reformando a varanda da pensão. Madeira boa está cara, investigador.", "Prego, serrote e paciência. O resto é conversa." }; break;
                case "ash_clerk": s = new[] { "O café do Copper Kettle é ralo, mas é quente. Já é alguma coisa.", "Anoto os pedidos e escuto tudo. Numa cidade pequena, o balcão sabe mais que o jornal." }; break;
                case "ash_guard": s = new[] { "O cinema fechou, mas o dono paga pra ninguém arrombar. Então eu fico aqui.", "Movimento estranho? Só caminhão. Sempre caminhão." }; break;
                case "ash_guardf": s = new[] { "Fórum só abre com audiência marcada. Hoje, nada na pauta.", "O juiz Pike chega às oito em ponto. Dá pra acertar o relógio por ele." }; break;
                case "ash_traveler": s = new[] { "Estou de passagem. A pensão é limpa e a dona não faz perguntas.", "Vim fotografar a ponte do rio Ash. Dizem que tem cem anos." }; break;
                case "ash_postman": s = new[] { "Correspondência pra metade da rua. A outra metade só recebe conta.", "Conheço cada caixa de correio desta cidade. E cada cachorro também." }; break;
                case "ash_farmer": s = new[] { "O seu Walt me paga por dia. Cerca, feno e vaca, nessa ordem.", "Cerca caída é o que não falta por aqui. Arrumo uma, cai outra." }; break;
                case "ash_farmwife": s = new[] { "A Mae não para quieta. Eu cuido das galinhas pra ela descansar um pouco.", "Se for falar com a Mae, fale alto. Ela finge que não ouve quando não quer." }; break;
                default: s = new[] { "Bom dia, investigador." }; break;
            }
            return s[turn % s.Length];
        }

        /// <summary>Tests: the people at work, with where they started.</summary>
        public IEnumerable<NpcCharacter> Workers { get { foreach (var w in walkers) if (w.job != null && w.npc != null) yield return w.npc; } }

        static string Small(string name, int turn)
        {
            string[] s =
            {
                "Ashford é cidade de caminhão, investigador. Se não for da Voss, é pra Voss.",
                "O Sal faz a melhor torta de pêssego deste lado do rio. Não conta pra ninguém de Blackwood.",
                "Meu cunhado trabalha no pátio. Diz que de noite tem mais movimento que de dia. Vai entender.",
                "A ponte do rio Ash tem cem anos. Dizem que um dia cai com um caminhão em cima.",
                "Se o senhor vier de Blackwood, cuidado no Passo do Corvo à noite. A neblina engole a estrada.",
                "O Cinema Rex fechou em 87. Eu dei o meu primeiro beijo naquela última fileira.",
            };
            return s[Mathf.Abs(name.GetHashCode() + turn) % s.Length];
        }

        /// <summary>What Ashford talks about, following the story (null = nothing new).</summary>
        static string Rumor()
        {
            if (F("c3_finished"))
                return F("voss_bribed") ? "Dizem que o senhor e o Voss fizeram as pazes. Engraçado... os caminhões voltaram a rodar de madrugada."
                    : F("voss_convicted") ? "O Voss preso. Eu juro que vi a minha vizinha chorar — de alívio. Ninguém sabia o quanto devia a ele até ele sumir."
                    : "O Voss continua lá no morro, mas não dá mais bom-dia pra ninguém. Alguma coisa mudou, investigador.";
            if (F("mission_done_c3_siege")) return "Tiroteio na delegacia! Em Ashford! O Ortega diz que foi o senhor que segurou a porta.";
            if (F("mercer_arrested")) return "O chefe Mercer numa cela da própria delegacia. A cidade não fala de outra coisa.";
            if (F("reed_freed")) return "O Thomas Reed voltou pra casa todo machucado. A Ellen não deixa ninguém chegar perto.";
            if (F("mission_done_c3_witness")) return "Atiraram na Rosa da lavanderia. A Rosa! Que mal aquela moça fez pra alguém?";
            if (F("mission_done_c3_depot")) return "Dizem que o senhor entrou no Depósito 3. Ninguém entra no Depósito 3.";
            if (F("c3r_started")) return "O contador do Voss sumiu, né? O Reed. Gente boa. A mulher dele está desesperada.";
            if (F("water_shared")) return "A Mae Brennan e o Walt Kowalski dividindo água. Se o senhor fez isso, faz milagre também.";
            if (F("hiker_rescued")) return "A moça da trilha está na pensão, com o pé enfaixado. Fotografa passarinho, dizem.";
            return null;
        }

        /// <summary>A lane along a road (right-hand traffic), optionally limited to an x range.</summary>
        static List<Vector3> Lane(WorldMap.Road r, float x0, float x1, bool forward, float offset, bool all = false)
        {
            var src = new List<Vector2>();
            foreach (var p in r.pts) if (all || (p.x >= x0 && p.x <= x1)) src.Add(p);
            if (!forward) src.Reverse();
            var outp = new List<Vector3>();
            for (int i = 0; i < src.Count; i++)
            {
                Vector2 d = (i + 1 < src.Count ? src[i + 1] - src[i] : src[i] - src[i - 1]).normalized;
                Vector2 right = new Vector2(d.y, -d.x);
                // subdivide long segments so the cars follow the terrain smoothly
                Vector2 a = src[i] + right * offset;
                outp.Add(WorldMap.Ground(a));
                if (i + 1 < src.Count)
                {
                    Vector2 b = src[i + 1] + right * offset;
                    int n = Mathf.FloorToInt(Vector2.Distance(a, b) / 12f);
                    for (int k = 1; k < n; k++) outp.Add(WorldMap.Ground(Vector2.Lerp(a, b, k / (float)n)));
                }
            }
            return outp;
        }

        void AddCar(Vector3[] pts, float[] waits, float speed, Material paint, bool police, bool pickup, int startIdx, Func<bool> active)
        {
            if (pts.Length < 2) return;
            startIdx = Mathf.Clamp(startIdx, 0, pts.Length - 1);
            var go = Props.Car(transform, pts[startIdx], 0f, paint, police, false, pickup, false);
            if (go == null) return;
            var c = new RoadCar { go = go, pts = pts, waits = waits, idx = (startIdx + 1) % pts.Length, speed = speed, active = active };
            if (SoundBank.I != null && SoundBank.I.EngineIdle != null)
            {
                var src = go.AddComponent<AudioSource>();
                src.clip = SoundBank.I.EngineIdle; src.loop = true; src.spatialBlend = 1f; src.volume = 0.28f;
                src.minDistance = 3f; src.maxDistance = 38f; src.rolloffMode = AudioRolloffMode.Linear; src.dopplerLevel = 0f;
                src.Play();
                c.engine = src;
            }
            cars.Add(c);
        }

        void Update()
        {
            var p = PlayerController.I;
            if (p == null || GameManager.I == null || GameManager.I.State != GameState.Playing) return;
            Vector3 pp = p.transform.position;
            bool far = pp.x < WorldMap.AshfordWest - 120f || pp.z < WorldMap.CoreMinZ - 30f;
            if (far != asleep)
            {
                asleep = far;
                foreach (var w in walkers) if (w.npc != null) w.npc.gameObject.SetActive(!far && !w.hidden);
                foreach (var c in cars) if (c.go != null) c.go.SetActive(!far && c.active());
            }
            if (asleep) return;
            float dt = Time.deltaTime;
            float hr = DayNight.I != null ? DayNight.I.hour : 12f;
            bool night = hr < 6.5f || hr >= 21.5f;
            UpdateWalkers(dt, night);
            UpdateOrtega(dt, hr);
            foreach (var c in cars) UpdateCar(c, dt, pp);
            UpdateScene(dt, pp, night);
        }

        void UpdateWalkers(float dt, bool night)
        {
            foreach (var w in walkers)
            {
                if (w.npc == null) continue;
                bool hide = night && !w.nightOwl;
                if (hide != w.hidden)
                {
                    w.hidden = hide;
                    w.npc.gameObject.SetActive(!hide);
                    if (!hide) w.npc.Teleport(w.route[0], 0f);
                }
                if (hide || w.npc.talk.talking || w == sceneA || w == sceneB) continue;
                if (night && w.nightOwl)
                {
                    if (Ext.FlatDistance(w.npc.transform.position, w.owlSpot) > 0.8f) w.npc.WalkTo(w.owlSpot);
                    else { w.npc.ambientTalk = true; }
                    continue;
                }
                w.npc.ambientTalk = false;
                if (w.wait > 0f) { w.wait -= dt; continue; }
                Vector3 t = w.route[w.idx];
                if (Ext.FlatDistance(w.npc.transform.position, t) < 0.9f)
                {
                    w.idx = (w.idx + 1) % w.route.Length;
                    w.wait = rng.Range(w.waitMin, w.waitMax);
                }
                else w.npc.WalkTo(t);
            }
        }

        void UpdateOrtega(float dt, float hr)
        {
            if (ortega == null) return;
            bool want = hr >= 9f && hr < 17.5f && ortegaFree != null && ortegaFree();
            if (want != onBeat)
            {
                onBeat = want;
                if (!want) ortegaBack?.Invoke();
                else beatIdx = 0;
            }
            if (!onBeat || ortega.talk.talking || !ortega.gameObject.activeInHierarchy) return;
            if (beatWait > 0f) { beatWait -= dt; return; }
            Vector3 t = beat[beatIdx];
            if (Ext.FlatDistance(ortega.transform.position, t) < 1f) { beatIdx = (beatIdx + 1) % beat.Length; beatWait = rng.Range(6f, 16f); }
            else ortega.WalkTo(t);
        }

        void UpdateCar(RoadCar c, float dt, Vector3 player)
        {
            if (c.go == null) return;
            bool on = c.active();
            if (on != c.go.activeSelf) c.go.SetActive(on);
            if (!on) return;
            Headlights(c, DayNight.I != null && DayNight.I.Night01 > 0.3f);
            if (c.wait > 0f) { c.wait -= dt; c.cur = 0f; if (c.engine != null) c.engine.pitch = 0.8f; return; }
            Vector3 pos = c.go.transform.position;
            Vector3 tgt = c.pts[c.idx];
            Vector3 dir = tgt - pos; dir.y = 0f;
            float dist = dir.magnitude;
            Vector3 fwd = c.go.transform.forward;
            // stop for the player (on foot or in the truck), and for the other cars
            bool blocked = false;
            Vector3 toP = player - pos; toP.y = 0f;
            // only when the player is in the car's path: someone on the sidewalk ahead used to stop it for good
            float ahead = Vector3.Dot(fwd, toP), side = Mathf.Abs(Vector3.Dot(c.go.transform.right, toP));
            if (ahead > 0f && ahead < 10f && side < 2.4f) blocked = true;
            // and for the player's truck left in the lane with nobody in it (driven, the player check above covers it):
            // driving through it used to throw it out of the road and wreck it
            if (!blocked && Vehicle.PlayerTruck != null && !Vehicle.PlayerTruck.Driving && Vehicle.PlayerTruck.gameObject.activeInHierarchy)
            {
                Vector3 toT = Vehicle.PlayerTruck.transform.position - pos; toT.y = 0f;
                float at = Vector3.Dot(fwd, toT), st = Mathf.Abs(Vector3.Dot(c.go.transform.right, toT));
                if (at > 0f && at < 12.5f && st < 2.6f) blocked = true;
            }
            if (!blocked)
                foreach (var o in cars)
                {
                    if (o == c || o.go == null || !o.go.activeSelf) continue;
                    Vector3 to = o.go.transform.position - pos; to.y = 0f;
                    // a car ahead in this lane (an oncoming car one lane over used to fall in the old cone: both waited forever)
                    float a = Vector3.Dot(fwd, to), sd = Mathf.Abs(Vector3.Dot(c.go.transform.right, to));
                    if (a > 0f && a < 9f && sd < 2.2f) { blocked = true; break; }
                }
            float want = blocked ? 0f : c.speed * (dist < 6f && c.waits != null && c.waits[c.idx] > 0f ? 0.4f : 1f);
            c.cur = Mathf.MoveTowards(c.cur, want, (want < c.cur ? 9f : 3f) * dt);
            if (c.engine != null) c.engine.pitch = 0.8f + c.cur / 14f;
            float step = c.cur * dt;
            if (dist <= Mathf.Max(step, 0.3f))
            {
                if (c.waits != null && c.waits[c.idx] > 0f) c.wait = c.waits[c.idx];
                c.idx = (c.idx + 1) % c.pts.Length;
                // a big jump means the loop wrapped around (out of sight at the edges of town): teleport
                if (Vector3.Distance(tgt, c.pts[c.idx]) > 40f) tgt = c.pts[c.idx];
                pos = tgt;
            }
            else pos += dir / dist * step;
            if (dist > 0.2f) c.yaw = Mathf.Atan2(dir.x, dir.z) * Mathf.Rad2Deg;
            pos.y = WorldMap.Height(pos.x, pos.z);
            c.go.transform.position = pos;
            c.go.transform.rotation = Quaternion.Slerp(c.go.transform.rotation, Quaternion.Euler(Pitch(pos, c.yaw), c.yaw, 0f), dt * 3f);
        }

        /// <summary>Nose-up/down angle of a car standing at p, from the road height under its axles.</summary>
        public static float Pitch(Vector3 p, float yaw)
        {
            Vector3 f = Quaternion.Euler(0f, yaw, 0f) * Vector3.forward * 1.6f;
            float hf = WorldMap.Height(p.x + f.x, p.z + f.z), hr = WorldMap.Height(p.x - f.x, p.z - f.z);
            return Mathf.Clamp(-Mathf.Atan2(hf - hr, 3.2f) * Mathf.Rad2Deg, -12f, 12f);
        }

        /// <summary>Small street scenes: two people stop to argue or gossip; a dog barks on Elm Street.</summary>
        void UpdateScene(float dt, Vector3 pp, bool night)
        {
            if (sceneLeft > 0f)
            {
                sceneLeft -= dt;
                if (sceneLeft <= 0f) { if (sceneA != null) sceneA.npc.ambientTalk = false; if (sceneB != null) sceneB.npc.ambientTalk = false; sceneA = sceneB = null; }
                return;
            }
            sceneT -= dt;
            if (sceneT > 0f) return;
            sceneT = rng.Range(50f, 110f);
            if (pp.x < 780f) return;
            if (rng.Range(0f, 1f) < 0.35f)
            {
                if (SoundBank.I != null && SoundBank.I.DogBark != null)
                    AudioManager.At(SoundBank.I.DogBark, G(rng.Range(980f, 1004f), rng.Range(50f, 125f)), 0.7f, 0.1f, 4f, 70f);
                return;
            }
            if (night) return;
            // pick the two walkers closest to the player and have them chat on the spot
            Walker a = null, b = null; float da = 1e9f, db = 1e9f;
            foreach (var w in walkers)
            {
                if (w.npc == null || w.hidden || !w.npc.gameObject.activeSelf || w.npc.talk.talking) continue;
                float d = Ext.FlatDistance(w.npc.transform.position, pp);
                if (d < da) { b = a; db = da; a = w; da = d; } else if (d < db) { b = w; db = d; }
            }
            if (a == null || b == null || da > 45f) return;
            Vector3 mid = (a.npc.transform.position + b.npc.transform.position) * 0.5f;
            Vector3 off = a.npc.transform.position - b.npc.transform.position; off.y = 0f;
            if (off.sqrMagnitude < 0.01f) off = Vector3.right;
            off = off.normalized * 0.75f;
            a.npc.WalkTo(mid + off); b.npc.WalkTo(mid - off);
            a.npc.ambientTalk = b.npc.ambientTalk = true;
            if (rng.Range(0f, 1f) < 0.4f) { a.npc.Express(Mood.Angry, 0.6f, 14f); b.npc.Express(Mood.Doubt, 0.5f, 14f); }
            else { a.npc.Express(Mood.Smile, 0.5f, 14f); b.npc.Express(Mood.Smile, 0.4f, 14f); }
            sceneA = a; sceneB = b; sceneLeft = 16f;
        }
    }

    /// <summary>
    /// Area streaming for the two towns: when Harper is on the far side of the Crow Pass, the other town's renderers are
    /// switched off (colliders, lights and logic stay, so nothing falls or breaks). Hysteresis avoids flicker at the pass.
    /// </summary>
    public class RegionStreamer : MonoBehaviour
    {
        class Region { public Renderer[] rends; public Vector2 center; public float showWithin, hideBeyond; public bool shown = true; }
        readonly List<Region> regions = new List<Region>();
        float t;

        public void Add(Transform root, Vector2 center, float showWithin, float hideBeyond)
        {
            if (root == null) return;
            var all = root.GetComponentsInChildren<Renderer>(true);
            var keep = new HashSet<Renderer>(Props.NightEmissives);   // DayNight owns those
            var list = new List<Renderer>();
            foreach (var r in all)
            {
                if (r == null || !r.enabled || keep.Contains(r)) continue;
                // things that move between regions keep their own visibility: the player's truck (built under
                // Blackwood's town root) vanished on the bridge when Blackwood was hidden
                if (r.GetComponentInParent<Vehicle>(true) != null || r.GetComponentInParent<Rigidbody>(true) != null) continue;
                list.Add(r);
            }
            regions.Add(new Region { rends = list.ToArray(), center = center, showWithin = showWithin, hideBeyond = hideBeyond });
        }

        public int HiddenCount { get { int n = 0; foreach (var r in regions) if (!r.shown) n++; return n; } }
        /// <summary>Tests: true if this renderer is managed (can be hidden) by a region.</summary>
        public bool Manages(Renderer x) { foreach (var r in regions) foreach (var rd in r.rends) if (rd == x) return true; return false; }

        void Update()
        {
            t -= Time.deltaTime;
            if (t > 0f) return;
            t = 0.5f;
            var cam = Camera.main;
            if (cam == null) return;
            Vector2 p = new Vector2(cam.transform.position.x, cam.transform.position.z);
            foreach (var r in regions)
            {
                float d = Vector2.Distance(p, r.center);
                bool want = r.shown ? d < r.hideBeyond : d < r.showWithin;
                if (want == r.shown) continue;
                r.shown = want;
                foreach (var rd in r.rends) if (rd != null) rd.enabled = want;
            }
        }
    }
}
