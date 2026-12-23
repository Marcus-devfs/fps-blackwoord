using UnityEngine;

namespace TheLastCounty
{
    /// <summary>What someone does with their hands while standing at a place.</summary>
    public enum WorkKind { None, Sweep, Fork, Chop, Hammer, Wash, Paint, Drink, Read, Feed, Fish, Wrench, Carry, Shelf, Wipe, Water, Wave }

    /// <summary>
    /// Etapa 2: activities. A tool built by code moves in front of the person and both hands follow it (HumanAnimator.holdR/holdL),
    /// over the idle clip. It pauses by itself while the person walks, talks or turns to Harper, so routines, dialogues and
    /// voices work exactly as before. No tool logic runs when the person is not on screen.
    /// </summary>
    [DefaultExecutionOrder(-10)]   // before HumanAnimator: the hands go to where the tool is now, not where it was a frame ago (an axe falls 9 cm in that time)
    public class WorkMotion : MonoBehaviour
    {
        public WorkKind kind; public NpcCharacter npc; HumanAnimator h; Transform tool, gR, gL; GameObject extra; float t, w, beat, seed; bool on; int hits; WorkKind built; Renderer rend; FishingRod rod;
        /// <summary>Carrying works while walking too.</summary>
        public bool loaded = true;
        float waveT, settle; WorkKind before;

        public static WorkMotion Set(NpcCharacter n, WorkKind k)
        {
            if (n == null || n.human == null) return null; var m = n.GetComponent<WorkMotion>(); if (m == null) { if (k == WorkKind.None) return null; m = n.gameObject.AddComponent<WorkMotion>(); m.npc = n; m.h = n.human; m.seed = Mathf.Abs(n.npcName.GetHashCode() % 97) * 0.13f; m.t = m.seed; m.rend = n.GetComponentInChildren<SkinnedMeshRenderer>(); }
            if (m.waveT > 0f) { m.before = k; return m; } if (m.kind != k) { m.kind = k; m.Build(); } m.h.steady = k != WorkKind.None && k != WorkKind.Carry; return m;
        }

        /// <summary>A short wave to whoever arrives.</summary>
        public static void Hello(NpcCharacter n)
        {
            var m = n.GetComponent<WorkMotion>(); if (m == null) m = Set(n, WorkKind.Wave); if (m == null || m.waveT > 0f) return; m.before = m.kind == WorkKind.Wave ? WorkKind.None : m.kind; m.kind = WorkKind.Wave; m.waveT = 1.8f; m.t = 0f; m.Build();
        }

        void OnDisable() { Release(); bay = 0f; if (kind == WorkKind.Wrench && extra != null) extra.SetActive(false); }
        void OnDestroy() { Release(); if (tool != null) Destroy(tool.gameObject); if (extra != null) Destroy(extra); }
        void Release() { if (h != null) { if (h.holdR == gR) h.holdR = null; if (h.holdL == gL) h.holdL = null; h.leanForward = 0f; } on = false; w = 0f; }

