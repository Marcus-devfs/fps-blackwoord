using System;
using System.Collections.Generic;
using UnityEngine;

namespace TheLastCounty
{
    /// <summary>Kinds of things that happen on the valley road.</summary>
    public enum RoadEventKind { CarroQuebrado, AcidenteLeve, MotoristaPedeAjuda, CaminhaoParado, VeiculoAbandonado, Caroneiro, AtividadeSuspeita, Patrulha, EventoFazenda }

    /// <summary>
    /// One occurrence the road can stage. Fixed ones have their own place (<see cref="fixedS"/>) and come back whenever
    /// their hours allow; random ones are drawn by weight, away from the places, ahead of the player and out of sight.
    /// The hooks (<see cref="missionId"/>, <see cref="dialogueId"/>, <see cref="rewardId"/>) are free for side missions:
    /// nothing in the campaign uses them, and <see cref="RoadEvents.Interacted"/> tells listeners when the player stops by.
    /// </summary>
    public class RoadEventDef
    {
        public string id; public RoadEventKind kind;
        public float weight = 1f, cooldown = 420f;
        public bool nightOnly, dayOnly;
        public bool isFixed; public float fixedS; public int fixedSide = 1;
        public string thought;            // what Harper notices when checking it
        public string[] lines;            // what the person there says (if anyone)
        public string missionId, dialogueId, rewardId;   // hooks for future side missions
    }

    /// <summary>A staged occurrence: where, what was put there, whether the player has seen to it.</summary>
    public class RoadEventInstance
    {
        public RoadEventDef def; public float s; public int side; public Vector3 pos; public float yaw;
        public readonly List<GameObject> objects = new List<GameObject>();
        public readonly List<GameObject> borrowed = new List<GameObject>();
        public NpcCharacter npc; public bool interacted; public float age;
        /// <summary>Kept on the road whatever the distance (tests staging it, or a side mission that owns it).</summary>
        public bool hold;
    }

    /// <summary>
    /// Director of the valley road's occurrences. Repetition control: a cooldown per occurrence, no kind repeated
    /// among the last three drawn, never two of the same kind at once, at most two random occurrences alive, a spot
    /// at least 120 m from any place, bridge or other occurrence. Vehicles and people come from small pools made once.
    /// All of it lives in this session only: the save files are not touched.
    /// </summary>
    public class RoadEvents
    {
        public static event Action<RoadEventInstance> Started, Interacted, Ended;
        public readonly List<RoadEventDef> Defs = new List<RoadEventDef>();
        public readonly List<RoadEventInstance> Active = new List<RoadEventInstance>();
        readonly Dictionary<string, float> lastAt = new Dictionary<string, float>();
        readonly List<RoadEventKind> recent = new List<RoadEventKind>();
        public int StartedCount { get; private set; }
        public int RefusedRepeat { get; private set; }
        readonly RuralLife life; readonly Transform root;
        readonly Rng rng = new Rng(7733);
        float timer = 6f, clock;

        // pools
        readonly List<GameObject> carPool = new List<GameObject>(), truckPool = new List<GameObject>(), policePool = new List<GameObject>(), wreckPool = new List<GameObject>();
        readonly List<NpcCharacter> npcPool = new List<NpcCharacter>();

