using System.Collections;
using UnityEngine;

namespace TheLastCounty
{
    /// <summary>
    /// Fase 2: the new neighbourhoods exist, stand on their foundations (no floor floating, no ground through the
    /// floor), keep off every road, and the night lights stay within the light budget near the camera.
    /// </summary>
    public partial class SmokeTest
    {
        static void ExpansionCheck()
        {
            var wb = WorldBuilder.I;
            if (wb == null) { Debug.LogError("TLC_SMOKE expansion: WorldBuilder ausente"); return; }
            var list = wb.Refs.expansion;
            int buildings = 0, grounded = 0, offRoad = 0;
            for (int ti = 0; ti < list.Count; ti++)
            {
                var t = list[ti];
                if (t == null) { Debug.LogError("TLC_SMOKE expansion: prédio destruído"); continue; }
                buildings++;
                Vector2 size = ti < wb.Refs.expansionSize.Count ? wb.Refs.expansionSize[ti] : new Vector2(8f, 8f);
                float floor = t.position.y, worstUp = -99f, worstDown = 99f;
                Vector3 fwd = t.forward, rgt = t.right;
                // corners of the walls, 0.6 m inside, in the building's own axes
                float hx = size.x * 0.5f - 0.6f, hz = size.y * 0.5f - 0.6f;
                bool road = false; string roadName = "";
                for (int i = 0; i < 9; i++)
                {
                    float sx = (i % 3) - 1, sz = (i / 3) - 1;
                    Vector3 p = t.position + rgt * hx * sx + fwd * hz * sz;
                    float g = WorldMap.GroundHeight(p.x, p.z);
                    worstUp = Mathf.Max(worstUp, g - floor);        // ground above the floor: it pokes through
                    worstDown = Mathf.Min(worstDown, g - floor);    // ground far below: the foundation floats
                    foreach (var r in WorldMap.Roads)
                        if (WorldMap.DistanceToRoad(new Vector2(p.x, p.z), r, out _) < r.width * 0.5f) { road = true; roadName = r.name; }
                }
                bool ok = worstUp < 0.12f && worstDown > -2.3f;
                if (ok) grounded++; else Debug.LogError("TLC_SMOKE expansion " + t.name + " em " + t.position.ToString("0") + " fora do chão: terreno de "
                    + worstDown.ToString("0.00") + " a " + worstUp.ToString("0.00") + " m do piso");
                if (!road) offRoad++; else Debug.LogError("TLC_SMOKE expansion " + t.name + " em " + t.position.ToString("0") + " invade a rua " + roadName);
                // anything solid of the older town inside its walls (logged, for the report)
                var hits = Physics.OverlapBox(t.position + Vector3.up * 1.4f, new Vector3(hx, 1.1f, hz), t.rotation, ~0, QueryTriggerInteraction.Ignore);
                string others = "";
                foreach (var h in hits)
                {
                    if (h.transform.IsChildOf(t) || h is TerrainCollider) continue;
                    if (others.Length < 160) others += h.name + "(" + (h.transform.parent != null ? h.transform.parent.name : "-") + ") ";
                }
                Debug.Log("TLC_SMOKE expansion " + t.name + " at=" + t.position.ToString("0") + " ground=" + worstDown.ToString("0.00") + ".." + worstUp.ToString("0.00")
                    + " offRoad=" + !road + (others.Length > 0 ? " inside=" + others : ""));
            }
            Debug.Log("TLC_SMOKE expansion buildings=" + buildings + " grounded=" + grounded + " offRoad=" + offRoad + " roadsideLights=" + wb.Refs.roadsideLights.Count);
            if (buildings < 20) Debug.LogError("TLC_SMOKE expansion: só " + buildings + " prédios novos (esperado 20)");
            foreach (var name in new[] { "Rua Maple", "Rua Oak", "Rua dos Pinheiros" })
                if (WorldMap.Roads.Find(r => r.name == name) == null) Debug.LogError("TLC_SMOKE expansion: rua " + name + " ausente");
        }

        /// <summary>At night only the lamps near the camera are lit (the rest wait their turn): the light budget.</summary>
        static IEnumerator NightLightBudgetCheck()
        {
            if (DayNight.I == null || PlayerController.I == null) yield break;
            DayNight.I.SetHour(22.5f);
            PlayerController.I.Teleport(WorldMap.Ground(new Vector2(905f, 20f), 0.1f), 90f);
            yield return GameWait(1.5f);
            int total = 0, lit = 0, farLit = 0;
            var cam = Camera.main;
            foreach (var l in Props.NightLights)
            {
                if (l == null) continue;
                total++;
                if (!l.enabled) continue;
                lit++;
                if (cam != null && (l.transform.position - cam.transform.position).magnitude > DayNight.LampLightRange + 10f) farLit++;
            }
            Debug.Log("TLC_SMOKE lights night total=" + total + " lit=" + lit + " farLit=" + farLit);
            if (lit == 0) Debug.LogError("TLC_SMOKE lights: nenhum poste aceso à noite no centro de Ashford");
            if (farLit > 0) Debug.LogError("TLC_SMOKE lights: " + farLit + " luzes acesas longe da câmera (fora do orçamento)");
            DayNight.I.SetHour(11f);
            yield return GameWait(0.5f);
        }
    }
}
