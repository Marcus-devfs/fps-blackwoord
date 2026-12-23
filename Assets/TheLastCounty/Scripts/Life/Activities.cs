using System;
using System.Collections.Generic;
using UnityEngine;

namespace TheLastCounty
{
    /// <summary>
    /// Etapa 2: what people are seen doing. (1) The residents that already live by a routine get something in their hands when they
    /// stand at work or at a counter: the butcher wipes, the farmhand forks hay, customers drink and look through the shelves.
    /// (2) Small daily scenes with extra townsfolk, each with its hours: sweeping, chopping wood, painting a fence, loading crates,
    /// fishing from the bank, two neighbours talking. They only exist near the player, never where a mission is going on, and
    /// hold no saved state. Routines, protected story people, dialogues and voices are left alone.
    /// </summary>
    public class ActivityDirector : MonoBehaviour
    {
        public static ActivityDirector I; public static bool AllowInSmoke; const float ShowAt = 85f, HideAt = 115f; public const int MaxPeople = 12;

        public class Scene
        {
            public string id, name, name2, model, model2; public bool female, female2; public WorkKind kind; public Vector2 at; public Vector2? face, to; public float from, until; public string[] lines, lines2; public bool chat, chat2Drink;
            // running
            public NpcCharacter a, b; public Vector3 pos, dest; public float yaw, t; public int leg; public bool resolved, bad; public GameObject crate; public bool On => a != null;
        }
        public readonly List<Scene> Scenes = new List<Scene>(); readonly Dictionary<string, NpcCharacter> pool = new Dictionary<string, NpcCharacter>(); readonly Dictionary<string, int> greeted = new Dictionary<string, int>(); float tick = 1f; readonly Rng rng = new Rng(5150);
        public int Active { get { int n = 0; foreach (var s in Scenes) n += (s.a != null ? 1 : 0) + (s.b != null ? 1 : 0); return n; } }

        void Awake() { I = this; } void OnDestroy() { if (I == this) I = null; }

        Scene Add(string id, WorkKind k, string name, string model, bool f, Vector2 at, Vector2? face, float from, float until, params string[] lines) { var s = new Scene { id = id, kind = k, name = name, model = model, female = f, at = at, face = face, from = from, until = until, lines = lines }; Scenes.Add(s); return s; }
        Scene Pair(string id, string n1, string m1, bool f1, string n2, string m2, bool f2, Vector2 at, float from, float until, string l1, string l2) { var s = Add(id, WorkKind.None, n1, m1, f1, at, null, from, until, l1); s.chat = true; s.name2 = n2; s.model2 = m2; s.female2 = f2; s.lines2 = new[] { l2 }; return s; }

