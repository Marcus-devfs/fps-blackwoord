using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace TheLastCounty
{
    /// <summary>
    /// Realism &amp; Immersion 1.0: Harper's whole body, and the choice of first or third person (key X, GameInput.ViewPressed).
    /// The same body is used in both views: in first person it only casts Harper's shadow (the arms and gun stay on the
    /// viewmodel camera); in third person the camera sits over the right shoulder of the pitch pivot, pulled in by walls,
    /// and the body carries a copy of the gun in hand. Position, inventory, weapons and health are the controller's own,
    /// so nothing is duplicated: only what is drawn changes.
    /// </summary>
    public class PlayerView : MonoBehaviour
    {
        public static PlayerView I;
        public static bool Third { get; private set; }
        public HumanAnimator Anim => anim;
        PlayerController p;
        HumanBody body; HumanAnimator anim;
        Renderer[] bodyR;
        // first person: a second copy of the body, drawn without head and arms (the viewmodel arms are Harper's own),
        // so looking down shows the torso, legs and boots; the full body above only casts the shadow
        HumanBody fpBody; HumanAnimator fpAnim; Renderer[] fpR;
        float dist;                                  // current camera pull-back (eased)
        Transform prop; string propOf;
        readonly Dictionary<string, Transform> props = new Dictionary<string, Transform>();
        static readonly Vector3 Shoulder = new Vector3(0.42f, 0.18f, -2.35f), ShoulderAim = new Vector3(0.48f, 0.1f, -1.25f);
        const int CamMask = ~((1 << Layers.Player) | (1 << Layers.Viewmodel) | (1 << 2));

        public static void Attach(PlayerController pc)
        {
            if (pc == null || pc.GetComponent<PlayerView>() != null) return;
            I = pc.gameObject.AddComponent<PlayerView>();
            I.p = pc;
            Third = PlayerPrefs.GetInt("view3p", 0) == 1;
        }

        void Start()
        {
            if (!CharacterModels.Has("harper")) return;
            body = CharacterModels.Spawn("harper", transform);
            if (body == null) return;
            body.name = "HarperCorpo";
            anim = HumanAnimator.Attach(body, transform);
            anim.SetClips("idle", "walk", "run");
            bodyR = body.GetComponentsInChildren<Renderer>(true);
            fpBody = CharacterModels.Spawn("harper", transform);
            if (fpBody != null)
            {
                fpBody.name = "HarperCorpoPrimeiraPessoa";
                fpAnim = HumanAnimator.Attach(fpBody, transform);
                fpAnim.SetClips("idle", "walk", "run");
                foreach (var n in new[] { "head", "upperarm01.L", "upperarm01.R" })
                {
                    var b = fpBody.B(n);
                    if (b != null) b.localScale = Vector3.one * 0.001f;   // collapses the head (hair, eyes) and both arms
                }
                fpR = fpBody.GetComponentsInChildren<Renderer>(true);
                foreach (var r in fpR) { r.shadowCastingMode = ShadowCastingMode.Off; r.receiveShadows = true; }
            }
            Apply();
        }

        /// <summary>Distance from the camera to Harper's eyes along the view (interaction rays start there in third person).</summary>
        public static float EyeOffset(Transform cam)
        {
            if (!Third || I == null || I.p == null || I.p.head == null) return 0f;
            return Mathf.Max(0f, Vector3.Dot(I.p.head.position - cam.position, cam.forward));
        }

        public void Toggle()
        {
            Third = !Third;
            PlayerPrefs.SetInt("view3p", Third ? 1 : 0);
            UIManager.I?.Notify(Third ? "Câmera: terceira pessoa (X alterna)" : "Câmera: primeira pessoa");
            Apply();
        }

        void Apply()
        {
            bool show = Third && !p.InVehicle;
            if (bodyR != null)
                foreach (var r in bodyR)
                {
                    if (r == null) continue;
                    r.enabled = !p.InVehicle;
                    r.shadowCastingMode = show ? ShadowCastingMode.On : ShadowCastingMode.ShadowsOnly;   // first person: only the shadow
                }
            if (fpR != null) foreach (var r in fpR) if (r != null) r.enabled = !show && !p.InVehicle && !p.Mounted;
            if (p.viewCam != null) p.viewCam.enabled = !show;
            if (!show && p.cam != null) p.cam.transform.localPosition = Vector3.zero;
        }

        bool lastVeh, lastMounted;
        void LateUpdate()
        {
            if (p == null) return;
            if (GameInput.ViewPressed && !GameInput.BlockGameplay && !p.InVehicle && !p.IsDead) Toggle();
            if (p.InVehicle != lastVeh) { lastVeh = p.InVehicle; Apply(); }
            if (anim != null)
            {
                anim.crouched = p.IsCrouching || p.Mounted;
                var w = p.Weapons != null ? p.Weapons.Current : null;
                bool armed = w != null && !w.Holstered;
                anim.aiming = armed;
                body.transform.localPosition = new Vector3(0f, p.Mounted ? p.MountLift : 0f, p.Mounted ? -0.1f : 0f);
                if (fpAnim != null)
                {
                    fpAnim.crouched = anim.crouched; fpAnim.aiming = anim.aiming;
                    // a little behind the eyes, so the chest is in front of the camera when looking down, never around it
                    fpBody.transform.localPosition = new Vector3(0f, 0f, p.IsCrouching ? -0.32f : -0.2f);
                    if (p.Mounted != lastMounted) { lastMounted = p.Mounted; Apply(); }
                }
                Prop(armed && Third && !p.InVehicle ? w : null);
            }
            if (!Third || p.InVehicle || p.cam == null) { dist = 0f; return; }
            // over the shoulder, closer when aiming, pulled in by whatever stands behind
            bool aimNow = p.IsAiming;
            Vector3 want = aimNow ? ShoulderAim : Shoulder;
            var head = p.head;
            Vector3 dir = head.TransformDirection(want);
            float len = dir.magnitude;
            float allowed = len;
            if (Physics.SphereCast(head.position, 0.22f, dir / len, out var hit, len, CamMask, QueryTriggerInteraction.Ignore))
                allowed = Mathf.Max(0.15f, hit.distance - 0.05f);
            float k = 1f - Mathf.Exp(-Time.unscaledDeltaTime * (allowed < dist ? 30f : 7f));
            dist = Mathf.Lerp(dist <= 0f ? allowed : dist, allowed, k);
            p.cam.transform.position = head.position + dir / len * dist;
            // too close to the body (tight corners): hide it rather than look through it
            bool near = dist < 0.75f;
            if (bodyR != null) foreach (var r in bodyR) if (r != null) r.shadowCastingMode = near ? ShadowCastingMode.ShadowsOnly : ShadowCastingMode.On;
            if (prop != null) prop.gameObject.SetActive(!near && prop.gameObject.activeSelf);
            // the gun in Harper's hand points where the camera aims
            if (prop != null && prop.gameObject.activeSelf && body.handR != null)
            {
                Vector3 aimAt = p.cam.transform.position + p.cam.transform.forward * 40f;
                if (Physics.Raycast(p.cam.transform.position, p.cam.transform.forward, out var ah, 200f, CamMask, QueryTriggerInteraction.Ignore)) aimAt = ah.point;
                prop.position = body.handR.position + body.handR.TransformVector(new Vector3(0f, 0.03f, 0.02f));
                prop.rotation = Quaternion.LookRotation(aimAt - prop.position, Vector3.up);
            }
        }

        /// <summary>A static copy of the drawn weapon's meshes (no scripts, lights or effects), carried by the third-person body.</summary>
        void Prop(IFirearm w)
        {
            string key = w != null ? ((Component)w).name : null;
            if (key == propOf) { if (prop != null) prop.gameObject.SetActive(key != null); return; }
            if (prop != null) prop.gameObject.SetActive(false);
            propOf = key; prop = null;
            if (key == null) return;
            if (!props.TryGetValue(key, out prop))
            {
                var src = ((Component)w).transform;
                var root = new GameObject("Arma3P_" + key).transform;
                root.SetParent(transform, false);
                // the gun's own frame: its barrel looks down the camera's forward when held in first person
                var frame = p.cam != null ? p.cam.transform : src;
                foreach (var mf in src.GetComponentsInChildren<MeshFilter>(true))
                {
                    var mr = mf.GetComponent<MeshRenderer>();
                    if (mr == null || mf.sharedMesh == null || mr.GetComponentInParent<FpsArms>() != null) continue;
                    var c = new GameObject(mf.name);
                    c.transform.SetParent(root, false);
                    c.transform.localPosition = Quaternion.Inverse(frame.rotation) * (mf.transform.position - src.position);
                    c.transform.localRotation = Quaternion.Inverse(frame.rotation) * mf.transform.rotation;
                    c.transform.localScale = mf.transform.lossyScale;
                    c.AddComponent<MeshFilter>().sharedMesh = mf.sharedMesh;
                    var r = c.AddComponent<MeshRenderer>(); r.sharedMaterials = mr.sharedMaterials; r.shadowCastingMode = ShadowCastingMode.On;
                }
                props[key] = prop = root;
            }
            prop.gameObject.SetActive(true);
        }
    }
}
