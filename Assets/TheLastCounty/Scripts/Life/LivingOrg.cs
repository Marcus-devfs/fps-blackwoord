using System;
using System.Collections.Generic;
using System.Text;
using UnityEngine;

namespace TheLastCounty
{
    /// <summary>
    /// The organisation behind Vernon Blake's loans and Lyle Dawes' gang. Four layers: the boss (never named), two
    /// regional commanders, the local leaders who run the hideouts, and the men on the roads. What it knows of Harper
    /// is two numbers kept as save counters (nothing new in the save format): <b>heat</b> (how much she has cost it,
    /// 0–100, cools a little every day) and <b>knowledge</b> (how well it knows her habits, 0–100). It also remembers the
    /// <i>area</i> where it last heard of her — never her exact position: its men go looking on the roads of that area.
    /// </summary>
    public static class Org
    {
        public const string HeatKey = "org_heat", KnowKey = "org_know", AreaKey = "org_area", DayKey = "org_day", BoardDoc = "lc_org_quadro";
        public static int Heat => GameEvents.Count(HeatKey);
        public static int Know => GameEvents.Count(KnowKey);
        public static CountyArea LastArea => (CountyArea)Mathf.Clamp(GameEvents.Count(AreaKey), 0, 3);
        public static int Cleared { get { int n = 0; foreach (var h in Hideouts.Defs) if (GameEvents.Has("org_hideout_" + h.id)) n++; return n; } }

        public static readonly string[] Commanders = { "Ross Keller", "Vic Marlow" };
        public static string CommanderFor(CountyArea a) => a == CountyArea.Ashford ? Commanders[1] : Commanders[0];
        public static bool CommanderDead(string name) => GameEvents.Has("org_cmdr_" + name.Split(' ')[1].ToLowerInvariant());

        /// <summary>Harper hurt the organisation (helped a victim, killed its men, took its papers or money).</summary>
        public static void Harm(int amount, Vector3 where, string why)
        {
            if (amount <= 0) return;
            bool first = GameEvents.Count("org_harm") == 0;
            GameEvents.Add("org_harm");
            LC.SetCount(HeatKey, Mathf.Clamp(Heat + amount, 0, 100));
            LC.SetCount(KnowKey, Mathf.Clamp(Know + Mathf.CeilToInt(amount * 0.6f), 0, 100));
            LC.SetCount(AreaKey, (int)LC.AreaOf(where));
            if (first) LC.Think("Esses caras não agem sozinhos. Alguém vai ficar sabendo do que eu fiz aqui.", 5f);
            else if (Heat >= 60 && !GameEvents.Has("org_warn60")) { GameEvents.SetFlag("org_warn60"); LC.Think("Já mexi demais com essa gente. Vão vir atrás de mim — melhor ficar de olho no retrovisor.", 5f); }
            Debug.Log("[Organização] +" + amount + " (" + why + "): calor " + Heat + ", conhecimento " + Know + ", área " + LC.AreaName(LastArea));
            Reveal(1);
        }

        /// <summary>Harper took the envelope, kept her head down: the organisation cools off.</summary>
        public static void Calm(int amount) => LC.SetCount(HeatKey, Mathf.Clamp(Heat - amount, 0, 100));

        /// <summary>Once a day: heat cools (the men have other business), knowledge fades slowly.</summary>
        public static void DailyTick()
        {
            int day = LC.Day;
            int last = GameEvents.Count(DayKey);
            if (last == 0) { LC.SetCount(DayKey, day); return; }
            if (day <= last) return;
            int days = Mathf.Min(5, day - last);
            LC.SetCount(DayKey, day);
            LC.SetCount(HeatKey, Mathf.Max(0, Heat - 10 * days));
            LC.SetCount(KnowKey, Mathf.Max(0, Know - 3 * days));
        }

        /// <summary>The layers Harper has seen so far: 1 local leaders, 2 commanders, 3 someone above them.</summary>
        public static int Rank => GameEvents.Has("org_rank3") ? 3 : GameEvents.Has("org_rank2") ? 2 : GameEvents.Has("org_rank1") ? 1 : 0;

