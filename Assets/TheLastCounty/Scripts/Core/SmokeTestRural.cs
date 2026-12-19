using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace TheLastCounty
{
    /// <summary>
    /// The rural region between the towns (Vale do Cedro): the places exist and stand on their lots off the road, the
    /// slope works really close Route 9, the creek bridges carry the road, the valley traffic runs both ways (trucks
    /// included) with rolling, steering wheels and pulls into the places, every road occurrence can be staged on the
    /// shoulder (grounded, off the asphalt) and the director never repeats itself, far places are streamed out, the
    /// night has headlights and stays within the light budget, and the frame time in the valley is logged.
    /// The player, the truck and the clock are put back afterwards; nothing here touches a save.
    /// </summary>
    public partial class SmokeTest
    {
        static IEnumerator RuralCheck(string dir)
        {
            var wb = WorldBuilder.I;
            var P = PlayerController.I;
            var truck = Vehicle.PlayerTruck;
            if (wb == null || P == null) { Debug.LogError("TLC_SMOKE rural: mundo ou jogador ausente"); yield break; }
            var R = wb.Refs;
            if (P.InVehicle && truck != null) { truck.Exit(); yield return Wait(0.5f); }
            Vector3 p0 = P.transform.position; float yaw0 = P.transform.eulerAngles.y;
            Vector3 t0 = truck != null ? truck.transform.position : Vector3.zero; float tyaw0 = truck != null ? truck.transform.eulerAngles.y : 0f;
            bool snap = !string.IsNullOrEmpty(dir);
            if (snap) System.IO.Directory.CreateDirectory(dir);
            Vector3 G(Vector2 p, float up = 0.1f) => WorldMap.Ground(p, up);
            IEnumerator Shot(string name, Vector3 pos, Vector3 look, float hour, float settle = 2f)
            {
                DayNight.I?.SetHour(hour);
                P.Teleport(pos, Mathf.Atan2(look.x - pos.x, look.z - pos.z) * Mathf.Rad2Deg);
                yield return GameWait(settle);
                KillNearbyEnemies(80f);
                if (snap) Capture(System.IO.Path.Combine(dir, name + ".png"));
            }

            // ---- 1. the region: route, places, spots, bridges, side roads
            int pois = WorldMap.Pois.Count, spots = R.valleySpots.Count, bridges = WorldMap.CreekBridges.Count;
            int sideRoads = 0; foreach (var r in WorldMap.Roads) if (r.name.StartsWith("Entrada") || r.name.StartsWith("Trilha")) sideRoads++;
            var kinds = new HashSet<string>(); foreach (var s in R.valleySpots) kinds.Add(s.kind);
            Debug.Log("TLC_SMOKE rural region routeKm=" + (WorldMap.ValleyLength / 1000f).ToString("0.00") + " pois=" + pois + " spots=" + spots + " spotKinds=" + string.Join(",", kinds)
                + " creekBridges=" + bridges + " sideRoads=" + sideRoads + " roots=" + R.valleyPoiRoots.Count + " lights=" + R.valleyLights.Count + " works=" + (R.slopeWorks != null));
            if (R.valleyRoot == null) Debug.LogError("TLC_SMOKE rural: a região do vale não foi montada");
            if (WorldMap.ValleyLength < 3000f) Debug.LogError("TLC_SMOKE rural: estrada do vale curta demais (" + WorldMap.ValleyLength.ToString("0") + " m)");
            foreach (var id in new[] { "mirante", "miller", "casa_oeste", "posto", "loja", "diner", "oficina", "casa_sul", "dawson", "cabana", "caminhoes", "prainha", "lagoa" })
                if (WorldMap.PoiById(id) == null) Debug.LogError("TLC_SMOKE rural: lugar " + id + " ausente");
            foreach (var k in new[] { "bomba", "caixa", "estacionamento", "caminhao", "mesa", "balcao", "mecanico", "morador" })
                if (!kinds.Contains(k)) Debug.LogError("TLC_SMOKE rural: nenhum ponto '" + k + "' para NPCs futuros");
            if (bridges < 2) Debug.LogError("TLC_SMOKE rural: só " + bridges + " pontes sobre os riachos");
            if (sideRoads < 4) Debug.LogError("TLC_SMOKE rural: só " + sideRoads + " estradas de terra laterais");
            if (R.ruralPumps == null || R.ruralGarage == null) Debug.LogError("TLC_SMOKE rural: posto ou oficina sem serviço");
            // distances between the places along the route (for the report)
            var sorted = new List<WorldMap.Poi>(); foreach (var p in WorldMap.Pois) if (p.side != 0) sorted.Add(p);
            sorted.Sort((a, b) => a.s.CompareTo(b.s));
            string chain = ""; float prev = 0f;
            foreach (var p in sorted) { chain += p.id + "@" + (p.s / 1000f).ToString("0.00") + "km(+" + ((p.s - prev) / 1000f).ToString("0.00") + ") "; prev = p.s; }
            Debug.Log("TLC_SMOKE rural spacing " + chain + "fim@" + (WorldMap.ValleyLength / 1000f).ToString("0.00") + "km");

            // ---- 2. buildings on their lots: no floating foundation, no ground through the floor, off the asphalt
            int buildings = 0, grounded = 0, offRoad = 0;
            for (int bi = 0; bi < R.valleyBuildings.Count; bi++)
            {
                var t = R.valleyBuildings[bi];
                if (t == null) continue;
                buildings++;
                Vector2 size = bi < R.valleyBuildingSize.Count ? R.valleyBuildingSize[bi] : new Vector2(8f, 8f);
                float floor = t.position.y, worstUp = -99f, worstDown = 99f;
                float hx = size.x * 0.5f - 0.6f, hz = size.y * 0.5f - 0.6f;
                bool road = false; string roadName = "";
                for (int i = 0; i < 9; i++)
                {
                    float sx = (i % 3) - 1, sz = (i / 3) - 1;
                    Vector3 p = t.position + t.right * hx * sx + t.forward * hz * sz;
                    float g = WorldMap.GroundHeight(p.x, p.z);
                    worstUp = Mathf.Max(worstUp, g - floor);
                    worstDown = Mathf.Min(worstDown, g - floor);
                    foreach (var r in WorldMap.Roads)
                        if (r.asphalt && WorldMap.DistanceToRoad(new Vector2(p.x, p.z), r, out _) < r.width * 0.5f) { road = true; roadName = r.name; }
                }
                if (worstUp < 0.12f && worstDown > -2.3f) grounded++;
                else Debug.LogError("TLC_SMOKE rural prédio " + t.name + " em " + t.position.ToString("0") + " fora do chão: terreno de " + worstDown.ToString("0.00") + " a " + worstUp.ToString("0.00") + " m do piso");
                if (!road) offRoad++; else Debug.LogError("TLC_SMOKE rural prédio " + t.name + " em " + t.position.ToString("0") + " invade a " + roadName);
            }
            Debug.Log("TLC_SMOKE rural buildings=" + buildings + " grounded=" + grounded + " offRoad=" + offRoad);
            if (buildings < 12) Debug.LogError("TLC_SMOKE rural: só " + buildings + " construções no vale (esperado 12)");

            // ---- 3. the slope works stop a vehicle on Route 9, from both sides
            if (truck != null)
            {
                float cond0 = truck.Condition, fuel0 = truck.Fuel;
                truck.Repair(); truck.Refuel(100f);
                var r9 = WorldMap.Roads[0];
                foreach (float sign in new[] { 1f, -1f })
                {
                    float x = WorldMap.SlopeWorks.x - sign * 22f;
                    WorldMap.DistanceToRoad(new Vector2(x, WorldMap.SlopeWorks.y), r9, out Vector2 at);
                    truck.PlaceAt(WorldMap.Ground(at, 0.6f), sign > 0 ? 90f : 270f);
                    yield return Wait(0.6f);
                    truck.Enter(P);
                    float startX = truck.transform.position.x;
                    float tt = 0f, reach = sign > 0 ? float.MinValue : float.MaxValue;
                    while (tt < 9f)
                    {
                        tt += Time.deltaTime;
                        float thr = truck.SpeedKmh > 14f ? 0f : 1f;
                        Vehicle.DebugDrive = new Vector2(0f, thr);
                        reach = sign > 0 ? Mathf.Max(reach, truck.transform.position.x) : Mathf.Min(reach, truck.transform.position.x);
                        yield return null;
                    }
                    Vehicle.DebugDrive = Vector2.zero;
                    yield return Wait(0.5f);
                    Vehicle.DebugDrive = null;
                    truck.Exit();
                    float gap = sign > 0 ? WorldMap.SlopeWorks.x - reach : reach - WorldMap.SlopeWorks.x;
                    Debug.Log("TLC_SMOKE rural works " + (sign > 0 ? "from_west" : "from_east") + " closestX=" + reach.ToString("0.0") + " gap=" + gap.ToString("0.0") + "m");
                    // it must really have driven up to the works (a truck that never moved proves nothing)
                    // the concrete barriers 9.5 m before the mound stop it first: ~9-10 m from the 22 m start
                    if (Mathf.Abs(reach - startX) < 6f) Debug.LogError("TLC_SMOKE rural: a caminhonete não chegou às obras (andou " + Mathf.Abs(reach - startX).ToString("0.0") + " m)");
                    if (gap < 2f) Debug.LogError("TLC_SMOKE rural: a caminhonete atravessou as obras da Rota 9 vindo do " + (sign > 0 ? "oeste" : "leste"));
                }
                truck.SetState(fuel0, cond0);
                yield return Wait(0.5f);
            }

            // ---- 4. the valley traffic: both ways, trucks, wheels, pulling into places
            var life = RuralLife.I;
            if (life == null) Debug.LogError("TLC_SMOKE rural: tráfego do vale ausente");
            else
            {
                var posto = WorldMap.PoiById("posto");
                DayNight.I?.SetHour(11f);
                // watch from across the road: standing in the station's yard put the observer in the path of the cars
                // pulling in, and they (rightly) waited for him for good
                Vector2 toPosto = (posto.pos - posto.roadPt).normalized;
                P.Teleport(G(posto.roadPt - toPosto * 14f), Mathf.Atan2(toPosto.x, toPosto.y) * Mathf.Rad2Deg);
                yield return GameWait(1.5f);
                var riders = new List<RuralLife.Rider>(life.Riders);
                var start = new Dictionary<RuralLife.Rider, Vector3>();
                var trav0 = new Dictionary<RuralLife.Rider, float>();
                var atStop = new Dictionary<RuralLife.Rider, int>();   // samples spent waiting at a place (pumps, lots, truck stop: up to ~60 s)
                int samples = 0;   // distance driven before the window (a car that waits through it at a stop has not moved)
                var rolled = new Dictionary<RuralLife.Rider, float>(); var lastRoll = new Dictionary<RuralLife.Rider, float>(); var steered = new Dictionary<RuralLife.Rider, float>();
                int toAsh = 0, toBw = 0, trucks = 0, rigged = 0, solid = 0, needRig = 0;
                foreach (var r in riders)
                {
                    start[r] = r.go.transform.position; trav0[r] = r.travelled;
                    var w = r.go.GetComponent<CarWheels>();
                    rolled[r] = 0f; steered[r] = 0f; lastRoll[r] = w != null ? w.Roll : 0f;
                    if (life.TowardAshford(r)) toAsh++; else toBw++;
                    if (r.truck) trucks++;
                    // wheels are rigged on the valley's own vehicles and on every car with a realistic shell (as in Ashford)
                    bool wantRig = r.type == "Semi" || r.type == "BoxTruck" || r.type == "Van" || r.go.transform.Find("ExternalShell") != null;
                    if (wantRig) needRig++;
                    if (wantRig && w != null && w.Count >= 4 && w.FrontCount == 2) rigged++;
                    foreach (var c in r.go.GetComponentsInChildren<Collider>()) if (c.enabled && !c.isTrigger) { solid++; break; }
                }
                int stops0 = life.StopsMade, det0 = life.DetoursStarted;
                float offLane = 0f; string offWho = "";
                for (int k = 0; k < 180; k++)
                {
                    yield return GameWait(0.5f);
                    samples++;
                    foreach (var r in riders)
                    {
                        if (r.wait > 0f && RuralLife.InDetour(r)) { atStop.TryGetValue(r, out int ws); atStop[r] = ws + 1; }
                        var w = r.go.GetComponent<CarWheels>();
                        if (w != null) { rolled[r] += Mathf.Abs(Mathf.DeltaAngle(lastRoll[r], w.Roll)); lastRoll[r] = w.Roll; steered[r] = Mathf.Max(steered[r], Mathf.Abs(w.Steer)); }
                        // on the road (or on its way into a place), never floating or sunk
                        Vector3 q = r.go.transform.position;
                        if (r.go.activeSelf && !RuralLife.InDetour(r))
                        {
                            float dy = Mathf.Abs(q.y - WorldMap.RoadSurface(q.x, q.z) - 0.1f);
                            if (dy > 0.6f && dy > offLane) { offLane = dy; offWho = r.type + " em " + q.ToString("0"); }
                        }
                    }
                    if (k >= 60 && life.DetoursStarted > det0 && life.StopsMade > stops0) break;
                }
                int movers = 0, rolling = 0, steering = 0, parked = 0;
                foreach (var r in riders)
                {
                    float d = Vector3.Distance(r.go.transform.position, start[r]);
                    bool moved = d > 20f || r.travelled - trav0[r] > 20f;
                    if (moved) movers++;
                    else if (atStop.TryGetValue(r, out int ws2) && ws2 >= samples - 2) parked++;   // stood at a place the whole window
                    if (moved && (r.go.GetComponent<CarWheels>() == null || rolled[r] > 360f)) rolling++;
                    if (steered[r] > 2f) steering++;
                    Debug.Log("TLC_SMOKE rural traffic " + r.type + " toAshford=" + life.TowardAshford(r) + " moved=" + (r.travelled - trav0[r]).ToString("0") + "m rolled=" + rolled[r].ToString("0") + "deg maxSteer=" + steered[r].ToString("0.0") + " at=" + r.go.transform.position.ToString("0"));
                }
                Debug.Log("TLC_SMOKE rural traffic riders=" + riders.Count + " reserve=" + life.ReserveCount + " toAshford=" + toAsh + " toBlackwood=" + toBw  + " trucks=" + trucks + " rigged=" + rigged + "/" + needRig + " solid=" + solid
                    + " moved=" + movers + " rolling=" + rolling + " steering=" + steering + " detours=" + (life.DetoursStarted - det0) + " stops=" + (life.StopsMade - stops0) + " swaps=" + life.Swaps + " unjams=" + life.Unjams + " parkedAtPlaces=" + parked + " windowSamples=" + samples + " worstOffRoad=" + offLane.ToString("0.00"));
                if (riders.Count < 8) Debug.LogError("TLC_SMOKE rural: só " + riders.Count + " veículos na estrada do vale");
                if (toAsh == 0 || toBw == 0) Debug.LogError("TLC_SMOKE rural: tráfego em um sentido só (" + toAsh + " / " + toBw + ")");
                if (trucks == 0) Debug.LogError("TLC_SMOKE rural: nenhum caminhão no tráfego");
                if (rigged < needRig) Debug.LogError("TLC_SMOKE rural: " + (needRig - rigged) + " veículo(s) sem rodas montadas (2 dianteiras)");
                if (solid < riders.Count) Debug.LogError("TLC_SMOKE rural: veículo do vale sem colisor");
                if (movers + parked < riders.Count - 1) Debug.LogError("TLC_SMOKE rural: só " + movers + " de " + riders.Count + " veículos andaram (" + parked + " parados num estabelecimento a janela inteira)");
                if (rolling < movers) Debug.LogError("TLC_SMOKE rural: " + (movers - rolling) + " veículo(s) andando com as rodas paradas");
                if (steering == 0) Debug.LogError("TLC_SMOKE rural: nenhuma roda dianteira esterçou nas curvas do vale");
                if (life.DetoursStarted == det0) Debug.LogError("TLC_SMOKE rural: nenhum veículo entrou em um posto, loja ou parada em 90 s");
                if (offLane > 0f) Debug.LogError("TLC_SMOKE rural: veículo fora da pista (" + offLane.ToString("0.00") + " m) — " + offWho);
            }

            // ---- 5. road occurrences: each kind staged, grounded on the shoulder; the director never repeats itself
            var ev = life != null ? life.Events : null;
            if (ev == null) Debug.LogError("TLC_SMOKE rural: ocorrências de estrada ausentes");
            else
            {
                // keep the director quiet (it works only with the player in the valley): Ashford's main street
                P.Teleport(G(WorldMap.AshTown + new Vector2(-30f, -4f)), 90f);
                yield return GameWait(1f);
                foreach (var a in new List<RoadEventInstance>(ev.Active)) ev.End(a);
                var seen = new HashSet<RoadEventKind>();
                int staged = 0, ok = 0, n = 0;
                foreach (var def in new List<RoadEventDef>(ev.Defs))
                {
                    DayNight.I?.SetHour(def.nightOnly ? 22.5f : 10f);
                    float s = def.isFixed ? def.fixedS : 400f + (n++ * 337f) % (WorldMap.ValleyLength - 800f);
                    var inst = ev.Spawn(def, s, def.isFixed ? def.fixedSide : (n % 2 == 0 ? 1 : -1));
                    if (inst == null) { Debug.LogError("TLC_SMOKE rural: ocorrência " + def.id + " não pôde ser montada"); continue; }
                    inst.hold = true;   // the player is in Ashford: the director would clear it as too far away
                    staged++; seen.Add(def.kind);
                    yield return GameWait(0.3f);
                    Physics.SyncTransforms();
                    // what was put there: on the ground, off the asphalt
                    float worst = 0f; string worstWhat = ""; float minRoad = 99f; int things = 0;
                    void Check(Transform t, float tol)
                    {
                        if (t == null || !t.gameObject.activeInHierarchy) return;
                        things++;
                        Vector3 q = t.position;
                        float dy = q.y - WorldMap.GroundHeight(q.x, q.z);
                        if (Mathf.Abs(dy) > Mathf.Abs(worst) && Mathf.Abs(dy) > tol) { worst = dy; worstWhat = t.name; }
                        // distance from the valley road's centre line
                        minRoad = Mathf.Min(minRoad, WorldMap.ValleyNearest(new Vector2(q.x, q.z), out _));
                    }
                    foreach (var g in inst.borrowed) if (g != null) Check(g.transform, 0.6f);
                    if (inst.npc != null) Check(inst.npc.transform, 0.35f);
                    bool good = Mathf.Abs(worst) <= 0.6f && minRoad >= WorldMap.ValleyRoadWidth * 0.5f - 0.2f;
                    if (good) ok++;
                    Debug.Log("TLC_SMOKE rural event " + def.id + " kind=" + def.kind + " s=" + inst.s.ToString("0") + " side=" + inst.side + " at=" + inst.pos.ToString("0") + " things=" + things
                        + " npc=" + (inst.npc != null ? inst.npc.npcName : "-") + " worstDy=" + worst.ToString("0.00") + (worstWhat.Length > 0 ? "(" + worstWhat + ")" : "") + " minFromCentre=" + minRoad.ToString("0.0") + "m");
                    if (!good) Debug.LogError("TLC_SMOKE rural: ocorrência " + def.id + " mal colocada (dy " + worst.ToString("0.00") + " em " + worstWhat + ", a " + minRoad.ToString("0.0") + " m do eixo)");
                    if (snap && staged <= 12)
                    {
                        // from behind, the way that lane's traffic arrives, standing on the road's centre line
                        Vector2 rp = WorldMap.ValleyPoint(inst.s, out _);
                        Vector2 from = rp - new Vector2(Mathf.Sin(inst.yaw * Mathf.Deg2Rad), Mathf.Cos(inst.yaw * Mathf.Deg2Rad)) * 16f;
                        yield return Shot("6" + (staged < 10 ? "0" : "") + staged + "_ocorrencia_" + def.id, G(from, 1.4f), inst.pos + Vector3.up, def.nightOnly ? 22.5f : 10f, 1.2f);
                        // the director must not act while the player stands in the valley for the shot
                        P.Teleport(G(WorldMap.AshTown + new Vector2(-30f, -4f)), 90f);
                        yield return GameWait(0.3f);
                    }
                    ev.End(inst);
                }
                int kindsTotal = System.Enum.GetValues(typeof(RoadEventKind)).Length;
                Debug.Log("TLC_SMOKE rural events defs=" + ev.Defs.Count + " staged=" + staged + " placedOk=" + ok + " kinds=" + seen.Count + "/" + kindsTotal);
                if (seen.Count < kindsTotal) Debug.LogError("TLC_SMOKE rural: só " + seen.Count + " de " + kindsTotal + " tipos de ocorrência montados");
                // repetition control: twelve draws in a row (day), none of a kind among the three before it, no id within its cooldown
                DayNight.I?.SetHour(10f);
                ev.ResetHistory();   // the staging above used every occurrence once: their cooldowns would block every draw
                var drawn = new List<RoadEventDef>(); int repeats = 0, nulls = 0;
                for (int i = 0; i < 12; i++)
                {
                    var d = ev.Draw();
                    if (d == null) { nulls++; continue; }
                    // only what actually went on the road counts (a draw with no free shoulder is not a staged occurrence)
                    var inst = ev.Spawn(d, 500f + i * 240f, 1);
                    if (inst == null) { Debug.Log("TLC_SMOKE rural events draw " + d.id + " found no free shoulder"); continue; }
                    ev.End(inst);
                    for (int j = Mathf.Max(0, drawn.Count - 3); j < drawn.Count; j++) if (drawn[j].kind == d.kind) repeats++;
                    if (drawn.Exists(x => x.id == d.id)) repeats++;
                    drawn.Add(d);
                }
                string seq = ""; foreach (var d in drawn) seq += d.id + " ";
                Debug.Log("TLC_SMOKE rural events draws=" + seq + "repeats=" + repeats + " exhausted=" + nulls + " refusedRepeat=" + ev.RefusedRepeat);
                if (repeats > 0) Debug.LogError("TLC_SMOKE rural: o diretor de ocorrências repetiu um tipo recente");
                if (drawn.Count < 4) Debug.LogError("TLC_SMOKE rural: só " + drawn.Count + " ocorrências sorteáveis de dia");
            }

            // ---- 6. far places streamed out, near ones drawn
            if (life != null)
            {
                var west = WorldMap.PoiById("casa_oeste");
                P.Teleport(G(west.roadPt), 90f);
                yield return GameWait(1.5f);
                Vector3 cam = Camera.main != null ? Camera.main.transform.position : P.transform.position;
                int expectHidden = 0, wrong = 0;
                foreach (var root in R.valleyPoiRoots)
                {
                    if (root == null) continue;
                    var poi = WorldMap.PoiById(root.name.Replace("Vale_", ""));
                    Vector2 c = poi != null ? poi.pos : new Vector2(root.position.x, root.position.z);
                    float d = Vector2.Distance(c, new Vector2(cam.x, cam.z));
                    bool drawn = false; foreach (var r in root.GetComponentsInChildren<Renderer>()) if (r.enabled) { drawn = true; break; }
                    if (d > 460f) { expectHidden++; if (drawn) wrong++; }
                    if (d < 390f && !drawn) wrong++;
                }
                Debug.Log("TLC_SMOKE rural streaming hidden=" + life.HiddenPlaces + " expectedHidden=" + expectHidden + " wrong=" + wrong);
                if (wrong > 0) Debug.LogError("TLC_SMOKE rural: " + wrong + " lugar(es) do vale com visibilidade errada pela distância");
            }

            // ---- 7. frame time in the valley (informative) and the night: headlights, light budget
            var postoP = WorldMap.PoiById("posto");
            yield return PerfSample("vale_encruzilhada", postoP.roadPt + (postoP.roadPt - postoP.pos).normalized * 10f, postoP.pos);
            var mir = WorldMap.PoiById("mirante");
            yield return PerfSample("vale_mirante", mir.pos, WorldMap.PoiById("miller").pos);
            if (life != null)
            {
                DayNight.I?.SetHour(22.5f);
                P.Teleport(G(postoP.roadPt + (postoP.pos - postoP.roadPt).normalized * 10f, 0.1f), 0f);
                int seen = 0, near = 0;
                for (int k = 0; k < 60 && seen == 0; k++)
                {
                    yield return GameWait(0.5f);
                    near = 0;
                    Vector3 cam = Camera.main.transform.position;
                    foreach (var r in life.Riders)
                    {
                        if ((r.go.transform.position - cam).magnitude > DayNight.LampLightRange - 10f) continue;
                        near++;
                        if (r.head != null && r.head.enabled) seen++;
                    }
                }
                int total = 0, lit = 0, farLit = 0;
                Vector3 c2 = Camera.main.transform.position;
                foreach (var l in Props.NightLights)
                {
                    if (l == null) continue;
                    total++;
                    if (!l.enabled) continue;
                    lit++;
                    if ((l.transform.position - c2).magnitude > DayNight.LampLightRange + 10f) farLit++;
                }
                int valleyLit = 0; foreach (var l in R.valleyLights) if (l != null && l.enabled) valleyLit++;
                Debug.Log("TLC_SMOKE rural night headlightsOn=" + seen + " nearRiders=" + near + " lights total=" + total + " lit=" + lit + " farLit=" + farLit + " valleyLit=" + valleyLit + "/" + R.valleyLights.Count);
                if (seen == 0) Debug.LogError("TLC_SMOKE rural: nenhum farol aceso no tráfego do vale à noite");
                if (farLit > 0) Debug.LogError("TLC_SMOKE rural: " + farLit + " luzes acesas longe da câmera (fora do orçamento)");
                if (valleyLit == 0) Debug.LogError("TLC_SMOKE rural: a encruzilhada fica sem nenhuma luz à noite");
                if (snap)
                {
                    Capture(System.IO.Path.Combine(dir, "70_vale_estrada_noite_farois.png"));
                    yield return Shot("71_vila_encruzilhada_noite", G(postoP.roadPt - (postoP.pos - postoP.roadPt).normalized * 14f, 1.6f), G(postoP.pos, 2f), 22.5f);
                }
            }

            // ---- 8. the region by day (captures)
            if (snap)
            {
                Vector2 V(float s) => WorldMap.ValleyPoint(s, out _);
                Aerial(dir, "72_vale_aereo", G(new Vector2(420f, -1250f)) + new Vector3(0f, 150f, 0f), G(new Vector2(420f, -880f)));
                Aerial(dir, "73_garganta_corvo_aereo", G(new Vector2(470f, -640f)) + new Vector3(0f, 90f, 0f), G(V(260f)));
                yield return Shot("74_garganta_corvo", G(V(120f), 1.6f), G(V(260f), 1.6f), 10f);
                yield return Shot("75_vila_encruzilhada_dia", G(postoP.roadPt - (postoP.pos - postoP.roadPt).normalized * 14f, 1.6f), G(postoP.pos, 2f), 11f);
                var cam2 = WorldMap.PoiById("caminhoes");
                yield return Shot("76_parada_caminhoes", G(cam2.roadPt, 1.6f), G(cam2.pos, 2f), 15f);
                if (WorldMap.CreekBridges.Count > 0)
                {
                    var b = WorldMap.CreekBridges[0];
                    yield return Shot("77_ponte_" + Slug(b.creek), G(b.p + new Vector2(b.dir.y, -b.dir.x) * 22f - b.dir * 14f, 1.2f), G(b.p, 0.5f), 9.5f);
                }
                yield return Shot("78_obras_rota9_dia", G(WorldMap.SlopeWorks + new Vector2(-30f, 2f), 1.6f), G(WorldMap.SlopeWorks, 2f), 13f);
                yield return Shot("79_obras_rota9_noite", G(WorldMap.SlopeWorks + new Vector2(-30f, 2f), 1.6f), G(WorldMap.SlopeWorks, 2f), 22.5f);
                var daw = WorldMap.PoiById("dawson");
                yield return Shot("80_fazenda_dawson", G(daw.roadPt, 1.6f), G(daw.pos, 3f), 16f);
                var dutch = WorldMap.PoiById("oficina");
                yield return Shot("81_oficina_dutch", G(dutch.roadPt, 1.6f), G(dutch.pos, 2f), 12f);
                var lago = WorldMap.PoiById("lagoa");
                yield return Shot("82_lagoa_do_cedro", G(lago.pos + new Vector2(-30f, -24f), 1.6f), G(lago.pos), 17.5f);
                yield return Shot("83_desvio_j1", G(WorldMap.ValleyJ1 + new Vector2(-40f, 4f), 1.6f), G(WorldMap.ValleyJ1, 1.5f), 10f);
            }

            // ---- 9. the F-150's own lamps follow the headlight switch: front white, rear red (brighter on the brake)
            if (truck != null)
            {
                bool ford = truck.transform.Find("Ford F-150") != null;
                var postoF = WorldMap.PoiById("posto");
                // parked on the shoulder (the valley traffic keeps going past it)
                Vector2 rp = postoF.roadPt - postoF.roadDir * 40f + new Vector2(postoF.roadDir.y, -postoF.roadDir.x) * (WorldMap.ValleyRoadWidth * 0.5f + 2.2f);
                float ty = Mathf.Atan2(postoF.roadDir.x, postoF.roadDir.y) * Mathf.Rad2Deg;
                DayNight.I?.SetHour(22.5f);
                truck.PlaceAt(WorldMap.Ground(rp, 0.6f), ty);
                yield return GameWait(0.6f);
                truck.DebugSetLights(true);
                yield return GameWait(0.3f);
                Light fill = null, tail = null;
                foreach (var l in truck.GetComponentsInChildren<Light>(true)) { if (l.name == "HeadlightFill") fill = l; if (l.name == "TailGlow") tail = l; }
                bool frontOn = truck.FrontLampsLit, rearOn = truck.RearLampsLit;
                bool fillOn = fill != null && fill.enabled, tailOn = tail != null && tail.enabled;
                Vector3 f3 = truck.transform.forward;
                if (snap)
                {
                    Vector3 front = truck.transform.position + f3 * 9f + truck.transform.right * 2.5f;
                    P.Teleport(WorldMap.Ground(new Vector2(front.x, front.z), 0.1f), Mathf.Atan2(-f3.x - 0.25f * truck.transform.right.x, -f3.z - 0.25f * truck.transform.right.z) * Mathf.Rad2Deg);
                    yield return GameWait(1.2f);
                    Capture(System.IO.Path.Combine(dir, "84_ford_farois_noite.png"));
                    Vector3 back = truck.transform.position - f3 * 9f + truck.transform.right * 2.5f;
                    P.Teleport(WorldMap.Ground(new Vector2(back.x, back.z), 0.1f), Mathf.Atan2(f3.x - 0.25f * truck.transform.right.x, f3.z - 0.25f * truck.transform.right.z) * Mathf.Rad2Deg);
                    yield return GameWait(1.2f);
                    Capture(System.IO.Path.Combine(dir, "85_ford_lanternas_noite.png"));
                }
                truck.DebugSetLights(false);
                yield return GameWait(0.3f);
                bool frontOff = !truck.FrontLampsLit, rearOff = !truck.RearLampsLit, fillOff = fill == null || !fill.enabled;
                Debug.Log("TLC_SMOKE rural ford lights ford=" + ford + " lamps front=" + truck.ExternalFrontLamps + " rear=" + truck.ExternalRearLamps
                    + " on: front=" + frontOn + " rear=" + rearOn + " fill=" + fillOn + " tailGlow=" + tailOn + " | off: front=" + frontOff + " rear=" + rearOff + " fill=" + fillOff
                    + " headRange=" + Vehicle.HeadRange + " fuelPerKm=" + (Vehicle.FuelPerMetre * 1000f).ToString("0.0") + "%");
                if (ford && (truck.ExternalFrontLamps == 0 || truck.ExternalRearLamps == 0)) Debug.LogError("TLC_SMOKE rural: lanternas da Ford não encontradas no modelo");
                if (ford && (!frontOn || !rearOn)) Debug.LogError("TLC_SMOKE rural: o farol ligou mas as lanternas da Ford não acenderam (frente " + frontOn + ", traseira " + rearOn + ")");
                if (!fillOn || !tailOn) Debug.LogError("TLC_SMOKE rural: luz de preenchimento ou brilho traseiro não acenderam com o farol");
                if (!frontOff || !rearOff || !fillOff) Debug.LogError("TLC_SMOKE rural: as luzes da Ford não apagaram com o farol");
            }

            // put everything back
            DayNight.I?.SetHour(11f);
            if (truck != null) { truck.PlaceAt(t0, tyaw0); }
            P.Teleport(p0, yaw0);
            yield return GameWait(1f);
            GroundAudit("vale");
        }
    }
}
