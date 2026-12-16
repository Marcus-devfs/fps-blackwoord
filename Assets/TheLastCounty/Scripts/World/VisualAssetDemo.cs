using System;
using System.Reflection;
using UnityEngine;
using UnityEngine.Rendering;

namespace TheLastCounty
{
    /// <summary>
    /// Standalone review scene for external art. It does not boot missions, saves or the main world.
    /// Blockout uses the same mesh builder, procedural materials and afternoon light language as the county.
    /// Imported models are placed by the editor builder and saved in the scene.
    /// </summary>
    public class VisualAssetDemo : MonoBehaviour
    {
        public const string ScenePath = "Assets/TheLastCounty/Scenes/VisualAssetDemo.unity";

        void Start()
        {
            ApplyLighting();
            try { GraphicsQuality.Load(); }
            catch (Exception e) { Debug.LogWarning("[Demo] qualidade: " + e.Message); }
            EnsureBlockout(transform);
            EnsureLegacyCast(transform);
            EnsureWalker(transform);
        }

        public static void ApplyLighting()
        {
            var sunGo = GameObject.Find("Demo Sun");
            if (sunGo == null)
            {
                sunGo = new GameObject("Demo Sun");
                var light = sunGo.AddComponent<Light>();
                light.type = LightType.Directional;
            }
            var sun = sunGo.GetComponent<Light>();
            sun.color = new Color(1f, 0.86f, 0.72f);
            sun.intensity = 1.15f;
            sun.shadows = LightShadows.Soft;
            sun.shadowStrength = 0.85f;
            sun.shadowBias = 0.04f;
            sun.shadowNormalBias = 0.4f;
            sunGo.transform.rotation = Quaternion.Euler(32f, -40f, 0f);
            RenderSettings.sun = sun;
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = new Color(0.52f, 0.6f, 0.7f);
            RenderSettings.ambientEquatorColor = new Color(0.45f, 0.38f, 0.3f);
            RenderSettings.ambientGroundColor = new Color(0.18f, 0.15f, 0.11f);
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.ExponentialSquared;
            RenderSettings.fogColor = new Color(0.64f, 0.58f, 0.48f);
            RenderSettings.fogDensity = 0.0042f;
        }

        public static void EnsureBlockout(Transform root)
        {
            if (root.Find("Blockout") != null) return;
            var block = new GameObject("Blockout").transform;
            block.SetParent(root, false);

            var dirt = Mats.Lit(new Color(0.72f, 0.64f, 0.5f), ProceduralTextures.TerrainDirt(38), 0.22f, 0.06f);
            var asphalt = Mats.Lit(Color.white, ProceduralTextures.Asphalt(11, out var asphaltN), 0.18f, 0.25f, 0f, asphaltN);
            var yellow = Mats.Lit(new Color(0.85f, 0.72f, 0.2f), null, 1f, 0.3f);
            var white = Mats.Lit(new Color(0.85f, 0.85f, 0.82f), null, 1f, 0.3f);
            var plaster = Mats.Lit(new Color(0.78f, 0.74f, 0.66f), ProceduralTextures.Plaster(new Color(0.78f, 0.74f, 0.66f), 18, out _), 0.4f, 0.08f);
            var floor = Mats.Lit(new Color(0.5f, 0.35f, 0.22f), ProceduralTextures.FloorBoards(new Color(0.5f, 0.35f, 0.22f), 16, out _), 0.35f, 0.3f);
            var wood = Mats.Lit(new Color(0.45f, 0.32f, 0.2f), ProceduralTextures.FloorBoards(new Color(0.42f, 0.3f, 0.18f), 26, out _), 0.6f, 0.15f);
            var roof = Mats.Lit(new Color(0.35f, 0.28f, 0.24f), null, 1f, 0.2f, 0.15f);

            var ground = Quad(block, "Ground", dirt,
                new Vector3(-40f, 0f, -28f), new Vector3(48f, 0f, -28f), new Vector3(48f, 0f, 28f), new Vector3(-40f, 0f, 28f));
            var gc = ground.AddComponent<MeshCollider>();
            gc.sharedMesh = ground.GetComponent<MeshFilter>().sharedMesh;

            // Correct winding, same rule as WorldBuilder.BuildRoads.
            BuildRibbon(block, "Road_Correct", asphalt, yellow, white, -18f, 34f, 0f, 7.2f, true);
            // The old winding, kept here on purpose so the missing asphalt can be compared.
            BuildRibbon(block, "Road_OldWinding", asphalt, yellow, white, -8f, 10f, 16f, 6f, false);

            Label(block, "Rua corrigida — normal para cima", new Vector3(-16f, 1.6f, -2.2f));
            Label(block, "Amostra antiga — normal para baixo", new Vector3(-6f, 1.6f, 16f));

            Interior(block, floor, plaster, wood, new Vector3(-6f, 0f, -8f));
            WorkshopBay(block, wood, roof, new Vector3(22f, 0f, 14f));
            Label(block, "Oficina provisória\n(modelo baixado sem licença)", new Vector3(22f, 3.2f, 14f));
            Label(block, "WASD olhar com o mouse\nclique trava o cursor\nF mostra os braços CC0", new Vector3(-16f, 2.2f, 3f));
        }

