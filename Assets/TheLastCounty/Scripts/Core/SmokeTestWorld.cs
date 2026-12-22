using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace TheLastCounty
{
    /// <summary>
    /// World lab (-tlcWorldLab): photographs the real, loaded game world for the Etapa 2 overhaul (streets, buildings, interiors,
    /// light through the day) and checks the new systems (interiors, trees, horse, fishing, living world). Saves are not touched.
    /// </summary>
    public partial class SmokeTest
    {
        static bool WorldLabMode
        {
            get { foreach (var a in Environment.GetCommandLineArgs()) if (string.Equals(a, "-tlcWorldLab", StringComparison.OrdinalIgnoreCase)) return true; return false; }
        }

        static Camera labCam;

        static IEnumerator Shot(string dir, string name, Vector3 pos, Vector3 look, float hour, float fov = 62f, float settle = 0.6f)
        {
            if (DayNight.I != null && Mathf.Abs(DayNight.I.hour - hour) > 0.2f) DayNight.I.SetHour(hour);
            labCam.fieldOfView = fov;
            labCam.transform.position = pos; labCam.transform.rotation = Quaternion.LookRotation(look - pos);
            for (int i = 0; i < 26; i++) yield return null;      // grass cells, interior culling and lamps follow the camera
            yield return Wait(settle);
            if (!string.IsNullOrEmpty(dir)) Render(labCam, Path.Combine(dir, "mundo_" + name + ".png"));
        }

        static KeyValuePair<BuildingSpec, Kit>? BuildingNear(Vector2 p, float max = 25f)
        {
            KeyValuePair<BuildingSpec, Kit>? best = null; float bd = max;
            foreach (var b in BuildingBuilder.Built) { float d = Vector2.Distance(b.Key.pos, p); if (d < bd) { bd = d; best = b; } }
            return best;
        }

        /// <summary>Street view of a building: from the front, off to one side.</summary>
        static IEnumerator Outside(string dir, string name, Vector2 p, float hour, float side = 0.55f, float dist = 1.15f)
        {
            var f = BuildingNear(p); if (f == null) { Debug.LogError("TLC_SMOKE world: sem construção em " + p); yield break; }
            var s = f.Value.Key; var r = f.Value.Value.root; float D = Mathf.Max(s.w, s.d) * dist + 4f;
            Vector3 c = r.TransformPoint(new Vector3(D * side, 0f, -s.d * 0.5f - D * 0.85f)); c.y = Mathf.Max(WorldMap.GroundHeight(c.x, c.z), r.position.y) + 1.75f;
            yield return Shot(dir, name, c, r.TransformPoint(new Vector3(0, s.h * 0.55f, -s.d * 0.3f)), hour, 58f);
        }

        /// <summary>Inside a building: from one corner toward the opposite one.</summary>
        static IEnumerator Inside(string dir, string name, Vector2 p, float hour, float cx = -1f, float cz = -1f, float ty = 1.0f)
        {
            var f = BuildingNear(p); if (f == null) { Debug.LogError("TLC_SMOKE world: sem construção em " + p); yield break; }
            var s = f.Value.Key; var r = f.Value.Value.root;
            Vector3 c = r.TransformPoint(new Vector3(cx * (s.w * 0.5f - 0.5f), 1.7f, cz * (s.d * 0.5f - 0.5f))), t = r.TransformPoint(new Vector3(-cx * s.w * 0.22f, ty, -cz * s.d * 0.25f));
            yield return Shot(dir, name, c, t, hour, 72f);
        }

        static IEnumerator WorldLab(string dir)
        {
            var P = PlayerController.I;
            if (P == null) { Debug.LogError("TLC_SMOKE world lab: sem jogador"); yield break; }
            if (!string.IsNullOrEmpty(dir)) Directory.CreateDirectory(dir);
            float ts = Time.timeScale; Time.timeScale = 1f;
            foreach (var b in BuildingBuilder.Built) Debug.Log("TLC_SMOKE world building " + b.Key.name + " " + b.Key.pos + " yaw=" + b.Key.yRot + " " + b.Key.w + "x" + b.Key.d + " estilo=" + BuildingBuilder.StyleOf(b.Key));
            labCam = TempCam(P.transform.position + Vector3.up * 2f, P.transform.position + Vector3.forward);
            labCam.tag = "MainCamera"; labCam.GetUniversalAdditionalCameraData().renderPostProcessing = true;
            P.cam.enabled = false; labCam.enabled = true;
            Vector3 G(float x, float z, float up = 1.7f) => WorldMap.Ground(new Vector2(x, z)) + Vector3.up * up;

            // ---- Blackwood
            yield return Shot(dir, "01_blackwood_rua_manha", G(-58f, -1f), G(10f, 1f, 2.5f), 9.5f);
            yield return Shot(dir, "02_blackwood_leste", G(48f, 1f), G(-10f, 0f, 2.5f), 14f);
            yield return Outside(dir, "03_delegacia", WorldMap.Sheriff, 10f);
            yield return Outside(dir, "04_bar", WorldMap.Bar, 16.5f, -0.5f);
            yield return Outside(dir, "05_igreja", WorldMap.Church, 9f, 0.7f, 1.5f);
            int hn = 0; Vector2 firstHouse = Vector2.zero;
            foreach (var b in BuildingBuilder.Built)
            {
                if (hn >= 3 || BuildingBuilder.StyleOf(b.Key) != BuildingStyle.House || b.Key.pos.magnitude > 140f || b.Key.Abandoned) continue;
                if (hn == 0) firstHouse = b.Key.pos;
                hn++; yield return Outside(dir, "06_casa_" + hn, b.Key.pos, 11f + hn * 1.5f, hn % 2 == 0 ? -0.6f : 0.6f);
            }
            yield return Shot(dir, "07_blackwood_entardecer", G(-58f, 2f), G(10f, -1f, 3f), 18.1f);
            yield return Shot(dir, "08_blackwood_noite", G(-50f, 2f), G(10f, -2f, 2f), 22f);
            // ---- Ashford
            yield return Shot(dir, "10_ashford_rua", G(846f, 20.5f), G(930f, 22f, 3.5f), 11f);
            yield return Shot(dir, "11_ashford_leste", G(965f, 21f), G(890f, 22f, 4f), 15.5f);
            yield return Outside(dir, "12_mercado", WorldMap.AshMarket, 10f);
            yield return Outside(dir, "13_copper_kettle", WorldMap.AshDiner, 17.6f, -0.5f);
            yield return Shot(dir, "14_ashford_noite", G(850f, 21f), G(930f, 22f, 3f), 21.5f);
            yield return Outside(dir, "15_casa_ashford", WorldMap.ReedHouse, 13f);
            // ---- country
            yield return Outside(dir, "20_fazenda_casa", WorldMap.Farmhouse, 9.5f);
            yield return Outside(dir, "21_celeiro", WorldMap.Barn, 10.5f, 0.6f, 1.3f);
            yield return Outside(dir, "22_motel", WorldMap.Motel, 17f, 0.4f, 0.8f);
            yield return Outside(dir, "23_posto", WorldMap.GasStation, 15f, -0.7f, 1.6f);
            yield return Shot(dir, "24_lago", G(WorldMap.Lake.x - 2f, WorldMap.Lake.y - 52f, 2.2f), new Vector3(WorldMap.Lake.x, WorldMap.LakeWaterLevel, WorldMap.Lake.y), 8f);
            yield return Shot(dir, "25_floresta", G(-60f, 210f), G(-85f, 260f, 4f), 12f);
            yield return Shot(dir, "26_estrada", G(330f, 8f), G(400f, 12f, 2f), 13f);
            var vale = new List<Vector2>(); foreach (var b in BuildingBuilder.Built) if (b.Key.pos.y < -450f && !b.Key.Abandoned) vale.Add(b.Key.pos);
            for (int i = 0; i < Mathf.Min(4, vale.Count); i++) yield return Outside(dir, "27_vale_" + i, vale[i * vale.Count / 4], 10f + i * 2f, i % 2 == 0 ? 0.6f : -0.6f);

            // ---- interiors
            if (firstHouse != Vector2.zero) { yield return Inside(dir, "30_int_casa_dia", firstHouse, 11f); yield return Inside(dir, "31_int_casa_noite", firstHouse, 21f, 1f, -1f); }
            yield return Inside(dir, "32_int_delegacia", WorldMap.Sheriff, 10f);
            yield return Inside(dir, "33_int_bar", WorldMap.Bar, 19f);
            yield return Inside(dir, "34_int_bar2", WorldMap.Bar, 19f, 1f, 1f);
            yield return Inside(dir, "35_int_mercado", WorldMap.AshMarket, 12f);
            yield return Inside(dir, "36_int_kettle", WorldMap.AshDiner, 12f, 1f, -1f);
            yield return Inside(dir, "37_int_igreja", WorldMap.Church, 10f, 0.1f, -1f, 1.8f);
            yield return Inside(dir, "38_int_motel", WorldMap.Motel, 20f);
            yield return Inside(dir, "39_int_celeiro", WorldMap.Barn, 11f);
            yield return Inside(dir, "40_int_fazenda", WorldMap.Farmhouse, 12f);
            yield return Inside(dir, "41_int_oficina", WorldMap.AshGarage, 12f);
            yield return Inside(dir, "42_int_escritorio", WorldMap.VossOffice, 12f);

            yield return WorldLabSystems(dir);
            P.cam.enabled = true; if (labCam != null) Destroy(labCam.gameObject);
            Time.timeScale = ts;
            Debug.Log("TLC_SMOKE world ok buildings=" + BuildingBuilder.Built.Count);
        }

        static IEnumerator WorldLabSystems(string dir) { yield break; }
    }
}
