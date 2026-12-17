using System.Collections;
using System.Collections.Generic;
using System.Text;
using UnityEngine;

namespace TheLastCounty
{
    /// <summary>
    /// Test bench for the armed men: one row per gun (pistol, shotgun, rifle) and one column per state
    /// (low ready, aiming, firing, reloading, walking). The men are the real enemy bodies (EnemyBodies.BuildHuman
    /// with the same gun hold), but without EnemyBase: no AI, no damage, no missions, no saves.
    ///
    /// Two uses:
    ///   - the standalone scene Assets/TheLastCounty/Scenes/EnemyWeaponLab.unity (menu The Last County &gt;
    ///     Laboratório de armas dos inimigos): builds its own sound bank and effects, never boots the game;
    ///   - the smoke test (-tlcEnemyLab), which builds the bench inside the running game and photographs it.
    ///
    /// Standalone controls: WASD + right mouse button to fly, 1/2/3 to jump to a gun row, scroll to change
    /// view, R to make everyone reload, Space to pause/resume fire.
    /// </summary>
    public class EnemyWeaponLab : MonoBehaviour
    {
        public enum Mode { LowReady, Aim, Fire, Reload, Walk }
        public static readonly NpcGun[] Guns = { NpcGun.Pistol, NpcGun.Shotgun, NpcGun.Rifle };
        public static readonly Mode[] Modes = { Mode.LowReady, Mode.Aim, Mode.Fire, Mode.Reload, Mode.Walk };
        public const float ColSpacing = 2.4f, RowSpacing = 3.2f, TargetDistance = 14f;

        /// <summary>True in the standalone scene: GameBootstrap stays out of it.</summary>
        public bool standalone = true;
        public bool fire = true;
        public Transform target;

        public class Actor
        {
            public NpcGun kind; public Mode mode;
            public Transform root; public EnemyRig rig; public EnemyGunHold gun;
            public Vector3 home; public float next, walkPhase; public int shots;
        }
        public readonly List<Actor> Actors = new List<Actor>();
        public string Status { get; private set; } = "";

        Camera cam; float camYaw, camPitch; int view;
        bool built;

        // ------------------------------------------------------------------ setup

        IEnumerator Start()
        {
            if (!standalone) yield break;
            ApplyLighting();
            yield return EnsureSystems();
            Build();
            SetupCamera();
        }

        /// <summary>Sound bank and effects for the standalone scene (the game builds its own on boot).</summary>
        public static IEnumerator EnsureSystems()
        {
            if (AudioManager.I == null || SoundBank.I == null)
            {
                var audioGo = new GameObject("Audio");
                if (AudioManager.I == null) audioGo.AddComponent<AudioManager>();
                var bank = SoundBank.I != null ? SoundBank.I : audioGo.AddComponent<SoundBank>();
                yield return bank.Generate(p => { });
            }
            if (FX.I == null)
            {
                var fx = new GameObject("FX").AddComponent<FX>();
                fx.Init();
            }
        }

        /// <summary>Builds the bench (idempotent). The rows face <see cref="target"/>, placed in front of the bench when missing.</summary>
        public void Build()
        {
            if (built) return;
            built = true;
            if (target == null)
            {
                target = new GameObject("LabTarget").transform;
                target.SetParent(transform, false);
                target.localPosition = new Vector3(0f, 1.75f, TargetDistance);
                var dummy = GameObject.CreatePrimitive(PrimitiveType.Capsule);
                dummy.name = "TargetDummy";
                Object.Destroy(dummy.GetComponent<Collider>());
                dummy.transform.SetParent(target, false);
                dummy.transform.localPosition = new Vector3(0f, -0.85f, 0f);
                dummy.transform.localScale = new Vector3(0.5f, 0.9f, 0.5f);
            }
            var sb = new StringBuilder();
            for (int r = 0; r < Guns.Length; r++)
                for (int c = 0; c < Modes.Length; c++)
                {
                    var a = Spawn(Guns[r], Modes[c], r, c);
                    if (a != null) Actors.Add(a);
                    else sb.Append(" falhou:" + Guns[r] + "/" + Modes[c]);
                }
            Status = "atores=" + Actors.Count + sb;
            Debug.Log("[EnemyWeaponLab] " + Status + "\n" + NpcGuns.LastReport);
        }