        public static void EnsureLegacyCast(Transform root)
        {
            if (root.Find("LegacyCast") != null) return;
            var cast = new GameObject("LegacyCast").transform;
            cast.SetParent(root, false);
            try
            {
                var ruth = NpcCharacter.Create(cast, new Vector3(-8f, 0.02f, 4.6f), 200f, "Ruth",
                    new Color(0.35f, 0.32f, 0.28f), new Color(0.2f, 0.18f, 0.16f), new Color(0.72f, 0.58f, 0.48f), false, true);
                PoseNow(ruth != null ? ruth.human : null);
                var hank = NpcCharacter.Create(cast, new Vector3(-6f, 0.02f, 4.6f), 200f, "Hank",
                    new Color(0.25f, 0.28f, 0.32f), new Color(0.15f, 0.14f, 0.13f), new Color(0.62f, 0.48f, 0.38f), true, false);
                PoseNow(hank != null ? hank.human : null);
            }
            catch (Exception e) { Debug.LogWarning("[Demo] elenco antigo: " + e.Message); }

            try
            {
                if (WM.CarWhite == null) WM.Init();
                var car = Props.Car(cast, new Vector3(14f, 0.02f, 3.4f), 15f, WM.CarWhite, false, false, true, true);
                // SeatOnWheels follows the county height field. This yard is flat, so park the body on it.
                if (car != null)
                {
                    car.transform.position = new Vector3(14f, 0.35f, 3.4f);
                    car.transform.rotation = Quaternion.Euler(0f, 18f, 0f);
                }
            }
            catch (Exception e) { Debug.LogWarning("[Demo] picape procedural: " + e.Message); }
        }

        static void PoseNow(HumanAnimator human)
        {
            if (human == null) return;
            var late = typeof(HumanAnimator).GetMethod("LateUpdate", BindingFlags.Instance | BindingFlags.NonPublic);
            try { late?.Invoke(human, null); }
            catch (Exception e) { Debug.LogWarning("[Demo] pose: " + e.Message); }
        }

        public static void EnsureWalker(Transform root)
        {
            if (root.Find("DemoWalker") != null) return;
            var body = new GameObject("DemoWalker");
            body.transform.SetParent(root, false);
            body.transform.position = new Vector3(-16f, 0.05f, 1.6f);
            body.transform.rotation = Quaternion.Euler(0f, 90f, 0f);
            var cc = body.AddComponent<CharacterController>();
            cc.height = 1.72f;
            cc.radius = 0.28f;
            cc.center = new Vector3(0f, 0.86f, 0f);
            var view = new GameObject("View");
            view.transform.SetParent(body.transform, false);
            view.transform.localPosition = new Vector3(0f, 1.62f, 0.05f);
            var cam = view.AddComponent<Camera>();
            cam.nearClipPlane = 0.05f;
            cam.farClipPlane = 280f;
            cam.fieldOfView = 68f;
            view.AddComponent<AudioListener>();
            var arms = new GameObject("ArmsMount");
            arms.transform.SetParent(view.transform, false);
            arms.transform.localPosition = new Vector3(0.02f, -0.22f, 0.28f);
            body.AddComponent<DemoWalk>().armsMount = arms.transform;
        }

