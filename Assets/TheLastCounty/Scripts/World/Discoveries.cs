using System;
using System.Collections.Generic;
using UnityEngine;

namespace TheLastCounty
{
    /// <summary>
    /// Mundo Livre: places worth a detour, off every road and every mission. Each has its reason to be there (a hunter's
    /// stand, a loggers' camp, a ranger's cabin, a smugglers' cache), something useful to take (money, ammunition, food,
    /// a medkit) and a note that tells of the county and points to the next place or to the hunting grounds. Built with
    /// the world, before the trees, so pickups and notes are tracked by the save like any other (by position); finding
    /// a place sets a flag (descoberta_*). Nothing here is needed by the campaign.
    /// </summary>
    public static class Discoveries
    {
        public class Site
        {
            public string id, name, reason; public Vector3 pos; public float yaw;
        }

        public static readonly List<Site> Sites = new List<Site>();
        public static Site Get(string id) => Sites.Find(s => s.id == id);
        public static bool Found(string id) => GameEvents.Has("descoberta_" + id);
        public static int FoundCount { get { int n = 0; foreach (var s in Sites) if (Found(s.id)) n++; return n; } }

        public static void Build(Transform root)
        {
            Sites.Clear();
            RegisterDocs();
            var parent = root.NewChild("Descobertas");
            Try("posto_hadley", () => HunterStand(parent));
            Try("acampamento_lenhadores", () => LoggersCamp(parent));
            Try("cabana_guarda", () => RangerCabin(parent));
            Try("esconderijo_vale", () => Cache(parent));
            try { CountyGuide.Register(); root.gameObject.AddComponent<CountyGuideGiver>(); }
            catch (Exception e) { Debug.LogWarning("[Caderno] " + e.Message); }
            Debug.Log("[Descobertas] " + Sites.Count + " lugares: " + string.Join(", ", Sites.ConvertAll(s => s.id + " " + Mathf.RoundToInt(s.pos.x) + "," + Mathf.RoundToInt(s.pos.z))));
        }

        static void Try(string id, Action a)
        {
            try { a(); } catch (Exception e) { Debug.LogError("[Descobertas] " + id + ": " + e); }
        }

        // ------------------------------------------------------------------ places

        /// <summary>A raised deer stand at the edge of the valley's west woods, where the deer come out at dusk.</summary>
        static void HunterStand(Transform parent)
        {
            var site = Place("posto_hadley", "Posto de caça do velho Hadley", new Vector2(-110f, -820f), 100f, 9f,
                "Uma plataforma de caça de madeira, virada para a clareira. Alguém passou muitas madrugadas aqui.");
            var k = new Kit("PostoDeCaca", parent, site.pos, site.yaw);
            k.surface = Surface.Wood;
            float top = 2.6f;
            foreach (var x in new[] { -0.8f, 0.8f })
                foreach (var z in new[] { -0.8f, 0.8f })
                    k.Box(WM.Log, new Vector3(x, top * 0.5f - 0.4f, z), new Vector3(0.14f, top + 0.8f, 0.14f), true, 0f, x * 2f, z * 2f);
            k.Box(WM.Plank, new Vector3(0f, top, 0f), new Vector3(1.9f, 0.08f, 1.9f));
            foreach (var z in new[] { -0.92f, 0.92f }) k.Box(WM.Plank, new Vector3(0f, top + 0.55f, z), new Vector3(1.9f, 0.08f, 0.05f), false);
            k.Box(WM.Plank, new Vector3(0.92f, top + 0.55f, 0f), new Vector3(0.05f, 0.08f, 1.9f), false);
            // a tarp roof and the old man's chair up there
            k.Box(WM.Fabric, new Vector3(0f, top + 1.55f, 0f), new Vector3(2.1f, 0.04f, 2.1f), false, 0f, 0f, 8f);
            foreach (var x in new[] { -0.85f, 0.85f }) k.Box(WM.Wood, new Vector3(x, top + 0.8f, -0.85f), new Vector3(0.06f, 1.5f, 0.06f), false);
            Props.Chair(k, new Vector3(0.2f, top + 0.04f, 0.1f), 90f);
            Props.Real(k.root, "ladder", new Vector3(-1.15f, 0f, 0f), 90f, 1f, null, false);
            // at its foot: a lockbox, a bucket and the rubbish of long waits
            Props.Crate(k, new Vector3(1.4f, 0f, -0.9f), 20f, 0.55f);
            Props.Real(k.root, "bucket", new Vector3(1.5f, 0f, 0.4f), 0f, 1f, null, false);
            Props.Real(k.root, "stump", new Vector3(-1.6f, 0f, 1.6f), 40f, 1f);
            k.Box(WM.Metal, new Vector3(1.4f, 0.6f, -0.9f), new Vector3(0.32f, 0.12f, 0.22f), false, 15f);
            k.Finish();
            Props.AmmoBox(parent, k.World(new Vector3(1.32f, 0.72f, -0.95f)), ItemKind.RifleAmmo, 10);
            Food(parent, k.World(new Vector3(1.5f, 0.6f, -0.8f)), Food_Jerky, 2, "Pegar carne-seca da lata");
            Props.Document(parent, k.World(new Vector3(1.25f, 0.57f, -0.7f)), site.yaw + 30f, "ml_caderno_hadley");
        }

