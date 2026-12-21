using System.Collections;
using System.IO;
using UnityEngine;
using UnityEngine.UI;

namespace TheLastCounty
{
    /// <summary>
    /// Story slots and the main menu's "Histórias" list, run at the end of the full smoke test.
    /// Everything happens in the smoke test's scratch save folder (SaveSystem.Folder), never in the player's.
    /// </summary>
    public partial class SmokeTest
    {
        static IEnumerator StoriesCheck()
        {
            var gm = GameManager.I;
            if (gm == null) yield break;
            if (SaveSystem.Folder == Application.persistentDataPath)
            {
                Debug.LogError("TLC_SMOKE stories: o teste não está na pasta de rascunho; nada foi testado para não tocar nos saves");
                yield break;
            }

            // The campaign walk already saved its story (slot 1, the original file name).
            SaveSystem.SaveNow(true);
            int first = SaveSystem.ActiveSlot;
            string firstPath = SaveSystem.SlotFile(first);
            if (first != 1 || !File.Exists(firstPath) || !firstPath.EndsWith("thelastcounty_save.json"))
                Debug.LogError("TLC_SMOKE stories: a primeira história deveria ser o arquivo original (slot=" + first + " " + firstPath + ")");
            string before = File.Exists(firstPath) ? File.ReadAllText(firstPath) : "";
            var firstData = SaveSystem.ReadSlot(first);

            // "Novo Jogo" picks a free file and never touches the first story.
            if (!SaveSystem.BeginNewStory()) { Debug.LogError("TLC_SMOKE stories: sem slot livre para uma história nova"); yield break; }
            int second = SaveSystem.ActiveSlot;
            SaveSystem.SaveNow(true);
            yield return Wait(0.3f);
            string after = File.Exists(firstPath) ? File.ReadAllText(firstPath) : "";
            int count = SaveSystem.Stories().Count;
            bool kept = before.Length > 0 && before == after;
            if (second == first) Debug.LogError("TLC_SMOKE stories: a história nova reutilizou o slot " + first);
            if (!kept) Debug.LogError("TLC_SMOKE stories: a primeira história mudou depois de Novo Jogo");
            if (count != 2) Debug.LogError("TLC_SMOKE stories: esperava 2 histórias, achei " + count);

            // Menu: the "Histórias" button lists one entry per story file.
            int listed = -1;
            var ui = UIManager.I;
            if (ui != null)
            {
                ui.ShowMenu(true);
                Transform menu = null, panel = null, list = null; Button open = null;
                foreach (var t in ui.GetComponentsInChildren<Transform>(true))
                    if (t.name == "Menu" && t.parent != null && t.GetComponentInChildren<Button>(true) != null) { menu = t; break; }
                if (menu != null)
                {
                    panel = menu.Find("Stories");
                    list = panel != null ? panel.Find("List") : null;
                    var b = menu.Find("Btn_Histórias");
                    open = b != null ? b.GetComponent<Button>() : null;
                }
                if (open == null || panel == null || list == null) Debug.LogError("TLC_SMOKE stories: botão ou painel Histórias ausente no menu");
                else
                {
                    if (!panel.gameObject.activeSelf) open.onClick.Invoke();
                    yield return null;
                    listed = 0;
                    int dels = 0;
                    foreach (Transform c in list)
                        if (c.GetComponent<Button>() != null) { if (c.name.StartsWith("Btn_Del")) dels++; else listed++; }
                    if (dels != listed) Debug.LogError("TLC_SMOKE stories: " + listed + " histórias e " + dels + " botões Apagar");
                    if (listed != count) Debug.LogError("TLC_SMOKE stories: o menu lista " + listed + " de " + count + " histórias");
                    open.onClick.Invoke();
                }
            }

            // Picking the first story from the list goes back to it and leaves the second on disk.
            gm.ContinueSlot(first);
            yield return Wait(1f);
            var reread = SaveSystem.ReadFile();
            bool back = SaveSystem.ActiveSlot == first && reread != null && firstData != null && reread.missionTitle == firstData.missionTitle;
            if (!back) Debug.LogError("TLC_SMOKE stories: voltar para a história " + first + " falhou (ativa=" + SaveSystem.ActiveSlot + ")");
            if (!File.Exists(SaveSystem.SlotFile(second))) Debug.LogError("TLC_SMOKE stories: a história " + second + " sumiu ao trocar de história");
            if (gm.State != GameState.Playing) Debug.LogError("TLC_SMOKE stories: o jogo não voltou ao estado Playing (" + gm.State + ")");
            Debug.Log("TLC_SMOKE stories first=" + first + " new=" + second + " files=" + count + " menu=" + listed + " firstKept=" + kept + " back=" + back
                + " max=" + SaveSystem.MaxStories + " folder=scratch");

            BackupAndLegacyCheck(first, second);
        }