        void Start()
        {
            Vector2 V(float x, float z) => new Vector2(x, z);
            // ---- Blackwood
            Add("bw_varrer", WorkKind.Sweep, "Alma Reddick", "ash_f4", true, V(-13f, 6.9f), V(-13f, 0f), 7f, 11.5f, "Varro a calçada todo dia. A poeira da serra não descansa, eu também não.", "Cuidado com o degrau, investigador. Já derrubou gente mais importante.");
            Add("bw_jornal", WorkKind.Read, "Walt Simmons", "ash_m0", false, V(-36f, -6.6f), V(-36f, 0f), 8f, 12f, "O jornal de Ashford chega com um dia de atraso. Aqui, notícia velha ainda é notícia.", "Quer a página de esportes? Eu já li duas vezes.");
            Add("bw_lenha", WorkKind.Chop, "Curtis Boone", "ash_m2", false, V(72f, -43f), V(72f, -60f), 8.5f, 17f, "Inverno por aqui não avisa. Quem deixa a lenha para depois passa frio.", "Se escutar machado, sou eu. Se escutar outra coisa, aí o senhor corre.");
            Add("bw_cerca", WorkKind.Paint, "Tess Harmon", "ash_f1", true, V(39f, 9.4f), V(39f, 16f), 9f, 16f, "Pintar a fachada não resolve nada, mas ajuda a gente a acreditar que resolve.", "Branco de novo. A cidade inteira é branca e cinza, mas era a tinta que tinha.");
            var c = Add("bw_caixas", WorkKind.Carry, "Dale Whitcomb", "ash_m4", false, V(17f, 7.6f), null, 8f, 15f, "Entrega da semana. Feijão, farinha e pregos — tudo pesa igual depois das duas."); c.to = V(6f, 7.6f);
            Pair("bw_bar", "Vince Lorne", "ash_m1", false, "Hal Peck", "ash_m3", false, V(19f, -8.2f), 17f, 23.5f, "O Hank serviu a última rodada por conta dele. Deve estar doente.", "Eu só vim tomar ar. O ar aqui fora também tem cheiro de cerveja.");
            Pair("bw_conversa", "Edith Crowe", "ash_f3", true, "Mabel Yates", "ash_farmwife", true, V(-55f, 6.8f), 9f, 18f, "A gente estava falando do tempo. Só do tempo.", "Do tempo e da vida dos outros, Edith. Diga a verdade ao investigador.");
            // ---- lake and river: people with a rod
            Angler("lago_pescador", "Otto Brandvold", "ash_m0", false, WorldMap.Lake + V(-24f, -14f), V(-1f, -0.5f), 6f, 11f, "Bom dia. Fale baixo, que hoje a perca está mordendo.", "Minhoca serve para quase tudo. Para o lúcio, só colher de metal, recolhida devagar.", "Se quiser tentar, há uma vara velha encostada no píer. Pode usar.");
            Angler("rio_pescadora", "June Hartwell", "ash_f2", true, WorldMap.PoiById("prainha")?.pos ?? WorldMap.Bridge, V(-1f, 0f), 15.5f, 19.5f, "Truta gosta de água fria e sombra. Eu também.", "Bagre só depois que o sol cai. Traga paciência e um casaco.");
            Angler("lagoa_pescador", "Virgil Oakes", "ash_farmer", false, WorldMap.Ponds[0].c + V(-9f, 4f), V(-1f, 0.4f), 13f, 18.5f, "Peixe-sol adora milho. Meu neto pegou nove num domingo.", "Quando a linha apertar, solte. Quem puxa com raiva volta só com a história.");
            // ---- the valley
            Vector2 P(string id, float x, float z) { var p = WorldMap.PoiById(id); return p != null ? p.Local(x, z) : V(0f, 0f); }
            Add("mi_feno", WorkKind.Fork, "Ike Brandt Jr.", "ash_farmer", false, P("miller", 5.5f, 15.5f), P("miller", 8f, 19f), 7f, 17.5f, "Cinco vacas e nenhuma ajuda. Se o senhor souber usar um garfo, fique à vontade.", "Elas comem mais do que rendem. Não conte isso ao Miller.");
            Add("da_galinhas", WorkKind.Feed, "Loretta Dawson", "ash_farmwife", true, P("dawson", -3f, 6.2f), P("dawson", -5f, 10f), 6.5f, 11f, "O galo acorda o vale inteiro e ainda se acha dono da casa.", "Pode levar uns ovos, se tratar das meninas direito.");
            Add("oe_lenha", WorkKind.Chop, "Grady Sills", "ash_m4", false, P("casa_oeste", 10.5f, 5f), P("casa_oeste", 14f, 7f), 8f, 16.5f, "Casa velha come lenha como gente come pão.", "Moro longe de tudo por escolha. O 'tudo' é que insiste em vir de carro.");
            Add("ha_pintura", WorkKind.Water, "Opal Haskell", "ash_f4", true, P("casa_sul", 6f, -5.5f), P("casa_sul", 6f, -2f), 7f, 10.5f, "As flores não ligam para o que acontece na serraria. Por isso eu gosto delas.");
            Add("of_motor", WorkKind.Wrench, "Lenny Kessler", "vale_clerk", false, P("oficina", -5f, -7.6f), P("oficina", -5f, -5f), 8f, 17.5f, "Sobrinho do Dutch. Ele fica com o dinheiro, eu fico com a graxa.", "Esse aqui tossiu a semana toda. O motor, não o dono.");
            Add("lo_varrer", WorkKind.Sweep, "Penny Carver", "ash_f2", true, P("loja", 2f, -4.6f), P("loja", 2f, -9f), 8f, 12f, "Minha tia diz que loja limpa vende mais. A gente limpa muito e vende pouco.");
            Add("ca_cafe", WorkKind.Drink, "Buck Rawlins", "ash_m3", false, P("caminhoes", 8f, 2f), P("caminhoes", 0f, -6f), 5.5f, 23f, "Novecentos quilômetros desde ontem. O café é a única coisa que ainda anda.", "Se vir uma van sem placa na estrada à noite, não pare. Já vi duas.");
            Pair("mir_casal", "Paula Finch", "ash_f1", true, "Glenn Finch", "ash_m1", false, P("mirante", 1f, 11.6f), 9f, 19f, "Viemos ver a vista. Ele trouxe o mapa errado, mas a vista é a certa.", "O mapa estava certo. A estrada é que mudou.");
            // ---- Ashford
            Add("as_vidro", WorkKind.Wash, "Tina Alvarez", "vale_grocer", true, V(905.2f, 27.9f), V(905.2f, 34f), 7.5f, 11f, "Vitrine limpa, preço à vista. O Frank é quem faz as regras.", "Todo dia alguém encosta a testa no vidro para ver o preço da carne.");
            Add("as_varrer", WorkKind.Sweep, "Milt Garner", "vale_clerk2", false, V(886f, 12.7f), V(886f, 20f), 6.5f, 10f, "A lavanderia abre às oito, a poeira abre às seis.");
            Add("as_jornal", WorkKind.Read, "Abel Stroud", "ash_m0", false, V(925f, 27.6f), V(925f, 20f), 9f, 13f, "\"Voss Timber doa novo telhado para a escola.\" Terceira vez este ano que doam o mesmo telhado.", "Leio de trás para a frente: primeiro os obituários, depois as mentiras.");
            var ag = Add("as_agro", WorkKind.Carry, "Rusty Coe", "vale_mechanic", false, V(951f, 28.2f), null, 8f, 16.5f, "Ração, adubo, arame. O caminhão sai às cinco com ou sem mim."); ag.to = V(963f, 28.2f);
            Add("as_placa", WorkKind.Hammer, "Sam Ostrow", "ash_m2", false, V(866f, 27.9f), V(866f, 34f), 9f, 15f, "O vento da serra arranca o que a gente prega. Eu prego de novo.", "Trabalho por dia. Se precisar de prateleira, porta ou conselho, só um deles é bom.");
            Pair("as_kettle", "Gina Marsh", "ash_f1", true, "Cole Marsh", "ash_m1", false, V(871f, 28f), 10f, 21f, "Ele prometeu torta. Estamos discutindo de quem é a promessa.", "Eu disse 'talvez torta'. Tem uma diferença legal, não tem, investigador?");
            Pair("as_praca", "Ruben Tate", "ash_m4", false, "Ike Lowell", "vale_cook", false, V(944f, 12.6f), 15f, 21.5f, "Dois turnos na Voss e ainda ouço a serra quando durmo.", "Pelo menos você dorme.");
            Add("as_doca", WorkKind.Drink, "Marv Kessel", "ash_guard", false, V(970f, -52f), V(962f, -40f), 18f, 24f, "Pausa de quinze minutos. A placa diz dez, mas a placa não trabalha aqui.");
            foreach (var s in Scenes) if (s.at == Vector2.zero) s.bad = true;
            Debug.Log("[Atividades] " + Scenes.Count + " cenas do dia a dia");
        }

