using System.Collections.Generic;
using UnityEngine;

namespace TheLastCounty
{
    /// <summary>
    /// Builds a complete enterable building from a BuildingSpec (Etapa 2): walls with metre-aligned siding or brick, framed
    /// and glazed openings, corner boards, cornices, real eaves with fascia, soffit and gutters, porches with turned
    /// rails, dormers, chimneys, awnings, and the matching interior joinery (skirting, casings, curtains, blinds).
    /// Footprint, openings, doors and colliders are exactly those of the spec: missions and saves depend on them.
    /// </summary>
    public static class BuildingBuilder
    {
        public const float T = 0.22f;
        public static Material Glass;
        /// <summary>Every building raised in this world, with its kit (the interior dresser and the culler work from it).</summary>
        public static readonly List<KeyValuePair<BuildingSpec, Kit>> Built = new List<KeyValuePair<BuildingSpec, Kit>>();
        static readonly Vector3 Up = Vector3.up;

        // ------------------------------------------------------------------ style

        public static BuildingStyle StyleOf(BuildingSpec s)
        {
            if (s.style != BuildingStyle.Auto) return s.style;
            if (s.roofType == RoofType.Gambrel || s.outer == WM.BarnRed) return BuildingStyle.Barn;
            if (s.outer == WM.Log || s.outer == WM.Plank) return BuildingStyle.Rustic;
            if (s.outer == WM.RustMetal || s.outer == WM.MetalRoof || s.outer == WM.ConcreteDark) return BuildingStyle.Industrial;
            if (s.roofType == RoofType.Shed) return BuildingStyle.Industrial;
            if (s.roofType == RoofType.Flat) return s.porch && s.w >= 15f ? BuildingStyle.Motel : s.fluorescent && s.outer == WM.Brick ? BuildingStyle.Office : BuildingStyle.Shop;
            if (s.h >= 4.8f) return BuildingStyle.Church;
            if (!s.porch) foreach (var o in s.front) if (!o.door && o.width >= 1.5f) return BuildingStyle.Shop;
            return BuildingStyle.House;
        }

        static bool Masonry(Material m) => m == WM.Brick || m == WM.BrickRed || m == WM.BrickPainted || m == WM.Stone || m == WM.Concrete || m == WM.ConcreteDark;
        static bool Rough(BuildingStyle st) => st == BuildingStyle.Barn || st == BuildingStyle.Rustic || st == BuildingStyle.Industrial;
        static bool Cozy(BuildingStyle st) => st == BuildingStyle.House || st == BuildingStyle.Motel;

        // ------------------------------------------------------------------ geometry helpers

        /// <summary>Rectangle in the plane (r right, u up, seen from outside); UVs in metres from the origin, so courses line up across pieces.</summary>
        static void Face(MeshBuilder mb, Material m, Vector3 o, Vector3 r, Vector3 u, float s0, float s1, float y0, float y1, float uo = 0f)
        {
            if (s1 - s0 < 0.004f || y1 - y0 < 0.004f) return;
            mb.Quad(m, o + r * s0 + u * y0, o + r * s1 + u * y0, o + r * s1 + u * y1, o + r * s0 + u * y1,
                new Vector2(s0 + uo, y0), new Vector2(s1 + uo, y0), new Vector2(s1 + uo, y1), new Vector2(s0 + uo, y1));
        }

        /// <summary>Triangle facing n, UV = metres in the plane (r, up).</summary>
        static void Gable(MeshBuilder mb, Material m, Vector3 a, Vector3 b, Vector3 c, Vector3 n)
        {
            Vector3 r = Vector3.Cross(n, Up).normalized;
            Vector2 U(Vector3 p) => new Vector2(Vector3.Dot(p, r), p.y);
            if (Vector3.Dot(Vector3.Cross(b - a, c - a), n) < 0f) { var t = b; b = c; c = t; }
            mb.TriangleUV(m, a, b, c, n, U(a), U(b), U(c));
        }

        /// <summary>Roof slab. a,b = eave left/right, c,d = ridge right/left, seen from outside; the points are on the top surface.</summary>
        static void Slab(MeshBuilder mb, Material top, Material under, Material edge, Vector3 a, Vector3 b, Vector3 c, Vector3 d, float th = 0.09f)
        {
            float w = Vector3.Distance(a, b), h = Vector3.Distance(a, d);
            Vector3 n = Vector3.Cross(d - a, b - a).normalized, k = -n * th;
            mb.Quad(top, a, b, c, d, Vector2.zero, new Vector2(w, 0), new Vector2(w, h), new Vector2(0, h));
            mb.QuadM(under, b + k, a + k, d + k, c + k);
            mb.QuadM(edge, a + k, b + k, b, a);
            mb.QuadM(edge, b + k, c + k, c, b);
            mb.QuadM(edge, c + k, d + k, d, c);
            mb.QuadM(edge, d + k, a + k, a, d);
        }

        /// <summary>Board between two points (rakes, braces, rails); size = thickness across x (horizontal) and y (vertical).</summary>
        static void Beam(MeshBuilder mb, Material m, Vector3 a, Vector3 b, float tx, float ty)
        {
            Vector3 d = b - a; if (d.sqrMagnitude < 1e-6f) return;
            var up = Mathf.Abs(d.normalized.y) > 0.98f ? Vector3.forward : Up;
            mb.Box(m, (a + b) * 0.5f, new Vector3(tx, ty, d.magnitude), Quaternion.LookRotation(d.normalized, up));
        }

        static Quaternion Q(Vector3 outward) => Quaternion.LookRotation(outward, Up);

        // ------------------------------------------------------------------ building

        public static Kit Build(BuildingSpec s, Transform parent, List<DoorInteractable> doorsOut = null)
        {
            if (Glass == null) Glass = Mats.Transparent(new Color(0.55f, 0.62f, 0.62f, 0.22f), 0.95f);
            float ground = WorldMap.GroundHeight(s.pos.x, s.pos.y);
            var k = new Kit(s.name, parent, new Vector3(s.pos.x, ground + s.floorOffset, s.pos.y), s.yRot);
            if (Vegetation.I != null)
            {
                float r = Mathf.Max(s.w, s.d) * 0.5f + (s.porch ? s.porchDepth + 1f : 1f);
                Vegetation.I.NoVegetation.Add(new Rect(s.pos.x - r, s.pos.y - r, r * 2f, r * 2f));
            }
            float w = s.w, d = s.d, h = s.h;
            var st = StyleOf(s);
            s.style = st;
            if (s.trim == WM.Trim) s.trim = st == BuildingStyle.Industrial ? WM.TrimDark : st == BuildingStyle.Rustic ? WM.Wood : WM.Trim;
            Vegetation.I?.RegisterBuilding(s);
            Built.Add(new KeyValuePair<BuildingSpec, Kit>(s, k));

            // foundation & floor
            k.surface = Surface.Concrete;
            k.Box(s.foundation ?? s.outer, new Vector3(0, -1.25f, 0), new Vector3(w + 0.3f, 2.4f, d + 0.3f), false);   // top 5 cm below the floor: no z-fighting
            k.surface = s.floorSurface;
            k.Box(s.floor, new Vector3(0, -0.15f, 0), new Vector3(w - 0.05f, 0.3f, d - 0.05f));
            // ceiling
            k.surface = Surface.Wood;
            k.Box(s.ceiling ?? s.inner, new Vector3(0, h + 0.1f, 0), new Vector3(w, 0.2f, d));

            // walls
            k.surface = s.outer == s.inner ? Surface.Concrete : Surface.Wood;
            Wall(k, s, new Vector3(0, 0, -d * 0.5f), Vector3.right, w + T, s.front, Vector3.back, doorsOut, true);
            Wall(k, s, new Vector3(0, 0, d * 0.5f), Vector3.left, w + T, s.back, Vector3.forward, doorsOut, true);
            Wall(k, s, new Vector3(-w * 0.5f, 0, 0), Vector3.back, d - T, s.left, Vector3.left, doorsOut, false);
            Wall(k, s, new Vector3(w * 0.5f, 0, 0), Vector3.forward, d - T, s.right, Vector3.right, doorsOut, false);

            Corners(k, s);
            Roof(k, s);
            if (s.porch) Porch(k, s);
            WallFittings(k, s);
            Lights(k, s);
            return k;
        }

