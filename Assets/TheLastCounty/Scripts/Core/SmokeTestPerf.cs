using System;
using System.Collections;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Reflection;
using Unity.Profiling;
using UnityEngine;
using UnityEngine.Rendering;
using Debug = UnityEngine.Debug;

namespace TheLastCounty
{
    /// <summary>
    /// Where a frame goes, counted and not guessed (-tlcWorldParts desempenho). The software renderer says nothing about a
    /// Mac's GPU, so this counts what the frame is made of: what is drawn (by kind of object: renderers, submeshes, triangles),
    /// draw calls, and the milliseconds and garbage of every script type's Update and LateUpdate.
    /// </summary>
    public partial class SmokeTest
    {
        static string Kind(Transform t)
        {
            string n = t.name; int i = 0; while (i < n.Length && !char.IsDigit(n[i]) && n[i] != '(' && n[i] != '@') i++;
            n = n.Substring(0, i).Trim(' ', '_', '-'); if (n.Length == 0) n = "(num)";
            var c = t.GetComponentInParent<HumanAnimator>(); if (c != null) return "[pessoa]";
            for (var p = t; p != null; p = p.parent) if (p.name == "Car" || p.name == "Pickup" || p.name == "PoliceCar" || p.GetComponent<Vehicle>() != null) return "[carro]";
            return n;
        }

        static long Tris(Renderer r, out int subs)
        {
            Mesh m = null; if (r is SkinnedMeshRenderer sk) m = sk.sharedMesh; else { var f = r.GetComponent<MeshFilter>(); if (f != null) m = f.sharedMesh; }
            subs = 0; if (m == null) return 0; long n = 0; subs = m.subMeshCount; for (int i = 0; i < subs; i++) n += m.GetIndexCount(i) / 3; return n;
        }