        void Build()
        {
            Release(); if (tool != null) Destroy(tool.gameObject); if (extra != null) Destroy(extra); tool = null; extra = null; rod = null; built = kind; if (kind == WorkKind.None) return;
            tool = transform.NewChild("Ferramenta"); gR = tool.NewChild("MaoD"); gL = tool.NewChild("MaoE"); var mb = new MeshBuilder(); Material wood = WM.Wood, metal = WM.Metal, white = WM.White;
            // tools lie along -Y from the origin (top hand) to the working end
            void Stick(Material m, float top, float bottom, float r) => mb.Cylinder(m, new Vector3(0f, bottom, 0f), top - bottom, r, r, 10);
            switch (kind)
            {
                case WorkKind.Sweep: Stick(wood, 0.16f, -1.12f, 0.013f); mb.Box(WM.Hay, new Vector3(0f, -1.25f, 0f), new Vector3(0.32f, 0.26f, 0.05f)); mb.Box(WM.CarRed, new Vector3(0f, -1.12f, 0f), new Vector3(0.26f, 0.04f, 0.06f)); break;
                case WorkKind.Fork: Stick(wood, 0.2f, -1.05f, 0.015f); mb.Box(metal, new Vector3(0f, -1.06f, 0f), new Vector3(0.2f, 0.02f, 0.02f)); for (int i = 0; i < 4; i++) mb.Cylinder(metal, new Vector3(-0.09f + i * 0.06f, -1.36f, 0f), 0.3f, 0.002f, 0.006f, 6); break;
                case WorkKind.Chop: Stick(wood, 0.1f, -0.68f, 0.016f); mb.Box(metal, new Vector3(0f, -0.66f, 0.07f), new Vector3(0.028f, 0.09f, 0.17f)); mb.Box(metal, new Vector3(0f, -0.66f, 0.16f), new Vector3(0.008f, 0.13f, 0.05f)); break;
                case WorkKind.Hammer: Stick(wood, 0.04f, -0.24f, 0.013f); mb.Box(metal, new Vector3(0f, -0.25f, 0.02f), new Vector3(0.03f, 0.03f, 0.13f)); break;
                case WorkKind.Wrench: Stick(metal, 0.03f, -0.2f, 0.009f); mb.Box(metal, new Vector3(0f, -0.22f, 0f), new Vector3(0.045f, 0.05f, 0.014f)); break;
                case WorkKind.Wash: case WorkKind.Wipe: mb.Box(kind == WorkKind.Wash ? WM.SidingYellow : white, new Vector3(0f, -0.02f, 0.03f), new Vector3(0.15f, 0.03f, 0.12f)); break;
                case WorkKind.Paint: Stick(wood, 0.03f, -0.13f, 0.011f); mb.Box(metal, new Vector3(0f, -0.15f, 0f), new Vector3(0.08f, 0.04f, 0.022f)); mb.Box(white, new Vector3(0f, -0.2f, 0f), new Vector3(0.08f, 0.06f, 0.018f)); break;
                case WorkKind.Drink: mb.Cylinder(white, new Vector3(0f, -0.04f, 0.035f), 0.1f, 0.034f, 0.041f, 16); mb.Cylinder(WM.Log, new Vector3(0f, 0.056f, 0.035f), 0.002f, 0.038f, 0.038f, 16); break;
                case WorkKind.Read: foreach (float s in new[] { -1f, 1f }) mb.Box(WM.Paper, new Vector3(s * 0.145f, 0.06f, 0.02f), new Vector3(0.29f, 0.4f, 0.004f), Quaternion.Euler(0f, s * 14f, 0f)); break;
                case WorkKind.Carry: mb.Box(WM.Plank, new Vector3(0f, 0.02f, 0f), new Vector3(0.46f, 0.3f, 0.34f)); foreach (float x in new[] { -0.2f, 0.2f }) mb.Box(wood, new Vector3(x, 0.02f, -0.175f), new Vector3(0.05f, 0.31f, 0.02f)); break;
                case WorkKind.Water: mb.Cylinder(WM.SidingGreen, new Vector3(0f, -0.3f, 0f), 0.22f, 0.09f, 0.09f, 18); mb.Cylinder(WM.SidingGreen, new Vector3(0f, -0.22f, 0.08f), 0.3f, 0.014f, 0.011f, 10, true, Quaternion.Euler(52f, 0f, 0f)); mb.Cylinder(metal, new Vector3(0f, -0.05f, 0.29f), 0.03f, 0.035f, 0.045f, 14, true, Quaternion.Euler(52f, 0f, 0f)); Stick(WM.SidingGreen, 0.01f, -0.1f, 0.012f); break;
                case WorkKind.Feed: mb.Cylinder(metal, new Vector3(0f, -0.32f, 0f), 0.24f, 0.09f, 0.12f, 18, false); mb.Cylinder(WM.Hay, new Vector3(0f, -0.14f, 0f), 0.004f, 0.108f, 0.108f, 16); Stick(metal, 0f, -0.09f, 0.004f); break;
            }
            if (mb.V.Count > 0) { var g = mb.BuildObject("Malha", tool); g.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On; }
            if (kind == WorkKind.Fish) rod = FishingRod.Create(tool, 0, true);
            if (kind == WorkKind.Chop) { var m2 = new MeshBuilder(); m2.Cylinder(WM.Log, Vector3.zero, 0.42f, 0.23f, 0.21f, 16); m2.Cylinder(WM.Log, new Vector3(0f, 0.42f, 0f), 0.3f, 0.075f, 0.075f, 10); for (int i = 0; i < 7; i++) m2.Cylinder(WM.Log, new Vector3(-0.75f + (i % 4) * 0.17f, 0.08f + (i / 4) * 0.15f, -0.2f), 0.42f, 0.075f, 0.075f, 9, true, Quaternion.Euler(90f, 0f, 0f)); extra = m2.BuildObject("Cepo", transform.parent); extra.transform.SetPositionAndRotation(WorldGround(transform.position + transform.forward * 0.82f), transform.rotation); }
            if (kind == WorkKind.Wrench && h.stayPut) { extra = Engine(); extra.transform.SetPositionAndRotation(transform.position, transform.rotation); bay = 0f; Bay(0f); }
            tool.gameObject.SetActive(false);
        }

