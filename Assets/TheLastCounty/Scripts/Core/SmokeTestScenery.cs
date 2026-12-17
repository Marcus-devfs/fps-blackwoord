using System.Collections;
using UnityEngine;

namespace TheLastCounty
{
    /// <summary>
    /// The integrated world: CC0 scenery and Mint townsfolk really placed in the county (not only in a gallery),
    /// and every player gun drawn with textured materials. Captures each showcase placement when -tlcShots is given.
    /// </summary>
    public partial class SmokeTest
    {
        static IEnumerator SceneryCheck(string dir)
        {
            int people = CountyScenery.People.Count;
            Debug.Log("TLC_SMOKE scenery placed=" + CountyScenery.Placed + " rejected=" + CountyScenery.Rejected + " missing=" + CountyScenery.Missing
                + " people=" + people + " showcase=" + CountyScenery.Showcase.Count + " external=" + ExternalWorldDressing.LastRenderers + " renderers");
            if (CountyScenery.Missing > 0) Debug.LogError("TLC_SMOKE scenery: " + CountyScenery.Missing + " modelos não entraram no build\n" + CountyScenery.LastReport);
            if (people < 9) Debug.LogError("TLC_SMOKE scenery: só " + people + " de 9 pessoas Mint no mundo\n" + CountyScenery.LastReport);
            if (CountyScenery.Placed < 80) Debug.LogError("TLC_SMOKE scenery: só " + CountyScenery.Placed + " peças colocadas\n" + CountyScenery.LastReport);
            foreach (var t in CountyScenery.People)
            {
                if (t == null) continue;
                var b = new Bounds(t.position, Vector3.zero); bool any = false;
                foreach (var r in t.GetComponentsInChildren<Renderer>()) { if (!any) { b = r.bounds; any = true; } else b.Encapsulate(r.bounds); }
                // the ground under the figure itself (its drawn box), not under the holder's pivot
                Vector3 from = new Vector3(b.center.x, b.min.y + 0.4f, b.center.z);
                var hits = Physics.RaycastAll(from, Vector3.down, 2f, ~((1 << Layers.Player) | (1 << Layers.Viewmodel)), QueryTriggerInteraction.Ignore);
                float best = float.NegativeInfinity; string under = "nada";
                foreach (var h in hits) if (!h.collider.transform.IsChildOf(t) && h.point.y > best) { best = h.point.y; under = h.collider.name; }
                float dy = float.IsNegativeInfinity(best) ? 99f : b.min.y - best;
                if (!any || Mathf.Abs(dy) > 0.1f)
                    Debug.LogError("TLC_SMOKE scenery pessoa " + t.name + " fora do chão dy=" + dy.ToString("0.00") + " pivô=" + t.position + " figura=" + b.center
                        + " pés=" + b.min.y.ToString("0.00") + " chão=" + WorldMap.GroundHeight(b.center.x, b.center.z).ToString("0.00") + " sob=" + under + " ativo=" + t.gameObject.activeInHierarchy);
                if (any && (b.size.y < 1.55f || b.size.y > 1.88f)) Debug.LogError("TLC_SMOKE scenery pessoa " + t.name + " com altura irreal " + b.size.y.ToString("0.00") + " m");
            }
            GunsLookCheck();

            if (string.IsNullOrEmpty(dir) || PlayerController.I == null) yield break;
            System.IO.Directory.CreateDirectory(dir);
            var P = PlayerController.I;
            int n = 0;
            foreach (var kv in CountyScenery.Showcase)
            {
                var pose = kv.Value;
                bool big = kv.Key.Contains("Caixa d'água") || kv.Key.Contains("Galpão") || kv.Key.Contains("Armazém");
                float dist = big ? 24f : 4.2f;
                Vector3 fwd = pose.rotation * Vector3.forward;
                Vector3 side = pose.rotation * Vector3.right;
                Vector3 at = pose.position + fwd * dist + side * (big ? 6f : 1.2f);
                at = WorldMap.Ground(new Vector2(at.x, at.z), 0.1f);
                Vector3 look = pose.position + Vector3.up * (big ? 5f : 1.1f);
                DayNight.I?.SetHour(11f);
                P.Teleport(at, Mathf.Atan2(look.x - at.x, look.z - at.z) * Mathf.Rad2Deg);
                yield return Wait(2f);
                KillNearbyEnemies(60f);
                string name = "20_cenario_" + (n++).ToString("00") + "_" + Slug(kv.Key);
                Debug.Log("TLC_SMOKE scenery shot " + name + " em " + pose.position);
                Capture(System.IO.Path.Combine(dir, name + ".png"));
            }
        }