        /// <summary>Loggers' camp left in the north woods when the sawmill stopped buying.</summary>
        static void LoggersCamp(Transform parent)
        {
            var site = Place("acampamento_lenhadores", "Acampamento abandonado dos lenhadores", new Vector2(110f, 255f), 210f, 11f,
                "Barracas rasgadas e uma fogueira fria. Saíram com pressa — ou sem dinheiro para voltar.");
            var k = new Kit("AcampamentoLenhadores", parent, site.pos, site.yaw);
            k.surface = Surface.Wood;
            Tent(k, new Vector3(-3f, 0f, 1.5f), 10f, WM.Fabric);
            Tent(k, new Vector3(2.8f, 0f, 2.6f), -25f, WM.Leather);
            Props.Real(k.root, "firepit", new Vector3(0f, 0f, -1f), 0f, 1f);
            Props.Real(k.root, "stump", new Vector3(1.8f, 0f, -2.2f), 0f, 1f);
            Props.Real(k.root, "axe", new Vector3(1.8f, 0.45f, -2.2f), 60f, 1f, null, false);
            Props.Real(k.root, "deadtrunk", new Vector3(-1.6f, 0f, -3.2f), 80f, 1f);
            Props.Real(k.root, "lantern", new Vector3(-2.4f, 0f, -0.4f), 0f, 1f, null, false);
            Props.Real(k.root, "jerrycan", new Vector3(3.6f, 0f, -0.6f), 30f, 1f, null, false);
            Props.Crate(k, new Vector3(0.2f, 0f, 3.6f), 5f, 0.7f);
            Props.Crate(k, new Vector3(1.0f, 0f, 3.8f), -12f, 0.6f);
            // stacked logs nobody came back for
            for (int r = 0; r < 2; r++) for (int i = 0; i < 4 - r; i++)
                    k.mb.Cylinder(WM.Log, new Vector3(-4.6f, 0.2f + r * 0.36f, -2f + i * 0.42f + r * 0.21f), 3f, 0.2f, 0.2f, 8, true, Quaternion.Euler(0f, 0f, 90f));
            k.Collider(new Vector3(-4.6f, 0.4f, -1.4f), new Vector3(3f, 0.8f, 1.8f), Quaternion.identity, Surface.Wood);
            k.Box(WM.Metal, new Vector3(0.2f, 0.75f, 3.6f), new Vector3(0.3f, 0.1f, 0.2f), false);
            k.Finish();
            Money(parent, k.World(new Vector3(0.2f, 0.82f, 3.6f)), 35, "a lata de dinheiro do acampamento");
            Food(parent, k.World(new Vector3(1.0f, 0.65f, 3.8f)), Food_Beans, 2, "Pegar as latas de feijão");
            Props.AmmoBox(parent, k.World(new Vector3(-2.7f, 0.05f, 2.1f)), ItemKind.Shells, 6);
            Props.Document(parent, k.World(new Vector3(-0.2f, 0.72f, 3.5f)), site.yaw - 10f, "ml_bilhete_lenhadores");
        }

