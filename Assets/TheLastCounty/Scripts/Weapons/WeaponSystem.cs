using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace TheLastCounty
{
    /// <summary>Common contract of every first-person firearm, so the hub, HUD and inventory treat them alike.</summary>
    public interface IFirearm
    {
        string DisplayName { get; }
        string AmmoName { get; }
        int Mag { get; set; }
        int MagSize { get; }
        int Reserve { get; }
        bool Aiming { get; }
        bool Reloading { get; }
        bool Busy { get; }
        /// <summary>True once the holster animation finished and the weapon is put away.</summary>
        bool Holstered { get; }
        void Draw();
        void Holster();
        void HolsterInstant();
        void SetMountedLight(bool on);
        /// <summary>The lamp under the barrel (its lens looks along +Z).</summary>
        Transform MountLight { get; }
        void RefillOnRespawn();
        GameObject Go { get; }
    }

    /// <summary>Static catalogue of the weapons the player can own (slot order = keys 1, 2, 3).</summary>
    public static class WeaponCatalog
    {
        public const int Pistol = 0, Shotgun = 1, Rifle = 2, Count = 3;
        public static readonly string[] Names = { "Pistola .45", "Escopeta calibre 12", "Rifle de caça .30-06" };
        public static readonly string[] Ids = { "pistol", "shotgun", "rifle" };
        public static int IndexOf(string id) { for (int i = 0; i < Ids.Length; i++) if (Ids[i] == id) return i; return -1; }
    }

    /// <summary>
    /// Player equipment state: unarmed (default), one drawn firearm, and the flashlight. Handles draw/holster
    /// transitions (the current weapon is put away before the next comes out), slot keys, the in-hand
    /// flashlight when unarmed, and the light mounted on a drawn weapon.
    /// Keys: Q draw/holster · 1/2/3 choose weapon · mouse wheel cycles · F flashlight.
    /// </summary>
    public class WeaponHub : MonoBehaviour
    {
        public static WeaponHub I;
        /// <summary>Raised on every player shot with the weapon's slot (the third-person body kicks its gun).</summary>
        public static event System.Action<int> Fired;
        public static void NotifyFired(int slot) { Fired?.Invoke(slot); }
        PlayerController owner;
        readonly IFirearm[] slots = new IFirearm[WeaponCatalog.Count];
        readonly bool[] owned = new bool[WeaponCatalog.Count];
        HandLight handLight;
        int current = -1, pending = -1, last = WeaponCatalog.Pistol;
        float hintT;

        public IFirearm Current => current >= 0 ? slots[current] : null;
        public bool Armed => current >= 0;
        public int CurrentSlot => current;
        public bool Owns(int slot) => slot >= 0 && slot < owned.Length && owned[slot];
        public IFirearm Slot(int i) => slots[i];

        public static WeaponHub Create(PlayerController p, Transform holder)
        {
            var hub = p.gameObject.AddComponent<WeaponHub>();
            hub.owner = p;
            I = hub;
            var pgo = holder.NewChild("Pistol").gameObject;
            var pistol = pgo.AddComponent<Pistol>();
            pistol.Init(p, pgo.transform);
            hub.slots[WeaponCatalog.Pistol] = pistol;
            hub.owned[WeaponCatalog.Pistol] = true;
            p.pistol = pistol;
            var sg = holder.NewChild("Shotgun").gameObject.AddComponent<LongGun>();
            sg.Init(p, LongGun.Kind.Shotgun);
            hub.slots[WeaponCatalog.Shotgun] = sg;
            var rf = holder.NewChild("Rifle").gameObject.AddComponent<LongGun>();
            rf.Init(p, LongGun.Kind.Rifle);
            hub.slots[WeaponCatalog.Rifle] = rf;
            hub.handLight = holder.NewChild("HandLight").gameObject.AddComponent<HandLight>();
            hub.handLight.Init(p);
            if (p.cam != null) holder.gameObject.AddComponent<ViewmodelShade>().Init(p.cam.transform);
            // the game starts unarmed: everything holstered
            foreach (var s in hub.slots) s.HolsterInstant();
            return hub;
        }

        void Update()
        {
            if (owner == null) return;
            bool playing = GameManager.I == null || GameManager.I.State == GameState.Playing;
            bool canAct = playing && owner.InputEnabled && !owner.IsDead && !GameInput.BlockGameplay && !owner.InVehicle;

            if (canAct)
            {
                if (GameInput.HolsterPressed)
                {
                    if (Armed || pending >= 0) HolsterAll(); else Equip(last);
                }
                int slot = GameInput.WeaponSlotPressed - 1;
                if (slot >= 0)
                {
                    if (!owned[slot]) UIManager.I?.Notify("Você não tem: " + WeaponCatalog.Names[slot]);
                    else if (slot == current && pending < 0) HolsterAll();
                    else Equip(slot);
                }
                int sc = GameInput.WeaponScroll;
                if (sc != 0 && (Armed || pending >= 0)) Cycle(sc);
                // pulling the trigger while unarmed draws the last weapon instead of doing nothing
                if (!Armed && pending < 0 && GameInput.FirePressed && owner.Focus == null)
                {
                    Equip(last);
                    if (hintT <= 0f) { UIManager.I?.Notify("[Q] sacar / guardar a arma   ·   [1][2][3] trocar"); hintT = 30f; }
                }
            }
            hintT -= Time.deltaTime;

            // switching: wait for the current weapon to finish its holster animation, then draw the next one
            if (pending >= 0 && (current < 0 || slots[current].Holstered))
            {
                current = pending; pending = -1;
                slots[current].Draw();
                AudioManager.UI(SoundBank.I?.Draw, 0.55f, Random.Range(0.95f, 1.05f));
            }
            else if (pending == -2 && current >= 0 && slots[current].Holstered)
            {
                current = -1; pending = -1;
            }

            bool lightOn = owner.FlashlightOn;
            for (int i = 0; i < slots.Length; i++) slots[i].SetMountedLight(lightOn && i == current);
            if (handLight != null) handLight.Show(lightOn && current < 0 && pending < 0 && !owner.InVehicle);
        }

        void Cycle(int dir)
        {
            int start = pending >= 0 ? pending : current;
            for (int k = 1; k <= WeaponCatalog.Count; k++)
            {
                int i = ((start + dir * k) % WeaponCatalog.Count + WeaponCatalog.Count) % WeaponCatalog.Count;
                if (owned[i]) { if (i != start) Equip(i); return; }
            }
        }

        /// <summary>First person: the lens the light comes out of now (torch in hand or lamp under the gun), or null.</summary>
        public Transform LightLens => current >= 0 ? (slots[current].MountLight != null && slots[current].MountLight.gameObject.activeInHierarchy ? slots[current].MountLight : null)
                                                  : (handLight != null && handLight.gameObject.activeInHierarchy ? handLight.Lens : null);

        public void Equip(int slot)
        {
            if (!owned[slot]) return;
            last = slot;
            if (current == slot && pending < 0) return;
            pending = slot;
            if (current >= 0 && !slots[current].Holstered)
            {
                slots[current].Holster();
                AudioManager.UI(SoundBank.I?.Holster, 0.45f, Random.Range(0.95f, 1.05f));
            }
        }

        public void HolsterAll()
        {
            if (current < 0) { pending = -1; return; }
            slots[current].Holster();
            AudioManager.UI(SoundBank.I?.Holster, 0.45f, Random.Range(0.95f, 1.05f));
            pending = -2;
        }

        /// <summary>Puts the weapon away at once (conversations, cutscenes, getting into the car).</summary>
        public void HolsterNow()
        {
            foreach (var s in slots) s.HolsterInstant();
            current = -1; pending = -1;
        }

        public void Give(int slot, bool announce = true)
        {
            bool had = owned[slot];
            owned[slot] = true;
            if (!had && announce)
            {
                UIManager.I?.Notify("Arma obtida: " + WeaponCatalog.Names[slot] + "   [" + (slot + 1) + "]");
                AudioManager.UI(SoundBank.I?.Pickup, 0.7f);
            }
        }

        public void RefillOnRespawn() { foreach (var s in slots) s.RefillOnRespawn(); }
    }

    /// <summary>Flashlight held in the right hand while unarmed (Harper's real arm, IK on the torch body).</summary>
    public class HandLight : MonoBehaviour
    {
        PlayerController owner;
        Transform torch;
        public Transform Lens { get; private set; }
        FpsArms arms;
        float showT; bool want;
        readonly Vector3 restPos = new Vector3(0.17f, -0.16f, 0.36f);

        public void Init(PlayerController p)
        {
            owner = p;
            torch = transform.NewChild("Torch");
            Mesh(torch); Lens = torch.NewChild("Lens"); Lens.localPosition = new Vector3(0f, 0f, 0.1f);
            arms = FpsArms.Create(transform, torch, Layers.Viewmodel);
            if (arms != null)
            {
                // fist around the barrel, thumb on the switch side; left arm stays down out of view
                arms.gripR.localPosition = new Vector3(0.022f, -0.01f, -0.075f);
                arms.gripR.localRotation = FpsArms.HandFrame(true, new Vector3(-0.15f, -1f, 0.25f), new Vector3(1f, 0.1f, 0f));
                arms.leftAway = 1f;
                arms.styleR = FpsArms.Grip.Fist;
            }
            gameObject.SetLayerRecursive(Layers.Viewmodel);
            foreach (var r in GetComponentsInChildren<Renderer>()) { r.shadowCastingMode = ShadowCastingMode.Off; r.receiveShadows = false; }
            gameObject.SetActive(false);
        }

        /// <summary>An aluminium police torch along +Z: knurled barrel, stepped reflector head with a crenellated bezel, lit lens.</summary>
        public static GameObject Mesh(Transform parent)
        {
            var body = Mats.Lit(new Color(0.045f, 0.045f, 0.05f), null, 1f, 0.5f, 0.55f); var grip = Mats.Lit(new Color(0.03f, 0.03f, 0.032f), null, 1f, 0.22f, 0.1f);
            var steel = Mats.Lit(new Color(0.42f, 0.42f, 0.44f), null, 1f, 0.62f, 0.85f); var lens = Mats.Emissive(new Color(1f, 0.97f, 0.88f), new Color(6f, 5.5f, 4.6f));
            var mb = new MeshBuilder(); var q = Quaternion.Euler(90, 0, 0); const int S = 32;
            mb.Cylinder(body, new Vector3(0, 0, -0.12f), 0.15f, 0.0158f, 0.0158f, S, true, q);
            for (int i = 0; i < 9; i++) mb.Cylinder(grip, new Vector3(0, 0, -0.108f + i * 0.0115f), 0.0075f, 0.0167f, 0.0167f, S, true, q);   // rubber rings of the grip
            mb.Cylinder(body, new Vector3(0, 0, 0.03f), 0.022f, 0.0165f, 0.0245f, S, true, q);
            mb.Cylinder(body, new Vector3(0, 0, 0.052f), 0.036f, 0.0245f, 0.0265f, S, true, q);
            for (int i = 0; i < 3; i++) mb.Cylinder(grip, new Vector3(0, 0, 0.056f + i * 0.008f), 0.0035f, 0.0268f, 0.0268f, S, true, q);        // cooling fins
            mb.Cylinder(steel, new Vector3(0, 0, 0.088f), 0.008f, 0.0275f, 0.0275f, S, true, q);
            mb.Cylinder(lens, new Vector3(0, 0, 0.0955f), 0.002f, 0.0235f, 0.0235f, S, true, q);
            mb.Cylinder(steel, new Vector3(0, 0, -0.127f), 0.009f, 0.0165f, 0.0165f, S, true, q);
            mb.Cylinder(grip, new Vector3(0, 0.0158f, 0.012f), 0.0028f, 0.0062f, 0.0056f, 16, true);                                            // rubber switch
            var go = new GameObject("TorchMesh"); go.transform.SetParent(parent, false);
            go.AddComponent<MeshFilter>().sharedMesh = mb.Build("torch");
            go.AddComponent<MeshRenderer>().sharedMaterials = mb.Materials.ToArray();
            return go;
        }

        public void Show(bool on)
        {
            want = on;
            if (on && !gameObject.activeSelf) { gameObject.SetActive(true); showT = 0f; }
        }

        void Update()
        {
            float dt = Time.deltaTime;
            showT = Mathf.MoveTowards(showT, want ? 1f : 0f, dt * 4f);
            if (!want && showT <= 0f) { gameObject.SetActive(false); return; }
            float k = Mathf.SmoothStep(0f, 1f, showT);
            float t = Time.time;
            float spd = owner != null ? owner.Speed01 : 0f;
            Vector3 bob = new Vector3(Mathf.Sin(t * 8f) * 0.006f, Mathf.Abs(Mathf.Cos(t * 8f)) * 0.008f, 0) * Mathf.Clamp01(spd * 1.5f);
            torch.localPosition = restPos + bob + new Vector3(0, -0.3f * (1f - k), 0);
            torch.localRotation = Quaternion.Euler(-2f + 40f * (1f - k), -4f, 0f);
            if (arms != null) arms.leftAway = 1f;
        }
    }
}
