using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;

namespace TheLastCounty
{
    /// <summary>
    /// Combat lab (-tlcWorldParts combate): Harper's pistol at the hip, aimed, firing and reloading; men who fall from different hits;
    /// the gun they drop, watched for seconds; and a gunfight with the gang's men, with what they did counted.
    /// </summary>
    public partial class SmokeTest
    {
        static IEnumerator CombatLab(PlayerController P, string dir)
        {
            bool shots = !string.IsNullOrEmpty(dir); string F(string n) => Path.Combine(dir, "mundo_combate_" + n + ".png");
            DayNight.I?.SetHour(10.5f);
            P.Teleport(P.SpawnPoint, 90f); yield return Wait(1f);
            KillNearbyEnemies(120f);
            var cam = new GameObject("CombatCam").AddComponent<Camera>(); cam.enabled = false; cam.CopyFrom(P.cam); cam.targetTexture = null; cam.nearClipPlane = 0.02f;
            var hub = P.Weapons; hub.Equip(0); yield return Wait(1.6f);
            yield return Settle(hub);
            var gun = hub.Current as Pistol;
            if (gun == null) { Debug.LogError("TLC_SMOKE combate: sem pistola"); yield break; }
            Time.captureFramerate = 60; yield return PistolShots(P, gun, cam, F, shots);
            Time.captureFramerate = 0;
            yield return Falls(P, cam, F, shots);
            yield return Firefight(P, cam, F, shots);
            Object.Destroy(cam.gameObject);
            P.Teleport(P.SpawnPoint, 90f); P.health = P.maxHealth;
        }

        static IEnumerator PistolShots(PlayerController P, Pistol gun, Camera cam, System.Func<string, string> F, bool shots)
        {
            string parts = string.Join(", ", gun.GetComponentsInChildren<Renderer>(false).Where(r => !(r is SkinnedMeshRenderer)).Select(r => r.name + "/" + (r.sharedMaterial != null ? r.sharedMaterial.name : "-")));
            Debug.Log("TLC_SMOKE combate pistola peças: " + parts);
            if (!parts.Contains("PH_pistol_slide")) Debug.LogError("TLC_SMOKE combate: o modelo novo da pistola não entrou");
            var arms = gun.GetComponentInChildren<FpsArms>(true); if (arms != null) Debug.Log("TLC_SMOKE combate mãos " + arms.DebugReport(P.cam.transform));
            yield return Frames(1, shots ? F("quadril") : null);
            var eye = P.cam.transform; int mask = cam.cullingMask; float fov = cam.fieldOfView; var flags = cam.clearFlags;
            cam.cullingMask = 1 << Layers.Viewmodel; cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = new Color(0.4f, 0.43f, 0.47f); cam.fieldOfView = 30f;
            if (shots)
                foreach (var v in new (string n, Vector3 at)[] { ("dir", new Vector3(0.62f, 0.02f, 0.35f)), ("esq", new Vector3(-0.5f, 0.05f, 0.35f)), ("cima", new Vector3(0.12f, 0.55f, 0.1f)), ("frente", new Vector3(0.4f, 0.05f, 1f)) })
                {
                    Vector3 c = gun.GetComponentsInChildren<Renderer>(false).First(r => r.name == "PH_pistol_frame").bounds.center;
                    cam.transform.position = eye.TransformPoint(v.at); cam.transform.rotation = Quaternion.LookRotation(c - cam.transform.position, eye.up); Render(cam, F("arma_" + v.n));
                }
            Pistol.LabAim = true; yield return Frames(40, shots ? F("mira") : null);
            for (int k = 0; k < 3; k++)
            {
                gun.LabFire(); yield return Frames(1, shots && k < 2 ? F("tiro_" + k) : null);
                yield return Frames(2, shots && k == 0 ? F("tiro_recuo") : null);
                yield return Frames(24);
            }
            Pistol.LabAim = false; yield return Frames(30);
            gun.LabFire(); yield return Frames(1, shots ? F("tiro_quadril") : null);
            yield return Frames(30);
            P.Inv.AmmoReserve = Mathf.Max(P.Inv.AmmoReserve, 30); gun.StartReload();
            float t = 0f; int done = 0; var at = new[] { 0.3f, 0.62f, 1.12f };
            while (t < 2f) { yield return new WaitForEndOfFrame(); t += Time.deltaTime; if (done < 3 && t >= at[done]) { if (shots) Capture(F("recarga_" + done)); done++; } yield return null; }
            cam.cullingMask = mask; cam.fieldOfView = fov; cam.clearFlags = flags;
        }