        /// <summary>A forest ranger's one-room cabin above the Crow Pass, in the wolves' woods.</summary>
        static void RangerCabin(Transform parent)
        {
            var site = Place("cabana_guarda", "Cabana do guarda-florestal", new Vector2(420f, 290f), 160f, 12f,
                "A cabana do antigo guarda-florestal. A porta range, o fogão está frio há anos.");
            var s = new BuildingSpec
            {
                name = "CabanaGuarda", pos = new Vector2(site.pos.x, site.pos.z), yRot = site.yaw, w = 5.2f, d = 4.4f, h = 2.6f,
                outer = WM.Log, inner = WM.Plank, floor = WM.FloorDark, roof = WM.RustMetal, roofType = RoofType.Gable,
                trim = WM.TrimDark, ceiling = WM.Plank, foundation = WM.Stone, roofPitch = 0.45f,
                lights = false, porch = true, porchDepth = 1.6f,
            };
            s.front.Add(Opening.Door(-1.2f)); s.front.Add(Opening.Window(1.2f, 0.9f));
            s.left.Add(Opening.Window(0f, 0.9f));
            var k = BuildingBuilder.Build(s, parent, null);
            Props.Bed(k, new Vector3(-1.6f, 0f, 1.3f), 90f, true);
            Props.Table(k, new Vector3(1.3f, 0f, 1.1f), 0f, 1f, 0.7f);
            Props.Chair(k, new Vector3(1.3f, 0f, 0.4f), 180f);
            Props.Stove(k, new Vector3(1.9f, 0f, -1.4f), -90f);
            Props.Shelf(k, new Vector3(-2.2f, 0f, -1.2f), 90f, false, 1.2f, 41);
            Props.Real(k.root, "oillamp", new Vector3(1.1f, 0.78f, 1.2f), 0f, 0.5f, null, false);
            Props.Real(k.root, "radio", new Vector3(1.6f, 0.78f, 1.3f), 200f, 1f, null, false);
            k.Finish();
            // the woodpile outside
            var wp = Props.Standalone("LenhaGuarda", parent, new Vector2(site.pos.x, site.pos.z) + Rot(new Vector2(3.6f, 0f), site.yaw), site.yaw);
            for (int r = 0; r < 3; r++) for (int i = 0; i < 5 - r; i++)
                    wp.mb.Cylinder(WM.Log, new Vector3(-0.8f + i * 0.34f + r * 0.17f, 0.15f + r * 0.28f, 0), 1.1f, 0.15f, 0.15f, 8, true, Quaternion.Euler(90, 0, 0));
            wp.Collider(new Vector3(0, 0.45f, 0.55f), new Vector3(2f, 0.9f, 1.1f), Quaternion.identity, Surface.Wood);
            wp.Finish();
            Props.Medkit(parent, k.World(new Vector3(-2.15f, 1.05f, -1.2f)));
            Props.Ammo(parent, k.World(new Vector3(1.55f, 0.8f, 0.95f)), 12);
            Props.Document(parent, k.World(new Vector3(1.05f, 0.8f, 1.0f)), site.yaw + 15f, "ml_diario_guarda");
        }

