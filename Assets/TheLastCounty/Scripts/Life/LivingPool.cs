using System.Collections.Generic;
using UnityEngine;

namespace TheLastCounty
{
    /// <summary>
    /// Living County 2.0: pool on the Cervo Negro's table, against Earl Tolliver, a regular, for a bet. A simplified
    /// eight-ball: the first ball pocketed decides the group (solids 1-7 or stripes 9-15); a turn goes on while the player
    /// pockets her own balls; scratching (the cue ball in a pocket) passes the turn and the cue ball goes back to its spot;
    /// the 8 wins once the group is cleared and loses before. Ball physics in the table's plane (rolling friction,
    /// cushions, elastic collisions, six pockets), substeps of 2 ms. The view goes overhead: mouse to aim, hold the left
    /// button to charge and release to shoot, Q to give up. The opponent picks the straightest pot it can see and misses a
    /// little. Nothing of a game is saved (only the money).
    /// </summary>
    public class PoolGame : MonoBehaviour
    {
        public static PoolGame I;
        public static bool Playing => I != null && I.active;
        const float R = 0.0286f, HX = 1.08f, HZ = 0.53f, PocketR = 0.062f, Fric = 0.9f, Cushion = 0.78f;
        static readonly Vector2[] Pockets = { new Vector2(-HX, -HZ), new Vector2(0f, -HZ - 0.01f), new Vector2(HX, -HZ), new Vector2(-HX, HZ), new Vector2(0f, HZ + 0.01f), new Vector2(HX, HZ) };

        Transform table; Vector3 tableLocal = new Vector3(4f, 0.74f + R, 1.5f);
        readonly Vector2[] pos = new Vector2[16], vel = new Vector2[16];
        readonly bool[] inPlay = new bool[16];
        readonly Transform[] balls = new Transform[16];
        Transform cue; Camera cam; Transform guide;
        Vector2 lastMouse; bool waitRelease, overlay, active, playerTurn, moving, shotPocketedOwn, scratch, firstPocketed, aiCharging;
        int playerGroup;   // 0 undecided, 1 solids, 2 stripes
        int bet; float aim, power, powerDir = 1f, aiT, aiPower; string status = "";
        LcActor earl; Vector3 oldCamLocal; bool hadMain;
        readonly Rng rng = new Rng(System.Environment.TickCount ^ 0x99);
        GUIStyle style, big;

        public static void Setup(Transform bar)
        {
            if (bar == null) return;
            var go = new GameObject("Sinuca");
            go.transform.SetParent(bar, false);
            I = go.AddComponent<PoolGame>();
            I.table = bar;
            I.DrawTable();
            var at = new GameObject("JogarSinuca");
            at.transform.SetParent(bar, false);
            at.transform.localPosition = new Vector3(4f, 0.9f, 1.5f);
            var ai = at.AddComponent<ActionInteractable>();
            ai.promptFunc = () => Playing ? "" : "Jogar sinuca";
            ai.condition = () => !Playing;
            ai.action = () => I.Offer();
            ai.EnsureTrigger(new Vector3(2.6f, 0.6f, 1.5f));
        }

        /// <summary>The bar's table is a plain slab: the six pockets and the cushions are drawn on it.</summary>
        void DrawTable()
        {
            var black = Mats.Lit(new Color(0.02f, 0.02f, 0.02f), null, 1f, 0.05f);
            var rail = Mats.Lit(new Color(0.06f, 0.24f, 0.12f), null, 1f, 0.1f);
            float y = tableLocal.y - R;
            foreach (var pk in Pockets)
            {
                var c = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                Destroy(c.GetComponent<Collider>());
                c.name = "Cacapa"; c.transform.SetParent(table, false);
                c.transform.localPosition = new Vector3(tableLocal.x + pk.x, y + 0.003f, tableLocal.z + pk.y);
                c.transform.localScale = new Vector3(PocketR * 2.1f, 0.003f, PocketR * 2.1f);
                c.GetComponent<Renderer>().sharedMaterial = black;
            }
            // cushions: between the pockets, along the four sides
            void Rail(float cx, float cz, float sx, float sz)
            {
                var b = GameObject.CreatePrimitive(PrimitiveType.Cube);
                Destroy(b.GetComponent<Collider>());
                b.name = "Tabela"; b.transform.SetParent(table, false);
                b.transform.localPosition = new Vector3(tableLocal.x + cx, y + 0.018f, tableLocal.z + cz);
                b.transform.localScale = new Vector3(sx, 0.036f, sz);
                b.GetComponent<Renderer>().sharedMaterial = rail;
            }
            float gap = PocketR * 1.25f, t = 0.035f;
            float halfLen = HX - gap;
            foreach (float sz in new[] { -1f, 1f })
            {
                Rail(-HX * 0.5f, sz * (HZ + t * 0.5f), HX - gap * 1.6f, t);
                Rail(HX * 0.5f, sz * (HZ + t * 0.5f), HX - gap * 1.6f, t);
            }
            foreach (float sx in new[] { -1f, 1f }) Rail(sx * (HX + t * 0.5f), 0f, t, 2f * (HZ - gap));
        }

