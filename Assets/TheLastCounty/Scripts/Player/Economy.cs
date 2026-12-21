using System;
using System.Collections.Generic;
using UnityEngine;

namespace TheLastCounty
{
    /// <summary>One line of a shop / service menu.</summary>
    public class ShopEntry { public string label; public bool enabled = true; public Action buy; }

    /// <summary>
    /// Harper's money and the services that cost it: rewards for missions and cases (paid once — the "paid_" flags
    /// travel in the save, so loading never pays twice), the gun counters (Mercearia Hollis, Ferragens Tan), the fuel
    /// pumps (Petro 9, Ashford Fuel) and the mechanics (Petro 9 garage, Oficina do Gus).
    /// </summary>
    public static class Economy
    {
        public const int StartMoney = 1000;   // was 80: not even a repair (a wreck costs ~$140) after the first ambush
        public const string JerricanId = "galao";
        public const float JerricanFuel = 30f;
        public const float FuelPricePerPct = 0.35f;     // a full tank ≈ $35
        public const float RepairPricePerPct = 1.4f;    // a wreck ≈ $140
        public const int TowPrice = 45;
        public const int PistolBox = 12, ShellBox = 8, RifleBox = 5;
        public const int PistolBoxPrice = 10, ShellBoxPrice = 14, RifleBoxPrice = 16, MedkitPrice = 25, JerricanPrice = 18;
        public const int ShotgunPrice = 180, RiflePrice = 260;
        public const int MaxPistol = 96, MaxShells = 48, MaxRifle = 40, MaxMedkits = 6;

        public static int Money = StartMoney;
        public static void ResetNewGame() { Money = StartMoney; }

        public static string Fmt(int v) => "$" + v;

        public static bool Spend(int amount, string what)
        {
            if (amount <= 0) return true;
            if (Money < amount) { UIManager.I?.Notify("Dinheiro insuficiente para " + what + " (" + Fmt(amount) + ")"); return false; }
            Money -= amount;
            UIManager.I?.Notify("−" + Fmt(amount) + " — " + what);
            return true;
        }

        /// <summary>Mundo Livre: money earned again and again (selling what the hunt gives, a found wallet, a tip).</summary>
        public static void Earn(int amount, string why)
        {
            if (amount <= 0) return;
            Money += amount;
            if (!SaveSystem.Restoring) UIManager.I?.Notify("+" + Fmt(amount) + " — " + why);
        }

        /// <summary>Pays a reward once per key (mission, case...). Returns the amount paid now (0 if already paid).</summary>
        public static int Reward(string key, int amount, string why)
        {
            if (amount <= 0 || GameEvents.Has("paid_" + key)) return 0;
            GameEvents.SetFlag("paid_" + key);
            Money += amount;
            if (!SaveSystem.Restoring) UIManager.I?.Notify("+" + Fmt(amount) + " — " + why);
            return amount;
        }

        static readonly Dictionary<string, int> missionPay = new Dictionary<string, int>
        {
            { "m1", 120 }, { "m_moore", 100 }, { "m2", 150 }, { "m3", 200 },
            { "c2_parrish", 150 }, { "c2_bar", 150 }, { "c2_amos", 160 }, { "c2_otis", 180 }, { "c2_blake", 250 },
            { "c3_arrive", 80 }, { "c3_reed", 180 }, { "c3_depot", 200 }, { "c3_witness", 220 }, { "c3_smuggle", 240 },
            { "c3_estate", 220 }, { "c3_siege", 260 }, { "c3_voss", 400 },
        };
        public static int MissionReward(string id) => missionPay.TryGetValue(id, out int v) ? v : 100;

        /// <summary>Main cases pay a little on top of their mission; side cases (only paid here) pay more.</summary>
        public static int CaseReward(CaseInfo c)
        {
            if (c == null) return 0;
            string id = c.id ?? "", t = c.title ?? "";
            bool extra = id.StartsWith("c3s_") || id.Contains("relogio") || id.Contains("oco") || id.Contains("luzes") || t.Contains("(extra)");
            return extra ? 90 : 50;
        }