        void Angler(string id, string name, string model, bool f, Vector2 near, Vector2 dir, float from, float until, params string[] lines)
        {
            // from the water out to the bank
            Vector2 w = near; if (!FishingDirector.WaterAt(w, out _, out _)) { bool ok = false; for (float r = 2f; r < 34f && !ok; r += 2f) for (int k = 0; k < 16 && !ok; k++) { Vector2 q = near + (Vector2)(Quaternion.Euler(0, 0, k * 22.5f) * Vector2.right) * r; if (FishingDirector.WaterAt(q, out _, out _)) { w = q; ok = true; dir = near - q; } } if (!ok) return; }
            dir.Normalize(); FishingDirector.WaterAt(w, out float lv, out _); for (float d = 0.5f; d < 40f; d += 0.4f) { Vector2 q = w + dir * d; if (WorldMap.GroundHeight(q.x, q.y) < lv + 0.15f) continue; q += dir * 0.4f; var s = Add(id, WorkKind.Fish, name, model, f, q, w, from, until, lines); s.dest = new Vector3(q.x - dir.x * 6f, lv, q.y - dir.y * 6f); return; }
        }

        static bool InHours(Scene s) { float h = LC.Hour; return h >= s.from && h < s.until; }

        void Update()
        {
            var g = GameManager.I; if (g == null || g.State != GameState.Playing || LC.P == null) return; float dt = Time.deltaTime; foreach (var s in Scenes) if (s.On) { try { Tick(s, dt); } catch (Exception e) { Debug.LogError("[Atividades] " + s.id + ": " + e); s.bad = true; End(s); } }
            tick -= dt; if (tick > 0f) return; tick = 0.7f; Residents(); if (LC.Smoke && !AllowInSmoke) return; Vector3 pp = LC.PPos; int n = Active;
            foreach (var s in Scenes)
            {
                if (s.bad) continue; float d = Vector2.Distance(LC.V2(pp), s.at); bool hours = InHours(s);
                if (s.On) { if (d > HideAt || ((!hours || LC.CampaignBusy(s.pos, 14f)) && !LC.Visible(s.pos, 100f) && (s.a.talk == null || !s.a.talk.talking))) End(s); continue; }
                if (d > ShowAt || !hours || n >= MaxPeople || LC.P.IsIndoors && d < 30f) continue; if (LC.CampaignBusy(new Vector3(s.at.x, pp.y, s.at.y), 14f)) continue;
                if (!Resolve(s) || (LC.Visible(s.pos, 60f) && !LC.Smoke)) continue; Begin(s); break; // one at a time: no hitch when a street comes into range
            }
        }

        /// <summary>A free, level spot by the wanted one (the towns are full of furniture that is not on any map).</summary>
        bool Resolve(Scene s)
        {
            if (s.resolved) return true; if (LC.Flat(LC.PPos, new Vector3(s.at.x, 0f, s.at.y)) > ShowAt + 5f) return false;
            float chopYaw = 0f;
            Vector3? Free(Vector2 c) { bool soil = s.kind == WorkKind.Chop || s.kind == WorkKind.Fork || s.kind == WorkKind.Feed; for (int i = 0; i < (soil ? 260 : 26); i++) { Vector2 q = c + (Vector2)(Quaternion.Euler(0, 0, i * 137.5f) * Vector2.right) * (0.42f * Mathf.Sqrt(i)); float y = Ext.StandHeight(WorldMap.Ground(q), WorldMap.GroundHeight(q.x, q.y) + 0.35f); if (y < WorldMap.GroundHeight(q.x, q.y) - 0.6f || y > WorldMap.GroundHeight(q.x, q.y) + (soil ? 0.08f : 1f)) continue; Vector3 w = new Vector3(q.x, y, q.y); if (!Physics.CheckCapsule(w + Vector3.up * (s.kind == WorkKind.Chop ? 0.8f : 0.55f), w + Vector3.up * 1.5f, s.kind == WorkKind.Chop ? 0.55f : 0.36f, LC.SightMask, QueryTriggerInteraction.Ignore) && (s.kind != WorkKind.Chop || Block(w))) return w; } return null; }
            // chopping needs room in front too: the block stands there and the axe comes down on it
            bool Block(Vector3 w)
            {
                float y0 = s.face.HasValue ? LC.Yaw(s.face.Value - LC.V2(w)) : 0f;
                for (int k = 0; k < 8; k++) { float y = y0 + (k + 1) / 2 * (k % 2 == 0 ? 45f : -45f); Vector3 c = w + Quaternion.Euler(0f, y, 0f) * Vector3.forward * 0.95f; if (Mathf.Abs(WorldMap.GroundHeight(c.x, c.z) - w.y) > 0.12f || Physics.CheckCapsule(c + Vector3.up * 0.95f, c + Vector3.up * 1.7f, 0.7f, LC.SightMask, QueryTriggerInteraction.Ignore)) continue; chopYaw = y; return true; }
                return false;
            }
            var a = Free(s.at); if (!a.HasValue) { Debug.LogWarning("[Atividades] sem lugar livre para " + s.id); s.bad = true; return false; } s.pos = a.Value;
            if (s.to.HasValue) { var b = Free(s.to.Value); if (!b.HasValue) { s.bad = true; return false; } s.dest = b.Value; }
            s.yaw = s.face.HasValue ? LC.Yaw(s.face.Value - LC.V2(s.pos)) : s.to.HasValue ? LC.Yaw(LC.V2(s.dest - s.pos)) : rng.Range(0f, 360f); if (s.kind == WorkKind.Chop) s.yaw = chopYaw; s.resolved = true; return true;
        }