        static void Lights(Kit k, BuildingSpec s)
        {
            float w = s.w, d = s.d, h = s.h;
            // light: one fixture per ~45 m² so big rooms are evenly lit instead of one dim bulb in the middle
            if (s.lights)
            {
                int count = s.lightCount > 0 ? s.lightCount : Mathf.Clamp(Mathf.RoundToInt(w * d / 45f), 1, 4);
                int nx = count >= 2 && w >= d ? 2 : 1, nz = Mathf.Max(1, Mathf.CeilToInt(count / (float)nx));
                if (count >= 2 && d > w) { nz = 2; nx = Mathf.Max(1, Mathf.CeilToInt(count / 2f)); }
                if (s.name != null && s.name.StartsWith("Quartos")) { nx = count; nz = 1; }   // one lamp per motel room, not inside the partitions
                Material bulbMat = s.fluorescent ? Mats.Emissive(new Color(0.95f, 0.95f, 0.92f), s.lightColor * 2.2f) : Mats.Emissive(Color.white, s.lightColor * 2.6f);
                for (int ix = 0; ix < nx; ix++)
                    for (int iz = 0; iz < nz; iz++)
                    {
                        float lx = w * ((ix + 0.5f) / nx - 0.5f);
                        float lz = d * ((iz + 0.5f) / nz - 0.5f);
                        var lgo = new GameObject("RoomLight");
                        lgo.transform.SetParent(k.root, false);
                        lgo.transform.localPosition = new Vector3(lx, h - 0.95f, lz);
                        var l = lgo.AddComponent<Light>();
                        l.type = LightType.Point;
                        l.range = Mathf.Max(w / nx, d / nz) * 1.6f + 4f;
                        l.intensity = Mathf.Max(1.9f, s.lightIntensity) * 4.6f * (nx * nz > 1 ? 0.85f : 1f);   // inverse-square falloff (URP)
                        l.color = s.lightColor;
                        l.shadows = LightShadows.None;
                        if (s.flicker) lgo.AddComponent<LightFlicker>();
                        if (s.fluorescent)
                        {
                            k.Box(WM.White, new Vector3(lx, h - 0.03f, lz), new Vector3(0.62f, 0.05f, 1.22f), false);
                            k.Box(bulbMat, new Vector3(lx, h - 0.065f, lz), new Vector3(0.54f, 0.02f, 1.14f), false);
                        }
                        else if (Rough(s.style))
                        {
                            // enamel shade hanging on its cord
                            k.mb.Cylinder(WM.Black, new Vector3(lx, h - 0.45f, lz), 0.45f, 0.008f, 0.008f, 5, false);
                            k.mb.Cylinder(WM.DoorGreen, new Vector3(lx, h - 0.58f, lz), 0.14f, 0.2f, 0.05f, 14, false);
                            Prim.Part(k.root, PrimitiveType.Sphere, new Vector3(lx, h - 0.57f, lz), Vector3.one * 0.1f, bulbMat, null, "bulb", false);
                        }
                        else
                        {
                            // ceiling rose with a glass bowl
                            k.mb.Cylinder(WM.Brass, new Vector3(lx, h - 0.045f, lz), 0.045f, 0.13f, 0.15f, 16, true);
                            Prim.Part(k.root, PrimitiveType.Sphere, new Vector3(lx, h - 0.06f, lz), new Vector3(0.34f, 0.17f, 0.34f), bulbMat, null, "bulb", false);
                        }
                    }
            }

            // daylight through the windows: soft shadowless fill that follows the sun (off at night, so nights stay dark)
            {
                var dgo = new GameObject("RoomDaylight");
                dgo.transform.SetParent(k.root, false);
                dgo.transform.localPosition = new Vector3(0, h * 0.55f, 0);
                var dl = dgo.AddComponent<Light>();
                dl.type = LightType.Point;
                dl.range = Mathf.Max(w, d) * 1.15f + 1.5f;
                dl.color = new Color(1f, 0.95f, 0.88f);
                dl.shadows = LightShadows.None;
                dl.intensity = 0f;
                dgo.AddComponent<RoomDaylight>().peak = 3.8f;
            }

            // interior acoustics
            var rz = new GameObject("Reverb").AddComponent<AudioReverbZone>();
            rz.transform.SetParent(k.root, false);
            rz.transform.localPosition = new Vector3(0, h * 0.5f, 0);
            rz.minDistance = Mathf.Min(w, d) * 0.4f; rz.maxDistance = Mathf.Max(w, d) * 0.7f;
            rz.reverbPreset = AudioReverbPreset.Room;
        }

        // ------------------------------------------------------------------ walls

        static void Wall(Kit k, BuildingSpec s, Vector3 center, Vector3 along, float length, List<Opening> ops, Vector3 outward, List<DoorInteractable> doorsOut, bool caps)
        {
            float h = s.h;
            ops.Sort((a, b) => a.center.CompareTo(b.center));
            float cursor = -length * 0.5f;
            var q = Q(outward);
            Vector3 of = center + outward * (T * 0.5f), inf = center - outward * (T * 0.5f), back = -along;
            float uo = center.x * 0.37f + center.z * 0.61f;
            bool joinery = !Rough(s.style);
            var skirt = joinery ? SkirtFor(s) : null;
            void Piece(float s0, float s1, float y0, float y1)
            {
                if (s1 - s0 < 0.01f || y1 - y0 < 0.01f) return;
                Vector3 c = center + along * ((s0 + s1) * 0.5f) + Up * ((y0 + y1) * 0.5f);
                Face(k.mb, s.outer, of, along, Up, s0, s1, y0 == 0f ? -0.06f : y0, y1, uo);
                Face(k.mb, s.inner, inf, back, Up, -s1, -s0, y0, y1, uo);
                k.Collider(c, new Vector3(s1 - s0, y1 - y0, T), q);
                if (skirt == null) return;
                // the inner room ends T/2 before the outer corner
                float lim = length * 0.5f - (caps ? T : 0f), a = Mathf.Max(s0, -lim), b = Mathf.Min(s1, lim);
                if (b - a < 0.03f) return;
                Vector3 m = center + along * ((a + b) * 0.5f) - outward * (T * 0.5f);
                if (y0 == 0f)
                {
                    k.detail.Box(skirt, m - outward * 0.011f + Up * 0.06f, new Vector3(b - a, 0.12f, 0.022f), q, true);
                    k.detail.Box(skirt, m - outward * 0.018f + Up * 0.012f, new Vector3(b - a, 0.024f, 0.036f), q, true);
                }
                if (y1 >= h - 0.001f && s.ceiling != WM.CeilingTile)
                    k.detail.Box(WM.Trim, m - outward * 0.025f + Up * (h - 0.035f), new Vector3(b - a, 0.07f, 0.05f), q, false, true);
            }
            foreach (var op in ops)
            {
                float l = op.center - op.width * 0.5f, r = op.center + op.width * 0.5f;
                Piece(cursor, l, 0f, h);
                Piece(l, r, op.top, h);
                Piece(l, r, 0f, op.bottom);
                cursor = r;
                Vector3 oc = center + along * op.center;
                Frame(k, s, oc, along, outward, op, ops, length);
                if (op.door) MakeDoor(k, s, oc, along, outward, op, doorsOut);
                else if (op.boarded) Boards(k, s, oc, along, outward, op);
                else if (op.glass && !s.brokenGlass) Window(k, s, oc, along, outward, op);
                else if (op.glass && s.brokenGlass) BrokenPane(k, s, oc, along, outward, op);
            }
            Piece(cursor, length * 0.5f, 0f, h);
            if (caps)
            {
                // the ends of the long walls, flush with the side walls
                foreach (float e in new[] { -1f, 1f })
                    Face(k.mb, s.outer, center + along * (e * length * 0.5f), e > 0f ? -outward : outward, Up, -T * 0.5f, T * 0.5f, -0.06f, h, uo);
            }
        }

        static Material SkirtFor(BuildingSpec s) => s.inner == WM.WallpaperRed || s.inner == WM.Panel ? WM.Wood : WM.Trim;

        static Material CasingFor(BuildingSpec s) => Masonry(s.outer) ? WM.Curb : s.trim;

        /// <summary>Jamb linings, casings outside and inside, sill, drip cap, shutters or masonry lintels.</summary>
        static void Frame(Kit k, BuildingSpec s, Vector3 oc, Vector3 along, Vector3 outward, Opening op, List<Opening> all, float length)
        {
            var q = Q(outward);
            float hh = op.top - op.bottom, wd = op.width, mid = op.bottom + hh * 0.5f;
            bool rough = Rough(s.style), masonry = Masonry(s.outer), window = !op.door && op.bottom > 0.05f;
            var tr = s.trim;
            // linings through the wall thickness
            float dep = T + 0.03f, lt = 0.03f;
            foreach (float e in new[] { -1f, 1f })
                k.mb.Box(tr, oc + along * (e * (wd * 0.5f - lt * 0.5f)) + Up * mid, new Vector3(lt, hh, dep), q);
            k.mb.Box(tr, oc + Up * (op.top - lt * 0.5f), new Vector3(wd, lt, dep), q);
            // outside
            Vector3 of = oc + outward * (T * 0.5f);
            if (masonry && !rough)
            {
                var st = WM.Curb;
                k.mb.Box(st, of + outward * 0.02f + Up * (op.top + 0.12f), new Vector3(wd + 0.36f, 0.24f, 0.09f), q);
                k.mb.Box(st, of + outward * 0.03f + Up * (op.top + 0.12f), new Vector3(0.2f, 0.3f, 0.11f), q);                     // keystone
                if (window) k.mb.Box(st, of + outward * 0.05f + Up * (op.bottom - 0.05f), new Vector3(wd + 0.24f, 0.1f, 0.2f), q);
                foreach (float e in new[] { -1f, 1f }) k.detail.Box(tr, of + outward * 0.012f + along * (e * (wd * 0.5f + 0.02f)) + Up * mid, new Vector3(0.06f, hh, 0.03f), q);
            }
            else
            {
                float tw = rough ? 0.13f : 0.11f;
                foreach (float e in new[] { -1f, 1f })
                    k.mb.Box(tr, of + outward * 0.018f + along * (e * (wd * 0.5f + tw * 0.5f - 0.01f)) + Up * (mid + (window ? 0f : 0.03f)), new Vector3(tw, hh + 0.02f, 0.05f), q);
                k.mb.Box(tr, of + outward * 0.022f + Up * (op.top + tw * 0.55f), new Vector3(wd + tw * 2f + 0.03f, tw * 1.25f, 0.06f), q);
                if (!rough) k.mb.Box(tr, of + outward * 0.05f + Up * (op.top + tw * 1.25f), new Vector3(wd + tw * 2f + 0.12f, 0.035f, 0.13f), q);   // drip cap
                if (window)
                {
                    k.mb.Box(tr, of + outward * 0.05f + Up * (op.bottom - 0.02f), new Vector3(wd + tw * 2f + 0.06f, 0.05f, 0.16f), q);
                    k.detail.Box(tr, of + outward * 0.018f + Up * (op.bottom - 0.09f), new Vector3(wd + tw, 0.09f, 0.04f), q);
                }
            }
            // inside
            Vector3 inf = oc - outward * (T * 0.5f + 0.012f);
            float iw = 0.075f;
            foreach (float e in new[] { -1f, 1f })
                k.detail.Box(tr, inf + along * (e * (wd * 0.5f + iw * 0.5f)) + Up * (mid + (window ? 0f : 0.02f)), new Vector3(iw, hh, 0.028f), q);
            k.detail.Box(tr, inf + Up * (op.top + iw * 0.5f), new Vector3(wd + iw * 2f + 0.02f, iw, 0.032f), q);
            if (window)
            {
                k.detail.Box(tr, oc - outward * (T * 0.5f + 0.035f) + Up * (op.bottom - 0.012f), new Vector3(wd + iw * 2f + 0.05f, 0.026f, 0.1f), q);
                k.detail.Box(tr, inf + Up * (op.bottom - 0.06f), new Vector3(wd + iw, 0.07f, 0.024f), q);
            }
            // doorstep: the floor stands 25 cm over the ground
            if (op.door && !(s.porch && outward == Vector3.back))
            {
                var keep = k.surface; k.surface = Surface.Concrete;
                k.Box(WM.Concrete, of + outward * 0.42f + Up * -0.3f, new Vector3(wd + 0.5f, 0.38f, 0.62f), true, q.eulerAngles.y);
                k.surface = keep;
            }
            // louvred shutters on some houses
            if (window && s.style == BuildingStyle.House && !s.Abandoned && s.Seed % 5 < 3 && wd <= 1.4f && !op.boarded)
            {
                float sw = Mathf.Min(0.42f, wd * 0.36f), at = wd * 0.5f + 0.1f + sw * 0.5f;
                bool Free(float c)
                {
                    float x = op.center + c;
                    if (Mathf.Abs(x) + sw * 0.5f > length * 0.5f - 0.2f) return false;
                    foreach (var o in all) if (o != op && Mathf.Abs(o.center - x) < o.width * 0.5f + sw * 0.5f + 0.14f) return false;
                    return true;
                }
                if (Free(at) && Free(-at))
                {
                    var sm = ShutterMat(s);
                    foreach (float e in new[] { -1f, 1f })
                    {
                        Vector3 c = of + outward * 0.025f + along * (e * at) + Up * mid;
                        k.mb.Box(sm, c, new Vector3(sw, hh + 0.06f, 0.035f), q);
                        foreach (float e2 in new[] { -1f, 1f }) k.detail.Box(sm, c + outward * 0.022f + along * (e2 * (sw * 0.5f - 0.03f)), new Vector3(0.06f, hh + 0.06f, 0.025f), q);
                        foreach (float y in new[] { -0.5f, 0f, 0.5f }) k.detail.Box(sm, c + outward * 0.022f + Up * (y * (hh - 0.02f)), new Vector3(sw, 0.07f, 0.025f), q);
                        int n = Mathf.RoundToInt(hh / 0.075f);
                        for (int i = 1; i < n; i++) k.detail.Box(sm, c + outward * 0.02f + Up * (-hh * 0.5f + i * hh / n), new Vector3(sw - 0.1f, 0.05f, 0.012f), q * Quaternion.Euler(-32f, 0, 0));
                    }
                }
            }
        }