        /// <summary>Someone's cache in the valley's east woods: a tarp over crates, near an old logging track.</summary>
        static void Cache(Transform parent)
        {
            var site = Place("esconderijo_vale", "Esconderijo no mato leste do vale", new Vector2(1050f, -640f), 250f, 10f,
                "Caixas debaixo de uma lona, bem escondidas do caminho. Isso não é coisa de caçador.");
            var k = new Kit("Esconderijo", parent, site.pos, site.yaw);
            k.surface = Surface.Wood;
            // tarp on four poles
            foreach (var x in new[] { -1.6f, 1.6f })
                foreach (var z in new[] { -1.2f, 1.2f })
                    k.Box(WM.Wood, new Vector3(x, 0.8f - 0.3f, z), new Vector3(0.08f, 1.6f + 0.6f, 0.08f), false);
            k.Box(WM.Fabric, new Vector3(0f, 1.62f, 0f), new Vector3(3.6f, 0.03f, 2.8f), false, 0f, 4f, 0f);
            Props.Crate(k, new Vector3(-0.8f, 0f, 0.3f), 8f, 0.8f);
            Props.Crate(k, new Vector3(0.3f, 0f, 0.5f), -5f, 0.7f);
            Props.Crate(k, new Vector3(-0.6f, 0.8f, 0.4f), 20f, 0.55f);
            Props.Barrel(k, new Vector3(1.2f, 0f, -0.6f));
            Props.Real(k.root, "propane", new Vector3(1.3f, 0f, 0.7f), 0f, 1f, null, false);
            Props.Real(k.root, "tyre", new Vector3(-2.4f, 0f, -1.4f), 30f, 1f);
            Props.Real(k.root, "jerrycan", new Vector3(-1.5f, 0f, -0.9f), 70f, 1f, null, false);
            k.Box(WM.Metal, new Vector3(0.3f, 0.76f, 0.5f), new Vector3(0.36f, 0.12f, 0.24f), false, 10f);
            k.Finish();
            Money(parent, k.World(new Vector3(0.3f, 0.84f, 0.5f)), 80, "o dinheiro escondido na caixa");
            Props.Ammo(parent, k.World(new Vector3(-0.8f, 0.85f, 0.1f)), 20);
            Props.Document(parent, k.World(new Vector3(0.6f, 0.72f, 0.2f)), site.yaw + 40f, "ml_lista_entregas");
        }

        // ------------------------------------------------------------------ pieces

        static Vector2 Rot(Vector2 v, float yaw)
        {
            float r = -yaw * Mathf.Deg2Rad; float c = Mathf.Cos(r), s = Mathf.Sin(r);
            return new Vector2(v.x * c - v.y * s, v.x * s + v.y * c);
        }

        /// <summary>Finds dry, level ground near the wanted spot, keeps the trees off and watches for the player's first visit.</summary>
        static Site Place(string id, string name, Vector2 want, float yaw, float clear, string reason)
        {
            Vector2 at = want; bool ok = false;
            for (float r = 0f; r <= 60f && !ok; r += 6f)
                for (int i = 0; i < (r == 0f ? 1 : 12) && !ok; i++)
                {
                    float a = i * Mathf.PI / 6f;
                    Vector2 q = want + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * r;
                    if (!FaunaDirector.Walkable(q, false) || WorldMap.NearestRoad(q, out _) < 18f) continue;
                    if (WorldMap.InValley(new Vector3(q.x, 0f, q.y)) && WorldMap.ValleyNearest(q, out _) < 25f) continue;
                    float h0 = WorldMap.GroundHeight(q.x, q.y), worst = 0f;
                    foreach (var d in new[] { new Vector2(4f, 0f), new Vector2(-4f, 0f), new Vector2(0f, 4f), new Vector2(0f, -4f) })
                        worst = Mathf.Max(worst, Mathf.Abs(WorldMap.GroundHeight(q.x + d.x, q.y + d.y) - h0));
                    if (worst < 0.9f) { at = q; ok = true; }
                }
            if (!ok) Debug.LogWarning("[Descobertas] " + id + ": sem chão plano perto de " + want + " (usando o ponto pedido)");
            Vegetation.I?.NoVegetation.Add(new Rect(at.x - clear, at.y - clear, clear * 2f, clear * 2f));
            var site = new Site { id = id, name = name, reason = reason, pos = WorldMap.Ground(at), yaw = yaw };
            Sites.Add(site);
            var go = new GameObject("Descoberta_" + id);
            go.transform.SetParent(Vegetation.I != null ? Vegetation.I.transform.parent : null, true);
            go.transform.position = site.pos;
            go.AddComponent<DiscoverySite>().site = site;
            return site;
        }