        public NpcCharacter Person(string name, string model, bool f, Vector3 at, float yaw, string[] lines)
        {
            if (!pool.TryGetValue(name, out var n) || n == null) { n = NpcCharacter.Create(transform, at, yaw, name, new Color(0.4f, 0.36f, 0.32f), new Color(0.22f, 0.24f, 0.3f), new Color(0.82f, 0.66f, 0.54f), false, f, 1f, model); pool[name] = n; }
            n.gameObject.SetActive(true); if (n.human != null) n.human.stayPut = true; n.moveSpeed = 1.45f; n.ambientTalk = false; n.Teleport(at, yaw); int turn = rng.Range(0, 2);
            n.SetLines(() => { string l = lines != null && lines.Length > 0 ? lines[turn++ % lines.Length] : "Boa tarde."; var gr = turn == 1 ? Reputation.Greeting(name) : null; return gr != null ? new[] { new DialogueLine(name, gr), new DialogueLine(name, l) } : new[] { new DialogueLine(name, l) }; }); return n;
        }

        public void Begin(Scene s)
        {
            s.t = 0f; s.leg = 0;
            if (s.chat)
            {
                Vector3 f = Quaternion.Euler(0f, s.yaw, 0f) * Vector3.forward; s.a = Person(s.name, s.model, s.female, s.pos - f * 0.62f, s.yaw, s.lines); s.b = Person(s.name2, s.model2, s.female2, s.pos + f * 0.62f, s.yaw + 180f, s.lines2); s.a.baseMood = Mood.Smile; s.a.baseMoodAmount = 0.25f; if (rng.Range(0f, 1f) < 0.5f) WorkMotion.Set(s.b, WorkKind.Drink);
            }
            else { s.a = Person(s.name, s.model, s.female, s.pos, s.yaw, s.lines); var m = WorkMotion.Set(s.a, s.kind); if (m != null && s.kind == WorkKind.Fish) m.lineTo = s.dest; }
        }

        public void End(Scene s) { foreach (var n in new[] { s.a, s.b }) if (n != null) { n.ambientTalk = false; n.gameObject.SetActive(false); } s.a = s.b = null; if (s.crate != null) Destroy(s.crate); }

        void Tick(Scene s, float dt)
        {
            s.t += dt; bool talking = (s.a.talk != null && s.a.talk.talking) || (s.b != null && s.b.talk != null && s.b.talk.talking); Greet(s.a); if (s.b != null) Greet(s.b);
            if (s.chat && s.b != null) { int turn = Mathf.FloorToInt(s.t / 5.5f); bool gap = s.t % 5.5f > 4.6f; s.a.ambientTalk = !talking && !gap && turn % 2 == 0; s.b.ambientTalk = !talking && !gap && turn % 2 == 1; return; }
            if (!s.to.HasValue || talking) return;
            // there with a crate, back without it
            if (s.a.IsMoving) return; var m = s.a.GetComponent<WorkMotion>(); if (s.leg == 0 && s.t > 1.2f) { if (m != null) m.loaded = true; if (s.t > 2.2f) { s.leg = 1; s.a.WalkTo(s.dest, () => { s.leg = 2; s.t = 0f; }); } }
            else if (s.leg == 2 && s.t > 1f) { if (m != null) m.loaded = false; if (s.crate == null) { var mb = new MeshBuilder(); mb.Box(WM.Plank, new Vector3(0f, 0.15f, 0f), new Vector3(0.46f, 0.3f, 0.34f)); s.crate = mb.BuildObject("Caixa", transform); } Vector3 d = (s.dest - s.pos).normalized; Vector3 q = s.dest + d * 0.65f; s.crate.transform.SetPositionAndRotation(new Vector3(q.x, s.dest.y, q.z), Quaternion.LookRotation(d)); if (s.t > 2f) { s.leg = 3; s.a.WalkTo(s.pos, () => { s.leg = 0; s.t = 0f; s.a.Face(s.yaw + 180f); }); } }
        }

