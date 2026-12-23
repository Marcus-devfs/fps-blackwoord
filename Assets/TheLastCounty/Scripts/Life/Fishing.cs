using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.UI;

namespace TheLastCounty
{
    /// <summary>What swims in the county: weight range, where and when it bites, which bait it likes. The catch goes into the bag (Food).</summary>
    public class FishDef
    {
        public string id, name; public FoodDef food; public float minKg, maxKg, lengthK, fight;
        /// <summary>Weight of the species per water: lake, pond, river, creek.</summary>
        public float[] water;
        /// <summary>Bait appeal: worm, corn, lure.</summary>
        public float[] bait;
        /// <summary>0 any hour, 1 dawn and dusk, 2 night, 3 broad day.</summary>
        public int hours;
        public float Length(float kg) => lengthK * Mathf.Pow(kg, 1f / 3f);
    }

    public enum WaterKind { Lake, Pond, River, Creek }

    /// <summary>
    /// Etapa 2: fishing. A rod (38 dollars at the markets, or the old one left on the lake pier), three baits, six species in the
    /// lake, the pond, the Ash river and the valley creeks. Hold the button to load the cast and let go; wait for the float to go
    /// under (small dips are only nibbles) and strike; then bring the fish in, reeling while it rests and giving line when it runs,
    /// leaning the rod against it, before the line snaps or the hook falls. Keep it (eat, or sell at the markets and the diner) or
    /// let it go. Rod, bait and fish ride in the bag and the records in the event counters, so the save format did not change.
    /// </summary>
    public class FishingDirector : MonoBehaviour
    {
        public static FishingDirector I;
        public static bool Active => I != null && I.state != St.Off;
        public enum St { Off, Ready, Charge, Fly, Wait, Bite, Fight, Show }
        public St State => state;

        public const string RodId = "vara_pesca"; public static readonly string[] BaitIds = { "minhoca", "milho_isca", "isca_artificial" };
        static readonly string[] BaitNames = { "minhoca", "milho", "isca artificial" };

        public static readonly FishDef[] Fish =
        {
            new FishDef { id = "peixe_sol", name = "Peixe-sol", food = Food.Bluegill, minKg = 0.08f, maxKg = 0.55f, lengthK = 0.33f, fight = 0.5f, water = new[] { 1f, 1.5f, 0.2f, 0.5f }, bait = new[] { 1.3f, 1.4f, 0.4f }, hours = 3 },
            new FishDef { id = "perca", name = "Perca-amarela", food = Food.Perch, minKg = 0.12f, maxKg = 0.9f, lengthK = 0.38f, fight = 0.6f, water = new[] { 1.1f, 1f, 0.5f, 0.2f }, bait = new[] { 1.3f, 0.7f, 0.8f }, hours = 0 },
            new FishDef { id = "robalo", name = "Achigã (black bass)", food = Food.Bass, minKg = 0.5f, maxKg = 4.2f, lengthK = 0.4f, fight = 1f, water = new[] { 0.8f, 0.8f, 0.3f, 0f }, bait = new[] { 0.8f, 0.2f, 1.6f }, hours = 1 },
            new FishDef { id = "truta", name = "Truta arco-íris", food = Food.Trout, minKg = 0.3f, maxKg = 3.2f, lengthK = 0.45f, fight = 1f, water = new[] { 0.2f, 0f, 1.3f, 1.6f }, bait = new[] { 1.1f, 0.6f, 1.3f }, hours = 1 },
            new FishDef { id = "bagre", name = "Bagre-do-canal", food = Food.Catfish, minKg = 0.8f, maxKg = 8.5f, lengthK = 0.47f, fight = 1.1f, water = new[] { 0.5f, 0.6f, 1.1f, 0.1f }, bait = new[] { 1.4f, 0.9f, 0.15f }, hours = 2 },
            new FishDef { id = "lucio", name = "Lúcio", food = Food.Pike, minKg = 1.2f, maxKg = 9.5f, lengthK = 0.54f, fight = 1.35f, water = new[] { 0.45f, 0f, 0.35f, 0f }, bait = new[] { 0.3f, 0.02f, 1.7f }, hours = 1 },
        };

        public class Spot { public string name; public WaterKind kind; public Vector3 stand, water; public float yaw; public StorySpot use; }
        public readonly List<Spot> Spots = new List<Spot>();

        St state; Spot spot; int bait; PlayerController p; readonly Rng rng = new Rng(System.Environment.TickCount ^ 0x51);
        FishingRod fp, tp; FpsArms arms; Transform fpRoot, tpRoot; LineRenderer line; readonly Vector3[] pts = new Vector3[26];
        Transform bobber; Vector3 bobPos, castFrom, castTo; float level;
        float power, stT, biteAt, nibbleAt, dip, swing, rodYaw, slack, broken, tension, dist, fishAngle, fishDir, phaseT, reelT, dig; bool running, armed;
        int nibbles; FishDef hooked; float kg; GameObject fishGo; float turns, clickT, jumpT = 6f, struggle;
        bool built;
        // lab
        /// <summary>Tests: the director plays by itself with the same rules (cast, strike, fight), as a careful player would.</summary>
        public static bool AutoPlay; public int Caught { get; private set; } public FishDef LastFish { get; private set; } public float LastKg { get; private set; } public float Tension => tension; public float Distance => dist;

        void Awake() { I = this; }
        void OnDestroy() { if (I == this) I = null; if (p != null && state != St.Off) Release(); }

        // ------------------------------------------------------------------ where

        /// <summary>Is there water here, and how high does it stand?</summary>
        public static bool WaterAt(Vector2 q, out float lvl, out WaterKind kind)
        {
            lvl = 0f; kind = WaterKind.Lake; float g = WorldMap.GroundHeight(q.x, q.y);
            if (Vector2.Distance(q, WorldMap.Lake) < 46f) { lvl = WorldMap.LakeWaterLevel; if (g < lvl - 0.12f) return true; }
            foreach (var pd in WorldMap.Ponds) if (Vector2.Distance(q, pd.c) < pd.r + 4f) { lvl = WorldMap.PondLevel(pd); kind = WaterKind.Pond; if (g < lvl - 0.12f) return true; }
            if (WorldMap.DistanceToRiver(q, out _) < 22f) { lvl = WorldMap.RiverLevel(q); kind = WaterKind.River; if (g < lvl - 0.12f) return true; }
            float dc = WorldMap.DistanceToCreek(q, out Vector2 c); if (dc < 6f) { lvl = WorldMap.CreekLevel(c); kind = WaterKind.Creek; if (g < lvl - 0.08f) return true; }
            return false;
        }

