using System;
using UnityEngine;

namespace TheLastCounty
{
    /// <summary>Base class for anything the player can use with E.</summary>
    public abstract class Interactable : MonoBehaviour
    {
        public string prompt = "Interagir";
        public bool oneShot;
        protected bool used;
        public virtual bool CanInteract => isActiveAndEnabled && !(oneShot && used);
        public bool Used => used;

        /// <summary>Loading a save: put this object in its already-used state without replaying its effects.</summary>
        public virtual void RestoreUsed()
        {
            used = true;
            var g = GetComponentInChildren<Glint>(true);
            if (g != null) Destroy(g.gameObject);
        }
        public virtual string Prompt => prompt;
        public abstract void Interact(PlayerController p);

        /// <summary>Ensures there is a trigger collider so the interaction ray can find this object.</summary>
        public void EnsureTrigger(Vector3 size, Vector3 center = default)
        {
            var bc = gameObject.AddComponent<BoxCollider>();
            bc.isTrigger = true; bc.size = size; bc.center = center;
        }
    }

    public class DoorInteractable : Interactable
    {
        public Transform pivot;
        public float openSign = 1f;
        public bool locked; public string keyId; public string lockedMessage;
        public bool isOpen;
        public DoorInteractable partner; // second panel of a double door
        float angle, target, openDir;
        Quaternion baseRot;
        float enemyCheck;

        void Start()
        {
            if (pivot == null) pivot = transform.parent;
            baseRot = pivot.localRotation;
            // choose the swing direction that opens towards the inside of the building
            Vector3 outward = pivot.forward;
            Vector3 c = GetComponent<Renderer>() != null ? GetComponent<Renderer>().bounds.center : transform.position;
            Vector3 rel = c - pivot.position;
            Vector3 a = Quaternion.AngleAxis(90f, Vector3.up) * rel, b = Quaternion.AngleAxis(-90f, Vector3.up) * rel;
            openDir = Vector3.Dot(a, outward) < Vector3.Dot(b, outward) ? 1f : -1f;
        }

        public override string Prompt => locked ? "Trancada" : (isOpen ? "Fechar porta" : "Abrir porta");

        public override void Interact(PlayerController p)
        {
            if (locked)
            {
                if (!string.IsNullOrEmpty(keyId) && p.Inv.HasKey(keyId))
                {
                    locked = false;
                    AudioManager.At(SoundBank.I.KeyJingle, transform.position, 0.8f);
                    UIManager.I?.Notify("Porta destrancada com: " + p.Inv.KeyName(keyId));
                    GameEvents.SetFlag("unlocked_" + keyId);
                    SetOpen(true);
                    if (partner != null) { partner.locked = false; partner.SetOpen(true); }
                }
                else
                {
                    AudioManager.At(SoundBank.I.Locked, transform.position, 0.8f);
                    UIManager.I?.Thought(string.IsNullOrEmpty(lockedMessage) ? "Está trancada." : lockedMessage);
                }
                return;
            }
            SetOpen(!isOpen);
            if (partner != null) partner.SetOpen(isOpen);
        }

        public void SetOpen(bool open)
        {
            if (isOpen == open) return;
            isOpen = open;
            target = open ? 100f : 0f;
            AudioManager.At(AudioManager.Pick(open ? SoundBank.I.DoorOpen : SoundBank.I.DoorClose), transform.position, 0.6f, 0.06f, 1.5f, 25f);
        }

        void Update()
        {
            angle = Mathf.MoveTowards(angle, target, Time.deltaTime * 160f);
            pivot.localRotation = baseRot * Quaternion.Euler(0, angle * openDir, 0);
            enemyCheck -= Time.deltaTime;
            if (enemyCheck <= 0f)
            {
                enemyCheck = 0.3f;
                if (!locked && !isOpen)
                    foreach (var e in EnemyBase.All)
                        if (e != null && e.IsAlive && (e.transform.position - transform.position).sqrMagnitude < 4f) { SetOpen(true); break; }
            }
        }
    }

    public enum ItemKind { Ammo, Medkit, Key, Quest, Shells, RifleAmmo, Weapon }

    public class PickupItem : Interactable
    {
        public ItemKind kind;
        public string itemId;
        public string displayName;
        public int amount = 1;
        public string flagOnPickup;
        public string description;

        public override string Prompt => "Pegar " + displayName;
        public override void RestoreUsed() => Destroy(gameObject);

        public override void Interact(PlayerController p)
        {
            switch (kind)
            {
                case ItemKind.Ammo:
                    p.Inv.AmmoReserve += amount;
                    UIManager.I?.Notify("+" + amount + " munições .45");
                    break;
                case ItemKind.Shells:
                    p.Inv.Shells += amount;
                    UIManager.I?.Notify("+" + amount + " cartuchos calibre 12");
                    break;
                case ItemKind.RifleAmmo:
                    p.Inv.RifleRounds += amount;
                    UIManager.I?.Notify("+" + amount + " balas .30-06");
                    break;
                case ItemKind.Weapon:
                    {
                        int slot = WeaponCatalog.IndexOf(itemId);
                        if (slot >= 0 && p.Weapons != null)
                        {
                            p.Weapons.Give(slot);
                            if (slot == WeaponCatalog.Shotgun) p.Inv.Shells += amount; else if (slot == WeaponCatalog.Rifle) p.Inv.RifleRounds += amount;
                            GameEvents.SetFlag("got_" + itemId);
                        }
                    }
                    break;
                case ItemKind.Medkit:
                    p.Inv.Medkits += amount;
                    UIManager.I?.Notify("+" + amount + " kit médico  (H para usar)");
                    break;
                case ItemKind.Key:
                    p.Inv.AddKey(itemId, displayName, description);
                    UIManager.I?.Notify("Item obtido: " + displayName);
                    AudioManager.UI(SoundBank.I.KeyJingle, 0.8f);
                    break;
                case ItemKind.Quest:
                    p.Inv.AddItem(itemId, displayName, description);
                    UIManager.I?.Notify("Item obtido: " + displayName);
                    break;
            }
            AudioManager.UI(SoundBank.I.Pickup, 0.6f);
            GameEvents.RaiseItemPicked(itemId, amount);
            if (!string.IsNullOrEmpty(flagOnPickup)) GameEvents.SetFlag(flagOnPickup);
            GameEvents.Add("items_picked");
            Destroy(gameObject);
        }
    }