        static readonly string[] Bodies = { "guard0", "guard1", "thug0", "thug1", "thug2", "lyle" };

        Actor Spawn(NpcGun kind, Mode mode, int row, int col)
        {
            var go = new GameObject("Lab_" + kind + "_" + mode);
            go.transform.SetParent(transform, false);
            Vector3 local = new Vector3((col - (Modes.Length - 1) * 0.5f) * ColSpacing, 0f, -row * RowSpacing);
            go.transform.localPosition = local;
            EnemyRig rig = null;
            for (int i = 0; i < Bodies.Length && rig == null; i++)
            {
                string id = Bodies[(row * Modes.Length + col + i) % Bodies.Length];
                rig = EnemyBodies.BuildHuman(go.transform, id, 1f, false, true, false, true, kind);
            }
            if (rig == null || rig.gun == null) { Object.Destroy(go); return null; }
            EnemyBodies.DisableShadowsOnSmallParts(go.transform);
            rig.gun.aimAt = target;
            rig.gun.aimOffset = Vector3.zero;
            Face(go.transform, target.position);
            return new Actor { kind = kind, mode = mode, root = go.transform, rig = rig, gun = rig.gun, home = go.transform.position, next = 1f + col * 0.23f + row * 0.11f };
        }

        static void Face(Transform t, Vector3 at)
        {
            Vector3 d = at - t.position; d.y = 0f;
            if (d.sqrMagnitude > 1e-4f) t.rotation = Quaternion.LookRotation(d);
        }

        // ------------------------------------------------------------------ drive

        void Update()
        {
            if (!built) return;
            float dt = Time.deltaTime, now = Time.time;
            if (standalone) Controls(dt);
            foreach (var a in Actors)
            {
                if (a.root == null || a.gun == null) continue;
                switch (a.mode)
                {
                    case Mode.LowReady:
                        a.rig.Animate(0f, 0f, dt, false);
                        break;
                    case Mode.Aim:
                        a.rig.Animate(0f, 0f, dt, true);
                        break;
                    case Mode.Fire:
                        a.rig.Animate(0f, 0f, dt, true);
                        if (fire && now >= a.next && !a.gun.Reloading && !a.gun.Cycling) { Shoot(a); a.next = now + 1.15f; }
                        break;
                    case Mode.Reload:
                        a.rig.Animate(0f, 0f, dt, false);
                        if (now >= a.next && !a.gun.Reloading) { a.gun.LabReload(); a.next = now + 1.2f; }
                        if (a.gun.Reloading) a.next = Mathf.Max(a.next, now + 1.2f);
                        break;
                    case Mode.Walk:
                        // 2.4 m back and forth across the row, gun at low ready, facing the way he walks
                        a.walkPhase += dt * 0.5f;
                        float s = Mathf.PingPong(a.walkPhase, 1f);
                        Vector3 side = transform.right * 1.2f;
                        Vector3 p = a.home - side + side * 2f * Mathf.SmoothStep(0f, 1f, s);
                        Vector3 v = p - a.root.position;
                        if (v.sqrMagnitude > 1e-6f) a.root.rotation = Quaternion.Slerp(a.root.rotation, Quaternion.LookRotation(new Vector3(v.x, 0f, v.z)), dt * 6f);
                        a.root.position = p;
                        a.rig.Animate(v.magnitude / Mathf.Max(dt, 1e-4f) / 5f, 0f, dt, false);
                        break;
                }
            }
        }

        void Shoot(Actor a)
        {
            Vector3 m = a.gun.muzzle != null ? a.gun.muzzle.position : a.root.position + Vector3.up * 1.4f;
            Vector3 dir = a.gun.muzzle != null ? a.gun.muzzle.forward : a.root.forward;
            FX.WorldMuzzle(m, dir);
            SoundBank.I?.PlayNpcShot(a.kind, m);
            a.gun.OnShot();
            a.shots++;
        }

        public void ReloadAll() { foreach (var a in Actors) if (a.gun != null) a.gun.LabReload(); }

        public string Report()
        {
            var sb = new StringBuilder();
            foreach (var a in Actors)
                if (a.gun != null) sb.AppendLine(a.kind + "/" + a.mode + ": " + a.gun.DebugReport() + " tiros=" + a.shots);
            return sb.ToString();
        }

