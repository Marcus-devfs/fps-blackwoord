using System;
using System.Collections.Generic;
using UnityEngine;

namespace TheLastCounty
{
    public class HomeDef
    {
        public string id, name, building, area; public int price;
        public Vector3 anchor;                 // world position (approximate until built)
        public Vector3 bed, chest, sign, save; public float bedRot;
        public Transform root; public GameObject bedGo, post, label;
        public bool Owned => GameEvents.Has("casa_" + id);
    }

    /// <summary>
    /// Living County 2.0: three places Harper can buy, in buildings that already exist (nothing is rebuilt): the empty
    /// house Nº 41 in the valley, the forest ranger's cabin in the Blackwood hills, and room 5 of the Motel Pinheiral in
    /// Ashford. A sign by the door sells it; once hers, the bed lets her sleep, a chest keeps ammo, medkits and money
    /// (each home its own), and a table lets her save. Owned homes are flags (casa_ID), the chest is counters
    /// (casa_ID_bau_*): an old save simply owns none. Changing clothes is not supported (Harper has one outfit).
    /// </summary>
    public static class LcHomes
    {
        public static readonly List<HomeDef> Defs = new List<HomeDef>
        {
            new HomeDef { id = "oeste", name = "Casa Nº 41 (vale)", area = "vale", price = 900, anchor = new Vector3(-30f, 0f, -985f),
                          bed = new Vector3(-3.9f, 0f, 3.2f), bedRot = 0f, chest = new Vector3(-2.45f, 0f, 3.95f), save = new Vector3(-2.45f, 0f, 2.6f), sign = new Vector3(2.4f, 0f, -7.6f) },
            new HomeDef { id = "cabana", name = "Cabana do guarda-florestal", area = "morros de Blackwood", price = 450, anchor = new Vector3(420f, 0f, 290f), building = "CabanaGuarda",
                          bed = new Vector3(-1.6f, 0f, 1.3f), bedRot = 90f, chest = new Vector3(0.05f, 0f, 1.85f), save = new Vector3(1.3f, 0f, 1.1f), sign = new Vector3(1.8f, 0f, -4.7f) },
            new HomeDef { id = "motel5", name = "Motel Pinheiral, quarto 5", area = "Ashford", price = 300, anchor = new Vector3(1049f, 0f, 6f), building = "Quartos — Motel Pinheiral",
                          bed = new Vector3(9.9f, 0f, 1.9f), bedRot = 0f, chest = new Vector3(10.75f, 0f, -2.7f), save = new Vector3(7.8f, 0f, 2.6f), sign = new Vector3(9.8f, 0f, -6.3f) },
        };

        public static int OwnedCount { get { int n = 0; foreach (var h in Defs) if (h.Owned) n++; return n; } }

        static readonly (string key, string label)[] Goods =
        {
            ("ammo", "balas de pistola"), ("shells", "cartuchos"), ("rifle", "balas de rifle"), ("medkits", "kits médicos"), ("money", "dinheiro"),
        };

        public static void Build(Transform parent)
        {
            var oeste = WorldMap.PoiById("casa_oeste");
            if (oeste != null) { Defs[0].building = oeste.name; Defs[0].anchor = LC.G(oeste.Local(0f, 0f)); }
            int built = 0;
            foreach (var h in Defs)
            {
                try { if (Place(h, parent)) built++; }
                catch (Exception e) { Debug.LogError("[Casas] " + h.id + ": " + e); }
            }
            Debug.Log("[Casas] " + built + "/" + Defs.Count + " imóveis à venda");
        }

        static Transform FindBuilding(string name, Vector3 near)
        {
            if (string.IsNullOrEmpty(name)) return null;
            var go = GameObject.Find(name);
            if (go != null && LC.Flat(go.transform.position, near) < 30f) return go.transform;
            return null;
        }

        static Vector3 Floor(Transform r, Vector3 local)
        {
            Vector3 top = r.TransformPoint(local + Vector3.up * 1.4f);
            if (Physics.Raycast(top, Vector3.down, out var hit, 3f, LC.SightMask, QueryTriggerInteraction.Ignore)) return hit.point;
            return r.TransformPoint(local);
        }

