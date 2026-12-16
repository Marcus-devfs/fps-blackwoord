using System.Collections.Generic;
using System.Text;
using UnityEngine;

namespace TheLastCounty
{
    /// <summary>
    /// Swaps the viewmodel meshes for the local FPS Guns 4K pistol and rifle and the imported
    /// double barrel. Damage, magazines, sounds and the existing recoil stay on Pistol and LongGun.
    /// The 4K files live in Assets/Game/Art/LocalOnly, which is gitignored: the licence allows a
    /// game to use them and forbids redistributing the raw files.
    /// </summary>
    public static class ExternalFirearm
    {
        public const string PistolFbx = "Assets/Game/Art/LocalOnly/Pistol2/Models/Pistol 2.fbx";
        public const string RifleFbx = "Assets/Game/Art/LocalOnly/Rifle1/Models/Rifle 1.fbx";
        public const string ShotgunFbx = "Assets/Game/Art/External/Weapons/DoubleBarrelShotgun/DoubleBarrelShotgun_00.fbx";

        public static string LastReport => report.ToString();
        static readonly StringBuilder report = new StringBuilder();

        public static bool DressPistol(Transform gun, Transform slide, Transform mag, Transform muzzle, Transform sight)
        {
            var model = Spawn(PistolFbx, gun, "FPS Pistol 2");
            if (model == null) return false;
            var root = model.transform;
            var arms = gun.parent != null ? gun.parent.GetComponentInChildren<FpsArms>(true) : null;
            PaintPistol(model);
            HideNamed(root, "bullet");
            Fit(root, gun, 0.2f, new Vector3(0.01f, -0.035f, 0.1f), 0f, 0f, true);
            if (arms != null && arms.gripR != null)
            {
                var b = BoundsIn(root, gun);
                Vector3 strap = new Vector3(b.center.x, b.min.y + b.size.y * 0.34f, b.min.z + b.size.z * 0.16f);
                Vector3 hand = arms.gripR.localPosition;
                Vector3 target = new Vector3(hand.x - 0.022f, hand.y + 0.01f, Mathf.Lerp(strap.z, hand.z, 0.28f) - 0.02f);
                root.localPosition += target - strap;
            }
            Reparent(root, slide, SlidePart);
            Reparent(root, mag, MagPart);
            HideOld(gun, root, arms != null);
            Aim(root, gun, muzzle, sight, 0.02f, 0.22f, false);
            Note(Describe("pistola", model, gun));
            return true;
        }

        public static bool DressShotgun(Transform gun, Transform pump, FpsArms arms, Transform muzzle, Transform sight)
        {
            var model = Spawn(ShotgunFbx, gun, "Double Barrel");
            if (model == null) return false;
            var root = model.transform;
            PaintShotgun(model);
            Fit(root, gun, 0.9f, arms != null && arms.gripR != null ? arms.gripR.localPosition : new Vector3(0.02f, -0.04f, -0.16f), 0.32f);
            HideOld(gun, root, false);
            Aim(root, gun, muzzle, sight, 0.05f, 0.45f, false);
            SeatSupport(arms, gun, root, 0.58f);
            var port = gun.Find("LoadingPort");
            if (port != null)
            {
                var b = BoundsIn(root, gun);
                port.localPosition = new Vector3(b.center.x - 0.04f, b.center.y + 0.01f, Mathf.Lerp(b.min.z, b.max.z, 0.4f));
            }
            Note(Describe("escopeta", model, gun) + " Malha única: os canos não abrem; a recarga continua cartucho por cartucho, com a mão na culatra.");
            return true;
        }

        public static bool DressRifle(Transform gun, Transform action, FpsArms arms, Transform muzzle, Transform sight, Transform boltGrab)
        {
            var model = Spawn(RifleFbx, gun, "FPS Rifle 1");
            if (model == null) return false;
            var root = model.transform;
            PaintRifle(model);
            HideNamed(root, "bullet");
            Fit(root, gun, 0.82f, new Vector3(0.02f, -0.03f, 0.22f), 0f, 0f, true);
            int bolts = Reparent(root, action, BoltPart);
            HideOld(gun, root, false);
            Aim(root, gun, muzzle, sight, -0.04f, 0.42f, true);
            SeatSupport(arms, gun, root, 0.6f);
            if (boltGrab != null && bolts > 0)
            {
                var b = BoundsIn(action, gun);
                boltGrab.position = gun.TransformPoint(new Vector3(b.max.x, b.center.y, b.center.z));
            }
            Note(Describe("rifle", model, gun) + (bolts > 0 ? " Peças do ferrolho acompanham o ciclo." : " Ferrolho não separado; as mãos é que ciclam o ferrolho."));
            return true;
        }