        /// <summary>Someone who has not seen Harper today waves, once, when she comes near in plain view.</summary>
        void Greet(NpcCharacter n)
        {
            if (n == null || n.IsMoving || !LC.Playing || LC.P.InVehicle || LC.WeaponOut) return; if (greeted.TryGetValue(n.npcName, out int day) && day == LC.Day) return; Vector3 to = LC.PPos - n.transform.position; if (to.sqrMagnitude > 6.5f * 6.5f || to.sqrMagnitude < 2f || !LC.Visible(n.transform.position, 12f)) return; greeted[n.npcName] = LC.Day; if (rng.Range(0f, 1f) < 0.7f) { n.LookAt(LC.P.transform); n.Express(Mood.Smile, 0.6f, 4f); WorkMotion.Hello(n); }
        }

        // ---- the residents with a routine

        static WorkKind KindFor(LifeDirector.Actor a)
        {
            if (a.path != null || a.chatting || a.enterT >= 0f || a.at == null || a.npc.IsMoving) return WorkKind.None;
            if (a.st.activity == Activity.Working)
            {
                switch (a.def.id) { case "hector_ruiz": return WorkKind.Fork; case "carol_brennan": return WorkKind.Feed; case "roy_tanner": return WorkKind.Hammer; case "mel_tucker": return WorkKind.Read; case "dutch_kessler": return WorkKind.Wrench; }
                if (a.at.HasCounter) return Mathf.Repeat(Time.time * 0.03f + Mathf.Abs(a.def.id.GetHashCode() % 10) * 0.1f, 1f) < 0.55f ? WorkKind.Wipe : WorkKind.None; return WorkKind.None;
            }
            if (a.st.activity == Activity.Visiting) { if (a.at.kind == PlaceKind.Diner) return WorkKind.Drink; if (a.at.kind == PlaceKind.Shop) return WorkKind.Shelf; if (a.at.kind == PlaceKind.Outdoor) return Mathf.Abs(a.def.id.GetHashCode() % 3) == 0 ? WorkKind.Read : WorkKind.None; } return WorkKind.None;
        }

        void Residents()
        {
            var ld = LifeDirector.I; if (ld == null) return; foreach (var a in ld.Actors) { if (!a.Visible || a.npc.human == null) continue; bool near = LC.Flat(a.npc.transform.position, LC.PPos) < 45f; WorkMotion.Set(a.npc, near ? KindFor(a) : WorkKind.None); if (near) Greet(a.npc); }
        }
    }

    /// <summary>
    /// Etapa 2: the unexpected in the streets of Blackwood and Ashford. One at a time, minutes apart, never the same twice in a row,
    /// never with a mission near: an argument, a snatched bag and a runner, someone taken ill, a lost wallet, a cow in the middle of
    /// the street, a stranger trying car doors at night. Harper may step in or walk by; reputation and a few dollars are the stakes.
    /// </summary>
    public class StreetIncidents : MonoBehaviour
    {
        public static StreetIncidents I; public enum Kind { Discussao, Furto, MalEstar, Carteira, VacaNaRua, MexendoEmCarro }
        public class Run { public Kind kind; public Vector3 pos; public float t, age; public int stage; public NpcCharacter a, b; public Critter cow; public readonly List<GameObject> things = new List<GameObject>(); public bool done; public Vector3[] path; public int idx; public int town; }
        public Run Current { get; private set; } float next = 150f; Kind last = (Kind)(-1); readonly Rng rng = new Rng(Environment.TickCount ^ 77); public int Started { get; private set; }

        void Awake() { I = this; } void OnDestroy() { if (I == this) I = null; }

        void Update()
        {
            if (!LC.Playing) return; float dt = Time.deltaTime;
            if (Current != null) { try { Tick(Current, dt); } catch (Exception e) { Debug.LogError("[Rua] " + Current.kind + ": " + e); End(); } return; }
            if (LC.Smoke) return; next -= dt; if (next > 0f) return; next = 20f; var mm = MissionManager.I; if (mm == null || !mm.Started || mm.CompletedMissions < 1 || LC.P.IsIndoors || LC.CampaignBusy(LC.PPos, 60f)) return; var area = LC.AreaOf(LC.PPos); if (area != CountyArea.Blackwood && area != CountyArea.Ashford) return; if (LivingCounty.I != null && LivingCounty.I.Scenes.Count > 0) return;
            var k = Pick(); if (Stage(k)) next = rng.Range(260f, 480f);
        }

        Kind Pick()
        {
            float h = LC.Hour; bool night = h >= 20f || h < 5.5f; var o = new List<(Kind, float)> { (Kind.Discussao, h > 9f && h < 23f ? 1f : 0f), (Kind.Furto, h > 8f && h < 20f ? 1f : 0f), (Kind.MalEstar, h > 8f && h < 21f ? 0.8f : 0f), (Kind.Carteira, night ? 0.4f : 0.9f), (Kind.VacaNaRua, h > 6f && h < 18f ? 0.6f : 0f), (Kind.MexendoEmCarro, night ? 1.6f : 0f) };
            float s = 0f; foreach (var x in o) if (x.Item1 != last) s += x.Item2; float r = rng.Range(0f, Mathf.Max(0.01f, s)); foreach (var x in o) { if (x.Item1 == last) continue; r -= x.Item2; if (r <= 0f && x.Item2 > 0f) return x.Item1; } return Kind.Carteira;
        }

        // the sidewalks of the two main streets: x range and the two z lines
        static bool Street(out float x0, out float x1, out float zN, out float zS, out int town) { bool ash = LC.AreaOf(LC.PPos) == CountyArea.Ashford; town = ash ? 1 : 0; x0 = ash ? 842f : -66f; x1 = ash ? 950f : 62f; zN = ash ? 26.7f : 6.4f; zS = ash ? 13.3f : -6.5f; return true; }

