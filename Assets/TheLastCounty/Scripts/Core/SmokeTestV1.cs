using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace TheLastCounty
{
    /// <summary>
    /// World lab, 1.0 parts: "casas" (no building has the ground above its floor), "cabana" (Silas Crane's cabin photographed and walked
    /// into) and "sombras" (how much a still picture changes from one frame to the next, measured in the pixels).
    /// </summary>
    public partial class SmokeTest
    {
        /// <summary>The terrain under every floor and porch, on a half-metre grid: above the boards it comes up into the room.</summary>
        static void FloorAudit()
        {
            int bad = 0, n = 0;
            foreach (var b in BuildingBuilder.Built)
            {
                var s = b.Key; var r = b.Value.root; float top = -99f, low = 99f; Vector3 at = Vector3.zero; n++;
                for (float x = -s.w * 0.5f; x <= s.w * 0.5f + 0.01f; x += 0.5f) for (float z = -s.d * 0.5f - (s.porch ? s.porchDepth : 0f); z <= s.d * 0.5f + 0.01f; z += 0.5f)
                    {
                        Vector3 p = r.TransformPoint(new Vector3(x, 0f, z)); float dy = WorldMap.GroundHeight(p.x, p.z) - p.y; if (dy > top) { top = dy; at = new Vector3(x, 0f, z); } low = Mathf.Min(low, dy);
                    }
                bool over = top > 0.01f, air = low < -1.9f;   // the closed foundation reaches further down than this
                if (over || air) { bad++; Debug.LogError("TLC_SMOKE piso " + s.name + " " + s.pos + ": terreno de " + low.ToString("0.00") + " a " + top.ToString("0.00") + " m do piso, em " + at); }
            }
            Debug.Log("TLC_SMOKE piso construções=" + n + " com terreno no piso=" + bad);
        }

        /// <summary>Walks the player's own body from in front of the steps through the door to the middle of the room.</summary>
        static IEnumerator WalkIn(PlayerController P, BuildingSpec s, Transform r, float doorX)
        {
            var cc = P.GetComponent<CharacterController>();
            foreach (var d in FindObjectsByType<DoorInteractable>(FindObjectsSortMode.None)) if ((d.transform.position - r.TransformPoint(new Vector3(doorX, 1f, -s.d * 0.5f))).sqrMagnitude < 4f && !d.isOpen) d.SetOpen(true);
            Vector3 from = r.TransformPoint(new Vector3(doorX, 0f, -s.d * 0.5f - (s.porch ? s.porchDepth : 0f) - 3f)); from.y = WorldMap.GroundHeight(from.x, from.z) + 0.1f;
            P.Teleport(from, r.eulerAngles.y); yield return GameWait(1.2f);
            Vector3[] way = { r.TransformPoint(new Vector3(doorX, 0f, -s.d * 0.5f - 0.6f)), r.TransformPoint(new Vector3(doorX, 0f, -s.d * 0.5f + 1.6f)), r.TransformPoint(new Vector3(0f, 0f, 0.4f)) };
            foreach (var w in way) for (int i = 0; i < 260 && Flat(w - P.transform.position).magnitude > 0.3f; i++) { cc.Move(Flat(w - P.transform.position).normalized * 0.05f + Vector3.down * 0.06f); if (i % 8 == 0) yield return null; }
            Vector3 l = r.InverseTransformPoint(P.transform.position); bool ok = Mathf.Abs(l.y) < 0.2f && l.z > -s.d * 0.5f + 1f;
            if (ok) Debug.Log("TLC_SMOKE entrar " + s.name + " ok em " + l); else Debug.LogError("TLC_SMOKE entrar " + s.name + ": parou em " + l);
        }

        static Vector3 Flat(Vector3 v) { v.y = 0f; return v; }

        static IEnumerator CabinLab(PlayerController P, string dir)
        {
            var f = BuildingNear(WorldMap.Cabin, 6f); if (f == null) { Debug.LogError("TLC_SMOKE cabana ausente"); yield break; } var s = f.Value.Key; var r = f.Value.Value.root;
            yield return WalkIn(P, s, r, -1.5f);
            P.Teleport(WorldMap.Ground(WorldMap.Cabin + new Vector2(30f, -30f)) + Vector3.up * 0.1f, 0f); P.cam.enabled = false; labCam.tag = "MainCamera"; labCam.enabled = true;
            Vector3 L(float x, float y, float z) { var p = r.TransformPoint(new Vector3(x, y, z)); return p; }
            Vector3 Out(float x, float z, float up = 1.7f) { var p = L(x, 0f, z); p.y = WorldMap.GroundHeight(p.x, p.z) + up; return p; }
            yield return Shot(dir, "v1_cabana_frente", Out(5f, -14f), L(0f, 1.4f, -2f), 11f);
            yield return Shot(dir, "v1_cabana_lado", Out(-14f, -6f), L(0f, 1.3f, 0f), 15f);
            yield return Shot(dir, "v1_cabana_fundos", Out(9f, 12f), L(0f, 1.3f, 0f), 15f);
            yield return Shot(dir, "v1_cabana_entrada", Out(-1.5f, -9f), L(-1.5f, 1f, -4f), 11f);
            yield return Shot(dir, "v1_cabana_dentro_porta", L(-1.5f, 1.65f, -3.5f), L(0.6f, 0.9f, 3f), 11f, 74f);
            yield return Shot(dir, "v1_cabana_dentro_fundo", L(3.9f, 1.65f, 3.2f), L(-2f, 0.8f, -2.5f), 15f, 74f);
            yield return Shot(dir, "v1_cabana_dentro_noite", L(-3.9f, 1.65f, -3.3f), L(2f, 0.9f, 2.5f), 21.5f, 74f);
            Vector3 c = WorldMap.Ground(WorldMap.ClearingCamp); yield return Shot(dir, "v1_clareira_dia", WorldMap.Ground(WorldMap.ClearingCamp + new Vector2(8f, -9f)) + Vector3.up * 1.7f, c + Vector3.up * 1f, 14f);
            yield return Shot(dir, "v1_clareira_noite", WorldMap.Ground(WorldMap.ClearingCamp + new Vector2(8f, -9f)) + Vector3.up * 1.7f, c + Vector3.up * 1f, 22f);
            P.cam.enabled = true; labCam.enabled = false; labCam.tag = "Untagged";
        }

        /// <summary>Eight pictures in a row of a world that stands still: whatever changes is flicker.</summary>
        static IEnumerator Flicker(string label, float hourStep = 0f)
        {
            const int W = 800, H = 450, N = 8; var rt = new RenderTexture(W, H, 24, RenderTextureFormat.ARGB32); var tex = new Texture2D(W, H, TextureFormat.RGB24, false);
            var min = new float[W * H]; var max = new float[W * H]; var sum = new double[N]; float[] last = null; double step = 0;
            for (int i = 0; i < N; i++)
            {
                if (hourStep > 0f) { DayNight.I.hour += hourStep; DayNight.I.Apply(); }
                yield return null;
                var old = labCam.targetTexture; labCam.targetTexture = rt; labCam.Render(); labCam.targetTexture = old;
                var act = RenderTexture.active; RenderTexture.active = rt; tex.ReadPixels(new Rect(0, 0, W, H), 0, 0); RenderTexture.active = act;
                var px = tex.GetPixels32(); var now = new float[px.Length];
                for (int k = 0; k < px.Length; k++) { float v = px[k].r * 0.3f + px[k].g * 0.59f + px[k].b * 0.11f; now[k] = v; if (i == 0) min[k] = max[k] = v; else { if (v < min[k]) min[k] = v; if (v > max[k]) max[k] = v; } if (last != null) step += Mathf.Abs(v - last[k]); }
                last = now;
            }
            var range = new float[W * H]; int seen = 0, strong = 0; for (int k = 0; k < range.Length; k++) { range[k] = max[k] - min[k]; if (range[k] >= 3f) seen++; if (range[k] >= 8f) strong++; }
            Array.Sort(range);
            Debug.Log("TLC_SMOKE tremor " + label + ": média entre quadros=" + (step / (N - 1) / range.Length).ToString("0.000") + " de 255, pixels que mudam (3 ou mais)=" + (100f * seen / range.Length).ToString("0.00") + "%, fortes (8 ou mais)=" + (100f * strong / range.Length).ToString("0.00") + "%, p99=" + range[(int)(range.Length * 0.99f)].ToString("0.0"));
            Destroy(rt); Destroy(tex);
        }

        static IEnumerator ShadowLab(PlayerController P, string dir)
        {
            P.cam.enabled = false; labCam.tag = "MainCamera"; labCam.enabled = true; int q = GraphicsQuality.Level; GraphicsQuality.Apply(GraphicsQuality.Medium);
            Vector2 house = Vector2.zero; foreach (var b in BuildingBuilder.Built) if (BuildingBuilder.StyleOf(b.Key) == BuildingStyle.House && b.Key.pos.magnitude <= 140f && !b.Key.Abandoned) { house = b.Key.pos; break; }
            Vector3 G(float x, float z, float up = 1.7f) => WorldMap.Ground(new Vector2(x, z)) + Vector3.up * up;
            var views = new (string n, Func<IEnumerator> go, float h)[]
            {
                ("casa", () => Inside(dir, "v1_sombra_casa", house, 15f), 15f), ("mercearia", () => Inside(dir, "v1_sombra_mercado", WorldMap.AshMarket, 12f), 12f),
                ("delegacia", () => Inside(dir, "v1_sombra_delegacia", WorldMap.Sheriff, 10f), 10f), ("rua", () => Shot(dir, "v1_sombra_rua", G(-58f, -1f), G(10f, 1f, 2.5f), 15.5f), 15.5f),
            };
            foreach (var v in views)
            {
                Time.timeScale = 1f; yield return v.go(); for (int i = 0; i < 40; i++) yield return null; Time.timeScale = 0f; yield return null;
                yield return Flicker(v.n + " parado");
                GraphicsQuality.SetAmbientOcclusion(false); yield return Flicker(v.n + " sem oclusão"); GraphicsQuality.SetAmbientOcclusion(true);
                // the sun of 1/60 s per picture, turning on every frame (as it was) and in steps
                float hour = DayNight.I.hour, dt = 1f / 60f / DayNight.I.SecondsPerHour, st = DayNight.SunStep;
                GraphicsQuality.SetAmbientOcclusion(false);
                DayNight.SunStep = 0f; yield return Flicker(v.n + " sol contínuo", dt); DayNight.I.hour = hour;
                DayNight.SunStep = st; DayNight.I.Apply(); yield return Flicker(v.n + " sol em passos", dt); DayNight.I.hour = hour;
                GraphicsQuality.SetAmbientOcclusion(true);
            }
            // film grain as it was until 1.0, over the last interior
            Time.timeScale = 1f; yield return views[0].go(); Time.timeScale = 0f; yield return null;
            var go = new GameObject("GraoAntigo"); var vol = go.AddComponent<Volume>(); vol.isGlobal = true; vol.priority = 50; var prof = ScriptableObject.CreateInstance<VolumeProfile>(); vol.profile = prof;
            var g = prof.Add<FilmGrain>(true); g.type.Override(FilmGrainLookup.Medium1); g.intensity.Override(0.1f); yield return null; GraphicsQuality.SetAmbientOcclusion(false); yield return Flicker("casa com o grão de filme antigo"); GraphicsQuality.SetAmbientOcclusion(true); Destroy(go);
            Time.timeScale = 1f; GraphicsQuality.Apply(q); P.cam.enabled = true; labCam.enabled = false; labCam.tag = "Untagged";
        }
    }
}