        public static void Reveal(int rank)
        {
            bool changed = false;
            for (int r = 1; r <= rank; r++) if (!GameEvents.Has("org_rank" + r)) { GameEvents.SetFlag("org_rank" + r); changed = true; }
            UpdateBoard();
            var p = LC.P;
            if (p != null && !p.Inv.Docs.Contains(BoardDoc)) { p.Inv.Docs.Add(BoardDoc); LC.Note("Novo no diário: " + StoryContent.Doc(BoardDoc)?.title); }
            else if (changed && rank >= 2) LC.Note("Quadro da organização atualizado (diário)");
        }

        public static void UpdateBoard()
        {
            var sb = new StringBuilder();
            sb.Append("Anotações da Harper sobre quem está por trás do Blake e do Dawes.\n\n");
            sb.Append("<b>Na estrada</b> — homens armados em picapes escuras. Assaltam, cobram, vigiam. Alguns usavam as mesmas jaquetas do bando do Lyle Dawes.\n\n");
            if (Rank >= 1)
            {
                sb.Append("<b>Chefes locais</b> — cada esconderijo tem um responsável:\n");
                foreach (var h in Hideouts.Defs)
                {
                    bool known = GameEvents.Has("org_hint_" + h.id) || GameEvents.Has("org_hideout_" + h.id) || Rank >= 2;
                    string state = GameEvents.Has("org_leader_" + h.id) ? " <color=#8fbf7a>(fora de combate)</color>" : GameEvents.Has("org_hideout_" + h.id) ? " <color=#8fbf7a>(esconderijo limpo)</color>" : "";
                    sb.Append("· ").Append(h.leader).Append(" — ").Append(known ? h.name + ", " + Discoveries.Bearing(LC.G(WorldMap.Town), LC.G(h.pos)) + " do centro de Blackwood" : "lugar desconhecido").Append(state).Append('\n');
                }
                sb.Append('\n');
            }
            if (Rank >= 2)
            {
                sb.Append("<b>Comandantes</b> — os chefes locais respondem a dois homens:\n");
                sb.Append("· ").Append(Commanders[0]).Append(", Blackwood e o vale").Append(CommanderDead(Commanders[0]) ? " <color=#8fbf7a>(morto)</color>" : "").Append('\n');
                sb.Append("· ").Append(Commanders[1]).Append(", Ashford e o leste").Append(CommanderDead(Commanders[1]) ? " <color=#8fbf7a>(morto)</color>" : "").Append("\n\n");
            }
            if (Rank >= 3)
                sb.Append("<b>Acima deles</b> — alguém que ninguém chama pelo nome. \"O homem de cima.\" As ordens chegam por envelope, nunca por telefone.\n\n");
            sb.Append("<size=18><color=#9a9284>Quanto mais eu atrapalho, mais eles procuram por mim na região onde me viram pela última vez. ");
            sb.Append("Hoje: ").Append(Heat >= 60 ? "estão caçando ativamente" : Heat >= 30 ? "estão atentos" : Heat > 0 ? "ouviram falar de mim" : "não sabem de mim").Append(".</color></size>");
            StoryContent.RegisterExtra(BoardDoc, "Quadro: a organização", sb.ToString());
        }
    }

    // ------------------------------------------------------------------ hideouts

    public class HideoutDef
    {
        public string id, name, kind, leader, reason, docId; public Vector2 pos; public float yaw; public int members, money;
        public Vector3 world; public readonly List<Vector3> spots = new List<Vector3>();
    }