        static void Tent(Kit k, Vector3 c, float yaw, Material m)
        {
            Quaternion q = Quaternion.Euler(0f, yaw, 0f);
            // two canvas sides leaning on a ridge, a stick at each end
            foreach (var side in new[] { -1f, 1f })
                k.Box(m, c + q * new Vector3(side * 0.55f, 0.62f, 0f), new Vector3(0.03f, 1.45f, 2.3f), false, yaw, 0f, side * -38f);
            foreach (var z in new[] { -1.15f, 1.15f }) k.Box(WM.Wood, c + q * new Vector3(0f, 0.6f, z), new Vector3(0.04f, 1.2f, 0.04f), false, yaw);
            k.Collider(c + Vector3.up * 0.5f, new Vector3(1.6f, 1f, 2.3f), q, Surface.Wood);
        }

        static readonly string Food_Jerky = "carne_seca", Food_Beans = "feijao_lata";

        /// <summary>Food left behind: into the bag on E if it fits (tracked by the save as a one-shot action).</summary>
        static void Food(Transform parent, Vector3 pos, string foodId, int n, string prompt)
        {
            var go = new GameObject("Comida_" + foodId);
            go.transform.SetParent(parent, true);
            go.transform.position = pos;
            var ai = go.AddComponent<ActionInteractable>();
            ai.prompt = prompt; ai.oneShot = true;
            ai.condition = () => { var f = TheLastCounty.Food.Get(foodId); return f != null && Needs.Count(foodId) + n <= f.max; };
            ai.failMessage = "A bolsa não tem espaço para isso agora.";
            ai.action = () =>
            {
                Needs.Add(foodId, n);
                var f = TheLastCounty.Food.Get(foodId);
                UIManager.I?.Notify("+" + n + " " + (f != null ? f.plural : foodId) + " na bolsa");
                AudioManager.UI(SoundBank.I?.UIClick, 0.5f);
                var g = go.GetComponentInChildren<Glint>(true); if (g != null) UnityEngine.Object.Destroy(g.gameObject);
                SaveSystem.RequestAutosave();
            };
            ai.EnsureTrigger(Vector3.one * 0.45f);
            Glint.Attach(go.transform, Vector3.up * 0.1f);
        }

        /// <summary>Money in a tin: paid once (tracked by the save as a one-shot action).</summary>
        static void Money(Transform parent, Vector3 pos, int amount, string what)
        {
            var go = new GameObject("Dinheiro");
            go.transform.SetParent(parent, true);
            go.transform.position = pos;
            var ai = go.AddComponent<ActionInteractable>();
            ai.prompt = "Pegar " + what + " (" + Economy.Fmt(amount) + ")"; ai.oneShot = true;
            ai.action = () =>
            {
                Economy.Earn(amount, what);
                GameEvents.Add("descobertas_dinheiro", amount);
                AudioManager.UI(SoundBank.I?.Paper, 0.6f);
                var g = go.GetComponentInChildren<Glint>(true); if (g != null) UnityEngine.Object.Destroy(g.gameObject);
                SaveSystem.RequestAutosave();
            };
            ai.EnsureTrigger(Vector3.one * 0.45f);
            Glint.Attach(go.transform, Vector3.up * 0.1f);
        }

        /// <summary>Compass words from one point to another ("a noroeste"), for directions given by people and notes.</summary>
        public static string Direction(Vector3 from, Vector3 to)
        {
            Vector3 d = to - from; d.y = 0f;
            float a = Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg; if (a < 0f) a += 360f;
            string[] n = { "ao norte", "a nordeste", "a leste", "a sudeste", "ao sul", "a sudoeste", "a oeste", "a noroeste" };
            return n[Mathf.RoundToInt(a / 45f) % 8];
        }

        /// <summary>"uns 400 metros a noroeste".</summary>
        public static string Bearing(Vector3 from, Vector3 to)
        {
            float d = Vector3.Distance(new Vector3(from.x, 0f, from.z), new Vector3(to.x, 0f, to.z));
            string dist = d < 1000f ? "uns " + (Mathf.RoundToInt(d / 50f) * 50) + " metros" : "uns " + (d / 1000f).ToString("0.0").Replace('.', ',') + " km";
            return dist + " " + Direction(from, to);
        }