        void Offer()
        {
            LC.Choose("Sinuca no Cervo Negro", "Earl Tolliver passa giz no taco sem tirar os olhos da mesa. \"Uma partida? Oito-bola, regra de bar. Quem encaçapar a preta antes da hora perde.\"\n\n" +
                      "<size=18><color=#9a9284>Mouse: mirar · segurar o botão esquerdo: força, soltar: tacada · Q: desistir. A primeira bola encaçapada define o seu grupo (lisas ou listradas).</color></size>",
                ("Valendo $25", () => Begin(25)),
                ("Valendo $10", () => Begin(10)),
                ("Só pela diversão", () => Begin(0)),
                ("Agora não", () => { }));
        }

        Vector3 W(Vector2 q) => table.TransformPoint(tableLocal + new Vector3(q.x, 0f, q.y));
        Vector2 Lp(Vector3 w) { var l = table.InverseTransformPoint(w) - tableLocal; return new Vector2(l.x, l.z); }

        void Begin(int amount)
        {
            if (amount > 0 && !Economy.Spend(amount, "aposta na sinuca")) { UIManager.I?.Notify("Sem dinheiro para essa aposta."); return; }
            bet = amount; active = true; waitRelease = true; power = 0f; playerTurn = true; playerGroup = 0; firstPocketed = false; status = "Sua vez: quebre o triângulo.";
            BuildBalls(); Rack();
            var p = LC.P;
            p.Weapons?.HolsterNow();
            // the game's own overlay mode: Harper stands still, the world waits, the cursor is free to aim with
            GameManager.I?.PushOverlay(); overlay = true;
            // overhead camera
            var cgo = new GameObject("CameraSinuca");
            cgo.transform.SetParent(table, false);
            cam = cgo.AddComponent<Camera>();
            cam.nearClipPlane = 0.05f; cam.farClipPlane = 30f; cam.fieldOfView = 50f; cam.depth = (p.cam != null ? p.cam.depth : 0f) + 5f;
            cam.cullingMask = ~((1 << Layers.Player) | (1 << Layers.Viewmodel));
            cgo.transform.position = W(Vector2.zero) + table.up * 2.15f - table.forward * 0.25f;
            cgo.transform.rotation = Quaternion.LookRotation(W(Vector2.zero) - cgo.transform.position, table.forward);
            hadMain = p.cam != null && p.cam.enabled;
            if (p.cam != null) p.cam.enabled = false;
            if (earl == null)
            {
                earl = LcActor.Create(transform, table.TransformPoint(new Vector3(4f, 0f, 0.4f)), table.eulerAngles.y, CharacterModels.Has("ash_m4") ? "ash_m4" : "joe", NpcGun.None, "Earl", false);
                earl.lookAt = p.transform;
            }
            GameEvents.Add("sinuca_partidas");
        }