        static Material ShutterMat(BuildingSpec s) { int v = s.Seed % 4; return v == 0 ? WM.DoorGreen : v == 1 ? WM.DoorBlue : v == 2 ? WM.TrimDark : WM.DoorRed; }
        static Material DoorMat(BuildingSpec s)
        {
            if (s.door != null) return s.door;
            if (Rough(s.style)) return WM.Plank;
            if (s.style == BuildingStyle.Motel) return WM.DoorBlue;
            if (s.style == BuildingStyle.Church) return WM.WoodDark;
            if (s.style == BuildingStyle.House) { int v = s.Seed % 5; return v == 0 ? WM.DoorRed : v == 1 ? WM.DoorGreen : v == 2 ? WM.DoorBlue : v == 3 ? WM.WoodDark : WM.DoorWhite; }
            return WM.WoodDark;
        }

        // ------------------------------------------------------------------ windows

        static void Window(Kit k, BuildingSpec s, Vector3 oc, Vector3 along, Vector3 outward, Opening op)
        {
            var q = Q(outward);
            float hh = op.top - op.bottom, wd = op.width - 0.06f, y0 = op.bottom + 0.01f, y1 = op.top - 0.03f, my = (y0 + y1) * 0.5f;
            Vector3 c = oc + Up * my;
            bool store = (s.style == BuildingStyle.Shop || s.style == BuildingStyle.Office) && op.width >= 2f && hh >= 1.1f;
            k.mb.Box(Glass, c, new Vector3(wd, y1 - y0, 0.014f), q);
            var fr = store ? WM.TrimDark : s.trim;
            void V(float x, float w2, float z, float dep, float ya, float yb) => k.mb.Box(fr, oc + along * x + outward * z + Up * ((ya + yb) * 0.5f), new Vector3(w2, yb - ya, dep), q);
            void H(float y, float h2, float z, float dep, float x, float len) => k.mb.Box(fr, oc + along * x + outward * z + Up * y, new Vector3(len, h2, dep), q);
            if (store)
            {
                int n = Mathf.Max(2, Mathf.RoundToInt(wd / 1.25f));
                for (int i = 0; i <= n; i++) V(Mathf.Lerp(-wd * 0.5f + 0.03f, wd * 0.5f - 0.03f, i / (float)n), 0.06f, 0f, 0.09f, y0, y1);
                H(y0 + 0.04f, 0.08f, 0f, 0.09f, 0f, wd); H(y1 - 0.03f, 0.06f, 0f, 0.09f, 0f, wd);
                if (hh > 1.5f) H(y1 - 0.42f, 0.05f, 0f, 0.08f, 0f, wd);
                // kick panel under the glass
                float bh = op.bottom - 0.14f;
                if (bh > 0.3f && !Masonry(s.outer))
                    for (int i = 0; i < n; i++)
                    {
                        float x = Mathf.Lerp(-op.width * 0.5f, op.width * 0.5f, (i + 0.5f) / n);
                        k.detail.Box(s.trim, oc + outward * (T * 0.5f + 0.014f) + along * x + Up * (0.08f + bh * 0.5f), new Vector3(op.width / n - 0.12f, bh - 0.1f, 0.03f), q);
                    }
            }
            else
            {
                // double-hung sashes: the lower one sits behind the upper one; wide openings hold twin windows
                int units = op.width >= 1.5f ? 2 : 1;
                float uw = wd / units, rail = 0.05f;
                bool grid = s.Seed % 3 != 1 || s.style == BuildingStyle.Church;
                for (int u = 0; u < units; u++)
                {
                    float x = (u - (units - 1) * 0.5f) * uw;
                    foreach (float e in new[] { -1f, 1f }) V(x + e * (uw * 0.5f - rail * 0.5f), rail, 0f, 0.07f, y0, y1);
                    H(y1 - rail * 0.5f, rail, 0.015f, 0.05f, x, uw); H(y0 + 0.04f, 0.08f, -0.015f, 0.05f, x, uw);
                    H(my, 0.045f, 0f, 0.075f, x, uw);
                    if (grid)
                    {
                        int cols = uw > 0.75f ? 3 : 2;
                        for (int i = 1; i < cols; i++) k.detail.Box(fr, oc + along * (x - uw * 0.5f + uw * i / cols) + Up * ((my + y1) * 0.5f), new Vector3(0.022f, y1 - my, 0.03f), q);
                        k.detail.Box(fr, oc + along * x + Up * ((my + y1) * 0.5f), new Vector3(uw, 0.022f, 0.03f), q);
                        if (s.style == BuildingStyle.Church)
                        {
                            for (int i = 1; i < cols; i++) k.detail.Box(fr, oc + along * (x - uw * 0.5f + uw * i / cols) + Up * ((my + y0) * 0.5f), new Vector3(0.022f, my - y0, 0.03f), q);
                            for (int i = 1; i < 4; i++) k.detail.Box(fr, oc + along * x + Up * Mathf.Lerp(y0, my, i / 4f), new Vector3(uw, 0.022f, 0.03f), q);
                        }
                    }
                }
            }
            k.Collider(oc + Up * (op.bottom + hh * 0.5f), new Vector3(op.width, hh, 0.06f), q, Surface.Metal);
            if (s.Abandoned || Rough(s.style) || s.style == BuildingStyle.Church) return;

            // inside: curtains at home, venetian blinds at the office
            Vector3 ins = oc - outward * (T * 0.5f + 0.075f);
            if (Cozy(s.style) || (s.inner == WM.WallpaperRed && !store))
            {
                var cm = s.Seed % 3 == 0 ? WM.CurtainRed : s.Seed % 3 == 1 ? WM.Curtain : WM.CurtainBlue;
                float top = Mathf.Min(op.top + 0.12f, s.h - 0.12f), bot = op.bottom - 0.12f, half = op.width * 0.5f + 0.1f;
                k.detail.Cylinder(WM.Brass, ins + along * (-half - 0.08f) + Up * top, half * 2f + 0.16f, 0.011f, 0.011f, 6, true, Quaternion.FromToRotation(Up, along));
                foreach (float e in new[] { -1f, 1f }) CurtainPanel(k.detail, cm, ins, along, outward, e * half, e * (half - op.width * 0.27f), bot, top);
            }
            else if (s.style == BuildingStyle.Office || (s.fluorescent && !store))
            {
                float drop = Mathf.Lerp(0.3f, 0.75f, ((s.Seed + (int)(op.center * 3f)) % 7) / 6f) * hh;
                k.detail.Box(WM.Beige, ins + outward * 0.02f + Up * (op.top - 0.02f), new Vector3(op.width + 0.06f, 0.05f, 0.05f), q);
                int n = Mathf.RoundToInt(drop / 0.055f);
                for (int i = 1; i <= n; i++) k.detail.Box(WM.Beige, ins + outward * 0.02f + Up * (op.top - 0.04f - i * 0.055f), new Vector3(op.width + 0.02f, 0.004f, 0.045f), q * Quaternion.Euler(28f, 0, 0));
            }
        }

        static void CurtainPanel(MeshBuilder mb, Material m, Vector3 o, Vector3 along, Vector3 outward, float x0, float x1, float y0, float y1)
        {
            const int n = 10;
            for (int i = 0; i < n; i++)
            {
                float a = i / (float)n, b = (i + 1) / (float)n;
                Vector3 P(float t, float y, float tight) => o + along * Mathf.Lerp(x0, x1, t * tight) + outward * (((int)Mathf.Round(t * n) % 2 == 0 ? 1f : -1f) * 0.022f) + Up * y;
                // gathered at tie height, fuller at the rod and the hem
                float ty = Mathf.Lerp(y0, y1, 0.42f);
                mb.QuadM(m, P(a, ty, 0.62f), P(b, ty, 0.62f), P(b, y1, 1f), P(a, y1, 1f), true);
                mb.QuadM(m, P(a, y0, 0.82f), P(b, y0, 0.82f), P(b, ty, 0.62f), P(a, ty, 0.62f), true);
            }
        }

        static void BrokenPane(Kit k, BuildingSpec s, Vector3 oc, Vector3 along, Vector3 outward, Opening op)
        {
            var q = Q(outward);
            float hh = op.top - op.bottom;
            // jagged shards left in the frame, one sash rail hanging
            Vector3 b = oc + Up * op.bottom, t = oc + Up * op.top;
            float w = op.width;
            k.mb.Triangle(Glass, b - along * w * 0.5f, b + along * w * 0.1f, b - along * w * 0.3f + Up * hh * 0.45f);
            k.mb.Triangle(Glass, b + along * w * 0.15f, b + along * w * 0.5f, b + along * w * 0.45f + Up * hh * 0.3f);
            k.mb.Triangle(Glass, t - along * w * 0.5f, t - along * w * 0.1f, t - along * w * 0.42f - Up * hh * 0.35f);
            k.mb.Triangle(Glass, t + along * w * 0.5f, t + along * w * 0.2f, t + along * w * 0.46f - Up * hh * 0.5f);
            k.mb.Box(s.trim, oc + Up * (op.bottom + hh * 0.5f), new Vector3(w, 0.05f, 0.05f), q * Quaternion.Euler(0, 0, 7f));
            k.Collider(oc + Up * (op.bottom + hh * 0.5f), new Vector3(op.width, hh, 0.06f), q, Surface.Metal);
        }

