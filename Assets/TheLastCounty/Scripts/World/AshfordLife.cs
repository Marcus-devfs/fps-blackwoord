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
            public GameObject go; public TrafficDriver driver; public Func<bool> active; public AudioSource engine;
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
        public IEnumerable<Vector3[]> TrafficPaths { get { foreach (var c in cars) yield return c.driver.path.pts; } }
        /// <summary>Tests: the traffic cars themselves.</summary>
        public IEnumerable<GameObject> TrafficCars { get { foreach (var c in cars) if (c.go != null) yield return c.go; } }
        /// <summary>Tests: the drivers.</summary>
        public IEnumerable<TrafficDriver> Drivers { get { foreach (var c in cars) yield return c.driver; } }
        Rng rng = new Rng(9091);

        public void Init(NpcCharacter ortegaNpc, Func<bool> ortegaAllowed, Action returnOrtega)
        {
            I = this;
            ortega = ortegaNpc; ortegaFree = ortegaAllowed; ortegaBack = returnOrtega;
            beat[0] = G(852f, 14.6f); beat[1] = G(905f, 14.6f); beat[2] = G(958f, 14.6f); beat[3] = G(905f, 25.4f);

            // ---------------- people: Ashford's residents (the seven on the sidewalks and the nine at work) live by their
            // routines in LifeDirector since Fase 3 (People / Places / Routines): home, work, the diner, the square.
            // The story characters stay in Chapter3.cs, untouched.

            // ---------------- traffic
            // Route 9 from just east of the bridge's shoulder (the valley's traffic turns at x 752) to the last houses: one loop,
            // turning round where the verge is wide enough, never on the spot
            Physics.SyncTransforms();
            var r9 = WorldMap.Roads[0]; const float LaneAt = 1.8f;
            float U(float x) => TrafficPath.AtX(r9, x); bool Day() => DayNight.I == null || !DayNight.I.IsNight;
            var loop = TrafficPath.Loop(r9, U(774f), U(1126f), 24f, LaneAt);
            AddCar(loop, 0.02f, 11f, WM.CarBlue, false, false, () => true);
            AddCar(loop, 0.36f, 9.5f, WM.CarWhite, false, false, Day);
            AddCar(loop, 0.7f, 8.5f, WM.CarRed, false, true, Day);
            // the fourth one stops at the Ashford Fuel pumps on its way east
            var pumps = new[] { new Vector2(794f, 20.4f), new Vector2(798.5f, 16.6f), new Vector2(801.5f, 12.6f), new Vector2(806f, 11.2f), new Vector2(811f, 11.4f), new Vector2(815f, 13.6f), new Vector2(819.5f, 17f), new Vector2(826f, 18.4f) };
            var fuel = TrafficPath.Loop(r9, U(774f), U(1126f), 0f, LaneAt, (U(793f), U(828f), pumps, 3, 14f));
            AddCar(fuel, 0.52f, 10f, WM.CarRed, false, true, Day);
            // night patrol (state police loan to Ashford, or Mercer's own car)
            AddCar(loop, 0.55f, 8f, WM.CarPolice, true, false, () => DayNight.I != null && DayNight.I.IsNight && (!F("c3_siege_started") || F("mission_done_c3_siege")));
            // the yard pickup on the railway street (turns short of Route 9: it used to swing round in the middle of the junction)
            var rail = WorldMap.Roads.Find(r => r.name == "Rua da Ferrovia");
            if (rail != null) AddCar(TrafficPath.Loop(rail, 20f, TrafficPath.Length(rail) - 8f, 24f, 1.7f, null, 18f), 0.3f, 7f, WM.CarWhite, false, true, Day);
            // realistic shells (sedans, SUVs, pickups) on the moving cars: looks only, routes and colliders stay
            Physics.SyncTransforms();
            ExternalWorldDressing.DressTraffic(transform);
        }

        static Vector3 G(float x, float z) => WorldMap.Ground(new Vector2(x, z));

        public static string JobLine(string model, int turn)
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

        /// <summary>Tests: Ashford's people at work (they live by their routines in LifeDirector).</summary>
        public IEnumerable<NpcCharacter> Workers { get { if (LifeDirector.I != null) foreach (var n in LifeDirector.I.AshfordWorkers) yield return n; } }

        public static string Small(string name, int turn)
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
            return Voice.Pick(name, s, Mathf.Abs(name.GetHashCode() + turn));
        }

        /// <summary>What Ashford talks about, following the story (null = nothing new).</summary>
        public static string Rumor(string name) { string r = Rumor(); return Voice.Fits(name, r) ? r : null; }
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

        void AddCar(TrafficPath path, float at, float speed, Material paint, bool police, bool pickup, Func<bool> active)
        {
            float s0 = path.length * at;
            var go = Props.Car(transform, path.At(s0), 0f, paint, police, false, pickup, false);
            if (go == null) return;
            var c = new RoadCar { go = go, driver = new TrafficDriver(go, path, s0, speed, pickup ? 5.8f : 4.8f), active = active };
            if (SoundBank.I != null && SoundBank.I.EngineIdle != null)
            {
                var src = go.AddComponent<AudioSource>();
                src.clip = SoundBank.I.EngineIdle; src.loop = true; src.spatialBlend = 1f; src.volume = 0.28f;
                src.minDistance = 3f; src.maxDistance = 38f; src.rolloffMode = AudioRolloffMode.Linear; src.dopplerLevel = 0f;
                src.Play();
                c.engine = src;
            }
            if (!active()) go.SetActive(false);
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
                if (far) foreach (var c in cars) if (c.go != null) c.go.SetActive(false);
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
            // the day's cars come and go out of the player's sight, and never on top of another one
            bool on = c.active(), was = c.go.activeSelf;
            if (on != was)
            {
                Vector3 at = c.go.transform.position; bool seen = (at - player).sqrMagnitude < 30f * 30f || LC.Visible(at, 220f);
                if (!seen && (!on || c.driver.FreeAt(c.driver.s))) c.go.SetActive(on); else on = was;
            }
            if (!on) return;
            Headlights(c, DayNight.I != null && DayNight.I.Night01 > 0.3f);
            c.driver.Tick(dt, player);
            if (c.engine != null) c.engine.pitch = 0.8f + c.driver.cur / 14f;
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