        /// <summary>Old saves (no money yet): pay what was already done, once, silently.</summary>
        public static int Backpay()
        {
            int sum = 0;
            foreach (var kv in missionPay)
                if (GameEvents.Has("mission_done_" + kv.Key) && !GameEvents.Has("paid_m_" + kv.Key)) { GameEvents.SetFlag("paid_m_" + kv.Key); sum += kv.Value; }
            foreach (var c in Cases.All)
                if (c.status == CaseStatus.Solved && !GameEvents.Has("paid_case_" + c.id)) { GameEvents.SetFlag("paid_case_" + c.id); sum += CaseReward(c); }
            return sum;
        }

        // ------------------------------------------------------------------ services in the world

        /// <summary>Places the service counters on the existing buildings (called once the world is built).</summary>
        public static void SetupServices(Transform parent)
        {
            var R = WorldBuilder.I != null ? WorldBuilder.I.Refs : null;
            if (R == null) return;
            if (R.store != null) StorySpot.Create(parent, R.store.TransformPoint(new Vector3(3.5f, 1.0f, -3.9f)), "Balcão de munições (Mercearia Hollis)", 1.8f, null, () => OpenShop("Mercearia Hollis — armas e munições"));
            if (R.ashHardware != null) StorySpot.Create(parent, R.ashHardware.TransformPoint(new Vector3(2.4f, 1.0f, -3.0f)), "Balcão de munições (Ferragens Tan)", 1.8f, null, () => OpenShop("Ferragens Tan — armas e munições"));
            if (R.bwPumps != null) StorySpot.Create(parent, R.bwPumps.TransformPoint(new Vector3(0f, 1.0f, 0f)), "Bomba de combustível", 3.4f, null, () => OpenPump("Petro 9 — combustível", R.bwPumps));
            if (R.ashPumps != null) StorySpot.Create(parent, R.ashPumps.TransformPoint(new Vector3(0f, 1.0f, 0f)), "Bomba de combustível", 3.4f, null, () => OpenPump("Ashford Fuel — combustível", R.ashPumps));
            if (R.bwGarage != null) StorySpot.Create(parent, R.bwGarage.TransformPoint(new Vector3(-3.4f, 1.0f, 1f)), "Mecânico (oficina do Petro 9)", 2f, null, () => OpenGarage("Oficina do Petro 9", R.bwGarage));
            if (R.ashGarage != null) StorySpot.Create(parent, R.ashGarage.TransformPoint(new Vector3(3.7f, 1.0f, 2.6f)), "Mecânico (Oficina do Gus)", 2f, null, () => OpenGarage("Oficina do Gus — mecânica e guincho", R.ashGarage));
            // Vale do Cedro: the crossroads fuel station and Dutch's rural garage
            if (R.ruralPumps != null) StorySpot.Create(parent, R.ruralPumps.TransformPoint(new Vector3(0f, 1.0f, 0f)), "Bomba de combustível", 3.4f, null, () => OpenPump("Posto Cedro — combustível", R.ruralPumps));
            if (R.ruralGarage != null) StorySpot.Create(parent, R.ruralGarage.TransformPoint(new Vector3(4.2f, 1.0f, 1.2f)), "Mecânico (Oficina Rural do Dutch)", 2f, null, () => OpenGarage("Oficina Rural do Dutch — mecânica e guincho", R.ruralGarage));
        }

        static PlayerController P => PlayerController.I;
        static Vehicle Truck => Vehicle.PlayerTruck;

        // ---- gun counter
        public static void OpenShop(string title) => UIManager.I?.ShowShop(title, ShopBody, GunEntries);

        static string ShopBody()
        {
            var p = P; if (p == null) return "";
            return "<b>Saldo:</b> " + Fmt(Money) + "\n\n" +
                   "Munição .45: " + p.Inv.AmmoReserve + "   ·   Cal. 12: " + p.Inv.Shells + "   ·   .30-06: " + p.Inv.RifleRounds + "\nKits médicos: " + p.Inv.Medkits +
                   "\n\n<size=19><color=#9a9284>Armas só são vendidas a quem já mostrou serviço no condado.</color></size>";
        }