        /// <summary>From a point in the water, walks out along dir to the first dry, level step of the bank.</summary>
        bool Bank(string name, WaterKind kind, Vector2 inWater, Vector2 dir)
        {
            dir.Normalize(); if (!WaterAt(inWater, out float lv, out _)) return false;
            for (float d = 1f; d < 40f; d += 0.4f)
            {
                Vector2 q = inWater + dir * d; float g = WorldMap.GroundHeight(q.x, q.y); if (g < lv + 0.12f) continue;
                q += dir * 0.5f; g = WorldMap.GroundHeight(q.x, q.y); if (g > lv + 2.4f) return false;
                Add(name, kind, new Vector3(q.x, g, q.y), new Vector3(inWater.x, lv, inWater.y)); return true;
            }
            return false;
        }

        void Add(string name, WaterKind kind, Vector3 stand, Vector3 water)
        {
            Vector3 f = water - stand; f.y = 0f; f.Normalize(); Vector3 side = new Vector3(f.z, 0f, -f.x);
            var s = new Spot { name = name, kind = kind, stand = stand, water = water, yaw = Mathf.Atan2(f.x, f.z) * Mathf.Rad2Deg };
            // a tackle box and a bucket mark the place
            var root = new GameObject("Pesqueiro_" + name); root.transform.SetParent(transform, false); Vector3 at = stand + side * 0.85f + f * 0.1f; if (kind != WaterKind.Lake || stand.y < WorldMap.LakeWaterLevel + 0.3f) if (kind != WaterKind.Pond || stand.y < water.y + 0.3f) at.y = WorldMap.GroundHeight(at.x, at.z);
            root.transform.SetPositionAndRotation(at, Quaternion.Euler(0f, s.yaw + 200f, 0f)); Tackle(root.transform);
            s.use = StorySpot.Create(root.transform, at + Vector3.up * 0.25f, "Pescar (" + name + ")", 0.8f, () => state == St.Off && LC.P != null && !LC.P.Mounted, () => Offer(s)); Spots.Add(s);
        }

        static void Tackle(Transform root)
        {
            var green = Mats.Lit(new Color(0.10f, 0.22f, 0.14f), null, 1f, 0.45f); var grey = Mats.Lit(new Color(0.5f, 0.5f, 0.5f), null, 1f, 0.55f, 0.7f); var white = Mats.Lit(new Color(0.75f, 0.75f, 0.7f), null, 1f, 0.35f);
            var mb = new MeshBuilder(); mb.Box(green, new Vector3(0, 0.075f, 0), new Vector3(0.36f, 0.15f, 0.19f)); mb.Box(green, new Vector3(0, 0.172f, 0), new Vector3(0.37f, 0.035f, 0.2f)); mb.Box(grey, new Vector3(-0.1f, 0.145f, -0.1f), new Vector3(0.03f, 0.04f, 0.008f)); mb.Box(grey, new Vector3(0.1f, 0.145f, -0.1f), new Vector3(0.03f, 0.04f, 0.008f)); mb.Box(grey, new Vector3(0, 0.222f, 0), new Vector3(0.14f, 0.012f, 0.02f)); mb.Box(grey, new Vector3(-0.066f, 0.206f, 0), new Vector3(0.01f, 0.03f, 0.02f)); mb.Box(grey, new Vector3(0.066f, 0.206f, 0), new Vector3(0.01f, 0.03f, 0.02f));
            mb.Cylinder(white, new Vector3(0.42f, 0f, 0.04f), 0.26f, 0.105f, 0.135f, 20, false); mb.Cylinder(white, new Vector3(0.42f, 0.01f, 0.04f), 0.012f, 0.106f, 0.106f, 20); mb.Cylinder(grey, new Vector3(0.42f, 0.255f, 0.04f), 0.012f, 0.139f, 0.139f, 20, false); mb.Cylinder(WM.Water, new Vector3(0.42f, 0.17f, 0.04f), 0.002f, 0.122f, 0.122f, 20);
            mb.BuildObject("CaixaDePesca", root);
        }

        void BuildSpots()
        {
            built = true; float lv = WorldMap.LakeWaterLevel; Vector2 L = WorldMap.Lake;
            Add("Píer do lago", WaterKind.Lake, new Vector3(L.x - 2f - 0.35f, lv + 0.575f, L.y - 36f + 12.3f), new Vector3(L.x - 2f, lv, L.y - 14f));
            Bank("Margem oeste do lago", WaterKind.Lake, L + new Vector2(-20f, 4f), new Vector2(-1f, 0.15f)); Bank("Margem norte do lago", WaterKind.Lake, L + new Vector2(6f, 20f), new Vector2(0.25f, 1f)); Bank("Margem leste do lago", WaterKind.Lake, L + new Vector2(20f, -4f), new Vector2(1f, -0.1f));
            var pd = WorldMap.Ponds[0]; float pl = WorldMap.PondLevel(pd); Add("Píer da Lagoa do Cedro", WaterKind.Pond, new Vector3(pd.c.x - 0.2f, pl + 0.525f, pd.c.y - pd.r + 3f + 8.2f), new Vector3(pd.c.x, pl, pd.c.y + 2f)); Bank("Lagoa do Cedro, margem leste", WaterKind.Pond, pd.c + new Vector2(8f, 2f), new Vector2(1f, 0.2f));
            // the river: at the little beach, below the Ash bridge and further up
            var pr = WorldMap.PoiById("prainha"); if (pr != null) River("Prainha do Rio Ash", pr.pos);
            River("Rio Ash, abaixo da ponte", WorldMap.Bridge + new Vector2(0f, -46f)); River("Rio Ash, curva de cima", WorldMap.Bridge + new Vector2(0f, 85f));
            foreach (var c in WorldMap.Creeks)
            {
                int k = c.pts.Length / 2; Vector2 q = Vector2.Lerp(c.pts[k - 1], c.pts[k], 0.5f), d = (c.pts[k] - c.pts[k - 1]).normalized; WorldMap.DistanceToCreek(q, out q); if (!Bank(c.name, WaterKind.Creek, q, LC.Perp(d))) Bank(c.name, WaterKind.Creek, q, -LC.Perp(d));
            }
            Debug.Log("[Pesca] " + Spots.Count + " pesqueiros" + (FishModel.Ready ? "" : " (sem modelos de peixe)"));
        }