        void BuildBalls()
        {
            if (balls[0] != null) return;
            Color[] cols = { Color.white, new Color(0.95f, 0.8f, 0.1f), new Color(0.1f, 0.2f, 0.8f), new Color(0.85f, 0.1f, 0.1f), new Color(0.4f, 0.1f, 0.55f), new Color(0.95f, 0.45f, 0.05f), new Color(0.05f, 0.5f, 0.2f), new Color(0.5f, 0.1f, 0.08f), new Color(0.04f, 0.04f, 0.04f) };
            for (int i = 0; i < 16; i++)
            {
                var s = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                Destroy(s.GetComponent<Collider>());
                s.name = "Bola" + i;
                s.transform.SetParent(transform, false);
                s.transform.localScale = Vector3.one * R * 2f;
                Color c = i <= 8 ? cols[i] : Color.Lerp(cols[i - 8], Color.white, 0.45f);
                var m = Mats.Lit(c, null, 1f, 0.75f);
                s.GetComponent<Renderer>().sharedMaterial = m;
                s.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                balls[i] = s.transform;
            }
            var cg = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            Destroy(cg.GetComponent<Collider>());
            cg.name = "Taco"; cg.transform.SetParent(transform, false);
            cg.transform.localScale = new Vector3(0.012f, 0.7f, 0.012f);
            cg.GetComponent<Renderer>().sharedMaterial = WM.Wood;
            cue = cg.transform;
            var lg = GameObject.CreatePrimitive(PrimitiveType.Cube);
            Destroy(lg.GetComponent<Collider>());
            lg.name = "Mira"; lg.transform.SetParent(transform, false);
            lg.GetComponent<Renderer>().sharedMaterial = Mats.Lit(new Color(0.95f, 0.95f, 0.85f), null, 1f, 0f);
            lg.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            guide = lg.transform;
        }

        void Rack()
        {
            pos[0] = new Vector2(-HX * 0.5f, 0f);
            // the triangle: 8 in the middle of the third row, a solid and a stripe at the back corners
            int[] order = { 1, 9, 2, 10, 8, 3, 11, 4, 12, 5, 13, 6, 14, 7, 15 };
            int k = 0; float dx = R * 2f * 0.8660254f + 0.0005f;
            for (int row = 0; row < 5; row++)
                for (int j = 0; j <= row; j++)
                    pos[order[k++]] = new Vector2(HX * 0.5f + row * dx, (j - row * 0.5f) * (R * 2f + 0.0005f));
            for (int i = 0; i < 16; i++) { vel[i] = Vector2.zero; inPlay[i] = true; balls[i].gameObject.SetActive(true); }
            Sync();
        }

        void Sync() { for (int i = 0; i < 16; i++) if (inPlay[i]) balls[i].position = W(pos[i]); }

        static bool Solid(int b) => b >= 1 && b <= 7;
        static bool Stripe(int b) => b >= 9;
        bool Own(int b, int group) => group == 1 ? Solid(b) : group == 2 ? Stripe(b) : b != 8 && b != 0;
        int Remaining(int group) { int n = 0; for (int i = 1; i < 16; i++) if (inPlay[i] && i != 8 && (group == 1 ? Solid(i) : Stripe(i))) n++; return n; }
        int OppGroup => playerGroup == 0 ? 0 : 3 - playerGroup;

        void Update()
        {
            if (!active) return;
            float dt = Mathf.Min(Time.unscaledDeltaTime, 0.05f);
            if (GameInput.HolsterPressed) { End(false, "Você desistiu da partida."); return; }
            // the click that chose the bet is no shot: wait until the button is up
            if (waitRelease) { if (GameInput.FireHeld) return; waitRelease = false; }
            if (moving) { Simulate(dt); Sync(); if (!AnyMoving()) TurnOver(); UpdateCue(false); return; }
            if (playerTurn)
            {
                Vector2 mp = GameInput.MousePosition;
                if ((mp - lastMouse).sqrMagnitude > 1f && cam != null)
                {
                    lastMouse = mp;
                    var ray = cam.ScreenPointToRay(mp);
                    var plane = new Plane(table.up, W(pos[0]));
                    if (plane.Raycast(ray, out float hitD))
                    {
                        Vector2 q = Lp(ray.GetPoint(hitD)) - pos[0];
                        if (q.sqrMagnitude > 1e-4f) aim = Mathf.Atan2(q.y, q.x) * Mathf.Rad2Deg;
                    }
                }
                aim += GameInput.Move.x * dt * -25f;   // A/D: fine aim
                if (GameInput.FireHeld) { power += powerDir * dt * 0.9f; if (power > 1f) { power = 1f; powerDir = -1f; } if (power < 0.05f) { power = 0.05f; powerDir = 1f; } }
                else if (power > 0.06f) { Shoot(aim, power); power = 0f; powerDir = 1f; }
                UpdateCue(true);
            }
            else
            {
                aiT -= dt;
                if (!aiCharging) { aiCharging = true; aiT = 1.6f; PlanAi(); }
                UpdateCue(true);
                if (aiT <= 0f) { aiCharging = false; Shoot(aim, aiPower); }
            }
        }