        public RoadEvents(RuralLife life, Transform parent)
        {
            this.life = life;
            root = parent.NewChild("Ocorrencias");
            Vector3 park = new Vector3(0f, -300f, -1200f);
            void Pool(List<GameObject> list, GameObject go) { if (go == null) return; go.SetActive(false); list.Add(go); }
            Pool(carPool, Props.Car(root, park, 0f, WM.CarWhite, false, false, false, false));
            Pool(carPool, Props.Car(root, park, 0f, WM.CarBlue, false, false, true, false));
            Pool(carPool, Props.Car(root, park, 0f, WM.CarRed, false, false, false, false));
            Pool(wreckPool, Props.Car(root, park, 0f, WM.CarRed, false, true, false, false));
            Pool(wreckPool, Props.Car(root, park, 0f, WM.CarBlue, false, true, true, false));
            Pool(policePool, Props.Car(root, park, 0f, WM.CarPolice, true, false, false, false));
            Pool(truckPool, RuralVehicles.Build(root, park, 0f, RuralVehicles.Kind.Semi, WM.CarWhite, false));
            Pool(truckPool, RuralVehicles.Build(root, park, 0f, RuralVehicles.Kind.Van, WM.SidingGrey, false));
            foreach (var g in carPool) g.SetActive(true);
            foreach (var g in wreckPool) g.SetActive(true);
            foreach (var g in policePool) g.SetActive(true);
            ExternalWorldDressing.DressTraffic(root);
            foreach (var g in carPool) g.SetActive(false);
            foreach (var g in wreckPool) g.SetActive(false);
            foreach (var g in policePool) g.SetActive(false);
            DefaultDefs();
        }

        void DefaultDefs()
        {
            float S(string poi, float off) { var p = WorldMap.PoiById(poi); return p != null ? p.s + off : 0f; }
            Add(new RoadEventDef { id = "quebrado", kind = RoadEventKind.CarroQuebrado, weight = 1.4f, cooldown = 360f,
                thought = "Um carro no acostamento, pisca-alerta ligado e capô aberto. Ninguém por perto — o motorista deve ter ido a pé até a encruzilhada." });
            Add(new RoadEventDef { id = "acidente", kind = RoadEventKind.AcidenteLeve, weight = 0.8f, cooldown = 600f, dayOnly = true,
                thought = "Um carro bateu de leve na traseira do outro. Para-choque amassado, ninguém ferido.",
                lines = new[] { "Tudo bem, policial. Foi só um susto — ele freou para um cervo e eu não vi a tempo.", "O Dutch já mandou o guincho. Pode seguir." } });
            Add(new RoadEventDef { id = "ajuda", kind = RoadEventKind.MotoristaPedeAjuda, weight = 1f, cooldown = 480f,
                thought = "Alguém acena ao lado de um carro parado.",
                lines = new[] { "Graças a Deus alguém parou! O motor morreu do nada.", "Se passar pela oficina do Dutch, pede pra ele mandar o guincho? Fico aqui esperando." } });
            Add(new RoadEventDef { id = "caminhao", kind = RoadEventKind.CaminhaoParado, weight = 1.2f, cooldown = 300f,
                thought = "Um caminhão encostado, motorista dormindo na cabine. Turno longo." });
            Add(new RoadEventDef { id = "abandonado", kind = RoadEventKind.VeiculoAbandonado, weight = 0.7f, cooldown = 900f,
                thought = "Carro velho largado no mato, sem placa. A porta está aberta e o porta-luvas, vazio." });
            Add(new RoadEventDef { id = "caroneiro", kind = RoadEventKind.Caroneiro, weight = 0.9f, cooldown = 600f, dayOnly = true,
                thought = "Um caroneiro com mochila, polegar para cima.",
                lines = new[] { "Vou para Ashford. Mas tudo bem, já me acostumei a andar.", "Dizem que esse vale era só fazenda antes da serraria fechar." } });
            Add(new RoadEventDef { id = "suspeito", kind = RoadEventKind.AtividadeSuspeita, weight = 0.8f, cooldown = 900f, nightOnly = true,
                thought = "Uma van apagada na entrada da mata e lanternas se mexendo entre as árvores. Melhor anotar a placa." });
            Add(new RoadEventDef { id = "patrulha", kind = RoadEventKind.Patrulha, weight = 0.9f, cooldown = 420f,
                thought = "Uma viatura do condado parada no acostamento, giroflex ligado. Fiscalização de rotina." });
            // fixed: the farmers at the Miller drive in the morning, the patrol at the crossroads at night, the old wreck in the west woods
            Add(new RoadEventDef { id = "fazenda_miller", kind = RoadEventKind.EventoFazenda, isFixed = true, fixedS = S("miller", 22f), fixedSide = -1, dayOnly = true, cooldown = 0f,
                thought = "Fardos de feno caídos do reboque na beira da estrada. O pessoal da fazenda está juntando.",
                lines = new[] { "Desculpa a bagunça! O reboque abriu na curva.", "Se for passar, vai devagar que tem feno até no meio da pista." } });
            Add(new RoadEventDef { id = "patrulha_encruzilhada", kind = RoadEventKind.Patrulha, isFixed = true, fixedS = S("posto", -70f), fixedSide = 1, nightOnly = true, cooldown = 0f,
                thought = "A viatura de sempre, de olho em quem passa pela encruzilhada à noite." });
            Add(new RoadEventDef { id = "carcaca_oeste", kind = RoadEventKind.VeiculoAbandonado, isFixed = true, fixedS = S("casa_oeste", -90f), fixedSide = -1, cooldown = 0f,
                thought = "A carcaça de uma picape enferrujando no capim há anos." });
        }

