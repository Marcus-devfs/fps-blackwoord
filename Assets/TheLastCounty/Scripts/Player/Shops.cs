using System.Collections.Generic;
using UnityEngine;

namespace TheLastCounty
{
    /// <summary>
    /// Counters of the places in <see cref="Places"/> (Fase 3, Condado Vivo): the diners, the markets, the Posto Cedro's
    /// kiosk and the truck stop's vending machine. A counter sells its own menu while the place is open and someone is
    /// serving (a resident at work, or the story character who keeps it); the vending machine needs nobody. The gun
    /// counters, pumps and mechanics stay in <see cref="Economy"/>, unchanged (repair and towing are always available).
    /// </summary>
    public static class Shops
    {
        public enum Answer { Open, Closed, NoStaff, Missing, Refused }

        public const string DinerId = PlacesContent.Encruzilhada;

        public static StorySpot DinerCounter { get; private set; }
        static readonly Dictionary<string, StorySpot> counters = new Dictionary<string, StorySpot>();
        public static IReadOnlyDictionary<string, StorySpot> Counters => counters;

        public static void Setup(Transform parent)
        {
            counters.Clear(); DinerCounter = null;
            foreach (var pl in Places.All)
            {
                if (!pl.HasCounter || pl.menu == null) continue;
                if (!pl.resolved) { Debug.LogWarning("[Lojas] " + pl.id + " não resolvido: sem balcão"); continue; }
                string id = pl.id;
                string prompt = pl.kind == PlaceKind.Vending ? "Máquina de lanches" : "Balcão (" + pl.displayName + ")";
                var spot = StorySpot.Create(parent, pl.counter, prompt, pl.id == DinerId ? 1.6f : 0.9f, null, () => TryOpen(id));
                counters[id] = spot;
                if (id == DinerId) DinerCounter = spot;
            }
            Debug.Log("[Lojas] " + counters.Count + " balcões com comida");
        }

        /// <summary>The player asks at the counter. Shows the menu or says why not; returns what happened (tests).</summary>
        public static Answer TryOpen(string placeId)
        {
            var pl = Places.Get(placeId);
            if (pl == null) return Answer.Missing;
            float hour = DayNight.I != null ? DayNight.I.hour : 12f;
            if (!pl.IsOpenAt(hour))
            {
                UIManager.I?.Notify(pl.displayName + ": fechado agora. Aberto das " + pl.HoursText + ".");
                return Answer.Closed;
            }
            if (!pl.selfService && (LifeDirector.I == null || !LifeDirector.I.StaffPresent(pl)))
            {
                string who = LifeDirector.I != null ? LifeDirector.I.StaffNames(pl) : "";
                UIManager.I?.Notify("Não tem ninguém no balcão agora." + (who.Length > 0 ? " Quem atende aqui: " + who + "." : ""));
                return Answer.NoStaff;
            }
            // Living County 2.0: a counter that will not serve someone wanted, or who robbed it
            string refusal = LawDirector.Refusal(pl);
            if (refusal != null) { UIManager.I?.Notify(refusal); return Answer.Refused; }
            string clerk = pl.kind == PlaceKind.Vending || pl.selfService ? null : LifeDirector.I?.WhoServes(pl);
            if (clerk != null) VoiceDirector.DialogueLine(clerk.Split(',')[0], Welcome(pl));
            UIManager.I?.ShowShop(pl.displayName + (pl.kind == PlaceKind.Vending ? "" : " — balcão"), () => Body(pl), () => CounterEntries(pl));
            return Answer.Open;
        }

        static string Welcome(PlaceDef pl) => LawDirector.Grateful(pl) ? "Investigador! Aqui você é sempre bem-vindo, depois do que fez por nós." : pl.greeting;