        /// <summary>Until the gun is up, then to the end of that frame: hands are placed after the gun, and software rendering makes frames long.</summary>
        static IEnumerator Settle(WeaponHub hub)
        {
            for (int i = 0; i < 400 && (hub.Current == null || hub.Current.Busy); i++) yield return null;
            for (int i = 0; i < 30; i++) yield return null;
        }
        static IEnumerator Frames(int n, string path = null) { for (int i = 0; i < n; i++) yield return null; yield return new WaitForEndOfFrame(); if (path != null) Capture(path); }

        static Vector3 Ahead(PlayerController P, float d, float side) { Vector3 p = P.SpawnPoint + Vector3.right * d + Vector3.forward * side; return WorldMap.Ground(new Vector2(p.x, p.z), 0.05f); }

        static IEnumerator Falls(PlayerController P, Camera cam, System.Func<string, string> F, bool shots)
        {
            var cases = new (string n, NpcGun gun, float height, Vector3 dir, float dmg, bool head)[] {
                ("peito", NpcGun.Pistol, 1.3f, Vector3.right, 34f, false), ("cabeca", NpcGun.Pistol, 1.68f, Vector3.right, 90f, true),
                ("lado", NpcGun.Rifle, 1.15f, new Vector3(0.3f, 0f, 1f).normalized, 80f, false), ("escopeta", NpcGun.Shotgun, 1.25f, Vector3.right, 120f, false) };
            for (int i = 0; i < cases.Length; i++)
            {
                var c = cases[i]; EnemyBase e = null; EnemyBase.TestGun = c.gun; Vector3 at = Ahead(P, 9f, (i - 1.5f) * 2.4f);
                try { e = EnemyBase.Spawn(EnemyType.Gunman, at, "lab_queda", null, false); } finally { EnemyBase.TestGun = NpcGun.None; }
                yield return Wait(0.9f);
                if (e == null || e.rig == null) { Debug.LogError("TLC_SMOKE combate queda " + c.n + ": sem homem"); continue; }
                var hold = e.rig.gun; var body = e.rig.human != null ? e.rig.human.body : null; float g = e.transform.position.y;
                Vector3 look = e.transform.position + Vector3.up * 0.6f; cam.fieldOfView = 46f; cam.transform.position = look + new Vector3(-3.1f, 0.9f, -1.5f); cam.transform.rotation = Quaternion.LookRotation(look - cam.transform.position);
                e.TakeDamage(new DamageInfo { amount = 1000f, point = e.transform.position + Vector3.up * c.height, normal = -c.dir, direction = c.dir, headshot = c.head, source = P.gameObject });
                float t = 0f; int done = 0; var ts = new[] { 0.18f, 0.45f, 0.9f, 3f }; float high = 0f;
                while (t < 5f) { yield return null; t += Time.deltaTime; if (t > 2f && body != null) high = Mathf.Max(high, body.spine.position.y - g); if (done < ts.Length && t >= ts[done]) { if (shots && (i < 2 || done == 1 || done == 3)) Render(cam, F("queda_" + c.n + "_" + done)); done++; } }
                var rag = e.rig.human != null ? e.rig.human.ragdoll : null;
                float low = body != null ? body.bones.Min(b => b.position.y) - g : 0f, away = body != null ? Vector3.Distance(body.spine.position.Flat(), at.Flat()) : 0f;
                Debug.Log("TLC_SMOKE combate queda " + c.n + " fisica=" + (rag != null) + " parou=" + (rag != null && rag.Frozen) + " tronco=" + high.ToString("0.00") + "m baixo=" + low.ToString("0.00") + "m longe=" + away.ToString("0.00") + "m");
                if (rag == null || !rag.Frozen) Debug.LogError("TLC_SMOKE combate queda " + c.n + ": corpo sem física ou ainda se mexendo");
                if (high > 0.75f || low < -0.6f || away > 4f) Debug.LogError("TLC_SMOKE combate queda " + c.n + ": corpo em posição impossível");
                if (hold != null && hold.gun != null) yield return Dropped(P, hold.gun, cam, F, shots, c.n, i == 0);
                else Debug.LogError("TLC_SMOKE combate queda " + c.n + ": arma sumiu");
            }
            Debug.Log("TLC_SMOKE combate corpos: iniciados=" + Ragdoll.Started + " assentados=" + Ragdoll.Settled + " velocidade máxima=" + Ragdoll.WorstSpeed.ToString("0.0") + " m/s");
        }

