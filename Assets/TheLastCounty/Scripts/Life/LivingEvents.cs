using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace TheLastCounty
{
    /// <summary>What the county's roads can stage (crimes Harper comes upon, and the organisation's ambushes).</summary>
    public enum LcKind
    {
        AssaltoLoja, AmeacaMorador, RouboVeiculo, Negociacao, Saque, Perseguicao, Pedagio, Ferido,
        EmbSeguidor, EmbCaminhonete, EmbBloqueio, EmbPredio, EmbRecuperar, EmbAbordagem
    }

    /// <summary>One staged situation: who is there, what Harper did about it, how it ended.</summary>
    public class LcScene
    {
        public LcKind kind; public string group, title; public Vector3 pos; public Vector2 dir;
        public float age, life = 300f, watchT, stopT, nearT, t;
        public readonly List<LcActor> crooks = new List<LcActor>();
        public readonly List<NpcCharacter> civs = new List<NpcCharacter>();
        public readonly List<GameObject> cars = new List<GameObject>();
        public LcActor boss; public LocalNav nav; public LcMover mover;
        public bool seen, offered, fight, pendingFight, over, helped, ignored, ambush, warned, commander;
        // the hold-ups' own clock (LivingHoldups.cs)
        public float planT, leaveAt, ignoredAt, sayT, lookT, moveT, noticeT, armedT, side; public bool sees, told, knelt, leaving; public int trips, shout;
        public int intensity, stage; public string placeId; public Vector3 exit;
        public bool Ambush => kind >= LcKind.EmbSeguidor;
    }

    /// <summary>
    /// Living County 2.0 director. Stages crimes on the roads (eight kinds) and the organisation's ambushes (six kinds),
    /// one or two at a time, out of the player's sight, away from the towns' centres and the story's places, never
    /// during a mission fight. Frequency control: a global gap that depends on the area and the hour, a cooldown per
    /// kind, none of the last three kinds again, a daily cap, a cap on living enemies; ambushes only when the
    /// organisation is looking for Harper (heat) and in the area where it last heard of her.
    /// </summary>
    public partial class LivingCounty : MonoBehaviour
    {
        public static LivingCounty I;
        public readonly List<LcScene> Scenes = new List<LcScene>();
        readonly Dictionary<LcKind, float> lastAt = new Dictionary<LcKind, float>();
        readonly List<LcKind> recent = new List<LcKind>();
        readonly Rng rng = new Rng(Environment.TickCount);
        Transform root, pool;
        float nextCrime, nextAmbush, tick, hideTick, dayTick, thanksTick;
        int dayCount, dayAmbush, countDay = -1;
        public int StartedCount { get; private set; }
        public static string LastRefusal = "";
        int serial;

        readonly List<GameObject> pickups = new List<GameObject>(), sedans = new List<GameObject>();

        public static LivingCounty Create(Transform parent)
        {
            var go = new GameObject("CondadoVivo");
            go.transform.SetParent(parent, false);
            I = go.AddComponent<LivingCounty>();
            I.Init();
            return I;
        }

        void Init()
        {
            root = transform.NewChild("Cenas");
            pool = transform.NewChild("Veiculos");
            Vector3 park = new Vector3(0f, -300f, -1250f);
            foreach (var m in new[] { WM.Black, WM.SidingGrey, WM.CarRed }) { var c = Props.Car(pool, park, 0f, m, false, false, true, false); if (c != null) pickups.Add(c); }
            foreach (var m in new[] { WM.CarWhite, WM.CarBlue }) { var c = Props.Car(pool, park, 0f, m, false, false, false, false); if (c != null) sedans.Add(c); }
            try { ExternalWorldDressing.DressTraffic(pool); } catch (Exception e) { Debug.LogWarning("[Condado Vivo] carros: " + e.Message); }
            foreach (var c in pickups) Park(c);
            foreach (var c in sedans) Park(c);
            nextCrime = Time.time + 90f; nextAmbush = Time.time + 240f;
            Hideouts.ResetRuntime();
            gameObject.AddComponent<LawDirector>();
            gameObject.AddComponent<PartnerDirector>();
            gameObject.AddComponent<HorseDirector>();
            gameObject.AddComponent<FishingDirector>();
            gameObject.AddComponent<FarmDirector>();
            gameObject.AddComponent<ActivityDirector>();
            gameObject.AddComponent<StreetIncidents>();
            gameObject.AddComponent<JobDirector>();
            gameObject.AddComponent<CountyLog>();
            Debug.Log("[Condado Vivo] diretor pronto: " + pickups.Count + " picapes, " + sedans.Count + " carros");
        }

        void Park(GameObject c) { if (c == null) return; c.transform.position = new Vector3(0f, -300f, -1250f); c.SetActive(false); }

        GameObject Take(List<GameObject> list, Vector3 pos, float yaw)
        {
            foreach (var c in list)
                if (c != null && !c.activeSelf)
                {
                    c.transform.SetPositionAndRotation(pos, Quaternion.Euler(0f, yaw, 0f));
                    c.SetActive(true);
                    var m = c.GetComponent<LcMover>(); if (m != null) m.Halt();
                    // on its four wheels from the first moment: until it was first driven it stood level, with one end in the air on a slope
                    Props.CarSize(c.name, out float hl, out float ht); Props.CarPose(pos, yaw, hl, ht, c.transform, out float y, out var rot);
                    c.transform.SetPositionAndRotation(new Vector3(pos.x, y, pos.z), rot);
                    return c;
                }
            return null;
        }

        // ------------------------------------------------------------------ loop

        void Update()
        {
            if (GameManager.I == null || GameManager.I.State != GameState.Playing) return;
            float dt = Time.deltaTime;
            for (int i = Scenes.Count - 1; i >= 0; i--)
            {
                var s = Scenes[i];
                try { TickScene(s, dt); }
                catch (Exception e) { Debug.LogError("[Condado Vivo] cena " + s.kind + ": " + e); End(s); }
            }
            hideTick -= dt;
            if (hideTick <= 0f && !LC.Smoke) { hideTick = 1f; try { Hideouts.Tick(); } catch (Exception e) { Debug.LogError("[Esconderijos] " + e); } }
            dayTick -= dt;
            if (dayTick <= 0f) { dayTick = 10f; Org.DailyTick(); }
            thanksTick -= dt;
            if (thanksTick <= 0f) { thanksTick = 6f; Gratitude(); LcHomes.Refresh(); }
            tick -= dt;
            if (tick > 0f) return;
            tick = 15f;
            if (LC.Smoke) return;   // the smoke test stages its own scenes
            TryStart();
        }

        bool Allowed(out string why)
        {
            why = null;
            var mm = MissionManager.I;
            if (!LC.Playing) { why = "pausa"; return false; }
            if (mm == null || !mm.Started || mm.CompletedMissions < 1) { why = "campanha no começo"; return false; }
            if (LC.P.IsIndoors) { why = "dentro de casa"; return false; }
            if (LC.CampaignBusy(LC.PPos)) { why = "missão por perto"; return false; }
            if (LC.OurEnemiesAlive() >= 6) { why = "inimigos demais"; return false; }
            if (Scenes.Count >= 2) { why = "duas cenas ativas"; return false; }
            if (countDay != LC.Day) { countDay = LC.Day; dayCount = 0; dayAmbush = 0; }
            return true;
        }

        void TryStart()
        {
            if (!Allowed(out LastRefusal)) return;
            var area = LC.AreaOf(LC.PPos);
            // ambushes: only while the organisation hunts her, in the area where it last heard of her (or anywhere once it knows her well)
            if (Time.time >= nextAmbush && dayAmbush < 3 && Org.Heat >= 15 && (area == Org.LastArea || Org.Know >= 60))
            {
                float chance = Org.Heat / 100f * 0.35f + Org.Know / 100f * 0.1f;
                if (rng.Chance(chance))
                {
                    var k = PickAmbush();
                    if (k.HasValue && Stage(k.Value)) { dayAmbush++; nextAmbush = Time.time + rng.Range(420f, 720f) * Mathf.Lerp(1.4f, 0.8f, Org.Heat / 100f); return; }
                }
            }
            if (Time.time < nextCrime || dayCount >= 6) return;
            var kind = PickCrime(area);
            if (kind.HasValue && Stage(kind.Value))
            {
                dayCount++;
                float gap = area == CountyArea.Wild || area == CountyArea.Valley ? rng.Range(200f, 360f) : rng.Range(300f, 480f);
                nextCrime = Time.time + gap;
            }
            else nextCrime = Time.time + 45f;
        }

        bool Recent(LcKind k) => recent.Contains(k) || (lastAt.TryGetValue(k, out float t) && Time.time - t < 900f);

        LcKind? PickCrime(CountyArea area)
        {
            float h = LC.Hour; bool night = h >= 20f || h < 5f, dusk = (h >= 17f && h < 20f) || (h >= 5f && h < 7f);
            var opts = new List<(LcKind k, float w)>
            {
                (LcKind.AssaltoLoja, h >= 7f && h < 22f ? 0.9f : 0f),
                (LcKind.AmeacaMorador, 1.1f),
                (LcKind.RouboVeiculo, 1f),
                (LcKind.Negociacao, night || dusk ? 1.1f : 0f),
                (LcKind.Saque, (night || dusk ? 1f : 0.4f) * (area == CountyArea.Valley ? 1.2f : 0.6f)),
                (LcKind.Perseguicao, LC.P.InVehicle ? 1f : 0.2f),
                (LcKind.Pedagio, area == CountyArea.Wild || area == CountyArea.Valley ? 0.9f : 0.3f),
                (LcKind.Ferido, 0.8f),
            };
            float tot = 0f;
            foreach (var o in opts) if (!Recent(o.k)) tot += o.w;
            if (tot <= 0f) return null;
            float r = rng.Value * tot;
            foreach (var o in opts) { if (Recent(o.k)) continue; r -= o.w; if (r <= 0f && o.w > 0f) return o.k; }
            return null;
        }

        LcKind? PickAmbush()
        {
            var p = LC.P;
            var opts = new List<(LcKind k, float w)>
            {
                (LcKind.EmbSeguidor, p.InVehicle && p.InVehicleRef != null && p.InVehicleRef.SpeedKmh > 35f ? 1.2f : 0f),
                (LcKind.EmbCaminhonete, 1f),
                (LcKind.EmbBloqueio, Org.Heat >= 40 ? 0.9f : 0.2f),
                (LcKind.EmbPredio, Org.Heat >= 35 ? 0.8f : 0f),
                (LcKind.EmbAbordagem, !p.InVehicle && !GameEvents.Has("org_abordagem_" + LC.Day) ? 0.9f : 0f),
            };
            float tot = 0f;
            foreach (var o in opts) if (!Recent(o.k)) tot += o.w;
            if (tot <= 0f) return null;
            float r = rng.Value * tot;
            foreach (var o in opts) { if (Recent(o.k)) continue; r -= o.w; if (r <= 0f && o.w > 0f) return o.k; }
            return null;
        }

        /// <summary>Stages one situation now (false when no suitable place was found). Public for tests.</summary>
        public bool Stage(LcKind k, bool force = false)
        {
            var s = new LcScene { kind = k, group = LC.GroupPrefix + "ev" + (++serial), intensity = 1 + Mathf.Clamp(Org.Heat / 35, 0, 2) };
            bool ok;
            try { ok = Build(s, force); }
            catch (Exception e) { Debug.LogError("[Condado Vivo] montar " + k + ": " + e); ok = false; }
            if (!ok) { Cleanup(s); return false; }
            Scenes.Add(s);
            lastAt[k] = Time.time;
            recent.Add(k); if (recent.Count > 3) recent.RemoveAt(0);
            StartedCount++;
            GameEvents.Add("lc_eventos");
            Debug.Log("[Condado Vivo] " + k + " em " + Mathf.RoundToInt(s.pos.x) + "," + Mathf.RoundToInt(s.pos.z) + " (" + LC.AreaName(LC.AreaOf(s.pos)) + "), intensidade " + s.intensity);
            return true;
        }

        // ------------------------------------------------------------------ building the scenes

        static readonly string[] Victims = { "Dale Wicker", "Rhonda Bale", "Earl Tolliver", "Marcy Dunn", "Hollis Greer", "June Abbott", "Ray Pettit", "Carla Mott" };
        static readonly string[] VictimModels = { "ash_m3", "ash_f1", "ash_m4", "ash_f1", "ash_m0", "ash_f1", "ash_m3", "ash_f1" };

        NpcCharacter Civ(LcScene s, Vector3 pos, float yaw, string name = null, string model = null)
        {
            int i = rng.Range(0, Victims.Length);
            name = name ?? Victims[i];
            model = model ?? VictimModels[i];
            bool female = model.Contains("_f");
            if (!CharacterModels.Has(model)) model = null;
            var n = NpcCharacter.Create(root, pos, yaw, name, new Color(0.5f, 0.45f, 0.4f), new Color(0.25f, 0.25f, 0.3f), new Color(0.78f, 0.6f, 0.48f), false, female, 1f, model);
            n.mortal = true; n.civilian = true;
            n.SetLines(() => new[] { new DialogueLine(name, s.helped ? "Obrigado, investigador. De verdade." : s.ignored ? "Você viu tudo e não fez nada." : "Por favor... faça alguma coisa.") });
            s.civs.Add(n);
            return n;
        }

        LcActor Crook(LcScene s, Vector3 pos, float yaw, EnemyType t, string label = null)
        {
            string model; NpcGun gun;
            switch (t)
            {
                case EnemyType.Guard: model = rng.Chance(0.5f) ? "guard0" : "guard1"; gun = rng.Chance(0.7f) ? NpcGun.Rifle : NpcGun.Shotgun; break;
                case EnemyType.Thug: model = "thug" + rng.Range(0, 3); gun = NpcGun.None; break;
                default: model = "thug" + rng.Range(0, 3); gun = rng.Chance(0.75f) ? NpcGun.Pistol : NpcGun.Shotgun; break;
            }
            // no twins in the same gang
            string kin = t == EnemyType.Guard ? "guard" : "thug"; int kinds = t == EnemyType.Guard ? 2 : 3, k0 = model[model.Length - 1] - '0';
            for (int k = 0; k < kinds; k++) { string m = kin + (k0 + k) % kinds; if (s.crooks.Exists(o => o != null && o.model == m)) continue; model = m; break; }
            var a = LcActor.Create(root, pos, yaw, model, gun, label ?? "capanga", true);
            a.onHurt = (who, info) => OnCrookHurt(s, who, info);
            a.lookAt = LC.P != null ? LC.P.transform : null;
            s.crooks.Add(a);
            return a;
        }

        GameObject Car(LcScene s, bool pickup, Vector3 pos, float yaw)
        {
            var c = Take(pickup ? pickups : sedans, pos, yaw);
            if (c != null) s.cars.Add(c);
            return c;
        }

        bool Spot(LcScene s, float minD, float maxD, bool ahead, float placesExtra = 45f)
        {
            if (!LC.RoadSpot(minD, maxD, ahead, rng, out var pt, out var dir, placesExtra)) return false;
            s.pos = LC.G(pt); s.dir = dir;
            Vector2 side = LC.Perp(dir) * (rng.Chance(0.5f) ? 1f : -1f);
            s.exit = LC.G(pt + side * 60f + dir * rng.Range(-20f, 20f));
            return true;
        }

        Vector3 Off(LcScene s, float along, float side) => LC.G(LC.V2(s.pos) + s.dir * along + LC.Perp(s.dir) * side);
        float Yaw(LcScene s, float extra = 0f) => LC.Yaw(s.dir) + extra;

        bool Build(LcScene s, bool force)
        {
            var p = LC.P; if (p == null) return false;
            bool veh = p.InVehicle;
            float minD = veh ? 230f : 120f, maxD = veh ? 380f : 230f;
            if (force) { minD *= 0.5f; maxD *= 0.7f; }
            switch (s.kind)
            {
                case LcKind.AssaltoLoja:
                {
                    var site = ShopSite(force);
                    if (site == null) return false;
                    s.placeId = site.Value.id; s.pos = site.Value.at; s.dir = site.Value.dir;
                    s.title = "Assalto — " + site.Value.name; s.life = 240f;
                    s.exit = Off(s, 80f, 30f);
                    // in front of the door, on the street's side: the car used to be put behind the men, inside the building
                    var owner = Civ(s, Off(s, 0f, 2.6f), Yaw(s, 180f), site.Value.owner, null);
                    owner.Frighten(999f); s.side = 0.6f;
                    var a = Crook(s, Off(s, 1.6f, 0.9f), Yaw(s, 200f), EnemyType.Gunman); a.aimAt = owner.transform; a.aiming = true;
                    Crook(s, Off(s, -3.4f, 0.4f), Yaw(s, 160f), EnemyType.Gunman);
                    if (s.intensity >= 2) Crook(s, Off(s, 5f, 0.8f), Yaw(s, 90f), EnemyType.Thug);
                    VergeCar(s, false, 8.5f, 5f);
                    return true;
                }
                case LcKind.AmeacaMorador:
                case LcKind.RouboVeiculo:
                {
                    if (!Spot(s, minD, maxD, true)) return false;
                    bool theft = s.kind == LcKind.RouboVeiculo;
                    s.title = theft ? "Roubo de carro na estrada" : "Morador ameaçado";
                    s.life = 220f;
                    float verge = Verge(s, 5f); s.side = verge + 2.6f;   // pulled over, off the lane
                    var car = VergeCar(s, false, 0f, 5f);
                    var v = Civ(s, Off(s, 2f, verge + 3f), Yaw(s, 90f));
                    v.Frighten(999f); if (theft) v.SetCrouched(true);
                    var a = Crook(s, Off(s, 4f, verge + 4.2f), Yaw(s, -90f), EnemyType.Gunman); a.aimAt = v.transform; a.aiming = true;
                    var b = Crook(s, Off(s, -1.5f, verge + 2.6f), Yaw(s, -60f), theft ? EnemyType.Gunman : EnemyType.Thug);
                    if (s.intensity >= 3) Crook(s, Off(s, 7f, verge + 2.4f), Yaw(s, 0f), EnemyType.Gunman);
                    return car != null || !theft;
                }
                case LcKind.Negociacao:
                {
                    if (!Spot(s, minD, maxD + 60f, false)) return false;
                    // into the woods off the road, where the cars can be hidden
                    Vector2 side = LC.Perp(s.dir) * (rng.Chance(0.5f) ? 1f : -1f);
                    Vector2 c2 = LC.V2(s.pos) + side * 30f;
                    if (!LC.GoodGround(c2, 1.5f)) c2 = LC.V2(s.pos) + side * 16f;
                    s.pos = LC.G(c2); s.title = "Negociação armada"; s.life = 200f;
                    Car(s, true, LC.G(c2 + s.dir * 5f), Yaw(s, 20f));
                    Car(s, true, LC.G(c2 - s.dir * 5f + side * 2f), Yaw(s, 200f));
                    var org = Crook(s, LC.G(c2 + s.dir * 2f + side * 1.5f), Yaw(s, 180f), EnemyType.Guard, "homem da organização");
                    Crook(s, LC.G(c2 + s.dir * 3.5f - side * 1.5f), Yaw(s, 170f), EnemyType.Guard);
                    var buyer = Crook(s, LC.G(c2 - s.dir * 2f), Yaw(s, 0f), EnemyType.Gunman, "comprador");
                    Crook(s, LC.G(c2 - s.dir * 3f + side * 2f), Yaw(s, 20f), EnemyType.Thug);
                    org.lookAt = buyer.transform; buyer.lookAt = org.transform;
                    string cmdr = Org.CommanderFor(LC.AreaOf(s.pos));
                    if (Org.Rank >= 1 && !Org.CommanderDead(cmdr) && (Org.Cleared >= 1 || Org.Heat >= 40))
                    {
                        s.commander = true;
                        s.boss = Crook(s, LC.G(c2 + s.dir * 1f + side * 3f), Yaw(s, 180f), EnemyType.Guard, cmdr);
                        s.boss.lookAt = buyer.transform;
                    }
                    foreach (var c in s.crooks) if (c != org && c != buyer && c != s.boss) c.lookAt = null;
                    return true;
                }
                case LcKind.Saque:
                {
                    var house = LootSite(force);
                    if (house == null) return false;
                    s.pos = house.Value.at; s.dir = house.Value.dir; s.title = "Saque — " + house.Value.name; s.life = 240f; s.placeId = house.Value.id;
                    s.exit = Off(s, -60f, 20f);
                    Car(s, true, Off(s, 0f, 0f), Yaw(s, 90f));
                    var k = Props.Standalone("Caixas_saque", root, LC.V2(Off(s, -2.5f, 2f)), Yaw(s));
                    Props.Crate(k, new Vector3(0f, 0f, 0f), 10f, 0.6f); Props.Crate(k, new Vector3(0.8f, 0f, 0.3f), -15f, 0.55f); Props.Crate(k, new Vector3(0.3f, 0.55f, 0.1f), 30f, 0.45f);
                    k.Finish();
                    s.cars.Add(k.root.gameObject);
                    for (int i = 0; i < 2 + (s.intensity >= 2 ? 1 : 0); i++)
                    {
                        var a = Crook(s, Off(s, 2f + i * 2f, 3f + i), Yaw(s, rng.Range(0f, 360f)), i == 0 ? EnemyType.Gunman : (i == 1 ? EnemyType.Thug : EnemyType.Gunman));
                        a.lookAt = null;
                    }
                    return true;
                }
                case LcKind.Perseguicao:
                {
                    if (!ChasePath(out var path, out var dir)) return false;
                    s.title = "Carro perseguido"; s.life = 260f; s.dir = dir; s.pos = path[path.Count - 1];
                    var fleeing = Car(s, false, path[0], LC.Yaw(dir));
                    var chaser = Car(s, true, path[0] - new Vector3(dir.x, 0f, dir.y) * 16f, LC.Yaw(dir));
                    if (fleeing == null || chaser == null) return false;
                    var m1 = LcMover.Attach(fleeing); m1.Drive(path, 21f, () => s.stage = 1);
                    var m2 = LcMover.Attach(chaser); m2.Follow(fleeing.transform, 14f, 26f);
                    s.mover = m2;
                    return true;
                }
                case LcKind.Pedagio:
                case LcKind.EmbBloqueio:
                {
                    if (!Spot(s, minD, maxD, true)) return false;
                    bool hostile = s.kind == LcKind.EmbBloqueio;
                    s.title = hostile ? "Bloqueio armado" : "Pedágio na estrada"; s.life = 300f; s.ambush = hostile;
                    Car(s, true, Off(s, 0f, 0f), Yaw(s, 80f));
                    if (hostile) Car(s, true, Off(s, -7f, 3f), Yaw(s, 110f));
                    int n = hostile ? 3 + Mathf.Min(1, s.intensity - 1) : 2 + (s.intensity >= 2 ? 1 : 0);
                    for (int i = 0; i < n; i++)
                        Crook(s, Off(s, 5f + (i % 2) * 2f, -3f + i * 2.5f), Yaw(s, 180f + rng.Range(-20f, 20f)), i == 0 && hostile ? EnemyType.Guard : (i == 2 ? EnemyType.Thug : EnemyType.Gunman));
                    return true;
                }
                case LcKind.Ferido:
                {
                    if (!Spot(s, minD * 0.8f, maxD, true)) return false;
                    s.title = "Ferido na estrada"; s.life = 300f;
                    var w = Civ(s, Off(s, 0f, 6f), Yaw(s, -90f));
                    w.SetCrouched(true); w.baseMood = Mood.Pain; w.baseMoodAmount = 0.8f;
                    w.SetLines(() => null);
                    w.talk.prompt = "Ajudar o ferido";
                    var talk = w.talk;
                    // NpcTalk opens the dialogue from lines(); a null line list means our own choice panel instead
                    var hook = w.gameObject.AddComponent<ActionInteractable>();
                    hook.promptFunc = () => s.over ? "" : "Ajudar " + w.npcName;
                    hook.action = () => WoundedTalk(s, w);
                    hook.EnsureTrigger(new Vector3(1.2f, 1.2f, 1.2f), new Vector3(0f, 0.6f, 0f));
                    talk.enabled = false;
                    return true;
                }
                case LcKind.EmbSeguidor:
                {
                    if (!veh || !LC.BehindSpot(170f, rng, out var at)) return false;
                    s.title = "Veículo seguindo"; s.life = 110f; s.ambush = true;
                    var c = Car(s, true, at, p.InVehicleRef.transform.eulerAngles.y);
                    if (c == null) return false;
                    s.mover = LcMover.Attach(c); s.mover.Follow(p.InVehicleRef.transform, 20f, 33f);
                    s.pos = at;
                    return true;
                }
                case LcKind.EmbCaminhonete:
                {
                    if (!Spot(s, minD, maxD, true)) return false;
                    s.title = "Picape suspeita"; s.life = 300f; s.ambush = true;
                    Car(s, true, Off(s, 0f, 4.5f), Yaw(s, 8f));
                    for (int i = 0; i < 2 + (s.intensity >= 3 ? 1 : 0); i++)
                    { var a = Crook(s, Off(s, 2.5f + i * 1.4f, 7f), Yaw(s, 180f), EnemyType.Gunman); a.lookAt = null; }
                    return true;
                }
                case LcKind.EmbPredio:
                {
                    var b = BuildingSite();
                    if (b == null) return false;
                    s.pos = b.Value.at; s.title = "Emboscada — " + b.Value.name; s.life = 300f; s.ambush = true;
                    // the men are real enemies from the start: hidden behind the building, they come out when she gets close
                    Vector3 pp = p.transform.position;
                    Vector3 away = (s.pos - pp); away.y = 0f; away.Normalize();
                    int n = 2 + s.intensity;
                    for (int i = 0; i < n; i++)
                    {
                        Vector3 at2 = s.pos + away * rng.Range(6f, 12f) + Vector3.Cross(Vector3.up, away) * rng.Range(-9f, 9f);
                        at2 = LC.G(LC.V2(at2));
                        EnemyBase.SpawnTactical(i == 0 ? EnemyType.Guard : EnemyType.Gunman, at2, s.group, new[] { at2, s.pos }, false, s.pos, 30f);
                    }
                    s.fight = true;
                    return true;
                }
                case LcKind.EmbRecuperar:
                {
                    if (!LC.BehindSpot(veh ? 160f : 110f, rng, out var at)) return false;
                    s.title = "Eles querem de volta"; s.life = 240f; s.ambush = true; s.pos = at;
                    Vector3 pp = p.transform.position;
                    for (int i = 0; i < 3; i++)
                    {
                        Vector3 q = LC.G(LC.V2(at) + rng.InsideCircle(5f));
                        EnemyBase.SpawnTactical(i == 0 ? EnemyType.Guard : EnemyType.Gunman, q, s.group, new[] { q, Vector3.Lerp(q, pp, 0.6f), pp + new Vector3(rng.Range(-25f, 25f), 0f, rng.Range(-25f, 25f)) }, false);
                    }
                    s.fight = true;
                    LC.Think("Vozes atrás de mim, no mato: \"Ele levou o dinheiro! Espalhem-se!\"", 4f);
                    return true;
                }
                case LcKind.EmbAbordagem:
                {
                    if (veh || !LC.BehindSpot(45f, rng, out var at)) return false;
                    s.title = "Recado da organização"; s.life = 180f; s.ambush = true; s.pos = at;
                    var m = NpcCharacter.Create(root, at, 0f, "Homem de terno", Color.grey, Color.black, new Color(0.78f, 0.6f, 0.48f), false, false, 1f, CharacterModels.Has("guard1") ? "guard1" : null);
                    m.civilian = false; m.mortal = true; m.moveSpeed = 1.5f;
                    m.SetLines(() => null);
                    s.civs.Add(m);
                    GameEvents.SetFlag("org_abordagem_" + LC.Day);
                    return true;
                }
            }
            return false;
        }

        // ------------------------------------------------------------------ places for the scenes

        struct Site { public string id, name, owner; public Vector3 at; public Vector2 dir; }

        Site? ShopSite(bool force)
        {
            var list = new List<Site>();
            void Add(string id, string name, string owner, Vector2 at)
            {
                Vector2 dir; WorldMap.NearestRoad(at, out var r);
                Vector2 np = at; if (r != null) WorldMap.DistanceToRoad(at, r, out np);
                dir = (np - at).sqrMagnitude > 0.5f ? LC.Perp((np - at).normalized) : Vector2.right;
                list.Add(new Site { id = id, name = name, owner = owner, at = LC.G(at), dir = dir });
            }
            foreach (var poi in new[] { ("loja", "Mercadinho Cedro", "Dono do mercadinho"), ("posto", "Posto Cedro", "Frentista"), ("diner", "Lanchonete Encruzilhada", "Cozinheira"), ("oficina", "Oficina do vale", "Mecânico") })
            {
                var pp = WorldMap.PoiById(poi.Item1);
                if (pp != null) Add(poi.Item1, poi.Item2, poi.Item3, pp.Local(0f, -9f));
            }
            Add("rota9", "Lanchonete Rota 9", "Atendente", new Vector2(1030f, 30f));
            Add("ashfuel", "Posto Ashford", "Frentista", WorldMap.AshGas + new Vector2(0f, 10f));
            var p = LC.PPos;
            var ok = list.FindAll(x =>
            {
                float d = LC.Flat(x.at, p);
                return d > (force ? 40f : 140f) && d < (force ? 260f : 420f) && (force || !LC.Visible(x.at, 300f)) && !LC.CampaignBusy(x.at, 200f) && !GameEvents.Has("lc_robbed_" + x.id + "_" + LC.Day);
            });
            if (ok.Count == 0) return null;
            return ok[rng.Range(0, ok.Count)];
        }

        Site? LootSite(bool force)
        {
            var list = new List<Site>();
            foreach (var id in new[] { "casa_sul", "miller", "cabana" })
            {
                var pp = WorldMap.PoiById(id);
                if (pp == null) continue;
                Vector2 dir = (pp.roadPt - pp.pos).sqrMagnitude > 1f ? LC.Perp((pp.roadPt - pp.pos).normalized) : Vector2.right;
                list.Add(new Site { id = id, name = pp.name, at = LC.G(pp.Local(7f, -11f)), dir = dir });
            }
            var p = LC.PPos;
            var ok = list.FindAll(x => { float d = LC.Flat(x.at, p); return d > (force ? 40f : 150f) && d < 450f && (force || !LC.Visible(x.at, 300f)) && !LC.CampaignBusy(x.at, 200f); });
            if (ok.Count == 0) return null;
            return ok[rng.Range(0, ok.Count)];
        }

        Site? BuildingSite()
        {
            var list = new List<Site>
            {
                new Site { id = "petro9", name = "Posto Petro 9 abandonado", at = LC.G(WorldMap.GasStation) },
                new Site { id = "serraria", name = "Serraria abandonada", at = LC.G(WorldMap.Sawmill) },
            };
            var p = LC.PPos;
            var ok = list.FindAll(x => { float d = LC.Flat(x.at, p); return d > 130f && d < 260f && !LC.Visible(x.at, 400f) && !LC.CampaignBusy(x.at, 320f); });
            if (ok.Count == 0) return null;
            return ok[rng.Range(0, ok.Count)];
        }

        /// <summary>A stretch of the road the player is on: from behind her (out of sight) to ahead of her.</summary>
        bool ChasePath(out List<Vector3> path, out Vector2 dir)
        {
            path = null; dir = Vector2.up;
            Vector2 pp = LC.V2(LC.PPos);
            float d = WorldMap.NearestRoad(pp, out var road);
            if (road == null || d > 30f || road.pts.Length < 4) return false;
            int best = 0; float bd = float.MaxValue;
            for (int i = 0; i < road.pts.Length; i++) { float q = (road.pts[i] - pp).sqrMagnitude; if (q < bd) { bd = q; best = i; } }
            bool fwd = rng.Chance(0.5f);
            int step = fwd ? 1 : -1;
            int a = best - step * 2, b = best + step * 2;
            if (a < 0 || a >= road.pts.Length || b < 0 || b >= road.pts.Length) { step = -step; a = best - step * 2; b = best + step * 2; }
            if (a < 0 || a >= road.pts.Length || b < 0 || b >= road.pts.Length) return false;
            path = new List<Vector3>();
            for (int i = a; i != b + step; i += step) path.Add(LC.G(road.pts[i]));
            // while the pass is closed nobody races through the barrier
            var gate = WorldBuilder.I?.Refs?.eastRoadblock; if (gate != null && gate.activeSelf && road == WorldMap.Roads[0] && (path[0].x < gate.transform.position.x) != (path[path.Count - 1].x < gate.transform.position.x)) return false;
            if ((LC.V2(path[0]) - pp).magnitude < 140f || LC.Visible(path[0], 300f)) return false;
            if (LC.InTown(path[path.Count - 1])) return false;
            Vector2 last = road.pts[b], prev = road.pts[b - step];
            dir = (last - prev).normalized;
            // keep to the right-hand lane
            for (int i = 0; i < path.Count; i++)
            {
                int j = Mathf.Clamp(a + step * Mathf.Min(i + 1, Mathf.Abs(b - a)), 0, road.pts.Length - 1);
                Vector2 seg = (road.pts[j] - road.pts[Mathf.Clamp(j - step, 0, road.pts.Length - 1)]);
                if (seg.sqrMagnitude < 0.01f) continue;
                Vector2 off = -LC.Perp(seg.normalized) * (road.width * 0.25f);
                path[i] = LC.G(LC.V2(path[i]) + off);
            }
            return true;
        }

        // ------------------------------------------------------------------ playing the scenes out

        void TickScene(LcScene s, float dt)
        {
            s.age += dt; s.t -= dt;
            var p = LC.P; if (p == null) return;
            Vector3 pp = p.transform.position;
            Vector3 focus = s.mover != null ? s.mover.transform.position : s.pos;
            float d = LC.Flat(pp, focus);
            if (!s.seen && d < 140f && LC.Visible(focus, 150f)) { s.seen = true; OnSeen(s); }

            if (s.leaving && !s.fight && s.crooks.Count > 0) { Leaving(s, dt); if (s.over) return; }
            if (s.over)
            {
                if (s.t <= 0f || d > 250f) End(s);
                return;
            }
            if (s.pendingFight && (s.nav == null || s.nav.Ready)) { s.pendingFight = false; Convert(s); }
            if (s.pendingFight) ActorsShoot(s, dt);
            if (s.fight && !s.pendingFight)
            {
                if (EnemyBase.AliveInGroup(s.group) == 0 && AliveCrooks(s) == 0) { Win(s); return; }
                if (d > 380f) { End(s); return; }   // she got away: the scene stops existing
                return;
            }
            // she attacks the actors: aiming at them a moment is enough
            if (s.crooks.Count > 0 && p.IsAiming && d < 45f && AimingAtCrook(s)) { s.watchT += dt; if (s.watchT > 0.7f) { Fight(s, "Ele tá armado!"); return; } }

            switch (s.kind)
            {
                case LcKind.AssaltoLoja:
                case LcKind.AmeacaMorador:
                case LcKind.RouboVeiculo:
                case LcKind.Saque:
                    StandOff(s, d, dt); break;
                case LcKind.Negociacao: Deal(s, d, dt); break;
                case LcKind.Perseguicao: Chase(s, d, dt); break;
                case LcKind.Pedagio: Toll(s, d, dt); break;
                case LcKind.EmbBloqueio:
                case LcKind.EmbCaminhonete:
                    if (s.seen && !s.warned && d < 140f) { s.warned = true; LC.Think(s.kind == LcKind.EmbBloqueio ? "Um bloqueio na estrada. Não é viatura nenhuma — são picapes atravessadas." : "Dois homens encostados numa picape escura. Estão olhando para cá.", 4f); }
                    if (d < (s.kind == LcKind.EmbBloqueio ? 55f : 32f) && SeesPlayer(s)) Fight(s, "É ele! O investigador!");
                    else if (d < 70f && Speed(p) < 5f) { s.stopT += dt; if (s.stopT > 4f) Fight(s, "É ele!"); }
                    break;
                case LcKind.EmbSeguidor: Follower(s, d, dt); break;
                case LcKind.Ferido: if (d < 60f && !s.warned) { s.warned = true; LC.Think("Alguém sentado na beira da estrada, segurando o braço. Está ferido.", 4f); } break;
                case LcKind.EmbAbordagem: Messenger(s, d, dt); break;
            }
            if (!s.fight && !s.over && (s.age > s.life || d > 460f))
            {
                if (s.leaveAt > 0f && s.age < s.life + 30f && d < 460f) StartLeaving(s);
                else if (s.seen && d < 160f && s.kind != LcKind.Ferido && !s.Ambush) Ignored(s);
                else End(s);
            }
        }

        static float Speed(PlayerController p) => p.InVehicle && p.InVehicleRef != null ? p.InVehicleRef.SpeedKmh : p.Velocity.magnitude * 3.6f;

        bool AimingAtCrook(LcScene s)
        {
            var cam = LC.P.cam.transform;
            foreach (var c in s.crooks)
            {
                if (c == null || c.dead) continue;
                Vector3 to = c.transform.position + Vector3.up * 1.2f - cam.position;
                if (Vector3.Angle(cam.forward, to) < 6f) return true;
            }
            return false;
        }

        bool SeesPlayer(LcScene s)
        {
            var cam = LC.P.cam.transform.position;
            foreach (var c in s.crooks) if (c != null && !c.dead && LC.LineClear(c.transform.position + Vector3.up * 1.6f, cam)) return true;
            return false;
        }

        int AliveCrooks(LcScene s) { int n = 0; foreach (var c in s.crooks) if (c != null && !c.dead) n++; return n; }

        void OnSeen(LcScene s)
        {
            switch (s.kind)
            {
                case LcKind.AssaltoLoja: LC.Think("Dois homens armados na frente do " + s.title.Replace("Assalto — ", "") + ". É um assalto.", 4f); break;
                case LcKind.AmeacaMorador: LC.Think("Uns caras encurralando alguém na beira da estrada.", 4f); break;
                case LcKind.RouboVeiculo: LC.Think("Arrancaram o motorista do carro. Estão roubando o carro dele!", 4f); break;
                case LcKind.Negociacao: LC.Think("Duas picapes escondidas no mato, homens armados conversando. Melhor não ser visto... ou chegar abaixado e ouvir.", 5f); break;
                case LcKind.Saque: LC.Think("Estão carregando uma picape com coisas da casa. Os donos não estão.", 4f); break;
                case LcKind.Perseguicao: LC.Think("Uma picape colada na traseira daquele carro — estão perseguindo ele!", 4f); break;
                case LcKind.Pedagio: LC.Think("Homens no meio da estrada, mandando parar. Um \"pedágio\".", 4f); break;
                case LcKind.EmbSeguidor: break;
            }
        }

        // ---- the hold-up family: robbery, a resident threatened, a car stolen, a house looted

        void StandOff(LcScene s, float d, float dt)
        {
            if (s.leaving) return;
            PlayOut(s, d, dt); if (s.fight || s.leaving) return;
            var p = LC.P;
            if (!s.offered && d < (p.InVehicle ? 30f : 22f) && Speed(p) < 25f && SeesPlayer(s))
            {
                s.offered = true;
                foreach (var c in s.crooks) if (c != null) c.lookAt = p.transform;
                string body = s.kind == LcKind.AssaltoLoja ? "Dois homens armados rendem o dono na porta. O motor do carro de fuga está ligado." :
                              s.kind == LcKind.RouboVeiculo ? "O motorista está no chão. Um dos homens já está com a chave na mão." :
                              s.kind == LcKind.Saque ? "Caixas e móveis saindo da casa para a caçamba da picape. Eles param e olham para você." :
                              "Dois homens cercam um morador. Um deles bate com a arma na palma da mão.";
                body += "\n\n<size=18><color=#9a9284>Eles te viram. Conversar pode evitar um tiroteio — ou não. Partir para cima é o caminho certo se você estiver preparado.</color></size>";
                LC.Choose(s.title, body,
                    ("Intervir — sacar a arma", () => Fight(s, "Polícia? Atira!")),
                    ("Conversar: \"Larguem isso e sumam daqui\"", () => Persuade(s)),
                    ("Ir embora", () => { s.ignored = true; s.ignoredAt = s.planT; LC.Think("Não é briga minha... Espero que não se arrependam disso.", 3f); }));
            }
        }

        void Persuade(LcScene s)
        {
            float chance = 0.35f + Reputation.Value / 220f + (PartnerDirector.I != null && PartnerDirector.I.Following ? 0.18f : 0f) - Org.Know / 300f;
            if (rng.Chance(Mathf.Clamp(chance, 0.1f, 0.85f)))
            {
                LC.Say("Capanga", "Tá bom, tá bom... A gente vai. Mas isso não acabou.", 3.5f);
                s.over = true; s.helped = true; s.t = 40f; StartLeaving(s);
                Reputation.Change(2, "resolveu sem tiros (" + s.title + ")");
                Org.Harm(4, s.pos, "acuou os homens");
                Thanks(s, 20);
            }
            else Fight(s, "Ninguém manda na gente!");
        }

        IEnumerator Vanish(LcScene s)
        {
            float t = 0f;
            while (t < 30f)
            {
                t += 1f;
                yield return new WaitForSeconds(1f);
                foreach (var c in s.crooks) if (c != null && !c.dead && (!LC.Visible(c.transform.position, 90f) || LC.Flat(c.transform.position, s.exit) < 2f)) Destroy(c.gameObject);
            }
            foreach (var c in s.crooks) if (c != null && !c.dead) Destroy(c.gameObject);
        }

        void Ignored(LcScene s)
        {
            if (s.over) return;
            s.over = true; s.ignored = true; s.t = 25f;
            foreach (var c in s.crooks) if (c != null && !c.dead) { c.aiming = false; c.aimAt = null; c.WalkTo(s.exit, null, true); }
            if (s.kind == LcKind.RouboVeiculo || s.kind == LcKind.AssaltoLoja || s.kind == LcKind.Saque)
                foreach (var car in s.cars)
                {
                    if (car == null || car.GetComponent<Kit>() != null || !car.activeSelf) continue;
                    var m = LcMover.Attach(car);
                    m.Drive(new[] { car.transform.position + car.transform.forward * 4f, LC.G(LC.V2(car.transform.position) + s.dir * 300f) }, 16f);
                    break;
                }
            StartCoroutine(Vanish(s));
            GameEvents.Add("lc_ignorados");
            if (s.seen && LC.Flat(LC.PPos, s.pos) < 120f)
            {
                Reputation.Change(-1, "viu um crime e não fez nada");
                // the victim calls the police: a patrol comes to the scene (it is not looking for Harper)
                LawDirector.I?.Dispatch(s.pos, false, "ocorrência: " + s.title);
            }
        }

        void Fight(LcScene s, string shout)
        {
            if (s.fight || s.over) return;
            s.fight = true; s.offered = true;
            if (!string.IsNullOrEmpty(shout)) LC.Say("Capanga", shout, 2.5f);
            foreach (var v in s.civs) if (v != null && !v.Dead) { v.SetCrouched(false); v.moveSpeed = 4.2f; v.WalkTo(LC.G(LC.V2(v.transform.position) + LC.Perp(s.dir) * -25f + s.dir * 10f)); v.Frighten(30f); }
            if (LocalNav.Needed(s.pos) && s.nav == null) s.nav = LocalNav.Bake(s.pos);
            if (s.nav != null && !s.nav.Ready) s.pendingFight = true; else Convert(s);
            if (s.mover != null) s.mover.Halt();
        }

        void Convert(LcScene s)
        {
            var list = s.crooks.ToArray();
            foreach (var c in list)
            {
                if (c == null || c.dead) continue;
                EnemyType t = c.gun == NpcGun.None ? EnemyType.Thug : (c.model != null && c.model.StartsWith("guard") ? EnemyType.Guard : EnemyType.Gunman);
                bool isBoss = c == s.boss;
                string label = c.label;
                var e = c.ToEnemy(t, s.group, true, s.pos);
                if (isBoss) { e.maxHealth = 260f; e.name = "Comandante_" + label; e.onDeath += _ => CommanderDown(s, label); }
            }
            s.crooks.Clear();
        }

        void ActorsShoot(LcScene s, float dt)
        {
            // until the valley's navmesh tile is ready, the men shoot from where they stand
            s.t -= dt;
            if (s.t > 0f) return;
            s.t = 1.2f;
            var p = LC.P;
            foreach (var c in s.crooks)
            {
                if (c == null || c.dead || c.gun == NpcGun.None) continue;
                c.aimAt = p.cam.transform; c.aiming = true;
                float dist = LC.Flat(c.transform.position, p.transform.position);
                if (dist > 45f) continue;
                if (c.ShootAt(p.transform, p.cam.transform.position - Vector3.up * 0.3f, 9f, Mathf.Clamp(0.6f - dist * 0.015f, 0.12f, 0.55f))) { }
            }
        }

        void OnCrookHurt(LcScene s, LcActor who, DamageInfo info)
        {
            // the first shot starts the fight; the damage reaches the man who took it once he is a real enemy
            var pos = who.transform.position;
            bool kill = info.headshot || info.amount >= 90f;
            if (!s.fight) Fight(s, "Atira nele!");
            if (s.pendingFight)
            {
                who.health -= info.amount;
                if (who.health <= 0f || kill) { who.Die(); GameEvents.Add("kills"); }
                return;
            }
            StartCoroutine(HitLater(s.group, pos, info));
        }

        IEnumerator HitLater(string group, Vector3 at, DamageInfo info)
        {
            yield return null; yield return null;
            EnemyBase best = null; float bd = 4f;
            foreach (var e in EnemyBase.All) if (e != null && e.IsAlive && e.group == group) { float d = (e.transform.position - at).magnitude; if (d < bd) { bd = d; best = e; } }
            if (best != null) best.TakeDamage(info);
        }

        void Win(LcScene s)
        {
            s.over = true; s.helped = true; s.t = 25f;
            GameEvents.Add("lc_ajudas");
            int heat = s.Ambush ? 6 : 10;
            switch (s.kind)
            {
                case LcKind.Negociacao:
                    heat = 16;
                    Briefcase(s);
                    break;
                case LcKind.EmbSeguidor: case LcKind.EmbCaminhonete: case LcKind.EmbBloqueio: case LcKind.EmbPredio: case LcKind.EmbRecuperar:
                    LC.Think("Acabou. Eles sabiam por onde eu andava... mas não exatamente onde eu estava.", 4f);
                    break;
                default:
                    Thanks(s, s.kind == LcKind.AssaltoLoja ? 60 : s.kind == LcKind.RouboVeiculo ? 40 : 30);
                    Reputation.Change(s.kind == LcKind.AssaltoLoja ? 4 : 3, "impediu: " + s.title.ToLowerInvariant());
                    break;
            }
            Org.Harm(heat, s.pos, s.title);
            SaveSystem.RequestAutosave();
        }

        void Thanks(LcScene s, int pay)
        {
            NpcCharacter v = null;
            foreach (var c in s.civs) if (c != null && !c.Dead) { v = c; break; }
            if (v != null)
            {
                v.SetCrouched(false);
                v.WalkTo(LC.PPos + (v.transform.position - LC.PPos).normalized * 2.5f, () => v.LookAt(LC.P.transform));
                LC.Say(v.npcName, pay >= 50 ? "Você salvou o meu dia, investigador. Toma, é o que eu tenho no caixa — eu insisto." : "Obrigado... Eu não ia esquecer isso nunca. Toma, pelo menos pela gasolina.", 5f);
            }
            if (pay > 0) Economy.Earn(pay, "agradecimento");
            if (!string.IsNullOrEmpty(s.placeId)) GameEvents.SetFlag("lc_grato_" + s.placeId);
            if (v != null) GameEvents.SetFlag("lc_conhece_" + v.npcName.Split(' ')[0].ToLowerInvariant());
        }

        void Briefcase(LcScene s)
        {
            var go = new GameObject("Maleta");
            go.transform.SetParent(root, true);
            go.transform.position = s.pos + Vector3.up * 0.3f;
            var vis = GameObject.CreatePrimitive(PrimitiveType.Cube);
            Destroy(vis.GetComponent<Collider>());
            vis.transform.SetParent(go.transform, false); vis.transform.localScale = new Vector3(0.45f, 0.12f, 0.32f);
            vis.GetComponent<Renderer>().sharedMaterial = WM.Leather;
            var ai = go.AddComponent<ActionInteractable>();
            ai.prompt = "Abrir a maleta"; ai.oneShot = true;
            ai.action = () =>
            {
                Economy.Earn(200, "maleta da negociação");
                var pl = LC.P;
                if (pl != null && !pl.Inv.Docs.Contains("lc_doc_negocio")) { pl.Inv.Docs.Add("lc_doc_negocio"); LC.Note("Novo documento: " + StoryContent.Doc("lc_doc_negocio")?.title); }
                Org.Reveal(2);
                Destroy(go, 0.1f);
            };
            ai.EnsureTrigger(Vector3.one * 0.6f);
            Glint.Attach(go.transform, Vector3.up * 0.2f);
            s.cars.Add(go);
        }

        void CommanderDown(LcScene s, string name)
        {
            string key = "org_cmdr_" + name.Split(' ')[1].ToLowerInvariant();
            if (GameEvents.Has(key)) return;
            GameEvents.SetFlag(key);
            Org.Harm(25, s.pos, "comandante " + name);
            Org.Reveal(3);
            var pl = LC.P;
            if (pl != null && !pl.Inv.Docs.Contains("lc_doc_comandante")) { pl.Inv.Docs.Add("lc_doc_comandante"); LC.Note("Novo documento: " + StoryContent.Doc("lc_doc_comandante")?.title); }
            LC.Think(name + " era um dos comandantes. Alguém acima dele vai sentir isso.", 5f);
        }

        // ---- the armed deal

        void Deal(LcScene s, float d, float dt)
        {
            var p = LC.P;
            float detect = p.IsCrouching ? 11f : 24f;
            if (p.FlashlightOn && LC.Night) detect = 42f;
            if (d < detect && SeesPlayer(s)) { Fight(s, "Polícia! Sujou!"); return; }
            if (d < 75f && p.IsCrouching && LC.LineClear(p.cam.transform.position, s.pos + Vector3.up * 1.5f))
            {
                s.watchT += dt;
                if (s.watchT > 18f && !s.warned)
                {
                    s.warned = true;
                    if (!p.Inv.Docs.Contains("lc_doc_negocio")) { p.Inv.Docs.Add("lc_doc_negocio"); LC.Note("Anotado: " + StoryContent.Doc("lc_doc_negocio")?.title); }
                    Org.Reveal(2);
                    LC.Think("Ouvi o bastante. \"Comandante\"... Isso não é um bando qualquer.", 4f);
                    GameEvents.Add("lc_observou");
                }
            }
            if (s.age > s.life * 0.8f && !s.fight)
            {
                // the deal is done: they leave (out of sight they are simply gone)
                bool vis = LC.Visible(s.pos, 200f);
                if (!vis) End(s);
            }
        }

        // ---- the chase: the fleeing car stops ahead, the men in the pickup get out

        void Chase(LcScene s, float d, float dt)
        {
            if (s.stage == 1)
            {
                s.stage = 2;
                s.mover?.Halt();
                var car = s.cars.Count > 0 ? s.cars[0] : null;
                var chaser = s.cars.Count > 1 ? s.cars[1] : null;
                if (car == null || chaser == null) { End(s); return; }
                Vector3 c = car.transform.position; Vector2 dir = new Vector2(car.transform.forward.x, car.transform.forward.z).normalized;
                s.pos = c; s.dir = dir;
                s.exit = LC.G(LC.V2(c) + LC.Perp(dir) * 60f);
                var v = Civ(s, LC.G(LC.V2(c) + LC.Perp(dir) * 2.5f), LC.Yaw(dir) + 90f);
                v.Frighten(999f);
                var a = Crook(s, LC.G(LC.V2(chaser.transform.position) + LC.Perp(dir) * 2.5f), LC.Yaw(dir), EnemyType.Gunman); a.aimAt = v.transform; a.aiming = true;
                var b = Crook(s, LC.G(LC.V2(chaser.transform.position) - LC.Perp(dir) * 2.5f), LC.Yaw(dir), EnemyType.Gunman); b.aimAt = v.transform; b.aiming = true;
                s.kind = LcKind.AmeacaMorador; s.title = "Motorista encurralado"; s.age = 0f; s.life = 200f; s.mover = null;
                if (s.seen) LC.Think("Fecharam o carro na estrada. Estão tirando o motorista à força.", 4f);
                return;
            }
            if (s.age > 75f && s.stage == 0) End(s);
        }

        // ---- the toll

        void Toll(LcScene s, float d, float dt)
        {
            var p = LC.P;
            if (Org.Heat >= 50 || Org.Know >= 50) { if (d < 45f && SeesPlayer(s)) Fight(s, "É o investigador! Fogo!"); return; }
            if (p.InVehicle && d < 25f && Speed(p) > 45f) { Fight(s, "Ele vai furar! Atira!"); return; }
            if (!s.offered && d < 32f && Speed(p) < 30f && SeesPlayer(s))
            {
                s.offered = true;
                foreach (var c in s.crooks) if (c != null) { c.lookAt = p.transform; c.aimAt = p.cam.transform; c.aiming = c.gun != NpcGun.None; }
                LC.Choose("Pedágio", "Um homem bate no capô: \"Estrada particular, chefe. Quarenta dólares e segue viagem. Sem perguntas.\"",
                    ("Pagar $40", () =>
                    {
                        if (Economy.Spend(40, "\"pedágio\""))
                        {
                            GameEvents.Add("lc_pedagio_pago");
                            LC.SetCount(Org.KnowKey, Mathf.Min(100, Org.Know + 5));
                            foreach (var c in s.crooks) if (c != null) { c.aiming = false; c.aimAt = null; c.WalkTo(LC.G(LC.V2(c.transform.position) + LC.Perp(s.dir) * 6f)); }
                            s.over = true; s.t = 60f;
                            LC.Think("Paguei. Mas agora sabem que eu passo por aqui.", 3f);
                        }
                        else Fight(s, "Sem dinheiro? Então paga de outro jeito!");
                    }),
                    ("Recusar: \"Polícia do estado. Saiam da estrada.\"", () => { if (rng.Chance(0.3f + Reputation.Value / 250f)) { s.over = true; s.helped = true; s.t = 30f; foreach (var c in s.crooks) if (c != null) c.WalkTo(s.exit, null, true); StartCoroutine(Vanish(s)); Org.Harm(5, s.pos, "pedágio desfeito"); LC.Say("Capanga", "Polícia... Vamos embora, rapazes. Hoje não.", 3f); } else Fight(s, "Polícia é o caramba!"); }),
                    ("Dar meia-volta", () => { s.ignored = true; LC.Think("Vou por outro caminho.", 2.5f); }));
            }
            if (s.ignored && d > 120f) End(s);
        }

        // ---- the car that follows her

        void Follower(LcScene s, float d, float dt)
        {
            var p = LC.P;
            if (s.mover == null) { End(s); return; }
            if (!s.warned && s.age > 8f && d < 120f) { s.warned = true; LC.Think("Uma picape escura atrás de mim. Faz um tempo que ela está ali...", 4f); }
            if (!p.InVehicle) { s.stopT += dt; }
            else if (Speed(p) < 6f) s.stopT += dt; else s.stopT = 0f;
            if ((s.stopT > 2.5f && d < 45f) || (s.age > 70f && d < 25f))
            {
                // they pull over behind her and get out shooting
                s.mover.Halt();
                Vector3 c = s.mover.transform.position; Vector3 r = s.mover.transform.right;
                for (int i = 0; i < 2 + Mathf.Min(1, s.intensity - 1); i++)
                {
                    Vector3 q = LC.G(LC.V2(c + r * (i % 2 == 0 ? 2.4f : -2.4f) - s.mover.transform.forward * i));
                    EnemyBase.SpawnTactical(i == 0 ? EnemyType.Guard : EnemyType.Gunman, q, s.group, null, true);
                }
                s.fight = true; s.mover = null;
                LC.Say("Capanga", "Desce do carro, investigador!", 2.5f);
                return;
            }
            if (d > 280f) { s.nearT += dt; if (s.nearT > 8f) { LC.Think("Despistei a picape.", 3f); End(s); } } else s.nearT = 0f;
            if (s.age > s.life) { LC.Think("A picape virou numa estrada de terra. Talvez estivessem só me olhando.", 3f); End(s); }
        }

        // ---- the man with the envelope

        void Messenger(LcScene s, float d, float dt)
        {
            if (s.civs.Count == 0 || s.civs[0] == null || s.civs[0].Dead) { End(s); return; }
            var m = s.civs[0]; var p = LC.P;
            float md = LC.Flat(m.transform.position, p.transform.position);
            if (s.stage == 0)
            {
                if (s.t <= 0f) { s.t = 1f; m.WalkTo(p.transform.position + (m.transform.position - p.transform.position).normalized * 2.2f); }
                if (md < 3.2f) { s.stage = 1; m.LookAt(p.transform); Offer(s, m); }
                if (s.age > 90f) End(s);
            }
            else if (s.stage == 2)
            {
                if (s.t <= 0f) { if (!LC.Visible(m.transform.position, 120f) || md > 80f) End(s); }
            }
        }

        void Offer(LcScene s, NpcCharacter m)
        {
            int amount = 150 + Org.Heat * 2;
            LC.Choose("Um recado", "Um homem de terno barato, mãos à vista. \"Tem gente importante que admira o seu trabalho, investigador. E gente importante que prefere que você trabalhe menos.\" " +
                      "Ele estende um envelope grosso.\n\n<size=18><color=#9a9284>Aceitar acalma a organização por um tempo — e o condado acaba sabendo.</color></size>",
                ("Aceitar o envelope (" + Economy.Fmt(amount) + ")", () =>
                {
                    Economy.Earn(amount, "envelope da organização");
                    Org.Calm(40); GameEvents.Add("org_suborno");
                    Reputation.Change(-5, "aceitou dinheiro de criminosos");
                    LC.Say(m.npcName, "Sábia decisão. A gente não se viu.", 3f);
                    Leave(s, m);
                }),
                ("Recusar", () =>
                {
                    LC.Say(m.npcName, "Ninguém vai poder dizer que não avisamos.", 3f);
                    Org.Harm(6, s.pos, "recusou o recado");
                    Leave(s, m);
                    if (Org.Heat >= 70)
                    {
                        // the refusal was expected: a car was waiting down the road
                        if (LC.BehindSpot(120f, rng, out var at))
                            for (int i = 0; i < 2; i++) EnemyBase.SpawnTactical(EnemyType.Gunman, LC.G(LC.V2(at) + rng.InsideCircle(4f)), s.group, null, true);
                        s.fight = true;
                    }
                }),
                ("Dar voz de prisão", () =>
                {
                    LC.Say(m.npcName, "Prisão? Por entregar uma carta? Boa sorte, investigador.", 3f);
                    m.moveSpeed = 4.5f; Leave(s, m);
                    Org.Harm(3, s.pos, "ameaçou prender o mensageiro");
                }));
        }

        void Leave(LcScene s, NpcCharacter m)
        {
            s.stage = 2; s.t = 6f;
            m.WalkTo(LC.G(LC.V2(m.transform.position) + LC.V2(m.transform.position - LC.PPos).normalized * 90f));
        }

        // ---- the wounded man

        void WoundedTalk(LcScene s, NpcCharacter w)
        {
            if (s.over) return;
            bool trap = Org.Heat >= 25 && rng.Chance(0.25f);
            var tip = Hideouts.NearestOpen(s.pos);
            var opts = new List<(string, Action)>();
            if (LC.P.Inv.Medkits > 0)
                opts.Add(("Fazer um curativo (usa 1 kit médico)", () =>
                {
                    LC.P.Inv.Medkits--;
                    s.over = true; s.helped = true; s.t = 30f;
                    w.SetCrouched(false); w.baseMood = Mood.Sad;
                    Reputation.Change(4, "socorreu um ferido na estrada");
                    GameEvents.Add("lc_ajudas");
                    if (trap) { Trap(s); return; }
                    if (tip != null)
                    {
                        GameEvents.SetFlag("org_hint_" + tip.id);
                        Org.Reveal(1);
                        LC.Talk(null, new DialogueLine(w.npcName, "Obrigado... Foram os homens do " + tip.leader + ". Eu devia dinheiro."),
                            new DialogueLine(w.npcName, "Eles ficam no " + tip.name + ", " + Discoveries.Bearing(s.pos, tip.world) + " daqui. Não vá sozinho."));
                    }
                    else LC.Say(w.npcName, "Obrigado. Eu me viro daqui. Deus te pague.", 4f);
                }));
            opts.Add(("Perguntar o que aconteceu", () =>
            {
                LC.Say(w.npcName, tip != null ? "Brigaram comigo por causa de dívida... Gente do " + tip.leader + ". Me ajuda, por favor." : "Briga de bar. Coisa minha. Tem um curativo aí?", 4f);
                if (trap) Trap(s);
            }));
            opts.Add(("Seguir caminho", () => { s.ignored = true; s.over = true; s.t = 10f; Reputation.Change(-1, "deixou um ferido na estrada"); }));
            LC.Choose("Um ferido", w.npcName + " está sentado no barranco, a camisa manchada de sangue. \"Me ajuda...\"", opts.ToArray());
        }

        void Trap(LcScene s)
        {
            s.over = false; s.fight = true; s.ambush = true;
            LC.Think("Passos no mato atrás de mim. Era uma armadilha!", 3f);
            for (int i = 0; i < 2 + Mathf.Min(1, s.intensity - 1); i++)
            {
                Vector3 q = LC.G(LC.V2(s.pos) - LC.Perp(s.dir) * rng.Range(28f, 40f) + s.dir * rng.Range(-15f, 15f));
                EnemyBase.SpawnTactical(EnemyType.Gunman, q, s.group, null, true);
            }
            if (LocalNav.Needed(s.pos)) s.nav = LocalNav.Bake(s.pos);
        }

        // ------------------------------------------------------------------ recovery squads and gratitude

        /// <summary>Harper took the organisation's money: a few minutes later its men come looking for it.</summary>
        public void Recovery(HideoutDef h) => StartCoroutine(RecoveryCo(h));

        IEnumerator RecoveryCo(HideoutDef h)
        {
            yield return new WaitForSeconds(LC.Smoke ? 1f : rng.Range(150f, 330f));
            for (int i = 0; i < 20; i++)
            {
                if (LC.Playing && Scenes.Count < 2 && !LC.CampaignBusy(LC.PPos))
                {
                    if (LC.Flat(LC.PPos, h.world) < 650f && Stage(LcKind.EmbRecuperar)) yield break;
                    // far away: they look for her on the roads of the area instead
                    LC.SetCount(Org.HeatKey, Mathf.Min(100, Org.Heat + 8));
                    yield break;
                }
                yield return new WaitForSeconds(20f);
            }
        }

        void Gratitude()
        {
            if (!LC.Playing) return;
            var p = LC.P; Vector3 pp = p.transform.position;
            // the shop that was saved remembers her (once, the next time she comes by)
            foreach (var id in new[] { "loja", "posto", "diner", "oficina", "rota9", "ashfuel" })
            {
                if (!GameEvents.Has("lc_grato_" + id) || GameEvents.Has("lc_grato_dado_" + id)) continue;
                Vector3 at;
                var poi = WorldMap.PoiById(id);
                if (poi != null) at = LC.G(poi.pos); else if (id == "rota9") at = LC.G(new Vector2(1030f, 41f)); else at = LC.G(WorldMap.AshGas);
                if (LC.Flat(pp, at) > 18f) continue;
                GameEvents.SetFlag("lc_grato_dado_" + id);
                LC.Say("Balcão", "Olha quem voltou! O investigador que espantou os assaltantes. Hoje é por conta da casa.", 5f);
                var f = Food.Get("cafe") ?? Food.Get("sanduiche");
                if (f != null && Needs.Count(f.id) < f.max) { Needs.Add(f.id); LC.Note("+1 " + f.name.ToLowerInvariant() + " (presente)"); }
                else Economy.Earn(15, "presente da casa");
                Reputation.Change(1, "reconhecido pelo que fez");
            }
            // people remember: someone in town mentions what she did on the road
            int helped = GameEvents.Count("lc_ajudas"), told = GameEvents.Count("lc_ajudas_ditas");
            if (helped > told && rng.Chance(0.35f))
                foreach (var n in NpcCharacter.All)
                {
                    if (n == null || !n.civilian || n.Dead || n.talk == null || n.talk.talking) continue;
                    if ((n.transform.position - pp).sqrMagnitude > 5f * 5f) continue;
                    GameEvents.Add("lc_ajudas_ditas");
                    n.LookAt(p.transform);
                    LC.Say(n.npcName, new[] { "Ei, investigador! Ouvi o que você fez na estrada. O condado precisava disso.", "Foi você que parou aqueles caras armados? Meu primo viu tudo.", "Contaram no bar que você não deixou barato com aquela gente. Obrigado." }[rng.Range(0, 3)], 5f);
                    break;
                }
        }

        // ------------------------------------------------------------------ ending

        void End(LcScene s)
        {
            if (!Scenes.Remove(s) && s.over && s.t > 0f) { }
            Cleanup(s);
        }

        void Cleanup(LcScene s)
        {
            foreach (var c in s.crooks) if (c != null) Destroy(c.gameObject);
            s.crooks.Clear();
            foreach (var v in s.civs) if (v != null) Destroy(v.gameObject);
            s.civs.Clear();
            foreach (var e in EnemyBase.All.ToArray())
                if (e != null && e.group == s.group && (!e.IsAlive || LC.Flat(e.transform.position, LC.PPos) > 150f || !LC.Visible(e.transform.position, 120f))) Destroy(e.gameObject);
            foreach (var car in s.cars)
            {
                if (car == null) continue;
                if (pickups.Contains(car) || sedans.Contains(car)) { var m = car.GetComponent<LcMover>(); if (m != null) m.Halt(); Park(car); }
                else Destroy(car);
            }
            s.cars.Clear();
            s.nav?.Remove(); s.nav = null;
            Scenes.Remove(s);
        }

        /// <summary>Tests and a new session: drop every scene.</summary>
        public void ClearAll() { foreach (var s in Scenes.ToArray()) Cleanup(s); Scenes.Clear(); }
    }
}
