using System.Collections.Generic;
using UnityEngine;

namespace TheLastCounty
{
    /// <summary>How hunger works in this story. Light is the default for new games and for saves made before it existed.</summary>
    public enum HungerMode { Off = 0, Light = 1, Normal = 2 }

    /// <summary>Something to eat, bought at a counter and carried in the bag.</summary>
    public class FoodDef
    {
        public string id, name, plural, desc; public int price, satiety, max;
        /// <summary>Mundo Livre: false for what the hunt yields and is only sold (hides, pelts). It rides in the bag, never eaten.</summary>
        public bool edible = true;
        /// <summary>Mundo Livre: what a buying counter pays for one (0: nobody buys it).</summary>
        public int sell;
    }

    public static class Food
    {
        public static readonly FoodDef Sandwich = new FoodDef { id = "sanduiche", name = "Sanduíche de presunto", plural = "sanduíches de presunto", desc = "Pão de forma, presunto e queijo, embrulhado em papel-manteiga.", price = 8, satiety = 35, max = 4 };
        public static readonly FoodDef Pie = new FoodDef { id = "torta_nozes", name = "Fatia de torta de nozes", plural = "fatias de torta de nozes", desc = "A torta da Lanchonete Encruzilhada. Doce demais, e ninguém reclama.", price = 5, satiety = 20, max = 4 };
        // Fase 3, Condado Vivo: what the other counters sell (ids are saved: never rename one)
        public static readonly FoodDef Coffee = new FoodDef { id = "cafe", name = "Café para viagem", plural = "cafés para viagem", desc = "Copo de papel, tampa de plástico, café de coador.", price = 2, satiety = 6, max = 4 };
        public static readonly FoodDef PeachPie = new FoodDef { id = "torta_pessego", name = "Fatia de torta de pêssego", plural = "fatias de torta de pêssego", desc = "A torta do Sal, no Copper Kettle.", price = 5, satiety = 22, max = 4 };
        public static readonly FoodDef Meatloaf = new FoodDef { id = "bolo_carne", name = "Marmita de bolo de carne", plural = "marmitas de bolo de carne", desc = "O especial do Copper Kettle, com purê. Pesa na mão.", price = 12, satiety = 55, max = 3 };
        public static readonly FoodDef Burger = new FoodDef { id = "hamburguer", name = "Hambúrguer embrulhado", plural = "hambúrgueres embrulhados", desc = "Da chapa da Lanchonete Rota 9, com cebola e mostarda.", price = 9, satiety = 45, max = 3 };
        public static readonly FoodDef Apple = new FoodDef { id = "maca", name = "Maçã", plural = "maçãs", desc = "Vermelha, um pouco farinhenta.", price = 1, satiety = 8, max = 6 };
        public static readonly FoodDef Bread = new FoodDef { id = "pao", name = "Pão caseiro", plural = "pães caseiros", desc = "Meio filão embrulhado em papel.", price = 3, satiety = 16, max = 4 };
        public static readonly FoodDef Beans = new FoodDef { id = "feijao_lata", name = "Lata de feijão com salsicha", plural = "latas de feijão com salsicha", desc = "Abre com o canivete. Frio mesmo.", price = 4, satiety = 30, max = 4 };
        public static readonly FoodDef Jerky = new FoodDef { id = "carne_seca", name = "Carne-seca", plural = "pacotes de carne-seca", desc = "Salgada, dura, dura muito.", price = 4, satiety = 18, max = 4 };
        public static readonly FoodDef Chips = new FoodDef { id = "salgadinho", name = "Pacote de salgadinho", plural = "pacotes de salgadinho", desc = "Mais ar do que batata.", price = 2, satiety = 10, max = 4 };
        public static readonly FoodDef Bar = new FoodDef { id = "barra_cereal", name = "Barra de cereal", plural = "barras de cereal", desc = "Aveia, mel e um gosto de papelão.", price = 2, satiety = 12, max = 6 };
        public static readonly FoodDef Wrapped = new FoodDef { id = "sanduiche_embalado", name = "Sanduíche embalado", plural = "sanduíches embalados", desc = "Do refrigerador do Posto Cedro. Validade: amanhã.", price = 6, satiety = 28, max = 4 };
        // Mundo Livre: what a hunted animal gives (never sold at a counter: price 0; the butcher and the grocer buy them)
        public static readonly FoodDef Venison = new FoodDef { id = "carne_cervo", name = "Carne de cervo", plural = "porções de carne de cervo", desc = "Corte limpo, embrulhado em papel pardo. Assada rápido num fogo de beira de estrada, sustenta o dia.", satiety = 30, max = 6, sell = 18 };
        public static readonly FoodDef WolfMeat = new FoodDef { id = "carne_lobo", name = "Carne de lobo", plural = "porções de carne de lobo", desc = "Escura e dura. Ninguém por aqui gosta, mas enche a barriga.", satiety = 16, max = 4, sell = 7 };
        public static readonly FoodDef DeerHide = new FoodDef { id = "couro_cervo", name = "Couro de cervo", plural = "couros de cervo", desc = "Enrolado e amarrado com barbante. O Mercado Lane e o Mercadinho Cedro compram.", edible = false, max = 4, sell = 30 };
        public static readonly FoodDef WolfPelt = new FoodDef { id = "pele_lobo", name = "Pele de lobo", plural = "peles de lobo", desc = "Pelo cinzento e grosso. Vale mais que o couro de cervo.", edible = false, max = 4, sell = 42 };
        // Etapa 2: fishing. The catch is eaten (cleaned and roasted, like the venison) or sold; rod and bait only ride in the bag.
        public static readonly FoodDef Bluegill = new FoodDef { id = "peixe_sol", name = "Peixe-sol", plural = "peixes-sol", desc = "Pequeno e colorido. Dois ou três fazem uma frigideira.", satiety = 12, max = 8, sell = 4 };
        public static readonly FoodDef Perch = new FoodDef { id = "perca", name = "Perca-amarela", plural = "percas-amarelas", desc = "Carne branca e firme. A preferida das sextas-feiras.", satiety = 18, max = 8, sell = 6 };
        public static readonly FoodDef Bass = new FoodDef { id = "robalo", name = "Achigã", plural = "achigãs", desc = "O black bass, orgulho de todo pescador do condado.", satiety = 32, max = 5, sell = 14 };
        public static readonly FoodDef Trout = new FoodDef { id = "truta", name = "Truta arco-íris", plural = "trutas arco-íris", desc = "Da água fria. Só precisa de fogo, sal e paciência.", satiety = 30, max = 6, sell = 13 };
        public static readonly FoodDef Catfish = new FoodDef { id = "bagre", name = "Bagre-do-canal", plural = "bagres-do-canal", desc = "Feio, pesado e delicioso empanado em fubá.", satiety = 45, max = 4, sell = 17 };
        public static readonly FoodDef Pike = new FoodDef { id = "lucio", name = "Lúcio", plural = "lúcios", desc = "Comprido, cheio de dentes. O peixe que quebra linhas.", satiety = 48, max = 3, sell = 26 };
        public static readonly FoodDef Rod = new FoodDef { id = "vara_pesca", name = "Vara de pesca", plural = "varas de pesca", desc = "Molinete, linha e anzol. Há pesqueiros no lago, na lagoa, no rio Ash e nos riachos.", price = 38, edible = false, max = 1 };
        public static readonly FoodDef Worm = new FoodDef { id = "minhoca", name = "Minhoca", plural = "minhocas", desc = "Isca para quase tudo. Também dá para achar na beira d'água.", price = 1, edible = false, max = 30 };
        public static readonly FoodDef CornBait = new FoodDef { id = "milho_isca", name = "Milho para isca", plural = "grãos de milho", desc = "Peixe-sol e bagre gostam.", price = 1, edible = false, max = 30 };
        public static readonly FoodDef Lure = new FoodDef { id = "isca_artificial", name = "Isca artificial", plural = "iscas artificiais", desc = "Colher de metal com três garras. Para achigã, truta e lúcio; recolha devagar.", price = 7, edible = false, max = 5 };
        public static readonly FoodDef Egg = new FoodDef { id = "ovo", name = "Ovo caipira", plural = "ovos caipiras", desc = "Ainda morno. Os mercados e a lanchonete compram.", satiety = 6, max = 12, sell = 2 };
        public static readonly FoodDef[] All = { Sandwich, Pie, Coffee, PeachPie, Meatloaf, Burger, Apple, Bread, Beans, Jerky, Chips, Bar, Wrapped, Venison, WolfMeat, DeerHide, WolfPelt, Bluegill, Perch, Bass, Trout, Catfish, Pike, Rod, Worm, CornBait, Lure, Egg };
        public static readonly string[] FishIds = { Bluegill.id, Perch.id, Bass.id, Trout.id, Catfish.id, Pike.id };
        public static FoodDef Get(string id) { foreach (var f in All) if (f.id == id) return f; return null; }
    }

