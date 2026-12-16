using System.Text;
using UnityEngine;

namespace TheLastCounty
{
    /// <summary>
    /// Two extra Blackwood residents. They are not the story cast: Ruth, Hank, Caleb and the others stay as they are.
    /// Bubba ver. 1 and the Free Scavenger only replace the procedural body of these new names.
    /// </summary>
    public static class ExternalCast
    {
        public const string BubbaPrefab = "Assets/Game/Art/External/Characters/Bubba/Prefabs/Handyman_ver_1.prefab";
        public const string BubbaIdle = "Assets/Game/Art/External/Characters/Bubba/Animations/handyman_idle_1_cntrlr.controller";
        public const string BubbaWalk = "Assets/Game/Art/External/Characters/Bubba/Animations/handyman_walk_cntrlr.controller";
        public const string BubbaRun = "Assets/Game/Art/External/Characters/Bubba/Animations/handyman_run_cntrlr.controller";
        public const string BubbaLightPrefab = "Assets/Game/Art/External/Characters/Bubba/Prefabs/Handyman_ver_4.prefab";
        public const string ScavengerPrefab = "Assets/Game/Art/External/Characters/FreeScavenger/Prefab/Scavenger Variant.prefab";
        public const string ScavengerController = "Assets/Game/Art/External/Characters/FreeScavenger/Animation/Free_scavenger.controller";

        public static string LastReport => report.ToString();
        static readonly StringBuilder report = new StringBuilder();

        public static void Place(Transform parent)
        {
            if (parent.Find("ExternalResident_Harlan Briggs") == null)
            {
                Resident(parent, "Harlan Briggs", new[] { V(30f, 30f), V(40f, 30f), V(40f, 36f), V(30f, 36f) }, 90f,
                    BubbaPrefab, BubbaIdle, BubbaWalk, BubbaRun, 1.4f,
                    new[]
                    {
                        "Tô ajeitando a cerca dos Miller. Prego e arame, o de sempre.",
                        "A ferragem fechou cedo. Se precisar de alicate, eu tenho um na caçamba."
                    });
                Resident(parent, "Colby Vess", new[] { V(80f, -18f), V(94f, -18f), V(94f, -22f), V(80f, -22f) }, 200f,
                    ScavengerPrefab, null, ScavengerController, null, 1.25f,
                    new[]
                    {
                        "Vim a pé de Millbrook. O caminhão ficou no posto.",
                        "Tem trilha no bosque, mas eu não subo lá sem companhia."
                    });
            }
            DressExisting(parent, "Bud Carter", BubbaLightPrefab, BubbaIdle, BubbaWalk, BubbaRun, 1.4f);
        }

        /// <summary>
        /// Replaces the procedural body of a resident who already has a route and dialogue.
        /// Does not add a second walker. Ruth, Hank, Caleb, the sheriff and the bartender are not in this list.
        /// </summary>
        static void DressExisting(Transform parent, string name, string prefab, string idle, string walk, string run, float stride)
        {
            NpcCharacter npc = null;
            foreach (var n in parent.GetComponentsInChildren<NpcCharacter>(true))
                if (n.npcName == name) { npc = n; break; }
            if (npc == null || npc.transform.Find("ExternalBody") != null) return;
            var model = Spawn(prefab, npc.transform);
            if (model == null)
            {
                Note(name + " ficou com o corpo procedural: " + prefab + " não carregou.");
                return;
            }
            foreach (var r in npc.GetComponentsInChildren<Renderer>(true))
                if (!r.transform.IsChildOf(model.transform)) r.enabled = false;
            if (npc.human != null) npc.human.enabled = false;
            foreach (var c in model.GetComponentsInChildren<Camera>(true)) c.enabled = false;
            foreach (var l in model.GetComponentsInChildren<Light>(true)) l.enabled = false;
            foreach (var c in model.GetComponentsInChildren<Collider>(true)) c.enabled = false;
            var host = new GameObject("ExternalBody");
            host.transform.SetParent(npc.transform, false);
            var body = host.AddComponent<ExternalResident>();
            body.npc = npc;
            body.model = model.transform;
            body.idle = Ctrl(idle);
            body.walk = Ctrl(walk);
            body.run = Ctrl(run);
            body.stride = stride;
            body.Boot();
            Note(name + " trocou o corpo. tris=" + ExternalFirearm.Tris(model));
        }