        static bool Place(HomeDef h, Transform parent)
        {
            Physics.SyncTransforms();
            var r = FindBuilding(h.building, h.anchor);
            if (r == null) { Debug.LogWarning("[Casas] prédio não encontrado: " + h.building); return false; }
            h.root = r; h.anchor = r.TransformPoint(h.bed);
            float yaw = r.eulerAngles.y;

            // the sign by the drive
            Vector3 sp = LC.G(LC.V2(r.TransformPoint(h.sign)));
            var post = Props.Standalone("Placa_" + h.id, parent, LC.V2(sp), yaw + 180f);
            post.Box(WM.Plank, new Vector3(0f, 0.6f, 0f), new Vector3(0.1f, 1.2f, 0.1f));
            post.Box(WM.Plank, new Vector3(0f, 1.25f, 0f), new Vector3(0.9f, 0.55f, 0.04f), false);
            post.Finish();
            var label = Props.SignText(parent, post.World(new Vector3(0f, 1.25f, -0.03f)), post.root.rotation, "À VENDA  " + Economy.Fmt(h.price), 0.85f, 0.45f, 26, new Color(0.15f, 0.12f, 0.1f), null);
            var buy = new GameObject("Comprar_" + h.id);
            buy.transform.SetParent(post.root, false); buy.transform.localPosition = new Vector3(0f, 1f, 0f);
            var ai = buy.AddComponent<ActionInteractable>();
            ai.promptFunc = () => h.Owned ? "" : "Comprar " + h.name + " (" + Economy.Fmt(h.price) + ")";
            ai.condition = () => !h.Owned;
            ai.action = () => Offer(h, post.root.gameObject, label);
            ai.EnsureTrigger(new Vector3(1.4f, 2f, 1.4f));
            h.post = post.root.gameObject; h.label = label;
            if (h.Owned) { post.root.gameObject.SetActive(false); if (label != null) label.SetActive(false); }

            // the bed (the building's own), sleep only once it is hers
            var bed = new GameObject("CamaPropria_" + h.id);
            bed.transform.SetParent(r, false);
            bed.transform.localPosition = h.bed; bed.transform.localRotation = Quaternion.Euler(0f, h.bedRot, 0f);
            var bi = bed.AddComponent<BedInteractable>(); bi.where = "em casa (" + h.name + ")";
            bi.EnsureTrigger(new Vector3(1.3f, 0.9f, 2.0f), new Vector3(0, 0.45f, 0));
            h.bedGo = bed; bed.SetActive(h.Owned);

            // the chest
            Vector3 cp = Floor(r, h.chest);
            var ck = new Kit("Bau_" + h.id, parent, cp, yaw);
            ck.surface = Surface.Wood;
            ck.Box(WM.Plank, new Vector3(0f, 0.24f, 0f), new Vector3(0.85f, 0.48f, 0.48f));
            ck.Box(WM.RustMetal, new Vector3(0f, 0.49f, 0f), new Vector3(0.88f, 0.04f, 0.5f), false);
            ck.Box(WM.Black, new Vector3(0f, 0.32f, -0.245f), new Vector3(0.12f, 0.12f, 0.02f), false);
            ck.Finish();
            var chestGo = ck.root.gameObject;
            var ci = new GameObject("AbrirBau"); ci.transform.SetParent(ck.root, false); ci.transform.localPosition = new Vector3(0f, 0.45f, 0f);
            var cai = ci.AddComponent<ActionInteractable>();
            cai.promptFunc = () => h.Owned ? "Baú (guardar e pegar)" : "Baú trancado";
            cai.condition = () => h.Owned; cai.failMessage = "O baú é de quem comprar a casa.";
            cai.action = () => Chest(h);
            cai.EnsureTrigger(new Vector3(1f, 0.8f, 0.8f));

            // the table: save here
            var sv = new GameObject("Salvar_" + h.id);
            sv.transform.SetParent(r, false);
            sv.transform.position = Floor(r, h.save) + Vector3.up * 0.8f;
            var sai = sv.AddComponent<ActionInteractable>();
            sai.promptFunc = () => h.Owned ? "Salvar o jogo (" + h.name + ")" : "";
            sai.condition = () => h.Owned;
            sai.action = () => { SaveSystem.SaveNow(true); LC.Note("Jogo salvo em " + h.name + "."); };
            sai.EnsureTrigger(new Vector3(0.9f, 0.6f, 0.9f));
            return true;
        }