        void River(string name, Vector2 near)
        {
            WorldMap.DistanceToRiver(near, out Vector2 q); Vector2 d = near - q; if (d.sqrMagnitude < 1f) d = Vector2.left;
            if (!Bank(name, WaterKind.River, q, d)) Bank(name, WaterKind.River, q, -d);
        }

        // ------------------------------------------------------------------ the offer

        static int Today => LC.Day;
        void Offer(Spot s)
        {
            bool rod = Needs.Count(RodId) > 0; string rec = ""; int kinds = 0;
            foreach (var f in Fish) { int g = GameEvents.Count("pesca_rec_" + f.id); if (g > 0) { kinds++; rec += (rec.Length > 0 ? " · " : "") + f.name + " " + Kg(g / 1000f); } }
            string body = (s.kind == WaterKind.River ? "A água corre limpa entre as pedras. Aqui dá truta e bagre." : s.kind == WaterKind.Creek ? "Um poço fundo no riacho, na sombra. Lugar de truta." : s.kind == WaterKind.Pond ? "Água parada, vitórias-régias na beira. Peixe-sol, perca e, com sorte, um achigã." : "A água escura mal se mexe. Dizem que ainda há lúcios grandes no fundo.") +
                "\n\n<size=18><color=#9a9284>Segure o botão esquerdo para dar força e solte para arremessar. Quando a boia afundar de vez, clique. Na briga: segure para recolher, solte quando o peixe correr, incline com A/D para o lado contrário. Q guarda a vara.</color></size>" +
                "\n\n" + (rec.Length > 0 ? "<b>Recordes (" + kinds + "/" + Fish.Length + "):</b> " + rec : "Nenhum peixe ainda.");
            var o = new List<(string, System.Action)>();
            if (rod) for (int b = 0; b < 3; b++) { int k = b, n = Needs.Count(BaitIds[b]); if (n > 0) o.Add(("Pescar com " + BaitNames[b] + "  ×" + n, () => Begin(s, k))); }
            if (!rod && s == Spots[0]) o.Add(("Pegar a vara velha encostada no píer", () => { Needs.Add(RodId); if (Needs.Count(BaitIds[0]) == 0) Needs.Add(BaitIds[0], 5); LC.Note("Vara de pesca e 5 minhocas na bolsa."); SaveSystem.RequestAutosave(); Offer(s); }));
            else if (!rod) o.Add(("Preciso de uma vara (mercados, ou a velha no píer do lago)", () => { }));
            if (GameEvents.Count("pesca_cavou_dia") != Today && Needs.Count(BaitIds[0]) <= 24) o.Add(("Procurar minhocas na terra úmida", () => { LC.SetCount("pesca_cavou_dia", Today); int n = rng.Range(4, 8); Needs.Add(BaitIds[0], n); GameEvents.Add("pesca_minhocas", n); LC.Note(n + " minhocas na bolsa."); AudioManager.At(SoundBank.I?.Pickup, s.stand, 0.4f); Offer(s); }));
            o.Add(("Agora não", () => { })); LC.Choose(s.name, body, o.ToArray());
        }

        static string Kg(float k) => k < 1f ? Mathf.RoundToInt(k * 1000f) + " g" : k.ToString("0.0").Replace('.', ',') + " kg";

        // ------------------------------------------------------------------ session

        public bool Begin(Spot s, int b)
        {
            p = LC.P; if (p == null || state != St.Off || Needs.Count(RodId) == 0 || Needs.Count(BaitIds[b]) == 0) return false;
            p.Weapons?.HolsterNow(); spot = s; bait = b; Build();
            if (p.FlashlightOn && !PlayerView.Third) p.ToggleFlashlight();
            Vector3 at = s.stand; at.y = Ext.StandHeight(at, at.y + 0.3f); p.Teleport(at + Vector3.up * 0.03f, s.yaw); p.SetPitch(6f);
            p.InputEnabled = false; p.LookOnly = true; swing = 0f; armed = false; Go(St.Ready); GameEvents.Add("pesca_sessoes"); return true;
        }

        void Go(St s) { state = s; stT = 0f; }

        /// <summary>Puts the rod away and gives Harper back.</summary>
        public void Release()
        {
            Go(St.Off); if (p != null) { p.InputEnabled = true; p.LookOnly = false; } PlayerView.HandProp = null; tension = 0f; dig = 0f;
            if (fpRoot != null) fpRoot.gameObject.SetActive(false); if (tpRoot != null) tpRoot.gameObject.SetActive(false); if (line != null) line.enabled = false; if (bobber != null) bobber.gameObject.SetActive(false);
            if (fishGo != null) Destroy(fishGo); if (hud != null) hud.SetActive(false); hooked = null;
        }