        static GameObject Spawn(string path, Transform gun, string name)
        {
#if UNITY_EDITOR
            var src = UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if (src == null)
            {
                Note(name + " ausente em " + path);
                return null;
            }
            var go = Object.Instantiate(src, gun, false);
            go.name = name;
            go.transform.localPosition = Vector3.zero;
            go.transform.localRotation = Quaternion.identity;
            go.transform.localScale = Vector3.one;
            foreach (var c in go.GetComponentsInChildren<Collider>(true)) c.enabled = false;
            return go;
#else
            Note(name + " fica de fora no player: os arquivos não entram no build público.");
            return null;
#endif
        }

        static void PaintPistol(GameObject go)
        {
            const string root = "Assets/Game/Art/LocalOnly/Pistol2/Textures/4K/";
            Paint(go, blob =>
            {
                if (blob.Contains("slide") || blob.Contains("sight") || blob.Contains("barrel")) return root + "Pistol 2 Slide/Slide_";
                if (blob.Contains("bullet")) return root + "Pistol 2 Bullet/Bullet_";
                return root + "Pistol 2 Body/Body_";
            });
        }

        static void PaintRifle(GameObject go)
        {
            const string root = "Assets/Game/Art/LocalOnly/Rifle1/Textures/4K/";
            Paint(go, blob =>
            {
                if (blob.Contains("glass") || blob.Contains("scope")) return root + "Rifle 1 Scope Glass/Scope_Glass_";
                if (blob.Contains("stock") || blob.Contains("wood")) return root + "Rifle 1 Stock/Stock_";
                if (blob.Contains("bullet")) return root + "Rifle 1 Bullets/Bullet_";
                return root + "Rifle 1 Body/Body_";
            });
        }

        static void PaintShotgun(GameObject go)
        {
            var shader = Shader.Find("Universal Render Pipeline/Lit");
            if (shader == null) return;
            foreach (var r in go.GetComponentsInChildren<Renderer>(true))
            {
                var src = r.sharedMaterials;
                bool ok = true;
                for (int i = 0; i < src.Length; i++)
                {
                    if (src[i] == null || src[i].shader == null || !src[i].shader.name.Contains("Universal")) ok = false;
                    else if (src[i].HasProperty("_BaseMap") && src[i].GetTexture("_BaseMap") == null) ok = false;
                }
                if (ok && src.Length > 0) continue;
                var m = new Material(shader);
                var albedo = Tex("Assets/Game/Art/External/Weapons/DoubleBarrelShotgun/DoubleBarrelShotgun_Diffuse.png");
                var normal = Tex("Assets/Game/Art/External/Weapons/DoubleBarrelShotgun/DoubleBarrelShotgun_Normal.png");
                if (albedo != null) m.SetTexture("_BaseMap", albedo);
                if (normal != null) { m.SetTexture("_BumpMap", normal); m.EnableKeyword("_NORMALMAP"); }
                m.SetFloat("_Metallic", 0.35f);
                m.SetFloat("_Smoothness", 0.42f);
                var mats = new Material[Mathf.Max(1, src.Length)];
                for (int i = 0; i < mats.Length; i++) mats[i] = m;
                r.sharedMaterials = mats;
            }
        }

