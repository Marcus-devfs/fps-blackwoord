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
        /// <summary>Small geometry (mouldings, balusters, curtains, muntins): its own mesh, culled at a distance and without shadows.</summary>
        public readonly MeshBuilder detail = new MeshBuilder();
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
            if (!detail.IsEmpty)
            {
                var d = detail.BuildObject(root.name + "_detail", root, false);
                var lod = d.AddComponent<LODGroup>();
                lod.SetLODs(new[] { new LOD(0.06f, new Renderer[] { d.GetComponent<Renderer>() }) });
                lod.RecalculateBounds();
            }
            return mb.BuildObject(root.name + "_mesh", root, shadows, true);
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
        // Etapa 2: architecture
        public BuildingStyle style = BuildingStyle.Auto;
        /// <summary>Height of a closed upper storey (facade only) above a flat-roofed shop; 0 = none.</summary>
        public float upper;
        /// <summary>Height of a flat roof's street-front parapet (false front); 0 = standard.</summary>
        public float parapet;
        public Material door, awning;
        public bool noAwning, noChimney;
        /// <summary>Stable variation seed (door colour, shutters, curtains, dormers): from the position, so every visit is the same.</summary>
        public int Seed => Mathf.Abs((int)(pos.x * 7.3f) * 31 + (int)(pos.y * 5.1f) * 17 + (int)w);
        public bool Abandoned => brokenGlass || (!lights && roofType == RoofType.Gable);
    }

    public enum BuildingStyle { Auto, House, Shop, Office, Motel, Church, Barn, Rustic, Industrial }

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