        static void Boards(Kit k, BuildingSpec s, Vector3 oc, Vector3 along, Vector3 outward, Opening op)
        {
            var q = Q(outward);
            float hh = op.top - op.bottom;
            Vector3 c = oc + Up * (op.bottom + hh * 0.5f) + outward * (T * 0.5f + 0.07f);
            k.mb.Box(WM.WindowDark, oc + Up * (op.bottom + hh * 0.5f), new Vector3(op.width, hh, 0.02f), q);
            int n = Mathf.Max(3, Mathf.RoundToInt(hh / 0.3f));
            var rng = new Rng(s.Seed + (int)(op.center * 10f));
            for (int i = 0; i < n; i++)
                k.mb.Box(WM.Plank, c + outward * (i % 2 * 0.012f) + Up * (((i + 0.5f) / n - 0.5f) * hh * 0.96f), new Vector3(op.width + rng.Range(0.18f, 0.4f), 0.19f, 0.03f), q * Quaternion.Euler(0, 0, rng.Range(-5f, 5f)));
            k.Collider(oc + Up * (op.bottom + hh * 0.5f), new Vector3(op.width, hh, T), q);
        }

        // ------------------------------------------------------------------ doors

        static void MakeDoor(Kit k, BuildingSpec s, Vector3 oc, Vector3 along, Vector3 outward, Opening op, List<DoorInteractable> doorsOut)
        {
            int panels = op.doubleDoor ? 2 : 1;
            var doorMat = DoorMat(s);
            bool glazed = (s.style == BuildingStyle.Shop || s.style == BuildingStyle.Office) && !op.locked && s.lights && outward == Vector3.back;
            for (int p = 0; p < panels; p++)
            {
                float pw = op.width / panels;
                float hingeSide = p == 0 ? -1f : 1f;
                var pivot = new GameObject("DoorPivot").transform;
                pivot.SetParent(k.root, false);
                pivot.localPosition = oc + along * (hingeSide * op.width * 0.5f) + outward * 0.02f;
                pivot.localRotation = Quaternion.LookRotation(outward, Vector3.up);
                var panel = new GameObject("Door");
                panel.layer = 1; // excluded from navmesh baking
                panel.transform.SetParent(pivot, false);
                // in pivot space: x = along (since LookRotation(outward) gives right = Cross(up, outward))
                Vector3 alongLocal = Quaternion.Inverse(pivot.localRotation) * along;
                panel.transform.localPosition = alongLocal * (-hingeSide * pw * 0.5f) + Vector3.up * (op.top * 0.5f);
                var mb = new MeshBuilder();
                float W = pw - 0.07f, H = op.top - 0.05f;
                float kx = alongLocal.x * (-hingeSide) * (W * 0.5f - 0.07f);
                Leaf(mb, doorMat, W, H, Rough(s.style), glazed);
                var knob = s.style == BuildingStyle.House || s.style == BuildingStyle.Church ? WM.Brass : WM.Chrome;
                foreach (float f in new[] { 1f, -1f })
                {
                    if (Rough(s.style)) { mb.Box(WM.Metal, new Vector3(kx, 0f, 0.05f * f), new Vector3(0.03f, 0.22f, 0.025f)); continue; }
                    if (glazed) { mb.Box(knob, new Vector3(kx, 0f, 0.07f * f), new Vector3(0.022f, 0.42f, 0.022f)); foreach (float y in new[] { -0.18f, 0.18f }) mb.Box(knob, new Vector3(kx, y, 0.045f * f), new Vector3(0.018f, 0.018f, 0.05f)); continue; }
                    mb.Box(knob, new Vector3(kx, -0.05f, 0.03f * f), new Vector3(0.05f, 0.18f, 0.008f));
                    mb.Sphere(knob, new Vector3(kx, -0.08f, 0.075f * f), Vector3.one * 0.03f, 10, 7);
                    mb.Cylinder(knob, new Vector3(kx, -0.08f, 0.03f * f), 0.03f, 0.011f, 0.011f, 8, false, Quaternion.Euler(90f * f, 0, 0));
                }
                panel.AddComponent<MeshFilter>().sharedMesh = mb.Build("door");
                panel.AddComponent<MeshRenderer>().sharedMaterials = mb.Materials.ToArray();
                var bc = panel.AddComponent<BoxCollider>();
                bc.size = new Vector3(pw - 0.04f, op.top - 0.03f, 0.08f);
                panel.AddComponent<SurfaceTag>().surface = Surface.Wood;
                var door = panel.AddComponent<DoorInteractable>();
                door.pivot = pivot;
                door.openSign = hingeSide;
                door.locked = op.locked; door.keyId = op.keyId; door.lockedMessage = op.lockedMsg;
                doorsOut?.Add(door);
            }
        }

        /// <summary>One door leaf centred on the origin: ledged planks, half-glazed shop door or a six-panel door.</summary>
        static void Leaf(MeshBuilder mb, Material m, float W, float H, bool planks, bool glazed)
        {
            if (planks)
            {
                int n = Mathf.Max(4, Mathf.RoundToInt(W / 0.17f));
                for (int i = 0; i < n; i++) mb.Box(m, new Vector3(-W * 0.5f + (i + 0.5f) * W / n, 0, 0), new Vector3(W / n - 0.008f, H, 0.04f));
                foreach (float f in new[] { 1f, -1f })
                {
                    foreach (float y in new[] { -0.38f, 0.38f }) mb.Box(m, new Vector3(0, y * H, 0.03f * f), new Vector3(W - 0.02f, 0.16f, 0.03f));
                    Vector3 a = new Vector3(-W * 0.42f, -0.34f * H, 0.03f * f), b = new Vector3(W * 0.42f, 0.34f * H, 0.03f * f);
                    float len = Vector3.Distance(a, b);
                    mb.Box(m, Vector3.zero + Vector3.forward * 0.029f * f, new Vector3(0.14f, len, 0.026f), Quaternion.Euler(0, 0, -Mathf.Atan2(b.x - a.x, b.y - a.y) * Mathf.Rad2Deg));
                }
                return;
            }
            float st = Mathf.Min(0.12f, W * 0.16f), hy = H * 0.5f;
            void Stile(float x) => mb.Box(m, new Vector3(x, 0, 0), new Vector3(st, H, 0.045f));
            void Rail(float y, float h) => mb.Box(m, new Vector3(0, y, 0), new Vector3(W - st * 2f, h, 0.045f));
            Stile(-W * 0.5f + st * 0.5f); Stile(W * 0.5f - st * 0.5f);
            if (glazed)
            {
                Rail(-hy + 0.15f, 0.3f); Rail(hy - 0.07f, 0.14f);
                mb.Box(Glass, new Vector3(0, 0.08f, 0), new Vector3(W - st * 2f, H - 0.44f, 0.012f));
                mb.Box(WM.Chrome, new Vector3(0, -hy + 0.15f, 0), new Vector3(W - st * 2f + 0.02f, 0.22f, 0.052f));
                return;
            }
            Rail(-hy + 0.11f, 0.22f); Rail(hy - 0.06f, 0.12f); Rail(-0.12f, 0.16f); Rail(hy - 0.48f, 0.1f);
            mb.Box(m, Vector3.zero, new Vector3(0.09f, H, 0.043f));
            float cw = (W - st * 2f - 0.09f) * 0.5f;
            foreach (float e in new[] { -1f, 1f })
            {
                float x = e * (0.045f + cw * 0.5f);
                void Panel(float ya, float yb)
                {
                    mb.Box(m, new Vector3(x, (ya + yb) * 0.5f, 0), new Vector3(cw, yb - ya, 0.02f));
                    mb.Box(m, new Vector3(x, (ya + yb) * 0.5f, 0), new Vector3(cw - 0.07f, yb - ya - 0.07f, 0.034f));   // raised field
                }
                Panel(-hy + 0.22f, -0.2f); Panel(-0.04f, hy - 0.53f); Panel(hy - 0.43f, hy - 0.12f);
            }
        }

        // ------------------------------------------------------------------ outside trim

        static void Corners(Kit k, BuildingSpec s)
        {
            float w = s.w, d = s.d, h = s.h, x = w * 0.5f + T * 0.5f, z = d * 0.5f + T * 0.5f, top = h + 0.18f;
            var st = s.style;
            bool masonry = Masonry(s.outer);
            foreach (float ex in new[] { -1f, 1f })
                foreach (float ez in new[] { -1f, 1f })
                {
                    if (s.outer == WM.Log)
                    {
                        // saddle-notched log ends
                        for (int i = 0; i * 0.3f < top - 0.1f; i++)
                        {
                            bool ax = i % 2 == 0;
                            k.mb.Cylinder(WM.Log, new Vector3(ex * (ax ? x - 0.1f : x - 0.06f), 0.15f + i * 0.3f, ez * (ax ? z - 0.06f : z - 0.1f)), 0.42f, 0.13f, 0.13f, 8, true,
                                ax ? Quaternion.Euler(0, 0, -90f * ex) : Quaternion.Euler(90f * ez, 0, 0));
                        }
                    }
                    else if (masonry && s.outer != WM.ConcreteDark && s.outer != WM.Concrete)
                        k.mb.Box(s.outer, new Vector3(ex * (x - 0.17f), top * 0.5f - 0.03f, ez * (z - 0.17f)), new Vector3(0.46f, top + 0.06f, 0.46f));       // pilaster
                    else
                    {
                        float cw = st == BuildingStyle.Barn ? 0.2f : 0.13f;
                        var m = st == BuildingStyle.Industrial ? WM.Metal : s.trim;
                        k.mb.Box(m, new Vector3(ex * (x + 0.012f - cw * 0.5f), top * 0.5f - 0.03f, ez * (z + 0.012f - cw * 0.5f)), new Vector3(cw + 0.024f, top + 0.06f, cw + 0.024f));
                    }
                }
            // water table over the foundation
            if (st != BuildingStyle.Industrial && s.outer != WM.Log)
            {
                var m = masonry ? WM.Curb : s.trim;
                foreach (float e in new[] { -1f, 1f })
                {
                    k.mb.Box(m, new Vector3(0, -0.09f, e * (z + 0.02f)), new Vector3(w + T + 0.1f, 0.14f, 0.07f));
                    k.mb.Box(m, new Vector3(e * (x + 0.02f), -0.09f, 0), new Vector3(0.07f, 0.14f, d + T + 0.1f));
                }
            }
        }

