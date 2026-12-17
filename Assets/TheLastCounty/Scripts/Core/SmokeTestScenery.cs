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
            // the static Mint figures are gone: nobody may stand frozen on a sidewalk (Etapa 8)
            if (people > 0 && !CountyScenery.PlaceStaticPeople) Debug.LogError("TLC_SMOKE scenery: " + people + " figuras paradas ainda no mapa");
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
            PiecesGroundCheck();
            GunsLookCheck();
            yield return WorkersCheck(dir);
            yield return TrafficCheck(dir);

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

        /// <summary>
        /// Ashford's people at work: all nine exist, wear their own MakeHuman body (not the box fallback), are animated
        /// and actually walk their beat. Captures each one at eye level.
        /// </summary>
        static IEnumerator WorkersCheck(string dir)
        {
            var life = AshfordLife.I;
            if (life == null) { Debug.LogError("TLC_SMOKE workers: AshfordLife ausente"); yield break; }
            DayNight.I?.SetHour(10.5f);
            var list = new System.Collections.Generic.List<NpcCharacter>(life.Workers);
            var start = new System.Collections.Generic.Dictionary<NpcCharacter, Vector3>();
            foreach (var n in list) start[n] = n.transform.position;
            if (list.Count < 9) Debug.LogError("TLC_SMOKE workers: só " + list.Count + " de 9 trabalhadores em Ashford");
            // let the routines run: every worker should have left the first spot (walks between stops of 3-25 s)
            float moved = 0f; int movers = 0;
            for (int k = 0; k < 6; k++)
            {
                if (PlayerController.I != null) PlayerController.I.Teleport(WorldMap.Ground(new Vector2(890f, 20f), 0.1f), 90f);
                yield return GameWait(15f);
            }
            foreach (var n in list)
            {
                if (n == null) continue;
                float d = Vector3.Distance(n.transform.position, start[n]);
                bool human = n.human != null && n.human.body != null && n.human.enabled;
                bool drawn = false; foreach (var r in n.GetComponentsInChildren<SkinnedMeshRenderer>()) if (r.enabled && r.sharedMesh != null) drawn = true;
                Debug.Log("TLC_SMOKE workers " + n.npcName + " humano=" + human + " pele=" + drawn + " andou=" + d.ToString("0.0") + "m ativo=" + n.gameObject.activeInHierarchy);
                if (!human || !drawn) Debug.LogError("TLC_SMOKE workers: " + n.npcName + " sem corpo MakeHuman animado");
                if (d > 1.5f) movers++;
                moved += d;
            }
            Debug.Log("TLC_SMOKE workers count=" + list.Count + " moved=" + movers + " total=" + moved.ToString("0") + "m");
            if (movers < list.Count - 2) Debug.LogError("TLC_SMOKE workers: só " + movers + " de " + list.Count + " saíram do lugar em 90 s de jogo");
            if (string.IsNullOrEmpty(dir) || PlayerController.I == null) yield break;
            System.IO.Directory.CreateDirectory(dir);
            int i = 0;
            foreach (var n in list)
            {
                if (n == null || !n.gameObject.activeInHierarchy) continue;
                Vector3 c = n.transform.position, f = n.transform.forward;
                Vector3 at = WorldMap.Ground(new Vector2(c.x + f.x * 3.2f + f.z * 0.8f, c.z + f.z * 3.2f - f.x * 0.8f), 0.1f);
                PlayerController.I.Teleport(at, Mathf.Atan2(c.x - at.x, c.z - at.z) * Mathf.Rad2Deg);
                yield return Wait(0.6f);
                string name = "21_morador_" + (i++).ToString("00") + "_" + Slug(n.npcName);
                Capture(System.IO.Path.Combine(dir, name + ".png"));
                Debug.Log("TLC_SMOKE workers shot " + name);
            }
        }

        /// <summary>
        /// Every building and prop of the CC0 scenery stands on the ground: its lowest point is not above the ground under
        /// its centre (floating) and it is upright (the water tower and the woodshed once lay on their side: a tall thing
        /// that comes out wider than tall is reported).
        /// </summary>
        static void PiecesGroundCheck()
        {
            int ok = 0, bad = 0;
            int mask = ~((1 << Layers.Player) | (1 << Layers.Viewmodel));
            foreach (var kv in CountyScenery.Pieces)
            {
                var t = kv.Value;
                if (t == null) continue;
                var b = new Bounds(t.position, Vector3.zero); bool any = false;
                foreach (var r in t.GetComponentsInChildren<Renderer>(true)) { if (!any) { b = r.bounds; any = true; } else b.Encapsulate(r.bounds); }
                if (!any) continue;
                float best = float.NegativeInfinity;
                foreach (var h in Physics.RaycastAll(new Vector3(b.center.x, b.min.y + 3f, b.center.z), Vector3.down, 8f, mask, QueryTriggerInteraction.Ignore))
                    if (!h.collider.transform.IsChildOf(t) && h.point.y > best) best = h.point.y;
                float ground = float.IsNegativeInfinity(best) ? WorldMap.GroundHeight(b.center.x, b.center.z) : best;
                float dy = b.min.y - ground;
                string name = kv.Key;
                if (name.Contains("Caixa d'água") || name.Contains("Galpão de lenha"))
                    Debug.Log("TLC_SMOKE scenery peça " + name + " tamanho=" + b.size.ToString("0.0") + " dy=" + dy.ToString("0.00"));
                bool floating = dy > 0.3f;
                bool lying = name.Contains("Caixa d'água") && b.size.y < Mathf.Max(b.size.x, b.size.z);
                if (floating || lying)
                {
                    bad++;
                    Debug.LogError("TLC_SMOKE scenery peça " + name + (floating ? " flutuando dy=" + dy.ToString("0.00") : " deitada tamanho=" + b.size.ToString("0.0")) + " em " + b.center.ToString("0.0"));
                }
                else ok++;
            }
            Debug.Log("TLC_SMOKE scenery chão ok=" + ok + " ruins=" + bad);
        }

        /// <summary>
        /// Ashford's moving cars wear the realistic shells (sedans, SUVs, pickups), keep their colliders and really drive
        /// their routes. Captures the daytime cars from the sidewalk.
        /// </summary>
        static IEnumerator TrafficCheck(string dir)
        {
            var life = AshfordLife.I;
            if (life == null) { Debug.LogError("TLC_SMOKE traffic: AshfordLife ausente"); yield break; }
            DayNight.I?.SetHour(11f);
            if (PlayerController.I != null) PlayerController.I.Teleport(WorldMap.Ground(new Vector2(880f, 28f), 0.1f), 180f);
            yield return GameWait(2f);
            var cars = new System.Collections.Generic.List<GameObject>(life.TrafficCars);
            var start = new System.Collections.Generic.Dictionary<GameObject, Vector3>();
            int shells = 0, colliders = 0, day = 0;
            foreach (var c in cars)
            {
                start[c] = c.transform.position;
                if (!c.activeSelf) continue;
                day++;
                var shell = c.transform.Find("ExternalShell");
                bool drawn = false;
                if (shell != null) foreach (var r in shell.GetComponentsInChildren<Renderer>()) if (r.enabled) drawn = true;
                if (drawn) shells++;
                bool solid = false; foreach (var col in c.GetComponentsInChildren<Collider>()) if (col.enabled && (shell == null || !col.transform.IsChildOf(shell))) solid = true;
                if (solid) colliders++;
                Debug.Log("TLC_SMOKE traffic " + c.name + " shell=" + (shell != null && shell.childCount > 0 ? shell.GetChild(0).name : "-") + " drawn=" + drawn + " solid=" + solid + " at=" + c.transform.position.ToString("0"));
            }
            yield return GameWait(20f);
            int movers = 0;
            foreach (var c in cars) if (c.activeSelf && Vector3.Distance(c.transform.position, start[c]) > 5f) movers++;
            Debug.Log("TLC_SMOKE traffic cars=" + cars.Count + " day=" + day + " shells=" + shells + " solid=" + colliders + " moved=" + movers + " swapped=" + ExternalWorldDressing.LastTrafficSwapped);
            if (ExternalWorldDressing.Active())
            {
                if (cars.Count < 6) Debug.LogError("TLC_SMOKE traffic: só " + cars.Count + " carros no tráfego de Ashford");
                if (shells < day) Debug.LogError("TLC_SMOKE traffic: " + (day - shells) + " carro(s) em circulação sem modelo realista");
            }
            if (colliders < day) Debug.LogError("TLC_SMOKE traffic: carro em circulação sem colisor");
            if (movers < day - 1) Debug.LogError("TLC_SMOKE traffic: só " + movers + " de " + day + " carros andaram em 20 s");
            if (string.IsNullOrEmpty(dir) || PlayerController.I == null) yield break;
            System.IO.Directory.CreateDirectory(dir);
            int i = 0;
            foreach (var c in cars)
            {
                if (c == null || !c.activeSelf) continue;
                Vector3 p = c.transform.position, f = c.transform.forward, rgt = c.transform.right;
                Vector3 at = WorldMap.Ground(new Vector2(p.x + f.x * 6f + rgt.x * 5f, p.z + f.z * 6f + rgt.z * 5f), 0.1f);
                PlayerController.I.Teleport(at, Mathf.Atan2(p.x - at.x, p.z - at.z) * Mathf.Rad2Deg);
                yield return Wait(0.3f);
                string name = "22_trafego_" + (i++).ToString("00");
                Capture(System.IO.Path.Combine(dir, name + ".png"));
                Debug.Log("TLC_SMOKE traffic shot " + name);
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