        /// <summary>Tests: forget the cooldowns and the recent kinds (the next draws start fresh).</summary>
        public void ResetHistory() { lastAt.Clear(); recent.Clear(); }

        /// <summary>Registers an occurrence (side missions can add their own).</summary>
        public void Add(RoadEventDef d) { if (d != null && !Defs.Exists(x => x.id == d.id)) Defs.Add(d); }

        bool TimeOk(RoadEventDef d)
        {
            bool night = DayNight.I != null && DayNight.I.IsNight;
            return !(d.nightOnly && !night) && !(d.dayOnly && night);
        }

        public void Update(float dt, Vector3 player, Vector3 cam)
        {
            clock += dt;
            foreach (var a in Active) a.age += dt;
            // end what is far behind and out of sight
            for (int i = Active.Count - 1; i >= 0; i--)
            {
                var a = Active[i];
                if (a.hold) continue;
                float d = Vector3.Distance(a.pos, cam);
                bool gone = d > 750f || (!TimeOk(a.def) && d > 250f) || (a.interacted && a.age > 240f && d > 250f);
                if (gone) End(a);
            }
            timer -= dt;
            if (timer > 0f) return;
            timer = 5f;
            if (!WorldMap.InValley(player)) return;
            WorldMap.ValleyNearest(new Vector2(player.x, player.z), out float ps);
            // fixed occurrences: whenever their hours allow and the player is within 700 m
            foreach (var d in Defs)
            {
                if (!d.isFixed || !TimeOk(d) || Active.Exists(a => a.def == d)) continue;
                float dist = Mathf.Abs(d.fixedS - ps);
                if (dist < 700f && dist > 220f) Spawn(d, d.fixedS, d.fixedSide);
            }
            // random ones: at most two, ahead of the player
            int randoms = 0; foreach (var a in Active) if (!a.def.isFixed) randoms++;
            if (randoms >= 2 || !rng.Chance(0.5f)) return;
            int dir = TravelDir(player, ps);
            float s = ps + dir * rng.Range(300f, 560f);
            if (s < 150f || s > WorldMap.ValleyLength - 150f) return;
            var def = Draw();
            if (def != null) Spawn(def, s, rng.Chance(0.5f) ? 1 : -1);
        }

        float lastPs = -1f; int lastDir = 1;
        int TravelDir(Vector3 player, float ps)
        {
            if (lastPs >= 0f && Mathf.Abs(ps - lastPs) > 2f) lastDir = ps > lastPs ? 1 : -1;
            lastPs = ps;
            return lastDir;
        }

        /// <summary>Weighted draw with the repetition rules (cooldown, not among the last three kinds, not already on the road).</summary>
        public RoadEventDef Draw()
        {
            float total = 0f;
            var ok = new List<RoadEventDef>();
            foreach (var d in Defs)
            {
                if (d.isFixed || !TimeOk(d)) continue;
                if (lastAt.TryGetValue(d.id, out float t) && clock - t < d.cooldown) continue;
                if (recent.Contains(d.kind) || Active.Exists(a => a.def.kind == d.kind)) { RefusedRepeat++; continue; }
                ok.Add(d); total += d.weight;
            }
            if (ok.Count == 0) return null;
            float r = rng.Range(0f, total);
            foreach (var d in ok) { r -= d.weight; if (r <= 0f) return d; }
            return ok[ok.Count - 1];
        }

