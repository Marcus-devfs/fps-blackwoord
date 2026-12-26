using System;
using System.Collections;
using UnityEngine;

namespace TheLastCounty
{
    /// <summary>
    /// Enemy weapon lab (-tlcEnemyLab): builds the EnemyWeaponLab bench (pistol, shotgun and rifle men at low ready,
    /// aiming, firing, reloading and walking) next to the player's start and photographs every man from the side
    /// and from the front, with the hand-to-grip distances and the aim error of each one in the log.
    /// No story, no missions, no save round trips.
    /// </summary>
    public partial class SmokeTest
    {
        static bool EnemyLabMode
        {
            get { foreach (var a in Environment.GetCommandLineArgs()) if (string.Equals(a, "-tlcEnemyLab", StringComparison.OrdinalIgnoreCase)) return true; return false; }
        }

        static IEnumerator EnemyLab(string dir)
        {
            var P = PlayerController.I;
            if (P == null) { Debug.LogError("TLC_SMOKE enemy lab: no player"); yield break; }
            yield return CombatCheck();
            bool shots = !string.IsNullOrEmpty(dir);
            if (shots) System.IO.Directory.CreateDirectory(dir);
            DayNight.I?.SetHour(11f);
            P.Teleport(P.SpawnPoint, 90f);
            yield return Wait(1f);
            KillNearbyEnemies(80f);

            // bench 9 m ahead of the player, rows facing back toward him
            Vector3 fwd = Quaternion.Euler(0f, 90f, 0f) * Vector3.forward;
            Vector3 c = P.SpawnPoint + fwd * 9f;
            var go = new GameObject("EnemyWeaponLab");
            var lab = go.AddComponent<EnemyWeaponLab>();
            lab.standalone = false;
            go.transform.position = WorldMap.Ground(new Vector2(c.x, c.z), 0f);
            go.transform.rotation = Quaternion.LookRotation(-fwd);
            lab.Build();
            foreach (var a in lab.Actors)
            {
                var p = a.root.position;
                a.root.position = WorldMap.Ground(new Vector2(p.x, p.z), 0f);
                a.home = a.root.position;
            }
            Debug.Log("TLC_SMOKE enemy lab " + lab.Status);
            Debug.Log("TLC_SMOKE enemy lab guns\n" + NpcGuns.LastReport);
            yield return Wait(3f);
            Debug.Log("TLC_SMOKE enemy lab report A\n" + lab.Report());

            var cam = new GameObject("EnemyLabCam").AddComponent<Camera>();
            cam.enabled = false;
            cam.cullingMask = ~(1 << Layers.Viewmodel);
            cam.nearClipPlane = 0.03f; cam.farClipPlane = 400f; cam.fieldOfView = 34f;
            var t = lab.transform;

            if (shots)
            {
                // whole bench
                Shot(cam, t.TransformPoint(new Vector3(8f, 3.4f, 8f)), t.TransformPoint(new Vector3(0f, 1.1f, -LabRow)), System.IO.Path.Combine(dir, "e00_bancada.png"), 46f);
                Shot(cam, lab.target.position + Vector3.up * 0.15f, t.TransformPoint(new Vector3(0f, 1.3f, -LabRow)), System.IO.Path.Combine(dir, "e01_do_alvo.png"), 46f);
                for (int r = 0; r < EnemyWeaponLab.Guns.Length; r++)
                {
                    Vector3 rc = lab.RowCentre(r);
                    Shot(cam, rc + t.right * 7.5f + t.forward * 1.5f + Vector3.up * 0.2f, rc, System.IO.Path.Combine(dir, "e1" + r + "_linha_" + EnemyWeaponLab.Guns[r] + ".png"), 40f);
                }
            }
            // every man, close: right side, left side and from the front (two moments, to catch recoil and reload)
            for (int pass = 0; pass < 2; pass++)
            {
                if (pass == 1) { yield return Wait(1.1f); Debug.Log("TLC_SMOKE enemy lab report B\n" + lab.Report()); }
                if (!shots) continue;
                foreach (var a in lab.Actors)
                {
                    if (a.root == null) continue;
                    Vector3 chest = a.root.position + Vector3.up * 1.32f;
                    Vector3 f = a.root.forward, rt = a.root.right;
                    string n = "e2_" + a.kind + "_" + a.mode + "_" + pass;
                    Shot(cam, chest + rt * 1.55f + f * 0.55f + Vector3.up * 0.05f, chest, System.IO.Path.Combine(dir, n + "_dir.png"), 34f);
                    if (pass == 0)
                    {
                        Shot(cam, chest - rt * 1.55f + f * 0.55f + Vector3.up * 0.05f, chest, System.IO.Path.Combine(dir, n + "_esq.png"), 34f);
                        Shot(cam, chest + f * 2.1f + rt * 0.35f + Vector3.up * 0.1f, chest, System.IO.Path.Combine(dir, n + "_frente.png"), 34f);
                    }
                    yield return null;
                }
            }
            // a full reload cycle from start to finish on every man, for the hand paths
            lab.fire = false;
            lab.ReloadAll();
            for (int k = 0; k < 6; k++)
            {
                yield return Wait(0.5f);
                if (!shots) continue;
                for (int r = 0; r < EnemyWeaponLab.Guns.Length; r++)
                {
                    Vector3 rc = lab.RowCentre(r);
                    Shot(cam, rc + t.right * 7.5f + t.forward * 1.5f + Vector3.up * 0.2f, rc, System.IO.Path.Combine(dir, "e3_recarga_" + EnemyWeaponLab.Guns[r] + "_" + k + ".png"), 40f);
                }
            }
            Debug.Log("TLC_SMOKE enemy lab report C\n" + lab.Report());
            UnityEngine.Object.Destroy(cam.gameObject);
            UnityEngine.Object.Destroy(go);
        }