        /// <summary>Electric meter, vents, wall lantern at the door, house number, hose tap: what real walls carry.</summary>
        static void WallFittings(Kit k, BuildingSpec s)
        {
            if (s.name == null || Rough(s.style) || s.Abandoned) return;
            float x = s.w * 0.5f + T * 0.5f;
            // electric meter and its conduit on the left wall, towards the back
            float mz = FreeOn(s.left, s.d, s.d * 0.5f - 0.9f);
            if (!float.IsNaN(mz))
            {
                // left wall: along = back, so the opening coordinate is -z
                Vector3 c = new Vector3(-x - 0.06f, 1.5f, -mz);
                k.detail.Box(WM.Metal, c, new Vector3(0.12f, 0.42f, 0.28f));
                k.detail.Cylinder(WM.Glass, c + new Vector3(-0.05f, 0.05f, 0), 0.09f, 0.085f, 0.075f, 12, true, Quaternion.Euler(0, 0, 90f));
                k.detail.Cylinder(WM.Metal, c + Up * 0.2f, Mathf.Max(0.2f, s.h - 1.8f), 0.022f, 0.022f, 6, false);
                k.detail.Cylinder(WM.Metal, new Vector3(c.x, 0f, c.z), 1.3f, 0.022f, 0.022f, 6, false);
            }
            // lantern beside the front door (lit at night with the street lamps)
            foreach (var op in s.front)
            {
                if (!op.door) continue;
                float side = op.center + op.width * 0.5f + 0.32f < s.w * 0.5f - 0.15f && !Hits(s.front, op, op.center + op.width * 0.5f + 0.32f, 0.14f) ? 1f
                    : !Hits(s.front, op, op.center - op.width * 0.5f - 0.32f, 0.14f) ? -1f : 0f;
                if (side == 0f) continue;
                Vector3 p = new Vector3(op.center + side * (op.width * 0.5f + 0.32f), 1.95f, -s.d * 0.5f - T * 0.5f);
                k.detail.Box(WM.Black, p + new Vector3(0, 0.02f, -0.015f), new Vector3(0.09f, 0.2f, 0.03f));
                k.detail.Box(WM.Black, p + new Vector3(0, 0.1f, -0.08f), new Vector3(0.02f, 0.02f, 0.14f));
                k.detail.Cylinder(WM.Black, p + new Vector3(0, 0.1f, -0.14f), 0.07f, 0.075f, 0.01f, 6, true);
                k.detail.Box(WM.Black, p + new Vector3(0, -0.1f, -0.14f), new Vector3(0.1f, 0.02f, 0.1f));
                foreach (float ex in new[] { -1f, 1f }) foreach (float ez in new[] { -1f, 1f }) k.detail.Box(WM.Black, p + new Vector3(ex * 0.045f, 0f, -0.14f + ez * 0.045f), new Vector3(0.01f, 0.2f, 0.01f));
                if (!s.lights) break;
                var bulb = Prim.Part(k.root, PrimitiveType.Cube, p + new Vector3(0, 0f, -0.14f), new Vector3(0.07f, 0.17f, 0.07f), WM.LampOn, null, "bulb", false);
                Props.NightEmissives.Add(bulb.GetComponent<Renderer>());
                var lgo = new GameObject("PorchLight"); lgo.transform.SetParent(k.root, false); lgo.transform.localPosition = p + new Vector3(0, 0.05f, -0.45f);
                var l = lgo.AddComponent<Light>(); l.type = LightType.Point; l.range = 7.5f; l.intensity = 5f; l.color = new Color(1f, 0.76f, 0.48f); l.shadows = LightShadows.None;
                Props.NightLights.Add(l);
                break;
            }
        }

        static bool Hits(List<Opening> ops, Opening self, float c, float half)
        {
            foreach (var o in ops) if (o != self && Mathf.Abs(o.center - c) < o.width * 0.5f + half + 0.12f) return true;
            return false;
        }

        static float FreeOn(List<Opening> ops, float len, float want)
        {
            for (float c = want; c > 0f; c -= 0.4f) if (!Hits(ops, null, -c, 0.3f)) return -c;
            return float.NaN;
        }

        // ------------------------------------------------------------------ porch

        static void Porch(Kit k, BuildingSpec s)
        {
            float w = s.w, d = s.d, h = s.h, pd = s.porchDepth, zf = -d * 0.5f - pd;
            bool rough = Rough(s.style);
            // cabins: the steps, and the gap between the posts and the rails, stand in front of the door (a post used to block it)
            float gx = 0f, half = (w * 0.5f - 0.2f) / 3f; if (rough) foreach (var o in s.front) if (o.door) { gx = Mathf.Clamp(o.center, -w * 0.5f + 0.2f + half, w * 0.5f - 0.2f - half); break; }
            k.surface = Surface.Wood;
            k.Box(rough ? WM.Plank : WM.FloorWorn, new Vector3(0, -0.12f, -d * 0.5f - pd * 0.5f), new Vector3(w, 0.24f, pd));
            k.mb.Box(s.trim, new Vector3(0, -0.14f, zf - 0.015f), new Vector3(w + 0.04f, 0.22f, 0.04f));
            foreach (float e in new[] { -1f, 1f }) k.mb.Box(s.trim, new Vector3(e * (w * 0.5f + 0.015f), -0.14f, -d * 0.5f - pd * 0.5f), new Vector3(0.04f, 0.22f, pd));
            k.mb.Box(WM.ConcreteDark, new Vector3(0, -0.85f, -d * 0.5f - pd * 0.5f), new Vector3(w - 0.12f, 1.2f, pd - 0.12f));                     // closed skirt on uneven ground
            k.Box(rough ? WM.Plank : WM.Curb, new Vector3(gx, -0.45f, zf - 0.35f), new Vector3(2.2f, 0.2f, 0.7f));
            k.mb.Box(rough ? WM.Plank : WM.Curb, new Vector3(gx, -0.72f, zf - 0.55f), new Vector3(2.5f, 0.35f, 1.2f));

            // roof: starts under the main eave of a pitched roof, against the parapet wall otherwise
            float yIn, zIn;
            if (s.roofType == RoofType.Gable) { float tan = 2f * s.roofPitch; zIn = -d * 0.5f - 0.42f; yIn = h + 0.2f - 0.45f * tan + 0.02f; }
            else { zIn = -d * 0.5f - T * 0.5f; yIn = h + 0.2f; }
            float yOut = Mathf.Max(2.42f, yIn - (zIn - zf + 0.35f) * 0.13f), zOut = zf - 0.35f, x = w * 0.5f + 0.25f;
            yIn = Mathf.Max(yIn, yOut + 0.1f);
            Slab(k.mb, s.roof == WM.ConcreteDark ? WM.MetalRoof : s.roof, WM.Trim, s.trim, new Vector3(-x, yOut, zOut), new Vector3(x, yOut, zOut), new Vector3(x, yIn, zIn), new Vector3(-x, yIn, zIn), 0.08f);
            k.mb.Box(s.trim, new Vector3(0, yOut - 0.09f, zOut + 0.005f), new Vector3(w + 0.52f, 0.16f, 0.03f));
            float beamY = yOut - 0.2f;
            k.mb.Box(s.trim, new Vector3(0, beamY, zf + 0.15f), new Vector3(w, 0.2f, 0.14f));
            foreach (float e in new[] { -1f, 1f })
            {
                k.mb.Box(s.trim, new Vector3(e * (w * 0.5f - 0.1f), beamY, -d * 0.5f - pd * 0.5f), new Vector3(0.12f, 0.2f, pd - 0.1f));
                // closed ends under the sloping roof
                Gable(k.mb, s.trim, new Vector3(e * (w * 0.5f - 0.04f), beamY + 0.1f, zf + 0.1f), new Vector3(e * (w * 0.5f - 0.04f), beamY + 0.1f, zIn), new Vector3(e * (w * 0.5f - 0.04f), yIn - 0.07f, zIn), Vector3.right * e);
            }
            var pm = rough ? WM.Log : s.trim;
            for (int i = 0; i < 4; i++)
            {
                float px = Mathf.Lerp(-w * 0.5f + 0.2f, w * 0.5f - 0.2f, i / 3f), ph = beamY - 0.1f; if (i == 1 || i == 2) px += gx; if (rough && (i == 1 || i == 2) && w * 0.5f - 0.2f - Mathf.Abs(px) < 0.5f) continue;   // next to the corner post
                var c = new Vector3(px, 0, zf + 0.15f);
                k.Collider(c + Up * ph * 0.5f, new Vector3(0.18f, ph, 0.18f), Quaternion.identity);
                if (rough) { k.mb.Cylinder(pm, c, ph, 0.1f, 0.09f, 9, false); continue; }
                if (Masonry(s.outer))
                {
                    // classical column
                    k.mb.Box(pm, c + Up * 0.08f, new Vector3(0.44f, 0.16f, 0.44f)); k.mb.Cylinder(pm, c + Up * 0.16f, 0.1f, 0.21f, 0.18f, 18, true);
                    k.mb.Cylinder(pm, c + Up * 0.26f, ph - 0.46f, 0.17f, 0.145f, 18, false); k.mb.Cylinder(pm, c + Up * (ph - 0.2f), 0.09f, 0.15f, 0.2f, 18, true); k.mb.Box(pm, c + Up * (ph - 0.06f), new Vector3(0.42f, 0.11f, 0.42f));
                    continue;
                }
                k.mb.Box(pm, c + Up * 0.55f, new Vector3(0.17f, 1.1f, 0.17f));
                k.mb.Box(pm, c + Up * (ph - 0.16f), new Vector3(0.17f, 0.32f, 0.17f));
                k.mb.Cylinder(pm, c + Up * 1.1f, ph - 1.42f, 0.07f, 0.06f, 10, false);
                k.detail.Box(pm, c + Up * 1.1f, new Vector3(0.21f, 0.05f, 0.21f)); k.detail.Box(pm, c + Up * (ph - 0.32f), new Vector3(0.2f, 0.04f, 0.2f)); k.detail.Box(pm, c + Up * 0.07f, new Vector3(0.22f, 0.14f, 0.22f));
                // curved-look brackets
                if (!Masonry(s.outer))
                    foreach (float e in new[] { -1f, 1f })
                        if ((i > 0 || e > 0) && (i < 3 || e < 0)) Beam(k.detail, pm, c + new Vector3(e * 0.08f, ph - 0.34f, 0), c + new Vector3(e * 0.38f, ph - 0.02f, 0), 0.05f, 0.06f);
            }
            // rails with balusters either side of the steps (motel rooms open straight onto the walkway)
            if (s.style != BuildingStyle.Motel) foreach (float e in new[] { -1f, 1f })
            {
                float len = w * 0.4f - 1f, cx = e * (w * 0.3f + 0.6f);
                if (rough) { float a = gx + e * Mathf.Max(half, 1.1f), b = e * (w * 0.5f - 0.1f); len = Mathf.Abs(b - a); cx = (a + b) * 0.5f; if ((b - a) * e < 0.35f) len = 0f; }
                int n;
                if (len > 0f)
                {
                k.Box(pm, new Vector3(cx, 0.9f, zf + 0.15f), new Vector3(len, 0.06f, 0.09f), true);
                k.mb.Box(pm, new Vector3(cx, 0.14f, zf + 0.15f), new Vector3(len, 0.06f, 0.06f));
                n = Mathf.Max(3, Mathf.RoundToInt(len / 0.14f));
                for (int i = 1; i < n; i++) k.detail.Box(pm, new Vector3(cx - len * 0.5f + i * len / n, 0.52f, zf + 0.15f), new Vector3(0.032f, 0.72f, 0.032f), Quaternion.identity, true, true);
                }
                // side rails
                float sl = pd - 0.35f, sx = e * (w * 0.5f - 0.1f), sz = -d * 0.5f - pd * 0.5f;
                k.Box(pm, new Vector3(sx, 0.9f, sz), new Vector3(0.09f, 0.06f, sl), true); k.mb.Box(pm, new Vector3(sx, 0.14f, sz), new Vector3(0.06f, 0.06f, sl));
                n = Mathf.Max(3, Mathf.RoundToInt(sl / 0.14f));
                for (int i = 1; i < n; i++) k.detail.Box(pm, new Vector3(sx, 0.52f, sz - sl * 0.5f + i * sl / n), new Vector3(0.032f, 0.72f, 0.032f), Quaternion.identity, true, true);
            }
            // small pediment over the steps on some houses
            if (s.style == BuildingStyle.House && s.roofType == RoofType.Gable && s.Seed % 2 == 0)
            {
                float pw = Mathf.Min(1.55f, w * 0.17f), rise = 0.75f, yb = yOut - 0.02f, z0 = zOut - 0.06f, z1 = zIn;
                Vector3 l = new Vector3(-pw - 0.2f, yb - 0.02f, z0), r = new Vector3(pw + 0.2f, yb - 0.02f, z0), t0 = new Vector3(0, yb + rise, z0), t1 = new Vector3(0, yb + rise, z1);
                Slab(k.mb, s.roof, WM.Trim, s.trim, new Vector3(l.x, l.y, z1), l, t0, t1, 0.07f);
                Slab(k.mb, s.roof, WM.Trim, s.trim, r, new Vector3(r.x, r.y, z1), t1, t0, 0.07f);
                Gable(k.mb, s.outer, new Vector3(-pw, yb, z0 + 0.14f), new Vector3(pw, yb, z0 + 0.14f), new Vector3(0, yb + rise * 0.87f, z0 + 0.14f), Vector3.back);
                k.mb.Box(s.trim, new Vector3(0, yb - 0.01f, z0 + 0.12f), new Vector3(pw * 2f + 0.1f, 0.12f, 0.06f));
            }
        }