        /// <summary>
        /// The start-up backup copies every story byte for byte (and keeps a first copy that is never pruned), and a story
        /// file written by an older build (no day, money, fuel or condition fields) still reads. Scratch folder only.
        /// </summary>
        static void BackupAndLegacyCheck(int first, int second)
        {
            if (SaveSystem.Folder == Application.persistentDataPath) return;
            string dir = SaveSystem.Backup();
            bool same = dir != null;
            foreach (int slot in new[] { first, second })
            {
                string src = SaveSystem.SlotFile(slot), copy = dir != null ? Path.Combine(dir, Path.GetFileName(src)) : "";
                if (!File.Exists(src) || !File.Exists(copy) || File.ReadAllText(src) != File.ReadAllText(copy)) same = false;
            }
            bool keptFirst = Directory.Exists(Path.Combine(SaveSystem.BackupFolder, "primeira-copia"));
            if (!same) Debug.LogError("TLC_SMOKE backup: a cópia de segurança não tem as histórias idênticas (" + dir + ")");
            if (!keptFirst) Debug.LogError("TLC_SMOKE backup: sem a pasta primeira-copia");

            // a version-1 file as the first save system wrote it (Chapter 3 under way)
            int free = -1;
            for (int s = SaveSystem.MaxStories; s >= 1; s--) if (!File.Exists(SaveSystem.SlotFile(s))) { free = s; break; }
            bool legacy = false;
            if (free > 0)
            {
                var now = SaveSystem.Capture();
                now.version = 1;
                string json = JsonUtility.ToJson(now, true);
                var lines = new System.Collections.Generic.List<string>();
                foreach (var l in json.Split('\n'))
                {
                    string t = l.TrimStart();
                    if (t.StartsWith("\"day\"") || t.StartsWith("\"money\"") || t.StartsWith("\"truckFuel\"") || t.StartsWith("\"truckCondition\"")) continue;
                    lines.Add(l);
                }
                string path = SaveSystem.SlotFile(free);
                File.WriteAllText(path, string.Join("\n", lines));
                var d = SaveSystem.ReadSlot(free);
                legacy = d != null && d.version == 1 && d.day == 1 && Mathf.Approximately(d.truckFuel, 100f) && d.missionIndex == now.missionIndex
                    && d.flags.Count == now.flags.Count && !string.IsNullOrEmpty(SaveSystem.Describe(d));
                // "Apagar" moves the file to apagadas/ and leaves the other stories alone
                int active = SaveSystem.ActiveSlot;
                bool gone = SaveSystem.DeleteStory(free) && !File.Exists(path)
                    && Directory.GetFiles(SaveSystem.DeletedFolder, Path.GetFileName(path), SearchOption.AllDirectories).Length > 0
                    && File.Exists(SaveSystem.SlotFile(first)) && File.Exists(SaveSystem.SlotFile(second)) && SaveSystem.ActiveSlot == active;
                if (!gone) Debug.LogError("TLC_SMOKE stories: apagar a história " + free + " falhou ou mexeu nas outras");
                if (File.Exists(path)) File.Delete(path);
                Debug.Log("TLC_SMOKE stories delete slot=" + free + " ok=" + gone);
                Debug.Log("TLC_SMOKE backup legacy slot=" + free + " mission=" + (d != null ? d.missionIndex : -9) + " flags=" + (d != null ? d.flags.Count : -1) + " ok=" + legacy);
            }
            if (!legacy) Debug.LogError("TLC_SMOKE backup: um save da versão 1 (build antigo) não foi lido");
            Debug.Log("TLC_SMOKE backup dir=" + (dir != null ? Path.GetFileName(dir) : "-") + " identical=" + same + " firstCopy=" + keptFirst + " legacy=" + legacy);
        }
    }
}