    /// <summary>
    /// Four hideouts of the organisation, on new short tracks off the old roads (map expansion): an abandoned quarry
    /// shed, a farm the gang took over, a camp by the river and a cabin deep in the Ashford woods. Built with the world
    /// (their loot is tracked by the save like any other one-shot pickup); their men are spawned only while Harper is
    /// close and stop existing when she leaves. Cleared hideouts stay cleared (save flags).
    /// </summary>
    public static class Hideouts
    {
        public static readonly List<HideoutDef> Defs = new List<HideoutDef>
        {
            new HideoutDef { id = "galpao", name = "Galpão da Pedreira", kind = "galpao", leader = "Boone Raker", pos = new Vector2(346f, -154f), yaw = 106f, members = 4, money = 140,
                reason = "Um galpão de pedreira abandonado, com marcas de pneu novas na terra." },
            new HideoutDef { id = "kessler", name = "Sítio Kessler", kind = "sitio", leader = "Tate Kessler", pos = new Vector2(-308f, 122f), yaw = 160f, members = 4, money = 110,
                reason = "Um sítio esquecido no fim de uma estrada de terra. Tem gente morando — e vigiando." },
            new HideoutDef { id = "rio", name = "Acampamento do Rio", kind = "acampamento", leader = "Sully Odom", pos = new Vector2(722f, 192f), yaw = 60f, members = 3, money = 90,
                reason = "Barracas camufladas na mata, perto do Rio Ash. Daqui dá para vigiar a ponte." },
            new HideoutDef { id = "matafunda", name = "Casa da Mata Funda", kind = "casa", leader = "Coyle Henning", pos = new Vector2(996f, -258f), yaw = 300f, members = 4, money = 160,
                reason = "Uma casa de madeira escondida no fundo da mata, longe de tudo. As janelas foram tapadas por dentro." },
        };

        public static HideoutDef Get(string id) => Defs.Find(h => h.id == id);
        public static bool IsCleared(HideoutDef h) => GameEvents.Has("org_hideout_" + h.id);

        public static void Build(Transform root)
        {
            RegisterDocs();
            var parent = root.NewChild("Esconderijos");
            foreach (var h in Defs)
            {
                try { BuildOne(h, parent); }
                catch (Exception e) { Debug.LogError("[Esconderijos] " + h.id + ": " + e); }
            }
            Debug.Log("[Esconderijos] " + Defs.Count + " construídos: " + string.Join(", ", Defs.ConvertAll(d => d.id + " " + Mathf.RoundToInt(d.pos.x) + "," + Mathf.RoundToInt(d.pos.y))));
        }

        static Vector3 W(HideoutDef h, float x, float z) => LC.G(h.pos + Rot(new Vector2(x, z), h.yaw));
        static Vector2 Rot(Vector2 v, float yaw)
        {
            float r = -yaw * Mathf.Deg2Rad; float c = Mathf.Cos(r), s = Mathf.Sin(r);
            return new Vector2(v.x * c - v.y * s, v.x * s + v.y * c);
        }