        void Build()
        {
            if (fpRoot == null)
            {
                fpRoot = p.viewCam != null ? p.viewCam.transform.NewChild("PescaVista") : p.cam.transform.NewChild("PescaVista"); fp = FishingRod.Create(fpRoot, Layers.Viewmodel, false);
                arms = FpsArms.Create(fpRoot, fp.transform, Layers.Viewmodel);
                if (arms != null)
                {
                    arms.gripR.localPosition = new Vector3(0.022f, -0.012f, -0.05f); arms.gripR.localRotation = FpsArms.HandFrame(true, new Vector3(-0.15f, -1f, 0.25f), new Vector3(1f, 0.1f, 0f)); arms.styleR = FpsArms.Grip.Fist; arms.styleL = FpsArms.Grip.Fist;
                    arms.gripL.localRotation = FpsArms.HandFrame(false, new Vector3(0.5f, -0.2f, 0.85f), new Vector3(-0.9f, 0.3f, 0.2f));
                }
                tpRoot = new GameObject("PescaCorpo").transform; tpRoot.SetParent(transform, false); tp = FishingRod.Create(tpRoot, 0, true); foreach (var r in tpRoot.GetComponentsInChildren<Collider>()) Destroy(r);
                var lg = new GameObject("LinhaDePesca"); lg.transform.SetParent(transform, false); line = lg.AddComponent<LineRenderer>(); line.enabled = false; line.positionCount = pts.Length; line.useWorldSpace = true; line.widthMultiplier = 0.0045f; line.numCapVertices = 0; line.shadowCastingMode = ShadowCastingMode.Off; line.receiveShadows = false; line.sharedMaterial = Mats.Lit(new Color(0.8f, 0.84f, 0.8f), null, 1f, 0.3f);
                var mb = new MeshBuilder(); var red = Mats.Lit(new Color(0.8f, 0.06f, 0.04f), null, 1f, 0.75f); var white = Mats.Lit(new Color(0.92f, 0.92f, 0.9f), null, 1f, 0.75f); mb.Sphere(white, Vector3.zero, Vector3.one * 0.032f, 18, 12); mb.Cylinder(red, new Vector3(0, 0.002f, 0), 0.02f, 0.0332f, 0.027f, 18, false); mb.Cylinder(red, new Vector3(0, 0.022f, 0), 0.0115f, 0.027f, 0.004f, 18); mb.Cylinder(red, new Vector3(0, 0.03f, 0), 0.075f, 0.0035f, 0.0025f, 8);
                bobber = mb.BuildObject("Boia", transform).transform; bobber.localScale = Vector3.one * 1.5f; bobber.gameObject.SetActive(false);
            }
            HudBuild();
        }

        void Update()
        {
            if (GameManager.I == null || GameManager.I.State == GameState.Menu || GameManager.I.State == GameState.Loading) { if (state != St.Off) Release(); return; }
            if (!built) { if (LC.P != null && !SaveSystem.Restoring) BuildSpots(); return; }
            float dt = Time.deltaTime; if (state == St.Off) { Jumps(dt); return; }
            p = LC.P; if (p == null) return;
            if (p.IsDead || p.InVehicle || p.Mounted || SaveSystem.Restoring || (p.transform.position - spot.stand).sqrMagnitude > 9f) { Release(); return; }
            bool playing = GameManager.I.State == GameState.Playing && !GameInput.BlockGameplay; if (hud != null) hud.SetActive(GameManager.I.State == GameState.Playing); if (dt <= 0f || !playing) return;
            stT += dt; if (state != St.Fight && state != St.Bite) Jumps(dt);
            if (GameInput.HolsterPressed && state != St.Show) { if (state == St.Wait || state == St.Ready || state == St.Charge || state == St.Fly) { Release(); return; } Lose("O peixe foi embora."); return; }
            bool held = AutoPlay ? AutoHeld() : GameInput.FireHeld, press = AutoPlay ? AutoPress() : GameInput.FirePressed; turns = 0f;
            if (!armed) { if (!GameInput.FireHeld) armed = true; held = press = false; }
            switch (state)
            {
                case St.Ready:
                    swing = Mathf.MoveTowards(swing, 0f, dt * 3f); if (held) { power = 0f; Go(St.Charge); } break;
                case St.Charge:
                    // the bar runs up and down: letting go near the top throws far
                    power = Mathf.PingPong(stT * 0.85f, 1f); swing = Mathf.MoveTowards(swing, -1f, dt * 2.6f); if (!held && stT > 0.12f) Cast(); break;
                case St.Fly:
                {
                    swing = Mathf.MoveTowards(swing, stT < 0.16f ? 1f : 0.15f, dt * (stT < 0.16f ? 14f : 2.2f)); float T = 0.32f + Vector3.Distance(castFrom, castTo) * 0.052f, u = Mathf.Clamp01((stT - 0.1f) / T);
                    bobPos = Vector3.Lerp(castFrom, castTo, u) + Vector3.up * Mathf.Sin(u * Mathf.PI) * (1.2f + Vector3.Distance(castFrom, castTo) * 0.14f);
                    if (u >= 1f) Land(); break;
                }
                case St.Wait: Waiting(dt, held, press); break;
                case St.Bite:
                    swing = Mathf.MoveTowards(swing, 0.1f, dt); bobPos = castTo + Vector3.down * (0.12f + 0.05f * Mathf.Sin(stT * 24f)); if (press) { Hook(); break; }
                    if (stT > 1.15f) { if (rng.Range(0f, 1f) < 0.65f) UseBait(); Lose("Tarde demais: levou a isca."); } break;
                case St.Fight: Fight(dt, held); break;
                case St.Show: Showing(dt); break;
            }
            Hud(held);
        }

        // ---- throw

        void Cast()
        {
            Go(St.Fly); castFrom = TipWorld(); Vector3 f = p.cam.transform.forward; f.y = 0f; f.Normalize(); float want = Mathf.Lerp(5f, spot.kind == WaterKind.Creek ? 9f : spot.kind == WaterKind.River ? 20f : 26f, power); bool ok = false; Vector3 o = p.transform.position;
            for (float d = want; d > 2.2f; d -= 0.4f) { Vector2 q = new Vector2(o.x + f.x * d, o.z + f.z * d); if (WaterAt(q, out level, out _)) { castTo = new Vector3(q.x, level, q.y); ok = true; break; } }
            if (!ok) { Vector2 q = new Vector2(o.x + f.x * 4f, o.z + f.z * 4f); level = WorldMap.GroundHeight(q.x, q.y); castTo = new Vector3(q.x, level, q.y); dry = true; } else dry = false;
            WaterFx.Cast(p.head.position); bobber.gameObject.SetActive(true); line.enabled = true;
        }
        bool dry;