        public static List<ShopEntry> GunEntries()
        {
            var p = P; var l = new List<ShopEntry>();
            if (p == null) return l;
            l.Add(Item("Munição .45 ×" + PistolBox, PistolBoxPrice, p.Inv.AmmoReserve < MaxPistol, () => p.Inv.AmmoReserve = Mathf.Min(MaxPistol, p.Inv.AmmoReserve + PistolBox)));
            l.Add(Item("Cartuchos calibre 12 ×" + ShellBox, ShellBoxPrice, p.Inv.Shells < MaxShells, () => p.Inv.Shells = Mathf.Min(MaxShells, p.Inv.Shells + ShellBox)));
            l.Add(Item("Balas .30-06 ×" + RifleBox, RifleBoxPrice, p.Inv.RifleRounds < MaxRifle, () => p.Inv.RifleRounds = Mathf.Min(MaxRifle, p.Inv.RifleRounds + RifleBox)));
            l.Add(Item("Kit médico", MedkitPrice, p.Inv.Medkits < MaxMedkits, () => p.Inv.Medkits++));
            l.Add(Item("Galão de gasolina (+" + Mathf.RoundToInt(JerricanFuel) + "%)", JerricanPrice, !p.Inv.HasItem(JerricanId),
                () => p.Inv.AddItem(JerricanId, "Galão de gasolina", "Vinte litros. Use na caminhonete (E) se o tanque secar longe de um posto.")));
            AddWeapon(l, p, WeaponCatalog.Shotgun, ShotgunPrice, "mission_done_m2", "depois do caso da fazenda");
            AddWeapon(l, p, WeaponCatalog.Rifle, RiflePrice, "mission_done_m3", "depois do Bosque dos Corvos");
            return l;
        }

        static void AddWeapon(List<ShopEntry> l, PlayerController p, int slot, int price, string unlockFlag, string when)
        {
            if (p.Weapons == null) return;
            string name = WeaponCatalog.Names[slot];
            if (p.Weapons.Owns(slot)) { l.Add(new ShopEntry { label = name + " — você já tem", enabled = false }); return; }
            if (!GameEvents.Has(unlockFlag)) { l.Add(new ShopEntry { label = name + " — à venda " + when, enabled = false }); return; }
            l.Add(Item(name, price, true, () =>
            {
                p.Weapons.Give(slot);
                if (slot == WeaponCatalog.Shotgun) p.Inv.Shells += ShellBox; else p.Inv.RifleRounds += RifleBox;
                GameEvents.SetFlag("got_" + WeaponCatalog.Ids[slot]);
                GameEvents.SetFlag("bought_" + WeaponCatalog.Ids[slot]);
            }));
        }

        static ShopEntry Item(string label, int price, bool can, Action give)
        {
            return new ShopEntry
            {
                label = label + "  —  " + Fmt(price) + (can ? "" : "  (limite)"),
                enabled = can && Money >= price,
                buy = () => { if (Spend(price, label)) { give(); AudioManager.UI(SoundBank.I?.UIClick, 0.6f); SaveSystem.RequestAutosave(); } },
            };
        }

        // ---- pumps
        static bool TruckNear(Transform t, float r) => Truck != null && t != null && Ext.FlatDistance(Truck.transform.position, t.position) < r;

        public static void OpenPump(string title, Transform pumps) => UIManager.I?.ShowShop(title, () => PumpBody(pumps), () => PumpEntries(pumps));

        public static string PumpBody(Transform pumps)
        {
            var v = Truck;
            string s = "<b>Saldo:</b> " + Fmt(Money) + "\n\n";
            if (v == null) return s;
            s += "<b>Tanque da caminhonete:</b> " + Mathf.RoundToInt(v.Fuel) + "%\nPreço: " + Fmt(Mathf.CeilToInt(10f * FuelPricePerPct)) + " a cada 10%";
            if (!TruckNear(pumps, 10f)) s += "\n\n<color=#e0a060>Traga a caminhonete até a bomba.</color>";
            return s;
        }

        public static List<ShopEntry> PumpEntries(Transform pumps)
        {
            var l = new List<ShopEntry>(); var v = Truck;
            if (v == null) return l;
            bool near = TruckNear(pumps, 10f);
            float need = 100f - v.Fuel;
            int full = Mathf.CeilToInt(need * FuelPricePerPct);
            l.Add(new ShopEntry { label = "Encher o tanque (+" + Mathf.RoundToInt(need) + "%)  —  " + Fmt(full), enabled = near && need >= 1f && Money >= full, buy = () => BuyFuel(need, full) });
            float part = Mathf.Min(need, 25f);
            int partPrice = Mathf.CeilToInt(part * FuelPricePerPct);
            l.Add(new ShopEntry { label = "Colocar " + Mathf.RoundToInt(part) + "%  —  " + Fmt(partPrice), enabled = near && part >= 1f && Money >= partPrice, buy = () => BuyFuel(part, partPrice) });
            return l;
        }

