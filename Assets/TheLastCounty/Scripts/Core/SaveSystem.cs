using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace TheLastCounty
{
    [Serializable] public class SaveItem { public string id, name, desc; public bool isKey; }
    [Serializable] public class SaveCase { public string id, resolution; public int status; public List<string> notes = new List<string>(); }
    [Serializable] public class SaveTestimony { public string id, caseId, speaker, text, contradiction; public bool contradicted; }

    /// <summary>Everything needed to rebuild a play session on top of a freshly generated world.</summary>
    [Serializable]
    public class SaveData
    {
        public int version = 2;   // 2: money + truck fuel/condition (v1 saves get back-pay, full tank)
        public string savedAt, missionTitle, objective;
        public float playTime; public int deaths, difficulty;
        // story
        public int missionIndex = -1, stepIndex, completedMissions;
        public List<string> flags = new List<string>();
        public List<string> counterKeys = new List<string>();
        public List<int> counterValues = new List<int>();
        public List<SaveCase> cases = new List<SaveCase>();
        public List<string> evidence = new List<string>();
        public List<SaveTestimony> testimonies = new List<SaveTestimony>();
        // player
        public Vector3 playerPos; public float playerYaw, health = 100f;
        public int ammo45, shells, rifleRounds, medkits;
        public List<SaveItem> items = new List<SaveItem>();
        public List<string> docs = new List<string>();
        public List<bool> weaponsOwned = new List<bool>();
        public List<int> weaponMags = new List<int>();
        // world
        public float hour = 8.5f;
        public int day = 1;
        public bool hasTruck; public Vector3 truckPos; public float truckYaw;
        public int money; public float truckFuel = 100f, truckCondition = 100f;
        public List<string> consumed = new List<string>();
    }

    /// <summary>
    /// Single-slot save game (JSON in Application.persistentDataPath): manual save from the pause menu,
    /// autosave when a mission step starts or a mission ends and every few minutes of free play, and
    /// "Continuar" in the main menu. The world is always regenerated (it is procedural and deterministic);
    /// the save stores the story state and what changed: flags, case file, inventory, weapons, collected
    /// items and examined clues, the player, the truck and the time of day.
    /// </summary>
    public class SaveSystem : MonoBehaviour
    {
        public static SaveSystem I;
        /// <summary>Set before reloading the scene so the boot goes straight into the saved game.</summary>
        public static bool LoadAfterBoot;
        public static bool Restoring { get; private set; }
        const float AutosaveEvery = 240f;

        static readonly Dictionary<Interactable, string> keys = new Dictionary<Interactable, string>();
        static readonly Dictionary<string, Interactable> byKey = new Dictionary<string, Interactable>();
        float timer; bool pending; bool pendingManual;

        public static string FilePath => Path.Combine(Application.persistentDataPath, "thelastcounty_save.json");
        public static bool HasSave => File.Exists(FilePath);

        void Awake() { I = this; }

        /// <summary>Gives every one-shot interactable of the freshly built world a stable key (type + build position).</summary>
        public static void RegisterWorld()
        {
            keys.Clear(); byKey.Clear();
            var all = FindObjectsByType<Interactable>(FindObjectsInactive.Include, FindObjectsSortMode.InstanceID);
            foreach (var it in all)
            {
                if (!(it is PickupItem || it is DocumentItem || it is ClueSpot || it is ExamineSpot || (it is ActionInteractable ai && ai.oneShot))) continue;
                Vector3 p = it.transform.position;
                string k = it.GetType().Name + ":" + Mathf.RoundToInt(p.x * 10f) + ":" + Mathf.RoundToInt(p.y * 10f) + ":" + Mathf.RoundToInt(p.z * 10f);
                string key = k; int n = 1;
                while (byKey.ContainsKey(key)) key = k + "#" + (n++);
                keys[it] = key; byKey[key] = it;
            }
            Debug.Log("[Save] " + byKey.Count + " objetos rastreados");
        }

        // ------------------------------------------------------------------ requests

        /// <summary>Autosave at the next calm moment (no overlay, alive, playing).</summary>
        public static void RequestAutosave() { if (I != null && !Restoring) I.pending = true; }

        public static void SaveNow(bool manual)
        {
            if (I == null) return;
            I.pending = true; I.pendingManual |= manual;
            I.Flush();
        }

        void Update()
        {
            var gm = GameManager.I;
            if (gm == null || !(MissionManager.I != null && MissionManager.I.Started)) return;
            if (gm.State == GameState.Playing) timer += Time.unscaledDeltaTime;
            if (timer > AutosaveEvery) { timer = 0f; pending = true; }
            if (pending) Flush();
        }

        void Flush()
        {
            var gm = GameManager.I; var p = PlayerController.I;
            if (gm == null || p == null || p.IsDead) return;
            if (!(gm.State == GameState.Playing || (pendingManual && gm.State == GameState.Paused))) return;
            if (gm.OverlayOpen && !pendingManual) return;
            if (SmokeTest.Requested && !pendingManual) { pending = false; return; }   // CI runs never overwrite a player's save
            bool manual = pendingManual;
            pending = false; pendingManual = false; timer = 0f;
            try
            {
                var d = Capture();
                string json = JsonUtility.ToJson(d, true);
                string tmp = FilePath + ".tmp";
                File.WriteAllText(tmp, json);
                if (File.Exists(FilePath)) File.Delete(FilePath);
                File.Move(tmp, FilePath);
                UIManager.I?.SavedIndicator(manual ? "Jogo salvo" : "Salvamento automático");
            }
            catch (Exception e)
            {
                Debug.LogWarning("[Save] falha ao salvar: " + e.Message);
                if (manual) UIManager.I?.Notify("Não foi possível salvar o jogo");
            }
        }

        public static SaveData ReadFile()
        {
            try
            {
                if (!HasSave) return null;
                var d = JsonUtility.FromJson<SaveData>(File.ReadAllText(FilePath));
                return d != null && d.version >= 1 ? d : null;
            }
            catch (Exception e) { Debug.LogWarning("[Save] arquivo inválido: " + e.Message); return null; }
        }

        /// <summary>Short description of the save for the main menu.</summary>
        public static string Describe()
        {
            var d = ReadFile();
            if (d == null) return "";
            int min = Mathf.FloorToInt(d.playTime / 60f);
            return (string.IsNullOrEmpty(d.missionTitle) ? "Blackwood" : d.missionTitle) + "  ·  " + (min / 60) + "h" + (min % 60).ToString("00") + " de jogo  ·  " + d.savedAt;
        }

        // ------------------------------------------------------------------ capture

        public static SaveData Capture()
        {
            var d = new SaveData();
            var gm = GameManager.I; var p = PlayerController.I; var mm = MissionManager.I;
            d.savedAt = DateTime.Now.ToString("dd/MM HH:mm");
            d.playTime = gm.PlayTime; d.deaths = gm.Deaths; d.difficulty = gm.Difficulty;
            d.missionIndex = mm.missionIndex; d.stepIndex = mm.stepIndex; d.completedMissions = mm.CompletedMissions;
            d.missionTitle = mm.ObjectiveTitle; d.objective = mm.ObjectiveText;
            GameEvents.Export(d.flags, d.counterKeys, d.counterValues);
            Cases.Export(d.cases, d.evidence, d.testimonies);

            Vector3 pos = p.transform.position; float yaw = p.transform.eulerAngles.y;
            if (p.InVehicle)
            {
                var t = p.InVehicleRef.transform;
                pos = t.TransformPoint(new Vector3(-1.8f, 0f, 0.2f)); pos.y = t.position.y + 0.3f; yaw = t.eulerAngles.y;
            }
            d.playerPos = pos; d.playerYaw = yaw; d.health = Mathf.Max(30f, p.health);
            d.ammo45 = p.Inv.AmmoReserve; d.shells = p.Inv.Shells; d.rifleRounds = p.Inv.RifleRounds; d.medkits = p.Inv.Medkits;
            foreach (var it in p.Inv.Items) d.items.Add(new SaveItem { id = it.id, name = it.name, desc = it.description, isKey = it.isKey });
            d.docs.AddRange(p.Inv.Docs);
            if (p.Weapons != null)
                for (int i = 0; i < WeaponCatalog.Count; i++) { d.weaponsOwned.Add(p.Weapons.Owns(i)); d.weaponMags.Add(p.Weapons.Slot(i).Mag); }

            d.hour = DayNight.I != null ? DayNight.I.hour : 8.5f;
            d.day = DayNight.I != null ? DayNight.I.day : 1;
            var truck = Vehicle.PlayerTruck;
            if (truck != null) { d.hasTruck = true; d.truckPos = truck.transform.position; d.truckYaw = truck.transform.eulerAngles.y; }
            d.money = Economy.Money;
            if (truck != null) { d.truckFuel = truck.Fuel; d.truckCondition = truck.Condition; }

            foreach (var kv in keys)
            {
                var it = kv.Key;
                if (it == null) { d.consumed.Add(kv.Value); continue; }          // picked up (destroyed)
                if (it.Used) d.consumed.Add(kv.Value);
            }
            return d;
        }

        // ------------------------------------------------------------------ apply

        /// <summary>Rebuilds the saved session on the current (freshly generated) world.</summary>
        public static void Apply(SaveData d)
        {
            var gm = GameManager.I; var p = PlayerController.I; var mm = MissionManager.I;
            Restoring = true;
            if (UIManager.I != null) UIManager.I.Muted = true;
            AudioManager.MuteStings = true;
            try
            {
                gm.SetDifficulty(d.difficulty);
                gm.PlayTime = d.playTime; gm.Deaths = d.deaths;
                GameEvents.Restore(d.flags, d.counterKeys, d.counterValues);
                Cases.Import(d.cases, d.evidence, d.testimonies);

                p.Inv.AmmoReserve = d.ammo45; p.Inv.Shells = d.shells; p.Inv.RifleRounds = d.rifleRounds; p.Inv.Medkits = d.medkits;
                p.Inv.Items.Clear();
                foreach (var it in d.items) p.Inv.Items.Add(new InvItem { id = it.id, name = it.name, description = it.desc, isKey = it.isKey });
                p.Inv.Docs.Clear(); p.Inv.Docs.AddRange(d.docs);
                if (p.Weapons != null)
                {
                    p.Weapons.HolsterNow();
                    for (int i = 0; i < WeaponCatalog.Count && i < d.weaponsOwned.Count; i++)
                    {
                        if (d.weaponsOwned[i]) p.Weapons.Give(i, false);
                        if (i < d.weaponMags.Count) p.Weapons.Slot(i).Mag = Mathf.Clamp(d.weaponMags[i], 0, p.Weapons.Slot(i).MagSize);
                    }
                }

                // collected items, read documents, examined clues
                foreach (var k in d.consumed)
                    if (byKey.TryGetValue(k, out var it) && it != null) it.RestoreUsed();
                // doors opened with a key stay unlocked
                foreach (var door in FindObjectsByType<DoorInteractable>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                    if (!string.IsNullOrEmpty(door.keyId) && GameEvents.Has("unlocked_" + door.keyId)) door.locked = false;

                DayNight.I?.SetDay(d.day);
                DayNight.I?.SetHour(d.hour);
                mm.Resume(d.missionIndex, d.stepIndex, d.completedMissions);

                p.health = Mathf.Clamp(d.health, 1f, p.maxHealth);
                p.Teleport(d.playerPos + Vector3.up * 0.05f, d.playerYaw);
                var truck = Vehicle.PlayerTruck;
                if (truck != null && d.hasTruck) truck.PlaceAt(d.truckPos, d.truckYaw);
                if (d.version < 2) { Economy.Money = Economy.StartMoney + Economy.Backpay(); truck?.SetState(100f, 100f); }
                else { Economy.Money = Mathf.Max(0, d.money); truck?.SetState(d.truckFuel, d.truckCondition); }
            }
            finally
            {
                Restoring = false;
                if (UIManager.I != null) UIManager.I.Muted = false;
                AudioManager.MuteStings = false;
            }
            UIManager.I?.ObjectiveChanged();
            if (I != null) { I.timer = 0f; I.pending = false; }
        }
    }
}