        static void BuildOne(HideoutDef h, Transform parent)
        {
            Vegetation.I?.NoVegetation.Add(new Rect(h.pos.x - 24f, h.pos.y - 24f, 48f, 48f));
            h.world = LC.G(h.pos);
            h.spots.Clear();
            Kit k;
            switch (h.kind)
            {
                case "galpao":
                {
                    var s = new BuildingSpec
                    {
                        name = "Esconderijo_Galpao", pos = h.pos, yRot = h.yaw, w = 14f, d = 10f, h = 4.6f,
                        outer = WM.RustMetal, inner = WM.ConcreteDark, floor = WM.ConcreteDark, roof = WM.RustMetal, roofType = RoofType.Gable,
                        trim = WM.TrimDark, ceiling = WM.RustMetal, foundation = WM.Concrete, roofPitch = 0.25f, lights = true, flicker = true,
                        lightColor = new Color(1f, 0.85f, 0.6f), lightIntensity = 1.2f, brokenGlass = true, floorSurface = Surface.Concrete,
                    };
                    s.front.Add(Opening.Hole(0f, 3.8f, 3.6f)); s.front.Add(Opening.Window(-4.8f)); s.front.Add(Opening.Window(4.8f));
                    s.back.Add(Opening.Door(4f)); s.left.Add(Opening.Window(0f)); s.right.Add(Opening.Window(0f));
                    k = BuildingBuilder.Build(s, parent, null);
                    for (int i = 0; i < 4; i++) Props.Crate(k, new Vector3(-5.6f + (i % 2) * 0.9f, (i / 2) * 0.8f, 3.6f), i * 7f, 0.8f);
                    Props.Crate(k, new Vector3(5.2f, 0f, 3.8f), 12f, 0.9f);
                    Props.Barrel(k, new Vector3(6f, 0f, -3.6f)); Props.Barrel(k, new Vector3(5.3f, 0f, -3.9f));
                    Props.Table(k, new Vector3(1.5f, 0f, 2.6f), 0f, 1.6f, 0.9f);
                    Props.Chair(k, new Vector3(1.0f, 0f, 1.8f), 10f); Props.Chair(k, new Vector3(2.1f, 0f, 1.8f), -20f);
                    Props.Bed(k, new Vector3(-5.4f, 0f, -2.6f), 90f, true);
                    Props.Real(k.root, "jerrycan", new Vector3(4.2f, 0f, -3.9f), 30f, 1f, null, false);
                    Props.Real(k.root, "tyre", new Vector3(-3f, 0f, -4.2f), 10f, 1f);
                    k.Finish();
                    Loot(h, parent, k.World(new Vector3(1.2f, 0.8f, 2.7f)), k.World(new Vector3(1.9f, 0.82f, 2.5f)), k.World(new Vector3(-5.6f, 1.62f, 3.6f)), k.World(new Vector3(5.2f, 0.92f, 3.8f)));
                    Props.Car(parent, W(h, -3f, -11f), h.yaw + 75f, WM.Black, false, false, true);
                    h.spots.Add(k.World(new Vector3(2f, 0f, 0f))); h.spots.Add(k.World(new Vector3(-3f, 0f, 1f))); h.spots.Add(W(h, 4f, -9f));
                    h.spots.Add(W(h, -6f, -8f)); h.spots.Add(k.World(new Vector3(4.5f, 0f, 2.5f))); h.spots.Add(W(h, 9f, 0f));
                    break;
                }
                case "sitio":
                {
                    var s = new BuildingSpec
                    {
                        name = "Esconderijo_Sitio", pos = h.pos, yRot = h.yaw, w = 8.5f, d = 6.5f, h = 2.7f,
                        outer = WM.SidingGrey, inner = WM.Plaster, floor = WM.FloorDark, roof = WM.Shingles, roofType = RoofType.Gable,
                        trim = WM.TrimDark, ceiling = WM.Plank, foundation = WM.Stone, porch = true, porchDepth = 1.8f, lights = true, lightIntensity = 1.4f,
                    };
                    s.front.Add(Opening.Door(-1.5f)); s.front.Add(Opening.Window(1.8f)); s.left.Add(Opening.Window(0f)); s.back.Add(Opening.Door(2.5f)); s.right.Add(Opening.Window(-1f));
                    k = BuildingBuilder.Build(s, parent, null);
                    Props.Table(k, new Vector3(1.5f, 0f, 1.6f), 0f, 1.4f, 0.8f);
                    Props.Chair(k, new Vector3(1.5f, 0f, 0.8f), 0f);
                    Props.Bed(k, new Vector3(-3f, 0f, 1.8f), 0f, true);
                    Props.Shelf(k, new Vector3(-3.6f, 0f, -1.6f), 90f, false, 1.2f, 77);
                    Props.Crate(k, new Vector3(3.4f, 0f, -2.4f), 10f, 0.7f);
                    k.Finish();
                    Loot(h, parent, k.World(new Vector3(1.2f, 0.8f, 1.7f)), k.World(new Vector3(1.9f, 0.82f, 1.5f)), k.World(new Vector3(-3.6f, 1.2f, -1.6f)), k.World(new Vector3(3.4f, 0.72f, -2.4f)));
                    // the barn-like shed and the gang's pickup in the yard
                    var shed = Props.Standalone("GalpaoSitio", parent, h.pos + Rot(new Vector2(9f, 3f), h.yaw), h.yaw + 90f);
                    shed.Box(WM.BarnRed, new Vector3(0f, 1.6f, 0f), new Vector3(5f, 3.2f, 4f));
                    shed.Box(WM.MetalRoof, new Vector3(0f, 3.3f, 0f), new Vector3(5.4f, 0.12f, 4.4f), false);
                    shed.Finish();
                    Props.Car(parent, W(h, -4f, -8f), h.yaw + 20f, WM.CarRed, false, false, true);
                    Props.Car(parent, W(h, 6f, -9f), h.yaw - 30f, WM.CarBlue, false, true, true);
                    h.spots.Add(k.World(new Vector3(0f, 0f, 0f))); h.spots.Add(W(h, 0f, -6f)); h.spots.Add(W(h, 8f, -4f));
                    h.spots.Add(W(h, -6f, -5f)); h.spots.Add(W(h, 5f, 7f)); h.spots.Add(W(h, -8f, 3f));
                    break;
                }
                case "acampamento":
                {
                    k = new Kit("Esconderijo_Acampamento", parent, h.world, h.yaw);
                    k.surface = Surface.Wood;
                    Tent(k, new Vector3(-3.4f, 0f, 1.8f), 15f, WM.Fabric);
                    Tent(k, new Vector3(3.2f, 0f, 2.4f), -20f, WM.Leather);
                    Tent(k, new Vector3(0f, 0f, 4.6f), 90f, WM.Fabric);
                    // camouflage net on poles over the stores
                    foreach (var x in new[] { -1.8f, 1.8f }) foreach (var z in new[] { -2.6f, -0.4f }) k.Box(WM.Wood, new Vector3(x, 0.9f, z), new Vector3(0.08f, 1.8f, 0.08f), false);
                    k.Box(WM.Grass != null ? WM.Grass : WM.Fabric, new Vector3(0f, 1.82f, -1.5f), new Vector3(4f, 0.03f, 2.8f), false);
                    Props.Crate(k, new Vector3(-0.8f, 0f, -1.6f), 5f, 0.8f);
                    Props.Crate(k, new Vector3(0.5f, 0f, -1.4f), -10f, 0.7f);
                    Props.Barrel(k, new Vector3(1.4f, 0f, -2.2f));
                    Props.Real(k.root, "firepit", new Vector3(0f, 0f, 1.6f), 0f, 1f);
                    Props.Real(k.root, "stump", new Vector3(1.2f, 0f, 0.8f), 0f, 1f);
                    Props.Real(k.root, "lantern", new Vector3(-1.2f, 0f, 0.6f), 0f, 1f, null, false);
                    k.Box(WM.Metal, new Vector3(0.5f, 0.76f, -1.4f), new Vector3(0.36f, 0.12f, 0.24f), false, 10f);
                    k.Finish();
                    Loot(h, parent, k.World(new Vector3(-0.8f, 0.82f, -1.7f)), k.World(new Vector3(0.5f, 0.84f, -1.4f)), k.World(new Vector3(-0.6f, 0.82f, -1.4f)), k.World(new Vector3(1.4f, 0.95f, -2.2f)));
                    h.spots.Add(W(h, 0f, 0f)); h.spots.Add(W(h, -5f, -3f)); h.spots.Add(W(h, 5f, -4f)); h.spots.Add(W(h, 2f, 6f)); h.spots.Add(W(h, -6f, 5f));
                    break;
                }
                default:   // casa
                {
                    var s = new BuildingSpec
                    {
                        name = "Esconderijo_Casa", pos = h.pos, yRot = h.yaw, w = 7f, d = 6f, h = 2.7f,
                        outer = WM.Log, inner = WM.Plank, floor = WM.FloorDark, roof = WM.RustMetal, roofType = RoofType.Gable,
                        trim = WM.TrimDark, ceiling = WM.Plank, foundation = WM.Stone, roofPitch = 0.45f, porch = true, porchDepth = 1.6f,
                        lights = true, lightIntensity = 1.1f, flicker = true,
                    };
                    s.front.Add(Opening.Door(-1.2f)); s.front.Add(Opening.Window(1.6f, 0.9f)); s.left.Add(Opening.Window(0f, 0.9f)); s.back.Add(Opening.Door(1.8f));
                    k = BuildingBuilder.Build(s, parent, null);
                    Props.Table(k, new Vector3(1.4f, 0f, 1.4f), 0f, 1.2f, 0.8f);
                    Props.Chair(k, new Vector3(1.4f, 0f, 0.6f), 180f);
                    Props.Bed(k, new Vector3(-2.2f, 0f, 1.6f), 90f, true);
                    Props.Stove(k, new Vector3(2.6f, 0f, -1.9f), -90f);
                    Props.Crate(k, new Vector3(-2.6f, 0f, -1.9f), 0f, 0.8f);
                    // boards nailed over the windows from the inside
                    k.Box(WM.Plank, new Vector3(1.6f, 1.5f, -2.85f), new Vector3(1.3f, 1.2f, 0.04f), false);
                    k.Finish();
                    Loot(h, parent, k.World(new Vector3(1.1f, 0.8f, 1.5f)), k.World(new Vector3(1.8f, 0.82f, 1.3f)), k.World(new Vector3(-2.6f, 0.82f, -1.9f)), k.World(new Vector3(-2.2f, 0.62f, 1.2f)));
                    Props.Car(parent, W(h, 5f, -7f), h.yaw + 60f, WM.Black, false, false, true);
                    h.spots.Add(k.World(new Vector3(0f, 0f, 0f))); h.spots.Add(W(h, 0f, -6f)); h.spots.Add(W(h, 6f, -2f)); h.spots.Add(W(h, -6f, -3f)); h.spots.Add(W(h, 2f, 7f));
                    break;
                }
            }
            // a hand-painted keep-out sign at the track's end
            var sign = Props.SignText(parent, W(h, 0f, -16f) + Vector3.up * 1.3f, Quaternion.Euler(0f, h.yaw, 0f), "PROPRIEDADE PARTICULAR\nNÃO ENTRE", 1.8f, 0.6f, 24, new Color(0.85f, 0.2f, 0.15f), WM.Plank);
            if (sign != null) sign.name = "Placa_" + h.id;
            var watch = new GameObject("Esconderijo_" + h.id);
            watch.transform.SetParent(parent, false);
            watch.transform.position = h.world;
        }