    public class DocumentItem : Interactable
    {
        public string docId;
        public bool keepInWorld;
        public Action onRead;

        public override void RestoreUsed() { used = true; if (!keepInWorld) gameObject.SetActive(false); }

        public override string Prompt
        {
            get
            {
                var d = StoryContent.Doc(docId);
                return "Ler: " + (d != null ? d.title : "documento");
            }
        }

        public override void Interact(PlayerController p)
        {
            var d = StoryContent.Doc(docId);
            if (d == null) return;
            bool first = !p.Inv.Docs.Contains(docId);
            if (first) p.Inv.Docs.Add(docId);
            AudioManager.UI(SoundBank.I.Paper, 0.9f);
            UIManager.I?.ShowDocument(d, () =>
            {
                GameEvents.SetFlag("doc_" + docId);
                if (first && d.collectible) UIManager.I?.Notify("Documento adicionado ao diário (" + p.Inv.CollectibleCount() + "/" + StoryContent.CollectibleTotal + ")");
                onRead?.Invoke();
            });
            used = true;
            if (!keepInWorld) gameObject.SetActive(false);
        }
    }

    public class ClueSpot : Interactable
    {
        public string thought;
        public string flag;
        public string counter;
        public int counterTotal;

        public override void Interact(PlayerController p)
        {
            if (used) return;
            used = true;
            AudioManager.UI(SoundBank.I.StingDiscover, 0.5f);
            UIManager.I?.Thought(thought, 5f);
            if (!string.IsNullOrEmpty(flag)) GameEvents.SetFlag(flag);
            if (!string.IsNullOrEmpty(counter))
            {
                GameEvents.Add(counter);
                UIManager.I?.Notify("Pista encontrada (" + GameEvents.Count(counter) + "/" + counterTotal + ")");
            }
            var g = GetComponentInChildren<Glint>();
            if (g != null) Destroy(g.gameObject);
        }

        public override bool CanInteract => base.CanInteract && !used;
    }

    public class ActionInteractable : Interactable
    {
        public Func<bool> condition;
        public string failMessage;
        public Action action;
        public Func<string> promptFunc;

        public override string Prompt => promptFunc != null ? promptFunc() : prompt;

        public override void Interact(PlayerController p)
        {
            if (condition != null && !condition())
            {
                if (!string.IsNullOrEmpty(failMessage)) UIManager.I?.Thought(failMessage);
                return;
            }
            used = true;
            action?.Invoke();
        }
    }

    public class NpcTalk : Interactable
    {
        public string npcName;
        public Func<DialogueLine[]> lines;
        public Action onFinished;
        public bool talking;

        public override string Prompt => "Falar com " + npcName;
        public override bool CanInteract => base.CanInteract && !talking;

        public override void Interact(PlayerController p)
        {
            var l = lines?.Invoke();
            if (l == null || l.Length == 0) return;
            talking = true;
            p.Weapons?.HolsterNow();   // conversations happen with the weapon put away
            var npc = GetComponent<NpcCharacter>();
            if (npc != null) npc.LookAt(p.transform);
            UIManager.I?.ShowDialogue(l, () => { talking = false; onFinished?.Invoke(); });
        }
    }

    /// <summary>Small floating sparkle so important items are easy to spot.</summary>
    public class Glint : MonoBehaviour
    {
        Transform cam; Renderer r; float phase;
        public static Material Mat;

        public static Glint Attach(Transform parent, Vector3 localPos)
        {
            if (Mat == null) Mat = Mats.ParticleAdditive(ProceduralTextures.SoftDot(), new Color(0.62f, 0.55f, 0.4f, 0.55f));
            var go = new GameObject("Glint");
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            go.AddComponent<MeshFilter>().sharedMesh = Prim.Get(PrimitiveType.Quad);
            var mr = go.AddComponent<MeshRenderer>();
            mr.sharedMaterial = Mat;
            mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            var g = go.AddComponent<Glint>();
            g.r = mr; g.phase = UnityEngine.Random.value * 6f;
            return g;
        }

        void LateUpdate()
        {
            if (cam == null && Camera.main != null) cam = Camera.main.transform;
            if (cam == null) return;
            transform.rotation = Quaternion.LookRotation(transform.position - cam.position);
            float d = Vector3.Distance(cam.position, transform.position);
            // a quiet gleam that breathes over five seconds and fades out close by and far away; it used to beat like a warning light
            float near = Mathf.Clamp01((d - 0.9f) / 1.2f), far = Mathf.Clamp01((25f - d) / 5f);
            float s = (0.125f + 0.015f * Mathf.Sin(Time.time * 1.25f + phase)) * Mathf.Clamp(d * 0.12f, 0.6f, 2f) * Mathf.Lerp(0.45f, 1f, near) * far;
            transform.localScale = Vector3.one * s / Mathf.Max(0.001f, transform.parent.lossyScale.x);
            r.enabled = d < 25f;
        }
    }
}