    /// <summary>
    /// Satiety (0-100) and the food in the bag. It drops with game hours (Normal 8/h, Light 4/h, Off: never); a big
    /// clock jump (sleeping) counts at a quarter of the rate and never takes it below 25. Hunger never hurts: below
    /// 40 stamina recovers at 80%, below 15 at 60%. G (or the journal) opens a picker of what is in the bag. Saved per story (save version 4).
    /// </summary>
    public class Needs : MonoBehaviour
    {
        public static Needs I;
        public const float NormalRate = 8f, LightRate = 4f, SleepFactor = 0.25f, SleepFloor = 25f, Hungry = 40f, Starving = 15f;

        public static HungerMode Mode = HungerMode.Light;
        public static float Satiety = 100f;
        static readonly Dictionary<string, int> bag = new Dictionary<string, int>();
        /// <summary>Tests: the last message shown about hunger.</summary>
        public static string LastNotice;

        double lastAbs = -1;

        public static void Ensure(Transform parent)
        {
            if (I != null) return;
            var go = new GameObject("Needs");
            go.transform.SetParent(parent, false);
            I = go.AddComponent<Needs>();
        }

        void Awake() { I = this; }

        /// <summary>A new story (and every boot, before a save is applied).</summary>
        public static void ResetNewGame() { Mode = HungerMode.Light; Satiety = 100f; bag.Clear(); LastNotice = null; if (I != null) I.lastAbs = -1; }