        static void Paint(GameObject go, System.Func<string, string> folder)
        {
#if UNITY_EDITOR
            var shader = Shader.Find("Universal Render Pipeline/Lit");
            if (shader == null) return;
            foreach (var r in go.GetComponentsInChildren<Renderer>(true))
            {
                var src = r.sharedMaterials;
                int n = Mathf.Max(1, src.Length);
                var mats = new Material[n];
                for (int i = 0; i < n; i++)
                {
                    string blob = (r.gameObject.name + " " + (i < src.Length && src[i] != null ? src[i].name : "")).ToLowerInvariant();
                    string prefix = folder(blob);
                    var m = new Material(shader);
                    var albedo = Tex(prefix + "Base_Color.png");
                    var normal = Tex(prefix + "Normal_OpenGL.png");
                    if (albedo != null) m.SetTexture("_BaseMap", albedo);
                    if (normal != null) { m.SetTexture("_BumpMap", normal); m.EnableKeyword("_NORMALMAP"); }
                    bool glass = blob.Contains("glass");
                    bool stock = blob.Contains("stock") || blob.Contains("wood");
                    m.SetFloat("_Metallic", glass ? 0.1f : stock ? 0.05f : 0.72f);
                    m.SetFloat("_Smoothness", glass ? 0.85f : stock ? 0.32f : 0.48f);
                    if (glass)
                    {
                        m.SetFloat("_Surface", 1f);
                        m.SetFloat("_Blend", 0f);
                        m.SetFloat("_ZWrite", 0f);
                        m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
                        m.SetOverrideTag("RenderType", "Transparent");
                        m.renderQueue = 3000;
                        m.SetColor("_BaseColor", new Color(0.75f, 0.85f, 0.9f, 0.28f));
                    }
                    mats[i] = m;
                }
                r.sharedMaterials = mats;
            }
#endif
        }

        static Texture2D Tex(string path)
        {
#if UNITY_EDITOR
            return UnityEditor.AssetDatabase.LoadAssetAtPath<Texture2D>(path);
#else
            return null;
#endif
        }

        static void HideNamed(Transform root, string token)
        {
            token = token.ToLowerInvariant();
            foreach (var t in root.GetComponentsInChildren<Transform>(true))
                if (t != root && t.name.ToLowerInvariant().Contains(token))
                    t.gameObject.SetActive(false);
        }

        static void HideOld(Transform gun, Transform fresh, bool boxHands)
        {
            foreach (var r in gun.GetComponentsInChildren<Renderer>(true))
            {
                if (r.transform == fresh || r.transform.IsChildOf(fresh)) continue;
                string n = r.gameObject.name;
                if (n == "Frame" || n == "SlideMesh" || n == "MagMesh" || n == "Body" || n == "PumpMesh" || n.StartsWith("PH_"))
                    r.enabled = false;
                if (boxHands && (n == "HandR" || n == "HandL")) r.enabled = false;
            }
        }

        static bool SlidePart(string n)
        {
            n = n.ToLowerInvariant();
            if (n.Contains("lower")) return false;
            return n.Contains("slide") || n.Contains("sight") || n.Contains("barrel");
        }

        static bool MagPart(string n)
        {
            n = n.ToLowerInvariant();
            if (n.Contains("button") || n.Contains("remover")) return false;
            return n.Contains("magazine");
        }

        static bool BoltPart(string n)
        {
            n = n.ToLowerInvariant();
            return n.Contains("bolt") && !n.Contains("dovetail");
        }

        static int Reparent(Transform model, Transform host, System.Func<string, bool> match)
        {
            if (host == null) return 0;
            var list = new List<Transform>();
            foreach (var t in model.GetComponentsInChildren<Transform>(true))
            {
                if (t == model || !match(t.name)) continue;
                list.Add(t);
            }
            int moved = 0;
            foreach (var t in list)
            {
                bool under = false;
                for (int i = 0; i < list.Count; i++)
                    if (list[i] != t && t.IsChildOf(list[i])) { under = true; break; }
                if (under) continue;
                t.SetParent(host, true);
                moved++;
            }
            return moved;
        }

        static void Fit(Transform model, Transform space, float length, Vector3 gripTarget, float along, float gripHeight = 0.32f, bool turnAround = false)
        {
            model.localPosition = Vector3.zero;
            model.localRotation = Quaternion.identity;
            model.localScale = Vector3.one;
            // The imported meshes are not CPU-readable, so vertex fitting never ran and the
            // bore stayed pointed at the camera. Named parts (barrel, magazine, stock) are enough.
            if (!PartAxes(model, out Vector3 muzzle, out Vector3 down))
            {
                if (!turnAround) return;
                model.localRotation = Quaternion.Euler(0f, 180f, 0f);
            }
            else
            {
                Vector3 up = -down;
                Vector3 right = Vector3.Cross(up, muzzle);
                if (right.sqrMagnitude < 1e-6f) right = Vector3.Cross(Vector3.up, muzzle);
                right.Normalize();
                up = Vector3.Cross(muzzle, right).normalized;
                model.localRotation = Quaternion.Inverse(Quaternion.LookRotation(muzzle, up));
            }

            var b = BoundsIn(model, space);
            float len = Mathf.Max(0.01f, b.size.z);
            model.localScale = Vector3.one * (length / len);
            b = BoundsIn(model, space);
            model.localPosition += gripTarget - b.center;
        }

