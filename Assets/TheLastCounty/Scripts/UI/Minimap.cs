using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace TheLastCounty
{
    /// <summary>
    /// Round map in the bottom-left corner of the HUD (it turns with the investigator, heading up) and a large map of
    /// the whole county on M. The picture is painted once from the world's own data (roads, river, creeks, lake, pond,
    /// woods, relief, the towns' open ground), a few rows per frame after the world is built, so it costs nothing to
    /// load and nothing to draw (one image moved and turned). Shows the places, the objective and the discoveries found.
    /// </summary>
    public class Minimap : MonoBehaviour
    {
        public static Minimap I;
        public const float MinX = -400f, MinZ = -1200f, Span = 1600f;   // the play area (-395..1195, -1195..395) with a margin
        const int TexSize = 1024;
        const float Radius = 112f;

        public Texture2D Tex { get; private set; }
        public bool Ready { get; private set; }
        public bool BigOpen { get; private set; }

        RectTransform hud, root, mini, rot, mapRt, arrow, north, objective;
        RawImage mapImg;
        RectTransform big, bigMap, bigArrow, bigObjective, bigMark, miniMark, docked; float zoom = 1.7f; int bigIndex;
        readonly List<(RectTransform rt, string site)> siteDots = new List<(RectTransform, string)>();
        readonly List<(RectTransform rt, string site)> bigSiteDots = new List<(RectTransform, string)>();
        float metersShown = 170f, siteT;
        static Sprite circle, ring, tri;

        public static Minimap Create(UIManager ui, RectTransform hudRt, RectTransform rootRt)
        {
            var m = ui.gameObject.AddComponent<Minimap>();
            m.hud = hudRt; m.root = rootRt;
            m.Build();
            return m;
        }

        void Awake() { I = this; }
        void OnDestroy() { if (I == this) I = null; }

        public static Vector2 UV(Vector3 w) => new Vector2((w.x - MinX) / Span, (w.z - MinZ) / Span);
        static Vector2 UV(Vector2 w) => new Vector2((w.x - MinX) / Span, (w.y - MinZ) / Span);

        // ------------------------------------------------------------------ sprites

        static Sprite MakeDisc(bool hollow)
        {
            const int n = 128; var t = new Texture2D(n, n, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
            var px = new Color32[n * n];
            for (int y = 0; y < n; y++)
                for (int x = 0; x < n; x++)
                {
                    float d = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), new Vector2(n * 0.5f, n * 0.5f));
                    float a = Mathf.Clamp01(n * 0.5f - d);
                    if (hollow) a *= Mathf.Clamp01(d - (n * 0.5f - 5f));
                    px[y * n + x] = new Color32(255, 255, 255, (byte)(a * 255));
                }
            t.SetPixels32(px); t.Apply(false, true);
            return Sprite.Create(t, new Rect(0, 0, n, n), new Vector2(0.5f, 0.5f), 100f);
        }

        static Sprite MakeTri()
        {
            const int n = 64; var t = new Texture2D(n, n, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
            var px = new Color32[n * n];
            for (int y = 0; y < n; y++)
                for (int x = 0; x < n; x++)
                {
                    // an arrow head pointing up, with a notch at the back
                    float u = Mathf.Abs((x + 0.5f) / n - 0.5f), v = (y + 0.5f) / n;
                    float e = Mathf.Min((0.95f - v) * 0.5f - u, Mathf.Min(v - 0.08f, v - (0.38f - u * 0.75f)));
                    px[y * n + x] = new Color32(255, 255, 255, (byte)(Mathf.Clamp01(e * n) * 255));
                }
            t.SetPixels32(px); t.Apply(false, true);
            return Sprite.Create(t, new Rect(0, 0, n, n), new Vector2(0.5f, 0.5f), 100f);
        }

        // ------------------------------------------------------------------ build

        void Build()
        {
            if (circle == null) circle = MakeDisc(false);
            if (ring == null) ring = MakeDisc(true);
            if (tri == null) tri = MakeTri();

            // ---- corner map
            mini = UIB.Place(UIB.Rect(hud, "Minimapa"), Vector2.zero, Vector2.zero, new Vector2(52, 128), new Vector2(Radius * 2f, Radius * 2f));
            var bg = mini.gameObject.AddComponent<Image>(); bg.sprite = circle; bg.color = new Color(0.08f, 0.09f, 0.07f, 0.85f);
            var mask = mini.gameObject.AddComponent<Mask>(); mask.showMaskGraphic = true;
            rot = UIB.Place(UIB.Rect(mini, "Giro"), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
            mapImg = new GameObject("Mapa", typeof(RectTransform)).AddComponent<RawImage>();
            mapRt = mapImg.rectTransform; mapRt.SetParent(rot, false);
            mapRt.anchorMin = mapRt.anchorMax = new Vector2(0.5f, 0.5f); mapRt.anchoredPosition = Vector2.zero;
            mapImg.color = new Color(1f, 1f, 1f, 0.92f); mapImg.raycastTarget = false; mapImg.enabled = false;
            var rim = UIB.Img(mini, "Aro", new Color(0.86f, 0.72f, 0.45f, 0.55f), ring); UIB.Stretch(rim.rectTransform);
            rim.transform.SetParent(hud, false);   // outside the mask, drawn on top
            UIB.Place(rim.rectTransform, Vector2.zero, Vector2.zero, mini.anchoredPosition, mini.sizeDelta);
            arrow = UIB.Img(mini, "Voce", new Color(1f, 0.95f, 0.85f), tri).rectTransform;
            UIB.Place(arrow, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(20, 20));
            var nt = UIB.Txt(hud, "Norte", "N", 17, UIB.Gold, TextAnchor.MiddleCenter, FontStyle.Bold);
            north = UIB.Place(nt.rectTransform, Vector2.zero, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(24, 24));
            objective = UIB.Img(mini, "Objetivo", UIB.Gold, circle).rectTransform;
            UIB.Place(objective, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(13, 13));

            miniMark = UIB.Img(mini, "Marca", new Color(0.52f, 0.74f, 0.9f), circle).rectTransform;
            UIB.Place(miniMark, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(11, 11));

            // ---- large map (M)
            big = UIB.Stretch(UIB.Rect(root, "MapaGrande"));
            var shade = UIB.Img(big, "Fundo", new Color(0, 0, 0, 0.78f)); UIB.Stretch(shade.rectTransform);
            var frame = UIB.Img(big, "Moldura", new Color(0.86f, 0.82f, 0.7f, 0.95f), UIB.Round);
            UIB.Place(frame.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0, -12), new Vector2(930, 930));
            var bm = new GameObject("Mapa", typeof(RectTransform)).AddComponent<RawImage>();
            bigMap = bm.rectTransform; bigMap.SetParent(big, false); bm.raycastTarget = false;
            UIB.Place(bigMap, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0, -12), new Vector2(900, 900));
            var title = UIB.Txt(big, "Titulo", "CONDADO DE BLACKWOOD", 30, UIB.Gold, TextAnchor.MiddleCenter, FontStyle.Bold);
            UIB.Place(title.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0, -6), new Vector2(900, 40));
            var help = UIB.Txt(big, "Ajuda", "[M] fechar   ·   seta: você   ·   dourado: objetivo   ·   verde: descoberta encontrada", 18, new Color(0.9f, 0.87f, 0.8f), TextAnchor.MiddleCenter);
            UIB.Place(help.rectTransform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0, 4), new Vector2(900, 30));
            bigObjective = UIB.Img(bigMap, "Objetivo", UIB.Gold, circle).rectTransform;
            bigObjective.sizeDelta = new Vector2(16, 16);
            bigMark = UIB.Img(bigMap, "Marca", new Color(0.52f, 0.74f, 0.9f), circle).rectTransform; bigMark.sizeDelta = new Vector2(15, 15); bigMark.gameObject.AddComponent<Outline>().effectColor = new Color(0, 0, 0, 0.9f);
            bigArrow = UIB.Img(bigMap, "Voce", new Color(1f, 0.95f, 0.85f), tri).rectTransform;
            bigArrow.sizeDelta = new Vector2(24, 24);
            var ol = bigArrow.gameObject.AddComponent<Outline>(); ol.effectColor = new Color(0, 0, 0, 0.9f); ol.effectDistance = new Vector2(1.5f, -1.5f);
            big.gameObject.SetActive(false);

            StartCoroutine(Paint());
        }

        static readonly HashSet<string> Commerce = new HashSet<string> { "bar", "motel", "ashdiner", "ashgas", "ashgarage", "posto", "loja", "diner", "oficina", "caminhoes" };
        static readonly HashSet<string> BigLabels = new HashSet<string>
        {
            "town", "church", "gas", "farm", "forest", "lake", "motel", "huntercabin", "whitaker", "pass", "bridge", "ashford", "vossestate",
            "hollowcreek", "ashfarms", "sawmill", "ashwoods", "mirante", "miller", "casa_oeste", "posto", "diner", "oficina", "dawson", "cabana", "caminhoes", "lagoa", "casa_sul",
        };

        void AddPlaces(RectTransform parent, bool labels)
        {
            var seen = new HashSet<string>(); var taken = new List<Rect>();
            // a name goes to the first free side of its place: right, left, under, over, then a little further
            Vector2 Free(Vector2 uv, float w)
            {
                Vector2 c = uv * 900f, best = new Vector2(7f, 0f); float least = float.MaxValue;
                foreach (var o in new[] { new Vector2(7f, 0f), new Vector2(-7f - w, 0f), new Vector2(-w * 0.5f, -15f), new Vector2(-w * 0.5f, 15f), new Vector2(7f, 14f), new Vector2(7f, -14f), new Vector2(-7f - w, 14f), new Vector2(-7f - w, -14f), new Vector2(-w * 0.5f, 29f), new Vector2(-w * 0.5f, -29f) })
                {
                    var q = new Rect(c.x + o.x, c.y + o.y - 9f, w, 18f); float bad = Mathf.Max(0f, 4f - q.xMin) + Mathf.Max(0f, q.xMax - 896f); bad *= 40f;
                    foreach (var t in taken) bad += Mathf.Max(0f, Mathf.Min(q.xMax, t.xMax) - Mathf.Max(q.xMin, t.xMin)) * Mathf.Max(0f, Mathf.Min(q.yMax, t.yMax) - Mathf.Max(q.yMin, t.yMin));
                    if (bad < least) { least = bad; best = o; } if (bad <= 0f) break;
                }
                taken.Add(new Rect(c.x + best.x, c.y + best.y - 9f, w, 18f)); return best;
            }
            void Dot(string id, string name, Vector2 pos, bool area)
            {
                if (!seen.Add(id)) return;
                var uv = UV(pos);
                bool shop = Commerce.Contains(id);
                if (!area || labels)
                {
                    var d = UIB.Img(parent, "P_" + id, shop ? new Color(0.95f, 0.78f, 0.4f, 0.95f) : new Color(0.92f, 0.9f, 0.84f, 0.85f), circle).rectTransform;
                    d.anchorMin = d.anchorMax = uv; d.anchoredPosition = Vector2.zero; d.sizeDelta = labels ? new Vector2(9, 9) : new Vector2(7, 7);
                    if (area) d.gameObject.SetActive(false);
                }
                if (labels && BigLabels.Contains(id))
                {
                    var t = UIB.Txt(parent, "L_" + id, name, 15, new Color(1f, 0.97f, 0.9f), TextAnchor.MiddleLeft);
                    var r = t.rectTransform; r.anchorMin = r.anchorMax = uv; r.pivot = new Vector2(0f, 0.5f);
                    float w = t.preferredWidth + 4f; r.anchoredPosition = Free(uv, w); r.sizeDelta = new Vector2(w, 22);
                    var o = t.gameObject.AddComponent<Outline>(); o.effectColor = new Color(0, 0, 0, 0.85f);
                }
            }
            foreach (var l in WorldMap.Locations)
            {
                bool area = l.radius >= 70f;   // towns and woods: a name on the large map, no dot
                Dot(l.id, l.display, l.pos, area);
            }
            foreach (var p in WorldMap.Pois) Dot(p.id, p.id == "posto" ? "Posto e Mercadinho Cedro" : p.name, p.pos, false);
            Dot("rota9", "Lanchonete Rota 9", new Vector2(1030f, 41f), false);
            // discoveries: shown once found
            foreach (var s in Discoveries.Sites)
            {
                var d = UIB.Img(parent, "D_" + s.id, new Color(0.55f, 0.85f, 0.5f, 0.95f), circle).rectTransform;
                d.anchorMin = d.anchorMax = UV(s.pos); d.anchoredPosition = Vector2.zero; d.sizeDelta = labels ? new Vector2(11, 11) : new Vector2(8, 8);
                if (labels)
                {
                    var t = UIB.Txt(d, "Nome", s.name, 14, new Color(0.75f, 0.95f, 0.7f), TextAnchor.MiddleLeft);
                    var r = t.rectTransform; r.anchorMin = r.anchorMax = new Vector2(0.5f, 0.5f); r.pivot = new Vector2(0f, 0.5f); float w = t.preferredWidth + 4f; r.anchoredPosition = Free(UV(s.pos), w); r.sizeDelta = new Vector2(w, 20f);
                    t.gameObject.AddComponent<Outline>().effectColor = new Color(0, 0, 0, 0.85f);
                }
                d.gameObject.SetActive(false);
                (labels ? bigSiteDots : siteDots).Add((d, s.id));
            }
        }

        // ------------------------------------------------------------------ per frame

        void Update()
        {
            var p = PlayerController.I; var gm = GameManager.I;
            bool playing = p != null && gm != null && gm.State == GameState.Playing && !gm.OverlayOpen;
            if (GameInput.MapPressed && playing && Ready) SetBig(!BigOpen);
            if (BigOpen && !playing) SetBig(false);
            if (p == null || !Ready) return;

            Vector3 pos = p.InVehicle ? p.InVehicleRef.transform.position : p.transform.position;
            float yaw = p.cam != null ? p.cam.transform.eulerAngles.y : p.Yaw;
            Vector3? obj = MissionManager.I != null ? MissionManager.I.MarkerPos : null;

            siteT -= Time.unscaledDeltaTime;
            if (siteT <= 0f)
            {
                siteT = 2f;
                foreach (var (rt, id) in siteDots) rt.gameObject.SetActive(Discoveries.Found(id));
                foreach (var (rt, id) in bigSiteDots) rt.gameObject.SetActive(Discoveries.Found(id));
            }

            // corner map: heading up, a little wider while driving
            float want = p.InVehicle ? 300f : 170f;
            metersShown = Mathf.MoveTowards(metersShown, want, 120f * Time.unscaledDeltaTime);
            float ppm = Radius / metersShown;
            mapRt.sizeDelta = new Vector2(Span * ppm, Span * ppm);
            mapRt.pivot = UV(pos);
            rot.localEulerAngles = new Vector3(0f, 0f, yaw);
            float r = yaw * Mathf.Deg2Rad;
            Vector2 n = new Vector2(-Mathf.Sin(r), Mathf.Cos(r)) * (Radius + 2f);
            north.anchoredPosition = mini.anchoredPosition + new Vector2(Radius, Radius) + n;
            objective.gameObject.SetActive(obj.HasValue);
            Vector2 Spot(Vector3 w)
            {
                Vector2 dlt = new Vector2(w.x - pos.x, w.z - pos.z) * ppm;
                Vector2 v = new Vector2(dlt.x * Mathf.Cos(r) - dlt.y * Mathf.Sin(r), dlt.x * Mathf.Sin(r) + dlt.y * Mathf.Cos(r));
                return v.magnitude > Radius - 9f ? v.normalized * (Radius - 9f) : v;
            }
            if (obj.HasValue) objective.anchoredPosition = Spot(obj.Value);
            Vector3? mark = Waypoint.Shown; miniMark.gameObject.SetActive(mark.HasValue); if (mark.HasValue) miniMark.anchoredPosition = Spot(mark.Value);

            if (BigOpen || docked != null)
            {
                bigMark.gameObject.SetActive(mark.HasValue); if (mark.HasValue) { bigMark.anchorMin = bigMark.anchorMax = UV(mark.Value); bigMark.anchoredPosition = Vector2.zero; }
                bigArrow.anchorMin = bigArrow.anchorMax = UV(pos); bigArrow.anchoredPosition = Vector2.zero;
                bigArrow.localEulerAngles = new Vector3(0f, 0f, -yaw);
                bigObjective.gameObject.SetActive(obj.HasValue);
                if (obj.HasValue) { bigObjective.anchorMin = bigObjective.anchorMax = UV(obj.Value); bigObjective.anchoredPosition = Vector2.zero; }
            }
        }

        // ------------------------------------------------------------------ inside the menu

        /// <summary>The same large map in a window of the menu, centred on the player, with pan and zoom.</summary>
        public void Dock(RectTransform view)
        {
            if (docked == null) bigIndex = bigMap.GetSiblingIndex(); docked = view; bigMap.SetParent(view, false); bigMap.SetAsLastSibling(); siteT = 0f; Fit();
            var p = PlayerController.I; if (p != null) { Vector2 uv = UV(p.InVehicle ? p.InVehicleRef.transform.position : p.transform.position); bigMap.anchoredPosition = -(uv - new Vector2(0.5f, 0.5f)) * bigMap.sizeDelta.x; Keep(); }
        }

        public void Undock()
        {
            if (docked == null) return; docked = null; bigMap.SetParent(big, false); bigMap.SetSiblingIndex(bigIndex); UIB.Place(bigMap, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0, -12), new Vector2(900, 900));
        }

        void Fit() { bigMap.anchorMin = bigMap.anchorMax = bigMap.pivot = new Vector2(0.5f, 0.5f); bigMap.sizeDelta = Vector2.one * docked.rect.width * zoom; }
        /// <summary>The window never shows past the edge of the paper.</summary>
        void Keep() { Vector2 m = (bigMap.sizeDelta - docked.rect.size) * 0.5f, a = bigMap.anchoredPosition; bigMap.anchoredPosition = new Vector2(Mathf.Clamp(a.x, -m.x, m.x), Mathf.Clamp(a.y, -m.y, m.y)); }
        public void Pan(Vector2 d) { if (docked == null) return; bigMap.anchoredPosition += d; Keep(); }
        public void Zoom(float k, Vector2 screen)
        {
            if (docked == null) return; float z = Mathf.Clamp(zoom * k, 1f, 4.5f); k = z / zoom; zoom = z; RectTransformUtility.ScreenPointToLocalPointInRectangle(docked, screen, null, out Vector2 c); c -= docked.rect.center; Vector2 a = bigMap.anchoredPosition; Fit(); bigMap.anchoredPosition = c + (a - c) * k; Keep();
        }
        /// <summary>The place of the county under the pointer, and its name.</summary>
        public bool Pick(Vector2 screen, out Vector3 at, out string name)
        {
            at = Vector3.zero; name = ""; if (docked == null || !RectTransformUtility.ScreenPointToLocalPointInRectangle(bigMap, screen, null, out Vector2 l)) return false; var rc = bigMap.rect; float x = MinX + (l.x - rc.xMin) / rc.width * Span, z = MinZ + (l.y - rc.yMin) / rc.height * Span;
            if (x < WorldMap.PlayMinX || x > WorldMap.PlayMaxX || z < WorldMap.PlayMinZ || z > WorldMap.PlayMaxZ) return false; at = WorldMap.Ground(new Vector2(x, z), 1f); var loc = WorldMap.LocationAt(at); WorldMap.NearestRoad(new Vector2(x, z), out var rd); name = loc != null ? loc.display : rd != null ? "perto de " + rd.name : "ponto no mapa"; return true;
        }

        public void SetBig(bool open)
        {
            if (open) Undock();
            if (open == BigOpen) return;
            BigOpen = open;
            big.gameObject.SetActive(open);
            if (open) { big.SetAsLastSibling(); AudioManager.UI(SoundBank.I?.Paper, 0.5f); }
            siteT = 0f;
        }

        // ------------------------------------------------------------------ painting

        static readonly Color Open = new Color(0.46f, 0.47f, 0.33f), Woods = new Color(0.17f, 0.25f, 0.15f), Rock = new Color(0.5f, 0.47f, 0.42f);
        static readonly Color Water = new Color(0.24f, 0.39f, 0.5f), Asphalt = new Color(0.86f, 0.83f, 0.75f), Dirt = new Color(0.7f, 0.58f, 0.42f);
        static readonly Color Outside = new Color(0.12f, 0.12f, 0.1f);

        IEnumerator Paint()
        {
            // wait for the built world (terrain, roads and the places)
            while (Terrain.activeTerrain == null || PlayerController.I == null) yield return null;
            yield return null;
            try
            {
                AddPlaces(mapRt, false); AddPlaces(bigMap, true);
                bigMark.SetAsLastSibling(); bigObjective.SetAsLastSibling(); bigArrow.SetAsLastSibling();
            }
            catch (System.Exception e) { Debug.LogWarning("[Mapa] lugares: " + e.Message); }
            var sw = System.Diagnostics.Stopwatch.StartNew();
            const long Budget = 4;   // ms per frame

            // 1. woods and height on a coarse grid (8 m)
            const int G = 201; float cell = Span / (G - 1);
            var forest = new float[G * G]; var height = new float[G * G];
            for (int j = 0; j < G; j++)
            {
                for (int i = 0; i < G; i++)
                {
                    float x = MinX + i * cell, z = MinZ + j * cell;
                    bool inside = x > WorldMap.PlayMinX - 4f && x < WorldMap.PlayMaxX + 4f && z > WorldMap.PlayMinZ - 4f && z < WorldMap.PlayMaxZ + 4f;
                    forest[j * G + i] = inside ? WorldMap.ForestDensity(x, z) : 0.6f;
                    height[j * G + i] = WorldMap.GroundHeight(x, z);
                }
                if (sw.ElapsedMilliseconds > Budget) { yield return null; sw.Restart(); }
            }
            float hMin = float.MaxValue, hMax = float.MinValue;
            foreach (var h in height) { hMin = Mathf.Min(hMin, h); hMax = Mathf.Max(hMax, h); }

            // 2. colour every pixel from the grid (relief shading from the slope, lit from the north-west)
            var px = new Color32[TexSize * TexSize];
            float mpp = Span / TexSize;
            for (int y = 0; y < TexSize; y++)
            {
                for (int x = 0; x < TexSize; x++)
                {
                    float gx = (x + 0.5f) * mpp / cell, gz = (y + 0.5f) * mpp / cell;
                    int i0 = Mathf.Clamp((int)gx, 0, G - 2), j0 = Mathf.Clamp((int)gz, 0, G - 2);
                    float fx = Mathf.Clamp01(gx - i0), fz = Mathf.Clamp01(gz - j0);
                    float f = Bil(forest, G, i0, j0, fx, fz), h = Bil(height, G, i0, j0, fx, fz);
                    float dhx = Mathf.Lerp(height[j0 * G + i0 + 1] - height[j0 * G + i0], height[(j0 + 1) * G + i0 + 1] - height[(j0 + 1) * G + i0], fz) / cell;
                    float dhz = Mathf.Lerp(height[(j0 + 1) * G + i0] - height[j0 * G + i0], height[(j0 + 1) * G + i0 + 1] - height[j0 * G + i0 + 1], fx) / cell;
                    float shade = Mathf.Clamp(1f + (dhx - dhz) * -0.9f, 0.7f, 1.25f);
                    float steep = Mathf.Clamp01((Mathf.Sqrt(dhx * dhx + dhz * dhz) - 0.35f) * 1.6f);
                    float hi = Mathf.Clamp01((h - hMin) / Mathf.Max(1f, hMax - hMin));
                    Color c = Color.Lerp(Open, Woods, Mathf.SmoothStep(0f, 1f, f));
                    c = Color.Lerp(c, Rock, steep * 0.7f + hi * hi * 0.25f);
                    c *= shade;
                    float wx = MinX + (x + 0.5f) * mpp, wz = MinZ + (y + 0.5f) * mpp;
                    if (wx < WorldMap.PlayMinX || wx > WorldMap.PlayMaxX || wz < WorldMap.PlayMinZ || wz > WorldMap.PlayMaxZ) c = Color.Lerp(c, Outside, 0.65f);
                    c.a = 1f;
                    px[y * TexSize + x] = c;
                }
                if (sw.ElapsedMilliseconds > Budget) { yield return null; sw.Restart(); }
            }

            // 3. the towns' open ground, a little lighter
            foreach (var zn in WorldMap.Zones) Disc(px, zn.center, zn.radius + 4f, new Color(0.62f, 0.6f, 0.5f), 0.35f);
            yield return null;

            // 4. water: lake and pond by the terrain itself, river and creeks as ribbons
            WaterBody(px, WorldMap.Lake, 95f, WorldMap.LakeWaterLevel);
            foreach (var pd in WorldMap.Ponds) WaterBody(px, pd.c, pd.r + 18f, WorldMap.PondLevel(pd));
            if (sw.ElapsedMilliseconds > Budget) { yield return null; sw.Restart(); }
            Stroke(WorldMap.River, 13f);
            foreach (var ck in WorldMap.Creeks) Stroke(ck.pts, 4.5f);
            Composite(px, Water, 1f);
            yield return null; sw.Restart();

            // 5. roads: a dark edge, then the surface (asphalt light, dirt brown)
            foreach (var rd in WorldMap.Roads) Stroke(rd.pts, Mathf.Max(rd.width, 3.6f) + 3.2f);
            Composite(px, new Color(0.1f, 0.1f, 0.08f), 0.55f);
            if (sw.ElapsedMilliseconds > Budget) { yield return null; sw.Restart(); }
            foreach (var rd in WorldMap.Roads) if (!rd.asphalt) Stroke(rd.pts, Mathf.Max(rd.width, 3.6f));
            Composite(px, Dirt, 1f);
            foreach (var rd in WorldMap.Roads) if (rd.asphalt) Stroke(rd.pts, Mathf.Max(rd.width, 3.6f));
            Composite(px, Asphalt, 1f);
            cov = null;

            Tex = new Texture2D(TexSize, TexSize, TextureFormat.RGBA32, true) { name = "MapaCondado", wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Trilinear, anisoLevel = 2 };
            Tex.SetPixels32(px);
            Tex.Apply(true, !SmokeTest.Requested);   // the smoke test reads a few pixels back
            mapImg.texture = Tex; mapImg.enabled = true;
            bigMap.GetComponent<RawImage>().texture = Tex;
            Ready = true;
            Debug.Log("[Mapa] minimapa pronto (" + TexSize + "px, " + (Span / TexSize).ToString("0.00") + " m/px)");
        }

        static float Bil(float[] a, int g, int i, int j, float fx, float fz)
            => Mathf.Lerp(Mathf.Lerp(a[j * g + i], a[j * g + i + 1], fx), Mathf.Lerp(a[(j + 1) * g + i], a[(j + 1) * g + i + 1], fx), fz);

        static bool ToPx(Vector2 w, out int x, out int y)
        {
            x = Mathf.FloorToInt((w.x - MinX) / Span * TexSize); y = Mathf.FloorToInt((w.y - MinZ) / Span * TexSize);
            return x >= 0 && y >= 0 && x < TexSize && y < TexSize;
        }

        static void Blend(Color32[] px, int x, int y, Color c, float a)
        {
            if (x < 0 || y < 0 || x >= TexSize || y >= TexSize || a <= 0f) return;
            int k = y * TexSize + x;
            Color o = px[k];
            Color n = Color.Lerp(o, c, Mathf.Clamp01(a)); n.a = 1f;
            px[k] = n;
        }

        /// <summary>A soft-edged disc of colour (alpha = strength).</summary>
        static void Disc(Color32[] px, Vector2 c, float r, Color col, float strength)
        {
            float mpp = Span / TexSize; int rp = Mathf.CeilToInt(r / mpp) + 1;
            ToPx(c, out int cx, out int cy);
            for (int y = cy - rp; y <= cy + rp; y++)
                for (int x = cx - rp; x <= cx + rp; x++)
                {
                    float d = Mathf.Sqrt((x - cx) * (x - cx) + (y - cy) * (y - cy)) * mpp;
                    if (d > r) continue;
                    Blend(px, x, y, col, strength * Mathf.Clamp01((r - d) / 6f));
                }
        }

        /// <summary>Every pixel near a centre whose ground lies under the water level.</summary>
        static void WaterBody(Color32[] px, Vector2 c, float r, float level)
        {
            float mpp = Span / TexSize; int rp = Mathf.CeilToInt(r / mpp);
            ToPx(c, out int cx, out int cy);
            for (int y = cy - rp; y <= cy + rp; y++)
                for (int x = cx - rp; x <= cx + rp; x++)
                {
                    float wx = MinX + (x + 0.5f) * mpp, wz = MinZ + (y + 0.5f) * mpp;
                    if ((new Vector2(wx, wz) - c).sqrMagnitude > r * r) continue;
                    float depth = level - WorldMap.GroundHeight(wx, wz);
                    if (depth > 0f) Blend(px, x, y, Water, Mathf.Clamp01(0.55f + depth * 0.6f));
                }
        }

        // strokes are first gathered as coverage (the max of every stamp), then laid down once: overlapping stamps
        // and crossing roads do not build up darker edges
        static float[] cov;
        static int bx0, by0, bx1, by1;

        /// <summary>Adds a ribbon of the given width (metres, at least 1.6 px) along a polyline to the coverage.</summary>
        static void Stroke(Vector2[] pts, float width)
        {
            if (pts == null || pts.Length < 2) return;
            if (cov == null) { cov = new float[TexSize * TexSize]; bx0 = by0 = TexSize; bx1 = by1 = -1; }
            float mpp = Span / TexSize;
            float rad = Mathf.Max(0.8f, width * 0.5f / mpp);
            int ri = Mathf.CeilToInt(rad);
            for (int s = 0; s < pts.Length - 1; s++)
            {
                Vector2 a = pts[s], b = pts[s + 1];
                int steps = Mathf.Max(1, Mathf.CeilToInt(Vector2.Distance(a, b) / mpp / 0.6f));
                for (int k = 0; k <= steps; k++)
                {
                    Vector2 w = Vector2.Lerp(a, b, k / (float)steps);
                    float fx = (w.x - MinX) / mpp, fy = (w.y - MinZ) / mpp;
                    int cx = Mathf.FloorToInt(fx), cy = Mathf.FloorToInt(fy);
                    for (int y = cy - ri; y <= cy + ri; y++)
                    {
                        if (y < 0 || y >= TexSize) continue;
                        for (int x = cx - ri; x <= cx + ri; x++)
                        {
                            if (x < 0 || x >= TexSize) continue;
                            float d = Mathf.Sqrt((x + 0.5f - fx) * (x + 0.5f - fx) + (y + 0.5f - fy) * (y + 0.5f - fy));
                            float c = Mathf.Clamp01(rad + 0.5f - d);
                            int i = y * TexSize + x;
                            if (c > cov[i]) cov[i] = c;
                            if (x < bx0) bx0 = x; if (x > bx1) bx1 = x; if (y < by0) by0 = y; if (y > by1) by1 = y;
                        }
                    }
                }
            }
        }

        /// <summary>Lays the gathered coverage down in one colour and clears it.</summary>
        static void Composite(Color32[] px, Color col, float alpha)
        {
            if (cov == null) return;
            for (int y = by0; y <= by1; y++)
                for (int x = bx0; x <= bx1; x++)
                {
                    int i = y * TexSize + x;
                    if (cov[i] <= 0f) continue;
                    Blend(px, x, y, col, alpha * cov[i]);
                    cov[i] = 0f;
                }
            bx0 = by0 = TexSize; bx1 = by1 = -1;
        }
    }
}