        /// <summary>No player gun may be invisible or untextured: each needs a drawn renderer with a colour map.</summary>
        static void GunsLookCheck()
        {
            var guns = new System.Collections.Generic.List<Component>();
            guns.AddRange(Object.FindObjectsByType<Pistol>(FindObjectsInactive.Include, FindObjectsSortMode.None));
            guns.AddRange(Object.FindObjectsByType<LongGun>(FindObjectsInactive.Include, FindObjectsSortMode.None));
            foreach (var g in guns)
            {
                var gun = g.transform.Find("Gun");
                int drawn = 0, textured = 0, real = 0;
                if (gun != null)
                    foreach (var r in gun.GetComponentsInChildren<Renderer>(true))
                    {
                        if (!r.enabled || r is ParticleSystemRenderer || r.name == "MuzzleFlash" || r.GetComponentInParent<FpsArms>() != null) continue;
                        if (r.name.Contains("Light")) continue;
                        drawn++;
                        if (r.name.StartsWith("PH_") || IsImported(r.transform, gun)) real++;
                        foreach (var m in r.sharedMaterials)
                            if (m != null && m.HasProperty("_BaseMap") && m.GetTexture("_BaseMap") != null) { textured++; break; }
                    }
                string kind = g is LongGun lg ? lg.DisplayName : (g as Pistol).DisplayName;
                Debug.Log("TLC_SMOKE gunlook " + kind + " renderers=" + drawn + " modelo=" + real + " textured=" + textured + " " + Describe(gun));
                if (drawn == 0) Debug.LogError("TLC_SMOKE gunlook " + kind + ": arma sem malha visível");
                else if (real == 0) Debug.LogError("TLC_SMOKE gunlook " + kind + ": só a arma de caixas procedural está visível");
                else if (textured == 0) Debug.LogError("TLC_SMOKE gunlook " + kind + ": arma sem textura (material cinza)");
            }
        }

        /// <summary>Under an imported model (licensed slot, LocalOnly or the shipped double barrel), not the procedural boxes.</summary>
        static bool IsImported(Transform t, Transform gun)
        {
            for (var p = t; p != null && p != gun; p = p.parent)
                if (p.name.StartsWith("FPS ") || p.name == "Double Barrel" || p.name.StartsWith("Real")) return true;
            return false;
        }

        static string Describe(Transform gun)
        {
            if (gun == null) return "sem Gun";
            var sb = new System.Text.StringBuilder();
            foreach (Transform c in gun) { if (sb.Length > 0) sb.Append(','); sb.Append(c.name); }
            return "[" + sb + "]";
        }

        static string Slug(string s)
        {
            var sb = new System.Text.StringBuilder();
            foreach (char ch in s.ToLowerInvariant())
            {
                char c = ch;
                if ("áàâã".IndexOf(c) >= 0) c = 'a'; else if ("éê".IndexOf(c) >= 0) c = 'e'; else if (c == 'í') c = 'i';
                else if ("óôõ".IndexOf(c) >= 0) c = 'o'; else if (c == 'ú') c = 'u'; else if (c == 'ç') c = 'c';
                if ((c >= 'a' && c <= 'z') || (c >= '0' && c <= '9')) sb.Append(c);
                else if (sb.Length > 0 && sb[sb.Length - 1] != '_') sb.Append('_');
            }
            return sb.ToString().Trim('_');
        }
    }
}