        void Land()
        {
            if (dry) { LC.Note("A isca caiu no seco. Vire para a água."); Again(); return; }
            WaterFx.Splash(castTo, 0.16f); dist = Vector3.Distance(Flat(castTo), Flat(p.transform.position)); Choose(); nibbles = rng.Range(0, 4); float w = WaitTime(); biteAt = w; nibbleAt = nibbles > 0 ? w * rng.Range(0.45f, 0.8f) : 1e9f; dip = 0f; reelT = 0f; Go(St.Wait);
        }

        static Vector3 Flat(Vector3 v) => new Vector3(v.x, 0f, v.z);

        /// <summary>1 at the hour the species feeds, less at the others.</summary>
        static float HourFactor(int h)
        {
            float t = LC.Hour; bool dusk = (t > 5f && t < 8.5f) || (t > 17f && t < 20.5f), night = t < 5f || t > 20.5f;
            return h == 0 ? 1f : h == 1 ? (dusk ? 1.7f : night ? 0.6f : 0.75f) : h == 2 ? (night ? 1.9f : dusk ? 1.1f : 0.45f) : (night ? 0.2f : dusk ? 0.9f : 1.2f);
        }

        void Choose()
        {
            float sum = 0f; var w = new float[Fish.Length]; float far = Mathf.InverseLerp(6f, 22f, dist);
            for (int i = 0; i < w.Length; i++) { var f = Fish[i]; w[i] = f.water[(int)spot.kind] * f.bait[bait] * HourFactor(f.hours) * Mathf.Lerp(f.maxKg > 3f ? 0.6f : 1.2f, f.maxKg > 3f ? 1.4f : 0.8f, far); sum += w[i]; }
            float r = rng.Range(0f, sum); hooked = Fish[0]; for (int i = 0; i < w.Length; i++) { r -= w[i]; if (r <= 0f) { hooked = Fish[i]; break; } }
            appetite = Mathf.Clamp(sum / 3.2f, 0.45f, 1.6f); kg = Mathf.Lerp(hooked.minKg, hooked.maxKg, Mathf.Pow(rng.Range(0f, 1f), 2.3f));
        }
        float appetite = 1f;
        float WaitTime() => AutoPlay ? 2.5f : rng.Range(5f, 19f) / appetite;

        // ---- wait, nibble, bite

        void Waiting(float dt, bool held, bool press)
        {
            swing = Mathf.MoveTowards(swing, 0f, dt); dip = Mathf.MoveTowards(dip, 0f, dt * 0.25f);
            if (stT > nibbleAt && nibbles > 0) { nibbles--; dip = rng.Range(0.03f, 0.055f); nibbleAt = nibbles > 0 ? stT + rng.Range(0.5f, 1.4f) : 1e9f; biteAt = Mathf.Max(biteAt, stT + rng.Range(0.7f, 2.4f)); WaterFx.Ring(castTo, 0.45f, 1f, 0.4f); AudioManager.At(SoundBank.I?.UIClick, castTo, 0.05f); }
            float t = Time.time; bobPos = castTo + new Vector3(Mathf.Sin(t * 0.7f) * 0.05f, 0.012f * Mathf.Sin(t * 1.9f) - dip, Mathf.Cos(t * 0.53f) * 0.05f);
            if (press) { reelT = 0f; if (dip > 0.012f) { if (rng.Range(0f, 1f) < 0.4f) UseBait(); Lose("Cedo demais: era só um toque."); return; } }
            if (held)
            {
                // slow retrieve: the lure works while it moves; at the bank it comes out
                reelT += dt; if (reelT > 0.25f) { turns = 1.4f; Clicks(dt, 1f); Vector3 to = p.transform.position - castTo; to.y = 0f; dist = to.magnitude; castTo += to.normalized * dt * 1.5f; if (bait == 2) biteAt -= dt * 1.1f; if (dist < 3f || !WaterAt(LC.V2(castTo), out _, out _)) { Again(); return; } }
            }
            if (stT >= biteAt) { Go(St.Bite); WaterFx.Splash(castTo, 0.3f + 0.2f * Mathf.InverseLerp(0.3f, 5f, kg)); }
        }

        void Hook()
        {
            UseBait(); Go(St.Fight); tension = 0.35f; slack = broken = 0f; running = true; phaseT = rng.Range(0.8f, 1.6f); fishDir = rng.Range(0f, 1f) < 0.5f ? -1f : 1f; Vector3 d = castTo - p.transform.position; fishAngle = Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg; angle0 = fishAngle; dist = Flat(d).magnitude; stamina = 1f; LC.Note("Fisgou!");
        }
        float angle0, stamina;

        // ---- fight

