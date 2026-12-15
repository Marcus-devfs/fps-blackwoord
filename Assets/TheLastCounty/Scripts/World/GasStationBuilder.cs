using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace TheLastCounty
{
    public partial class WorldBuilder
    {
        static Material bloodDecal, clawDecal;

        /// <summary>Flat decal quad lying on a surface.</summary>
        public static GameObject Decal(Transform parent, Vector3 pos, Vector3 normal, float size, Material m, float spin = 0f)
        {
            var go = new GameObject("Decal");
            go.transform.SetParent(parent, true);
            go.transform.position = pos + normal * 0.012f;
            go.transform.rotation = Quaternion.LookRotation(-normal) * Quaternion.Euler(0, 0, spin);
            go.transform.localScale = Vector3.one * size;
            go.AddComponent<MeshFilter>().sharedMesh = Prim.Get(PrimitiveType.Quad);
            var mr = go.AddComponent<MeshRenderer>();
            mr.sharedMaterial = m;
            mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            return go;
        }

        public static Material BloodDecal
        {
            get
            {
                if (bloodDecal == null) bloodDecal = Mats.Cutout(ProceduralTextures.BloodSplat(5), new Color(0.35f, 0.02f, 0.02f), 0.35f, 0.6f);
                return bloodDecal;
            }
        }

        public static Material ClawDecal
        {
            get
            {
                if (clawDecal == null)
                {
                    var tex = ProceduralTextures.Make(128, (u, v) =>
                    {
                        float a = 0f;
                        for (int i = 0; i < 4; i++)
                        {
                            float cx = 0.25f + i * 0.17f + (v - 0.5f) * 0.25f;
                            float d = Mathf.Abs(u - cx);
                            float w = 0.012f * (1f - Mathf.Abs(v - 0.5f) * 1.6f);
                            if (d < w && v > 0.1f && v < 0.9f) a = 1f;
                        }
                        return new Color(0.12f, 0.1f, 0.08f, a);
                    }, true, TextureWrapMode.Clamp, "claws");
                    clawDecal = Mats.Cutout(tex, Color.white, 0.5f, 0.2f);
                }
                return clawDecal;
            }
        }

        /// <summary>Investigable clue point.</summary>
        public static ClueSpot Clue(Transform parent, Vector3 pos, string thought, string counter, int total, string flag = null, float size = 1.2f)
        {
            var go = new GameObject("Clue");
            go.transform.SetParent(parent, true);
            go.transform.position = pos;
            var c = go.AddComponent<ClueSpot>();
            c.prompt = "Examinar";
            c.thought = thought; c.counter = counter; c.counterTotal = total; c.flag = flag;
            c.EnsureTrigger(Vector3.one * size, Vector3.zero);
            Glint.Attach(go.transform, Vector3.up * 0.2f);
            return c;
        }

        public static void PointLight(Transform parent, Vector3 pos, Color c, float range, float intensity, bool flicker = false, bool shadows = false)
        {
            var l = new GameObject("Light").AddComponent<Light>();
            l.transform.SetParent(parent, true);
            l.transform.position = pos;
            l.type = LightType.Point; l.color = c; l.range = range * 1.4f; l.intensity = intensity * 6f;   // calibrated for inverse-square falloff
            l.shadows = shadows ? LightShadows.Soft : LightShadows.None;
            if (flicker) l.gameObject.AddComponent<LightFlicker>();
        }

        void BuildGasStation()
        {
            var parent = root.NewChild("GasStation");
            Vector2 c = WorldMap.GasStation;
            var doors = new List<DoorInteractable>();

            // slab
            var slab = Props.Standalone("Forecourt", parent, c + new Vector2(0, -4f), 0f);
            float baseY = slab.root.position.y;
            slab.Box(WM.ConcreteDark, new Vector3(0, -0.25f, 0), new Vector3(42f, 0.6f, 28f));
            slab.Finish();
            Vegetation.I?.NoVegetation.Add(new Rect(c.x - 24f, c.y - 22f, 48f, 40f));

            // canopy + pumps
            var can = new Kit("Canopy", parent, new Vector3(c.x - 3f, baseY, c.y - 9f), 0f);
            can.surface = Surface.Metal;
            foreach (var px in new[] { -6f, 6f }) foreach (var pz in new[] { -3f, 3f })
                    can.Box(WM.White, new Vector3(px, 2.6f, pz), new Vector3(0.35f, 5.2f, 0.35f));
            can.Box(WM.White, new Vector3(0, 5.4f, 0), new Vector3(16f, 0.5f, 9f), false);
            can.Box(WM.CarRed, new Vector3(0, 5.4f, -4.52f), new Vector3(16.05f, 0.55f, 0.05f), false);
            can.Box(WM.CarRed, new Vector3(0, 5.4f, 4.52f), new Vector3(16.05f, 0.55f, 0.05f), false);
            Props.GasPump(can, new Vector3(-3.5f, 0, 0), 0f);
            Props.GasPump(can, new Vector3(3.5f, 0, 0), 0f);
            can.Finish();
            Refs.bwPumps = can.root;
            // broken canopy lights
            PointLight(parent, can.World(new Vector3(-3f, 5f, 0)), new Color(1f, 0.95f, 0.88f), 14f, 2.6f);
            Props.SignText(parent, can.World(new Vector3(0, 5.4f, -4.6f)), can.root.rotation, "PETRO 9", 5f, 0.5f, 40, new Color(0.95f, 0.92f, 0.85f), null);

            // tall roadside sign
            var ps = Props.Standalone("PetroSign", parent, new Vector2(c.x - 18f, c.y - 16f), 20f);
            ps.Cyl(WM.Metal, Vector3.zero, 7f, 0.18f, true, 10);
            ps.Box(WM.White, new Vector3(0, 7.8f, 0), new Vector3(3.2f, 2f, 0.4f), false);
            ps.Finish();
            Props.SignText(parent, ps.World(new Vector3(0, 8.1f, -0.22f)), ps.root.rotation, "PETRO 9", 3f, 0.8f, 60, new Color(0.65f, 0.08f, 0.06f), null);
            Props.SignText(parent, ps.World(new Vector3(0, 7.3f, -0.22f)), ps.root.rotation, "FECHADO", 3f, 0.6f, 44, new Color(0.1f, 0.1f, 0.1f), null);

            // shop
            {
                var s = Spec("Loja do Posto", c + new Vector2(-9f, 10f), 0f, 12f, 9f, 3.4f, WM.SidingWhite, WM.Plaster, WM.Concrete, WM.MetalRoof, RoofType.Flat);
                s.front.Add(Opening.Door(-3.5f)); s.front.Add(Opening.Window(1.5f, 4f, 0.8f, 2.5f));
                s.right.Add(Opening.Door(2f));
                s.lightIntensity = 2.2f; s.lightColor = new Color(1f, 0.96f, 0.9f); s.fluorescent = true;
                s.floorSurface = Surface.Concrete;
                var k = BuildingBuilder.Build(s, parent, doors);
                Props.Counter(k, new Vector3(2f, 0, -1.5f), 0f, 4f);
                Props.Shelf(k, new Vector3(-3f, 0, 2f), 0f, false, 2.4f);
                Props.Shelf(k, new Vector3(-3f, 0, 3.8f), 180f, false, 2.4f);
                Props.Cabinet(k, new Vector3(5.4f, 0, 3.6f), -90f, 1.2f, 1.9f, WM.Fridge);
                Props.Crate(k, new Vector3(-5f, 0, -3.3f), 25f, 0.7f);
                Props.Chair(k, new Vector3(-1f, 0, -0.2f), 110f);
                k.Finish();
                Props.Document(parent, k.World(new Vector3(1.2f, 1.07f, -1.5f)), 15f, "gas_log");
                Refs.gasNotebook = Props.Document(parent, k.World(new Vector3(3.2f, 0.02f, -0.6f)), 70f, "notebook_reyes", true);
                Props.Ammo(parent, k.World(new Vector3(-3f, 1.13f, 2f)), 10);
                Props.Medkit(parent, k.World(new Vector3(5.2f, 0.02f, 2.5f)));
            }

            // garage
            {
                var s = Spec("Oficina", c + new Vector2(8f, 11f), 0f, 10f, 11f, 4.2f, WM.RustMetal, WM.ConcreteDark, WM.ConcreteDark, WM.MetalRoof, RoofType.Flat);
                s.front.Add(Opening.Hole(0f, 4.2f, 3.4f));
                s.left.Add(Opening.Window(2f, 1.4f, 1.4f, 2.4f));
                s.lightIntensity = 2.2f; s.lightColor = new Color(1f, 0.93f, 0.82f); s.fluorescent = true;
                s.floorSurface = Surface.Concrete;
                var k = BuildingBuilder.Build(s, parent, doors);
                Refs.bwGarage = k.root;
                // workbench, tire stacks, car lift
                Props.Counter(k, new Vector3(-4.3f, 0, 1f), 90f, 3f, WM.Metal, WM.Wood);
                for (int i = 0; i < 4; i++) k.mb.Cylinder(WM.Tire, new Vector3(3.9f, i * 0.26f, 4.2f), 0.25f, 0.38f, 0.38f, 12, true);
                for (int i = 0; i < 3; i++) k.mb.Cylinder(WM.Tire, new Vector3(3.9f, i * 0.26f, 3.3f), 0.25f, 0.38f, 0.38f, 12, true);
                k.Collider(new Vector3(3.9f, 0.5f, 3.75f), new Vector3(0.8f, 1f, 1.7f), Quaternion.identity, Surface.Metal);
                k.Box(WM.Metal, new Vector3(-1.2f, 0.9f, 2f), new Vector3(0.2f, 1.8f, 0.2f));
                k.Box(WM.Metal, new Vector3(1.6f, 0.9f, 2f), new Vector3(0.2f, 1.8f, 0.2f));
                Props.Barrel(k, new Vector3(-4.2f, 0, 4.6f));
                Props.Barrel(k, new Vector3(-3.5f, 0, 4.8f), WM.CarRed);
                // chop shop: stripped truck parts and stolen crates
                Props.Crate(k, new Vector3(-3.6f, 0, 3.2f), 10f);
                Props.Crate(k, new Vector3(-3.5f, 0.8f, 3.25f), -6f);
                Props.Crate(k, new Vector3(-2.6f, 0, 4.3f), 30f);
                k.mb.Cylinder(WM.Tire, new Vector3(1.2f, 0f, 4.4f), 0.32f, 0.5f, 0.5f, 14, true);
                k.Box(WM.Metal, new Vector3(2.3f, 0.35f, -0.6f), new Vector3(1.1f, 0.7f, 0.8f));   // stripped engine block
                k.Box(WM.Black, new Vector3(-0.6f, 0.12f, -1.8f), new Vector3(0.9f, 0.24f, 0.6f), false, 0f, 25f);
                k.Finish();
                Refs.garageInside = k.World(new Vector3(0, 0.1f, 2.5f));
                Props.AmmoBox(parent, k.World(new Vector3(-4.3f, 1.08f, 0.4f)), ItemKind.Shells, 6);

                // roll-up door
                var dgo = new GameObject("RollUpDoor");
                dgo.layer = 1;
                dgo.transform.SetParent(k.root, false);
                dgo.transform.localPosition = new Vector3(0, 1.7f, -5.5f - 0.15f);
                var mb = new MeshBuilder();
                for (int i = 0; i < 9; i++) mb.Box(WM.RustMetal, new Vector3(0, -1.5f + i * 0.375f, 0), new Vector3(4.3f, 0.36f, 0.06f));
                mb.Box(WM.Metal, new Vector3(0, -1.6f, -0.05f), new Vector3(0.5f, 0.08f, 0.06f));
                dgo.AddComponent<MeshFilter>().sharedMesh = mb.Build("rollup");
                dgo.AddComponent<MeshRenderer>().sharedMaterials = mb.Materials.ToArray();
                var bc = dgo.AddComponent<BoxCollider>(); bc.size = new Vector3(4.3f, 3.4f, 0.12f);
                dgo.AddComponent<SurfaceTag>().surface = Surface.Metal;
                var roll = dgo.AddComponent<RollUpDoor>();
                roll.prompt = "Abrir a porta da oficina";
                Refs.garageDoor = dgo.transform;
                Props.SignText(parent, k.World(new Vector3(0, 3.9f, -5.62f)), k.root.rotation, "OFICINA", 4f, 0.5f, 40, new Color(0.9f, 0.85f, 0.75f), null);
                Refs.gasClues.Add(Clue(parent, k.World(new Vector3(3.5f, 1.8f, -6.1f)),
                    "O cadeado original foi arrombado com pé de cabra... e trocado por um novo, de dentro. Alguém está usando esta oficina como se fosse dele.", "gas_clues", 3, "clue_lock").gameObject);
            }

            // Reyes' police car with radio
            var car = Props.Car(parent, WorldMap.Ground(c + new Vector2(8f, -6f), 0f), 28f, WM.CarPolice, true);
            {
                var rgo = new GameObject("PoliceRadio");
                rgo.transform.SetParent(car.transform, false);
                rgo.transform.localPosition = new Vector3(-1.1f, 1.2f, 0.2f);
                var ai = rgo.AddComponent<ActionInteractable>();
                ai.prompt = "Usar o rádio da viatura";
                ai.oneShot = true;
                ai.action = () =>
                {
                    AudioManager.UI(SoundBank.I.UINotify, 0.5f, 0.6f);
                    UIManager.I?.ShowDialogue(StoryContent.DeputyRadio(), () =>
                    {
                        GameEvents.Add("gas_clues");
                        GameEvents.SetFlag("clue_radio");
                        UIManager.I?.Notify("Pista encontrada (" + GameEvents.Count("gas_clues") + "/3)");
                        UIManager.I?.Thought("A última transmissão do Reyes. Um caminhão vermelho, homens armados, tiros. Isto não foi bicho nenhum.");
                        var g = rgo.GetComponentInChildren<Glint>(); if (g != null) Destroy(g.gameObject);
                    });
                };
                ai.EnsureTrigger(new Vector3(0.9f, 1.2f, 2f));
                Glint.Attach(rgo.transform, new Vector3(0, 0.3f, 0));
                Refs.gasClues.Add(rgo);
            }

            // drag marks and a few drops from the car to the garage (crime scene evidence, kept small)
            Vector3 a = WorldMap.Ground(c + new Vector2(6.5f, -4f), 0.16f);
            Vector3 b = WorldMap.Ground(c + new Vector2(8f, 4.5f), 0.16f);
            for (int i = 0; i < 9; i += 2)
            {
                Vector3 p = Vector3.Lerp(a, b, i / 8f) + new Vector3(Mathf.Sin(i * 1.7f) * 0.4f, 0, 0);
                p.y = baseY + 0.06f;
                Decal(parent, p, Vector3.up, UnityEngine.Random.Range(0.35f, 0.55f), BloodDecal, i * 47f);
            }
            Refs.gasClues.Add(Clue(parent, new Vector3(a.x, baseY + 0.3f, a.z),
                "Sangue e marcas de arrasto da viatura até a oficina. Dois pares de botas diferentes... e um cartucho calibre 12 no cascalho. Levaram o Reyes pra dentro.", "gas_clues", 3, "clue_blood").gameObject);

            // other dressing
            Props.Car(parent, WorldMap.Ground(c + new Vector2(-17f, 4f), 0f), 110f, WM.CarRed, false, true);
            var junk = Props.Standalone("Junk", parent, c + new Vector2(14f, -2f), 0f);
            Props.Barrel(junk, new Vector3(0, 0, 0)); Props.Barrel(junk, new Vector3(0.7f, 0, 0.3f), WM.CarRed);
            Props.TrashCan(junk, new Vector3(-1.2f, 0, 0.6f), true);
            Props.Crate(junk, new Vector3(1.5f, 0, -1f), 20f);
            junk.Finish();
            Props.PowerLine(parent, new[] { new Vector2(250, 29), new Vector2(c.x - 14f, c.y + 18f) });
            Props.Fence(parent, c + new Vector2(-20f, 18f), c + new Vector2(20f, 18f), WM.Plank, true);
        }
    }

    /// <summary>Garage roll-up door: can only be opened when a condition is met.</summary>
    public class RollUpDoor : Interactable
    {
        public Func<bool> condition;
        public string failMessage = "Trancada. Melhor investigar o local antes de abrir isto.";
        public Action onOpened;
        public bool isOpen;

        public override bool CanInteract => base.CanInteract && !isOpen;

        public override void Interact(PlayerController p)
        {
            if (isOpen) return;
            if (condition != null && !condition())
            {
                AudioManager.UI(SoundBank.I.Locked, 0.7f);
                UIManager.I?.Thought(failMessage);
                return;
            }
            Open();
        }

        /// <summary>Loading a save: already open, no animation, no callback.</summary>
        public void OpenInstant()
        {
            if (isOpen) return;
            isOpen = true;
            transform.localPosition += Vector3.up * 3.2f;
            transform.localScale = new Vector3(1f, 0.15f, 1f);
        }

        public void Open()
        {
            if (isOpen) return;
            isOpen = true;
            StartCoroutine(Roll());
        }

        IEnumerator Roll()
        {
            AudioManager.At(SoundBank.I.RollUpDoor, transform.position, 0.9f, 0.04f, 4f, 45f);
            Vector3 start = transform.localPosition;
            Vector3 end = start + Vector3.up * 3.2f;
            float t = 0f;
            while (t < 1f)
            {
                t += Time.deltaTime / 1.6f;
                transform.localPosition = Vector3.Lerp(start, end, Mathf.SmoothStep(0f, 1f, t));
                yield return null;
            }
            transform.localScale = new Vector3(1f, 0.15f, 1f);
            onOpened?.Invoke();
        }
    }
}