        const float LabRow = EnemyWeaponLab.RowSpacing;

        /// <summary>The recorded effects (Resources/Audio) loaded and are used: a missing folder or a renamed file fails the test.</summary>
        static void AudioCheck()
        {
            var sb = SoundBank.I;
            if (sb == null) { Debug.LogError("TLC_SMOKE audio: sem SoundBank"); return; }
            Debug.Log("TLC_SMOKE audio recorded=" + sb.RecordedCount + " pistol=" + Len(sb.PistolNear) + "/" + Len(sb.PistolFar) + " rifle=" + Len(sb.RifleNear) + "/" + Len(sb.RifleFar)
                      + " shotgun=" + Len(sb.ShotgunNear) + "/" + Len(sb.ShotgunFar) + " magOut=" + Len(sb.MagOut) + " magIn=" + Len(sb.MagIn) + " slide=" + Len(sb.SlideRack)
                      + " round=" + Len(sb.RoundIn) + " shell=" + Len(sb.ShellIn) + " metal=" + Len(sb.MetalHits) + " pain=" + Len(sb.HumanPainClips) + " death=" + Len(sb.HumanDeathClips));
            if (sb.RecordedCount < 107) Debug.LogError("TLC_SMOKE audio: só " + sb.RecordedCount + " de 107 clipes gravados carregados");
            foreach (var (n, set) in new (string, AudioClip[])[] { ("PistolNear", sb.PistolNear), ("PistolFar", sb.PistolFar), ("RifleNear", sb.RifleNear), ("RifleFar", sb.RifleFar),
                     ("ShotgunNear", sb.ShotgunNear), ("ShotgunFar", sb.ShotgunFar), ("MagOut", sb.MagOut), ("MagIn", sb.MagIn), ("SlideRack", sb.SlideRack), ("RoundIn", sb.RoundIn),
                     ("ShellIn", sb.ShellIn), ("PistolDist", sb.PistolDist), ("RifleDist", sb.RifleDist), ("ShotgunDist", sb.ShotgunDist), ("TailOut", sb.TailOut), ("TailIn", sb.TailIn), ("Whiz", sb.Whiz), ("GunDrop", sb.GunDrop), ("HumanPain", sb.HumanPainClips), ("HumanDeath", sb.HumanDeathClips) })
            {
                if (Len(set) == 0) { Debug.LogError("TLC_SMOKE audio: conjunto vazio " + n); continue; }
                foreach (var c in set)
                    if (c == null || c.length <= 0.05f || c.loadState == AudioDataLoadState.Failed) Debug.LogError("TLC_SMOKE audio: clipe inválido em " + n + " " + (c != null ? c.name : "null"));
            }
            foreach (var k in EnemyWeaponLab.Guns)
                if (sb.PlayerShot(k) == null) Debug.LogError("TLC_SMOKE audio: sem tiro para " + k);
        }