        /// <summary>True if a spot at arc length s is free: away from places, bridges, junctions and the other occurrences.</summary>
        public bool SpotFree(float s)
        {
            if (s < 120f || s > WorldMap.ValleyLength - 120f) return false;
            foreach (var p in WorldMap.Pois) if (p.side != 0 && Mathf.Abs(p.s - s) < 70f) return false;
            foreach (var b in WorldMap.CreekBridges) if (Mathf.Abs(b.s - s) < 45f) return false;
            foreach (var a in Active) if (Mathf.Abs(a.s - s) < 120f) return false;
            return true;
        }

        /// <summary>Stages an occurrence at arc length s on one side of the road (tests call it directly).</summary>
        public RoadEventInstance Spawn(RoadEventDef def, float s, int side)
        {
            if (def == null) return null;
            if (!def.isFixed && !SpotFree(s))
            {
                // slide along the road to the nearest free stretch
                bool found = false;
                for (float k = 30f; k < 400f && !found; k += 30f)
                    foreach (float c in new[] { s + k, s - k }) if (SpotFree(c)) { s = c; found = true; break; }
                if (!found) return null;
            }
            Vector2 p = WorldMap.ValleyPoint(s, out Vector2 dir);
            // along the Ash the river side has the guard rail: stage on the hill side there
            if (p.y > -345f && p.x > 600f && new Vector2(dir.y, -dir.x).x * side > 0f) side = -side;
            Vector2 right = new Vector2(dir.y, -dir.x) * side;
            // the shoulder: just off the asphalt, cars facing the way that side's traffic goes
            float travelYaw = side > 0 ? Mathf.Atan2(dir.x, dir.y) * Mathf.Rad2Deg : Mathf.Atan2(-dir.x, -dir.y) * Mathf.Rad2Deg;
            Vector2 shoulder = p + right * (WorldMap.ValleyRoadWidth * 0.5f + 1.6f);
            var inst = new RoadEventInstance { def = def, s = s, side = side, yaw = travelYaw, pos = WorldMap.Ground(shoulder) };
            Vector2 along = new Vector2(Mathf.Sin(travelYaw * Mathf.Deg2Rad), Mathf.Cos(travelYaw * Mathf.Deg2Rad));
            Vector2 outward = right.normalized;
            try
            {
                switch (def.kind)
                {
                    case RoadEventKind.CarroQuebrado:
                    {
                        var car = Borrow(carPool, inst, shoulder, travelYaw);
                        Hazards(inst, car, true); Triangle(inst, shoulder - along * 14f);
                        break;
                    }
                    case RoadEventKind.AcidenteLeve:
                    {
                        Borrow(carPool, inst, shoulder + along * 4f, travelYaw + 8f);
                        var b = Borrow(wreckPool, inst, shoulder - along * 3f, travelYaw - 14f);
                        Hazards(inst, b, false); Triangle(inst, shoulder - along * 20f);
                        Person(inst, shoulder + outward * 2.5f + along * 1f, travelYaw + 90f, "Wade Pruitt", "ash_m0");
                        break;
                    }
                    case RoadEventKind.MotoristaPedeAjuda:
                    {
                        var car = Borrow(carPool, inst, shoulder, travelYaw);
                        Hazards(inst, car, true);
                        Person(inst, shoulder + outward * 2.4f - along * 3.5f, travelYaw + 180f, "Marla Jensen", "ash_f1");
                        break;
                    }
                    case RoadEventKind.CaminhaoParado:
                    {
                        var t = Borrow(truckPool, inst, shoulder + outward * 0.8f, travelYaw);
                        if (t != null) Hazards(inst, t, false);
                        break;
                    }
                    case RoadEventKind.VeiculoAbandonado:
                    {
                        Vector2 q = shoulder + outward * 9f;
                        Borrow(wreckPool, inst, q, travelYaw + 35f, -0.15f);
                        break;
                    }
                    case RoadEventKind.Caroneiro:
                        Person(inst, shoulder + outward * 0.6f, travelYaw + 180f, "Eli Sato", "ash_traveler");
                        break;
                    case RoadEventKind.AtividadeSuspeita:
                    {
                        Vector2 q = shoulder + outward * 7f;
                        Borrow(truckPool, inst, q, travelYaw + 70f);
                        for (int i = 0; i < 2; i++)
                        {
                            var lgo = new GameObject("Lanterna");
                            lgo.transform.SetParent(root, false);
                            lgo.transform.position = WorldMap.Ground(q + outward * (22f + i * 9f) + along * (i * 6f - 3f), 1.3f);
                            var l = lgo.AddComponent<Light>(); l.type = LightType.Spot; l.range = 18f; l.spotAngle = 35f; l.intensity = 25f; l.color = new Color(1f, 0.95f, 0.8f); l.shadows = LightShadows.None;
                            lgo.AddComponent<FlashlightSweep>().phase = i * 1.7f;
                            inst.objects.Add(lgo);
                        }
                        break;
                    }
                    case RoadEventKind.Patrulha:
                    {
                        Borrow(policePool, inst, shoulder + along * 6f, travelYaw);
                        if (!def.isFixed) Borrow(carPool, inst, shoulder - along * 3f, travelYaw);
                        break;
                    }
                    case RoadEventKind.EventoFazenda:
                    {
                        var k = new Kit("FenoNaEstrada", root, WorldMap.Ground(shoulder), travelYaw);
                        for (int i = 0; i < 5; i++) Props.HayBale(k, new Vector3(rng.Range(-1.5f, 0.5f), 0f, i * 2.2f - 4f), rng.Range(0f, 90f));
                        k.Finish();
                        inst.objects.Add(k.root.gameObject);
                        var tr = Props.Standalone("Trator", root, shoulder + outward * 4f + along * 10f, travelYaw);
                        tr.Finish(); inst.objects.Add(tr.root.gameObject);
                        Props.Tractor(tr.root, shoulder + outward * 4f + along * 10f, travelYaw);
                        Person(inst, shoulder + outward * 2f, travelYaw + 120f, "Jodie Miller", "ash_farmwife");
                        break;
                    }
                }
            }
            catch (Exception e) { Debug.LogError("[Vale] ocorrência " + def.id + ": " + e); End(inst); return null; }
            // a look-around spot for occurrences without a person to talk to
            if (inst.npc == null)
            {
                var spot = StorySpot.Create(root, inst.pos + Vector3.up * 1f, "Verificar", 4f, null, () => Interact(inst));
                inst.objects.Add(spot.gameObject);
            }
            Active.Add(inst);
            if (!def.isFixed)
            {
                lastAt[def.id] = clock;
                recent.Add(def.kind); if (recent.Count > 3) recent.RemoveAt(0);
            }
            StartedCount++;
            Started?.Invoke(inst);
            return inst;
        }