        void UpdateCue(bool show)
        {
            bool vis = show && inPlay[0];
            cue.gameObject.SetActive(vis); guide.gameObject.SetActive(vis && playerTurn);
            if (!vis) return;
            Vector2 d = new Vector2(Mathf.Cos(aim * Mathf.Deg2Rad), Mathf.Sin(aim * Mathf.Deg2Rad));
            float back = 0.05f + power * 0.18f + 0.35f;
            Vector3 c = W(pos[0]), tip = W(pos[0] - d * (0.05f + power * 0.18f)), end = W(pos[0] - d * (back + 0.35f));
            cue.position = (tip + end) * 0.5f + table.up * 0.02f;
            cue.rotation = Quaternion.FromToRotation(Vector3.up, (tip - end).normalized);
            Vector3 g1 = W(pos[0] + d * 0.6f) - table.up * (R * 0.9f), g0 = c - table.up * (R * 0.9f);
            guide.position = (g0 + g1) * 0.5f;
            guide.rotation = Quaternion.LookRotation(g1 - g0, table.up);
            guide.localScale = new Vector3(0.006f, 0.001f, (g1 - g0).magnitude);
        }

        void Shoot(float deg, float pw)
        {
            Vector2 d = new Vector2(Mathf.Cos(deg * Mathf.Deg2Rad), Mathf.Sin(deg * Mathf.Deg2Rad));
            vel[0] = d * Mathf.Lerp(0.6f, 5.2f, pw);
            moving = true; shotPocketedOwn = false; scratch = false;
            AudioManager.At(SoundBank.I?.PunchHit, W(pos[0]), 0.25f, 0.2f);
        }

        bool AnyMoving() { for (int i = 0; i < 16; i++) if (inPlay[i] && vel[i].sqrMagnitude > 1e-5f) return true; return false; }

        void Simulate(float dt)
        {
            int steps = Mathf.CeilToInt(dt / 0.002f);
            float h = dt / steps;
            for (int s = 0; s < steps; s++)
            {
                for (int i = 0; i < 16; i++)
                {
                    if (!inPlay[i]) continue;
                    float sp = vel[i].magnitude;
                    if (sp < 0.01f) { vel[i] = Vector2.zero; continue; }
                    vel[i] *= Mathf.Max(0f, sp - Fric * h) / sp;
                    pos[i] += vel[i] * h;
                    // pockets
                    foreach (var pk in Pockets)
                        if ((pos[i] - pk).sqrMagnitude < PocketR * PocketR) { Pocket(i); break; }
                    if (!inPlay[i]) continue;
                    // cushions (the pockets' mouths are open)
                    if (Mathf.Abs(pos[i].x) > HX - R && !NearPocket(pos[i])) { pos[i].x = Mathf.Sign(pos[i].x) * (HX - R); vel[i].x = -vel[i].x * Cushion; Click(i, 0.1f); }
                    if (Mathf.Abs(pos[i].y) > HZ - R && !NearPocket(pos[i])) { pos[i].y = Mathf.Sign(pos[i].y) * (HZ - R); vel[i].y = -vel[i].y * Cushion; Click(i, 0.1f); }
                    if (Mathf.Abs(pos[i].x) > HX + 0.05f || Mathf.Abs(pos[i].y) > HZ + 0.05f) Pocket(i);
                }
                for (int i = 0; i < 16; i++)
                {
                    if (!inPlay[i]) continue;
                    for (int j = i + 1; j < 16; j++)
                    {
                        if (!inPlay[j]) continue;
                        Vector2 d = pos[j] - pos[i];
                        float dd = d.sqrMagnitude;
                        if (dd >= 4f * R * R || dd < 1e-10f) continue;
                        float dist = Mathf.Sqrt(dd); Vector2 n = d / dist;
                        float overlap = 2f * R - dist;
                        pos[i] -= n * overlap * 0.5f; pos[j] += n * overlap * 0.5f;
                        float rel = Vector2.Dot(vel[i] - vel[j], n);
                        if (rel <= 0f) continue;
                        float imp = rel * 0.97f;
                        vel[i] -= n * imp; vel[j] += n * imp;
                        if (rel > 0.3f) Click(i, Mathf.Clamp01(rel * 0.15f));
                    }
                }
            }
        }