        public static float RatePerHour => Mode == HungerMode.Normal ? NormalRate : Mode == HungerMode.Light ? LightRate : 0f;

        public static float StaminaRegenFactor => Mode == HungerMode.Off ? 1f : Satiety < Starving ? 0.6f : Satiety < Hungry ? 0.8f : 1f;

        public static string ModeName(HungerMode m) => m == HungerMode.Normal ? "Normal" : m == HungerMode.Light ? "Leve" : "Desligada";
        public static string ModeLabel => "Fome: " + ModeName(Mode) + (Mode == HungerMode.Off ? "" : " (−" + RatePerHour.ToString("0") + "/h de jogo)") + "  (clique para trocar)";

        public static void CycleMode()
        {
            Mode = Mode == HungerMode.Light ? HungerMode.Normal : Mode == HungerMode.Normal ? HungerMode.Off : HungerMode.Light;
            if (Mode == HungerMode.Off) Satiety = 100f;
            Notice("Fome: modo " + ModeName(Mode) + (Mode == HungerMode.Off ? " (desligada)" : ""), false);
        }

        /// <summary>HUD: 0 fed, 1 hungry, 2 starving (the thresholds of the stamina effect).</summary>
        public static int State => Mode == HungerMode.Off ? 0 : Satiety < Starving ? 2 : Satiety < Hungry ? 1 : 0;
        public static string StateName => State == 2 ? "Faminto" : State == 1 ? "Com fome" : "Alimentado";

        public static string StatusText()
        {
            if (Mode == HungerMode.Off) return "Fome desligada";
            string s = Satiety < Starving ? "muita fome" : Satiety < Hungry ? "com fome" : Satiety < 70f ? "bem" : "sem fome";
            return "Saciedade " + Mathf.RoundToInt(Satiety) + "/100 (" + s + ")";
        }

        // ------------------------------------------------------------------ bag