        static void Aim(Transform model, Transform gun, Transform muzzle, Transform sight, float boreDrop, float sightAlong, bool scope)
        {
            var b = BoundsIn(model, gun);
            float y = scope ? b.max.y - 0.02f : b.center.y + b.size.y * 0.12f;
            if (muzzle != null) muzzle.localPosition = new Vector3(b.center.x, y + boreDrop, b.max.z - 0.01f);
            if (sight != null) sight.localPosition = new Vector3(b.center.x, y, Mathf.Lerp(b.min.z, b.max.z, sightAlong));
        }

        static void SeatSupport(FpsArms arms, Transform gun, Transform model, float along)
        {
            if (arms == null || arms.gripL == null) return;
            var b = BoundsIn(model, gun);
            arms.gripL.SetParent(gun, false);
            arms.gripL.localPosition = new Vector3(b.center.x - 0.02f, b.center.y - 0.025f, Mathf.Lerp(b.min.z, b.max.z, along));
        }

        static bool PartAxes(Transform model, out Vector3 muzzle, out Vector3 down)
        {
            muzzle = Vector3.forward;
            down = Vector3.down;
            Transform barrel = FindNamed(model, "Barrel", "Barrel_Upper");
            if (barrel == null || !Bore(barrel, model, out Vector3 origin, out muzzle)) return false;
            Transform rear = FindNamed(model, "Magazine", "Magazine1", "Stock_Main1");
            if (rear != null && Vector3.Dot(muzzle, origin - PartCenter(rear, model)) < 0f) muzzle = -muzzle;
            Transform top = FindNamed(model, "Scope", "Front_Sight_", "Rear_Sight");
            Vector3 up = top != null ? PartCenter(top, model) - origin : Vector3.up;
            up -= muzzle * Vector3.Dot(up, muzzle);
            if (up.sqrMagnitude < 1e-8f) up = Vector3.up;
            down = -up.normalized;
            return true;
        }

        static bool Bore(Transform part, Transform space, out Vector3 origin, out Vector3 dir)
        {
            origin = Vector3.zero;
            dir = Vector3.forward;
            var mf = part.GetComponent<MeshFilter>();
            if (mf == null || mf.sharedMesh == null) return false;
            Bounds mb = mf.sharedMesh.bounds;
            Vector3 size = mb.size;
            Vector3 local = Vector3.right;
            if (size.y >= size.x && size.y >= size.z) local = Vector3.up;
            else if (size.z >= size.x && size.z >= size.y) local = Vector3.forward;
            dir = space.InverseTransformDirection(part.TransformDirection(local));
            origin = space.InverseTransformPoint(part.TransformPoint(mb.center));
            if (dir.sqrMagnitude < 1e-8f) return false;
            dir.Normalize();
            return true;
        }

        static Vector3 PartCenter(Transform part, Transform space)
        {
            var mf = part.GetComponent<MeshFilter>();
            if (mf != null && mf.sharedMesh != null)
                return space.InverseTransformPoint(part.TransformPoint(mf.sharedMesh.bounds.center));
            return space.InverseTransformPoint(part.position);
        }

        static Transform FindNamed(Transform root, params string[] names)
        {
            foreach (var t in root.GetComponentsInChildren<Transform>(true))
                for (int i = 0; i < names.Length; i++)
                    if (t.name == names[i]) return t;
            return null;
        }

        static List<Vector3> Points(Transform model)
        {
            var pts = new List<Vector3>(1200);
            void Take(Mesh mesh, Transform t)
            {
                if (mesh == null) return;
                var verts = mesh.vertices;
                int step = Mathf.Max(1, verts.Length / 700);
                var m = model.worldToLocalMatrix * t.localToWorldMatrix;
                for (int i = 0; i < verts.Length; i += step) pts.Add(m.MultiplyPoint3x4(verts[i]));
            }
            foreach (var mf in model.GetComponentsInChildren<MeshFilter>(true)) Take(mf.sharedMesh, mf.transform);
            foreach (var sm in model.GetComponentsInChildren<SkinnedMeshRenderer>(true)) Take(sm.sharedMesh, sm.transform);
            return pts;
        }