        void Fight(float dt, bool reel)
        {
            float S = Mathf.Clamp01(0.22f + 0.62f * Mathf.Sqrt(kg / 9.5f)) * hooked.fight; phaseT -= dt;
            if (phaseT <= 0f) { running = !running; phaseT = running ? rng.Range(0.7f, 1.3f) + S : rng.Range(1.1f, 2.4f) - S * 0.6f; if (running) { if (rng.Range(0f, 1f) < 0.6f) fishDir = -fishDir; WaterFx.Splash(bobPos, 0.3f + 0.5f * S); } }
            float lean = AutoPlay ? -fishDir : GameInput.Move.x; rodYaw = Mathf.Lerp(rodYaw, Mathf.Clamp(lean, -1f, 1f), 1f - Mathf.Exp(-dt * 6f)); bool against = running && rodYaw * fishDir < -0.3f; float pull = (running ? 1f : 0.35f) * S * Mathf.Lerp(0.55f, 1f, stamina);
            if (reel) { tension += dt * (0.24f + pull * (against ? 0.75f : 1.25f)); dist -= dt * Mathf.Lerp(2.6f, 0.9f, Mathf.Clamp01(pull * 1.3f)); turns = running ? 1.1f : 2.6f; Clicks(dt, running ? 0.8f : 1.3f); }
            else { tension -= dt * (0.75f - pull * 0.35f); if (running) { dist += dt * (1.2f + 3f * pull) * (against ? 0.45f : 1f); turns = -2f * pull; Clicks(dt, 1.8f); } }
            stamina = Mathf.Max(0f, stamina - dt * (against ? 0.075f : 0.035f) / (0.35f + S)); tension = Mathf.Clamp(tension, 0f, 1.12f);
            fishAngle += fishDir * dt * (running ? 14f : 4f) * Mathf.Clamp(9f / Mathf.Max(3f, dist), 0.5f, 2f); if (Mathf.Abs(Mathf.DeltaAngle(angle0, fishAngle)) > 32f) fishDir = -Mathf.Sign(Mathf.DeltaAngle(angle0, fishAngle));
            Vector3 f = Quaternion.Euler(0f, fishAngle, 0f) * Vector3.forward, at = p.transform.position + f * dist; Vector2 q = LC.V2(at);
            if (!WaterAt(q, out float lv, out _) && dist > 4.5f) { fishDir = -Mathf.Sign(Mathf.DeltaAngle(angle0, fishAngle)); fishAngle = Mathf.MoveTowardsAngle(fishAngle, angle0, dt * 40f); dist = Mathf.Max(3f, dist - dt * 2f); }
            castTo = new Vector3(q.x, level, q.y); struggle += dt; bobPos = castTo + new Vector3(0f, -0.06f - 0.05f * Mathf.Sin(struggle * 13f), 0f); if (struggle > (running ? 0.22f : 0.7f)) { struggle = 0f; WaterFx.Ring(castTo, running ? 1.2f : 0.7f, 1.2f, 0.45f); }
            broken = tension > 0.985f ? broken + dt : Mathf.Max(0f, broken - dt); slack = tension < 0.05f ? slack + dt : 0f;
            if (tension > 0.8f) p.Shake(dt * 0.6f);
            if (broken > 0.45f) { WaterFx.Snap(p.head.position); GameEvents.Add("pesca_linhas"); Lose("A linha arrebentou."); return; }
            if (slack > 1.7f) { Lose("Linha frouxa: o anzol soltou."); return; }
            if (dist > 42f) { WaterFx.Snap(p.head.position); Lose("Levou a linha toda."); return; }
            if (dist < 2.7f) Caughts();
        }

        void Caughts()
        {
            Caught++; LastFish = hooked; LastKg = kg; Go(St.Show); WaterFx.Splash(castTo, 0.6f); tension = 0.25f; string key = "pesca_rec_" + hooked.id; int g = Mathf.RoundToInt(kg * 1000f); record = g > GameEvents.Count(key); if (record) LC.SetCount(key, g); GameEvents.Add("pesca_" + hooked.id); GameEvents.Add("pesca_total");
            fishGo = FishModel.Spawn(hooked.id, transform, hooked.Length(kg)); bobber.gameObject.SetActive(false);
        }
        bool record; Vector3 fishFrom;

        void Showing(float dt)
        {
            // it hangs from the line in front of Harper, flapping less and less
            swing = Mathf.MoveTowards(swing, -0.25f, dt * 1.6f); var c = p.cam.transform; float u = Mathf.SmoothStep(0f, 1f, stT / 0.7f), len = hooked.Length(kg); Vector3 fw = Flat(c.forward).normalized, goal = PlayerView.Third ? p.head.position + fw * 0.95f - Vector3.up * 0.15f : c.position + c.forward * (0.75f + len * 0.9f) - c.right * 0.12f + c.up * (0.06f + len * 0.42f);
            Vector3 mouth = Vector3.Lerp(castTo, goal, u); float flap = Mathf.Exp(-stT * 0.55f) * 16f; Vector3 side = PlayerView.Third ? fw : c.right;
            if (fishGo != null)
            {
                var rot = Quaternion.LookRotation(Vector3.up, -fw) * Quaternion.Euler(0f, 0f, 90f + Mathf.Sin(stT * 1.1f) * 24f); fishGo.transform.rotation = rot * Quaternion.Euler(Mathf.Sin(stT * 6f) * flap * 0.3f, Mathf.Sin(stT * 17f) * flap, 0f); fishGo.transform.position = mouth - fishGo.transform.forward * (0.5f * len);
            }
            bobPos = mouth; if (stT < 0.8f) return;
            bool keep = AutoPlay ? stT > 3.5f : GameInput.InteractPressed, free = !AutoPlay && GameInput.HolsterPressed; if (!keep && !free) return;
            if (keep)
            {
                // a big one is worth two of the usual cut
                int n = kg > Mathf.Lerp(hooked.minKg, hooked.maxKg, 0.42f) ? 2 : 1; if (!Needs.Add(hooked.food.id, n) && !(n == 2 && Needs.Add(hooked.food.id, n = 1))) { LC.Note("A bolsa já tem peixe demais desse tipo: solte ou venda."); if (!AutoPlay) return; n = 0; }
                LC.Note(hooked.name + " guardado na bolsa" + (n > 1 ? " (rende dois)" : "") + "."); AudioManager.At(SoundBank.I?.Pickup, p.head.position, 0.6f);
            }
            else { WaterFx.Splash(castTo, 0.35f); GameEvents.Add("pesca_soltos"); LC.Note(hooked.name + " de volta para a água."); }
            if (fishGo != null) Destroy(fishGo); SaveSystem.RequestAutosave(); Again();
        }

        void UseBait() { if (bait == 2 && state != St.Fight && rng.Range(0f, 1f) < 0.5f) return; if (bait == 2 && rng.Range(0f, 1f) < 0.8f) return; Needs.Remove(BaitIds[bait], 1); }

        void Lose(string why) { LC.Note(why); Again(); }