        static string Body(PlaceDef pl)
        {
            string who = pl.selfService ? null : LifeDirector.I?.WhoServes(pl);
            string line = pl.kind == PlaceKind.Vending
                ? "<i>Uma máquina vermelha com o vidro arranhado. Aceita moedas e notas pequenas, quando está de bom humor.</i>\n\n"
                : who != null ? "<i>" + who + ":</i> \"" + Welcome(pl) + "\"\n\n" : "";
            string news = pl.kind == PlaceKind.Vending ? null : CountyLog.ShopNote(pl.id); if (news != null) line += "<i>\"" + news + "\"</i>\n\n";
            return "<b>Saldo:</b> " + Economy.Fmt(Economy.Money) + "\n" +
                   "<b>" + Needs.StatusText() + "</b>   ·   Na bolsa: " + Needs.BagText() + "\n\n" + line +
                   "<size=19><color=#9a9284>" + (pl.AlwaysOpen ? "Aberto 24 horas." : "Aberto das " + pl.HoursText + ".") + " A comida vai para a bolsa; G para comer." + (pl.buys != null ? (pl.buys.Length > Food.FishIds.Length + 1 ? " Compra carne de caça, couros, peles, peixe e ovos." : " Compra peixe fresco e ovos.") : "") + "</color></size>";
        }

        /// <summary>What the counter window lists: the menu, and (Living County 2.0) holding up the cashier.</summary>
        static List<ShopEntry> CounterEntries(PlaceDef pl)
        {
            var l = Entries(pl);
            var rob = LawDirector.RobEntry(pl);
            if (rob != null) l.Add(rob);
            return l;
        }

        public static List<ShopEntry> Entries(PlaceDef pl)
        {
            var l = new List<ShopEntry>();
            var menu = new List<FoodDef>();
            if (pl.menu != null) foreach (var id in pl.menu) { var f = Food.Get(id); if (f != null) menu.Add(f); }
            else foreach (var f in Food.All) if (f.edible && f.price > 0) menu.Add(f);
            foreach (var f in menu)
            {
                var food = f;
                bool room = Needs.Count(food.id) < food.max;
                l.Add(new ShopEntry
                {
                    label = food.name + (food.edible ? " (+" + food.satiety + ")" : Needs.Count(food.id) > 0 && food.max > 1 ? "  (tem " + Needs.Count(food.id) + ")" : "") + "  —  " + Economy.Fmt(food.price) + (room ? "" : "  (bolsa cheia)"),
                    enabled = room && Economy.Money >= food.price,
                    buy = () => Buy(food),
                });
            }
            // Mundo Livre: the counter buys what the hunt gives
            if (pl.buys != null)
                foreach (var id in pl.buys)
                {
                    var f = Food.Get(id); if (f == null || f.sell <= 0) continue;
                    var good = f; int n = Needs.Count(f.id);
                    if (n <= 0) continue;
                    l.Add(new ShopEntry { label = "Vender " + good.name.ToLowerInvariant() + "  ×" + n + "  —  " + Economy.Fmt(good.sell) + " cada", enabled = true, buy = () => Sell(good, 1) });
                    if (n > 1) l.Add(new ShopEntry { label = "Vender tudo (" + n + " " + good.plural + ")  —  " + Economy.Fmt(good.sell * n), enabled = true, buy = () => Sell(good, Needs.Count(good.id)) });
                }
            return l;
        }

        /// <summary>Mundo Livre: sells n of a hunted good at a counter that buys it. False if the bag has fewer.</summary>
        public static bool Sell(FoodDef f, int n)
        {
            if (f == null || f.sell <= 0 || !Needs.Remove(f.id, n)) return false;
            Economy.Earn(f.sell * n, "venda: " + (n == 1 ? f.name.ToLowerInvariant() : n + " " + f.plural));
            GameEvents.Add(System.Array.IndexOf(Food.FishIds, f.id) >= 0 ? "pesca_vendas" : "caca_vendas", n);
            AudioManager.UI(SoundBank.I?.UIClick, 0.6f);
            SaveSystem.RequestAutosave();
            return true;
        }

        /// <summary>Charges and puts one item in the bag. False if there is no room or not enough money.</summary>
        public static bool Buy(FoodDef f)
        {
            if (f == null || Needs.Count(f.id) >= f.max) return false;
            if (!Economy.Spend(f.price, f.name.ToLowerInvariant())) return false;
            Needs.Add(f.id);
            AudioManager.UI(SoundBank.I?.UIClick, 0.6f);
            SaveSystem.RequestAutosave();
            return true;
        }
    }
}