        /// <summary>The gun on the ground for four seconds: it does not move, nothing on it lights up, and the picture of it does not change.</summary>
        static IEnumerator Dropped(PlayerController P, Transform gun, Camera cam, System.Func<string, string> F, bool shots, string n, bool take)
        {
            var d = gun.GetComponent<DroppedGun>(); if (d == null) { Debug.LogError("TLC_SMOKE combate arma " + n + ": sem DroppedGun"); yield break; }
            var extra = gun.GetComponentsInChildren<Renderer>(true).Where(r => r.GetComponentInParent<MuzzleBlast>(true) != null || r.name == "Glint" || r is SkinnedMeshRenderer).Select(r => r.name).ToArray();
            int lights = gun.GetComponentsInChildren<Light>(true).Length, glints = Object.FindObjectsByType<Glint>(FindObjectsSortMode.None).Count(x => (x.transform.position - gun.position).sqrMagnitude < 9f);
            Vector3 p0 = gun.position; Quaternion r0 = gun.rotation; float moved = 0f, turned = 0f, lo = 999f, hi = 0f;
            Vector3 c = gun.position; foreach (var r in gun.GetComponentsInChildren<Renderer>(false)) { c = r.bounds.center; break; }
            cam.fieldOfView = 30f; cam.transform.position = c + new Vector3(-0.8f, 0.75f, -0.45f); cam.transform.rotation = Quaternion.LookRotation(c - cam.transform.position);
            for (int k = 0; k < 12; k++)
            {
                float v = Brightness(cam); lo = Mathf.Min(lo, v); hi = Mathf.Max(hi, v);
                moved = Mathf.Max(moved, Vector3.Distance(gun.position, p0)); turned = Mathf.Max(turned, Quaternion.Angle(gun.rotation, r0));
                if (shots && k == 0) Render(cam, F("chao_" + n));
                yield return Wait(0.33f);
            }
            float h = c.y - WorldMap.GroundHeight(c.x, c.z);
            Debug.Log("TLC_SMOKE combate arma no chão " + n + " andou=" + moved.ToString("0.0000") + "m girou=" + turned.ToString("0.00") + "° brilho=" + lo.ToString("0.0") + ".." + hi.ToString("0.0") + " luzes=" + lights + " brilhos=" + glints + " altura=" + h.ToString("0.00") + "m carga=" + (d.loot != null ? d.loot.displayName : "vazia") + " sobras=[" + string.Join(",", extra) + "]");
            if (extra.Length > 0 || lights > 0 || glints > 0) Debug.LogError("TLC_SMOKE combate arma " + n + ": ainda tem algo que brilha nela");
            if (moved > 0.01f || turned > 1f) Debug.LogError("TLC_SMOKE combate arma " + n + ": tremendo no chão");
            if (hi - lo > 4f) Debug.LogError("TLC_SMOKE combate arma " + n + ": a imagem pisca (" + lo.ToString("0.0") + ".." + hi.ToString("0.0") + ")");
            if (take)
            {
                if (d.loot == null) d.Fill(6);
                int before = P.Inv.AmmoReserve; d.loot.Interact(P); yield return null; yield return null;
                Debug.Log("TLC_SMOKE combate arma recolhida: munição " + before + " -> " + P.Inv.AmmoReserve);
                if (P.Inv.AmmoReserve <= before) Debug.LogError("TLC_SMOKE combate: recolher a munição da arma não deu nada");
            }
        }