        static Vector3 Dominant(List<Vector3> pts, Vector3 mean)
        {
            Vector3 v = Vector3.right;
            for (int k = 0; k < 14; k++)
            {
                Vector3 acc = Vector3.zero;
                for (int i = 0; i < pts.Count; i++)
                {
                    Vector3 d = pts[i] - mean;
                    acc += d * Vector3.Dot(d, v);
                }
                if (acc.sqrMagnitude < 1e-10f) break;
                v = acc.normalized;
            }
            return v;
        }

        static Vector3 MuzzleDir(List<Vector3> pts, Vector3 mean, Vector3 axis)
        {
            float pos = 0f, neg = 0f; int np = 0, nn = 0;
            for (int i = 0; i < pts.Count; i++)
            {
                Vector3 d = pts[i] - mean;
                float along = Vector3.Dot(d, axis);
                float r = (d - axis * along).magnitude;
                if (along >= 0f) { pos += r; np++; } else { neg += r; nn++; }
            }
            float a = np > 0 ? pos / np : 0f;
            float b = nn > 0 ? neg / nn : 0f;
            return a <= b ? axis : -axis;
        }

        static Vector3 DownDir(List<Vector3> pts, Vector3 mean, Vector3 muzzle)
        {
            float minA = float.MaxValue, maxA = float.MinValue;
            for (int i = 0; i < pts.Count; i++)
            {
                float a = Vector3.Dot(pts[i] - mean, muzzle);
                if (a < minA) minA = a;
                if (a > maxA) maxA = a;
            }
            float limit = maxA - (maxA - minA) * 0.22f;
            float best = 0f;
            Vector3 bestDir = Vector3.down;
            for (int i = 0; i < pts.Count; i++)
            {
                Vector3 d = pts[i] - mean;
                float along = Vector3.Dot(d, muzzle);
                if (along > limit) continue;
                d -= muzzle * along;
                float dist = d.magnitude;
                if (dist > best)
                {
                    best = dist;
                    bestDir = d;
                }
            }
            return best > 0.001f ? bestDir.normalized : Vector3.down;
        }

        public static Bounds BoundsIn(Transform root, Transform space)
        {
            bool any = false;
            Bounds b = new Bounds();
            foreach (var r in root.GetComponentsInChildren<Renderer>(true))
            {
                if (!r.gameObject.activeInHierarchy || !r.enabled) continue;
                Mesh mesh = null;
                var mf = r.GetComponent<MeshFilter>();
                if (mf != null) mesh = mf.sharedMesh;
                else if (r is SkinnedMeshRenderer skin) mesh = skin.sharedMesh;
                if (mesh == null) continue;
                var mb = mesh.bounds;
                var to = space.worldToLocalMatrix * r.transform.localToWorldMatrix;
                var c = mb.center; var e = mb.extents;
                for (int x = -1; x <= 1; x += 2)
                for (int y = -1; y <= 1; y += 2)
                for (int z = -1; z <= 1; z += 2)
                {
                    var p = to.MultiplyPoint3x4(c + Vector3.Scale(e, new Vector3(x, y, z)));
                    if (!any) { b = new Bounds(p, Vector3.zero); any = true; }
                    else b.Encapsulate(p);
                }
            }
            if (!any) b = new Bounds(Vector3.zero, Vector3.one * 0.1f);
            return b;
        }

        public static int Tris(GameObject go)
        {
            int n = 0;
            if (go == null) return 0;
            foreach (var mf in go.GetComponentsInChildren<MeshFilter>(true))
                if (mf.sharedMesh != null) n += mf.sharedMesh.triangles.Length / 3;
            foreach (var sm in go.GetComponentsInChildren<SkinnedMeshRenderer>(true))
                if (sm.sharedMesh != null) n += sm.sharedMesh.triangles.Length / 3;
            return n;
        }

        static string Describe(string label, GameObject model, Transform gun)
        {
            var b = BoundsIn(model.transform, gun);
            var names = new StringBuilder();
            int shown = 0;
            foreach (var t in model.GetComponentsInChildren<Transform>(true))
            {
                if (t == model.transform) continue;
                if (shown++ > 18) { names.Append("…"); break; }
                if (names.Length > 0) names.Append(", ");
                names.Append(t.name);
            }
            return label + " tris=" + Tris(model) + " bounds " + b.size.x.ToString("0.00") + "×" + b.size.y.ToString("0.00") + "×" + b.size.z.ToString("0.00") + " partes: " + names;
        }

        static void Note(string line)
        {
            report.AppendLine(line);
            Debug.Log("[ExternalFirearm] " + line);
        }
    }
}