        // ------------------------------------------------------------------ roofs

        const float Oh = 0.5f, OhX = 0.4f;

        static void Roof(Kit k, BuildingSpec s)
        {
            float w = s.w, d = s.d, h = s.h + 0.2f;
            switch (s.roofType)
            {
                case RoofType.Flat: FlatRoof(k, s, h); break;
                case RoofType.Shed: ShedRoof(k, s, h); break;
                case RoofType.Gable: GableRoof(k, s, h); break;
                case RoofType.Gambrel: GambrelRoof(k, s, h); break;
            }
        }

        static void FlatRoof(Kit k, BuildingSpec s, float h)
        {
            float w = s.w, d = s.d, x = w * 0.5f + T * 0.5f, z = d * 0.5f + T * 0.5f;
            var outer = s.outer; bool masonry = Masonry(outer);
            var trim = masonry ? WM.Curb : s.trim;
            if (s.upper > 0.5f) { UpperStorey(k, s, h); h += s.upper; }
            k.Box(WM.ConcreteDark, new Vector3(0, h + 0.1f, 0), new Vector3(w, 0.2f, d), false);
            // parapet: outside faces continue the wall's courses
            float y1 = h + 0.9f, yf = Rough(s.style) || s.style == BuildingStyle.Motel ? y1 : h + (s.parapet > 0f ? s.parapet : 1.3f);
            void Side(Vector3 o, Vector3 n, float len, float y1)
            {
                Vector3 r = Vector3.Cross(n, Up);
                Face(k.mb, outer, o, r, Up, -len * 0.5f, len * 0.5f, h - 0.2f, y1, o.x * 0.37f + o.z * 0.61f);
                Face(k.mb, outer, o - n * 0.24f, -r, Up, -len * 0.5f, len * 0.5f, h + 0.1f, y1);
                k.mb.Box(WM.Metal, o - n * 0.12f + Up * (y1 + 0.02f), new Vector3(len + 0.1f, 0.05f, 0.34f), Q(n));
            }
            Side(new Vector3(0, 0, -z), Vector3.back, x * 2f, yf); Side(new Vector3(0, 0, z), Vector3.forward, x * 2f, y1);
            Side(new Vector3(-x, 0, 0), Vector3.left, z * 2f, y1); Side(new Vector3(x, 0, 0), Vector3.right, z * 2f, y1);
            foreach (float e in new[] { -1f, 1f }) k.mb.Box(outer, new Vector3(e * (x - 0.12f), (y1 + yf) * 0.5f, -z + 0.12f), new Vector3(0.238f, Mathf.Max(0.01f, yf - y1), 0.238f));   // returns of a taller front
            // cornice along the street front
            if (!Rough(s.style))
            {
                k.mb.Box(trim, new Vector3(0, yf - 0.03f, -z - 0.09f), new Vector3(x * 2f + 0.3f, 0.12f, 0.22f));
                k.mb.Box(trim, new Vector3(0, yf - 0.14f, -z - 0.05f), new Vector3(x * 2f + 0.16f, 0.12f, 0.12f));
                int n = Mathf.RoundToInt(w / 0.42f);
                for (int i = 0; i <= n; i++) k.detail.Box(trim, new Vector3(Mathf.Lerp(-x + 0.1f, x - 0.1f, i / (float)n), yf - 0.25f, -z - 0.06f), new Vector3(0.11f, 0.13f, 0.13f));
                k.mb.Box(trim, new Vector3(0, h - 0.16f, -z - 0.02f), new Vector3(x * 2f + 0.06f, 0.16f, 0.07f));       // belt course over the shop windows
                foreach (float e in new[] { -1f, 1f }) k.mb.Box(trim, new Vector3(e * (x + 0.04f), y1 - 0.05f, 0), new Vector3(0.1f, 0.12f, z * 2f));
            }
            // on the roof: air handler, vent pipes, skylight
            var rng = new Rng(s.Seed);
            float ux = rng.Range(-w * 0.25f, w * 0.25f);
            k.mb.Box(WM.MetalRoof, new Vector3(ux, h + 0.62f, d * 0.16f), new Vector3(1.5f, 0.85f, 1.1f));
            k.mb.Box(WM.Black, new Vector3(ux, h + 1.05f, d * 0.16f), new Vector3(1.0f, 0.02f, 0.8f));
            k.mb.Cylinder(WM.Metal, new Vector3(ux - 2.1f, h + 0.2f, d * 0.24f), 1.1f, 0.09f, 0.09f, 8, true);
            k.mb.Cylinder(WM.Metal, new Vector3(ux + 1.9f, h + 0.2f, -d * 0.1f), 0.8f, 0.14f, 0.14f, 10, true);
            k.mb.Cylinder(WM.Metal, new Vector3(ux + 1.9f, h + 1.0f, -d * 0.1f), 0.12f, 0.24f, 0.05f, 10, true);
            Downspout(k, s, new Vector3(x + 0.05f, 0, z - 0.35f), h, Vector3.right);
            // awnings over the display windows
            if (s.style == BuildingStyle.Shop && !s.porch && !s.noAwning && s.lights)
            {
                int v = s.Seed % 3; var am = s.awning ?? (v == 0 ? WM.AwningRed : v == 1 ? WM.AwningGreen : WM.AwningBlue);
                foreach (var op in s.front) if (!op.door && op.width >= 2f && !op.boarded && op.glass) Awning(k, am, op.center, op.width + 0.3f, Mathf.Max(op.top + 0.28f, 2.72f), -z);
            }
        }

        static void Awning(Kit k, Material m, float cx, float w, float y, float z)
        {
            float outD = 1.05f, drop = 0.5f, l = cx - w * 0.5f, r = cx + w * 0.5f;
            Vector3 a = new Vector3(l, y - drop, z - outD), b = new Vector3(r, y - drop, z - outD), c = new Vector3(r, y, z), d = new Vector3(l, y, z);
            float sl = Vector3.Distance(a, d);
            k.mb.Quad(m, a, b, c, d, new Vector2(0, 0), new Vector2(w, 0), new Vector2(w, sl), new Vector2(0, sl), true);
            k.mb.Quad(m, a + Vector3.down * 0.2f, b + Vector3.down * 0.2f, b, a, new Vector2(0, 0), new Vector2(w, 0), new Vector2(w, 0.2f), new Vector2(0, 0.2f), true);
            foreach (var e in new[] { (a, d), (b, c) })
            {
                var low = new Vector3(e.Item1.x, e.Item1.y, z);
                k.mb.Triangle(m, e.Item1, low, e.Item2, true);
                Beam(k.detail, WM.Metal, e.Item1, low, 0.025f, 0.025f);
            }
            Beam(k.detail, WM.Metal, a, b, 0.03f, 0.03f);
        }

