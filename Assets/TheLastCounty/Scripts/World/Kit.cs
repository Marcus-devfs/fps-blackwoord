using System.Collections.Generic;
using UnityEngine;

namespace TheLastCounty
{
    /// <summary>Marks the surface type of a collider (used for footsteps and impacts).</summary>
    public class SurfaceTag : MonoBehaviour
    {
        public Surface surface = Surface.Concrete;
        public static Surface Of(Collider c)
        {
            if (c == null) return Surface.Dirt;
            if (c is TerrainCollider) return Surface.Grass;
            var t = c.GetComponent<SurfaceTag>();
            if (t == null) t = c.GetComponentInParent<SurfaceTag>();
            return t != null ? t.surface : Surface.Concrete;
        }
    }

    /// <summary>
    /// Geometry + collider accumulator for one static structure. All boxes are merged into a
    /// single multi-material mesh; colliders are kept as simple boxes.
    /// </summary>
    public class Kit
    {
        public readonly MeshBuilder mb = new MeshBuilder();
        public readonly Transform root;
        readonly Transform colRoot;
        public Surface surface = Surface.Concrete;

        public Kit(string name, Transform parent, Vector3 pos, float yRot)
        {
            root = new GameObject(name).transform;
            root.SetParent(parent, false);
            root.position = pos;
            root.rotation = Quaternion.Euler(0, yRot, 0);
            colRoot = root.NewChild("Colliders");
        }

        public void Box(Material m, Vector3 c, Vector3 s, bool collide = true, float yRot = 0f, float xRot = 0f, float zRot = 0f)
        {
            var q = Quaternion.Euler(xRot, yRot, zRot);
            mb.Box(m, c, s, q);
            if (collide) Collider(c, s, q);
        }

        public BoxCollider Collider(Vector3 c, Vector3 s, Quaternion q, Surface? surf = null)
        {
            var go = new GameObject("col");
            go.transform.SetParent(colRoot, false);
            go.transform.localPosition = c;
            go.transform.localRotation = q;
            var bc = go.AddComponent<BoxCollider>();
            bc.size = s;
            var st = go.AddComponent<SurfaceTag>();
            st.surface = surf ?? surface;
            return bc;
        }

        public void Cyl(Material m, Vector3 bottom, float h, float r, bool collide = true, int seg = 10, float rTop = -1f)
        {
            mb.Cylinder(m, bottom, h, r, rTop < 0 ? r : rTop, seg, true);
            if (collide)
            {
                var go = new GameObject("col");
                go.transform.SetParent(colRoot, false);
                go.transform.localPosition = bottom + Vector3.up * h * 0.5f;
                var cc = go.AddComponent<CapsuleCollider>();
                cc.radius = r; cc.height = Mathf.Max(h, r * 2f);
                go.AddComponent<SurfaceTag>().surface = surface;
            }
        }

        public Vector3 World(Vector3 local) => root.TransformPoint(local);

        public GameObject Finish(bool shadows = true)
        {
            return mb.BuildObject(root.name + "_mesh", root, shadows);
        }
    }

    public enum RoofType { Gable, Flat, Gambrel, Shed }

    public class Opening
    {
        public float center, width, bottom, top; public bool door; public bool glass = true; public bool boarded; public bool locked; public string keyId; public string lockedMsg;
        public bool doubleDoor;
        public static Opening Door(float c, float w = 1.3f, float h = 2.25f) => new Opening { center = c, width = w, bottom = 0f, top = h, door = true };
        public static Opening Window(float c, float w = 1.2f, float b = 0.95f, float t = 2.1f) => new Opening { center = c, width = w, bottom = b, top = t };
        public static Opening Hole(float c, float w, float h) => new Opening { center = c, width = w, bottom = 0f, top = h, glass = false };
    }