        static Vector3 V(float x, float z) => new Vector3(x, 0f, z);

        static void Resident(Transform parent, string name, Vector3[] route, float yaw, string prefab, string idle, string walk, string run, float stride, string[] lines)
        {
            var g = WorldMap.Ground(new Vector2(route[0].x, route[0].z));
            g.y = Ext.StandHeight(g, g.y);
            var npc = NpcCharacter.Create(parent, g, yaw, name, new Color(0.35f, 0.32f, 0.28f), new Color(0.22f, 0.2f, 0.18f), new Color(0.62f, 0.45f, 0.34f), false, false, 1f, "");
            npc.moveSpeed = 1.45f;
            npc.SetLines(() =>
            {
                var list = new System.Collections.Generic.List<DialogueLine>();
                var gr = Reputation.Greeting(name);
                if (gr != null) list.Add(new DialogueLine(name, gr));
                list.Add(new DialogueLine(name, lines[Random.Range(0, lines.Length)]));
                return list.ToArray();
            });
            var model = Spawn(prefab, npc.transform);
            if (model == null)
            {
                Note(name + " ficou com o corpo procedural: " + prefab + " não carregou.");
                return;
            }
            foreach (var r in npc.GetComponentsInChildren<Renderer>(true))
                if (r.transform != model.transform && !r.transform.IsChildOf(model.transform)) r.enabled = false;
            if (npc.human != null) npc.human.enabled = false;
            foreach (var c in model.GetComponentsInChildren<Camera>(true)) c.enabled = false;
            foreach (var l in model.GetComponentsInChildren<Light>(true)) l.enabled = false;
            foreach (var c in model.GetComponentsInChildren<Collider>(true)) c.enabled = false;
            if (npc.GetComponent<Collider>() == null)
            {
                var col = npc.gameObject.AddComponent<CapsuleCollider>();
                col.center = new Vector3(0f, 0.9f, 0f);
                col.height = 1.8f;
                col.radius = 0.28f;
            }
            var host = new GameObject("ExternalResident_" + name);
            host.transform.SetParent(parent, false);
            var body = host.AddComponent<ExternalResident>();
            body.npc = npc;
            body.model = model.transform;
            body.route = route;
            body.idle = Ctrl(idle);
            body.walk = Ctrl(walk);
            body.run = Ctrl(run);
            body.stride = stride;
            body.Boot();
            Note(name + " tris=" + ExternalFirearm.Tris(model) + " idle=" + (body.idle != null) + " walk=" + (body.walk != null) + " run=" + (body.run != null));
        }

        public static GameObject Spawn(string path, Transform parent)
        {
#if UNITY_EDITOR
            var src = UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if (src == null) return null;
            var go = Object.Instantiate(src, parent, false);
            go.name = src.name;
            go.transform.localPosition = Vector3.zero;
            go.transform.localRotation = Quaternion.identity;
            go.transform.localScale = Vector3.one;
            return go;
#else
            return null;
#endif
        }

        public static RuntimeAnimatorController Ctrl(string path)
        {
#if UNITY_EDITOR
            if (string.IsNullOrEmpty(path)) return null;
            return UnityEditor.AssetDatabase.LoadAssetAtPath<RuntimeAnimatorController>(path);
#else
            return null;
#endif
        }

        static void Note(string line)
        {
            report.AppendLine(line);
            Debug.Log("[ExternalCast] " + line);
        }
    }