        /// <summary>Back to the start of a throw, or out of here when the bait is over.</summary>
        void Again()
        {
            tension = 0f; hooked = null; rodYaw = 0f; bobber.gameObject.SetActive(false); line.enabled = false; armed = false;
            if (Needs.Count(BaitIds[bait]) == 0) { for (int b = 0; b < 3; b++) if (Needs.Count(BaitIds[b]) > 0) { bait = b; LC.Note("Isca trocada: " + BaitNames[b] + "."); Go(St.Ready); return; } LC.Note("Acabou a isca."); Release(); return; }
            Go(St.Ready);
        }

        void Clicks(float dt, float rate) { clickT -= dt * rate; if (clickT <= 0f) { clickT = 0.075f; WaterFx.Click(p.head.position + p.transform.forward * 0.4f, rng.Range(0.92f, 1.08f)); } }

        // ---- lab player
        bool AutoHeld() => state == St.Ready ? stT > 0.8f : state == St.Charge ? stT < 0.75f : state == St.Fight && tension < (running ? 0.45f : 0.72f);
        bool AutoPress() => state == St.Bite && stT > 0.35f;

        // ------------------------------------------------------------------ rod, line and float in the picture

        Vector3 TipWorld()
        {
            if (PlayerView.Third || p.viewCam == null || !p.viewCam.enabled) return tp.Tip.position;
            Vector3 s = p.viewCam.WorldToViewportPoint(fp.Tip.position); if (s.z <= 0.05f) return p.cam.transform.TransformPoint(0.3f, 0.6f, 1.2f); return p.cam.ViewportPointToRay(new Vector3(s.x, s.y, 0f)).GetPoint(Mathf.Max(0.6f, s.z));
        }

        void LateUpdate()
        {
            if (state == St.Off || p == null || fpRoot == null) return; float dt = Time.deltaTime; bool third = PlayerView.Third;
            if (fpRoot.gameObject.activeSelf == third) fpRoot.gameObject.SetActive(!third); if (tpRoot.gameObject.activeSelf != third) tpRoot.gameObject.SetActive(third);
            // the swing: -1 rod back over the shoulder, 0 at rest, 1 whipped forward
            float up = state == St.Fight ? 34f + 14f * Mathf.Clamp01(tension) : 26f, pit = swing < 0f ? Mathf.Lerp(up, 118f, Mathf.SmoothStep(0f, 1f, -swing)) : Mathf.Lerp(up, -4f, swing), bob = Mathf.Sin(Time.time * 1.3f) * 0.6f;
            Vector3 pull = (bobPos - TipWorld()).normalized; float bend = state == St.Fight ? 0.18f + 0.95f * tension : state == St.Show ? 0.35f + 0.3f * Mathf.InverseLerp(0.3f, 6f, kg) : state == St.Bite ? 0.4f : state == St.Fly && stT < 0.2f ? 0.45f : state == St.Charge ? 0.12f : 0.05f;
            if (!third)
            {
                fp.transform.localPosition = new Vector3(0.17f + rodYaw * 0.08f, -0.2f + (swing < 0f ? -swing * 0.13f : 0f), 0.42f - (swing < 0f ? -swing * 0.12f : 0f)); fp.transform.localRotation = Quaternion.Euler(-pit + bob, -5f + rodYaw * 26f, 0f); fp.Pose(bend, state == St.Fly ? (swing > 0f ? p.cam.transform.up : -p.cam.transform.forward) : pull, turns, dt);
                if (arms != null) arms.gripL.position = fp.CrankKnob.position; PlayerView.HandProp = null;
            }
            else
            {
                var b = PlayerView.BodyChest(out Transform bt); if (b != null)
                {
                    tp.transform.SetPositionAndRotation(b.position + bt.forward * 0.3f + bt.right * 0.14f - bt.up * (0.2f - 0.25f * Mathf.Max(0f, -swing)), bt.rotation * Quaternion.Euler(-pit + bob, rodYaw * 28f, 0f)); PlayerView.HandProp = tp.transform;
                }
                tp.Pose(bend, state == St.Fly ? (swing > 0f ? Vector3.up : -p.transform.forward) : pull, turns, dt);
            }
            if (!line.enabled) return;
            Vector3 a = TipWorld(), e = bobPos + Vector3.up * (state == St.Show ? 0f : 0.05f); float sag = state == St.Fight ? 0.25f * (1f - Mathf.Clamp01(tension * 1.6f)) : state == St.Show ? 0f : state == St.Fly ? 0.1f : 0.55f, L = Vector3.Distance(a, e);
            for (int i = 0; i < pts.Length; i++) { float u = i / (pts.Length - 1f); var v = Vector3.Lerp(a, e, u); v.y -= Mathf.Sin(u * Mathf.PI) * sag * L * 0.12f; if (state != St.Show) v.y = Mathf.Max(v.y, level + 0.005f); pts[i] = v; }
            line.SetPositions(pts); line.widthMultiplier = 0.0035f + 0.0002f * L; bobber.position = bobPos; bobber.rotation = Quaternion.Euler(Mathf.Sin(Time.time * 1.7f) * 7f + (state == St.Fight ? 40f : 0f), 0f, Mathf.Cos(Time.time * 1.3f) * 7f);
        }

        // ------------------------------------------------------------------ fish that jump on their own

        void Jumps(float dt)
        {
            jumpT -= dt; if (jumpT > 0f || LC.P == null) return; jumpT = rng.Range(5f, 16f); Spot best = null; float bd = 55f; foreach (var s in Spots) { float d = LC.Flat(s.stand, LC.PPos); if (d < bd) { bd = d; best = s; } }
            if (best == null || !FishModel.Ready) return;
            for (int i = 0; i < 6; i++)
            {
                Vector2 q = LC.V2(best.water) + rng.InsideCircle(best.kind == WaterKind.Lake ? 14f : best.kind == WaterKind.Pond ? 8f : 2.5f); if (!WaterAt(q, out float lv, out _)) continue; var pos = new Vector3(q.x, lv, q.y);
                if (rng.Range(0f, 1f) < 0.45f) { WaterFx.Ring(pos, rng.Range(0.8f, 1.6f), 2.2f, 0.4f); if (rng.Range(0f, 1f) < 0.4f) WaterFx.Splash(pos, 0.12f); return; }
                float sum = 0f; foreach (var f in Fish) sum += f.water[(int)best.kind]; float r = rng.Range(0f, sum); FishDef pick = Fish[0]; foreach (var f in Fish) { r -= f.water[(int)best.kind]; if (r <= 0f) { pick = f; break; } }
                FishJump.Start(transform, pick, pos, rng.Range(0f, 360f), pick.Length(Mathf.Lerp(pick.minKg, pick.maxKg, rng.Range(0.05f, 0.4f)))); return;
            }
        }