        /// <summary>Closed second storey of a main-street building: brick or siding with a row of sash windows.</summary>
        static void UpperStorey(Kit k, BuildingSpec s, float h)
        {
            float x = s.w * 0.5f + T * 0.5f, z = s.d * 0.5f + T * 0.5f, H = s.upper;
            void Side(Vector3 o, Vector3 n, float len) => Face(k.mb, s.outer, o, Vector3.Cross(n, Up), Up, -len * 0.5f, len * 0.5f, h - 0.2f, h + H, o.x * 0.37f + o.z * 0.61f);
            Side(new Vector3(0, 0, -z), Vector3.back, x * 2f); Side(new Vector3(0, 0, z), Vector3.forward, x * 2f);
            Side(new Vector3(-x, 0, 0), Vector3.left, z * 2f); Side(new Vector3(x, 0, 0), Vector3.right, z * 2f);
            foreach (float ex in new[] { -1f, 1f }) foreach (float ez in new[] { -1f, 1f })
                    k.mb.Box(Masonry(s.outer) ? s.outer : s.trim, new Vector3(ex * (x - 0.15f), h + H * 0.5f, ez * (z - 0.15f)), new Vector3(0.42f, H, 0.42f));
            float y0 = h + Mathf.Max(1.35f, H - 2.1f), y1 = h + H - 0.35f;
            int n2 = Mathf.Max(2, Mathf.RoundToInt(s.w / 2.6f));
            for (int i = 0; i < n2; i++) FakeWindow(k, s, new Vector3((i + 0.5f - n2 * 0.5f) * (s.w / n2), (y0 + y1) * 0.5f, -z), Vector3.back, 1.05f, y1 - y0, i);
            int ns = Mathf.Max(2, Mathf.RoundToInt(s.d / 3.6f));
            for (int i = 0; i < ns; i++) foreach (float e in new[] { -1f, 1f }) FakeWindow(k, s, new Vector3(e * x, (y0 + y1) * 0.5f, (i + 0.5f - ns * 0.5f) * (s.d / ns)), Vector3.right * e, 0.95f, y1 - y0, i + 3);
        }

        /// <summary>Sash window on a closed volume (upper storeys, dormers): dark reflective glass, curtains, frame and sill.</summary>
        static void FakeWindow(Kit k, BuildingSpec s, Vector3 c, Vector3 n, float w, float h, int v)
        {
            var q = Q(n); Vector3 r = Vector3.Cross(n, Up); bool ms = Masonry(s.outer);
            var fr = ms ? WM.Curb : s.trim;
            k.mb.Box(WM.WindowDark, c + n * 0.005f, new Vector3(w, h, 0.02f), q);
            if (!s.Abandoned) foreach (float e in new[] { -1f, 1f }) k.detail.Box((s.Seed + v) % 3 == 0 ? WM.CurtainRed : WM.Curtain, c + n * 0.016f + r * (e * w * 0.39f), new Vector3(w * 0.2f, h, 0.006f), q);
            foreach (float e in new[] { -1f, 1f })
            {
                k.mb.Box(s.trim, c + n * 0.03f + r * (e * (w * 0.5f - 0.025f)), new Vector3(0.05f, h, 0.05f), q);
                k.mb.Box(fr, c + n * 0.03f + r * (e * (w * 0.5f + 0.05f)), new Vector3(0.1f, h, 0.05f), q);
            }
            k.mb.Box(s.trim, c + n * 0.03f, new Vector3(w, 0.05f, 0.05f), q);
            k.mb.Box(s.trim, c + n * 0.028f, new Vector3(0.025f, h, 0.03f), q);
            k.mb.Box(fr, c + n * 0.045f + Up * (h * 0.5f + 0.09f), new Vector3(w + 0.3f, 0.18f, 0.09f), q);
            k.mb.Box(fr, c + n * 0.06f - Up * (h * 0.5f + 0.04f), new Vector3(w + 0.26f, 0.08f, 0.15f), q);
        }

        static void Gutter(Kit k, float x0, float x1, float y, float z, float dir)
        {
            float L = x1 - x0, c = (x0 + x1) * 0.5f;
            k.detail.Box(WM.Gutter, new Vector3(c, y - 0.05f, z + dir * 0.055f), new Vector3(L, 0.012f, 0.1f));
            k.detail.Box(WM.Gutter, new Vector3(c, y - 0.005f, z + dir * 0.105f), new Vector3(L, 0.1f, 0.012f));
            foreach (float e in new[] { x0, x1 }) k.detail.Box(WM.Gutter, new Vector3(e, y - 0.005f, z + dir * 0.055f), new Vector3(0.012f, 0.1f, 0.11f));
        }

        static void Downspout(Kit k, BuildingSpec s, Vector3 foot, float top, Vector3 n)
        {
            var m = WM.Gutter;
            k.detail.Box(m, foot + Up * (top * 0.5f), new Vector3(0.08f, top - 0.2f, 0.07f));
            k.detail.Box(m, foot + n * 0.1f + Up * 0.02f, new Vector3(0.09f + Mathf.Abs(n.x) * 0.18f, 0.07f, 0.09f + Mathf.Abs(n.z) * 0.18f));
            foreach (float y in new[] { 0.6f, top - 0.6f }) k.detail.Box(m, foot + Up * y, new Vector3(0.11f, 0.03f, 0.1f));
        }

        static void GableRoof(Kit k, BuildingSpec s, float h)
        {
            float w = s.w, d = s.d, rise = d * s.roofPitch, tan = rise / (d * 0.5f), lift = 0.14f, X = w * 0.5f + OhX, Z = d * 0.5f + Oh;
            float ye = h - Oh * tan + lift, yr = h + rise + lift;
            var edge = s.trim; var soffit = Rough(s.style) ? WM.Plank : WM.Trim;
            Slab(k.mb, s.roof, soffit, edge, new Vector3(-X, ye, -Z), new Vector3(X, ye, -Z), new Vector3(X, yr, 0), new Vector3(-X, yr, 0));
            Slab(k.mb, s.roof, soffit, edge, new Vector3(X, ye, Z), new Vector3(-X, ye, Z), new Vector3(-X, yr, 0), new Vector3(X, yr, 0));
            k.mb.Box(s.roof, new Vector3(0, yr + 0.005f, 0), new Vector3(X * 2f + 0.02f, 0.045f, 0.26f));
            foreach (float e in new[] { -1f, 1f })
            {
                // fascia, soffit return and gutter along the eaves
                k.mb.Box(edge, new Vector3(0, ye - 0.1f, e * (Z - 0.01f)), new Vector3(X * 2f, 0.19f, 0.03f));
                k.mb.Box(soffit, new Vector3(0, ye - 0.18f, e * (d * 0.5f + Oh * 0.5f + 0.03f)), new Vector3(X * 2f - 0.04f, 0.02f, Oh - 0.05f));
                if (!Rough(s.style)) Gutter(k, -X, X, ye - 0.03f, e * Z, e);
                // rake boards on the gable ends
                foreach (float ez in new[] { -1f, 1f })
                    Beam(k.mb, edge, new Vector3(e * (X - 0.012f), ye - 0.09f, ez * Z), new Vector3(e * (X - 0.012f), yr - 0.09f, 0f), 0.035f, 0.2f);
                // gable wall, continuing the courses of the wall below
                float gx = e * (w * 0.5f + T * 0.5f), hz = d * 0.5f + T * 0.5f;
                Vector3 n = Vector3.right * e;
                Face(k.mb, s.outer, new Vector3(gx, 0, 0), Vector3.Cross(n, Up), Up, -hz, hz, h - 0.2f, h - 0.02f);
                Gable(k.mb, s.outer, new Vector3(gx, h - 0.02f, -hz), new Vector3(gx, h - 0.02f, hz), new Vector3(gx, h + rise + 0.05f, 0), n);
                if (!Rough(s.style) || s.outer == WM.Log)
                {
                    k.mb.Box(edge, new Vector3(gx + e * 0.02f, h - 0.1f, 0), new Vector3(0.05f, 0.16f, d + T));                   // band at ceiling height
                    if (rise > 2f && s.style != BuildingStyle.Church) FakeWindow(k, s, new Vector3(gx, h + rise * 0.38f, 0), n, 0.75f, Mathf.Min(1.1f, rise * 0.4f), 1);
                    else
                    {
                        Vector3 c = new Vector3(gx + e * 0.02f, h + rise * 0.45f, 0);
                        k.mb.Box(edge, c, new Vector3(0.05f, 0.62f, 0.5f)); k.mb.Box(WM.WindowDark, c + n * 0.012f, new Vector3(0.05f, 0.5f, 0.38f));
                        for (int i = 0; i < 7; i++) k.detail.Box(edge, c + n * 0.035f + Up * (-0.21f + i * 0.07f), new Vector3(0.012f, 0.055f, 0.38f), Quaternion.Euler(0, 0, 30f * e));
                    }
                }
            }
            if (!Rough(s.style))
            {
                Downspout(k, s, new Vector3(w * 0.5f + T * 0.5f - 0.1f, 0, d * 0.5f + T * 0.5f + 0.05f), h - 0.1f, Vector3.forward);
                if (!s.porch) Downspout(k, s, new Vector3(-w * 0.5f - T * 0.5f + 0.1f, 0, -d * 0.5f - T * 0.5f - 0.05f), h - 0.1f, Vector3.back);
            }
            if ((s.style == BuildingStyle.House || s.outer == WM.Log) && !s.noChimney)
            {
                float side = s.Seed % 2 == 0 ? 1f : -1f, cx = side * w * 0.3f, cz = d * 0.14f, yb = h + rise * (1f - 0.28f) - 0.3f, yt = h + rise + 0.95f;
                var bm = s.outer == WM.Log ? WM.Stone : WM.BrickRed;
                k.mb.Box(bm, new Vector3(cx, (yb + yt) * 0.5f, cz), new Vector3(0.78f, yt - yb, 0.56f));
                k.mb.Box(bm, new Vector3(cx, yt - 0.12f, cz), new Vector3(0.88f, 0.14f, 0.66f));
                k.mb.Box(WM.ConcreteDark, new Vector3(cx, yt + 0.03f, cz), new Vector3(0.9f, 0.07f, 0.68f));
                foreach (float e in new[] { -1f, 1f }) k.mb.Cylinder(WM.ShinglesRed, new Vector3(cx + e * 0.18f, yt + 0.05f, cz), 0.32f, 0.11f, 0.09f, 9, true);
                k.mb.Box(WM.Metal, new Vector3(cx, yb + 0.33f, cz), new Vector3(0.84f, 0.1f, 0.62f));       // flashing
            }
            if (s.style == BuildingStyle.House && rise > 2.6f && s.Seed % 3 != 0 && !s.Abandoned)
            {
                if (w >= 14f) { Dormer(k, s, -w * 0.25f, h, rise, tan, lift); Dormer(k, s, w * 0.25f, h, rise, tan, lift); }
                else Dormer(k, s, s.Seed % 3 == 1 ? 0f : (s.Seed % 2 == 0 ? -1f : 1f) * w * 0.2f, h, rise, tan, lift);
            }
        }