        static void Offer(HomeDef h, GameObject post, GameObject label)
        {
            LC.Choose(h.name, "Uma placa de madeira pregada num poste: À VENDA. Um telefone escrito a caneta, e embaixo, menor: \"Aceito à vista. Chave com o dono do armazém.\"\n\n" +
                      "<b>Preço:</b> " + Economy.Fmt(h.price) + "   ·   <b>Saldo:</b> " + Economy.Fmt(Economy.Money) + "\n\n" +
                      "<size=18><color=#9a9284>Sendo sua: cama para dormir (a partir das 18:00), baú para guardar munição, kits e dinheiro, e uma mesa onde salvar o jogo. Trocar de roupa não é possível.</color></size>",
                ("Comprar (" + Economy.Fmt(h.price) + ")", () =>
                {
                    if (!Economy.Spend(h.price, "compra: " + h.name)) { UIManager.I?.Notify("Dinheiro insuficiente: faltam " + Economy.Fmt(h.price - Economy.Money) + "."); return; }
                    GameEvents.SetFlag("casa_" + h.id);
                    post.SetActive(false); if (label != null) label.SetActive(false);
                    if (h.bedGo != null) h.bedGo.SetActive(true);
                    AudioManager.I?.Sting(SoundBank.I?.StingComplete);
                    LC.Note(h.name + " agora é sua.");
                    LC.Think("Um lugar meu no condado. Quem diria.", 3f);
                    SaveSystem.RequestAutosave();
                }),
                ("Agora não", () => { }));
        }

        /// <summary>After a load: shows what the save says the player owns.</summary>
        public static void Refresh()
        {
            foreach (var h in Defs)
            {
                bool o = h.Owned;
                if (h.bedGo != null && h.bedGo.activeSelf != o) h.bedGo.SetActive(o);
                if (h.post != null && h.post.activeSelf == o) h.post.SetActive(!o);
                if (h.label != null && h.label.activeSelf == o) h.label.SetActive(!o);
            }
        }

        static int Have(string key)
        {
            var inv = LC.P.Inv;
            switch (key)
            {
                case "ammo": return inv.AmmoReserve;
                case "shells": return inv.Shells;
                case "rifle": return inv.RifleRounds;
                case "medkits": return inv.Medkits;
                default: return Economy.Money;
            }
        }

        static void Move(string key, int delta)
        {
            var inv = LC.P.Inv;
            switch (key)
            {
                case "ammo": inv.AmmoReserve += delta; break;
                case "shells": inv.Shells += delta; break;
                case "rifle": inv.RifleRounds += delta; break;
                case "medkits": inv.Medkits += delta; break;
                default: if (delta > 0) Economy.Earn(delta, "baú"); else Economy.Spend(-delta, "guardado no baú"); break;
            }
        }

        public static int Stored(HomeDef h, string key) => GameEvents.Count("casa_" + h.id + "_bau_" + key);

        public static void Chest(HomeDef h)
        {
            UIManager.I?.ShowShop("Baú — " + h.name, () =>
            {
                var sb = new System.Text.StringBuilder("<b>No baú:</b>\n");
                foreach (var g in Goods) sb.Append("· ").Append(g.label).Append(": ").Append(g.key == "money" ? Economy.Fmt(Stored(h, g.key)) : Stored(h, g.key).ToString()).Append('\n');
                sb.Append("\n<size=18><color=#9a9284>Cada casa tem o seu baú. O que fica aqui é salvo com o jogo.</color></size>");
                return sb.ToString();
            }, () =>
            {
                var l = new List<ShopEntry>();
                foreach (var g in Goods)
                {
                    var gg = g; string k = "casa_" + h.id + "_bau_" + g.key;
                    int have = Have(g.key), stored = GameEvents.Count(k);
                    int putN = g.key == "money" ? Mathf.Min(have, 100) : have;
                    l.Add(new ShopEntry { label = "Guardar " + (g.key == "money" ? Economy.Fmt(putN) : putN + " " + g.label), enabled = putN > 0, buy = () => { int n = gg.key == "money" ? Mathf.Min(Have(gg.key), 100) : Have(gg.key); if (n <= 0) return; Move(gg.key, -n); GameEvents.Add(k, n); SaveSystem.RequestAutosave(); } });
                    l.Add(new ShopEntry { label = "Pegar " + (g.key == "money" ? Economy.Fmt(stored) : stored + " " + g.label), enabled = stored > 0, buy = () => { int n = GameEvents.Count(k); if (n <= 0) return; GameEvents.Add(k, -n); Move(gg.key, n); SaveSystem.RequestAutosave(); } });
                }
                return l;
            });
        }
    }
}