        bool Place(float minD, float maxD, bool hidden, out Vector3 at, out bool north)
        {
            Street(out float x0, out float x1, out float zN, out float zS, out _); at = Vector3.zero; north = true; for (int i = 0; i < 30; i++) { north = rng.Range(0f, 1f) < 0.5f; Vector2 q = new Vector2(rng.Range(x0, x1), north ? zN : zS); Vector3 w = WorldMap.Ground(q); w.y = Ext.StandHeight(w, w.y + 0.3f); float d = LC.Flat(w, LC.PPos); if (d < minD || d > maxD || (hidden && i < 24 && LC.Visible(w, 60f))) continue; if (Physics.CheckCapsule(w + Vector3.up * 0.55f, w + Vector3.up * 1.5f, 0.4f, LC.SightMask, QueryTriggerInteraction.Ignore)) continue; at = w; return true; } return false;
        }

        /// <summary>The door side of a car parked in this town, out of Harper's sight.</summary>
        bool ByCar(out Vector3 at, out float yaw)
        {
            at = Vector3.zero; yaw = 0f; var cars = Props.ParkedCars; int n = cars.Count; if (n == 0) return false; int k0 = rng.Range(0, n);
            for (int pass = 0; pass < 2; pass++) for (int i = 0; i < n; i++)
            {
                var c = cars[(k0 + i) % n]; if (c.name == "PlayerTruck") continue; float d = Vector2.Distance(c.c, LC.V2(LC.PPos)); if (d < 20f || d > 85f) continue; Vector3 right = Quaternion.Euler(0f, c.yaw, 0f) * Vector3.right, fwd = Quaternion.Euler(0f, c.yaw, 0f) * Vector3.forward;
                foreach (float side in new[] { 1f, -1f }) { Vector3 w = new Vector3(c.c.x, 0f, c.c.y) + right * side * (c.halfW + 0.5f) + fwd * 0.2f; float g = WorldMap.GroundHeight(w.x, w.z); w.y = g; w.y = Ext.StandHeight(w, g + 0.3f); if (w.y > g + 0.4f || (pass == 0 && LC.Visible(w, 60f)) || Physics.CheckCapsule(w + Vector3.up * 0.55f, w + Vector3.up * 1.5f, 0.26f, LC.SightMask, QueryTriggerInteraction.Ignore)) continue; at = w; yaw = LC.Yaw(LC.V2(-right * side)); return true; }
            }
            return false;
        }

        NpcCharacter Who(string n, string model, bool f, Vector3 at, float yaw, params string[] l) { var c = ActivityDirector.I.Person(n, model, f, at, yaw, l); WorkMotion.Set(c, WorkKind.None); c.baseMood = Mood.Neutral; c.baseMoodAmount = 0f; return c; }
        void Spot(Run r, Vector3 at, string prompt, float size, Func<bool> ok, Action act) { var s = StorySpot.Create(transform, at, prompt, size, ok, act); r.things.Add(s.gameObject); }

        public bool Stage(Kind k)
        {
            if (Current != null || ActivityDirector.I == null || !Place(24f, 75f, true, out Vector3 at, out bool north)) return false; Street(out float x0, out float x1, out float zN, out float zS, out int town); var r = new Run { kind = k, pos = at, town = town }; bool ash = town == 1;
            switch (k)
            {
                case Kind.Discussao: r.a = Who(ash ? "Leon Vickers" : "Carl Denning", ash ? "ash_m1" : "ash_m3", false, at + Vector3.left * 0.7f, 90f, "Isso é entre mim e ele."); r.b = Who(ash ? "Stan Pruett" : "Roger Mills", ash ? "ash_m4" : "ash_m2", false, at + Vector3.right * 0.7f, 270f, "Pergunte a ele quem pagou o conserto!"); foreach (var n in new[] { r.a, r.b }) { n.baseMood = Mood.Angry; n.baseMoodAmount = 0.8f; } Spot(r, at + Vector3.up, "Separar a discussão", 1.6f, () => !r.done, () => Calm(r)); break;
                case Kind.Furto:
                    r.a = Who(ash ? "Cora Bissett" : "Helen Voight", ash ? "ash_f4" : "ash_f1", true, at, north ? 180f : 0f, "Minha bolsa! Ele levou minha bolsa!"); r.b = Who("Rapaz de boné", ash ? "vale_clerk2" : "ash_traveler", false, at + Vector3.right * 1.4f, north ? 180f : 0f, "Eu não fiz nada!"); float dir = at.x - x0 > x1 - at.x ? -1f : 1f; float end = dir > 0f ? x1 + 12f : x0 - 12f, z = north ? zN : zS; r.path = new[] { new Vector3(at.x + dir * 14f, 0f, z), new Vector3((at.x + end) * 0.5f, 0f, (zN + zS) * 0.5f), new Vector3(end, 0f, (zN + zS) * 0.5f) }; break;
                case Kind.MalEstar: r.a = Who(ash ? "Harold Finney" : "Orson Tully", "ash_m0", false, at, north ? 180f : 0f, "Está tudo girando... já passa. Já passa."); r.a.SetCrouched(true); r.a.baseMood = Mood.Pain; r.a.baseMoodAmount = 0.7f; Spot(r, at + Vector3.up * 0.9f, "Ajudar", 1.5f, () => !r.done, () => Ill(r)); break;
                case Kind.Carteira: { var mb = new MeshBuilder(); mb.Box(WM.Leather, new Vector3(0f, 0.012f, 0f), new Vector3(0.12f, 0.024f, 0.095f)); mb.Box(WM.Paper, new Vector3(0.012f, 0.014f, 0.01f), new Vector3(0.115f, 0.01f, 0.09f)); var g = mb.BuildObject("Carteira", transform); g.transform.SetPositionAndRotation(at + Vector3.up * 0.005f, Quaternion.Euler(0f, rng.Range(0f, 360f), 0f)); r.things.Add(g); Spot(r, at + Vector3.up * 0.15f, "Pegar a carteira", 0.8f, () => !r.done, () => Wallet(r)); break; }
                case Kind.VacaNaRua: { Vector3 c = new Vector3(at.x, 0f, (zN + zS) * 0.5f); c = WorldMap.Ground(LC.V2(c)); r.pos = c; r.cow = Critter.Create(transform, CritterKind.Cow, c, rng.Range(0f, 360f), new FarmDirector.Yard { id = "rua", kind = CritterKind.Cow, c = LC.V2(c), r = 3f, owner = ash ? "Kowalski" : "Hale", spot = g => LC.V2(c) + g.InsideCircle(2.5f) }); if (r.cow == null) return false; var s = StorySpot.Create(r.cow.transform, c + Vector3.up * 1.1f, "Tocar a vaca para fora da rua", 2.2f, () => !r.done, () => Herd(r)); r.things.Add(s.gameObject); break; }
                case Kind.MexendoEmCarro: if (ByCar(out Vector3 door, out float dy)) { at = door; r.pos = at; } else dy = north ? 180f : 0f; r.a = Who("Homem de casaco escuro", "ash_traveler", false, at, dy, "Perdi a chave. Perdi a chave, só isso."); WorkMotion.Set(r.a, WorkKind.Wrench); Spot(r, at + Vector3.up, "\"Polícia! O que está fazendo?\"", 3.2f, () => !r.done, () => Prowler(r)); break;
            }
            last = k; Current = r; Started++; GameEvents.Add("rua_" + k); Debug.Log("[Rua] " + k + " em " + LC.AreaName(LC.AreaOf(at)) + " " + at.ToString("F0")); return true;
        }

