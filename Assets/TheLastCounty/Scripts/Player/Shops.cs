using System.Collections.Generic;
using UnityEngine;

namespace TheLastCounty
{
    /// <summary>
    /// Counters of the places in <see cref="Places"/> (Fase 3). For now one: the Lanchonete Encruzilhada, which sells
    /// food only while it is open and the cook is behind the counter. The gun counters, pumps and mechanics stay in
    /// <see cref="Economy"/>, unchanged (repair and towing are always available).
    /// </summary>
    public static class Shops
    {
        public enum Answer { Open, Closed, NoStaff, Missing }

        public const string DinerId = "lanchonete_encruzilhada";

        public static StorySpot DinerCounter { get; private set; }

        public static void Setup(Transform parent)
        {
            var diner = Places.Get(DinerId);
            if (diner == null || !diner.resolved) { Debug.LogWarning("[Lojas] lanchonete não resolvida: sem balcão"); return; }
            DinerCounter = StorySpot.Create(parent, diner.counter, "Balcão (" + diner.displayName + ")", 1.6f, null, () => TryOpen(DinerId));
        }

        /// <summary>The player asks at the counter. Shows the menu or says why not; returns what happened (tests).</summary>
        public static Answer TryOpen(string placeId)
        {
            var pl = Places.Get(placeId);
            if (pl == null) return Answer.Missing;
            float hour = DayNight.I != null ? DayNight.I.hour : 12f;
            if (!pl.IsOpenAt(hour))
            {
                UIManager.I?.Notify(pl.displayName + ": fechada agora. Aberta das " + pl.HoursText + ".");
                return Answer.Closed;
            }
            if (LifeDirector.I == null || !LifeDirector.I.StaffPresent(pl))
            {
                var a = LifeDirector.I != null ? LifeDirector.I.StaffOf(pl) : null;
                UIManager.I?.Notify("Não tem ninguém no balcão. " + (a != null ? a.def.displayName + " ainda não chegou." : ""));
                return Answer.NoStaff;
            }
            UIManager.I?.ShowShop(pl.displayName + " — balcão", () => Body(pl), () => Entries(pl));
            return Answer.Open;
        }

        static string Body(PlaceDef pl)
        {
            var a = LifeDirector.I != null ? LifeDirector.I.StaffOf(pl) : null;
            return "<b>Saldo:</b> " + Economy.Fmt(Economy.Money) + "\n" +
                   "<b>" + Needs.StatusText() + "</b>   ·   Na bolsa: " + Needs.BagText() + "\n\n" +
                   (a != null ? "<i>" + a.def.displayName + ", " + a.def.role + ":</i> \"Pra viagem ou pra agora? Leva que eu embrulho.\"\n\n" : "") +
                   "<size=19><color=#9a9284>Aberta das " + pl.HoursText + ". A comida vai para a bolsa; G para comer.</color></size>";
        }

        public static List<ShopEntry> Entries(PlaceDef pl)
        {
            var l = new List<ShopEntry>();
            foreach (var f in Food.All)
            {
                var food = f;
                bool room = Needs.Count(food.id) < food.max;
                l.Add(new ShopEntry
                {
                    label = food.name + " (+" + food.satiety + ")  —  " + Economy.Fmt(food.price) + (room ? "" : "  (bolsa cheia)"),
                    enabled = room && Economy.Money >= food.price,
                    buy = () => Buy(food),
                });
            }
            return l;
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