        static int Len(AudioClip[] a) => a == null ? 0 : a.Length;

        /// <summary>Combat: one of Voss's men with each gun, at 14 m from the player and aggressive. Each one must find the
        /// player, raise the gun, fire at least twice through the real AI (cooldown, bolt, reload), keep both hands on the gun
        /// and the bore on the target, and drop the gun when he dies.</summary>
        /// <summary>
        /// The player hides beside the parked truck while gang members come at him: two thugs charge from the far side
        /// and press against the truck for 12 s. The truck must not be shoved, shake or lose condition (a man leaning on it
        /// used to make it shake and wreck it in seconds), and the men's hitboxes must not touch it physically.
        /// </summary>
        static IEnumerator TruckShelterCheck()
        {
            var P = PlayerController.I; var truck = Vehicle.PlayerTruck;
            if (P == null || truck == null) yield break;
            var rb = truck.GetComponent<Rigidbody>();
            DayNight.I?.SetHour(11f);
            KillNearbyEnemies(300f);
            Vector3 keepPos = truck.transform.position; float keepYaw = truck.transform.eulerAngles.y;
            float keepFuel = truck.Fuel, keepCond = truck.Condition;
            truck.Repair();
            // Route 9 east of Blackwood, out of town: open, flat and without traffic
            Vector2 at = new Vector2(150f, 5f);
            WorldMap.DistanceToRoad(at, WorldMap.Roads[0], out Vector2 onRoad);
            truck.PlaceAt(WorldMap.Ground(onRoad, 0.6f), 90f);
            yield return Wait(2f);   // settle, and let the navmesh carve the parked truck
            Vector3 right = truck.transform.right;
            P.Teleport(WorldMap.Ground(new Vector2(truck.transform.position.x, truck.transform.position.z) + new Vector2(right.x, right.z) * 2.3f, 0.1f), 0f);
            yield return Wait(0.3f);
            // baseline: the same 3 s with nobody around (what the suspension alone does)
            Vector3 b0 = truck.transform.position; Quaternion br0 = truck.transform.rotation; float baseMove = 0f, baseTurn = 0f, baseSpin = 0f;
            for (float bt = 0f; bt < 3f; bt += Time.deltaTime)
            {
                yield return null;
                baseMove = Mathf.Max(baseMove, Vector3.Distance(truck.transform.position, b0));
                baseTurn = Mathf.Max(baseTurn, Quaternion.Angle(truck.transform.rotation, br0));
                baseSpin = Mathf.Max(baseSpin, rb.angularVelocity.magnitude);
            }
            Vehicle.DebugContacts = new System.Collections.Generic.Dictionary<string, int>();
            Vector3 p0 = truck.transform.position; Quaternion r0 = truck.transform.rotation;
            float cond0 = truck.Condition, worstMove = 0f, worstTurn = 0f, worstSpin = 0f, closest = 99f;
            bool ignored = Physics.GetIgnoreLayerCollision(EnemyBase.EnemyLayer, truck.gameObject.layer);
            var men = new System.Collections.Generic.List<EnemyBase>();
            foreach (float along in new[] { -1.2f, 1.4f })
            {
                Vector3 q = truck.transform.position - right * 6f + truck.transform.forward * along;
                try { men.Add(EnemyBase.Spawn(EnemyType.Thug, WorldMap.Ground(new Vector2(q.x, q.z), 0.05f), "smoke_shelter", null, true)); } catch (Exception e) { Debug.LogError("TLC_SMOKE shelter spawn: " + e.Message); }
            }
            float t = 0f, end = Time.realtimeSinceStartup + 40f;
            while (t < 12f && Time.realtimeSinceStartup < end)
            {
                yield return null;
                t += Time.deltaTime;
                worstMove = Mathf.Max(worstMove, Vector3.Distance(truck.transform.position, p0));
                worstTurn = Mathf.Max(worstTurn, Quaternion.Angle(truck.transform.rotation, r0));
                worstSpin = Mathf.Max(worstSpin, rb.angularVelocity.magnitude);
                foreach (var e in men) if (e != null && e.IsAlive) closest = Mathf.Min(closest, Vector3.Distance(e.transform.position, truck.transform.position));
            }
            float lost = cond0 - truck.Condition;
            var touched = new System.Text.StringBuilder();
            foreach (var kv in Vehicle.DebugContacts) touched.Append(kv.Key).Append(" x").Append(kv.Value).Append("; ");
            Vehicle.DebugContacts = null;
            Debug.Log("TLC_SMOKE shelter baseline (nobody around) moved=" + baseMove.ToString("0.00") + "m turned=" + baseTurn.ToString("0.0") + "deg spin=" + baseSpin.ToString("0.00") + "rad/s | touched by: " + (touched.Length > 0 ? touched.ToString() : "nothing"));
            Debug.Log("TLC_SMOKE shelter truck lost=" + lost.ToString("0.0") + "% moved=" + worstMove.ToString("0.00") + "m turned=" + worstTurn.ToString("0.0") + "deg spin=" + worstSpin.ToString("0.00")
                + "rad/s menClosest=" + closest.ToString("0.0") + "m men=" + men.Count + " hitboxesIgnoreTruck=" + ignored + " parkedHeld=" + truck.ParkedFrozen);
            if (!truck.ParkedFrozen) Debug.LogError("TLC_SMOKE shelter: the parked truck was not held in place after settling (" + truck.ParkDebug + ")");
            if (!ignored) Debug.LogError("TLC_SMOKE shelter: the gang's hitboxes still collide with the truck");
            if (lost > 0.5f) Debug.LogError("TLC_SMOKE shelter: the parked truck lost " + lost.ToString("0.0") + "% with men pressing against it");
            if (worstMove > 0.25f || worstTurn > 3f || worstSpin > 0.6f) Debug.LogError("TLC_SMOKE shelter: the parked truck was shoved or shook (moved " + worstMove.ToString("0.00") + " m, turned " + worstTurn.ToString("0.0") + "°, spin " + worstSpin.ToString("0.00") + " rad/s)");
            if (men.Count == 0) Debug.LogError("TLC_SMOKE shelter: no gang member spawned");
            foreach (var e in men)
                if (e != null && e.IsAlive)
                    e.TakeDamage(new DamageInfo { amount = 100000f, point = e.transform.position + Vector3.up, direction = right, headshot = false, source = P.gameObject });
            yield return Wait(1f);
            truck.PlaceAt(keepPos, keepYaw);
            truck.SetState(keepFuel, keepCond);
            P.Teleport(P.SpawnPoint, 90f);
            yield return Wait(0.5f);
        }