        static void Tent(Kit k, Vector3 c, float yaw, Material m)
        {
            Quaternion q = Quaternion.Euler(0f, yaw, 0f);
            foreach (var side in new[] { -1f, 1f })
                k.Box(m, c + q * new Vector3(side * 0.55f, 0.62f, 0f), new Vector3(0.03f, 1.45f, 2.3f), false, yaw, 0f, side * -38f);
            foreach (var z in new[] { -1.15f, 1.15f }) k.Box(WM.Wood, c + q * new Vector3(0f, 0.6f, z), new Vector3(0.04f, 1.2f, 0.04f), false, yaw);
            k.Collider(c + Vector3.up * 0.5f, new Vector3(1.6f, 1f, 2.3f), q, Surface.Wood);
        }

        /// <summary>Papers, money, ammunition and a medkit (one-shot pickups: the save keeps them taken).</summary>
        static void Loot(HideoutDef h, Transform parent, Vector3 docAt, Vector3 moneyAt, Vector3 ammoAt, Vector3 kitAt)
        {
            Props.Document(parent, docAt, h.yaw + 20f, h.docId);
            var go = new GameObject("DinheiroOrg_" + h.id);
            go.transform.SetParent(parent, true);
            go.transform.position = moneyAt;
            var ai = go.AddComponent<ActionInteractable>();
            ai.prompt = "Pegar o dinheiro da organização (" + Economy.Fmt(h.money) + ")"; ai.oneShot = true;
            ai.action = () =>
            {
                Economy.Earn(h.money, "dinheiro do " + h.name);
                GameEvents.SetFlag("org_took_" + h.id);
                AudioManager.UI(SoundBank.I?.Paper, 0.6f);
                var g = go.GetComponentInChildren<Glint>(true); if (g != null) UnityEngine.Object.Destroy(g.gameObject);
                Org.Harm(6, h.world, "levou o dinheiro");
                LivingCounty.I?.Recovery(h);
                SaveSystem.RequestAutosave();
            };
            ai.EnsureTrigger(Vector3.one * 0.45f);
            Glint.Attach(go.transform, Vector3.up * 0.1f);
            Props.AmmoBox(parent, ammoAt, h.kind == "galpao" || h.kind == "casa" ? ItemKind.RifleAmmo : ItemKind.Shells, 8);
            Props.Ammo(parent, ammoAt + Vector3.right * 0.25f, 14);
            Props.Medkit(parent, kitAt);
        }