        float bay; static readonly Collider[] found = new Collider[8];
        /// <summary>The mechanic works on whatever is parked in front; with nothing there, on an engine on a stand.</summary>
        void Bay(float dt)
        {
            bay -= dt; if (bay > 0f || extra == null) return; bay = 1f; int n = Physics.OverlapSphereNonAlloc(transform.position + transform.forward * 1.1f + Vector3.up * 0.95f, 0.4f, found, ~0, QueryTriggerInteraction.Ignore); bool car = false;
            for (int i = 0; i < n; i++) if (!found[i].transform.IsChildOf(transform) && !(found[i] is CharacterController)) car = true; if (extra.activeSelf == car) extra.SetActive(!car);
        }

        /// <summary>An engine block on a wheeled stand, a metre high, in front of the origin.</summary>
        GameObject Engine()
        {
            var e = new MeshBuilder(); Material iron = WM.Metal, dark = WM.Black, rust = WM.RustMetal; void B(Material m, float x, float y, float z, float sx, float sy, float sz) => e.Box(m, new Vector3(x, y, z), new Vector3(sx, sy, sz));
            B(rust, 0f, 0.74f, 0.92f, 0.52f, 0.26f, 0.34f); B(dark, 0f, 0.57f, 0.92f, 0.44f, 0.1f, 0.26f); foreach (float s in new[] { -1f, 1f }) { e.Box(iron, new Vector3(0f, 0.92f, 0.92f + s * 0.12f), new Vector3(0.5f, 0.1f, 0.15f), Quaternion.Euler(s * 24f, 0f, 0f)); for (int i = 0; i < 4; i++) e.Cylinder(dark, new Vector3(-0.18f + i * 0.12f, 0.72f, 0.92f + s * 0.19f), 0.12f, 0.022f, 0.022f, 8); }
            B(iron, 0f, 0.96f, 0.92f, 0.3f, 0.07f, 0.12f); e.Cylinder(dark, new Vector3(0f, 0.98f, 0.92f), 0.07f, 0.11f, 0.11f, 16); foreach (var c in new[] { new Vector3(0.29f, 0.66f, 0.92f), new Vector3(0.29f, 0.84f, 0.84f) }) e.Cylinder(iron, c - new Vector3(0.02f, 0f, 0f), 0.04f, 0.075f, 0.075f, 16, true, Quaternion.Euler(0f, 0f, -90f));
            B(WM.CarRed, -0.33f, 0.44f, 0.92f, 0.07f, 0.72f, 0.07f); B(WM.CarRed, -0.28f, 0.74f, 0.92f, 0.05f, 0.2f, 0.24f); B(WM.CarRed, 0f, 0.09f, 0.92f, 0.72f, 0.06f, 0.07f); foreach (float s in new[] { -1f, 1f }) { B(WM.CarRed, s * 0.33f, 0.09f, 0.92f, 0.07f, 0.06f, 0.56f); foreach (float z in new[] { -0.25f, 0.25f }) e.Cylinder(dark, new Vector3(s * 0.33f - 0.02f, 0.035f, 0.92f + z), 0.04f, 0.035f, 0.035f, 10, true, Quaternion.Euler(0f, 0f, -90f)); }
            return e.BuildObject("Motor", transform.parent);
        }