        public static int Count(string id) => bag.TryGetValue(id, out int n) ? n : 0;
        public static int TotalFood { get { int n = 0; foreach (var kv in bag) n += kv.Value; return n; } }
        /// <summary>What in the bag can be eaten (hides and pelts ride along but are not food).</summary>
        public static int TotalEdible { get { int n = 0; foreach (var kv in bag) { var f = Food.Get(kv.Key); if (f != null && f.edible) n += kv.Value; } return n; } }

        /// <summary>Takes n of an item out of the bag (selling). False if there are not that many.</summary>
        public static bool Remove(string id, int n = 1)
        {
            int have = Count(id);
            if (n <= 0 || have < n) return false;
            if (have == n) bag.Remove(id); else bag[id] = have - n;
            return true;
        }

        public static bool Add(string id, int n = 1)
        {
            var f = Food.Get(id);
            if (f == null || n <= 0) return false;
            int have = Count(id);
            if (have + n > f.max) return false;
            bag[id] = have + n;
            return true;
        }

        public static string BagText()
        {
            var parts = new List<string>();
            foreach (var f in Food.All) { int n = Count(f.id); if (n > 0) parts.Add(n + " " + (n == 1 ? f.name.ToLowerInvariant() : f.plural)); }
            return parts.Count == 0 ? "nada para comer" : string.Join(", ", parts);
        }

        /// <summary>Eats one item (the one that fits the hunger best when id is null). False if nothing was eaten.</summary>
        public static bool Eat(string id = null)
        {
            if (TotalEdible == 0) { Notice("Não tenho nada para comer. Lanchonetes, mercados e o Posto Cedro vendem comida.", true); return false; }
            if (Mode != HungerMode.Off && Satiety >= 95f || Mode == HungerMode.Off && id == null) { Notice("Não estou com fome agora.", true); return false; }
            FoodDef pick = id != null ? Food.Get(id) : null;
            if (id == null)
            {
                // the smallest item that fills the gap; if none does, the biggest there is
                float need = 100f - Satiety;
                FoodDef fits = null, biggest = null;
                foreach (var f in Food.All)
                {
                    if (Count(f.id) == 0 || !f.edible) continue;
                    if (f.satiety >= need && (fits == null || f.satiety < fits.satiety)) fits = f;
                    if (biggest == null || f.satiety > biggest.satiety) biggest = f;
                }
                pick = fits ?? biggest;
            }
            if (pick == null || !pick.edible || Count(pick.id) == 0) return false;
            bag[pick.id] = Count(pick.id) - 1;
            if (bag[pick.id] <= 0) bag.Remove(pick.id);
            float before = Satiety;
            Satiety = Mathf.Min(100f, Satiety + pick.satiety);
            Notice("Comeu: " + pick.name.ToLowerInvariant() + " (+" + Mathf.RoundToInt(Satiety - before) + ")  ·  " + StatusText(), false);
            AudioManager.UI(SoundBank.I?.UIClick, 0.4f);
            SaveSystem.RequestAutosave();
            return true;
        }

        // ------------------------------------------------------------------ picker (G, or the journal)

        /// <summary>Tests: the picker was opened (and is the window on screen).</summary>
        public static bool PickerShown { get; private set; }

        /// <summary>A small window with what is in the bag: quantity and satiety of each, one click eats one.</summary>
        public static bool OpenPicker()
        {
            if (TotalEdible == 0) { Notice("Não tenho nada para comer. Lanchonetes, mercados e o Posto Cedro vendem comida.", true); return false; }
            if (UIManager.I == null) return false;
            PickerShown = true;
            UIManager.I.ShowShop("Comer", PickerBody, PickerEntries);
            return true;
        }

        public static void PickerClosed() { PickerShown = false; }

        static string PickerBody()
        {
            string s = "<b>" + StatusText() + "</b>\n";
            if (Mode == HungerMode.Off) s += "<color=#9a9284>A fome está desligada (Pausa > Opções): comer não muda nada.</color>\n";
            else if (Satiety >= 95f) s += "<color=#9a9284>Estou satisfeito. Guardo para depois.</color>\n";
            s += TotalEdible == 0 ? "\nA bolsa está vazia." : "\n<size=19><color=#9a9284>Escolha o que comer. Cada clique come um.</color></size>";
            return s;
        }