        static void RegisterDocs()
        {
            foreach (var h in Defs) h.docId = "lc_doc_" + h.id;
            StoryContent.RegisterExtra("lc_doc_galpao", "Caderno de carga (Galpão da Pedreira)",
                "Semana 3 — 2 caixas p/ o Dawes (motel). 1 caixa volta: \"molhada\". Cobrar.\n\n" +
                "O Raker quer mais gente na Rota 9 de noite. Picape preta na curva do posto velho. Quem parar, paga pedágio.\n\n" +
                "Recado do Keller: o Blake pediu mais prazo de novo. Não tem mais prazo. Se ele não pagar, a gente cobra dos devedores dele direto.\n\n" +
                "— B.R.");
            StoryContent.RegisterExtra("lc_doc_kessler", "Carta sem envelope (Sítio Kessler)",
                "Tate,\n\nO sítio do seu pai é nosso enquanto a dívida existir. Você cuida do lugar, guarda as caixas no galpão e não pergunta. " +
                "O Keller passa aqui na lua nova. Tenha o dinheiro contado.\n\nSe aparecer polícia do estado, você nunca ouviu falar da gente. " +
                "A investigadora nova já fez perguntas demais em Blackwood.\n\n— R.K.");
            StoryContent.RegisterExtra("lc_doc_rio", "Bilhete dobrado (Acampamento do Rio)",
                "Sully — fica de olho na ponte. Toda viatura que cruzar, anota a hora. O Marlow quer saber quando Ashford fica sem polícia de madrugada.\n\n" +
                "Não acende fogo depois das dez. Os caçadores do vale enxergam fumaça de longe.\n\n" +
                "As entregas para o Voss Transportes estão suspensas até segunda ordem. Ordem de cima, não do Marlow.");
            StoryContent.RegisterExtra("lc_doc_matafunda", "Livro de contas (Casa da Mata Funda)",
                "Coyle Henning — caixa de Ashford.\n\nEntradas: pedágio Rota 9, cobrança Kowalski, \"empréstimos\" do Blake (repasse 30%).\n" +
                "Saídas: Marlow (metade), Keller (um quarto), envelope de cima (o resto).\n\n" +
                "Nota à margem: o envelope de cima vai sempre lacrado. Nem o Marlow sabe para quem. Ele só diz \"o homem de cima não gosta de barulho\".");
            StoryContent.RegisterExtra("lc_doc_negocio", "Placas anotadas",
                "Duas picapes, uma preta e uma cinza, sem placa de trás. Cinco homens. Um deles chamava o outro de \"comandante\".\n\n" +
                "Ouvi: \"o Keller quer o dinheiro do vale na sexta\" e \"o Marlow cuida de Ashford, não se mete\".\n\n" +
                "Eles têm hierarquia. Não é um bando — é uma empresa.");
            StoryContent.RegisterExtra("lc_doc_comandante", "Agenda do comandante",
                "Encontros na lua nova. Dinheiro em envelope lacrado, sem nome.\n\n" +
                "\"Não falar o nome dele. Nem por rádio, nem bêbado, nem para a família. Quem falou, sumiu.\"\n\n" +
                "Três páginas arrancadas. Na última que sobrou, só um número de caixa postal em Ashford.");
            Org.UpdateBoard();
        }