        static void RegisterDocs()
        {
            StoryContent.RegisterExtra("ml_caderno_hadley", "Caderno de caça do velho Hadley",
                "Out. — Três corças na clareira às 6h10. Vento de leste, não me sentiram.\n\n" +
                "Os cervos saem da mata oeste do vale no começo e no fim do dia. Ficam no capim alto, perto das árvores. " +
                "Basta um galho quebrado e somem. Agachado e contra o vento, dá para chegar a uns trinta metros.\n\n" +
                "Lobos no grotão a sudoeste, depois da Casa Oeste. De dia fogem; à noite andam em três e não gostam de visita. " +
                "Não persigo lobo dentro do mato dele.\n\n" +
                "O Frank do Mercado Lane paga bem pelo couro, melhor ainda pela pele de lobo. O Mercadinho Cedro também compra, mas chora no preço.\n\n" +
                "Os rapazes da serraria largaram o acampamento ao norte do lago, do lado do Bosque dos Corvos. Deixaram até ferramenta.");
            StoryContent.RegisterExtra("ml_bilhete_lenhadores", "Bilhete preso na caixa",
                "Pessoal,\n\nA serraria de Ashford não vai comprar mais nada até a primavera. Quem quiser receber o que falta, que vá falar com o escritório na cidade. " +
                "Levem o que conseguirem carregar. O resto fica.\n\n" +
                "O Dale viu lobo de novo na mata alta acima do Passo do Corvo — três, talvez quatro. Ninguém vai sozinho buscar lenha para aqueles lados. " +
                "Lá em cima tem a cabana do guarda, mas está vazia desde que cortaram o posto.\n\n" +
                "E parem de atirar nos cervos das clareiras aqui do norte só para treinar. Se for caçar, aproveite a carne.\n\n— Mac, encarregado");
            StoryContent.RegisterExtra("ml_diario_guarda", "Diário do guarda-florestal",
                "12/03 — Alcateia de quatro na encosta acima do Passo. Mantêm distância de dia. Marquei o território: não passam do riacho seco.\n\n" +
                "02/04 — Carro abandonado na estrada do vale, perto da mata leste. Sem placa. Rastros de gente indo e vindo para dentro do mato, sempre à noite.\n\n" +
                "19/04 — Encontrei caixas debaixo de uma lona no mato leste do vale, perto da trilha velha dos madeireiros. Avisei o condado. Ninguém veio.\n\n" +
                "30/04 — Cortaram o posto. Deixo a cabana como está. Se alguém precisar: kit de primeiros socorros na prateleira, munição na mesa.\n\n" +
                "Os lobos não são o problema deste lugar.");
            StoryContent.RegisterExtra("ml_lista_entregas", "Lista de entregas, sem nome",
                "TER — 2 caixas, parada dos caminhões, 23h. Motorista do caminhão branco.\n" +
                "QUI — 3 caixas. Não pela estrada: pela trilha velha.\n" +
                "SÁB — Pagamento aqui, na caixa de metal.\n\n" +
                "(no verso, a lápis) O guarda viu. Esperar o posto fechar antes de voltar.\n\n" +
                "Não há nomes, só iniciais riscadas. Quem usava este lugar sabia que a parada de caminhões do vale fica movimentada a noite inteira — e que ninguém repara em mais um caminhão.");
        }
    }

    /// <summary>Notices the player's first visit to a discovery (a flag in the save: told once per story).</summary>
    public class DiscoverySite : MonoBehaviour
    {
        public Discoveries.Site site;
        float t;

        void Update()
        {
            t -= Time.deltaTime;
            if (t > 0f || site == null) return;
            t = 0.5f;
            if (Discoveries.Found(site.id) || SaveSystem.Restoring) return;
            var p = PlayerController.I; var gm = GameManager.I;
            if (p == null || gm == null || gm.State != GameState.Playing || MissionManager.I == null || !MissionManager.I.Started) return;
            if ((p.transform.position - site.pos).sqrMagnitude > 16f * 16f) return;
            GameEvents.SetFlag("descoberta_" + site.id);
            GameEvents.Add("descobertas");
            UIManager.I?.Notify("Descoberta: " + site.name);
            UIManager.I?.Thought(site.reason, 5f);
            SaveSystem.RequestAutosave();
        }
    }
}