        static void Dormer(Kit k, BuildingSpec s, float cx, float h, float rise, float tan, float lift)
        {
            float W = 1.5f, zf = -s.d * 0.5f + 1.0f, yf = h + lift + (s.d * 0.5f + zf) * tan;     // roof surface under the dormer's face
            float H = Mathf.Min(1.25f, rise - 1.0f * tan - 0.75f); if (H < 0.7f) return;
            float zb = Mathf.Min(-0.05f, zf + H / tan), gr = 0.55f, zr = Mathf.Min(-0.02f, zf + (H + gr) / tan);
            k.mb.Box(s.outer, new Vector3(cx, yf + H * 0.5f - 0.1f, (zf + zb) * 0.5f), new Vector3(W, H + 0.2f, zb - zf));
            float y = yf + H, x = W * 0.5f + 0.16f, z0 = zf - 0.2f;
            Gable(k.mb, s.outer, new Vector3(cx - W * 0.5f, y, zf), new Vector3(cx + W * 0.5f, y, zf), new Vector3(cx, y + gr, zf), Vector3.back);
            Vector3 lF = new Vector3(cx - x, y - 0.06f, z0), rF = new Vector3(cx + x, y - 0.06f, z0), tF = new Vector3(cx, y + gr + 0.07f, z0);
            Vector3 lB = new Vector3(cx - x, y - 0.06f, zb + 0.1f), rB = new Vector3(cx + x, y - 0.06f, zb + 0.1f), tB = new Vector3(cx, y + gr + 0.07f, zr + 0.05f);
            Slab(k.mb, s.roof, WM.Trim, s.trim, lB, lF, tF, tB, 0.06f); Slab(k.mb, s.roof, WM.Trim, s.trim, rF, rB, tB, tF, 0.06f);
            Beam(k.mb, s.trim, lF + Vector3.down * 0.05f, tF + Vector3.down * 0.05f, 0.03f, 0.12f); Beam(k.mb, s.trim, rF + Vector3.down * 0.05f, tF + Vector3.down * 0.05f, 0.03f, 0.12f);
            foreach (float e in new[] { -1f, 1f }) k.mb.Box(s.trim, new Vector3(cx + e * (W * 0.5f - 0.03f), yf + H * 0.5f, zf - 0.012f), new Vector3(0.09f, H, 0.04f));
            FakeWindow(k, s, new Vector3(cx, yf + H * 0.5f + 0.06f, zf), Vector3.back, 0.85f, H - 0.32f, 2);
        }

        static void ShedRoof(Kit k, BuildingSpec s, float h)
        {
            float w = s.w, d = s.d, rise = d * 0.18f, tan = rise / (d + Oh * 2f), X = w * 0.5f + OhX, Z = d * 0.5f + Oh, lift = 0.12f;
            // high side towards the street (−Z), as before
            float yl = h + lift, yh = h + rise + lift;
            Slab(k.mb, s.roof, WM.MetalRoof, WM.Metal, new Vector3(X, yl, Z), new Vector3(-X, yl, Z), new Vector3(-X, yh, -Z), new Vector3(X, yh, -Z));
            float hz = d * 0.5f + T * 0.5f, yf = h + (Z + hz) * tan, yb = h + (Z - hz) * tan;
            foreach (float e in new[] { -1f, 1f })
            {
                float gx = e * (w * 0.5f + T * 0.5f); Vector3 n = Vector3.right * e;
                Gable(k.mb, s.outer, new Vector3(gx, h - 0.2f, -hz), new Vector3(gx, h - 0.2f, hz), new Vector3(gx, yf + 0.06f, -hz), n);
                Gable(k.mb, s.outer, new Vector3(gx, h - 0.2f, hz), new Vector3(gx, yb + 0.06f, hz), new Vector3(gx, yf + 0.06f, -hz), n);
                Beam(k.mb, WM.Metal, new Vector3(e * X, yl - 0.08f, Z), new Vector3(e * X, yh - 0.08f, -Z), 0.03f, 0.16f);
            }
            Face(k.mb, s.outer, new Vector3(0, 0, -hz), Vector3.right, Up, -w * 0.5f - T * 0.5f, w * 0.5f + T * 0.5f, h - 0.2f, yf + 0.06f);
            Face(k.mb, s.outer, new Vector3(0, 0, hz), Vector3.left, Up, -w * 0.5f - T * 0.5f, w * 0.5f + T * 0.5f, h - 0.2f, yb + 0.06f);
            k.mb.Box(WM.Metal, new Vector3(0, yh - 0.09f, -Z), new Vector3(X * 2f, 0.18f, 0.03f));
            Gutter(k, -X, X, yl - 0.05f, Z, 1f);
            Downspout(k, s, new Vector3(w * 0.5f + T * 0.5f - 0.1f, 0, hz + 0.05f), h, Vector3.forward);
        }

        static void GambrelRoof(Kit k, BuildingSpec s, float h)
        {
            float w = s.w, d = s.d, hd = d * 0.5f, X = w * 0.5f + 0.4f;
            Vector2 e0 = new Vector2(-hd - 0.35f, h - 0.1f), e1 = new Vector2(-hd * 0.55f, h + d * 0.32f), e2 = new Vector2(0f, h + d * 0.45f);   // (z, y)
            const float lift = 0.14f;
            Vector3 P(float x, Vector2 p, float side) => new Vector3(x, p.y + lift, p.x * side);
            foreach (float sd in new[] { 1f, -1f })
            {
                float l = -X * sd, r = X * sd;
                Slab(k.mb, s.roof, WM.Plank, s.trim, P(l, e0, sd), P(r, e0, sd), P(r, e1, sd), P(l, e1, sd));
                Slab(k.mb, s.roof, WM.Plank, s.trim, P(l, e1, sd), P(r, e1, sd), P(r, e2, sd), P(l, e2, sd));
                k.mb.Box(s.trim, new Vector3(0, e0.y + 0.03f, e0.x * sd), new Vector3(X * 2f, 0.18f, 0.03f));
            }
            k.mb.Box(WM.Metal, new Vector3(0, e2.y + lift + 0.01f, 0), new Vector3(X * 2f, 0.05f, 0.4f));
            foreach (float e in new[] { -1f, 1f })
            {
                float gx = e * (w * 0.5f + T * 0.5f), hz = hd + T * 0.5f; Vector3 n = Vector3.right * e;
                Face(k.mb, s.outer, new Vector3(gx, 0, 0), Vector3.Cross(n, Up), Up, -hz, hz, h - 0.2f, h + 0.2f);
                Vector3 a = new Vector3(gx, h + 0.2f, -hz), b = new Vector3(gx, h + 0.2f, hz);
                Vector3 p1 = new Vector3(gx, e1.y + 0.05f, e1.x), p2 = new Vector3(gx, e2.y + 0.05f, 0), p3 = new Vector3(gx, e1.y + 0.05f, -e1.x);
                Gable(k.mb, s.outer, a, b, p1, n); Gable(k.mb, s.outer, p1, b, p3, n); Gable(k.mb, s.outer, p1, p3, p2, n);
                foreach (float sd in new[] { 1f, -1f })
                {
                    Beam(k.mb, s.trim, P(e * X, e0, sd) - Up * 0.09f, P(e * X, e1, sd) - Up * 0.09f, 0.035f, 0.22f);
                    Beam(k.mb, s.trim, P(e * X, e1, sd) - Up * 0.09f, P(e * X, e2, sd) - Up * 0.09f, 0.035f, 0.22f);
                }
                // hayloft door with its white frame and cross
                float ly = h + d * 0.17f; Vector3 c = new Vector3(gx + e * 0.03f, ly, 0);
                k.mb.Box(s.outer, c, new Vector3(0.05f, 1.7f, 1.5f));
                foreach (float o in new[] { -1f, 1f })
                {
                    k.mb.Box(s.trim, c + n * 0.03f + new Vector3(0, 0, o * 0.75f), new Vector3(0.04f, 1.8f, 0.13f));
                    k.mb.Box(s.trim, c + n * 0.03f + Up * (o * 0.85f), new Vector3(0.04f, 0.13f, 1.6f));
                    Beam(k.mb, s.trim, c + n * 0.032f + new Vector3(0, -0.82f, -0.7f * o), c + n * 0.032f + new Vector3(0, 0.82f, 0.7f * o), 0.03f, 0.11f);
                }
                // hoist beam over it
                k.mb.Box(WM.Plank, new Vector3(gx + e * 0.5f, e1.y + 0.45f, 0), new Vector3(1.1f, 0.18f, 0.16f));
            }
            // cupola with a weather vane
            {
                float y = e2.y + 0.05f;
                k.mb.Box(WM.BoardWhite, new Vector3(0, y + 0.55f, 0), new Vector3(1.3f, 1.3f, 1.3f));
                foreach (float e in new[] { -1f, 1f })
                {
                    for (int i = 0; i < 6; i++)
                    {
                        k.detail.Box(WM.Trim, new Vector3(e * 0.66f, y + 0.42f + i * 0.11f, 0), new Vector3(0.03f, 0.08f, 0.8f), Quaternion.Euler(0, 0, 30f * e));
                        k.detail.Box(WM.Trim, new Vector3(0, y + 0.42f + i * 0.11f, e * 0.66f), new Vector3(0.8f, 0.08f, 0.03f), Quaternion.Euler(-30f * e, 0, 0));
                    }
                }
                k.mb.Cylinder(s.roof, new Vector3(0, y + 1.2f, 0), 0.75f, 1.12f, 0.03f, 4, true, Quaternion.Euler(0, 45f, 0));
                k.mb.Cylinder(WM.Black, new Vector3(0, y + 1.9f, 0), 0.9f, 0.015f, 0.012f, 6, true);
                k.mb.Box(WM.Black, new Vector3(0, y + 2.45f, 0), new Vector3(0.7f, 0.03f, 0.02f), Quaternion.Euler(0, 35f, 0));
                k.mb.Box(WM.Black, new Vector3(0, y + 2.62f, 0), new Vector3(0.36f, 0.2f, 0.015f), Quaternion.Euler(0, 35f, 0));
            }
        }
    }
}