        /// <summary>World centre of a row (0 pistol, 1 shotgun, 2 rifle), at chest height.</summary>
        public Vector3 RowCentre(int row) => transform.TransformPoint(new Vector3(0f, 1.3f, -row * RowSpacing));

        // ------------------------------------------------------------------ standalone scene

        public static void ApplyLighting()
        {
            var sunGo = GameObject.Find("Lab Sun");
            if (sunGo == null) { sunGo = new GameObject("Lab Sun"); sunGo.AddComponent<Light>().type = LightType.Directional; }
            var sun = sunGo.GetComponent<Light>();
            sun.color = new Color(1f, 0.9f, 0.8f); sun.intensity = 1.2f; sun.shadows = LightShadows.Soft;
            sun.shadowBias = 0.03f; sun.shadowNormalBias = 0.3f;
            sunGo.transform.rotation = Quaternion.Euler(38f, -30f, 0f);
            RenderSettings.sun = sun;
            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = new Color(0.55f, 0.62f, 0.7f);
            RenderSettings.ambientEquatorColor = new Color(0.45f, 0.4f, 0.34f);
            RenderSettings.ambientGroundColor = new Color(0.2f, 0.17f, 0.13f);
            RenderSettings.fog = false;
        }

        void SetupCamera()
        {
            cam = Camera.main;
            if (cam == null)
            {
                cam = new GameObject("Lab Camera").AddComponent<Camera>();
                cam.tag = "MainCamera";
            }
            if (cam.GetComponent<AudioListener>() == null && FindAnyObjectByType<AudioListener>() == null) cam.gameObject.AddComponent<AudioListener>();
            cam.nearClipPlane = 0.03f; cam.fieldOfView = 50f;
            SetView(0);
        }

        /// <summary>Preset views: 0 whole bench from the front-right, 1-3 one gun row from the side, 4 from the target.</summary>
        void SetView(int v)
        {
            view = (v % 5 + 5) % 5;
            if (cam == null) return;
            Vector3 pos, look;
            if (view == 0) { pos = transform.TransformPoint(new Vector3(7f, 3.2f, 7f)); look = transform.TransformPoint(new Vector3(0f, 1.1f, -RowSpacing)); }
            else if (view <= 3) { int r = view - 1; pos = RowCentre(r) + transform.right * 5.5f + transform.forward * 2.2f + Vector3.up * 0.2f; look = RowCentre(r); }
            else { pos = target.position + Vector3.up * 0.1f; look = transform.TransformPoint(new Vector3(0f, 1.3f, -RowSpacing)); }
            cam.transform.position = pos;
            cam.transform.rotation = Quaternion.LookRotation(look - pos);
            var e = cam.transform.eulerAngles; camYaw = e.y; camPitch = e.x > 180f ? e.x - 360f : e.x;
        }

        void Controls(float dt)
        {
            if (cam == null) return;
            int slot = GameInput.WeaponSlotPressed;
            if (slot > 0) SetView(slot);
            int sc = GameInput.WeaponScroll;
            if (sc != 0) SetView(view + sc);
            if (GameInput.ReloadPressed) ReloadAll();
            if (GameInput.JumpPressed) fire = !fire;
            if (GameInput.AimHeld)
            {
                var d = GameInput.LookDelta;
                camYaw += d.x * 2f; camPitch = Mathf.Clamp(camPitch - d.y * 2f, -80f, 80f);
                cam.transform.rotation = Quaternion.Euler(camPitch, camYaw, 0f);
            }
            var mv = GameInput.Move;
            float sp = GameInput.SprintHeld ? 8f : 3f;
            cam.transform.position += (cam.transform.forward * mv.y + cam.transform.right * mv.x) * sp * dt;
        }

        void OnGUI()
        {
            if (!standalone) return;
            GUI.Label(new Rect(12, 10, 900, 22), "Laboratório de armas dos inimigos — linhas: pistola, escopeta, rifle | colunas: pronto baixo, mirando, atirando, recarregando, andando");
            GUI.Label(new Rect(12, 30, 900, 22), "1/2/3 linha · roda do mouse: vista · botão direito + WASD: voar · R: recarregar todos · Espaço: tiro " + (fire ? "ligado" : "pausado"));
        }
    }
}