    public class BuildingSpec
    {
        public string name; public Vector2 pos; public float yRot; public float w = 10, d = 8, h = 3f;
        public Material outer, inner, floor, roof, trim, ceiling, foundation;
        public RoofType roofType = RoofType.Gable;
        public float roofPitch = 0.35f;
        public List<Opening> front = new List<Opening>(), back = new List<Opening>(), left = new List<Opening>(), right = new List<Opening>();
        public bool porch; public float porchDepth = 2.4f;
        public Surface floorSurface = Surface.Wood;
        public bool lights = true; public Color lightColor = new Color(1f, 0.78f, 0.5f); public float lightIntensity = 2.2f; public bool flicker;
        public bool brokenGlass;
        /// <summary>Ceiling fixtures: 0 = automatic (one per ~45 m²). fluorescent = office tube fixtures instead of a bare bulb.</summary>
        public int lightCount; public bool fluorescent;
        public float floorOffset = 0.25f;
    }

    public static class BuildingBuilder
    {
        public const float T = 0.22f;
        public static Material Glass;

        public static Kit Build(BuildingSpec s, Transform parent, List<DoorInteractable> doorsOut = null)
        {
            float ground = WorldMap.GroundHeight(s.pos.x, s.pos.y);
            var k = new Kit(s.name, parent, new Vector3(s.pos.x, ground + s.floorOffset, s.pos.y), s.yRot);
            if (Vegetation.I != null)
            {
                float r = Mathf.Max(s.w, s.d) * 0.5f + (s.porch ? s.porchDepth + 1f : 1f);
                Vegetation.I.NoVegetation.Add(new Rect(s.pos.x - r, s.pos.y - r, r * 2f, r * 2f));
            }
            float w = s.w, d = s.d, h = s.h;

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
            Wall(k, s, new Vector3(0, 0, -d * 0.5f), Vector3.right, w + T, s.front, Vector3.back, doorsOut);
            Wall(k, s, new Vector3(0, 0, d * 0.5f), Vector3.left, w + T, s.back, Vector3.forward, doorsOut);
            Wall(k, s, new Vector3(-w * 0.5f, 0, 0), Vector3.back, d - T, s.left, Vector3.left, doorsOut);
            Wall(k, s, new Vector3(w * 0.5f, 0, 0), Vector3.forward, d - T, s.right, Vector3.right, doorsOut);

            // roof
            Roof(k, s);

            // porch
            if (s.porch)
            {
                k.surface = Surface.Wood;
                float pd = s.porchDepth;
                k.Box(s.floor, new Vector3(0, -0.12f, -d * 0.5f - pd * 0.5f), new Vector3(w, 0.24f, pd));
                k.Box(s.trim, new Vector3(0, -0.45f, -d * 0.5f - pd - 0.35f), new Vector3(2.2f, 0.2f, 0.7f));
                for (int i = 0; i < 4; i++)
                {
                    float x = Mathf.Lerp(-w * 0.5f + 0.2f, w * 0.5f - 0.2f, i / 3f);
                    k.Box(s.trim, new Vector3(x, h * 0.5f, -d * 0.5f - pd + 0.15f), new Vector3(0.18f, h, 0.18f));
                }
                k.Box(s.roof, new Vector3(0, h + 0.05f, -d * 0.5f - pd * 0.5f), new Vector3(w + 0.4f, 0.12f, pd + 0.5f), false, 0, -8f);
                // railing
                k.Box(s.trim, new Vector3(-w * 0.3f - 0.6f, 0.9f, -d * 0.5f - pd + 0.15f), new Vector3(w * 0.4f - 1f, 0.08f, 0.08f), true);
                k.Box(s.trim, new Vector3(w * 0.3f + 0.6f, 0.9f, -d * 0.5f - pd + 0.15f), new Vector3(w * 0.4f - 1f, 0.08f, 0.08f), true);
            }

            // light: one fixture per ~45 m² so big rooms are evenly lit instead of one dim bulb in the middle
            if (s.lights)
            {
                int count = s.lightCount > 0 ? s.lightCount : Mathf.Clamp(Mathf.RoundToInt(w * d / 45f), 1, 4);
                int nx = count >= 2 && w >= d ? 2 : 1, nz = Mathf.Max(1, Mathf.CeilToInt(count / (float)nx));
                if (count >= 2 && d > w) { nz = 2; nx = Mathf.Max(1, Mathf.CeilToInt(count / 2f)); }
                Material bulbMat = s.fluorescent ? Mats.Emissive(new Color(0.95f, 0.95f, 0.92f), s.lightColor * 2.2f) : Mats.Emissive(Color.white, s.lightColor * 3f);
                for (int ix = 0; ix < nx; ix++)
                    for (int iz = 0; iz < nz; iz++)
                    {
                        float lx = nx == 1 ? 0f : Mathf.Lerp(-w * 0.25f, w * 0.25f, ix);
                        float lz = nz == 1 ? 0f : Mathf.Lerp(-d * 0.25f, d * 0.25f, iz);
                        var lgo = new GameObject("RoomLight");
                        lgo.transform.SetParent(k.root, false);
                        lgo.transform.localPosition = new Vector3(lx, h - 0.4f, lz);
                        var l = lgo.AddComponent<Light>();
                        l.type = LightType.Point;
                        l.range = Mathf.Max(w / nx, d / nz) * 1.25f + 2f;
                        l.intensity = s.lightIntensity * 3.2f * (nx * nz > 1 ? 0.8f : 1f);   // inverse-square falloff (URP)
                        l.color = s.lightColor;
                        l.shadows = LightShadows.None;
                        if (s.flicker) lgo.AddComponent<LightFlicker>();
                        if (s.fluorescent)
                        {
                            k.Box(WM.White, new Vector3(lx, h - 0.03f, lz), new Vector3(0.62f, 0.05f, 1.22f), false);
                            k.Box(bulbMat, new Vector3(lx, h - 0.065f, lz), new Vector3(0.54f, 0.02f, 1.14f), false);
                        }
                        else Prim.Part(k.root, PrimitiveType.Sphere, new Vector3(lx, h - 0.25f, lz), Vector3.one * 0.18f, bulbMat, null, "bulb", false);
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
                dgo.AddComponent<RoomDaylight>().peak = 3.4f;
            }

            // interior acoustics
            var rz = new GameObject("Reverb").AddComponent<AudioReverbZone>();
            rz.transform.SetParent(k.root, false);
            rz.transform.localPosition = new Vector3(0, h * 0.5f, 0);
            rz.minDistance = Mathf.Min(w, d) * 0.4f; rz.maxDistance = Mathf.Max(w, d) * 0.7f;
            rz.reverbPreset = AudioReverbPreset.Room;

            return k;
        }

        static void Wall(Kit k, BuildingSpec s, Vector3 center, Vector3 along, float length, List<Opening> ops, Vector3 outward, List<DoorInteractable> doorsOut)
        {
            float h = s.h;
            ops.Sort((a, b) => a.center.CompareTo(b.center));
            float cursor = -length * 0.5f;
            Quaternion rot = Quaternion.LookRotation(outward, Vector3.up); // local z = outward, x = along (right-handed check below)
            // piece helper: s0..s1 along wall, y0..y1 height
            void Piece(float s0, float s1, float y0, float y1)
            {
                if (s1 - s0 < 0.01f || y1 - y0 < 0.01f) return;
                float sc = (s0 + s1) * 0.5f, yc = (y0 + y1) * 0.5f;
                Vector3 c = center + along * sc + Vector3.up * yc;
                Vector3 size = new Vector3(s1 - s0, y1 - y0, T * 0.5f);
                var q = Quaternion.LookRotation(outward, Vector3.up);
                k.mb.Box(s.outer, c + outward * T * 0.25f, size, q);
                k.mb.Box(s.inner, c - outward * T * 0.25f, size, q);
                k.Collider(c, new Vector3(s1 - s0, y1 - y0, T), q);
            }
            foreach (var op in ops)
            {
                float l = op.center - op.width * 0.5f, r = op.center + op.width * 0.5f;
                Piece(cursor, l, 0f, h);
                Piece(l, r, op.top, h);
                Piece(l, r, 0f, op.bottom);
                cursor = r;
                Vector3 oc = center + along * op.center;
                Trim(k, s, oc, along, outward, op);
                if (op.door) MakeDoor(k, s, oc, along, outward, op, doorsOut);
                else if (op.boarded) Boards(k, s, oc, along, outward, op);
                else if (op.glass && !s.brokenGlass) GlassPane(k, oc, along, outward, op);
                else if (op.glass && s.brokenGlass) BrokenPane(k, oc, along, outward, op);
            }
            Piece(cursor, length * 0.5f, 0f, h);
        }

        static void Trim(Kit k, BuildingSpec s, Vector3 oc, Vector3 along, Vector3 outward, Opening op)
        {
            var q = Quaternion.LookRotation(outward, Vector3.up);
            float tw = 0.09f; Vector3 off = outward * (T * 0.5f + 0.02f);
            float hh = op.top - op.bottom;
            k.mb.Box(s.trim, oc + off + along * (-op.width * 0.5f - tw * 0.5f) + Vector3.up * (op.bottom + hh * 0.5f), new Vector3(tw, hh + tw * 2, 0.06f), q);
            k.mb.Box(s.trim, oc + off + along * (op.width * 0.5f + tw * 0.5f) + Vector3.up * (op.bottom + hh * 0.5f), new Vector3(tw, hh + tw * 2, 0.06f), q);
            k.mb.Box(s.trim, oc + off + Vector3.up * (op.top + tw * 0.5f), new Vector3(op.width + tw * 2, tw, 0.06f), q);
            if (!op.door) k.mb.Box(s.trim, oc + off + Vector3.up * (op.bottom - 0.04f) + outward * 0.04f, new Vector3(op.width + tw * 2, 0.07f, 0.14f), q);
        }

        static void GlassPane(Kit k, Vector3 oc, Vector3 along, Vector3 outward, Opening op)
        {
            if (Glass == null) Glass = Mats.Transparent(new Color(0.55f, 0.62f, 0.62f, 0.22f), 0.95f);
            var q = Quaternion.LookRotation(outward, Vector3.up);
            float hh = op.top - op.bottom;
            Vector3 c = oc + Vector3.up * (op.bottom + hh * 0.5f);
            k.mb.Box(Glass, c, new Vector3(op.width, hh, 0.02f), q);
            k.mb.Box(Mats.Named("trim_dark") ?? Glass, c, new Vector3(0.05f, hh, 0.05f), q); // mullion
            k.mb.Box(Mats.Named("trim_dark") ?? Glass, c, new Vector3(op.width, 0.05f, 0.05f), q);
            k.Collider(c, new Vector3(op.width, hh, 0.06f), q, Surface.Metal);
        }

        static void BrokenPane(Kit k, Vector3 oc, Vector3 along, Vector3 outward, Opening op)
        {
            if (Glass == null) Glass = Mats.Transparent(new Color(0.55f, 0.62f, 0.62f, 0.22f), 0.95f);
            var q = Quaternion.LookRotation(outward, Vector3.up);
            float hh = op.top - op.bottom;
            // jagged shards remaining at the bottom
            Vector3 b = oc + Vector3.up * op.bottom;
            k.mb.Triangle(Glass, b - along * op.width * 0.5f, b + along * op.width * 0.1f, b - along * op.width * 0.3f + Vector3.up * hh * 0.45f);
            k.mb.Triangle(Glass, b + along * op.width * 0.15f, b + along * op.width * 0.5f, b + along * op.width * 0.45f + Vector3.up * hh * 0.3f);
            k.Collider(oc + Vector3.up * (op.bottom + hh * 0.5f), new Vector3(op.width, hh, 0.06f), q, Surface.Metal);
        }

        static void Boards(Kit k, BuildingSpec s, Vector3 oc, Vector3 along, Vector3 outward, Opening op)
        {
            var q = Quaternion.LookRotation(outward, Vector3.up);
            float hh = op.top - op.bottom;
            Vector3 c = oc + Vector3.up * (op.bottom + hh * 0.5f) + outward * (T * 0.5f + 0.05f);
            var plank = Mats.Named("plank") ?? s.trim;
            for (int i = 0; i < 3; i++)
            {
                float ang = (i == 1 ? -1f : 1f) * (12f + i * 7f);
                k.mb.Box(plank, c + Vector3.up * (i - 1) * hh * 0.3f, new Vector3(op.width + 0.3f, 0.18f, 0.04f), q * Quaternion.Euler(0, 0, ang));
            }
            k.Collider(oc + Vector3.up * (op.bottom + hh * 0.5f), new Vector3(op.width, hh, T), q);
        }

        static void MakeDoor(Kit k, BuildingSpec s, Vector3 oc, Vector3 along, Vector3 outward, Opening op, List<DoorInteractable> doorsOut)
        {
            int panels = op.doubleDoor ? 2 : 1;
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
                var doorMat = Mats.Named("door") ?? s.trim;
                mb.Box(doorMat, Vector3.zero, new Vector3(pw - 0.04f, op.top - 0.03f, 0.06f));
                mb.Box(doorMat, new Vector3(0, op.top * 0.15f, 0.035f), new Vector3(pw * 0.7f, op.top * 0.3f, 0.02f));
                mb.Box(doorMat, new Vector3(0, -op.top * 0.2f, 0.035f), new Vector3(pw * 0.7f, op.top * 0.3f, 0.02f));
                var knob = Mats.Named("brass") ?? doorMat;
                float kx = alongLocal.x * (-hingeSide) * (pw * 0.5f - 0.12f);
                mb.Sphere(knob, new Vector3(kx, -0.05f, 0.07f), Vector3.one * 0.04f, 8, 6);
                mb.Sphere(knob, new Vector3(kx, -0.05f, -0.07f), Vector3.one * 0.04f, 8, 6);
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

        static void Roof(Kit k, BuildingSpec s)
        {
            float w = s.w, d = s.d, h = s.h + 0.2f;
            float oh = 0.5f;
            var roof = s.roof;
            var face = s.outer;
            switch (s.roofType)
            {
                case RoofType.Flat:
                    k.Box(roof, new Vector3(0, h + 0.1f, 0), new Vector3(w + 0.3f, 0.2f, d + 0.3f), false);
                    k.Box(s.outer, new Vector3(0, h + 0.5f, -d * 0.5f), new Vector3(w + 0.3f, 0.8f, 0.25f), false);
                    k.Box(s.outer, new Vector3(0, h + 0.5f, d * 0.5f), new Vector3(w + 0.3f, 0.8f, 0.25f), false);
                    k.Box(s.outer, new Vector3(-w * 0.5f, h + 0.5f, 0), new Vector3(0.25f, 0.8f, d + 0.3f), false);
                    k.Box(s.outer, new Vector3(w * 0.5f, h + 0.5f, 0), new Vector3(0.25f, 0.8f, d + 0.3f), false);
                    k.Box(s.trim, new Vector3(0, h + 0.95f, -d * 0.5f - 0.05f), new Vector3(w + 0.45f, 0.12f, 0.35f), false);
                    break;
                case RoofType.Shed:
                    {
                        float rise = d * 0.18f;
                        float len = Mathf.Sqrt((d + oh * 2) * (d + oh * 2) + rise * rise);
                        float ang = Mathf.Atan2(rise, d + oh * 2) * Mathf.Rad2Deg;
                        k.Box(roof, new Vector3(0, h + rise * 0.5f, 0), new Vector3(w + oh * 2, 0.14f, len), false, 0, ang);
                        k.mb.Triangle(face, new Vector3(-w * 0.5f, h, -d * 0.5f), new Vector3(-w * 0.5f, h, d * 0.5f), new Vector3(-w * 0.5f, h + rise * (d / (d + oh * 2)), -d * 0.5f));
                        k.mb.Triangle(face, new Vector3(w * 0.5f, h, -d * 0.5f), new Vector3(w * 0.5f, h, d * 0.5f), new Vector3(w * 0.5f, h + rise * (d / (d + oh * 2)), -d * 0.5f));
                    }
                    break;
                case RoofType.Gable:
                    {
                        float rise = d * s.roofPitch;
                        float run = d * 0.5f + oh;
                        float len = Mathf.Sqrt(run * run + (rise * run / (d * 0.5f)) * (rise * run / (d * 0.5f)));
                        float ang = Mathf.Atan2(rise, d * 0.5f) * Mathf.Rad2Deg;
                        Vector3 cf = new Vector3(0, h + rise - (run * 0.5f) * Mathf.Tan(ang * Mathf.Deg2Rad), -(run * 0.5f));
                        k.Box(roof, cf + Vector3.up * 0.08f, new Vector3(w + oh * 2, 0.16f, len), false, 0, -ang);
                        Vector3 cb = new Vector3(0, cf.y, run * 0.5f);
                        k.Box(roof, cb + Vector3.up * 0.08f, new Vector3(w + oh * 2, 0.16f, len), false, 0, ang);
                        k.Box(s.trim, new Vector3(0, h + rise + 0.12f, 0), new Vector3(w + oh * 2, 0.14f, 0.3f), false);
                        k.mb.Triangle(face, new Vector3(-w * 0.5f - 0.01f, h, -d * 0.5f), new Vector3(-w * 0.5f - 0.01f, h, d * 0.5f), new Vector3(-w * 0.5f - 0.01f, h + rise, 0));
                        k.mb.Triangle(face, new Vector3(w * 0.5f + 0.01f, h, d * 0.5f), new Vector3(w * 0.5f + 0.01f, h, -d * 0.5f), new Vector3(w * 0.5f + 0.01f, h + rise, 0));
                    }
                    break;
                case RoofType.Gambrel:
                    {
                        // lower steep part and upper shallow part, ridge along x
                        float hd = d * 0.5f;
                        Vector3 e0 = new Vector3(0, h, -hd - 0.3f), e1 = new Vector3(0, h + d * 0.32f, -hd * 0.55f), e2 = new Vector3(0, h + d * 0.45f, 0);
                        GambrelSlab(k, roof, w + 0.8f, e0, e1);
                        GambrelSlab(k, roof, w + 0.8f, e1, e2);
                        GambrelSlab(k, roof, w + 0.8f, Mirror(e0), Mirror(e1));
                        GambrelSlab(k, roof, w + 0.8f, Mirror(e1), Mirror(e2));
                        foreach (float side in new[] { -1f, 1f })
                        {
                            float x = side * (w * 0.5f + 0.01f);
                            Vector3 a = new Vector3(x, h, -hd), b = new Vector3(x, h, hd);
                            Vector3 p1 = new Vector3(x, e1.y, e1.z), p2 = new Vector3(x, e2.y, 0), p3 = new Vector3(x, e1.y, -e1.z);
                            k.mb.Triangle(face, a, b, p1); k.mb.Triangle(face, p1, b, p3); k.mb.Triangle(face, p1, p3, p2);
                        }
                    }
                    break;
            }
        }

        static Vector3 Mirror(Vector3 v) => new Vector3(v.x, v.y, -v.z);

        static void GambrelSlab(Kit k, Material m, float width, Vector3 a, Vector3 b)
        {
            Vector3 mid = (a + b) * 0.5f;
            Vector3 dir = b - a;
            float len = dir.magnitude;
            var q = Quaternion.LookRotation(dir.normalized, Vector3.up - Vector3.Project(Vector3.up, dir.normalized));
            k.mb.Box(m, mid, new Vector3(width, 0.16f, len + 0.1f), q);
        }
    }

    /// <summary>Simple random flicker for broken lights.</summary>
    /// <summary>Scales an interior fill light with daylight (window bounce), checked a few times per second.</summary>
    public class RoomDaylight : MonoBehaviour
    {
        public float peak = 1.7f;
        Light l; float t;
        void Awake() { l = GetComponent<Light>(); }
        void Update()
        {
            t -= Time.unscaledDeltaTime;
            if (t > 0f || l == null) return;
            t = 0.5f + Random.value * 0.2f;
            float day = DayNight.I != null ? 1f - DayNight.I.Night01 : 1f;
            l.intensity = peak * day;
            l.enabled = day > 0.02f;
        }
    }

    public class LightFlicker : MonoBehaviour
    {
        Light l; float baseI; float t; public float strength = 0.7f;
        void Awake() { l = GetComponent<Light>(); baseI = l != null ? l.intensity : 1f; }
        void Update()
        {
            if (l == null) return;
            t -= Time.deltaTime;
            if (t <= 0f)
            {
                t = Random.Range(0.03f, 0.25f);
                l.intensity = Random.value < 0.15f ? baseI * (1f - strength) : baseI * Random.Range(0.85f, 1.05f);
            }
        }
    }
}