        // ------------------------------------------------------------------ HUD

        GameObject hud; Text title, hint; RectTransform fill; Image fillI, barI; Text barT;
        void HudBuild()
        {
            if (hud != null) { hud.SetActive(true); return; }
            hud = new GameObject("PescaHUD"); hud.transform.SetParent(transform, false); var cv = hud.AddComponent<Canvas>(); cv.renderMode = RenderMode.ScreenSpaceOverlay; cv.sortingOrder = 9; var sc = hud.AddComponent<CanvasScaler>(); sc.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize; sc.referenceResolution = new Vector2(1920, 1080); sc.matchWidthOrHeight = 0.5f;
            var root = hud.transform; Vector2 mid = new Vector2(0.5f, 0f), piv = new Vector2(0.5f, 0f);
            title = UIB.Txt(root, "Titulo", "", 30, new Color(0.95f, 0.9f, 0.78f), TextAnchor.MiddleCenter, FontStyle.Bold); UIB.Place(title.rectTransform, mid, piv, new Vector2(0f, 214f), new Vector2(1000f, 42f));
            barI = UIB.Img(root, "Barra", new Color(0f, 0f, 0f, 0.6f)); UIB.Place(barI.rectTransform, mid, piv, new Vector2(0f, 178f), new Vector2(460f, 22f)); fillI = UIB.Img(barI.transform, "Nivel", Color.white); fill = fillI.rectTransform; fill.anchorMin = new Vector2(0f, 0f); fill.anchorMax = new Vector2(0f, 1f); fill.pivot = new Vector2(0f, 0.5f); fill.offsetMin = new Vector2(3f, 3f); fill.offsetMax = new Vector2(3f, -3f);
            barT = UIB.Txt(barI.transform, "Rotulo", "", 17, Color.white, TextAnchor.MiddleCenter); UIB.Stretch(barT.rectTransform);
            hint = UIB.Txt(root, "Dica", "", 21, new Color(0.8f, 0.77f, 0.7f), TextAnchor.MiddleCenter); UIB.Place(hint.rectTransform, mid, piv, new Vector2(0f, 140f), new Vector2(1200f, 32f));
        }

        void Bar(bool on, float v, Color c, string t) { if (barI.gameObject.activeSelf != on) barI.gameObject.SetActive(on); if (!on) return; fill.sizeDelta = new Vector2(454f * Mathf.Clamp01(v), fill.sizeDelta.y); fillI.color = c; barT.text = t; }

        void Hud(bool held)
        {
            if (hud == null || state == St.Off) return; string t = "", h = "";
            switch (state)
            {
                case St.Ready: t = ""; h = "Segure o botão esquerdo para arremessar   ·   isca: " + BaitNames[bait] + " ×" + Needs.Count(BaitIds[bait]) + "   ·   [Q] guardar a vara"; Bar(false, 0, Color.white, ""); break;
                case St.Charge: h = "Solte para arremessar"; Bar(true, power, Color.Lerp(new Color(0.55f, 0.65f, 0.35f), new Color(0.95f, 0.7f, 0.25f), power), "força"); break;
                case St.Fly: Bar(false, 0, Color.white, ""); break;
                case St.Wait: h = "Espere a boia afundar de vez   ·   segure para recolher devagar   ·   [Q] guardar a vara"; Bar(false, 0, Color.white, ""); break;
                case St.Bite: t = "PUXOU! CLIQUE!"; break;
                case St.Fight: t = running ? (fishDir > 0f ? "Corre para a direita  →   incline com [A]" : "←  Corre para a esquerda   incline com [D]") : "Cansou: recolha!"; h = "Segure: recolher   ·   solte: dar linha   ·   " + dist.ToString("0") + " m"; Bar(true, tension, tension > 0.8f ? new Color(0.9f, 0.2f, 0.12f) : tension < 0.12f ? new Color(0.5f, 0.6f, 0.75f) : new Color(0.5f, 0.75f, 0.35f), "tensão da linha"); break;
                case St.Show: t = hooked.name + "  —  " + Kg(kg) + "  ·  " + Mathf.RoundToInt(hooked.Length(kg) * 100f) + " cm" + (record ? "   <color=#e6b84f>novo recorde</color>" : ""); h = "[E] guardar   ·   [Q] soltar"; Bar(false, 0, Color.white, ""); break;
            }
            title.text = t; hint.text = h;
        }
    }

    /// <summary>A fish that leaves the water for a second and falls back.</summary>
    public class FishJump : MonoBehaviour
    {
        Vector3 a, v; float t, T; float lv;
        public static void Start(Transform parent, FishDef f, Vector3 at, float yaw, float len)
        {
            var g = FishModel.Spawn(f.id, parent, len); if (g == null) return; var j = g.AddComponent<FishJump>(); j.a = at; j.lv = at.y; j.v = Quaternion.Euler(0f, yaw, 0f) * Vector3.forward * 1.3f + Vector3.up * Random.Range(2.6f, 3.6f); j.T = 2f * j.v.y / 9.81f; WaterFx.Splash(at, 0.3f + len * 0.4f); j.Update();
        }
        void Update()
        {
            t += Time.deltaTime; if (t >= T) { WaterFx.Splash(new Vector3(transform.position.x, lv, transform.position.z), 0.5f); Destroy(gameObject); return; }
            transform.position = a + v * t + Vector3.down * (4.905f * t * t); transform.rotation = Quaternion.LookRotation(v + Vector3.down * 9.81f * t) * Quaternion.Euler(0f, Mathf.Sin(t * 30f) * 14f, t * 160f);
        }
    }
}