    /// <summary>Walks a short yard loop and plays the imported idle, walk or run clip in step with the feet.</summary>
    public class ExternalResident : MonoBehaviour
    {
        public NpcCharacter npc;
        public Transform model;
        public Vector3[] route;
        public RuntimeAnimatorController idle, walk, run;
        public float stride = 1.35f;
        Animator anim;
        int idx, plantWait;
        float wait = 0.6f;
        bool planted, scaled;
        string mode = "";
        Vector3 last; bool hasLast;

        public void Boot()
        {
            if (model == null) return;
            var anims = model.GetComponentsInChildren<Animator>(true);
            for (int i = 0; i < anims.Length; i++)
                if (anims[i].avatar != null) { anim = anims[i]; break; }
            if (anim == null && anims.Length > 0) anim = anims[0];
            if (anim == null) anim = model.gameObject.AddComponent<Animator>();
            for (int i = 0; i < anims.Length; i++) if (anims[i] != anim) anims[i].enabled = false;
            anim.applyRootMotion = false;
            anim.cullingMode = AnimatorCullingMode.AlwaysAnimate;
            var start = idle != null ? idle : walk;
            if (start != null) anim.runtimeAnimatorController = start;
            anim.speed = idle != null ? 1f : 0f;
            mode = idle != null ? "idle" : "frozen";
        }

        public void Nudge(float seconds)
        {
            if (anim != null) anim.Update(seconds);
        }

        void Update()
        {
            if (npc == null || route == null || route.Length == 0) return;
            var day = DayNight.I;
            bool night = day != null && day.IsNight;
            if (night)
            {
                if (npc.gameObject.activeSelf) npc.gameObject.SetActive(false);
                return;
            }
            if (!npc.gameObject.activeSelf) npc.gameObject.SetActive(true);
            if (npc.IsMoving || npc.KnockedDown) return;
            if (wait > 0f) { wait -= Time.deltaTime; return; }
            idx = (idx + 1) % route.Length;
            var p = route[idx];
            npc.WalkTo(WorldMap.Ground(new Vector2(p.x, p.z)));
            wait = 1.6f;
        }

        void LateUpdate()
        {
            if (anim == null || npc == null || !npc.gameObject.activeInHierarchy) return;
            float dt = Time.deltaTime;
            var p = npc.transform.position;
            float speed = 0f;
            if (hasLast && dt > 0.0001f)
            {
                var v = p - last; v.y = 0f;
                speed = v.magnitude / dt;
                if (speed > 12f) speed = 0f;
            }
            last = p; hasLast = true;

            string want = speed > 3.2f && run != null ? "run" : speed > 0.18f && walk != null ? "walk" : "idle";
            if (want != mode)
            {
                mode = want;
                var c = want == "run" ? run : want == "walk" ? walk : idle != null ? idle : walk;
                if (c != null && anim.runtimeAnimatorController != c) anim.runtimeAnimatorController = c;
            }
            if (want == "idle") anim.speed = idle != null ? 1f : 0f;
            else if (want == "run") anim.speed = Mathf.Clamp(speed / 3.5f, 0.75f, 1.55f);
            else anim.speed = Mathf.Clamp(speed / Mathf.Max(0.4f, stride), 0.65f, 1.55f);

            if (!scaled)
            {
                float h = Height();
                if (h > 2.15f || (h > 0.25f && h < 1.45f)) model.localScale = Vector3.one * (1.8f / h);
                if (h > 0.25f) scaled = true;
            }
            if (!planted && ++plantWait >= 3)
            {
                float min = float.PositiveInfinity;
                foreach (var r in model.GetComponentsInChildren<Renderer>(true))
                    if (r.enabled) min = Mathf.Min(min, r.bounds.min.y);
                if (min < 10000f)
                {
                    model.position += Vector3.up * (npc.transform.position.y - min - 0.02f);
                    planted = true;
                }
            }
        }

        float Height()
        {
            bool any = false;
            Bounds b = new Bounds();
            foreach (var r in model.GetComponentsInChildren<Renderer>(true))
            {
                if (!r.enabled) continue;
                if (!any) { b = r.bounds; any = true; }
                else b.Encapsulate(r.bounds);
            }
            return any ? b.size.y : 0f;
        }
    }
}
