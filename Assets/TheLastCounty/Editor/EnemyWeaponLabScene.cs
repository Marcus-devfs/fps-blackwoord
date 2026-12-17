using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace TheLastCounty.EditorTools
{
    /// <summary>
    /// Builds (or rebuilds) the enemy weapon test scene and plays it. The scene holds only a floor, a camera and the
    /// EnemyWeaponLab bench: the game does not boot there (GameBootstrap skips it), so no campaign, mission or save
    /// is touched. It is not added to the build.
    /// Batch: -executeMethod TheLastCounty.EditorTools.EnemyWeaponLabScene.BuildBatch
    /// </summary>
    public static class EnemyWeaponLabScene
    {
        public const string ScenePath = "Assets/TheLastCounty/Scenes/EnemyWeaponLab.unity";

        [MenuItem("The Last County/Laboratório de armas dos inimigos", priority = 5)]
        public static void BuildAndPlay()
        {
            if (EditorApplication.isPlaying) { EditorApplication.isPlaying = false; return; }
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            Build();
            EditorApplication.EnterPlaymode();
        }

        public static void BuildBatch()
        {
            bool ok = true;
            try { Build(); }
            catch (System.Exception e) { Debug.LogError("[EnemyWeaponLab] " + e); ok = false; }
            if (Application.isBatchMode) EditorApplication.Exit(ok ? 0 : 1);
        }

        static void Build()
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            var ground = GameObject.CreatePrimitive(PrimitiveType.Plane);
            ground.name = "Chao";
            ground.transform.position = new Vector3(0f, 0f, 2f);
            ground.transform.localScale = new Vector3(5f, 1f, 5f);
            var shader = Shader.Find("Universal Render Pipeline/Lit");
            if (shader != null)
            {
                var mat = new Material(shader) { name = "LabFloor" };
                mat.SetColor("_BaseColor", new Color(0.5f, 0.47f, 0.42f));
                mat.SetFloat("_Smoothness", 0.06f);
                ground.GetComponent<Renderer>().sharedMaterial = mat;
            }

            // a few posts at known distances, for scale (1 m apart along the firing line)
            for (int i = 1; i <= 3; i++)
            {
                var post = GameObject.CreatePrimitive(PrimitiveType.Cube);
                post.name = "Marco_" + (i * 4) + "m";
                post.transform.position = new Vector3(-7.5f, 0.5f, i * 4f);
                post.transform.localScale = new Vector3(0.1f, 1f, 0.1f);
            }

            var cam = new GameObject("Lab Camera").AddComponent<Camera>();
            cam.tag = "MainCamera";
            cam.gameObject.AddComponent<AudioListener>();
            cam.transform.position = new Vector3(7f, 3.2f, 7f);
            cam.transform.LookAt(new Vector3(0f, 1.1f, -3f));

            EnemyWeaponLab.ApplyLighting();
            var lab = new GameObject("EnemyWeaponLab").AddComponent<EnemyWeaponLab>();
            lab.standalone = true;

            EditorSceneManager.SaveScene(scene, ScenePath);
            AssetDatabase.Refresh();
            Debug.Log("[EnemyWeaponLab] cena salva em " + ScenePath);
        }
    }
}