        // ------------------------------------------------------------------ runtime: the men are there only while Harper is

        static readonly Dictionary<string, float> spawnedAt = new Dictionary<string, float>();
        static readonly HashSet<string> active = new HashSet<string>();
        static readonly Dictionary<string, EnemyBase> leaders = new Dictionary<string, EnemyBase>();
        public static int ActiveCount => active.Count;

        public static string Group(HideoutDef h) => LC.GroupPrefix + "h_" + h.id;

        public static void Tick()
        {
            var p = LC.P; if (p == null) return;
            Vector3 pp = p.transform.position;
            foreach (var h in Defs)
            {
                float d = LC.Flat(pp, h.world);
                string g = Group(h);
                if (active.Contains(g))
                {
                    int alive = EnemyBase.AliveInGroup(g);
                    if (alive == 0)
                    {
                        active.Remove(g);
                        if (!IsCleared(h)) OnCleared(h);
                    }
                    else if (d > 300f)
                    {
                        // Harper left: the men stop existing (the hideout is manned again when she comes back)
                        foreach (var e in EnemyBase.All.ToArray()) if (e != null && e.group == g) UnityEngine.Object.Destroy(e.gameObject);
                        active.Remove(g);
                    }
                    if (leaders.TryGetValue(h.id, out var lead) && lead != null && !lead.IsAlive && !GameEvents.Has("org_leader_" + h.id))
                    {
                        GameEvents.SetFlag("org_leader_" + h.id);
                        Org.Harm(12, h.world, "chefe local " + h.leader);
                        Org.Reveal(2);
                        LC.Think(h.leader + " caiu. Ele era quem mandava aqui — e respondia a alguém.", 4f);
                    }
                    continue;
                }
                if (IsCleared(h) || d > 165f) continue;
                if (LC.CampaignBusy(pp, 120f)) continue;
                Spawn(h);
            }
        }

