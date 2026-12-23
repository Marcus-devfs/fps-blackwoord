using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace TheLastCounty
{
    /// <summary>
    /// Accumulates geometry with multiple materials (sub-meshes) and produces a single mesh.
    /// UVs are expressed in meters so that tiled materials look consistent everywhere.
    /// </summary>
    public class MeshBuilder
    {
        public readonly List<Vector3> V = new List<Vector3>();
        public readonly List<Vector3> N = new List<Vector3>();
        public readonly List<Vector2> UV = new List<Vector2>();
        public readonly List<Color> C = new List<Color>();
        readonly List<List<int>> tris = new List<List<int>>();
        public readonly List<Material> Materials = new List<Material>();
        public Matrix4x4 Transform = Matrix4x4.identity;
        public Color VertexColor = Color.white;

        public int Mat(Material m)
        {
            int i = Materials.IndexOf(m);
            if (i >= 0) return i;
            Materials.Add(m); tris.Add(new List<int>());
            return Materials.Count - 1;
        }

        public bool IsEmpty => V.Count == 0;

        int AddVertex(Vector3 p, Vector3 n, Vector2 uv)
        {
            V.Add(Transform.MultiplyPoint3x4(p));
            N.Add(Transform.MultiplyVector(n).normalized);
            UV.Add(uv);
            C.Add(VertexColor);
            return V.Count - 1;
        }

        public void Tri(int sub, int a, int b, int c) { var t = tris[sub]; t.Add(a); t.Add(b); t.Add(c); }

        /// <summary>Quad with corners in counter-clockwise order seen from the front (a bottom-left, b bottom-right, c top-right, d top-left).</summary>
        public void Quad(Material m, Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector2 uva, Vector2 uvb, Vector2 uvc, Vector2 uvd, bool doubleSided = false)
        {
            int s = Mat(m);
            Vector3 n = Vector3.Cross(d - a, b - a).normalized;
            int i0 = AddVertex(a, n, uva), i1 = AddVertex(b, n, uvb), i2 = AddVertex(c, n, uvc), i3 = AddVertex(d, n, uvd);
            Tri(s, i0, i2, i1); Tri(s, i0, i3, i2);
            if (doubleSided)
            {
                int j0 = AddVertex(a, -n, uva), j1 = AddVertex(b, -n, uvb), j2 = AddVertex(c, -n, uvc), j3 = AddVertex(d, -n, uvd);
                Tri(s, j0, j1, j2); Tri(s, j0, j2, j3);
            }
        }

        /// <summary>Triangle (clockwise seen from the front) with planar meter UVs.</summary>
        public void Triangle(Material m, Vector3 a, Vector3 b, Vector3 c, bool doubleSided = true)
        {
            int s = Mat(m);
            Vector3 n = Vector3.Cross(b - a, c - a).normalized;
            Vector3 ux = (b - a).normalized, uy = Vector3.Cross(n, ux);
            Vector2 UVp(Vector3 p) => new Vector2(Vector3.Dot(p - a, ux), Vector3.Dot(p - a, uy));
            int i0 = AddVertex(a, n, UVp(a)), i1 = AddVertex(b, n, UVp(b)), i2 = AddVertex(c, n, UVp(c));
            Tri(s, i0, i1, i2);
            if (doubleSided)
            {
                int j0 = AddVertex(a, -n, UVp(a)), j1 = AddVertex(b, -n, UVp(b)), j2 = AddVertex(c, -n, UVp(c));
                Tri(s, j0, j2, j1);
            }
        }

        /// <summary>Single-sided triangle with explicit normal and UVs (the caller guarantees the winding).</summary>
        public void TriangleUV(Material m, Vector3 a, Vector3 b, Vector3 c, Vector3 n, Vector2 uva, Vector2 uvb, Vector2 uvc)
        {
            int s = Mat(m);
            int i0 = AddVertex(a, n, uva), i1 = AddVertex(b, n, uvb), i2 = AddVertex(c, n, uvc);
            Tri(s, i0, i1, i2);
        }

        /// <summary>Quad with UVs computed from its size in meters.</summary>
        public void QuadM(Material m, Vector3 a, Vector3 b, Vector3 c, Vector3 d, bool doubleSided = false, Vector2 uvOffset = default)
        {
            float w = Vector3.Distance(a, b), h = Vector3.Distance(a, d);
            Quad(m, a, b, c, d, uvOffset, uvOffset + new Vector2(w, 0), uvOffset + new Vector2(w, h), uvOffset + new Vector2(0, h), doubleSided);
        }

        public void Box(Material m, Vector3 center, Vector3 size) => Box(m, center, size, Quaternion.identity);

        public void Box(Material m, Vector3 center, Vector3 size, Quaternion rot, bool skipBottom = false, bool skipTop = false)
        {
            Vector3 h = size * 0.5f;
            Vector3 P(float x, float y, float z) => center + rot * new Vector3(x * h.x, y * h.y, z * h.z);
            // +Z
            Quad(m, P(1, -1, 1), P(-1, -1, 1), P(-1, 1, 1), P(1, 1, 1), new Vector2(0, 0), new Vector2(size.x, 0), new Vector2(size.x, size.y), new Vector2(0, size.y));
            // -Z
            Quad(m, P(-1, -1, -1), P(1, -1, -1), P(1, 1, -1), P(-1, 1, -1), new Vector2(0, 0), new Vector2(size.x, 0), new Vector2(size.x, size.y), new Vector2(0, size.y));
            // +X
            Quad(m, P(1, -1, -1), P(1, -1, 1), P(1, 1, 1), P(1, 1, -1), new Vector2(0, 0), new Vector2(size.z, 0), new Vector2(size.z, size.y), new Vector2(0, size.y));
            // -X
            Quad(m, P(-1, -1, 1), P(-1, -1, -1), P(-1, 1, -1), P(-1, 1, 1), new Vector2(0, 0), new Vector2(size.z, 0), new Vector2(size.z, size.y), new Vector2(0, size.y));
            if (!skipTop) Quad(m, P(-1, 1, -1), P(1, 1, -1), P(1, 1, 1), P(-1, 1, 1), new Vector2(0, 0), new Vector2(size.x, 0), new Vector2(size.x, size.z), new Vector2(0, size.z));
            if (!skipBottom) Quad(m, P(-1, -1, 1), P(1, -1, 1), P(1, -1, -1), P(-1, -1, -1), new Vector2(0, 0), new Vector2(size.x, 0), new Vector2(size.x, size.z), new Vector2(0, size.z));
        }

        public void Cylinder(Material m, Vector3 bottom, float height, float rBottom, float rTop, int seg = 10, bool caps = true, Quaternion? rotation = null)
        {
            Quaternion rot = rotation ?? Quaternion.identity;
            int s = Mat(m);
            float circ = 2f * Mathf.PI * Mathf.Max(rBottom, rTop);
            int start = V.Count;
            for (int i = 0; i <= seg; i++)
            {
                float a = i / (float)seg * Mathf.PI * 2f;
                Vector3 dir = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a));
                Vector3 n = rot * new Vector3(dir.x, (rBottom - rTop) / Mathf.Max(0.01f, height), dir.z).normalized;
                AddVertex(bottom + rot * (dir * rBottom), n, new Vector2(i / (float)seg * circ, 0));
                AddVertex(bottom + rot * (dir * rTop + Vector3.up * height), n, new Vector2(i / (float)seg * circ, height));
            }
            for (int i = 0; i < seg; i++)
            {
                int a = start + i * 2;
                Tri(s, a, a + 1, a + 3); Tri(s, a, a + 3, a + 2);
            }
            if (!caps) return;
            for (int cap = 0; cap < 2; cap++)
            {
                float r = cap == 0 ? rBottom : rTop;
                if (r <= 0.001f) continue;
                Vector3 n = rot * (cap == 0 ? Vector3.down : Vector3.up);
                Vector3 c = bottom + rot * (Vector3.up * (cap == 0 ? 0 : height));
                int ci = AddVertex(c, n, Vector2.zero);
                int first = V.Count;
                for (int i = 0; i <= seg; i++)
                {
                    float a = i / (float)seg * Mathf.PI * 2f;
                    Vector3 d = new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a)) * r;
                    AddVertex(c + rot * d, n, new Vector2(d.x, d.z));
                }
                for (int i = 0; i < seg; i++)
                {
                    if (cap == 0) Tri(s, ci, first + i, first + i + 1);
                    else Tri(s, ci, first + i + 1, first + i);
                }
            }
        }

        public void Sphere(Material m, Vector3 center, Vector3 radius, int lon = 12, int lat = 8, float noise = 0f, int seed = 0)
        {
            int s = Mat(m);
            int start = V.Count;
            for (int y = 0; y <= lat; y++)
            {
                float v = y / (float)lat;
                float phi = v * Mathf.PI;
                for (int x = 0; x <= lon; x++)
                {
                    float u = x / (float)lon;
                    float th = u * Mathf.PI * 2f;
                    Vector3 d = new Vector3(Mathf.Sin(phi) * Mathf.Cos(th), -Mathf.Cos(phi), Mathf.Sin(phi) * Mathf.Sin(th));
                    float k = 1f;
                    if (noise > 0f)
                    {
                        int xi = x % lon;
                        k += (Noise.Hash(xi, y, 0, seed) - 0.5f) * 2f * noise * Mathf.Sin(phi);
                    }
                    Vector3 p = Vector3.Scale(d * k, radius);
                    AddVertex(center + p, Vector3.Scale(d, new Vector3(1f / radius.x, 1f / radius.y, 1f / radius.z)).normalized,
                        new Vector2(u * radius.x * 6.28f, v * radius.y * 3.14f));
                }
            }
            for (int y = 0; y < lat; y++)
                for (int x = 0; x < lon; x++)
                {
                    int a = start + y * (lon + 1) + x, b = a + lon + 1;
                    Tri(s, a, b, a + 1); Tri(s, a + 1, b, b + 1);
                }
        }

        /// <summary>Copies another mesh (all sub-meshes) with the given material.</summary>
        public void AddMesh(Mesh mesh, Matrix4x4 m, Material mat)
        {
            int s = Mat(mat);
            var vs = mesh.vertices; var ns = mesh.normals; var uvs = mesh.uv;
            int start = V.Count;
            var full = Transform * m;
            for (int i = 0; i < vs.Length; i++)
            {
                V.Add(full.MultiplyPoint3x4(vs[i]));
                N.Add(full.MultiplyVector(ns.Length > i ? ns[i] : Vector3.up).normalized);
                UV.Add(uvs.Length > i ? uvs[i] : Vector2.zero);
                C.Add(VertexColor);
            }
            var idx = mesh.triangles;
            for (int i = 0; i < idx.Length; i += 3) Tri(s, start + idx[i], start + idx[i + 1], start + idx[i + 2]);
        }

        /// <summary>
        /// Smooth tube through rounded-rectangle sections along +Z (x = z position, y = centre height, z = half width,
        /// w = half height); exponent 2 is elliptical, higher is boxier. Used for gun stocks, receivers and fore-ends.
        /// </summary>
        public void Loft(Material m, Vector4[] sec, float exponent = 3f, int seg = 18, bool caps = true, float xCenter = 0f)
        {
            if (sec == null || sec.Length < 2) return;
            int s = Mat(m);
            float e = 2f / Mathf.Max(1f, exponent);
            var rings = new int[sec.Length][];
            for (int k = 0; k < sec.Length; k++)
            {
                rings[k] = new int[seg + 1];
                for (int j = 0; j <= seg; j++)
                {
                    float a = j / (float)seg * Mathf.PI * 2f, c = Mathf.Cos(a), sn = Mathf.Sin(a);
                    float x = Mathf.Sign(c) * Mathf.Pow(Mathf.Abs(c), e) * sec[k].z, y = Mathf.Sign(sn) * Mathf.Pow(Mathf.Abs(sn), e) * sec[k].w;
                    float nx = Mathf.Sign(x) * Mathf.Pow(Mathf.Abs(x) / Mathf.Max(1e-5f, sec[k].z), exponent - 1f) / Mathf.Max(1e-5f, sec[k].z);
                    float ny = Mathf.Sign(y) * Mathf.Pow(Mathf.Abs(y) / Mathf.Max(1e-5f, sec[k].w), exponent - 1f) / Mathf.Max(1e-5f, sec[k].w);
                    var n = new Vector3(nx, ny, 0f); if (n.sqrMagnitude < 1e-8f) n = new Vector3(c, sn, 0f);
                    rings[k][j] = AddVertex(new Vector3(xCenter + x, sec[k].y + y, sec[k].x), n.normalized, new Vector2(j / (float)seg, sec[k].x * 4f));
                }
            }
            void Face(int i0, int i1, int i2, Vector3 outward)
            {
                Vector3 a0 = V[i0], a1 = V[i1], a2 = V[i2];
                if (Vector3.Dot(Vector3.Cross(a1 - a0, a2 - a0), outward) >= 0f) Tri(s, i0, i1, i2); else Tri(s, i0, i2, i1);
            }
            for (int k = 0; k < sec.Length - 1; k++)
                for (int j = 0; j < seg; j++)
                {
                    int a = rings[k][j], b = rings[k][j + 1], c = rings[k + 1][j + 1], d = rings[k + 1][j];
                    Vector3 mid = (V[a] + V[b] + V[c] + V[d]) * 0.25f;
                    Vector3 ctr = Transform.MultiplyPoint3x4(new Vector3(xCenter, (sec[k].y + sec[k + 1].y) * 0.5f, (sec[k].x + sec[k + 1].x) * 0.5f));
                    Vector3 o = mid - ctr;
                    Face(a, b, c, o); Face(a, c, d, o);
                }
            if (!caps) return;
            for (int end = 0; end < 2; end++)
            {
                var sc = sec[end == 0 ? 0 : sec.Length - 1];
                Vector3 nrm = new Vector3(0, 0, end == 0 ? -1f : 1f);
                int ci = AddVertex(new Vector3(xCenter, sc.y, sc.x), nrm, new Vector2(0.5f, 0.5f));
                for (int j = 0; j < seg; j++)
                {
                    var src = rings[end == 0 ? 0 : sec.Length - 1];
                    // flat-shaded cap: duplicate the rim vertices with the cap normal
                    int r0 = AddVertexWorld(V[src[j]], Transform.MultiplyVector(nrm), UV[src[j]]);
                    int r1 = AddVertexWorld(V[src[j + 1]], Transform.MultiplyVector(nrm), UV[src[j + 1]]);
                    Face(ci, r0, r1, Transform.MultiplyVector(nrm));
                }
            }
        }

        int AddVertexWorld(Vector3 p, Vector3 n, Vector2 uv)
        {
            V.Add(p); N.Add(n.normalized); UV.Add(uv); C.Add(VertexColor);
            return V.Count - 1;
        }

        public Mesh Build(string name = "mesh")
        {
            var mesh = new Mesh { name = name };
            if (V.Count > 65000) mesh.indexFormat = IndexFormat.UInt32;
            mesh.SetVertices(V);
            mesh.SetNormals(N);
            mesh.SetUVs(0, UV);
            mesh.SetColors(C);
            mesh.subMeshCount = tris.Count;
            for (int i = 0; i < tris.Count; i++) mesh.SetTriangles(tris[i], i, false);
            mesh.RecalculateBounds();
            mesh.RecalculateTangents();
            return mesh;
        }

        /// <param name="structure">a fixed piece of the world: its solid materials share one shadow</param>
        public GameObject BuildObject(string name, Transform parent, bool castShadows = true, bool structure = false)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            if (IsEmpty) return go;
            var areas = tris.Count >= 4 ? LargestFirst() : null;
            go.AddComponent<MeshFilter>().sharedMesh = Build(name);
            var mr = go.AddComponent<MeshRenderer>();
            mr.sharedMaterials = Materials.ToArray();
            mr.shadowCastingMode = castShadows ? ShadowCastingMode.On : ShadowCastingMode.Off;
            if (areas != null) { Parts.Add((mr, areas)); if (castShadows && structure) OneShadow(go, mr); }
            return go;
        }

        // ---- a house is one mesh of some thirty materials: thirty draws, and thirty more for every shadow cascade

        /// <summary>Built meshes of several materials and the area of each one, largest first: from afar only the first ones are worth drawing (DetailCuller).</summary>
        public static readonly List<(MeshRenderer r, float[] areas)> Parts = new List<(MeshRenderer, float[])>();

        float[] LargestFirst()
        {
            int n = tris.Count; var area = new float[n]; var order = new int[n];
            for (int i = 0; i < n; i++) { order[i] = i; var t = tris[i]; float a = 0f; for (int k = 0; k + 2 < t.Count; k += 3) a += Vector3.Cross(V[t[k + 1]] - V[t[k]], V[t[k + 2]] - V[t[k]]).magnitude; area[i] = a * 0.5f; }
            System.Array.Sort(order, (a, b) => area[a] != area[b] ? area[b].CompareTo(area[a]) : a.CompareTo(b));
            var tr = new List<List<int>>(); var ma = new List<Material>(); var ar = new float[n]; for (int i = 0; i < n; i++) { tr.Add(tris[order[i]]); ma.Add(Materials[order[i]]); ar[i] = area[order[i]]; }
            tris.Clear(); tris.AddRange(tr); Materials.Clear(); Materials.AddRange(ma); return ar;
        }

        static bool Solid(Material m) => m != null && m.renderQueue < 2450 && !m.IsKeywordEnabled("_ALPHATEST_ON") && m.shader != null && m.shader.name == "Universal Render Pipeline/Lit";

        /// <summary>All its solid materials cast one shadow together (a shadow does not know its colour).</summary>
        void OneShadow(GameObject go, MeshRenderer mr)
        {
            int all = 0; Material solid = null; foreach (var m in Materials) { if (Solid(m)) { solid = solid ?? m; all++; } else if (m != null && m.GetShaderPassEnabled("ShadowCaster")) return; }   // foliage and the like cut their own
            if (all < 3) return;
            var idx = new List<int>(); for (int i = 0; i < tris.Count; i++) if (Solid(Materials[i])) idx.AddRange(tris[i]);
            var mesh = new Mesh { name = go.name + "_sombra" }; if (V.Count > 65000) mesh.indexFormat = IndexFormat.UInt32; mesh.SetVertices(V); mesh.SetNormals(N); mesh.SetTriangles(idx, 0, true); mesh.UploadMeshData(true);
            var sh = new GameObject(go.name + "_sombra"); sh.transform.SetParent(go.transform, false); sh.AddComponent<MeshFilter>().sharedMesh = mesh; var r = sh.AddComponent<MeshRenderer>(); r.sharedMaterial = solid; r.shadowCastingMode = ShadowCastingMode.ShadowsOnly;
            mr.shadowCastingMode = ShadowCastingMode.Off;
        }
    }

    /// <summary>Cached primitive meshes (from Unity's built-in primitives).</summary>
    public static class Prim
    {
        static readonly Dictionary<PrimitiveType, Mesh> cache = new Dictionary<PrimitiveType, Mesh>();
        public static Mesh Get(PrimitiveType t)
        {
            if (cache.TryGetValue(t, out var m) && m != null) return m;
            var go = GameObject.CreatePrimitive(t);
            m = go.GetComponent<MeshFilter>().sharedMesh;
            Object.Destroy(go);
            cache[t] = m;
            return m;
        }

        /// <summary>Creates a renderer-only child object with a primitive mesh.</summary>
        public static GameObject Part(Transform parent, PrimitiveType t, Vector3 localPos, Vector3 localScale, Material mat, Quaternion? rot = null, string name = "part", bool shadows = true)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            go.transform.localRotation = rot ?? Quaternion.identity;
            go.transform.localScale = localScale;
            go.AddComponent<MeshFilter>().sharedMesh = Get(t);
            var mr = go.AddComponent<MeshRenderer>();
            mr.sharedMaterial = mat;
            mr.shadowCastingMode = shadows ? ShadowCastingMode.On : ShadowCastingMode.Off;
            return go;
        }
    }
}