        static IEnumerator PerfLab(PlayerController P, Func<string, string> F, bool shots)
        {
            var spots = new (string n, Vector2 at, Vector2 look)[]
            {
                ("ash_rua", new Vector2(866f, 18f), new Vector2(960f, 22f)), ("ash_lanchonete", new Vector2(1022f, 30f), new Vector2(900f, 22f)),
                ("bw_rua", new Vector2(-46f, 0f), new Vector2(60f, 2f)), ("vale", WorldMap.ValleyPoint(1500f, out _), WorldMap.ValleyPoint(1600f, out _)),
            };
            string[] counters = { "Draw Calls Count", "SetPass Calls Count", "Batches Count", "Triangles Count", "Shadow Casters Count", "Visible Skinned Meshes Count" };
            // 1.0: what each graphics level draws, and what the game allocates in a frame of ordinary play
            int was = GraphicsQuality.Level; string[] cs = { "Draw Calls Count", "SetPass Calls Count", "Triangles Count", "Shadow Casters Count" };
            foreach (var s in new[] { spots[0], spots[2] })
                for (int q = 0; q < 4; q++)
                {
                    DayNight.I?.SetHour(15f); Vector3 a0 = WorldMap.Ground(s.at, 0.2f), l0 = WorldMap.Ground(s.look, 1.6f); P.Teleport(a0, 0f); labCam.fieldOfView = 72f; labCam.farClipPlane = P.cam.farClipPlane; labCam.transform.position = a0 + Vector3.up * 1.6f; labCam.transform.LookAt(l0); GraphicsQuality.Apply(q); labCam.enabled = false; for (int i = 0; i < 70; i++) yield return null; labCam.enabled = true; yield return GameWait(0.4f); for (int i = 0; i < 3; i++) yield return null;
                    var rr = cs.Select(c => ProfilerRecorder.StartNew(ProfilerCategory.Render, c)).ToArray(); int n0 = Time.frameCount; float r0 = Time.realtimeSinceStartup; for (int i = 0; i < 4; i++) yield return null; float ms = (Time.realtimeSinceStartup - r0) * 250f;
                    var line = new System.Text.StringBuilder(); for (int i = 0; i < rr.Length; i++) { line.Append(cs[i] + "=" + (rr[i].Valid ? rr[i].LastValue.ToString() : "?") + " "); rr[i].Dispose(); } Debug.Log("TLC_SMOKE frame " + s.n + " nivel " + GraphicsQuality.Name + " " + line + "quadro no desenho por software=" + ms.ToString("0") + "ms");
                }
            GraphicsQuality.Apply(was); labCam.enabled = false; { var g = ProfilerRecorder.StartNew(ProfilerCategory.Memory, "GC Allocated In Frame", 300); for (int i = 0; i < 240; i++) yield return null; long sum = 0, top = 0; for (int i = 0; i < g.Count; i++) { long v = g.GetSample(i).Value; sum += v; top = Math.Max(top, v); } Debug.Log("TLC_SMOKE frame lixo por quadro: média=" + (g.Count > 0 ? sum / g.Count : -1) + " bytes, pior=" + top + " bytes, memória total=" + UnityEngine.Profiling.Profiler.GetTotalAllocatedMemoryLong() / 1048576 + " MB, gerenciada=" + GC.GetTotalMemory(false) / 1048576 + " MB"); g.Dispose(); } labCam.enabled = true;

            foreach (var s in spots)
            {
                DayNight.I?.SetHour(8.3f);
                Vector3 at = WorldMap.Ground(s.at, 0.2f), lk = WorldMap.Ground(s.look, 1.6f);
                P.Teleport(at, Mathf.Atan2(lk.x - at.x, lk.z - at.z) * Mathf.Rad2Deg);
                labCam.fieldOfView = 72f; labCam.farClipPlane = P.cam.farClipPlane; labCam.transform.position = at + Vector3.up * 1.6f; labCam.transform.LookAt(lk);
                foreach (bool off in new[] { true, false })
                {
                    // as it was, then with the small things culled by distance: a full pass of the culler takes about 30 frames
                    DetailCuller.Disabled = off; Vegetation.NoMerge = off; labCam.enabled = false; for (int i = 0; i < 60; i++) yield return null; labCam.enabled = true; yield return GameWait(off ? 2f : 0.5f); for (int i = 0; i < 4; i++) yield return null;
                    var recs = counters.Select(c => ProfilerRecorder.StartNew(ProfilerCategory.Render, c)).ToArray();
                    yield return null; yield return null; yield return null;
                    var sb = new System.Text.StringBuilder(); for (int i = 0; i < recs.Length; i++) { sb.Append(counters[i] + "=" + (recs[i].Valid ? recs[i].LastValue.ToString() : "?") + " "); recs[i].Dispose(); }
                    var dc = DetailCuller.I; Debug.Log("TLC_SMOKE frame " + s.n + (off ? " ANTES " : " DEPOIS ") + sb + (dc != null ? "pequenos=" + dc.Count + " escondidos=" + dc.Hidden + " sem sombra=" + dc.Shadowless + " partes fora=" + dc.PartsDropped + " chamadas de plantas=" + (Vegetation.I != null ? Vegetation.I.Calls : 0) : "")); if (shots) Render(labCam, F("95_" + s.n + (off ? "_antes" : "_depois")));
                }

                // what is drawn
                var by = new Dictionary<string, (int n, int subs, long tris, int shadow, int sub1)>(); var pl = GeometryUtility.CalculateFrustumPlanes(labCam); int tot = 0, vis = 0, subsTot = 0; long trisTot = 0; var mats = new HashSet<Material>();
                foreach (var r in FindObjectsByType<Renderer>(FindObjectsSortMode.None))
                {
                    if (!r.enabled || !r.gameObject.activeInHierarchy) continue; tot++; if (!r.isVisible || r.forceRenderingOff) continue; vis++;
                    long tr = Tris(r, out int sub); bool inView = GeometryUtility.TestPlanesAABB(pl, r.bounds); foreach (var m in r.sharedMaterials) mats.Add(m);
                    string k = Kind(r.transform); by.TryGetValue(k, out var v); by[k] = (v.n + 1, v.subs + sub, v.tris + tr, v.shadow + (r.shadowCastingMode != ShadowCastingMode.Off ? sub : 0), v.sub1 + (inView ? sub : 0)); subsTot += sub; trisTot += tr;
                }
                Debug.Log("TLC_SMOKE frame " + s.n + " renderizadores=" + tot + " visiveis=" + vis + " submalhas=" + subsTot + " tris=" + trisTot / 1000 + "k materiais=" + mats.Count + " luzes=" + FindObjectsByType<Light>(FindObjectsSortMode.None).Count(l => l.enabled && l.isActiveAndEnabled && (l.transform.position - at).sqrMagnitude < 60f * 60f));
                foreach (var kv in by.OrderByDescending(x => x.Value.subs).Take(26)) Debug.Log("TLC_SMOKE frame " + s.n + " desenho " + kv.Key + " n=" + kv.Value.n + " sub=" + kv.Value.subs + " vista=" + kv.Value.sub1 + " sombra=" + kv.Value.shadow + " tris=" + kv.Value.tris / 1000 + "k");
                foreach (var kv in by.OrderByDescending(x => x.Value.tris).Take(12)) Debug.Log("TLC_SMOKE frame " + s.n + " tris " + kv.Key + " tris=" + kv.Value.tris / 1000 + "k n=" + kv.Value.n + " sombra=" + kv.Value.shadow);

                // the scripts: each type's Update and LateUpdate run once more by hand under a stopwatch, over a few frames
                var cost = new Dictionary<string, (double ms, int n, long gc)>(); const int Rounds = 3;
                for (int round = 0; round < Rounds; round++)
                {
                    yield return null;
                    foreach (var g in FindObjectsByType<MonoBehaviour>(FindObjectsSortMode.None).Where(m => m != null && m.isActiveAndEnabled && m.GetType().Namespace == "TheLastCounty" && !(m is SmokeTest)).GroupBy(m => m.GetType()).ToArray())
                        foreach (var mn in new[] { "Update", "LateUpdate", "FixedUpdate" })
                        {
                            var mi = g.Key.GetMethod(mn, BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic, null, Type.EmptyTypes, null); if (mi == null) continue;
                            var acts = new List<Action>(); foreach (var m in g) { try { acts.Add((Action)Delegate.CreateDelegate(typeof(Action), m, mi)); } catch { } }
                            long g0 = GC.GetTotalMemory(false); var sw = Stopwatch.StartNew(); foreach (var a in acts) { try { a(); } catch { } } sw.Stop(); long g1 = GC.GetTotalMemory(false);
                            string k = g.Key.Name + "." + mn; cost.TryGetValue(k, out var v); cost[k] = (v.ms + sw.Elapsed.TotalMilliseconds, acts.Count, v.gc + Math.Max(0, g1 - g0));
                        }
                }
                Debug.Log("TLC_SMOKE frame " + s.n + " scripts total=" + (cost.Values.Sum(v => v.ms) / Rounds).ToString("0.00") + "ms");
                foreach (var kv in cost.OrderByDescending(x => x.Value.ms).Take(24)) Debug.Log("TLC_SMOKE frame " + s.n + " script " + kv.Key + " ms=" + (kv.Value.ms / Rounds).ToString("0.000") + " n=" + kv.Value.n + " gc=" + kv.Value.gc / Rounds / 1024 + "KB");

                // everything but the drawing: the frame without a camera
                labCam.enabled = false; yield return null; yield return null; int f = 0; float t0 = Time.realtimeSinceStartup; while (Time.realtimeSinceStartup - t0 < 3f) { f++; yield return null; }
                Debug.Log("TLC_SMOKE frame " + s.n + " sem camera=" + ((Time.realtimeSinceStartup - t0) * 1000f / f).ToString("0.0") + "ms"); labCam.enabled = true;
            }
        }
    }
}