        bool NearPocket(Vector2 q) { foreach (var pk in Pockets) if ((q - pk).sqrMagnitude < (PocketR * 1.6f) * (PocketR * 1.6f)) return true; return false; }

        float clickT;
        void Click(int i, float v) { if (Time.unscaledTime - clickT < 0.05f) return; clickT = Time.unscaledTime; AudioManager.At(SoundBank.I?.UIClick, W(pos[i]), Mathf.Clamp(v, 0.05f, 0.6f), 0.2f, 1f, 12f); }

        void Pocket(int i)
        {
            inPlay[i] = false; vel[i] = Vector2.zero; balls[i].gameObject.SetActive(false);
            if (i == 0) { scratch = true; return; }
            if (i == 8)
            {
                int g = playerTurn ? playerGroup : OppGroup;
                bool cleared = g != 0 && Remaining(g) == 0;
                bool shooterWins = cleared && !scratch;
                bool playerWins = playerTurn ? shooterWins : !shooterWins;
                moving = false;
                End(playerWins, playerWins ? (playerTurn ? "Bola 8 na caçapa. Você venceu!" : "Earl encaçapou a 8 antes da hora. Você venceu!") : (playerTurn ? "A 8 caiu antes da hora. Você perdeu." : "Earl encaçapou a 8. Ele venceu."));
                return;
            }
            if (playerGroup == 0)
            {
                // the first ball decides the groups
                bool solid = Solid(i);
                playerGroup = playerTurn ? (solid ? 1 : 2) : (solid ? 2 : 1);
                status = "Você joga com as " + (playerGroup == 1 ? "lisas (1–7)." : "listradas (9–15).");
            }
            int shooter = playerTurn ? playerGroup : OppGroup;
            if (Own(i, shooter)) shotPocketedOwn = true;
        }

        void TurnOver()
        {
            moving = false;
            if (!active) return;
            for (int i = 0; i < 16; i++) vel[i] = Vector2.zero;
            if (scratch)
            {
                // the cue ball back on its spot (moved along if a ball is there)
                Vector2 q = new Vector2(-HX * 0.5f, 0f);
                for (int t = 0; t < 20 && Blocked(q); t++) q.y += R * 2.2f * (t % 2 == 0 ? 1 : -1) * (t + 1);
                pos[0] = q; inPlay[0] = true; balls[0].gameObject.SetActive(true);
                Sync();
            }
            bool again = shotPocketedOwn && !scratch;
            if (!again) playerTurn = !playerTurn;
            status = (scratch ? "Bola branca na caçapa! " : "") + (playerTurn ? "Sua vez." : "Vez do Earl.") + (playerGroup != 0 ? "  Lisas: " + Remaining(1) + "  ·  Listradas: " + Remaining(2) : "");
        }

        bool Blocked(Vector2 q) { for (int i = 1; i < 16; i++) if (inPlay[i] && (pos[i] - q).sqrMagnitude < 4f * R * R * 1.2f) return true; return false; }