        public static List<ShopEntry> PickerEntries()
        {
            var l = new List<ShopEntry>();
            bool full = Mode != HungerMode.Off && Satiety >= 95f;
            foreach (var f in Food.All)
            {
                int n = Count(f.id);
                if (n <= 0 || !f.edible) continue;
                var food = f;
                int gain = Mode == HungerMode.Off ? 0 : Mathf.RoundToInt(Mathf.Min(f.satiety, 100f - Satiety));
                l.Add(new ShopEntry
                {
                    label = f.name + "  ×" + n + "   ·   +" + f.satiety + " de saciedade" + (full ? "  (sem fome)" : gain < f.satiety && Mode != HungerMode.Off ? "  (aproveita " + gain + ")" : ""),
                    enabled = !full && Mode != HungerMode.Off,
                    buy = () => Eat(food.id),
                });
            }
            return l;
        }

        static void Notice(string msg, bool thought)
        {
            LastNotice = msg;
            if (thought) UIManager.I?.Thought(msg, 3f); else UIManager.I?.Notify(msg);
        }

        // ------------------------------------------------------------------ clock

        void Update()
        {
            var dn = DayNight.I; var p = PlayerController.I; var gm = GameManager.I; var mm = MissionManager.I;
            if (dn == null || p == null || gm == null || mm == null || !mm.Started || SaveSystem.Restoring) { lastAbs = -1; return; }
            double abs = dn.day * 24.0 + dn.hour;
            if (lastAbs < 0 || abs < lastAbs) { lastAbs = abs; }
            else
            {
                float h = (float)(abs - lastAbs);
                lastAbs = abs;
                if (Mode != HungerMode.Off && h > 0f && !p.IsDead) Drain(h);
            }
            if (PickerShown && !gm.OverlayOpen) PickerShown = false;
            // G opens the picker (it used to eat the best fit straight away; Eat(null) stays for tests and scripts)
            if (gm.State == GameState.Playing && !gm.OverlayOpen && !GameInput.BlockGameplay && !p.IsDead && GameInput.EatPressed) OpenPicker();
        }

        /// <summary>Spends h game hours. More than an hour at once is a clock jump (sleep): quarter rate, floor 25.</summary>
        public static void Drain(float h)
        {
            float before = Satiety;
            if (h > 1f)
            {
                if (Satiety > SleepFloor) Satiety = Mathf.Max(SleepFloor, Satiety - RatePerHour * SleepFactor * h);
            }
            else Satiety = Mathf.Max(0f, Satiety - RatePerHour * h);
            if (before >= Hungry && Satiety < Hungry) Notice("Estou com fome. Preciso comer alguma coisa (G abre a comida da bolsa).", true);
            else if (before >= Starving && Satiety < Starving) Notice("A fome está pesando: canso mais rápido. Preciso comer logo.", true);
        }

        /// <summary>After a save is applied (or a test moves the clock): the next frame starts counting from now.</summary>
        public static void SyncClock() { if (I != null) I.lastAbs = -1; }

        // ------------------------------------------------------------------ save

        public static void Export(SaveData d)
        {
            d.needsMode = (int)Mode; d.satiety = Satiety;
            d.foodIds.Clear(); d.foodCounts.Clear();
            foreach (var kv in bag) if (kv.Value > 0) { d.foodIds.Add(kv.Key); d.foodCounts.Add(kv.Value); }
        }

        /// <summary>Saves from before version 4 have none of these fields: Light, full, empty bag (the field defaults).</summary>
        public static void Import(SaveData d)
        {
            Mode = d.needsMode == 0 ? HungerMode.Off : d.needsMode == 2 ? HungerMode.Normal : HungerMode.Light;
            Satiety = Mathf.Clamp(d.satiety, 0f, 100f);
            if (Mode == HungerMode.Off) Satiety = 100f;
            bag.Clear();
            for (int i = 0; i < d.foodIds.Count && i < d.foodCounts.Count; i++)
            {
                var f = Food.Get(d.foodIds[i]);
                if (f != null && d.foodCounts[i] > 0) bag[f.id] = Mathf.Min(f.max, d.foodCounts[i]);
            }
            SyncClock();
        }
    }
}
