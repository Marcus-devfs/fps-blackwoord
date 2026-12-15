using System;
using System.Collections;
using UnityEngine;

namespace TheLastCounty
{
    /// <summary>
    /// Hands lab (-tlcHandsLab): a short run that only draws the three weapons and photographs the first-person arms
    /// from the player's eye and from four outside angles (viewmodel layer only), with the IK numbers in the log.
    /// Used to fix the long-gun grips without walking the whole story.
    /// </summary>
    public partial class SmokeTest
    {
        static bool HandsLabMode
        {
            get { foreach (var a in Environment.GetCommandLineArgs()) if (string.Equals(a, "-tlcHandsLab", StringComparison.OrdinalIgnoreCase)) return true; return false; }
        }

        static IEnumerator HandsLab(string dir)
        {
            var P = PlayerController.I; var hub = P != null ? P.Weapons : null;
            if (hub == null) { Debug.LogError("TLC_SMOKE hands lab: no player/weapons"); yield break; }
            bool shots = !string.IsNullOrEmpty(dir);
            if (shots) System.IO.Directory.CreateDirectory(dir);
            DayNight.I?.SetHour(11f);
            P.Teleport(P.SpawnPoint, 90f);
            yield return Wait(1f);
            hub.Give(1); hub.Give(2);
            var eye = P.cam.transform;
            var lab = new GameObject("HandsLabCam").AddComponent<Camera>();
            lab.enabled = false;
            lab.cullingMask = 1 << Layers.Viewmodel;
            lab.clearFlags = CameraClearFlags.SolidColor; lab.backgroundColor = new Color(0.36f, 0.4f, 0.46f);
            lab.nearClipPlane = 0.01f; lab.farClipPlane = 10f; lab.fieldOfView = 40f;
            var views = new (string n, Vector3 at)[] { ("right", new Vector3(0.75f, 0.0f, 0.25f)), ("left", new Vector3(-0.75f, 0.0f, 0.25f)), ("top", new Vector3(0.05f, 0.7f, 0.15f)), ("below", new Vector3(0.1f, -0.7f, 0.35f)), ("front", new Vector3(0.05f, -0.05f, 1.3f)) };
            for (int s = 0; s < 3; s++)
            {
                hub.Equip(s);
                yield return Wait(1.2f);
                { float bt = 0f, bend = Time.realtimeSinceStartup + 20f; while (hub.Current != null && hub.Current.Busy && bt < 3f && Time.realtimeSinceStartup < bend) { bt += Time.deltaTime; yield return null; } }
                yield return Wait(0.5f);
                var comp = hub.Current as Component;
                var arms = comp != null ? comp.GetComponentInChildren<FpsArms>(true) : null;
                Debug.Log("TLC_SMOKE hands slot=" + s + " " + (arms != null ? arms.DebugReport(eye) : "no arms"));
                if (comp != null)
                {
                    foreach (var t in comp.GetComponentsInChildren<Transform>(true))
                        if (t.name.StartsWith("Grip") || t.name.Contains("Pump") || t.name.Contains("pump") || t.name == "GunRoot")
                            Debug.Log("TLC_SMOKE hands slot=" + s + " node " + t.name + " eye=" + eye.InverseTransformPoint(t.position).ToString("0.000") + " parent=" + (t.parent != null ? t.parent.name : "-"));
                    var rends = comp.GetComponentsInChildren<Renderer>(false);
                    foreach (var r in rends)
                        if (!(r is SkinnedMeshRenderer))
                        {
                            var b = r.bounds;
                            Debug.Log("TLC_SMOKE hands slot=" + s + " mesh " + r.name + " eyeMin=" + eye.InverseTransformPoint(b.min).ToString("0.000") + " eyeMax=" + eye.InverseTransformPoint(b.max).ToString("0.000"));
                        }
                }
                if (!shots) continue;
                Capture(System.IO.Path.Combine(dir, "h" + s + "_eye.png"));
                Vector3 look = eye.TransformPoint(new Vector3(0.08f, -0.12f, 0.38f));
                foreach (var v in views)
                {
                    lab.transform.position = eye.TransformPoint(v.at);
                    lab.transform.rotation = Quaternion.LookRotation(look - lab.transform.position, v.n == "top" || v.n == "below" ? eye.forward : eye.up);
                    Render(lab, System.IO.Path.Combine(dir, "h" + s + "_" + v.n + ".png"));
                }
                // close to the right hand and to the left hand
                if (arms != null)
                {
                    foreach (var h in new[] { ("handR", arms.HandR, new Vector3(0.35f, 0.12f, -0.05f)), ("handL", arms.HandL, new Vector3(-0.35f, 0.12f, 0.05f)) })
                    {
                        Vector3 c = h.Item2.position;
                        lab.transform.position = c + eye.TransformDirection(h.Item3);
                        lab.transform.rotation = Quaternion.LookRotation(c - lab.transform.position, eye.up);
                        Render(lab, System.IO.Path.Combine(dir, "h" + s + "_" + h.Item1 + ".png"));
                    }
                }
            }
            UnityEngine.Object.Destroy(lab.gameObject);
            hub.Equip(0);
        }
    }
}