        static void BuildRibbon(Transform parent, string name, Material asphalt, Material yellow, Material white,
            float x0, float x1, float z, float width, bool faceUp)
        {
            var mb = new MeshBuilder();
            var lines = new MeshBuilder();
            float hw = width * 0.5f;
            float len = x1 - x0;
            int steps = Mathf.Max(1, Mathf.CeilToInt(len / 2.5f));
            for (int s = 0; s < steps; s++)
            {
                float a = Mathf.Lerp(x0, x1, s / (float)steps);
                float b = Mathf.Lerp(x0, x1, (s + 1) / (float)steps);
                float d0 = a - x0, d1 = b - x0;
                Vector3 l0 = new Vector3(a, 0.12f, z + hw), r0 = new Vector3(a, 0.12f, z - hw);
                Vector3 l1 = new Vector3(b, 0.12f, z + hw), r1 = new Vector3(b, 0.12f, z - hw);
                if (faceUp)
                    mb.Quad(asphalt, l0, r0, r1, l1, new Vector2(width, d0), new Vector2(0, d0), new Vector2(0, d1), new Vector2(width, d1));
                else
                    mb.Quad(asphalt, r0, l0, l1, r1, new Vector2(0, d0), new Vector2(width, d0), new Vector2(width, d1), new Vector2(0, d1));
                if (Mathf.Repeat(d0, 6f) < 3f)
                {
                    var c0 = new Vector3(a, 0.145f, z);
                    var c1 = new Vector3(b, 0.145f, z);
                    var pp = new Vector3(0f, 0f, 0.07f);
                    if (faceUp) lines.Quad(yellow, c0 + pp, c0 - pp, c1 - pp, c1 + pp, Vector2.zero, Vector2.right, Vector2.one, Vector2.up);
                    else lines.Quad(yellow, c0 - pp, c0 + pp, c1 + pp, c1 - pp, Vector2.zero, Vector2.right, Vector2.one, Vector2.up);
                }
                foreach (float side in new[] { -1f, 1f })
                {
                    float oz = (hw - 0.28f) * side;
                    var c0 = new Vector3(a, 0.145f, z + oz);
                    var c1 = new Vector3(b, 0.145f, z + oz);
                    var pp = new Vector3(0f, 0f, 0.05f);
                    if (faceUp) lines.Quad(white, c0 + pp, c0 - pp, c1 - pp, c1 + pp, Vector2.zero, Vector2.right, Vector2.one, Vector2.up);
                    else lines.Quad(white, c0 - pp, c0 + pp, c1 + pp, c1 - pp, Vector2.zero, Vector2.right, Vector2.one, Vector2.up);
                }
            }
            var go = mb.BuildObject(name, parent);
            if (faceUp)
            {
                var mc = go.AddComponent<MeshCollider>();
                mc.sharedMesh = go.GetComponent<MeshFilter>().sharedMesh;
            }
            if (!lines.IsEmpty) lines.BuildObject(name + "_Lines", parent, false);
        }

        static void Interior(Transform parent, Material floor, Material wall, Material wood, Vector3 o)
        {
            var mb = new MeshBuilder();
            mb.Box(floor, o + new Vector3(0f, 0.02f, 0f), new Vector3(5.2f, 0.04f, 4.2f));
            mb.Box(wall, o + new Vector3(0f, 1.3f, -2.05f), new Vector3(5.2f, 2.6f, 0.12f));
            mb.Box(wall, o + new Vector3(-2.54f, 1.3f, 0f), new Vector3(0.12f, 2.6f, 4.2f));
            mb.Box(wall, o + new Vector3(2.54f, 1.3f, 0f), new Vector3(0.12f, 2.6f, 4.2f));
            mb.Box(wood, o + new Vector3(-0.4f, 0.42f, 0.2f), new Vector3(1.3f, 0.08f, 0.7f));
            mb.Box(wood, o + new Vector3(-0.4f, 0.2f, 0.2f), new Vector3(0.08f, 0.4f, 0.6f));
            mb.Box(wood, o + new Vector3(1.4f, 0.28f, -1.2f), new Vector3(0.9f, 0.5f, 0.45f));
            mb.Box(wood, o + new Vector3(-1.5f, 0.32f, -1.1f), new Vector3(1.6f, 0.28f, 0.8f));
            var room = mb.BuildObject("Interior", parent);
            var mc = room.AddComponent<MeshCollider>();
            mc.sharedMesh = room.GetComponent<MeshFilter>().sharedMesh;
            var lamp = new GameObject("InteriorLamp");
            lamp.transform.SetParent(parent, false);
            lamp.transform.position = o + new Vector3(0f, 2.2f, 0f);
            var l = lamp.AddComponent<Light>();
            l.type = LightType.Point;
            l.color = new Color(1f, 0.86f, 0.68f);
            l.intensity = 2.4f;
            l.range = 7f;
            l.shadows = LightShadows.Soft;
            Label(parent, "Interior de referência\n(materiais do jogo)", o + new Vector3(0f, 2.5f, 1.6f));
        }