        void Good(Run r, int rep, string why, int money = 0, string note = null) { r.done = true; r.t = 0f; Reputation.Change(rep, why); if (money > 0) Economy.Earn(money, note ?? why); GameEvents.Add("rua_resolvidas"); SaveSystem.RequestAutosave(); }

        void Calm(Run r) => LC.Choose("Discussão na calçada", "Um cobra o conserto de um para-choque; o outro jura que já estava amassado. Já juntou gente nas janelas.", ("Mandar os dois esfriarem a cabeça", () => { Good(r, 2, "separou uma briga na rua"); LC.Say(r.a.npcName, "Está certo, investigador. Mas ele ainda me deve.", 4f); }), ("Ouvir os dois lados", () => { Good(r, 1, "ouviu os dois lados de uma briga"); LC.Think("Metade para cada um. Nenhum dos dois ficou feliz — sinal de acordo justo.", 4f); }), ("Não é da minha conta", () => { }));
        void Ill(Run r)
        {
            var p = LC.P; FoodDef f = null; foreach (var x in Food.All) if (x.edible && Needs.Count(x.id) > 0 && (f == null || x.satiety < f.satiety)) f = x; var o = new List<(string, Action)>(); if (p.Inv.Medkits > 0) o.Add(("Usar um kit médico", () => { p.Inv.Medkits--; Up(r); Good(r, 3, "socorreu " + r.a.npcName, 15, r.a.npcName + " insistiu em pagar o kit"); }));
            if (f != null) o.Add(("Dar " + f.name.ToLowerInvariant(), () => { Needs.Remove(f.id); Up(r); Good(r, 2, "ajudou " + r.a.npcName); })); o.Add(("Ficar com ele até passar", () => { Up(r); Good(r, 1, "fez companhia a " + r.a.npcName); })); o.Add(("Seguir em frente", () => { })); LC.Choose(r.a.npcName, "Pálido, suando, sentado no chão. \"Não comi nada desde ontem... é a pressão.\"", o.ToArray());
        }
        void Up(Run r) { r.a.SetCrouched(false); r.a.baseMood = Mood.Smile; r.a.baseMoodAmount = 0.4f; }
        void Wallet(Run r) { int cash = rng.Range(18, 47); LC.Choose("Carteira perdida", "Couro gasto, $" + cash + " e a carteira de motorista de um morador de " + (r.town == 1 ? "Ashford" : "Blackwood") + ".", ("Deixar no balcão mais próximo, com o dinheiro", () => Good(r, 3, "devolveu uma carteira perdida")), ("Ficar com o dinheiro", () => { r.done = true; Economy.Earn(cash, "dinheiro de uma carteira achada"); if (rng.Range(0f, 1f) < 0.5f) Reputation.Change(-2, "alguém viu Harper ficar com uma carteira"); }), ("Deixar onde está", () => { })); }
        void Herd(Run r) { if (r.stage > 0) return; r.stage = 1; Street(out float x0, out float x1, out float zN, out float zS, out _); Vector3 a = r.cow.transform.position; float ex = a.x - x0 < x1 - a.x ? x0 - 14f : x1 + 14f; r.cow.lead = WorldMap.Ground(new Vector2(ex, (zN + zS) * 0.5f + 7f)); r.cow.onLed = () => { if (!r.done) { Good(r, 2, "tirou uma vaca do meio da rua", 12, "o dono da vaca agradece"); LC.Think("Fora da rua. O dono vem buscar antes do jantar.", 3.5f); } }; LC.Think("Vamos, moça. Para o mato, que o asfalto não é pasto.", 3.5f); FarmSounds.Play(FarmSounds.Moo, a, 0.9f, 1f, 120f); }
        void Prowler(Run r) { if (r.done) return; r.done = true; r.t = 0f; r.stage = 9; WorkMotion.Set(r.a, WorkKind.None); LC.Say(r.a.npcName, "Perdi a chave! Já estou indo!", 3f); Flee(r.a); Reputation.Change(1, "espantou um ladrão de carros"); GameEvents.Add("rua_resolvidas"); }
        void Flee(NpcCharacter n) { Vector3 d = n.transform.position - LC.PPos; d.y = 0f; float sx = Mathf.Sign(Mathf.Abs(d.x) < 0.5f ? 1f : d.x); n.moveSpeed = 4.6f; n.human?.SetClips("idle", "run", "run"); n.WalkTo(n.transform.position + new Vector3(sx * 70f, 0f, 0f)); }

