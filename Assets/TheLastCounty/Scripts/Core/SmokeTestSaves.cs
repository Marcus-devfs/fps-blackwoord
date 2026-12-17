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
                    foreach (Transform c in list) if (c.GetComponent<Button>() != null) listed++;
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
        }
    }
}