        public void Interact(RoadEventInstance inst)
        {
            if (inst == null) return;
            if (!inst.interacted && !string.IsNullOrEmpty(inst.def.thought)) UIManager.I?.Thought(inst.def.thought, 5f);
            inst.interacted = true;
            Interacted?.Invoke(inst);
        }

        public void End(RoadEventInstance inst)
        {
            foreach (var g in inst.borrowed) if (g != null) { g.SetActive(false); foreach (var b in g.GetComponentsInChildren<WorksBeacon>(true)) UnityEngine.Object.Destroy(b.gameObject); }
            foreach (var g in inst.objects) if (g != null) UnityEngine.Object.Destroy(g);
            if (inst.npc != null) { inst.npc.gameObject.SetActive(false); npcPool.Add(inst.npc); inst.npc = null; }
            Active.Remove(inst);
            Ended?.Invoke(inst);
        }

        // ------------------------------------------------------------------ pieces

        GameObject Borrow(List<GameObject> pool, RoadEventInstance inst, Vector2 at, float yaw, float sink = 0f)
        {
            GameObject g = null;
            foreach (var c in pool) if (c != null && !c.activeSelf) { g = c; break; }
            if (g == null) return null;
            float y = WorldMap.GroundHeight(at.x, at.y) + sink;
            g.transform.SetPositionAndRotation(new Vector3(at.x, y, at.y), Quaternion.Euler(0f, yaw, 0f));
            g.SetActive(true);
            inst.borrowed.Add(g);
            return g;
        }

