using System.Collections.Generic;
using UnityEngine;

namespace TheLastCounty
{
    /// <summary>How hunger works in this story. Light is the default for new games and for saves made before it existed.</summary>
    public enum HungerMode { Off = 0, Light = 1, Normal = 2 }

    /// <summary>Something to eat, bought at a counter and carried in the bag.</summary>
    public class FoodDef { public string id, name, plural, desc; public int price, satiety, max; }

    public static class Food
    {
        public static readonly FoodDef Sandwich = new FoodDef { id = "sanduiche", name = "Sanduíche de presunto", plural = "sanduíches de presunto", desc = "Pão de forma, presunto e queijo, embrulhado em papel-manteiga.", price = 8, satiety = 35, max = 4 };
        public static readonly FoodDef Pie = new FoodDef { id = "torta_nozes", name = "Fatia de torta de nozes", plural = "fatias de torta de nozes", desc = "A torta da Lanchonete Encruzilhada. Doce demais, e ninguém reclama.", price = 5, satiety = 20, max = 4 };
        public static readonly FoodDef[] All = { Sandwich, Pie };
        public static FoodDef Get(string id) { foreach (var f in All) if (f.id == id) return f; return null; }
    }

    /// <summary>
    /// Satiety (0-100) and the food in the bag. It drops with game hours (Normal 8/h, Light 4/h, Off: never); a big
    /// clock jump (sleeping) counts at a quarter of the rate and never takes it below 25. Hunger never hurts: below
    /// 40 stamina recovers at 80%, below 15 at 60%. G eats from the bag. Saved per story (save version 4).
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

        public static string StatusText()
        {
            if (Mode == HungerMode.Off) return "Fome desligada";
            string s = Satiety < Starving ? "muita fome" : Satiety < Hungry ? "com fome" : Satiety < 70f ? "bem" : "sem fome";
            return "Saciedade " + Mathf.RoundToInt(Satiety) + "/100 (" + s + ")";
        }

        // ------------------------------------------------------------------ bag

        public static int Count(string id) => bag.TryGetValue(id, out int n) ? n : 0;
        public static int TotalFood { get { int n = 0; foreach (var kv in bag) n += kv.Value; return n; } }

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
            if (TotalFood == 0) { Notice("Não tenho nada para comer. A Lanchonete Encruzilhada vende sanduíche e torta.", true); return false; }
            if (Mode != HungerMode.Off && Satiety >= 95f || Mode == HungerMode.Off && id == null) { Notice("Não estou com fome agora.", true); return false; }
            FoodDef pick = id != null ? Food.Get(id) : null;
            if (id == null)
            {
                // the smallest item that fills the gap; if none does, the biggest there is
                float need = 100f - Satiety;
                FoodDef fits = null, biggest = null;
                foreach (var f in Food.All)
                {
                    if (Count(f.id) == 0) continue;
                    if (f.satiety >= need && (fits == null || f.satiety < fits.satiety)) fits = f;
                    if (biggest == null || f.satiety > biggest.satiety) biggest = f;
                }
                pick = fits ?? biggest;
            }
            if (pick == null || Count(pick.id) == 0) return false;
            bag[pick.id] = Count(pick.id) - 1;
            if (bag[pick.id] <= 0) bag.Remove(pick.id);
            float before = Satiety;
            Satiety = Mathf.Min(100f, Satiety + pick.satiety);
            Notice("Comeu: " + pick.name.ToLowerInvariant() + " (+" + Mathf.RoundToInt(Satiety - before) + ")  ·  " + StatusText(), false);
            AudioManager.UI(SoundBank.I?.UIClick, 0.4f);
            SaveSystem.RequestAutosave();
            return true;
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
            if (gm.State == GameState.Playing && !gm.OverlayOpen && !GameInput.BlockGameplay && !p.IsDead && GameInput.EatPressed) Eat();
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
            if (before >= Hungry && Satiety < Hungry) Notice("Estou com fome. Preciso comer alguma coisa (G para comer).", true);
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