        void Tick(Run r, float dt)
        {
            r.age += dt; r.t += dt; Vector3 pp = LC.PPos; float d = LC.Flat(r.cow != null ? r.cow.transform.position : r.pos, pp);
            if (d > 170f || r.age > 420f || (r.done && r.t > 14f && !Seen(r)) || (!r.done && r.age > 60f && LC.CampaignBusy(pp, 40f))) { End(); return; }
            switch (r.kind)
            {
                case Kind.Discussao: if (r.done) { if (r.stage == 0) { r.stage = 1; r.a.ambientTalk = r.b.ambientTalk = false; r.a.baseMoodAmount = r.b.baseMoodAmount = 0.2f; r.a.WalkTo(r.pos + Vector3.left * 26f); r.b.WalkTo(r.pos + Vector3.right * 26f); } break; }
                    bool q = r.a.talk.talking || r.b.talk.talking; r.a.ambientTalk = !q && Mathf.Repeat(r.t, 6f) < 3.4f; r.b.ambientTalk = !q && Mathf.Repeat(r.t, 6f) > 2.6f; if (d < 40f) r.idx++; if (r.stage == 0 && d < 30f && r.age > 75f) { r.done = true; r.stage = 1; r.t = 0f; r.b.Knock(Vector3.right, 3.2f); r.a.ambientTalk = r.b.ambientTalk = false; r.a.moveSpeed = 2.4f; r.a.WalkTo(r.pos + Vector3.left * 40f); LC.Think("Um empurrão, e a discussão acabou no chão.", 3.5f); } break;
                case Kind.Furto:
                    if (r.stage == 0) { if (d < 34f) { r.stage = 1; r.a.Frighten(4f); LC.Say(r.a.npcName, "Pega ladrão! Minha bolsa!", 3.5f); LC.Note("Alcance o ladrão"); r.b.moveSpeed = 4.9f; r.b.human?.SetClips("idle", "run", "run"); Go(r); } break; }
                    if (r.done) break; float g = LC.Flat(r.b.transform.position, pp); if (g < 1.9f && !LC.P.InVehicle) { r.done = true; r.t = 0f; r.b.Stopped(); r.b.LookAt(LC.P.transform); r.b.Frighten(20f); LC.Choose("Rapaz de boné", "Sem fôlego, com a bolsa debaixo do casaco. \"Eu ia devolver... eu juro que ia devolver.\"", ("Devolver a bolsa e soltar o rapaz", () => { Good(r, 3, "recuperou uma bolsa roubada", 10, "recompensa de " + r.a.npcName); r.b.Frighten(0.1f); }), ("Devolver a bolsa e chamar a polícia", () => { Good(r, 2, "prendeu um ladrão de bolsas", 20, "recompensa pela bolsa"); GameEvents.Add("rua_presos"); })); }
                    else if (g > 75f || (r.path != null && r.idx >= r.path.Length)) { r.done = true; r.t = 0f; r.b.gameObject.SetActive(false); if (r.age > 4f) LC.Think("Sumiu. Na próxima, corro antes de pensar.", 3f); } break;
                case Kind.VacaNaRua: if (r.cow == null || r.cow.Dead) { r.done = true; } break;
            }
        }
        void Go(Run r) { if (r.done || r.idx >= r.path.Length) return; r.b.WalkTo(WorldMap.Ground(LC.V2(r.path[r.idx])), () => { r.idx++; Go(r); }); }
        bool Seen(Run r) { foreach (var n in new[] { r.a, r.b }) if (n != null && n.gameObject.activeSelf && LC.Visible(n.transform.position, 60f)) return true; return r.cow != null && LC.Visible(r.cow.transform.position, 60f); }

        public void End() { var r = Current; Current = null; if (r == null) return; foreach (var g in r.things) if (g != null) Destroy(g); foreach (var n in new[] { r.a, r.b }) if (n != null) { n.SetCrouched(false); n.ambientTalk = false; n.human?.SetClips("idle", "walkslow", "walk"); n.gameObject.SetActive(false); } if (r.cow != null) Destroy(r.cow.gameObject); }
    }
}