        Vector3 WorldGround(Vector3 p) { p.y = Ext.StandHeight(p, transform.position.y, transform); return p; }

        bool Allowed()
        {
            if (npc == null || h == null || kind == WorkKind.None || tool == null) return false; if (npc.KnockedDown || npc.Dead || h.Dead || h.scared) return false; if (npc.talk != null && npc.talk.talking) return false;
            if (kind == WorkKind.Carry) return loaded; return !npc.IsMoving;
        }

        void LateUpdate()
        {
            if (h == null) return; float dt = Time.deltaTime; if (waveT > 0f) { waveT -= dt; if (waveT <= 0f) { kind = before; Build(); } } if (kind == WorkKind.None || tool == null) return; if (kind == WorkKind.Wrench) Bay(dt);
            if (h.scared || npc.IsMoving) settle = h.scared ? 1.1f : 0.25f; else settle -= dt;   // the body takes a moment to come back from a fright or a step
            bool go = Allowed() && (settle <= 0f || (kind == WorkKind.Carry && !h.scared)); w = Mathf.MoveTowards(w, go ? 1f : 0f, dt * 3.5f); if (w <= 0.001f) { if (on) { Release(); tool.gameObject.SetActive(kind == WorkKind.Fork || kind == WorkKind.Sweep || kind == WorkKind.Chop ? false : false); } return; }
            if (!on) { on = true; tool.gameObject.SetActive(true); h.holdR = gR; w = Mathf.Max(w, 0.05f); Move(0f); } if (rend != null && !rend.isVisible && !HumanAnimator.LabLive) { if (w < 1f) { w = 1f; Move(0f); } return; } t += dt; Move(dt);
        }

        /// <summary>Tool from the top hand a towards the working end b (local to the person), turned about its axis.</summary>
        void Shaft(Vector3 a, Vector3 b, float gripDown, float roll = 0f)
        {
            Vector3 d = (b - a).normalized; tool.localPosition = a; tool.localRotation = Quaternion.FromToRotation(Vector3.down, d) * Quaternion.Euler(0f, roll, 0f); Hand(gR, a, 0.21f); if (gripDown > 0f) { Hand(gL, a + d * gripDown, -0.21f); h.holdL = gL; } else h.holdL = null;
        }
        void Hand(Transform g, Vector3 at, float shoulderX) { g.position = transform.TransformPoint(at); Vector3 f = at - new Vector3(shoulderX, 1.38f, 0f); g.rotation = transform.rotation * Quaternion.LookRotation(f.sqrMagnitude > 1e-4f ? f : Vector3.forward); }
        static float S(float x) => Mathf.SmoothStep(0f, 1f, x);
        void Hit(AudioClip c, float vol, float pitch, float max = 28f) { if (c != null && AudioManager.I != null && (LC.PPos - transform.position).sqrMagnitude < max * max) AudioManager.I.PlayAt(c, transform.position + transform.forward * 0.6f + Vector3.up * 0.8f, vol, pitch, 1.5f, max); }
        bool Beat(float period, float at) { int n = Mathf.FloorToInt((t - at * period) / period); if (n == hits) return false; hits = n; return true; }