        void Hazards(RoadEventInstance inst, GameObject car, bool hoodUp)
        {
            if (car == null) return;
            foreach (float sx in new[] { -0.8f, 0.8f })
                foreach (float z in new[] { -2.1f, 2.1f })
                {
                    var lamp = Prim.Part(car.transform, PrimitiveType.Cube, new Vector3(sx, 0.85f, z), new Vector3(0.14f, 0.1f, 0.06f), WM.Neon, null, "pisca", false);
                    var lgo = new GameObject("PiscaAlerta"); lgo.transform.SetParent(lamp.transform, false);
                    var l = lgo.AddComponent<Light>(); l.type = LightType.Point; l.range = 5f; l.intensity = 6f; l.color = new Color(1f, 0.6f, 0.1f); l.shadows = LightShadows.None;
                    var b = lgo.AddComponent<WorksBeacon>(); b.glow = lamp.GetComponent<Renderer>();
                    inst.objects.Add(lamp);
                }
            if (hoodUp)
            {
                var hood = Prim.Part(car.transform, PrimitiveType.Cube, new Vector3(0f, 1.45f, 1.55f), new Vector3(1.5f, 0.04f, 1.1f), WM.Black, Quaternion.Euler(-55f, 0f, 0f), "capo", false);
                inst.objects.Add(hood);
            }
        }

        void Triangle(RoadEventInstance inst, Vector2 at)
        {
            var k = new Kit("Triangulo", root, WorldMap.Ground(at), inst.yaw);
            k.mb.Cylinder(WM.Neon, Vector3.zero, 0.55f, 0.3f, 0.02f, 3, true);
            k.Finish(false);
            inst.objects.Add(k.root.gameObject);
        }

        void Person(RoadEventInstance inst, Vector2 at, float yaw, string name, string model)
        {
            NpcCharacter n = null;
            for (int i = 0; i < npcPool.Count; i++) if (npcPool[i] != null && npcPool[i].npcName == name) { n = npcPool[i]; npcPool.RemoveAt(i); break; }
            Vector3 p = WorldMap.Ground(at);
            if (n == null) n = NpcCharacter.Create(root, p, yaw, name, new Color(0.4f, 0.35f, 0.3f), new Color(0.2f, 0.22f, 0.28f), new Color(0.82f, 0.66f, 0.54f), false, model.Contains("f"), 1f, model);
            n.gameObject.SetActive(true);
            n.Teleport(p, yaw);
            var lines = inst.def.lines;
            n.SetLines(() =>
            {
                Interact(inst);
                var l = new List<DialogueLine>();
                if (lines != null) foreach (var t in lines) l.Add(new DialogueLine(name, t));
                else l.Add(new DialogueLine(name, "Boa tarde."));
                return l.ToArray();
            });
            inst.npc = n;
        }
    }

    /// <summary>A flashlight in someone's hand: sweeps slowly left and right, bobbing as they walk.</summary>
    public class FlashlightSweep : MonoBehaviour
    {
        public float phase; Quaternion baseRot; Vector3 basePos;
        void Start() { baseRot = transform.rotation; basePos = transform.position; }
        void Update()
        {
            float t = Time.time * 0.7f + phase;
            transform.rotation = baseRot * Quaternion.Euler(10f + Mathf.Sin(t * 1.7f) * 6f, Mathf.Sin(t) * 50f, 0f);
            transform.position = basePos + new Vector3(Mathf.Sin(t * 0.4f) * 3f, Mathf.Sin(t * 5f) * 0.05f, Mathf.Cos(t * 0.3f) * 3f);
        }
    }
}
