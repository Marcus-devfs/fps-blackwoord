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
        public int version = 4;   // 2: money + truck fuel/condition (v1 saves get back-pay, full tank); 3: starting money raised to $1000; 4: hunger and food bag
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
        // needs (version 4). Older files lack these fields and keep the defaults: Light hunger, full, empty bag.
        public int needsMode = 1; public float satiety = 100f;
        public List<string> foodIds = new List<string>();
        public List<int> foodCounts = new List<int>();
    }

    /// <summary>One saved story. Slot 1 is the original thelastcounty_save.json and is never renamed.</summary>
    public struct StorySlot { public int slot; public SaveData data; }

    /// <summary>
    /// Several stories, each a JSON file in Application.persistentDataPath. Slot 1 is the original
    /// thelastcounty_save.json and is never renamed or overwritten by "Novo Jogo". A new story picks
    /// the next free file. Autosave, pause save and quit write only the story that is open.
    /// The world is always regenerated (it is procedural and deterministic); each file stores the story
    /// state and what changed: flags, case file, inventory, weapons, collected items and examined clues,
    /// the player, the truck and the time of day.
    /// </summary>
    public class SaveSystem : MonoBehaviour
    {
        public static SaveSystem I;
        /// <summary>Set before reloading the scene so the boot goes straight into the saved game.</summary>
        public static bool LoadAfterBoot;
        public static bool Restoring { get; private set; }
        public const int MaxStories = 8;
        const float AutosaveEvery = 240f;
        const string OriginalName = "thelastcounty_save.json";

        static readonly Dictionary<Interactable, string> keys = new Dictionary<Interactable, string>();
        static readonly Dictionary<string, Interactable> byKey = new Dictionary<string, Interactable>();
        static int activeSlot = -1;
        float timer; bool pending; bool pendingManual;

        public static int ActiveSlot { get { EnsureSlot(); return activeSlot; } }
        public static string FilePath { get { return SlotPath(ActiveSlot); } }
        public static bool HasSave => File.Exists(FilePath);

        void Awake() { I = this; BackupOnce(); }

        // ------------------------------------------------------------------ backups

        static bool backedUp;
        const int KeepBackups = 12;
        /// <summary>Folder (inside the save folder) holding the copies made at start-up.</summary>
        public static string BackupFolder => Path.Combine(Folder, "backups");
        /// <summary>Folder of the last copy made by this run (null if there was nothing to copy).</summary>
        public static string LastBackup { get; private set; }

        /// <summary>
        /// Once per run, before the game can write anything: copies every story file (and the active-story index) to
        /// backups/&lt;date-time&gt;. The very first copy ever made also goes to backups/primeira-copia, which is never
        /// pruned, so the stories that existed before this build stay safe whatever happens next.
        /// In a smoke-test run Folder is the scratch folder, so the player's real files are never read or written.
        /// </summary>
        static void BackupOnce()
        {
            if (backedUp) return;
            backedUp = true;
            Backup();
        }

        /// <summary>Copies the story files now. Returns the backup folder, or null if there was nothing to copy.</summary>
        public static string Backup()
        {
            try
            {
                string dir = Folder;
                if (!Directory.Exists(dir)) return null;
                var files = new List<string>();
                foreach (var f in Directory.GetFiles(dir, "thelastcounty_*"))
                    if (!f.EndsWith(".tmp", StringComparison.OrdinalIgnoreCase)) files.Add(f);
                if (files.Count == 0) return null;
                string root = BackupFolder;
                string first = Path.Combine(root, "primeira-copia");
                string stamp = DateTime.Now.ToString("yyyy-MM-dd_HH-mm-ss");
                string target = Path.Combine(root, stamp);
                for (int n = 2; Directory.Exists(target); n++) target = Path.Combine(root, stamp + "_" + n);
                Directory.CreateDirectory(target);
                foreach (var f in files) File.Copy(f, Path.Combine(target, Path.GetFileName(f)), true);
                if (!Directory.Exists(first))
                {
                    Directory.CreateDirectory(first);
                    foreach (var f in files) File.Copy(f, Path.Combine(first, Path.GetFileName(f)), true);
                }
                // keep the newest copies; primeira-copia is never removed
                var dated = new List<string>();
                foreach (var d in Directory.GetDirectories(root))
                    if (!string.Equals(Path.GetFileName(d), "primeira-copia", StringComparison.OrdinalIgnoreCase)) dated.Add(d);
                dated.Sort(StringComparer.Ordinal);
                for (int i = 0; i < dated.Count - KeepBackups; i++)
                {
                    try { Directory.Delete(dated[i], true); } catch (Exception e) { Debug.LogWarning("[Save] backup antigo: " + e.Message); }
                }
                LastBackup = target;
                Debug.Log("[Save] backup de " + files.Count + " arquivo(s) em " + target);
                return target;
            }
            catch (Exception e)
            {
                Debug.LogWarning("[Save] backup falhou: " + e.Message);
                return null;
            }
        }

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
                UIManager.I?.SavedIndicator(manual ? "História " + ActiveSlot + " salva" : "Salvamento automático");
            }
            catch (Exception e)
            {
                Debug.LogWarning("[Save] falha ao salvar: " + e.Message);
                if (manual) UIManager.I?.Notify("Não foi possível salvar o jogo");
            }
        }

        public static SaveData ReadFile() => ReadSlot(ActiveSlot);

        public static SaveData ReadSlot(int slot)
        {
            try
            {
                string path = SlotPath(slot);
                if (!File.Exists(path)) return null;
                var d = JsonUtility.FromJson<SaveData>(File.ReadAllText(path));
                return d != null && d.version >= 1 ? d : null;
            }
            catch (Exception e) { Debug.LogWarning("[Save] arquivo inválido: " + e.Message); return null; }
        }

        /// <summary>Stories that already have a file, slot 1 first. Does not create or rename anything.</summary>
        public static List<StorySlot> Stories()
        {
            var list = new List<StorySlot>();
            for (int s = 1; s <= MaxStories; s++)
            {
                var d = ReadSlot(s);
                if (d != null) list.Add(new StorySlot { slot = s, data = d });
            }
            return list;
        }

        /// <summary>Points later saves at an existing story. Refuses a slot with no file, so a click cannot create or replace one.</summary>
        public static bool SelectStory(int slot)
        {
            if (slot < 1 || slot > MaxStories || !File.Exists(SlotPath(slot))) return false;
            return Remember(slot);
        }

        /// <summary>Folder (inside the save folder) that keeps the stories the player deleted from the menu.</summary>
        public static string DeletedFolder => Path.Combine(Folder, "apagadas");

        /// <summary>
        /// Menu "Apagar": takes one story off the list. The file is moved to apagadas/&lt;date-time&gt;, never destroyed,
        /// so a wrong click can be undone by hand. If it was the open story, the next one left becomes the open one.
        /// </summary>
        public static bool DeleteStory(int slot)
        {
            if (slot < 1 || slot > MaxStories) return false;
            string path = SlotPath(slot);
            if (!File.Exists(path)) return false;
            try
            {
                string stamp = DateTime.Now.ToString("yyyy-MM-dd_HH-mm-ss");
                string target = Path.Combine(DeletedFolder, stamp);
                for (int n = 2; Directory.Exists(target); n++) target = Path.Combine(DeletedFolder, stamp + "_" + n);
                Directory.CreateDirectory(target);
                File.Move(path, Path.Combine(target, Path.GetFileName(path)));
                Debug.Log("[Save] história " + slot + " movida para " + target);
            }
            catch (Exception e)
            {
                Debug.LogWarning("[Save] não foi possível apagar a história " + slot + ": " + e.Message);
                return false;
            }
            if (ActiveSlot == slot)
            {
                var left = Stories();
                if (left.Count > 0) Remember(left[0].slot);
                else
                {
                    try { if (File.Exists(IndexPath)) File.Delete(IndexPath); }
                    catch (Exception e) { Debug.LogWarning("[Save] índice: " + e.Message); }
                    activeSlot = -1;
                }
            }
            return true;
        }

        /// <summary>
        /// Picks a free file for "Novo Jogo". The original file is used only when it does not exist yet.
        /// Returns false when every slot already has a story.
        /// </summary>
        public static bool BeginNewStory()
        {
            int slot = NextFreeSlot();
            if (slot < 0) return false;
            return Remember(slot);
        }

        /// <summary>Short description of the open story for the main menu.</summary>
        public static string Describe() => Describe(ReadFile());

        public static string Describe(SaveData d)
        {
            if (d == null) return "";
            int min = Mathf.FloorToInt(d.playTime / 60f);
            string title = string.IsNullOrEmpty(d.missionTitle) ? "Blackwood" : d.missionTitle;
            return title + "  ·  Dia " + d.day + "  ·  " + (min / 60) + "h" + (min % 60).ToString("00") + "  ·  " + d.savedAt;
        }

        public static string StoryLabel(int slot, SaveData d)
        {
            if (d == null) return "História " + slot;
            int min = Mathf.FloorToInt(d.playTime / 60f);
            string title = string.IsNullOrEmpty(d.missionTitle) ? "Blackwood" : d.missionTitle;
            string when = "Dia " + d.day + "  ·  " + (min / 60) + "h" + (min % 60).ToString("00") + "  ·  " + d.savedAt;
            return "História " + slot + "  —  " + title + "\n" + when;
        }

        static string SlotPath(int slot)
        {
            string name = slot <= 1 ? OriginalName : "thelastcounty_save_" + slot + ".json";
            return Path.Combine(Folder, name);
        }

        static string IndexPath => Path.Combine(Folder, "thelastcounty_active_slot.txt");

        /// <summary>
        /// Where the stories live. A smoke-test run (-tlcSmokeTest) works in a scratch folder of its own,
        /// so the automated tests can never fill, select or overwrite the player's stories.
        /// </summary>
        public static string Folder
        {
            get
            {
                if (folder != null) return folder;
                folder = Application.persistentDataPath;
                if (SmokeTest.Requested)
                {
                    folder = Path.Combine(Application.temporaryCachePath, "tlc-smoke-saves");
                    try { Directory.CreateDirectory(folder); }
                    catch (Exception e) { Debug.LogWarning("[Save] pasta do teste: " + e.Message); }
                }
                return folder;
            }
        }
        static string folder;

        /// <summary>
        /// Smoke tests only: empties the scratch folder so every run starts with no stories.
        /// Refuses to touch anything when the folder is the player's real save folder.
        /// </summary>
        public static void ResetSmokeFolder()
        {
            if (!SmokeTest.Requested) return;
            string dir = Folder;
            if (string.Equals(Path.GetFullPath(dir).TrimEnd('/', '\\'), Path.GetFullPath(Application.persistentDataPath).TrimEnd('/', '\\'), StringComparison.OrdinalIgnoreCase)) return;
            try
            {
                foreach (var f in Directory.GetFiles(dir, "thelastcounty_*")) File.Delete(f);
            }
            catch (Exception e) { Debug.LogWarning("[Save] limpeza da pasta do teste: " + e.Message); }
            activeSlot = -1;
        }

        /// <summary>File name of a story slot (slot 1 is the original thelastcounty_save.json).</summary>
        public static string SlotFile(int slot) => SlotPath(slot);

        static void EnsureSlot()
        {
            if (activeSlot >= 1) return;
            activeSlot = 1;
            try
            {
                if (!File.Exists(IndexPath)) return;
                int n;
                if (int.TryParse(File.ReadAllText(IndexPath).Trim(), out n) && n >= 1 && n <= MaxStories)
                    activeSlot = n;
            }
            catch (Exception e) { Debug.LogWarning("[Save] história ativa ilegível: " + e.Message); activeSlot = 1; }
        }

        static int NextFreeSlot()
        {
            for (int s = 1; s <= MaxStories; s++)
                if (!File.Exists(SlotPath(s))) return s;
            return -1;
        }

        static bool Remember(int slot)
        {
            try
            {
                string tmp = IndexPath + ".tmp";
                File.WriteAllText(tmp, slot.ToString());
                if (File.Exists(IndexPath)) File.Delete(IndexPath);
                File.Move(tmp, IndexPath);
                activeSlot = slot;
                return true;
            }
            catch (Exception e)
            {
                Debug.LogWarning("[Save] não foi possível trocar de história: " + e.Message);
                return false;
            }
        }

        // ------------------------------------------------------------------ capture

        /// <summary>Tests: how many times the hunger notice for an old save was shown.</summary>
        public static int OldSaveNotices;
        public const string OldSaveHungerNotice = "Novidade nesta história: fome no modo Leve. Lanchonetes, mercados e o Posto Cedro vendem comida; G abre o que você tem na bolsa. Mude ou desligue em Pausa > Opções.";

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
            Needs.Export(d);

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
                // saves from before the starting money went from $80 to $1000: brought up to it once (never down)
                if (d.version < 3 && Economy.Money < Economy.StartMoney)
                {
                    Economy.Money = Economy.StartMoney;
                    UIManager.I?.Notify("Saldo ajustado para " + Economy.Fmt(Economy.StartMoney) + " (novo valor inicial)");
                }
                Needs.Import(d);
            }
            finally
            {
                Restoring = false;
                if (UIManager.I != null) UIManager.I.Muted = false;
                AudioManager.MuteStings = false;
            }
            UIManager.I?.ObjectiveChanged();
            // a story from before hunger existed: it starts in Light mode, and the player is told (never silently)
            if (d.version < 4) { OldSaveNotices++; UIManager.I?.Notify(OldSaveHungerNotice); UIManager.I?.Thought(OldSaveHungerNotice, 7f); }
            if (I != null) { I.timer = 0f; I.pending = false; }
        }
    }
}