        void Move(float dt)
        {
            var bank = SoundBank.I; float lean = 0f;
            switch (kind)
            {
                case WorkKind.Sweep: { float s = Mathf.Sin(t * 3.6f); Shaft(new Vector3(0.1f - s * 0.06f, 1.18f, 0.3f), new Vector3(-0.1f + s * 0.42f, 0.02f, 0.82f), 0.42f, s * 16f); lean = 9f; if (Beat(1.745f, 0.25f)) Sweep(); break; }
                case WorkKind.Fork: { float p = (t * 0.36f) % 1f, u = p < 0.35f ? S(p / 0.35f) : p < 0.6f ? 1f : 1f - S((p - 0.6f) / 0.4f), side = p > 0.3f && p < 0.62f ? S(Mathf.InverseLerp(0.3f, 0.5f, p)) : 0f; Shaft(Vector3.Lerp(new Vector3(0.16f, 1.12f, 0.2f), new Vector3(0.2f, 1.0f, 0.12f), u), Vector3.Lerp(new Vector3(-0.1f, 0.03f, 1f), new Vector3(-0.45f - side * 0.3f, 1.05f, 0.95f), u), 0.5f); lean = Mathf.Lerp(20f, 4f, u); if (Beat(2.78f, 0.03f)) Sweep(); break; }
                case WorkKind.Chop:
                {
                    float p = (t * 0.42f) % 1f; Vector3 a, b; if (p < 0.45f) { float u = S(p / 0.45f); a = Vector3.Lerp(new Vector3(0.05f, 0.98f, 0.36f), new Vector3(0.06f, 1.78f, 0.12f), u); b = Vector3.Lerp(new Vector3(0f, 0.78f, 1f), new Vector3(0.05f, 2.1f, -0.5f), u); lean = Mathf.Lerp(20f, -5f, u); } else if (p < 0.55f) { float u = Mathf.Pow((p - 0.45f) / 0.1f, 1.7f); a = Vector3.Lerp(new Vector3(0.06f, 1.78f, 0.12f), new Vector3(0.05f, 0.98f, 0.36f), u); b = Vector3.Lerp(Vector3.Lerp(new Vector3(0.05f, 2.1f, -0.5f), new Vector3(0.03f, 2.2f, 0.8f), Mathf.Min(1f, u * 2f)), new Vector3(0f, 0.78f, 1f), Mathf.Max(0f, u * 2f - 1f)); lean = Mathf.Lerp(-5f, 24f, u); } else { a = new Vector3(0.05f, 0.98f, 0.36f); b = new Vector3(0f, 0.78f, 1f); lean = 22f; }
                    Shaft(a, b, 0.22f); if (Beat(1f / 0.42f, 0.55f)) { Hit(AudioManager.Pick(bank?.ImpactWood), 0.85f, 0.78f, 60f); FX.Smoke(transform.position + transform.forward * 0.85f + Vector3.up * 0.75f, Vector3.up * 0.7f, 2, new Color(0.7f, 0.55f, 0.35f, 0.4f), 0.07f); } break;
                }
                case WorkKind.Hammer: { float c = t * 1.7f, p = c % 1f, bout = Mathf.Repeat(t, 7f) < 5f ? 1f : 0f, u = bout * (p < 0.6f ? S(p / 0.6f) : 1f - Mathf.Pow((p - 0.6f) / 0.4f, 2f)); Shaft(new Vector3(0.2f, 1.14f + 0.18f * u, 0.4f - 0.08f * u), new Vector3(0.18f, 1.16f + 0.42f * u, 0.7f - 0.3f * u), 0f, 180f); Hand(gL, new Vector3(-0.08f, 1.12f, 0.5f), -0.21f); h.holdL = gL; lean = 7f; if (Beat(1f / 1.7f, 0.99f) && bout > 0f) Hit(AudioManager.Pick(bank?.ImpactWood), 0.5f, 1.35f, 45f); break; }
                case WorkKind.Wrench: { float s = Mathf.Sin(t * 2.4f), a = s * 34f; Vector3 c = new Vector3(0.05f, 0.98f, 0.66f); Vector3 a0 = c + Quaternion.Euler(0f, a, 0f) * new Vector3(0.16f, 0.06f, -0.12f); Shaft(a0, c, 0f); Hand(gL, new Vector3(-0.24f, 0.98f, 0.56f), -0.21f); h.holdL = gL; lean = 30f; if (Beat(2.62f, 0.2f)) Hit(bank?.SlideClick, 0.3f, 1.3f, 18f); break; }
                case WorkKind.Wash: { float a = t * 3.1f, b = Mathf.Sin(t * 0.37f); Shaft(new Vector3(0.16f + 0.16f * Mathf.Cos(a) + b * 0.1f, 1.08f + 0.13f * Mathf.Sin(a) + 0.08f * Mathf.Sin(t * 0.23f), 0.52f), new Vector3(0.16f + b * 0.1f, 0.6f, 0.62f), 0f); lean = 12f; break; }
                case WorkKind.Wipe: { float a = t * 2.6f, b = Mathf.Sin(t * 0.31f); Shaft(new Vector3(0.12f + 0.15f * Mathf.Cos(a) + b * 0.12f, 1.06f, 0.42f + 0.07f * Mathf.Sin(a)), new Vector3(0.12f + b * 0.12f, 0.5f, 0.44f), 0f); lean = 11f; break; }
                case WorkKind.Paint: { float s = Mathf.Sin(t * 2.2f), x = 0.18f + 0.14f * Mathf.Sin(t * 0.3f); Vector3 a = new Vector3(x, 1.22f + 0.24f * s, 0.46f); Shaft(a, a + new Vector3(0f, 0.05f - 0.1f * s, 0.2f), 0f); lean = 3f - 4f * s; break; }
                case WorkKind.Drink: { float p = Mathf.Repeat(t, 11f), u = p < 1.1f ? S(p / 1.1f) : p < 2.6f ? 1f : p < 3.6f ? 1f - S(p - 2.6f) : 0f; Vector3 a = Vector3.Lerp(new Vector3(0.2f, 1.08f, 0.3f), new Vector3(0.05f, 1.5f, 0.15f), u); tool.localPosition = a; tool.localRotation = Quaternion.Euler(-34f * Mathf.Clamp01(u * 2f - 1f), 0f, 0f); Hand(gR, a, 0.21f); h.holdL = null; break; }
                case WorkKind.Read: { tool.localPosition = new Vector3(0f, 1.2f + 0.006f * Mathf.Sin(t * 1.2f), 0.4f); tool.localRotation = Quaternion.Euler(24f, Mathf.Sin(t * 0.4f) * 3f, 0f); Hand(gR, new Vector3(0.27f, 1.17f, 0.36f), 0.21f); Hand(gL, new Vector3(-0.27f, 1.17f, 0.36f), -0.21f); h.holdL = gL; lean = 5f; if (Beat(19f, 0.5f)) Hit(bank?.Paper, 0.25f, 1f, 9f); break; }
                case WorkKind.Feed: { float p = Mathf.Repeat(t, 3.4f), u = p < 0.5f ? S(p * 2f) : p < 0.85f ? 1f - 1.0f * S((p - 0.5f) / 0.35f) : 0f; tool.localPosition = new Vector3(-0.24f, 0.98f, 0.24f); tool.localRotation = Quaternion.identity; Hand(gL, new Vector3(-0.24f, 0.98f, 0.24f), -0.21f); h.holdL = gL; Hand(gR, Vector3.Lerp(new Vector3(-0.06f, 0.92f, 0.3f), new Vector3(0.42f, 1.15f, 0.46f), p < 0.5f ? 0f : p < 1.1f ? S((p - 0.5f) / 0.35f) : 1f - S((p - 1.1f) / 1.2f)), 0.21f); lean = 7f; if (Beat(3.4f, 0.24f)) { var fd = FarmDirector.I; if (fd != null) { fd.feed = transform.position + transform.forward * 1.9f + transform.right * 0.6f; fd.feedUntil = Time.time + 5f; } FX.Smoke(transform.position + transform.forward * 0.9f + transform.right * 0.4f + Vector3.up, transform.forward + Vector3.down, 2, new Color(0.9f, 0.75f, 0.3f, 0.35f), 0.06f); } break; }
                case WorkKind.Water: { float s = Mathf.Sin(t * 0.8f); tool.localPosition = new Vector3(0.16f + s * 0.08f, 1.02f, 0.38f); tool.localRotation = Quaternion.Euler(22f + 6f * s, s * 18f, 0f); Hand(gR, tool.localPosition, 0.21f); h.holdL = null; lean = 9f; if (Beat(0.35f, 0f)) FX.Smoke(tool.TransformPoint(new Vector3(0f, -0.06f, 0.36f)), (transform.forward * 0.5f + Vector3.down) * 1.2f, 1, new Color(0.7f, 0.8f, 0.9f, 0.3f), 0.05f); break; }
                case WorkKind.Carry: { tool.localPosition = new Vector3(0f, 1.02f, 0.4f); tool.localRotation = Quaternion.identity; Hand(gR, new Vector3(0.22f, 0.96f, 0.38f), 0.21f); Hand(gL, new Vector3(-0.22f, 0.96f, 0.38f), -0.21f); h.holdL = gL; lean = -4f; break; }
                case WorkKind.Shelf: { float p = Mathf.Repeat(t, 9f), u = p < 1.2f ? S(p / 1.2f) : p < 2.8f ? 1f : p < 4f ? 1f - S((p - 2.8f) / 1.2f) : 0f; Hand(gR, Vector3.Lerp(new Vector3(0.26f, 0.82f, 0.1f), new Vector3(0.12f, 1.3f + 0.1f * Mathf.Sin(seed), 0.5f), u), 0.21f); h.holdL = null; break; }
                case WorkKind.Wave: { float u = Mathf.Clamp01(waveT * 3f) * Mathf.Clamp01((1.8f - waveT) * 3.5f); Hand(gR, Vector3.Lerp(new Vector3(0.26f, 0.82f, 0.1f), new Vector3(0.36f + 0.09f * Mathf.Sin(t * 11f), 1.68f, 0.2f), u), 0.21f); h.holdL = null; break; }
                case WorkKind.Fish: { tool.localPosition = new Vector3(0.14f, 1.02f, 0.3f); tool.localRotation = Quaternion.Euler(-32f + 1.5f * Mathf.Sin(t * 0.9f), -3f, 0f); bool reel = Mathf.Repeat(t, 14f) < 3f; rod.Pose(0.05f, Vector3.down, reel ? 1.6f : 0f, dt); Hand(gR, new Vector3(0.14f, 1f, 0.28f), 0.21f); gL.position = rod.CrankKnob.position; gL.rotation = transform.rotation * Quaternion.LookRotation(new Vector3(0.3f, -0.4f, 0.8f)); h.holdL = gL; Line(); break; }
            }
            h.leanForward = lean * w;
            // easing in and out: the hands leave from where the arms hang
            if (w < 1f) { gR.position = Vector3.Lerp(transform.TransformPoint(0.26f, 0.82f, 0.08f), gR.position, S(w)); if (h.holdL != null) gL.position = Vector3.Lerp(transform.TransformPoint(-0.26f, 0.82f, 0.08f), gL.position, S(w)); }
        }