        /// <summary>Mean brightness of the middle of the picture.</summary>
        static float Brightness(Camera cam)
        {
            var rt = RenderTexture.GetTemporary(320, 180, 24, RenderTextureFormat.ARGB32); var prev = cam.targetTexture; cam.targetTexture = rt; cam.Render(); cam.targetTexture = prev;
            var act = RenderTexture.active; RenderTexture.active = rt; var tex = new Texture2D(120, 90, TextureFormat.RGB24, false); tex.ReadPixels(new Rect(100, 45, 120, 90), 0, 0); tex.Apply(); RenderTexture.active = act; RenderTexture.ReleaseTemporary(rt);
            double s = 0; var px = tex.GetPixels32(); foreach (var q in px) s += q.r + q.g + q.b; Object.Destroy(tex); return (float)(s / (3.0 * px.Length));
        }

        /// <summary>Five of the first chapters' gunmen against Harper at the gas station, for 50 s, with bullets going past them and a few hits.</summary>
        static IEnumerator Firefight(PlayerController P, Camera cam, System.Func<string, string> F, bool shots)
        {
            Vector2 gs = WorldMap.GasStation; P.Teleport(WorldMap.Ground(gs + new Vector2(-30f, -6f), 0.1f), 90f); yield return Wait(2f); KillNearbyEnemies(150f);
            var men = new List<EnemyBase>(); foreach (var o in new[] { new Vector2(-12f, 2f), new Vector2(-9f, -10f), new Vector2(-6f, 8f), new Vector2(2f, -14f), new Vector2(-14f, 12f) }) men.Add(EnemyBase.Spawn(EnemyType.Gunman, WorldMap.Ground(gs + o, 0.05f), "lab_tiroteio", null, true));
            EnemyBase.Bursts = EnemyBase.Staggers = EnemyBase.Limps = EnemyBase.Ducks = EnemyBase.Strafes = EnemyBase.CoversTaken = EnemyBase.LabHits = 0; EnemyBase.LabDamage = 0f; float feet = -9f, feetSum = 0f; int feetN = 0; SoundBank.NearMisses = 0;
            float t = 0f, dmg = 0f, next = 3f, hit = 9f, cover = 0f, moving = 0f, total = 0f, photo = 6f; int n = 0, hits = 0; float end = Time.realtimeSinceStartup + 420f; P.health = P.maxHealth;
            while (t < 50f && Time.realtimeSinceStartup < end)
            {
                yield return null; float dt = Time.deltaTime; t += dt;
                dmg = EnemyBase.LabDamage; hits = EnemyBase.LabHits;
                var live = men.Where(e => e != null && e.IsAlive).ToList(); if (live.Count == 0) break;
                foreach (var e in live) { total += dt; if (e.state == AIState.Cover) cover += dt; if (t > 4f && Physics.Raycast(e.transform.position + Vector3.up * 0.7f, Vector3.down, out var fh, 2f, Layers.ShootMask & ~(1 << EnemyBase.EnemyLayer), QueryTriggerInteraction.Ignore)) { float gap = e.transform.position.y - fh.point.y; feet = Mathf.Max(feet, gap); feetSum += gap; feetN++; } if (e.agent != null && e.agent.enabled && e.agent.velocity.sqrMagnitude > 0.3f) moving += dt; }
                if (t > next) { next = t + 2.2f; var e = live[Random.Range(0, live.Count)]; Vector3 to = e.transform.position + Vector3.up * 1.4f + Vector3.forward * 0.9f; EnemyBase.BulletPassed(P.cam.transform.position, to + (to - P.cam.transform.position).normalized * 20f); }
                if (t > hit) { hit = t + 6f; var e = live[Random.Range(0, live.Count)]; var b = e.rig.human != null ? e.rig.human.body : null; if (b != null) { bool leg = n % 2 == 0; Vector3 p = leg ? (b.thighL.position + b.shinL.position) * 0.5f : (b.armR.position + b.foreR.position) * 0.5f; e.TakeDamage(new DamageInfo { amount = 15f, point = p, normal = -Vector3.right, direction = Vector3.right, source = P.gameObject }); } n++; }
                if (shots && t > photo && photo < 40f)
                {
                    photo += 8f; var e = live.OrderBy(x => x.state == AIState.Cover ? 0 : 1).First(); Vector3 look = e.transform.position + Vector3.up * 1.1f, to = (P.transform.position - look).Flat().normalized;
                    cam.fieldOfView = 50f; cam.transform.position = look + to * 3.6f + Vector3.Cross(Vector3.up, to) * 1.8f + Vector3.up * 0.5f; cam.transform.rotation = Quaternion.LookRotation(look - cam.transform.position); if (e.rig.human != null && e.rig.human.crouched) Debug.Log("TLC_SMOKE combate joelho: sobra corrigida=" + e.rig.human.KneelGap.ToString("0.000") + "m"); Render(cam, F("tiroteio_" + (int)t + "_" + e.state));
                    P.cam.transform.rotation = Quaternion.LookRotation(look - P.cam.transform.position); Capture(F("visao_" + (int)t));
                }
            }
            int fired = men.Where(e => e != null && e.rig != null && e.rig.gun != null).Sum(e => e.rig.gun.ShotsFired);
            Debug.Log("TLC_SMOKE combate tiroteio armas=" + string.Join(",", men.Where(e => e != null).Select(e => e.Gun.ToString())));
            Debug.Log("TLC_SMOKE combate tiroteio tempo=" + t.ToString("0") + "s tiros=" + fired + " acertos=" + hits + " dano=" + dmg.ToString("0") + " (" + (dmg / Mathf.Max(1f, t)).ToString("0.0") + "/s) rajadas=" + EnemyBase.Bursts + " cobertura=" + (cover / Mathf.Max(0.1f, total) * 100f).ToString("0") + "% em movimento=" + (moving / Mathf.Max(0.1f, total) * 100f).ToString("0") + "% coberturas=" + EnemyBase.CoversTaken + " passos=" + EnemyBase.Strafes + " abaixou=" + EnemyBase.Ducks + " cambaleou=" + EnemyBase.Staggers + " mancou=" + EnemyBase.Limps + " zunidos=" + SoundBank.NearMisses + " pés acima do chão=" + (feetSum / Mathf.Max(1, feetN)).ToString("0.000") + "m (máx " + feet.ToString("0.00") + ")");
            if (feetSum / Mathf.Max(1, feetN) > 0.04f) Debug.LogError("TLC_SMOKE combate tiroteio: homens flutuando");
            if (hits == 0) Debug.LogError("TLC_SMOKE combate tiroteio: ninguém acerta o Harper");
            if (fired < 15 || EnemyBase.Bursts < 3) Debug.LogError("TLC_SMOKE combate tiroteio: os homens quase não atiraram");
            if (EnemyBase.CoversTaken == 0) Debug.LogError("TLC_SMOKE combate tiroteio: ninguém procurou abrigo");
            if (EnemyBase.Limps == 0 || EnemyBase.Staggers == 0) Debug.LogError("TLC_SMOKE combate tiroteio: ninguém reagiu ao tiro na perna");
            foreach (var e in men) if (e != null && e.IsAlive) e.TakeDamage(new DamageInfo { amount = 1000f, point = e.transform.position + Vector3.up * 1.2f, direction = Vector3.right, source = P.gameObject });
            yield return Wait(3f);
        }
    }
}
