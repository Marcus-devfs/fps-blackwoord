using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace TheLastCounty
{
    /// <summary>
    /// Living County 2.0, a short check of the new pieces (no gameplay validation): the directors exist, the hideouts,
    /// homes, the pool table and the map's new roads were built, the horse model loads with its clips, a few scenes can
    /// be staged and cleared, a crime with a witness makes Harper wanted and sends the patrol, and the organisation's
    /// heat and board work. Everything it changes (money, position, wanted, heat, scenes) is put back.
    /// </summary>
    public partial class SmokeTest
    {
        static void LivingFail(string msg) => Debug.LogError("TLC_SMOKE living " + msg);

        static IEnumerator LivingCheck()
        {
            var P = PlayerController.I;
            if (P == null) yield break;
            var lc = LivingCounty.I;
            if (lc == null) { LivingFail("LivingCounty ausente"); yield break; }
            if (LawDirector.I == null) LivingFail("LawDirector ausente");
            if (PartnerDirector.I == null) LivingFail("PartnerDirector ausente");
            if (HorseDirector.I == null) LivingFail("HorseDirector ausente");
            if (PoolGame.I == null) LivingFail("mesa de sinuca não montada");
            int money0 = Economy.Money; Vector3 pos0 = P.transform.position; float yaw0 = P.transform.eulerAngles.y;
            int heat0 = Org.Heat, know0 = Org.Know;

            // ---- the map and what stands on it
            foreach (var n in new[] { "Estrada da Pedreira", "Estrada do Sítio Kessler", "Picada do Rio", "Estrada da Mata Funda" })
                if (WorldMap.Roads.Find(r => r.name == n) == null) LivingFail("estrada ausente: " + n);
            foreach (var h in Hideouts.Defs)
            {
                float dy = h.world.y - WorldMap.GroundHeight(h.world.x, h.world.z);
                Debug.Log("TLC_SMOKE living hideout " + h.id + " at=" + h.world.ToString("0") + " spots=" + h.spots.Count + " dy=" + dy.ToString("0.00"));
                if (h.spots.Count == 0) LivingFail("esconderijo " + h.id + " sem pontos de guarda (não montado?)");
            }
            int homes = 0;
            foreach (var h in LcHomes.Defs) { Debug.Log("TLC_SMOKE living home " + h.id + " built=" + (h.bedGo != null) + " at=" + h.anchor.ToString("0")); if (h.bedGo != null) homes++; }
            if (homes < 2) LivingFail("só " + homes + " casas à venda montadas");

            // ---- the horse model
            var hm = FaunaModel.Get("horse2");
            if (hm == null) LivingFail("modelo do cavalo não carregou");
            else
            {
                Debug.Log("TLC_SMOKE living horse bones=" + hm.boneNames.Length + " clips=" + string.Join(",", new List<string>(hm.clips.Keys)));
                foreach (var c in new[] { "idle", "walk", "trot", "gallop", "graze", "rear" }) if (!hm.clips.ContainsKey(c)) LivingFail("cavalo sem clipe " + c);
            }

            // ---- scenes on Route 9, between the towns
            var r9 = WorldMap.Roads[0];
            Vector2 mid = r9.pts[r9.pts.Length / 2];
            P.Teleport(WorldMap.Ground(mid, 0.1f), 90f);
            yield return GameWait(0.5f);
            int staged = 0;
            foreach (var k in new[] { LcKind.AmeacaMorador, LcKind.Pedagio, LcKind.Ferido, LcKind.RouboVeiculo })
            {
                bool ok = lc.Stage(k, true);
                Debug.Log("TLC_SMOKE living stage " + k + " → " + ok + (ok ? " at=" + lc.Scenes[lc.Scenes.Count - 1].pos.ToString("0") : ""));
                if (ok) staged++;
                yield return GameWait(0.3f);
            }
            if (staged == 0) LivingFail("nenhuma cena pôde ser montada na Rota 9");
            yield return GameWait(1f);
            int actors = LcActor.All.Count;
            lc.ClearAll();
            yield return GameWait(0.3f);
            Debug.Log("TLC_SMOKE living actors=" + actors + " after_clear=" + LcActor.All.Count + " scenes=" + lc.Scenes.Count);
            if (lc.Scenes.Count != 0) LivingFail("cenas não foram limpas");

            // ---- a crime with a witness
            var law = LawDirector.I;
            if (law != null)
            {
                Vector3 at = WorldMap.Ground(WorldMap.AshTown + new Vector2(-30f, -4f), 0.1f);
                P.Teleport(at, 90f);
                yield return GameWait(0.5f);
                var w = NpcCharacter.Create(lc.transform, at + P.transform.forward * 6f, 270f, "Testemunha", Color.grey, Color.black, new Color(0.8f, 0.6f, 0.5f), false, false);
                yield return GameWait(0.3f);
                law.Commit(Crime.Agressao, at, 45f);
                yield return GameWait(1.5f);
                Debug.Log("TLC_SMOKE living law wanted=" + law.Wanted + " identified=" + law.Identified + " unit=" + (law.Unit != null));
                if (law.Wanted < 2) LivingFail("crime com testemunha não deixou a Harper procurada (" + law.Wanted + ")");
                if (law.Unit == null) LivingFail("nenhuma viatura despachada");
                law.Unit?.Dismiss();
                law.Clear(null);
                if (w != null) Object.Destroy(w.gameObject);
            }

            // ---- the organisation
            Org.Harm(10, P.transform.position, "smoke");
            if (Org.Heat < heat0 + 10) LivingFail("Org.Harm não aumentou o calor");
            Org.Reveal(1);
            if (!P.Inv.Docs.Contains(Org.BoardDoc)) LivingFail("quadro da organização não foi para os documentos");
            LC.SetCount(Org.HeatKey, heat0); LC.SetCount(Org.KnowKey, know0);

            Economy.Money = money0;
            P.Teleport(pos0, yaw0);
            yield return GameWait(0.5f);
            Debug.Log("TLC_SMOKE living done");
        }
    }
}