        static AudioClip sweep; void Sweep()
        {
            if (sweep == null) { var d = Synth.Buf(0.5f, 22050); var r = new System.Random(9); var bp = Biquad.BP(3100f, 0.8f, 22050); for (int i = 0; i < d.Length; i++) { float u = i / (float)d.Length; d[i] = bp.Process(Synth.Noise(r)) * Mathf.Pow(Mathf.Sin(u * Mathf.PI), 2f); } sweep = Synth.Clip("vassoura", d, 22050, 0.45f); }
            Hit(sweep, 0.35f, Random.Range(0.9f, 1.1f), 18f);
        }

        LineRenderer ln; Transform bob; public Vector3 lineTo; void Line()
        {
            if (lineTo == Vector3.zero) return; if (ln == null) { var g = new GameObject("Linha"); g.transform.SetParent(tool, false); ln = g.AddComponent<LineRenderer>(); ln.positionCount = 12; ln.widthMultiplier = 0.006f; ln.sharedMaterial = Mats.Lit(new Color(0.8f, 0.84f, 0.8f), null, 1f, 0.3f); ln.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; var m = new MeshBuilder(); m.Sphere(WM.CarRed, Vector3.zero, Vector3.one * 0.07f, 12, 8); bob = m.BuildObject("Boia", tool).transform; }
            Vector3 a = rod.Tip.position, b = lineTo + Vector3.up * (0.02f + 0.012f * Mathf.Sin(t * 1.8f)); for (int i = 0; i < 12; i++) { float u = i / 11f; Vector3 v = Vector3.Lerp(a, b, u); v.y = Mathf.Max(lineTo.y + 0.01f, v.y - Mathf.Sin(u * Mathf.PI) * 0.35f); ln.SetPosition(i, v); } bob.position = b; if (Beat(6.5f, 0.1f)) WaterFx.Ring(lineTo, 0.4f, 1.4f, 0.3f);
        }
    }
}