        static IEnumerator CombatCheck()
        {
            var P = PlayerController.I;
            if (P == null) yield break;
            DayNight.I?.SetHour(11f);
            P.Teleport(P.SpawnPoint, 90f);
            yield return Wait(0.5f);
            KillNearbyEnemies(80f);
            Vector3 fwd = Quaternion.Euler(0f, 90f, 0f) * Vector3.forward, right = Vector3.Cross(Vector3.up, fwd);
            var men = new System.Collections.Generic.List<EnemyBase>();
            for (int i = 0; i < EnemyWeaponLab.Guns.Length; i++)
            {
                EnemyBase.TestGun = EnemyWeaponLab.Guns[i];
                Vector3 p = P.SpawnPoint + fwd * 14f + right * (i - 1) * 3f;
                try { men.Add(EnemyBase.Spawn(EnemyType.Guard, WorldMap.Ground(new Vector2(p.x, p.z), 0.05f), "smoke_combat", null, true)); }
                finally { EnemyBase.TestGun = NpcGun.None; }
            }
            int n = men.Count;
            var worstR = new float[n]; var worstL = new float[n]; var worstAim = new float[n]; var aimedT = new float[n];
            float end = Time.realtimeSinceStartup + 60f, gameT = 0f;
            while (Time.realtimeSinceStartup < end && gameT < 30f)
            {
                yield return new WaitForEndOfFrame();   // the gun is placed in LateUpdate, after the body has turned: in between it still points with the body
                gameT += Time.deltaTime;
                bool done = true;
                for (int i = 0; i < n; i++)
                {
                    var g = men[i] != null && men[i].rig != null ? men[i].rig.gun : null;
                    if (g == null) continue;
                    if (g.ShotsFired < 3) done = false;
                    // judged only while the gun is fully up and steady: not mid reload, bolt or recoil
                    if (g.aim && g.AimBlend > 0.98f && !g.Reloading && !g.Cycling)
                    {
                        aimedT[i] += Time.deltaTime;
                        if (aimedT[i] > 0.4f)
                        {
                            worstR[i] = Mathf.Max(worstR[i], g.HandErrorR); worstL[i] = Mathf.Max(worstL[i], g.HandErrorL);
                            worstAim[i] = Mathf.Max(worstAim[i], g.AimError);
                        }
                    }
                    else aimedT[i] = 0f;
                }
                if (done) break;
            }
            for (int i = 0; i < n; i++)
            {
                var e = men[i]; var want = EnemyWeaponLab.Guns[i];
                var g = e != null && e.rig != null ? e.rig.gun : null;
                string tag = "TLC_SMOKE combat " + want;
                if (g == null) { Debug.LogError(tag + ": o homem não recebeu a arma (modelo/rig ausente)"); continue; }
                Debug.Log(tag + " estado=" + e.state + " tiros=" + g.ShotsFired + " balas=" + g.rounds + "/" + g.capacity + " maoD=" + worstR[i].ToString("0.000") + "m maoE=" + worstL[i].ToString("0.000")
                          + "m mira=" + worstAim[i].ToString("0.0") + "graus tempo=" + gameT.ToString("0.0") + "s");
                if (g.kind != want) Debug.LogError(tag + ": arma errada " + g.kind);
                if (g.ShotsFired < 2) Debug.LogError(tag + ": atirou " + g.ShotsFired + " vez(es) em " + gameT.ToString("0") + " s (estado " + e.state + ")");
                if (worstR[i] > 0.05f || worstL[i] > 0.06f) Debug.LogError(tag + ": mão longe da empunhadura (D " + worstR[i].ToString("0.000") + " m, E " + worstL[i].ToString("0.000") + " m)");
                if (worstAim[i] > 8f) Debug.LogError(tag + ": cano desviado " + worstAim[i].ToString("0.0") + " graus do alvo");
            }
            foreach (var e in men)
                if (e != null && e.IsAlive)
                    e.TakeDamage(new DamageInfo { amount = 100000f, point = e.transform.position + Vector3.up, direction = fwd, headshot = false, source = P.gameObject });
            yield return Wait(1f);
            foreach (var e in men)
            {
                var g = e != null && e.rig != null ? e.rig.gun : null;
                if (g != null && !g.Released) Debug.LogError("TLC_SMOKE combat " + g.kind + ": a arma não caiu na morte");
            }
            Debug.Log("TLC_SMOKE combat done");
        }

        static void Shot(Camera cam, Vector3 pos, Vector3 look, string path, float fov)
        {
            cam.fieldOfView = fov;
            cam.transform.position = pos;
            cam.transform.rotation = Quaternion.LookRotation(look - pos);
            Render(cam, path);
        }
    }
}
