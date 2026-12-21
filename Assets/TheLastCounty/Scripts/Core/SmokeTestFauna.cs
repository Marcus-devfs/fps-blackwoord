using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace TheLastCounty
{
    /// <summary>
    /// Mundo Livre, a short check of the new pieces: both animal models load with their clips, a deer and a wolf are
    /// put on the ground and walk on it, a shot kills them, the carcass fills the bag, a counter buys what it gave,
    /// and the discovery places stand on the ground. Everything it changes (animals, bag, money, position) is put back.
    /// </summary>
    public partial class SmokeTest
    {
        static void FaunaFail(string msg) => Debug.LogError("TLC_SMOKE fauna " + msg);

        static IEnumerator FaunaCheck()
        {
            var P = PlayerController.I; var fd = FaunaDirector.I;
            if (P == null) yield break;
            if (fd == null) { FaunaFail("FaunaDirector ausente"); yield break; }
            int money0 = Economy.Money;
            Vector3 pos0 = P.transform.position;

            // ---- models
            foreach (var id in new[] { "deer", "wolf" })
            {
                var m = FaunaModel.Get(id);
                if (m == null) { FaunaFail("modelo " + id + " não carregou"); continue; }
                Debug.Log("TLC_SMOKE fauna model " + id + " bones=" + m.boneNames.Length + " verts=" + m.mesh.vertexCount + " clips=" + string.Join(",", new List<string>(m.clips.Keys)) + " height=" + m.height.ToString("0.00"));
                foreach (var c in new[] { "idle", "walk", "run", "die" }) if (!m.clips.ContainsKey(c)) FaunaFail(id + " sem clipe " + c);
                // the fur texture is on (a white animal means the texture or its shader variant is missing)
                var tex = m.mats != null && m.mats.Length > 0 && m.mats[0] != null ? m.mats[0].GetTexture("_BaseMap") : null;
                bool keys = m.mats != null && m.mats.Length > 0 && m.mats[0] != null && m.mats[0].IsKeywordEnabled("_METALLICSPECGLOSSMAP") && m.mats[0].IsKeywordEnabled("_NORMALMAP");
                Debug.Log("TLC_SMOKE fauna tex " + id + " basemap=" + (tex != null ? tex.name : "null") + " keywords=" + keys);
                if (tex == null || tex == Texture2D.whiteTexture) FaunaFail(id + " sem textura de pelagem");
                if (!keys) FaunaFail(id + " material sem as keywords do template (variante removida do build)");
            }

            // ---- discoveries on the ground
            foreach (var s in Discoveries.Sites)
            {
                float dy = s.pos.y - WorldMap.GroundHeight(s.pos.x, s.pos.z);
                Debug.Log("TLC_SMOKE fauna site " + s.id + " at=" + s.pos.ToString("0") + " dy=" + dy.ToString("0.00"));
                if (Mathf.Abs(dy) > 0.5f) FaunaFail("descoberta " + s.id + " fora do chão (dy " + dy.ToString("0.00") + ")");
            }
            if (Discoveries.Sites.Count < 3) FaunaFail("só " + Discoveries.Sites.Count + " descobertas montadas");

            // ---- a deer and a wolf on Ashford's main street (flat, open)
            FaunaDirector.AllowInSmoke = true;
            Vector3 stand = WorldMap.Ground(WorldMap.AshTown + new Vector2(-30f, -4f), 0.1f);
            P.Teleport(stand, 90f);
            yield return GameWait(0.5f);
            var deer = fd.SpawnGroup(null, WorldMap.Ground(WorldMap.AshTown + new Vector2(-10f, -4f)), 1, false, Species.Deer);
            var wolf = fd.SpawnGroup(null, WorldMap.Ground(WorldMap.AshTown + new Vector2(-48f, -4f)), 1, false, Species.Wolf);
            if (deer.Count != 1 || wolf.Count != 1) { FaunaFail("não foi possível pôr os animais (cervo " + deer.Count + ", lobo " + wolf.Count + ")"); FaunaDirector.AllowInSmoke = false; yield break; }
            var d = deer[0]; var w = wolf[0];
            Vector3 d0 = d.transform.position;
            yield return GameWait(3f);
            foreach (var a in new[] { d, w })
            {
                if (a == null) { FaunaFail("animal sumiu durante o teste"); continue; }
                Vector3 q = a.transform.position;
                float dy = q.y - WorldMap.GroundHeight(q.x, q.z);
                Debug.Log("TLC_SMOKE fauna " + a.species + " state=" + a.State + " clip=" + a.rig.Current + " dy=" + dy.ToString("0.00") + " moved=" + (a == d ? Vector3.Distance(q, d0).ToString("0.0") : "-"));
                if (Mathf.Abs(dy) > 0.25f) FaunaFail(a.species + " flutuando/afundado (dy " + dy.ToString("0.00") + ")");
                if (string.IsNullOrEmpty(a.rig.Current)) FaunaFail(a.species + " sem animação");
            }

            // ---- hunt: kill, take, sell
            int ven0 = Needs.Count(Food.Venison.id), hide0 = Needs.Count(Food.DeerHide.id);
            int wm0 = Needs.Count(Food.WolfMeat.id), pelt0 = Needs.Count(Food.WolfPelt.id);
            foreach (var a in new[] { d, w })
            {
                if (a == null) continue;
                a.TakeDamage(new DamageInfo { amount = 999f, point = a.transform.position + Vector3.up, direction = P.transform.forward, source = P.gameObject });
            }
            yield return GameWait(1.5f);
            foreach (var a in new[] { d, w })
            {
                if (a == null) continue;
                var c = a.GetComponent<Carcass>();
                if (!a.Dead || c == null || !c.CanInteract) { FaunaFail(a.species + " não virou carcaça (morto=" + a.Dead + ")"); continue; }
                c.Interact(P);
            }
            int gotVen = Needs.Count(Food.Venison.id) - ven0, gotHide = Needs.Count(Food.DeerHide.id) - hide0;
            int gotWm = Needs.Count(Food.WolfMeat.id) - wm0, gotPelt = Needs.Count(Food.WolfPelt.id) - pelt0;
            Debug.Log("TLC_SMOKE fauna carcass deer meat=" + gotVen + " hide=" + gotHide + " wolf meat=" + gotWm + " pelt=" + gotPelt);
            if (gotVen != 2 || gotHide != 1 || gotWm != 1 || gotPelt != 1) FaunaFail("carcaças deram carne/couro errados");
            int before = Economy.Money;
            bool sold = Shops.Sell(Food.Venison, gotVen) & Shops.Sell(Food.DeerHide, gotHide) & Shops.Sell(Food.WolfMeat, gotWm) & Shops.Sell(Food.WolfPelt, gotPelt);
            int expect = gotVen * Food.Venison.sell + gotHide * Food.DeerHide.sell + gotWm * Food.WolfMeat.sell + gotPelt * Food.WolfPelt.sell;
            Debug.Log("TLC_SMOKE fauna sell ok=" + sold + " +" + (Economy.Money - before) + " (esperado " + expect + ")");
            if (!sold || Economy.Money - before != expect) FaunaFail("venda: +" + (Economy.Money - before) + " de " + expect);
            var lane = Places.Get(PlacesContent.MercadoLane);
            if (lane == null || lane.buys == null || lane.buys.Length == 0) FaunaFail("Mercado Lane não compra caça");
            // the hides never show up in the food picker
            Needs.Add(Food.DeerHide.id);
            foreach (var e in Needs.PickerEntries()) if (e.label.StartsWith(Food.DeerHide.name)) FaunaFail("couro aparece no seletor de comida");
            Needs.Remove(Food.DeerHide.id);

            // ---- map and the sheriff's notebook
            var mm = Minimap.I;
            for (int i = 0; i < 300 && mm != null && !mm.Ready; i++) yield return null;
            if (mm == null || !mm.Ready || mm.Tex == null) FaunaFail("minimapa não ficou pronto");
            else
            {
                Color Px(Vector2 w) { var uv = Minimap.UV(new Vector3(w.x, 0f, w.y)); return mm.Tex.GetPixel(Mathf.FloorToInt(uv.x * mm.Tex.width), Mathf.FloorToInt(uv.y * mm.Tex.height)); }
                Color road = Px(new Vector2(-200f, -5f)), woods = Px(new Vector2(-300f, 330f)), lake = Px(WorldMap.Lake);
                float lr = road.grayscale, lw = woods.grayscale;
                Debug.Log("TLC_SMOKE map ready road=" + lr.ToString("0.00") + " woods=" + lw.ToString("0.00") + " lake=" + lake + " dots=" + mm.transform.GetComponentsInChildren<UnityEngine.UI.Image>(true).Length);
                if (lr < lw + 0.2f) FaunaFail("minimapa: a Rota 9 não aparece mais clara que a mata");
                if (!(lake.b > lake.r)) FaunaFail("minimapa: o lago não está azul");
                mm.SetBig(true); yield return null;
                if (!mm.BigOpen) FaunaFail("mapa grande não abriu");
                mm.SetBig(false);
            }
            var guide = StoryContent.Doc(CountyGuide.DocId);
            int pages = guide != null ? guide.body.Split('\f').Length : 0;
            Debug.Log("TLC_SMOKE guide pages=" + pages + " chars=" + (guide != null ? guide.body.Length : 0));
            if (guide == null || pages < 5) FaunaFail("caderno da xerife ausente ou incompleto (" + pages + " páginas)");
            else if (guide.body.Contains("uns 0 metros")) FaunaFail("caderno com distância zero");

            // ---- put it all back
            foreach (var a in new List<Animal>(fd.Animals)) fd.Remove(a);
            FaunaDirector.AllowInSmoke = false;
            Economy.Money = money0;
            P.Teleport(pos0, 90f);
            yield return GameWait(0.3f);
        }
    }
}