        public static bool BuyFuel(float pct, int price)
        {
            var v = Truck;
            if (v == null || pct <= 0f || !Spend(price, "combustível")) return false;
            v.Refuel(pct);
            AudioManager.At(SoundBank.I?.CarDoorClose, v.transform.position, 0.3f, 0.1f, 2f, 20f);
            SaveSystem.RequestAutosave();
            return true;
        }

        // ---- mechanic
        public static int RepairCost(Vehicle v) => v == null ? 0 : Mathf.CeilToInt((100f - v.Condition) * RepairPricePerPct);

        public static void OpenGarage(string title, Transform garage) => UIManager.I?.ShowShop(title, () => GarageBody(garage), () => GarageEntries(garage));

        /// <summary>Fase 3: a line about the mechanic (where Dutch is). Text only: repair and tow stay available.</summary>
        public static System.Func<Transform, string> GarageNote;

        public static string GarageBody(Transform garage)
        {
            var v = Truck;
            string s = "<b>Saldo:</b> " + Fmt(Money) + "\n\n";
            var note = GarageNote != null ? GarageNote(garage) : null;
            if (!string.IsNullOrEmpty(note)) s += note + "\n\n";
            if (v == null) return s;
            s += "<b>Estado da caminhonete:</b> " + Mathf.RoundToInt(v.Condition) + "%   ·   <b>Tanque:</b> " + Mathf.RoundToInt(v.Fuel) + "%\n\n" + Diagnosis(v);
            if (!TruckNear(garage, 30f)) s += "\n\n<color=#e0a060>A caminhonete não está aqui. Dá para rebocar por " + Fmt(TowPrice) + ".</color>";
            return s;
        }

        public static List<ShopEntry> GarageEntries(Transform garage)
        {
            var l = new List<ShopEntry>(); var v = Truck;
            if (v == null) return l;
            bool near = TruckNear(garage, 30f);
            int cost = RepairCost(v);
            l.Add(new ShopEntry { label = v.Condition >= 99.5f ? "Consertar — nada a fazer" : "Consertar tudo  —  " + Fmt(cost), enabled = near && v.Condition < 99.5f && Money >= cost, buy = () => BuyRepair() });
            l.Add(new ShopEntry { label = "Rebocar a caminhonete até aqui  —  " + Fmt(TowPrice), enabled = !near && !v.Driving && Money >= TowPrice, buy = () => BuyTow(garage) });
            l.Add(Item("Galão de gasolina (+" + Mathf.RoundToInt(JerricanFuel) + "%)", JerricanPrice, P != null && !P.Inv.HasItem(JerricanId),
                () => P.Inv.AddItem(JerricanId, "Galão de gasolina", "Vinte litros. Use na caminhonete (E) se o tanque secar longe de um posto.")));
            return l;
        }

        static string Diagnosis(Vehicle v)
        {
            if (v.Condition >= 99.5f) return "\"Tá inteira. Pode ir.\"";
            if (v.Condition >= 60f) return "\"Lataria amassada e um farol torto. Nada que pare o motor.\"";
            if (v.Condition >= 25f) return "\"Radiador vazando e o motor perdendo força. Se continuar batendo, vai ficar na estrada.\"";
            if (v.Condition > 0f) return "\"O motor está falhando. Do jeito que está, não chega longe.\"";
            return "\"Motor fundido. Sem conserto ela não sai do lugar.\"";
        }

        public static bool BuyRepair()
        {
            var v = Truck; if (v == null) return false;
            int cost = RepairCost(v);
            if (cost <= 0 || !Spend(cost, "conserto da caminhonete")) return false;
            v.Repair();
            UIManager.I?.Thought("Motor regulado, lataria desamassada, farol novo. Como nova — quase.", 4f);
            SaveSystem.RequestAutosave();
            return true;
        }

        public static bool BuyTow(Transform garage)
        {
            var v = Truck; if (v == null || garage == null || v.Driving) return false;
            if (!Spend(TowPrice, "reboque")) return false;
            Vector3 spot = garage.TransformPoint(new Vector3(0f, 0f, -12f));
            spot = WorldMap.Ground(new Vector2(spot.x, spot.z), 0.3f);
            v.PlaceAt(spot, garage.eulerAngles.y + 90f);
            UIManager.I?.Notify("A caminhonete foi rebocada até a oficina");
            SaveSystem.RequestAutosave();
            return true;
        }
    }
}
