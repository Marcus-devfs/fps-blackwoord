using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace TheLastCounty
{
    /// <summary>Ashford's streets left to run by themselves for minutes: nobody touches, stops for good or floats; hold-ups that play out unprovoked.</summary>
    public partial class SmokeTest
    {
        static IEnumerator TrafficLab(PlayerController P, Func<string, string> F, bool shots)
        {
            var life = AshfordLife.I; var truck = Vehicle.PlayerTruck; if (life == null || truck == null) { Debug.LogError("TLC_SMOKE world: sem tráfego em Ashford"); yield break; }
            DayNight.I?.SetHour(9f); LivingCounty.I?.ClearAll(); float cond = truck.Condition;
            // a parked car's hood is not the ground
            foreach (var o in Props.ParkedCars.Where(c => c.name != "PlayerTruck" && c.c.x > 830f && c.c.x < 960f && c.c.y > 10f && c.c.y < 30f))
            {
                Props.CarPose(WorldMap.Ground(o.c), o.yaw, 1.48f, 0.78f, null, out float y, out _); float g = Mathf.Max(WorldMap.GroundHeight(o.c.x, o.c.y), WorldMap.RoadSurface(o.c.x, o.c.y));
                if (y > g + 0.36f) Debug.LogError("TLC_SMOKE world: carro parado sobre outro em " + o.c + " (" + (y - g).ToString("0.00") + " m)");
            }
            bool cam = P.cam.enabled; P.cam.enabled = false; bool lab = labCam.enabled; labCam.enabled = false;
            foreach (var phase in new[] { "livre", "caminhonete na pista", "pedestre na pista" })
            {
                var stand = new Vector2(phase[0] == 'p' ? 905f : 880f, phase[0] == 'p' ? 18.2f : 29f); P.Teleport(WorldMap.Ground(stand, 0.1f), 180f);
                if (phase[0] == 'c') { truck.PlaceAt(new Vector3(925f, WorldMap.RoadSurface(925f, 18.2f) + 0.5f, 18.2f), 90f); Physics.SyncTransforms(); }
                var ds = life.Drivers.Where(d => d.go != null).ToList(); var run = ds.ToDictionary(d => d, d => 0f); var last = ds.ToDictionary(d => d, d => d.go.transform.position); var still = ds.ToDictionary(d => d, d => 0f); var worst = ds.ToDictionary(d => d, d => 0f);
                int touches = 0, floats = 0, passes = ds.Sum(d => d.Passes), backs = ds.Sum(d => d.Backs), moves = ds.Sum(d => d.Moves); float t = 0f, next = 0f, dur = phase[0] == 'l' ? 260f : 130f, real = Time.realtimeSinceStartup; int shot = 0; string who = "";
                while (t < dur && Time.realtimeSinceStartup - real < 260f)
                {
                    float dt = Time.deltaTime; t += dt; next -= dt; yield return null; if (next > 0f) continue; next = 0.25f;
                    foreach (var d in ds)
                    {
                        if (!d.go.activeInHierarchy) continue; Vector3 p = d.go.transform.position; float m = Ext.FlatDistance(p, last[d]); if (m < 20f) run[d] += m; last[d] = p;
                        still[d] = m < 0.05f && d.wait <= 0f ? still[d] + 0.25f : 0f; worst[d] = Mathf.Max(worst[d], still[d]);
                        if (RoadVehicle.Occupied(p, d.go.transform.eulerAngles.y, d.body.halfLen - 0.1f, d.body.halfW - 0.05f, d.go.transform, -0.05f)) { touches++; if (who.Length < 200) { var o = RoadVehicle.All.Where(x => x != null && x.transform != d.go.transform).OrderBy(x => x.Distance(p)).First(); who += " " + d.go.name + "@" + p.ToString("0.0") + " giro " + d.go.transform.eulerAngles.y.ToString("0") + " com " + o.name + "@" + o.transform.position.ToString("0.0") + " giro " + o.transform.eulerAngles.y.ToString("0"); } }
                        float g = Props.WheelGround(p.x, p.z, d.go.transform); if (Mathf.Abs(p.y - g) > 0.3f) { floats++; if (floats < 4) Debug.Log("TLC_SMOKE world transito altura " + d.go.name + " em " + p.ToString("0") + ": " + (p.y - g).ToString("0.00")); }
                    }
                    if (shots && t > dur * (shot + 1) / 4f && shot < 3)
                    {
                        shot++; var c = ds.Where(d => d.go.activeInHierarchy).OrderBy(d => (d.go.transform.position - new Vector3(910f, 0f, 20f)).sqrMagnitude).First().go.transform; labCam.fieldOfView = 55f; labCam.tag = "MainCamera"; labCam.enabled = true;
                        // what is drawn depends on the main camera (districts, small things): give it a second here, then photograph a finished frame
                        for (float w = 0f; w < 1.2f; w += Time.deltaTime) { labCam.transform.position = c.position + new Vector3(-13f, 6.5f, c.position.z > 20f ? -2f : 2f); labCam.transform.LookAt(c.position); yield return null; }
                        yield return new WaitForEndOfFrame(); labCam.transform.position = c.position + new Vector3(-13f, 6.5f, c.position.z > 20f ? -2f : 2f); labCam.transform.LookAt(c.position); Render(labCam, F("9" + "lcp".IndexOf(phase[0]) + "_transito_" + shot)); labCam.enabled = false; labCam.tag = "Untagged";
                        if (shot == 1) foreach (var b in BuildingBuilder.Built.Where(b => b.Value.root != null).OrderBy(b => (b.Value.root.position - c.position).sqrMagnitude).Take(3))
                        {
                            var r = b.Value.root.GetComponentsInChildren<MeshRenderer>(true).FirstOrDefault(x => x.name.EndsWith("_mesh"));
                            Debug.Log("TLC_SMOKE world transito construção " + b.Key.name + " raiz=" + b.Value.root.gameObject.activeInHierarchy + " em " + b.Value.root.position.ToString("0") + (r == null ? " sem malha" : " ligada=" + r.enabled + " ativa=" + r.gameObject.activeInHierarchy + " cortada=" + r.forceRenderingOff + " visível=" + r.isVisible + " camada=" + r.gameObject.layer + " limites=" + r.bounds + " lote=" + r.isPartOfStaticBatch));
                        }
                    }
                }
                passes = ds.Sum(d => d.Passes) - passes; backs = ds.Sum(d => d.Backs) - backs; moves = ds.Sum(d => d.Moves) - moves;
                Debug.Log("TLC_SMOKE world transito [" + phase + "] " + t.ToString("0") + "s encostos=" + touches + " fora do chão=" + floats + " ultrapassagens=" + passes + " rés=" + backs + " realocados=" + moves + who);
                foreach (var d in ds) if (d.go.activeInHierarchy)
                {
                    Debug.Log("TLC_SMOKE world transito [" + phase + "] " + d.go.name + " andou=" + run[d].ToString("0") + "m parado(max)=" + worst[d].ToString("0") + "s em " + d.go.transform.position.ToString("0"));
                    if (phase[0] != 'l' && run[d] < 150f) Debug.LogError("TLC_SMOKE world: " + d.go.name + " andou só " + run[d].ToString("0") + " m (" + phase + ")");
                    if (worst[d] > 45f) Debug.LogError("TLC_SMOKE world: " + d.go.name + " parado " + worst[d].ToString("0") + " s no trânsito (" + phase + ")");
                    if (phase[0] == 'l' && run[d] < 250f) Debug.LogError("TLC_SMOKE world: " + d.go.name + " andou só " + run[d].ToString("0") + " m em " + t.ToString("0") + " s");
                }
                if (touches > 0) Debug.LogError("TLC_SMOKE world: carros encostados no trânsito (" + phase + "): " + touches); if (floats > 0) Debug.LogError("TLC_SMOKE world: carros fora do chão (" + phase + "): " + floats);
                if (phase[0] == 'c') { if (passes == 0) Debug.LogError("TLC_SMOKE world: ninguém contornou a caminhonete parada"); if (truck.Condition < cond - 0.5f) Debug.LogError("TLC_SMOKE world: a caminhonete parada foi batida"); truck.PlaceAt(new Vector3(700f, WorldMap.RoadSurface(700f, 26f) + 0.5f, 26f), 90f); Physics.SyncTransforms(); }
            }
            P.cam.enabled = cam; labCam.enabled = lab;
        }

        /// <summary>Every standing car of the county: how high its tyres are over what is under them.</summary>
        static void WheelsLab()
        {
            Physics.SyncTransforms(); int n = 0, up = 0, down = 0; float worst = 0f;
            foreach (var c in CarWheels.All.Where(c => c != null && c.transform.position.y > -100f && c.GetComponentInParent<Vehicle>() == null).ToArray())
            {
                float sum = 0f; for (int i = 0; i < c.Count; i++) { Vector3 u = c.Under(i); sum += u.y - Props.WheelGround(u.x, u.z, c.transform); }
                float gap = sum / c.Count; n++; if (gap > worst) worst = gap; if (gap > 0.15f) up++; else if (gap < -0.2f) down++;
                if (gap > 0.15f || gap < -0.2f) Debug.Log("TLC_SMOKE world rodas " + c.name + " em " + c.transform.position.ToString("0.0") + " a " + gap.ToString("0.00") + " m do chão, inclinação " + Vector3.Angle(c.transform.up, Vector3.up).ToString("0") + "°");
            }
            Debug.Log("TLC_SMOKE world rodas: " + n + " carros, no ar=" + up + " enterrados=" + down + " pior=" + worst.ToString("0.00") + " m");
            if (n == 0) Debug.LogError("TLC_SMOKE world: nenhum carro conferido"); if (up > 0) Debug.LogError("TLC_SMOKE world: carros flutuando: " + up);
        }

        /// <summary>A robbery at Route 9's diner that nobody interrupts, then one that hears a shot.</summary>
        static IEnumerator HoldupLab(PlayerController P, Func<string, string> F, bool shots)
        {
            var lc = LivingCounty.I; if (lc == null) { Debug.LogError("TLC_SMOKE world: condado vivo ausente"); yield break; }
            WheelsLab(); DayNight.I?.SetHour(10f); HumanAnimator.LabLive = true;
            foreach (var run in new[] { "sozinho", "tiro" })
            {
                LcScene s = null;
                for (int k = 0; k < 14; k++)
                {
                    lc.ClearAll(); P.Teleport(WorldMap.Ground(new Vector2(984f, 29f), 0.1f), 85f); yield return GameWait(0.3f);
                    if (lc.Stage(LcKind.AssaltoLoja, true)) { s = lc.Scenes[lc.Scenes.Count - 1]; if (s.placeId == "rota9") break; } s = null;
                }
                if (s == null) { Debug.LogError("TLC_SMOKE world: assalto não montado na lanchonete"); continue; }
                var car = s.cars.FirstOrDefault(); if (car == null) { Debug.LogError("TLC_SMOKE world: assalto sem carro de fuga"); continue; }
                WorldMap.DistanceToRoad(LC.V2(car.transform.position), WorldMap.Roads[0], out Vector2 mid); float off = Vector2.Distance(mid, LC.V2(car.transform.position)); bool walled = RoadVehicle.Walled(car.transform.position, car.transform.eulerAngles.y, 2.2f, 0.9f, car.transform);
                Debug.Log("TLC_SMOKE world assalto carro a " + off.ToString("0.0") + " m do meio da pista, dentro de algo=" + walled); if (off < 5.2f || walled) Debug.LogError("TLC_SMOKE world: carro de fuga na pista ou dentro de algo");
                var men = s.crooks.ToList(); var from = men.Select(m => m.transform.position).ToArray(); var far = new float[men.Count]; Vector3 car0 = car.transform.position; float t = 0f, leftAt = -1f, real = Time.realtimeSinceStartup; int pics = 0; s.seen = true;
                if (run == "tiro") { yield return GameWait(3f); GameEvents.MakeNoise(P.transform.position, 70f); yield return GameWait(1.5f); Debug.Log("TLC_SMOKE world assalto tiro perto: reagiram=" + s.fight); if (!s.fight) Debug.LogError("TLC_SMOKE world: assaltantes ignoraram um tiro ao lado"); lc.ClearAll(); foreach (var e in EnemyBase.All.ToArray()) if (e != null && e.group == s.group) Destroy(e.gameObject); continue; }
                bool c0 = labCam.enabled; labCam.enabled = false;
                while (t < 75f && Time.realtimeSinceStartup - real < 260f && (leftAt < 0f || t < leftAt + 16f && LC.Flat(car.transform.position, car0) < 60f))
                {
                    t += Time.deltaTime; yield return null; for (int i = 0; i < men.Count; i++) if (men[i] != null) far[i] = Mathf.Max(far[i], LC.Flat(men[i].transform.position, from[i]));
                    if (leftAt < 0f && s.over) leftAt = t;
                    if (shots && t > new[] { 4f, 14f, 999f }[Mathf.Min(2, pics)]) { pics++; Around(F("93_assalto_" + pics), true, s.pos, 200f + pics * 25f, 9f, 2.2f, 1f, 55f); }
                    if (shots && s.leaving && pics < 9) { pics = 9; yield return GameWait(1.2f); WheelsLab(); Around(F("93_assalto_fuga"), true, car.transform.position, 215f, 9f, 2.2f, 1f, 55f); }
                }
                labCam.enabled = c0; float gone = LC.Flat(car.transform.position, car0);
                Debug.Log("TLC_SMOKE world assalto sozinho: homens andaram=" + string.Join("/", far.Select(x => x.ToString("0.0"))) + " m, saíram em " + leftAt.ToString("0") + "s, carro a " + gone.ToString("0") + " m em " + (t - leftAt).ToString("0") + "s, detido por '" + (car.GetComponent<LcMover>()?.HeldBy ?? "") + "'");
                if (far.Any(x => x < 1.2f)) Debug.LogError("TLC_SMOKE world: assaltante parado feito estátua"); if (leftAt < 0f || gone < 50f) Debug.LogError("TLC_SMOKE world: os assaltantes não fugiram (saiu=" + leftAt.ToString("0") + "s, carro a " + gone.ToString("0") + " m)");
                // somebody called: the patrol car comes, passes and goes after them
                if (run == "sozinho") { bool came = LawDirector.I != null && LawDirector.I.Unit != null, after = false; float t1 = 0f, r1 = Time.realtimeSinceStartup; while (came && !after && t1 < 70f && Time.realtimeSinceStartup - r1 < 200f) { t1 += Time.deltaTime; yield return null; after = LawDirector.I.Unit != null && LawDirector.I.Unit.Pursuing; if (LawDirector.I.Unit == null) break; } if (after) Debug.Log("TLC_SMOKE world assalto perseguição começou " + t1.ToString("0") + "s depois da fuga"); else Debug.LogError("TLC_SMOKE world: assalto sem perseguição (viatura veio=" + came + ")"); }
            }
            lc.ClearAll(); LawDirector.I?.Unit?.Dismiss(); HumanAnimator.LabLive = false;
        }
    }
}