        static void WorkshopBay(Transform parent, Material wood, Material roof, Vector3 o)
        {
            var mb = new MeshBuilder();
            mb.Box(wood, o + new Vector3(-3.2f, 1.4f, 0f), new Vector3(0.18f, 2.8f, 0.18f));
            mb.Box(wood, o + new Vector3(3.2f, 1.4f, 0f), new Vector3(0.18f, 2.8f, 0.18f));
            mb.Box(wood, o + new Vector3(-3.2f, 1.4f, -5f), new Vector3(0.18f, 2.8f, 0.18f));
            mb.Box(wood, o + new Vector3(3.2f, 1.4f, -5f), new Vector3(0.18f, 2.8f, 0.18f));
            mb.Box(wood, o + new Vector3(0f, 1.3f, -5f), new Vector3(6.4f, 2.4f, 0.12f));
            mb.Box(roof, o + new Vector3(0f, 2.9f, -2.5f), new Vector3(7f, 0.1f, 6f));
            mb.Box(wood, o + new Vector3(1.2f, 0.45f, -2f), new Vector3(1.4f, 0.8f, 0.6f));
            var bay = mb.BuildObject("WorkshopBay", parent);
            var mc = bay.AddComponent<MeshCollider>();
            mc.sharedMesh = bay.GetComponent<MeshFilter>().sharedMesh;
        }

        static GameObject Quad(Transform parent, string name, Material mat, Vector3 a, Vector3 b, Vector3 c, Vector3 d)
        {
            var mb = new MeshBuilder();
            mb.Quad(mat, a, b, c, d, Vector2.zero, new Vector2(8f, 0f), new Vector2(8f, 8f), new Vector2(0f, 8f));
            return mb.BuildObject(name, parent);
        }

        public static void Label(Transform parent, string text, Vector3 pos)
        {
            var go = new GameObject("Label");
            go.transform.SetParent(parent, false);
            go.transform.position = pos;
            var tm = go.AddComponent<TextMesh>();
            tm.text = text;
            tm.characterSize = 0.08f;
            tm.fontSize = 56;
            tm.anchor = TextAnchor.MiddleCenter;
            tm.alignment = TextAlignment.Center;
            tm.color = new Color(0.12f, 0.1f, 0.08f);
            var font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            if (font != null) tm.font = font;
        }

        /// <summary>First normal of a mesh. Used by the editor to confirm the road winding.</summary>
        public static float FirstNormalY(GameObject go)
        {
            var mf = go != null ? go.GetComponent<MeshFilter>() : null;
            if (mf == null || mf.sharedMesh == null || mf.sharedMesh.normals == null || mf.sharedMesh.normals.Length == 0) return 0f;
            return mf.sharedMesh.normals[0].y;
        }
    }

    /// <summary>Walks the demo. Does not touch the game's weapon, mission or vehicle code.</summary>
    public class DemoWalk : MonoBehaviour
    {
        public Transform armsMount;
        CharacterController body;
        float pitch;

        void Awake() => body = GetComponent<CharacterController>();

        void Update()
        {
            if (GameInput.FirePressed) Cursor.lockState = CursorLockMode.Locked;
            if (GameInput.PausePressed) Cursor.lockState = CursorLockMode.None;
            var look = GameInput.LookDelta;
            if (Cursor.lockState == CursorLockMode.Locked)
            {
                transform.Rotate(0f, look.x * 2.2f, 0f);
                pitch = Mathf.Clamp(pitch - look.y * 2.2f, -70f, 75f);
                var view = transform.Find("View");
                if (view != null) view.localRotation = Quaternion.Euler(pitch, 0f, 0f);
            }
            var move = GameInput.Move;
            var wish = transform.TransformDirection(new Vector3(move.x, 0f, move.y));
            float spd = GameInput.SprintHeld ? 6.2f : 3.4f;
            if (body != null) body.Move((wish * spd + Vector3.down * 6f) * Time.deltaTime);
            if (GameInput.FlashlightPressed && armsMount != null)
                armsMount.gameObject.SetActive(!armsMount.gameObject.activeSelf);
        }
    }
}