        static void Spawn(HideoutDef h)
        {
            string g = Group(h);
            active.Add(g);
            var rng = new Rng(Environment.TickCount);
            int n = h.members + (Org.Heat >= 50 ? 1 : 0);
            for (int i = 0; i < n && i < h.spots.Count; i++)
            {
                Vector3 at = h.spots[i];
                var t = i == 0 ? EnemyType.Guard : (i % 3 == 2 ? EnemyType.Thug : EnemyType.Gunman);
                var patrol = new[] { at, h.world + new Vector3(rng.Range(-12f, 12f), 0f, rng.Range(-12f, 12f)), at + new Vector3(rng.Range(-5f, 5f), 0f, rng.Range(-5f, 5f)) };
                var e = EnemyBase.SpawnTactical(t, at, g, patrol, false, h.world, 32f);
                if (i == 0) { e.maxHealth = 210f; leaders[h.id] = e; e.name = "Chefe_" + h.leader; }
            }
            if (!GameEvents.Has("org_seen_" + h.id))
            {
                GameEvents.SetFlag("org_seen_" + h.id);
                LC.Think(h.reason, 5f);
            }
            GameEvents.SetFlag("org_hint_" + h.id);
        }

        static void OnCleared(HideoutDef h)
        {
            GameEvents.SetFlag("org_hideout_" + h.id);
            GameEvents.Add("org_hideouts");
            Org.Harm(20, h.world, "esconderijo " + h.name);
            Reputation.Change(4, "esconderijo da organização desmontado (" + h.name + ")");
            AudioManager.I?.Sting(SoundBank.I?.StingComplete);
            LC.Note("Esconderijo limpo: " + h.name + " (" + Org.Cleared + "/" + Defs.Count + ")");
            if (Org.Cleared >= 3) Org.Reveal(3);
            Org.UpdateBoard();
            SaveSystem.RequestAutosave();
        }

        /// <summary>The nearest hideout Harper has not cleared (for tips from people she helps).</summary>
        public static HideoutDef NearestOpen(Vector3 from)
        {
            HideoutDef best = null; float bd = float.MaxValue;
            foreach (var h in Defs)
            {
                if (IsCleared(h)) continue;
                float d = LC.Flat(from, h.world);
                if (d < bd) { bd = d; best = h; }
            }
            return best;
        }

        public static void ResetRuntime() { active.Clear(); leaders.Clear(); spawnedAt.Clear(); }
    }
}