        void PlanAi()
        {
            int g = OppGroup;
            bool onlyEight = g != 0 && Remaining(g) == 0;
            float bestScore = float.MaxValue; float bestAim = rng.Range(0f, 360f); float bestPw = 0.6f;
            for (int b = 1; b < 16; b++)
            {
                if (!inPlay[b]) continue;
                if (onlyEight ? b != 8 : (b == 8 || (g != 0 && !Own(b, g)))) continue;
                foreach (var pk in Pockets)
                {
                    Vector2 toPk = pk - pos[b]; float dp = toPk.magnitude; if (dp < 1e-4f) continue;
                    Vector2 ghost = pos[b] - toPk / dp * 2f * R;
                    Vector2 toGhost = ghost - pos[0]; float dg = toGhost.magnitude; if (dg < 1e-4f) continue;
                    float cut = Vector2.Angle(toGhost, toPk);
                    if (cut > 70f) continue;
                    if (!PathClear(pos[0], ghost, b) || !PathClear(pos[b], pk, b)) continue;
                    float score = cut * 0.03f + dg + dp;
                    if (score < bestScore) { bestScore = score; bestAim = Mathf.Atan2(toGhost.y, toGhost.x) * Mathf.Rad2Deg; bestPw = Mathf.Clamp(0.25f + (dg + dp) * 0.28f, 0.3f, 0.85f); }
                }
            }
            if (bestScore == float.MaxValue)
            {
                // nothing straight: hit the nearest own ball firmly
                float nd = float.MaxValue;
                for (int b = 1; b < 16; b++) if (inPlay[b] && b != 8 && (g == 0 || Own(b, g))) { float d = (pos[b] - pos[0]).sqrMagnitude; if (d < nd) { nd = d; bestAim = Mathf.Atan2(pos[b].y - pos[0].y, pos[b].x - pos[0].x) * Mathf.Rad2Deg; } }
                bestPw = 0.65f;
            }
            aim = bestAim + rng.Range(-2.2f, 2.2f); aiPower = bestPw * rng.Range(0.9f, 1.1f);
            if (pos[0].x < -HX * 0.4f && playerGroup == 0 && !firstPocketed) aiPower = 0.95f;
        }

        bool PathClear(Vector2 a, Vector2 b, int ignore)
        {
            Vector2 ab = b - a; float len2 = ab.sqrMagnitude; if (len2 < 1e-6f) return true;
            for (int i = 1; i < 16; i++)
            {
                if (!inPlay[i] || i == ignore) continue;
                float t = Mathf.Clamp01(Vector2.Dot(pos[i] - a, ab) / len2);
                if ((a + ab * t - pos[i]).sqrMagnitude < 4f * R * R) return false;
            }
            return true;
        }

        void End(bool won, string msg)
        {
            active = false; moving = false;
            if (overlay) { overlay = false; GameManager.I?.PopOverlay(); }
            var p = LC.P;
            if (cam != null) Destroy(cam.gameObject);
            if (p != null && p.cam != null) p.cam.enabled = true;
            for (int i = 0; i < 16; i++) if (balls[i] != null) balls[i].gameObject.SetActive(false);
            if (cue != null) cue.gameObject.SetActive(false);
            if (guide != null) guide.gameObject.SetActive(false);
            if (earl != null) { Destroy(earl.gameObject); earl = null; }
            if (won) { GameEvents.Add("sinuca_vitorias"); if (bet > 0) Economy.Earn(bet * 2, "sinuca"); }
            LC.Think(msg + (bet > 0 ? (won ? " Ganhei " + Economy.Fmt(bet * 2) + "." : " Lá se foram " + Economy.Fmt(bet) + ".") : ""), 4f);
            SaveSystem.RequestAutosave();
        }

        void OnDisable() { if (active) End(false, "Partida interrompida."); }

        void OnGUI()
        {
            if (!active) return;
            if (style == null) { style = new GUIStyle(GUI.skin.label) { fontSize = Mathf.RoundToInt(Screen.height / 40f) }; style.normal.textColor = new Color(0.95f, 0.92f, 0.85f); big = new GUIStyle(style) { fontSize = style.fontSize + 6, fontStyle = FontStyle.Bold }; }
            float w = Screen.width, h = Screen.height;
            GUI.Label(new Rect(w * 0.03f, h * 0.03f, w * 0.9f, h * 0.06f), "SINUCA — " + (bet > 0 ? "aposta " + Economy.Fmt(bet) : "amistoso") + (playerGroup != 0 ? "   ·   você: " + (playerGroup == 1 ? "lisas" : "listradas") : ""), big);
            GUI.Label(new Rect(w * 0.03f, h * 0.09f, w * 0.9f, h * 0.05f), status, style);
            GUI.Label(new Rect(w * 0.03f, h * 0.92f, w * 0.9f, h * 0.05f), "Mouse: aponte onde bater   ·   A/D: ajuste fino   ·   segurar botão esquerdo: força   ·   soltar: tacada   ·   Q: desistir", style);
            if (playerTurn && !moving)
            {
                var bar = new Rect(w * 0.35f, h * 0.86f, w * 0.3f, h * 0.025f);
                GUI.Box(bar, GUIContent.none);
                GUI.Box(new Rect(bar.x, bar.y, bar.width * power, bar.height), GUIContent.none);
            }
        }
    }
}
