using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using static TheLastCounty.Synth;

namespace TheLastCounty
{
    public enum Surface { Grass, Dirt, Gravel, Wood, Concrete, Metal, Flesh, Creature, Hay, Tile, Asphalt }

    /// <summary>All game audio, synthesized procedurally at startup (no placeholder/missing sounds).</summary>
    public partial class SoundBank : MonoBehaviour
    {
        public static SoundBank I;

        public AudioClip Gunshot, GunshotEnemy, GunshotDistant, DryFire, Reload, ShellTink, SlideClick;
        public AudioClip PunchWhoosh, PunchHit;
        public AudioClip[] ImpactDirt, ImpactWood, ImpactMetal, ImpactFlesh, ImpactConcrete;
        public Dictionary<Surface, AudioClip[]> Steps = new Dictionary<Surface, AudioClip[]>();
        public AudioClip Wind, ForestDay, ForestNight, RoomTone, NeonHum, FireLoop;
        public AudioClip Owl, Howl, TwigSnap, DogBark, Thunder;
        public AudioClip CreatureGrowl, CreatureShriek, CreatureAttack, CreatureDeath, CreaturePain;
        public AudioClip PossessedGroan, PossessedWhisper, PossessedPain, PossessedDeath, PossessedAttack;
        public AudioClip BossRoar, BossDeath;
        public AudioClip MusicDay, MusicExplore, MusicCombat, MusicMenu, StingStart, StingComplete, StingDiscover, StingScare, StingEnding;
        public AudioClip UIClick, UINotify, Pickup, Paper, DoorThud, RollUpDoor,
            CarDoorOpen, CarDoorClose, CarCrash, EngineStart, EngineIdle, EngineLoad, TireRoll;
        public AudioClip[] DoorOpen, DoorClose, BirdSongs;
        public AudioClip StingAction, ShotgunBlast, ShotgunPump, ShellInsert, RifleShot, RifleBolt, Holster, Draw;
        public AudioClip KeyJingle, Heartbeat, FlashClick, PlayerHurt, PlayerDeath, Medkit, Locked, Burn;

        System.Random r = new System.Random(1234);

        public IEnumerator Generate(Action<float> progress)
        {
            I = this;
            var steps = new List<Action>
            {
                () => { Gunshot = MakeGunshot("gunshot", 1f, 0); GunshotEnemy = MakeGunshot("gunshot_enemy", 0.85f, 1); GunshotDistant = MakeGunshotDistant(); },
                () => { DryFire = MakeClick("dry", 3000f, 0.04f); SlideClick = MakeClick("slide", 2400f, 0.08f); Reload = MakeReload(); ShellTink = MakeTink(); },
                () => { PunchWhoosh = MakeWhoosh(); PunchHit = MakePunchHit(); },
                () => { ImpactDirt = Variants(3, i => MakeImpact("imp_dirt" + i, 1200f, 0f, 0)); ImpactWood = Variants(3, i => MakeImpact("imp_wood" + i, 2500f, 1f, 1)); },
                () => { ImpactMetal = Variants(3, i => MakeImpact("imp_metal" + i, 6000f, 2f, 2)); ImpactFlesh = Variants(3, i => MakeImpact("imp_flesh" + i, 700f, 0f, 3)); ImpactConcrete = Variants(3, i => MakeImpact("imp_conc" + i, 4000f, 0f, 4)); },
                () => { foreach (Surface s in Enum.GetValues(typeof(Surface))) Steps[s] = Variants(4, i => MakeStep(s, i)); },
                () => { Wind = MakeWind(); },
                () => { ForestDay = MakeForestDay(); },
                () => { ForestNight = MakeForestNight(); },
                () => { RoomTone = MakeRoomTone(); NeonHum = MakeHum(); FireLoop = MakeFire(); },
                () => { Owl = MakeOwl(); Howl = MakeHowl(); TwigSnap = MakeTwig(); DogBark = MakeBark(); Thunder = MakeThunder(); },
                () => { CreatureGrowl = MakeGrowl("growl", 1.6f, 60f, 0); CreatureAttack = MakeGrowl("c_attack", 0.6f, 85f, 1); CreatureShriek = MakeShriek("shriek", 1.3f, 900f); },
                () => { CreatureDeath = MakeDeathHowl("c_death", 2.2f, 700f); CreaturePain = MakeShriek("c_pain", 0.45f, 1300f); },
                () => { PossessedGroan = MakeVoice("groan", 1.8f, 95f, 0); PossessedPain = MakeVoice("p_pain", 0.5f, 140f, 1); PossessedDeath = MakeVoice("p_death", 1.6f, 120f, 2); PossessedAttack = MakeVoice("p_attack", 0.6f, 160f, 3); PossessedWhisper = MakeWhisper(); },
                () => { BossRoar = MakeBossRoar(); BossDeath = MakeDeathHowl("boss_death", 4f, 420f); },
                () => { MusicDay = MakeDayMusic(); },
                () => { MusicExplore = MakeExploreMusic(); },
                () => { MusicCombat = MakeCombatMusic(); },
                () => { MusicMenu = MakeMenuMusic(); },
                () => { StingStart = MakeStingStart(); StingComplete = MakeStingComplete(); StingDiscover = MakeChime("discover", new[] { 659f, 988f }, 1.5f); StingScare = MakeScare(); StingAction = MakeStingAction(); StingEnding = MakeStingComplete(true); },
                () => { UIClick = MakeClick("ui", 1800f, 0.03f); UINotify = MakeChime("notify", new[] { 880f, 1318f }, 0.8f); Pickup = MakeChime("pickup", new[] { 1046f, 1568f, 2093f }, 0.5f); Paper = MakePaper(); },
                () => { DoorOpen = Variants(2, i => MakeDoorOpen(i)); DoorClose = Variants(2, i => MakeDoorClose(i)); RollUpDoor = MakeRollUp(); DoorThud = MakePunchHit(0.6f); KeyJingle = MakeJingle(); Heartbeat = MakeHeartbeat(); FlashClick = MakeClick("flash", 3500f, 0.02f); },
                () => { BirdSongs = Variants(6, i => MakeBirdSong(i)); },
                () => { ShotgunBlast = MakeShotgun(); RifleShot = MakeGunshot("rifle", 1.3f, 7); },
                () => { ShotgunPump = MakeMechanism("pump", 11, (0f, 1700f, 0.7f), (0.17f, 1300f, 0.9f)); ShellInsert = MakeMechanism("shell_in", 12, (0f, 2600f, 0.5f), (0.05f, 900f, 0.4f));
                        RifleBolt = MakeMechanism("bolt", 13, (0f, 3200f, 0.5f), (0.12f, 2100f, 0.7f), (0.32f, 2300f, 0.7f), (0.42f, 3400f, 0.5f));
                        Holster = MakeHolster(false); Draw = MakeHolster(true); },
                () => { EngineIdle = MakeEngine(false); EngineLoad = MakeEngine(true); TireRoll = MakeTireRoll(); },
                () => { EngineStart = MakeEngineStart(); CarDoorOpen = MakeCarDoor(false); CarDoorClose = MakeCarDoor(true); CarCrash = MakeCarCrash(); },
                () => { PlayerHurt = MakeVoice("hurt", 0.35f, 130f, 4); PlayerDeath = MakeVoice("pdeath", 1.2f, 110f, 2); Medkit = MakeMedkit(); Locked = MakeLocked(); Burn = MakeBurn(); },
                () => { LoadRecorded(); },
            };
            for (int i = 0; i < steps.Count; i++)
            {
                try { steps[i](); }
                catch (Exception e) { Debug.LogError("[SoundBank] step " + i + " failed: " + e); }
                progress?.Invoke((i + 1f) / steps.Count);
                yield return null;
            }
        }

        AudioClip[] Variants(int n, Func<int, AudioClip> f) { var a = new AudioClip[n]; for (int i = 0; i < n; i++) a[i] = f(i); return a; }

        // ---------------------------------------------------------------- weapons

        AudioClip MakeGunshot(string name, float pitch, int seed)
        {
            var rr = new System.Random(10 + seed);
            var d = Buf(1.6f, SR);
            AddNoiseBurst(d, 0, SR, 1.0f, 70f, 9000f, 1200f, rr);
            AddNoiseBurst(d, 0, SR, 0.9f, 22f, 1800f * pitch, 60f, rr);
            for (int i = 0; i < d.Length; i++)
            {
                float t = i / (float)SR;
                float f = Mathf.Lerp(45f, 140f, Mathf.Exp(-t * 30f)) * pitch;
                d[i] += Mathf.Sin(2f * Mathf.PI * f * t) * Mathf.Exp(-t * 18f) * 1.1f;
            }
            var tail = Buf(1.6f, SR);
            AddNoiseBurst(tail, (int)(0.01f * SR), SR, 0.35f, 3.2f, 700f, 80f, rr, 0.02f);
            for (int i = 0; i < d.Length; i++) d[i] += tail[i];
            Echo(d, SR, 0.19f, 0.22f, 1);
            Echo(d, SR, 0.41f, 0.12f, 1);
            SoftClip(d, 1.6f);
            FadeOut(d, 0.3f, SR);
            return Clip(name, d, SR, 0.95f);
        }

        AudioClip MakeShotgun()
        {
            var rr = new System.Random(40);
            var d = Buf(2f, SR);
            AddNoiseBurst(d, 0, SR, 1.0f, 45f, 7000f, 600f, rr);
            AddNoiseBurst(d, 0, SR, 1.0f, 12f, 1100f, 40f, rr);
            for (int i = 0; i < d.Length; i++)
            {
                float t = i / (float)SR;
                float f = Mathf.Lerp(38f, 110f, Mathf.Exp(-t * 22f));
                d[i] += Mathf.Sin(2f * Mathf.PI * f * t) * Mathf.Exp(-t * 11f) * 1.3f;
            }
            var tail = Buf(2f, SR);
            AddNoiseBurst(tail, (int)(0.01f * SR), SR, 0.45f, 2.4f, 600f, 60f, rr, 0.03f);
            for (int i = 0; i < d.Length; i++) d[i] += tail[i];
            Echo(d, SR, 0.22f, 0.25f, 1);
            Echo(d, SR, 0.5f, 0.14f, 1);
            SoftClip(d, 2f);
            FadeOut(d, 0.4f, SR);
            return Clip("shotgun", d, SR, 0.97f);
        }

        /// <summary>Metallic action noises (pump, bolt, shell): a click + short resonance per event (time, pitch, amp).</summary>
        AudioClip MakeMechanism(string name, int seed, params (float t, float f, float a)[] ev)
        {
            var rr = new System.Random(500 + seed);
            float len = 0.15f; foreach (var e in ev) len = Mathf.Max(len, e.t + 0.15f);
            var d = Buf(len, SR);
            foreach (var e in ev)
            {
                int st = (int)(e.t * SR);
                AddNoiseBurst(d, st, SR, 0.7f * e.a, 220f, 9000f, e.f * 0.7f, rr, 0.0005f);
                AddDecaySines(d, st, SR, 0.3f * e.a, 90f, e.f, e.f * 1.53f, e.f * 2.27f);
                AddNoiseBurst(d, st, SR, 0.25f * e.a, 40f, 1500f, 200f, rr, 0.004f);   // slide friction
            }
            return Clip(name, d, SR, 0.8f);
        }

        /// <summary>Leather holster: cloth swish and a soft slap (draw = rising, holster = settling).</summary>
        AudioClip MakeHolster(bool draw)
        {
            var rr = new System.Random(draw ? 61 : 62);
            var d = Buf(0.5f, SR);
            AddNoiseBurst(d, 0, SR, 0.25f, 14f, draw ? 4500f : 3000f, 700f, rr, 0.06f);
            AddNoiseBurst(d, (int)((draw ? 0.02f : 0.18f) * SR), SR, 0.4f, 70f, 1800f, 120f, rr, 0.002f);
            AddDecaySines(d, (int)((draw ? 0.02f : 0.18f) * SR), SR, 0.08f, 60f, 240f, 520f);
            return Clip(draw ? "draw" : "holster", d, SR, 0.5f);
        }

        AudioClip MakeGunshotDistant()
        {
            var rr = new System.Random(55);
            var d = Buf(2.5f, SRLow);
            AddNoiseBurst(d, 0, SRLow, 1f, 9f, 500f, 40f, rr, 0.005f);
            AddNoiseBurst(d, 0, SRLow, 0.3f, 2f, 300f, 40f, rr, 0.05f);
            Echo(d, SRLow, 0.6f, 0.3f, 2);
            FadeOut(d, 0.5f, SRLow);
            return Clip("gunshot_far", d, SRLow, 0.7f);
        }

        AudioClip MakeClick(string name, float freq, float len)
        {
            var d = Buf(len + 0.05f, SR);
            AddNoiseBurst(d, 0, SR, 0.8f, 300f, 12000f, freq, r);
            AddDecaySines(d, 0, SR, 0.4f, 120f, freq, freq * 1.47f, freq * 2.3f);
            return Clip(name, d, SR, 0.8f);
        }

        void MetalClick(float[] d, float at, float amp, float freq)
        {
            int s = (int)(at * SR);
            AddNoiseBurst(d, s, SR, amp, 200f, 10000f, 1500f, r);
            AddDecaySines(d, s, SR, amp * 0.5f, 60f, freq, freq * 1.53f, freq * 2.71f);
        }

        AudioClip MakeReload()
        {
            var d = Buf(1.75f, SR);
            MetalClick(d, 0.12f, 0.7f, 2400f);                 // mag release
            AddNoiseBurst(d, (int)(0.2f * SR), SR, 0.25f, 12f, 3000f, 400f, r, 0.03f); // mag slide out
            AddNoiseBurst(d, (int)(0.68f * SR), SR, 0.3f, 15f, 2500f, 300f, r, 0.04f);  // mag slide in
            MetalClick(d, 0.78f, 1f, 1900f);                   // mag seated
            AddDecaySines(d, (int)(0.78f * SR), SR, 0.4f, 25f, 180f);
            MetalClick(d, 1.12f, 0.8f, 2900f);                 // slide back
            AddNoiseBurst(d, (int)(1.14f * SR), SR, 0.3f, 40f, 5000f, 800f, r);
            MetalClick(d, 1.3f, 1f, 3300f);                    // slide forward
            return Clip("reload", d, SR, 0.85f);
        }

        AudioClip MakeTink()
        {
            var d = Buf(0.9f, SR);
            float[] t = { 0f, 0.18f, 0.32f, 0.42f, 0.5f };
            for (int i = 0; i < t.Length; i++)
                AddDecaySines(d, (int)(t[i] * SR), SR, 0.6f / (i + 1), 40f, 4800f, 7300f, 9100f);
            return Clip("tink", d, SR, 0.5f);
        }

        AudioClip MakeWhoosh()
        {
            var d = Buf(0.32f, SR);
            var bp = new Biquad();
            for (int i = 0; i < d.Length; i++)
            {
                float t = i / (float)d.Length;
                if (i % 32 == 0) bp.SetBP(Mathf.Lerp(400f, 1800f, Mathf.Sin(t * Mathf.PI)), 1.5f, SR);
                float env = Mathf.Sin(t * Mathf.PI); env *= env;
                d[i] = bp.Process(Synth.Noise(r)) * env;
            }
            return Clip("whoosh", d, SR, 0.6f);
        }

        AudioClip MakePunchHit(float pitch = 1f)
        {
            var d = Buf(0.45f, SR);
            for (int i = 0; i < d.Length; i++)
            {
                float t = i / (float)SR;
                float f = Mathf.Lerp(55f, 160f, Mathf.Exp(-t * 40f)) * pitch;
                d[i] += Mathf.Sin(2f * Mathf.PI * f * t) * Mathf.Exp(-t * 22f);
            }
            AddNoiseBurst(d, 0, SR, 0.7f, 45f, 1400f * pitch, 80f, r);
            SoftClip(d, 1.5f);
            return Clip("punch", d, SR, 0.9f);
        }

        AudioClip MakeImpact(string name, float lp, float ring, int kind)
        {
            var d = Buf(kind == 2 ? 0.8f : 0.4f, SR);
            AddNoiseBurst(d, 0, SR, 0.9f, kind == 3 ? 25f : 50f, lp, 100f, r);
            if (kind == 1) AddDecaySines(d, 0, SR, 0.6f, 30f, 260f + r.Next(0, 60), 640f, 1100f);
            if (kind == 2) AddDecaySines(d, 0, SR, 0.5f, 9f, 1250f + r.Next(0, 300), 2730f, 3920f, 5100f);
            if (kind == 0 || kind == 4)
                for (int g = 0; g < 14; g++)
                    AddNoiseBurst(d, (int)((0.02f + (float)r.NextDouble() * 0.2f) * SR), SR, 0.15f, 200f, kind == 4 ? 7000f : 2500f, 400f, r);
            if (kind == 3)
                for (int i = 0; i < d.Length; i++) d[i] *= 0.6f + 0.4f * Mathf.Sin(i / (float)SR * 2f * Mathf.PI * 35f);
            return Clip(name, d, SR, 0.8f);
        }

        /// <summary>
        /// Footstep = heel strike + toe roll ~50 ms later, each shaped by the surface. Every surface keeps its own
        /// loudness (soft ground is quieter than hard floors) instead of being normalized to the same peak.
        /// </summary>
        AudioClip MakeStep(Surface s, int v)
        {
            var rr = new System.Random(300 + (int)s * 10 + v);
            var d = Buf(0.3f, SR);
            int toe = (int)((0.045f + (float)rr.NextDouble() * 0.03f) * SR);
            float peak = 0.5f;
            float R() => (float)rr.NextDouble();
            switch (s)
            {
                case Surface.Grass:
                case Surface.Hay:
                    // muffled heel, blades brushing the shoe, a soft swish as the foot rolls
                    AddNoiseBurst(d, 0, SR, 0.22f, 40f, 320f, 50f, rr, 0.004f);
                    for (int g = 0; g < 16; g++) AddNoiseBurst(d, (int)(R() * 0.13f * SR), SR, 0.08f + R() * 0.08f, 110f, s == Surface.Hay ? 5500f : 7500f, 2200f, rr, 0.005f);
                    AddNoiseBurst(d, toe, SR, 0.16f, 20f, s == Surface.Hay ? 4000f : 5500f, 1400f, rr, 0.02f);
                    peak = s == Surface.Hay ? 0.34f : 0.3f;
                    break;
                case Surface.Dirt:
                case Surface.Flesh:
                case Surface.Creature:
                    // packed earth: dull heel, a few grains of grit, toe scuff
                    AddNoiseBurst(d, 0, SR, 0.5f, 48f, 650f, 70f, rr, 0.003f);
                    for (int g = 0; g < 12; g++) AddNoiseBurst(d, (int)(R() * 0.1f * SR), SR, 0.08f + R() * 0.06f, 260f, 4200f, 1000f, rr);
                    AddNoiseBurst(d, toe, SR, 0.26f, 45f, 2600f, 320f, rr, 0.005f);
                    peak = 0.4f;
                    break;
                case Surface.Gravel:
                    AddNoiseBurst(d, 0, SR, 0.28f, 42f, 520f, 60f, rr, 0.003f);
                    for (int g = 0; g < 42; g++) AddNoiseBurst(d, (int)(R() * 0.15f * SR), SR, 0.1f + R() * 0.15f, 420f, 9000f, 1800f, rr);
                    for (int g = 0; g < 14; g++) AddNoiseBurst(d, toe + (int)(R() * 0.06f * SR), SR, 0.08f + R() * 0.1f, 450f, 8000f, 2000f, rr);
                    peak = 0.48f;
                    break;
                case Surface.Wood:
                    // floorboards: short hollow knock (no boomy sub thump), lighter toe knock
                    AddDecaySines(d, 0, SR, 0.3f, 60f, 165f + v * 9f, 350f + v * 14f, 720f);
                    AddNoiseBurst(d, 0, SR, 0.32f, 85f, 3200f, 260f, rr, 0.001f);
                    AddDecaySines(d, toe, SR, 0.14f, 75f, 195f + v * 11f, 430f);
                    AddNoiseBurst(d, toe, SR, 0.14f, 90f, 3000f, 400f, rr, 0.001f);
                    peak = 0.5f;
                    break;
                case Surface.Concrete:
                    // hard sole on concrete: crisp heel click, toe scuff
                    AddNoiseBurst(d, 0, SR, 0.6f, 150f, 5500f, 1300f, rr, 0.0008f);
                    AddNoiseBurst(d, 0, SR, 0.18f, 60f, 700f, 90f, rr, 0.002f);
                    AddNoiseBurst(d, toe, SR, 0.22f, 38f, 6500f, 2500f, rr, 0.01f);
                    peak = 0.46f;
                    break;
                case Surface.Asphalt:
                    // duller than concrete, gritty roll
                    AddNoiseBurst(d, 0, SR, 0.45f, 115f, 3600f, 650f, rr, 0.001f);
                    AddNoiseBurst(d, 0, SR, 0.22f, 55f, 600f, 80f, rr, 0.002f);
                    for (int g = 0; g < 8; g++) AddNoiseBurst(d, toe + (int)(R() * 0.05f * SR), SR, 0.06f + R() * 0.05f, 320f, 6000f, 2000f, rr);
                    AddNoiseBurst(d, toe, SR, 0.18f, 42f, 4500f, 1500f, rr, 0.008f);
                    peak = 0.42f;
                    break;
                case Surface.Tile:
                    // vinyl / tile floor: bright short tap, tiny ring, light toe tap
                    AddNoiseBurst(d, 0, SR, 0.55f, 175f, 7000f, 1800f, rr, 0.0006f);
                    AddDecaySines(d, 0, SR, 0.06f, 95f, 1850f + v * 40f, 3050f);
                    AddNoiseBurst(d, 0, SR, 0.12f, 70f, 900f, 120f, rr, 0.002f);
                    AddNoiseBurst(d, toe, SR, 0.28f, 190f, 7000f, 2000f, rr, 0.0006f);
                    peak = 0.45f;
                    break;
                case Surface.Metal:
                    AddNoiseBurst(d, 0, SR, 0.5f, 80f, 6000f, 600f, rr);
                    AddDecaySines(d, 0, SR, 0.3f, 18f, 620f + v * 40f, 1430f, 2510f);
                    peak = 0.55f;
                    break;
            }
            return Clip("step_" + s + v, d, SR, peak);
        }

        // ---------------------------------------------------------------- ambience

        AudioClip MakeWind()
        {
            var d = Loopable(24f, 3f, SRLow, buf =>
            {
                var lp = new Biquad(); float brown = 0f; var rr = new System.Random(77);
                for (int i = 0; i < buf.Length; i++)
                {
                    float t = i / (float)SRLow;
                    float gust = 0.55f + 0.3f * Mathf.Sin(t * 0.37f) + 0.2f * Mathf.Sin(t * 0.91f + 1.3f) + 0.1f * Mathf.Sin(t * 2.3f);
                    if (i % 64 == 0) lp.SetLP(250f + 650f * gust, 2.2f, SRLow);
                    brown = Mathf.Clamp(brown + Synth.Noise(rr) * 0.08f, -1f, 1f);
                    float w = lp.Process(brown * 0.5f + Synth.Noise(rr) * 0.25f) * gust;
                    buf[i] = w;
                }
            });
            return Clip("wind", d, SRLow, 0.6f);
        }

        void Chirp(float[] buf, int rate, int start, float f0, float f1, float len, float amp)
        {
            int n = (int)(len * rate); float ph = 0f;
            for (int i = 0; i < n && start + i < buf.Length; i++)
            {
                float t = i / (float)n;
                float f = Mathf.Lerp(f0, f1, t) + Mathf.Sin(t * 60f) * 200f;
                ph += f / rate;
                float env = Mathf.Sin(t * Mathf.PI);
                buf[start + i] += Mathf.Sin(ph * 2f * Mathf.PI) * env * amp;
            }
        }

        AudioClip MakeForestDay()
        {
            var d = Loopable(30f, 2f, SRLow, buf =>
            {
                var rr = new System.Random(88);
                var hp = Biquad.HP(2500f, 0.7f, SRLow);
                for (int i = 0; i < buf.Length; i++)
                {
                    float t = i / (float)SRLow;
                    float rustle = 0.5f + 0.5f * Mathf.Sin(t * 0.5f) * Mathf.Sin(t * 1.7f);
                    buf[i] += hp.Process(Synth.Noise(rr)) * 0.06f * rustle;
                }
                for (int b = 0; b < 26; b++)
                {
                    float at = (float)rr.NextDouble() * 30f;
                    int bird = rr.Next(0, 3);
                    float baseF = 2200f + bird * 900f + (float)rr.NextDouble() * 400f;
                    int notes = rr.Next(2, 6);
                    for (int n = 0; n < notes; n++)
                        Chirp(buf, SRLow, (int)((at + n * 0.14f) * SRLow), baseF, baseF * (bird == 1 ? 0.7f : 1.25f), 0.08f + bird * 0.03f, 0.18f * (0.4f + (float)rr.NextDouble()));
                }
            });
            return Clip("forest_day", d, SRLow, 0.5f);
        }

        AudioClip MakeForestNight()
        {
            var d = Loopable(30f, 2f, SRLow, buf =>
            {
                var rr = new System.Random(99);
                float[] cricketF = { 4100f, 4600f, 3900f, 5000f };
                float[] rate = { 2.1f, 1.7f, 2.6f, 1.3f };
                for (int i = 0; i < buf.Length; i++)
                {
                    float t = i / (float)SRLow;
                    float s = 0f;
                    for (int c = 0; c < cricketF.Length; c++)
                    {
                        float cyc = (t * rate[c] + c * 0.31f) % 1f;
                        float chirpOn = cyc < 0.25f ? 1f : 0f;
                        float pulse = Mathf.Max(0f, Mathf.Sin(t * 2f * Mathf.PI * 32f));
                        float dist = 0.35f + 0.65f * (0.5f + 0.5f * Mathf.Sin(t * 0.1f + c));
                        s += Mathf.Sin(2f * Mathf.PI * cricketF[c] * t) * chirpOn * pulse * 0.06f * dist;
                    }
                    buf[i] = s;
                }
                var lp = Biquad.LP(400f, 0.7f, SRLow);
                for (int i = 0; i < buf.Length; i++) buf[i] += lp.Process(Synth.Noise(rr)) * 0.05f;
                for (int f = 0; f < 10; f++)
                {
                    int st = (int)(rr.NextDouble() * 29f * SRLow);
                    for (int i = 0; i < SRLow * 0.25f && st + i < buf.Length; i++)
                    {
                        float t = i / (float)SRLow;
                        buf[st + i] += Synth.Saw(t * 180f) * Mathf.Sin(t / 0.25f * Mathf.PI) * 0.05f;
                    }
                }
            });
            return Clip("forest_night", d, SRLow, 0.45f);
        }

        AudioClip MakeRoomTone()
        {
            var d = Loopable(10f, 1f, SRLow, buf =>
            {
                var lp = Biquad.LP(220f, 0.7f, SRLow); var rr = new System.Random(5);
                for (int i = 0; i < buf.Length; i++)
                {
                    float t = i / (float)SRLow;
                    buf[i] = lp.Process(Synth.Noise(rr)) * 0.6f + Mathf.Sin(2f * Mathf.PI * 60f * t) * 0.05f;
                }
            });
            return Clip("room", d, SRLow, 0.25f);
        }

        AudioClip MakeHum()
        {
            var d = Loopable(4f, 0.5f, SRLow, buf =>
            {
                var rr = new System.Random(6);
                for (int i = 0; i < buf.Length; i++)
                {
                    float t = i / (float)SRLow;
                    float s = Mathf.Sin(2f * Mathf.PI * 120f * t) * 0.5f + Mathf.Sin(2f * Mathf.PI * 240f * t) * 0.25f + Mathf.Sin(2f * Mathf.PI * 360f * t) * 0.15f;
                    buf[i] = s * (0.8f + 0.2f * Synth.Noise(rr));
                }
            });
            return Clip("hum", d, SRLow, 0.3f);
        }

        AudioClip MakeFire()
        {
            var d = Loopable(6f, 1f, SRLow, buf =>
            {
                var rr = new System.Random(7); var lp = Biquad.LP(600f, 0.7f, SRLow);
                for (int i = 0; i < buf.Length; i++) buf[i] = lp.Process(Synth.Noise(rr)) * 0.5f;
                for (int c = 0; c < 70; c++) AddNoiseBurst(buf, (int)(rr.NextDouble() * (buf.Length - 2000)), SRLow, 0.5f * (float)rr.NextDouble(), 300f, 9000f, 1500f, rr);
            });
            return Clip("fire", d, SRLow, 0.6f);
        }

        AudioClip MakeOwl()
        {
            var d = Buf(2.2f, SRLow);
            float[] starts = { 0f, 0.55f, 0.8f, 1.35f };
            float[] lens = { 0.4f, 0.18f, 0.18f, 0.6f };
            for (int n = 0; n < starts.Length; n++)
            {
                int s = (int)(starts[n] * SRLow);
                int len = (int)(lens[n] * SRLow);
                for (int i = 0; i < len && s + i < d.Length; i++)
                {
                    float t = i / (float)SRLow, k = i / (float)len;
                    float f = 370f - 30f * k + Mathf.Sin(t * 30f) * 4f;
                    float env = Mathf.Sin(k * Mathf.PI);
                    d[s + i] += (Mathf.Sin(2f * Mathf.PI * f * t) + 0.2f * Mathf.Sin(4f * Mathf.PI * f * t)) * env * env;
                }
            }
            Echo(d, SRLow, 0.3f, 0.2f, 1);
            return Clip("owl", d, SRLow, 0.5f);
        }

        AudioClip MakeHowl()
        {
            var d = Buf(4.5f, SRLow); float ph = 0f;
            for (int i = 0; i < d.Length; i++)
            {
                float t = i / (float)SRLow, k = t / 4.5f;
                float f = 300f + 260f * Mathf.Sin(Mathf.Min(1f, k * 1.6f) * Mathf.PI * 0.5f) - 200f * Mathf.Max(0f, k - 0.7f) + Mathf.Sin(t * 33f) * 6f;
                ph += f / SRLow;
                float env = Mathf.Min(1f, t * 2f) * (1f - k);
                d[i] = (Mathf.Sin(ph * 2f * Mathf.PI) + 0.3f * Mathf.Sin(ph * 4f * Mathf.PI)) * env;
            }
            var lp = Biquad.LP(1200f, 0.7f, SRLow);
            for (int i = 0; i < d.Length; i++) d[i] = lp.Process(d[i]);
            Echo(d, SRLow, 0.7f, 0.35f, 2);
            return Clip("howl", d, SRLow, 0.5f);
        }

        AudioClip MakeTwig()
        {
            var d = Buf(0.5f, SR);
            AddNoiseBurst(d, 0, SR, 1f, 120f, 8000f, 900f, r);
            AddNoiseBurst(d, (int)(0.05f * SR), SR, 0.7f, 150f, 6000f, 700f, r);
            AddDecaySines(d, 0, SR, 0.3f, 60f, 900f, 1700f);
            return Clip("twig", d, SR, 0.8f);
        }

        AudioClip MakeBark()
        {
            var d = Buf(1.4f, SRLow);
            for (int b = 0; b < 2; b++)
            {
                int s = (int)(b * 0.45f * SRLow);
                var bp = Biquad.BP(900f, 3f, SRLow); float ph = 0f;
                for (int i = 0; i < SRLow * 0.2f; i++)
                {
                    float t = i / (float)SRLow;
                    ph += (420f - 900f * t) / SRLow;
                    float env = Mathf.Exp(-t * 14f) * Mathf.Min(1f, t * 200f);
                    d[s + i] += bp.Process(Synth.Saw(ph) + Synth.Noise(r) * 0.4f) * env;
                }
            }
            var lp = Biquad.LP(1500f, 0.7f, SRLow);
            for (int i = 0; i < d.Length; i++) d[i] = lp.Process(d[i]);
            Echo(d, SRLow, 0.35f, 0.25f, 2);
            return Clip("bark", d, SRLow, 0.5f);
        }

        AudioClip MakeThunder()
        {
            var d = Buf(5f, SRLow);
            AddNoiseBurst(d, 0, SRLow, 1f, 1.1f, 250f, 20f, r, 0.3f);
            AddNoiseBurst(d, (int)(0.2f * SRLow), SRLow, 0.6f, 2f, 900f, 60f, r, 0.05f);
            Echo(d, SRLow, 0.9f, 0.3f, 2);
            FadeOut(d, 1f, SRLow);
            return Clip("thunder", d, SRLow, 0.8f);
        }

        // ---------------------------------------------------------------- creatures

        AudioClip MakeGrowl(string name, float len, float baseF, int seed)
        {
            var rr = new System.Random(400 + seed);
            var d = Buf(len, SR);
            var bp1 = Biquad.BP(320f, 2f, SR); var bp2 = Biquad.BP(780f, 3f, SR);
            float ph = 0f, jitter = 0f;
            for (int i = 0; i < d.Length; i++)
            {
                float t = i / (float)SR, k = t / len;
                if (i % 200 == 0) jitter = (float)rr.NextDouble() * 0.3f - 0.15f;
                float f = baseF * (1f + jitter + 0.2f * Mathf.Sin(t * 7f));
                ph += f / SR;
                float trem = 0.6f + 0.4f * Mathf.Sin(t * 2f * Mathf.PI * 13f);
                float src = Synth.Saw(ph) + Synth.Noise(rr) * 0.6f;
                float env = Mathf.Min(1f, t * 8f) * Mathf.Min(1f, (1f - k) * 4f);
                d[i] = (bp1.Process(src) * 1.2f + bp2.Process(src) * 0.6f + src * 0.15f) * env * trem;
            }
            SoftClip(d, 2.5f);
            return Clip(name, d, SR, 0.9f);
        }

        AudioClip MakeShriek(string name, float len, float baseF)
        {
            var rr = new System.Random(500 + (int)baseF);
            var d = Buf(len, SR);
            float p1 = 0f, p2 = 0f, p3 = 0f;
            var bp = Biquad.BP(2400f, 1.2f, SR);
            for (int i = 0; i < d.Length; i++)
            {
                float t = i / (float)SR, k = t / len;
                float f = baseF * (1f + 0.7f * Mathf.Sin(k * Mathf.PI) + 0.05f * Mathf.Sin(t * 2f * Mathf.PI * 9f));
                p1 += f / SR; p2 += f * 1.013f / SR; p3 += f * 1.49f / SR;
                float src = Synth.Saw(p1) + Synth.Saw(p2) * 0.8f + Mathf.Sin(p3 * 2f * Mathf.PI) * 0.4f + Synth.Noise(rr) * 0.5f;
                float env = Mathf.Min(1f, t * 25f) * Mathf.Pow(1f - k, 0.7f);
                d[i] = (src * 0.4f + bp.Process(src)) * env;
            }
            SoftClip(d, 2f);
            Echo(d, SR, 0.23f, 0.2f, 1);
            return Clip(name, d, SR, 0.85f);
        }

        AudioClip MakeDeathHowl(string name, float len, float startF)
        {
            var rr = new System.Random((int)startF);
            var d = Buf(len, SR); float ph = 0f, ph2 = 0f;
            var lp = new Biquad();
            for (int i = 0; i < d.Length; i++)
            {
                float t = i / (float)SR, k = t / len;
                float f = Mathf.Lerp(startF, startF * 0.2f, Mathf.Pow(k, 0.7f)) * (1f + 0.04f * Mathf.Sin(t * 50f));
                ph += f / SR; ph2 += f * 0.501f / SR;
                if (i % 64 == 0) lp.SetLP(Mathf.Lerp(4000f, 300f, k), 1.5f, SR);
                float src = Synth.Saw(ph) + Synth.Saw(ph2) * 0.7f + Synth.Noise(rr) * (0.3f + k * 0.6f);
                float env = Mathf.Min(1f, t * 10f) * (1f - k);
                d[i] = lp.Process(src) * env;
            }
            SoftClip(d, 2f);
            return Clip(name, d, SR, 0.9f);
        }

        /// <summary>Formant-synthesized human-like vocalisations.</summary>
        AudioClip MakeVoice(string name, float len, float f0, int kind)
        {
            var rr = new System.Random(600 + kind);
            var d = Buf(len, SR);
            var f1 = new Biquad(); var f2 = new Biquad(); var f3 = new Biquad();
            float ph = 0f, jit = 0f;
            for (int i = 0; i < d.Length; i++)
            {
                float t = i / (float)SR, k = t / len;
                if (i % 64 == 0)
                {
                    float vowel = kind == 0 ? 0.5f + 0.5f * Mathf.Sin(t * 2.5f) : k;
                    f1.SetBP(Mathf.Lerp(700f, 450f, vowel), 6f, SR);
                    f2.SetBP(Mathf.Lerp(1100f, 850f, vowel), 7f, SR);
                    f3.SetBP(2500f, 8f, SR);
                }
                if (i % 300 == 0) jit = ((float)rr.NextDouble() - 0.5f) * (kind == 0 || kind == 2 ? 0.25f : 0.08f);
                float f = f0 * (1f + jit) * (kind == 2 || kind == 4 ? Mathf.Lerp(1.2f, 0.7f, k) : (kind == 3 ? Mathf.Lerp(1f, 1.4f, k) : 1f));
                ph += f / SR;
                float glottal = Mathf.Pow(Mathf.Max(0f, Mathf.Sin(ph * 2f * Mathf.PI)), 3f) - 0.3f;
                float src = glottal + Synth.Noise(rr) * (kind == 0 ? 0.35f : 0.15f);
                float env = Mathf.Min(1f, t * (kind == 4 ? 40f : 6f)) * Mathf.Pow(1f - k, kind == 4 ? 1.5f : 0.6f);
                d[i] = (f1.Process(src) * 1.2f + f2.Process(src) * 0.8f + f3.Process(src) * 0.3f) * env;
            }
            SoftClip(d, kind == 0 || kind == 3 ? 3f : 1.5f);
            return Clip(name, d, SR, 0.85f);
        }

        AudioClip MakeWhisper()
        {
            var d = Loopable(8f, 1f, SRLow, buf =>
            {
                var rr = new System.Random(77); var f1 = new Biquad(); var f2 = new Biquad();
                for (int i = 0; i < buf.Length; i++)
                {
                    float t = i / (float)SRLow;
                    if (i % 64 == 0)
                    {
                        float v = Mathf.PerlinNoise(t * 3f, 0.5f);
                        f1.SetBP(Mathf.Lerp(400f, 900f, v), 5f, SRLow);
                        f2.SetBP(Mathf.Lerp(1200f, 2600f, Mathf.PerlinNoise(t * 4f, 2f)), 6f, SRLow);
                    }
                    float syll = Mathf.Max(0f, Mathf.Sin(t * 2f * Mathf.PI * 3.3f + Mathf.Sin(t * 1.1f) * 3f));
                    float phrase = Mathf.PerlinNoise(t * 0.7f, 5f) > 0.45f ? 1f : 0.1f;
                    float n = Synth.Noise(rr);
                    buf[i] = (f1.Process(n) + f2.Process(n) * 0.7f) * syll * phrase;
                }
            });
            return Clip("whisper", d, SRLow, 0.5f);
        }

        AudioClip MakeBossRoar()
        {
            var a = MakeGrowl("tmp", 3f, 42f, 9);
            var data = new float[a.samples]; a.GetData(data, 0);
            var rr = new System.Random(901);
            float ph = 0f;
            for (int i = 0; i < data.Length; i++)
            {
                float t = i / (float)SR, k = t / 3f;
                float f = 520f * (1f + 0.5f * Mathf.Sin(k * Mathf.PI)) * (1f + 0.04f * Mathf.Sin(t * 60f));
                ph += f / SR;
                data[i] += (Synth.Saw(ph) * 0.35f + Synth.Noise(rr) * 0.2f) * Mathf.Sin(k * Mathf.PI) * 0.8f;
                data[i] += Mathf.Sin(2f * Mathf.PI * 32f * t) * 0.5f * Mathf.Sin(k * Mathf.PI);
            }
            UnityEngine.Object.Destroy(a);
            SoftClip(data, 1.8f);
            Echo(data, SR, 0.31f, 0.25f, 2);
            return Clip("boss_roar", data, SR, 0.95f);
        }

        // ---------------------------------------------------------------- music

        static float Piano(float t, float f)
        {
            if (t < 0f) return 0f;
            float env = Mathf.Exp(-t * 1.6f) * Mathf.Min(1f, t * 300f);
            return (Mathf.Sin(2f * Mathf.PI * f * t) + 0.45f * Mathf.Sin(4f * Mathf.PI * f * t) * Mathf.Exp(-t * 2f) + 0.2f * Mathf.Sin(6.02f * Mathf.PI * f * t) * Mathf.Exp(-t * 3f)) * env;
        }

        /// <summary>Plucked string (Karplus-Strong) — acoustic guitar / banjo-like tone.</summary>
        static void Pluck(float[] buf, int start, int rate, float freq, float amp, float decay, System.Random rr)
        {
            int n = Mathf.Max(2, Mathf.RoundToInt(rate / freq));
            var ring = new float[n];
            for (int i = 0; i < n; i++) ring[i] = (float)(rr.NextDouble() * 2.0 - 1.0);
            int len = (int)(rate * 3.2f);
            int idx = 0; float prev = 0f;
            for (int i = 0; i < len && start + i < buf.Length; i++)
            {
                float v = ring[idx];
                float nv = (v + prev) * 0.5f * decay;
                prev = v; ring[idx] = nv;
                idx = (idx + 1) % n;
                if (start + i >= 0) buf[start + i] += v * amp;
            }
        }

        /// <summary>Daytime theme: warm americana — fingerpicked guitar over a soft bass, adventure/investigation mood.</summary>
        AudioClip MakeDayMusic()
        {
            float bpm = 84f, beat = 60f / bpm; float len = beat * 64f;
            var d = Loopable(len, 2f, SRLow, buf =>
            {
                var rr = new System.Random(3003);
                // D - Bm - G - A  /  D - G - Em - A
                float[][] chords =
                {
                    new[] { 146.8f, 220f, 293.7f, 370f }, new[] { 123.5f, 185f, 246.9f, 293.7f }, new[] { 98f, 196f, 246.9f, 293.7f }, new[] { 110f, 220f, 277.2f, 329.6f },
                    new[] { 146.8f, 220f, 293.7f, 370f }, new[] { 98f, 196f, 246.9f, 293.7f }, new[] { 82.4f, 164.8f, 196f, 246.9f }, new[] { 110f, 220f, 277.2f, 329.6f },
                };
                int[] pick = { 0, 2, 1, 3, 2, 1, 3, 2 };
                for (int bar = 0; bar < 16; bar++)
                {
                    var ch = chords[bar % 8];
                    for (int e = 0; e < 8; e++)
                    {
                        float at = (bar * 4 + e * 0.5f) * beat + (float)rr.NextDouble() * 0.012f;
                        int st = (int)(at * SRLow);
                        float f = ch[pick[e]];
                        Pluck(buf, st, SRLow, f, e == 0 ? 0.32f : 0.2f, 0.996f, rr);
                    }
                    // walking bass on beats 1 and 3
                    for (int b = 0; b < 2; b++)
                    {
                        int st = (int)((bar * 4 + b * 2) * beat * SRLow);
                        float f = ch[0] * (b == 0 ? 0.5f : 0.75f);
                        for (int i = 0; i < SRLow * beat * 1.8f && st + i < buf.Length; i++)
                        {
                            float t = i / (float)SRLow;
                            buf[st + i] += Mathf.Sin(2f * Mathf.PI * f * t) * Mathf.Exp(-t * 2.2f) * Mathf.Min(1f, t * 200f) * 0.28f;
                        }
                    }
                    // soft brush on 2 and 4
                    for (int b = 1; b < 4; b += 2)
                        AddNoiseBurst(buf, (int)((bar * 4 + b) * beat * SRLow), SRLow, 0.035f, 18f, 5000f, 1200f, rr);
                }
                // simple melody (harmonica-like) in the second half
                float[] mel = { 587.3f, 659.3f, 740f, 659.3f, 587.3f, 493.9f, 440f, 493.9f, 587.3f, 740f, 659.3f, 587.3f, 554.4f, 493.9f, 440f, 440f };
                for (int n = 0; n < mel.Length; n++)
                {
                    int st = (int)((32 + n * 2) * beat * SRLow);
                    float f = mel[n];
                    for (int i = 0; i < SRLow * beat * 1.9f && st + i < buf.Length; i++)
                    {
                        float t = i / (float)SRLow;
                        float env = Mathf.Min(1f, t * 12f) * Mathf.Exp(-t * 0.9f);
                        float vib = 1f + 0.004f * Mathf.Sin(t * 2f * Mathf.PI * 5.5f);
                        buf[st + i] += (Mathf.Sin(2f * Mathf.PI * f * vib * t) + 0.35f * Mathf.Sin(4f * Mathf.PI * f * vib * t) + 0.15f * Mathf.Sin(6f * Mathf.PI * f * t)) * env * 0.07f;
                    }
                }
            });
            Echo(d, SRLow, 0.32f, 0.2f, 2);
            SoftClip(d, 1.2f);
            return Clip("music_day", d, SRLow, 0.6f);
        }

        AudioClip MakeExploreMusic()
        {
            float len = 64f;
            var d = Loopable(len, 4f, SRLow, buf =>
            {
                var rr = new System.Random(1001);
                var lp = new Biquad();
                float[] drone = { 55f, 55.4f, 82.4f, 110.2f, 130.8f };
                for (int i = 0; i < buf.Length; i++)
                {
                    float t = i / (float)SRLow;
                    float s = 0f;
                    for (int k = 0; k < drone.Length; k++)
                        s += Mathf.Sin(2f * Mathf.PI * drone[k] * t + Mathf.Sin(t * 0.2f * (k + 1)) * 2f) * (k < 2 ? 0.35f : 0.12f) * (0.6f + 0.4f * Mathf.Sin(t * 0.13f + k));
                    if (i % 64 == 0) lp.SetLP(300f + 500f * (0.5f + 0.5f * Mathf.Sin(t * 0.09f)), 1f, SRLow);
                    s += lp.Process(Synth.Noise(rr)) * 0.25f * (0.5f + 0.5f * Mathf.Sin(t * 0.21f));
                    buf[i] = s;
                }
                // sparse dissonant piano + bowed metal
                float[] notes = { 220f, 233.1f, 329.6f, 311.1f, 196f, 261.6f, 207.6f, 174.6f };
                for (int n = 0; n < 18; n++)
                {
                    float at = 2f + n * 3.6f + (float)rr.NextDouble() * 1.2f;
                    if (at > len) break;
                    float f = notes[rr.Next(0, notes.Length)];
                    int st = (int)(at * SRLow);
                    for (int i = 0; i < SRLow * 5 && st + i < buf.Length; i++)
                        buf[st + i] += Piano(i / (float)SRLow, f) * 0.18f;
                }
                for (int b = 0; b < 5; b++)
                {
                    int st = (int)((6f + b * 12f) * SRLow);
                    float f = 440f * (1f + b * 0.17f);
                    for (int i = 0; i < SRLow * 6 && st + i < buf.Length; i++)
                    {
                        float t = i / (float)SRLow;
                        float env = Mathf.Sin(t / 6f * Mathf.PI);
                        buf[st + i] += (Mathf.Sin(2f * Mathf.PI * f * t) + 0.5f * Mathf.Sin(2f * Mathf.PI * f * 2.76f * t) + 0.3f * Mathf.Sin(2f * Mathf.PI * f * 5.4f * t)) * env * env * 0.04f;
                    }
                }
            });
            Echo(d, SRLow, 0.5f, 0.25f, 2);
            return Clip("music_explore", d, SRLow, 0.7f);
        }

        AudioClip MakeCombatMusic()
        {
            float bpm = 104f, beat = 60f / bpm; float len = beat * 32f;
            var d = Loopable(len, 0.05f, SRLow, buf =>
            {
                var rr = new System.Random(2002);
                int[] pattern = { 1, 0, 0, 1, 0, 0, 1, 0, 1, 0, 0, 1, 0, 1, 0, 0 };
                for (int b = 0; b < 32 * 2 + 2; b++)
                {
                    if (pattern[b % 16] == 0) continue;
                    int st = (int)(b * beat * 0.5f * SRLow);
                    for (int i = 0; i < SRLow * 0.5f && st + i < buf.Length; i++)
                    {
                        float t = i / (float)SRLow;
                        float f = Mathf.Lerp(48f, 120f, Mathf.Exp(-t * 25f));
                        buf[st + i] += Mathf.Sin(2f * Mathf.PI * f * t) * Mathf.Exp(-t * 9f) * 0.8f;
                    }
                    AddNoiseBurst(buf, st, SRLow, 0.15f, 40f, 2000f, 200f, rr);
                }
                // tremolo strings (dissonant minor second)
                float p1 = 0f, p2 = 0f, p3 = 0f; var lp = Biquad.LP(1800f, 0.8f, SRLow);
                for (int i = 0; i < buf.Length; i++)
                {
                    float t = i / (float)SRLow;
                    float bar = Mathf.Floor(t / (beat * 8f)) % 4;
                    float root = bar == 0 ? 110f : (bar == 1 ? 116.5f : (bar == 2 ? 103.8f : 98f));
                    p1 += root * 2f / SRLow; p2 += root * 2f * 1.059f / SRLow; p3 += root * 3f / SRLow;
                    float trem = 0.55f + 0.45f * Mathf.Sin(t * 2f * Mathf.PI * 12f);
                    buf[i] += lp.Process(Synth.Saw(p1) + Synth.Saw(p2) * 0.7f + Synth.Saw(p3) * 0.3f) * 0.12f * trem;
                    buf[i] += Mathf.Sin(2f * Mathf.PI * root * 0.5f * t) * 0.18f;
                }
            });
            SoftClip(d, 1.4f);
            return Clip("music_combat", d, SRLow, 0.7f);
        }

        AudioClip MakeMenuMusic()
        {
            float len = 48f;
            var d = Loopable(len, 3f, SRLow, buf =>
            {
                float[] drone = { 55f, 82.4f, 110f };
                for (int i = 0; i < buf.Length; i++)
                {
                    float t = i / (float)SRLow; float s = 0f;
                    for (int k = 0; k < drone.Length; k++) s += Mathf.Sin(2f * Mathf.PI * drone[k] * t) * 0.15f * (0.7f + 0.3f * Mathf.Sin(t * 0.25f + k * 2f));
                    buf[i] = s;
                }
                // slow melancholic melody (A minor)
                float[] mel = { 440f, 392f, 329.6f, 293.7f, 329.6f, 261.6f, 246.9f, 220f, 261.6f, 293.7f, 329.6f, 220f };
                for (int n = 0; n < mel.Length; n++)
                {
                    int st = (int)((1f + n * 3.8f) * SRLow);
                    for (int i = 0; i < SRLow * 5 && st + i < buf.Length; i++)
                    {
                        float t = i / (float)SRLow;
                        buf[st + i] += Piano(t, mel[n]) * 0.3f + Piano(t, mel[n] * 0.5f) * 0.12f;
                    }
                }
            });
            Echo(d, SRLow, 0.45f, 0.3f, 3);
            return Clip("music_menu", d, SRLow, 0.7f);
        }

        AudioClip MakeStingStart()
        {
            var d = Buf(4f, SRLow);
            for (int i = 0; i < d.Length; i++)
            {
                float t = i / (float)SRLow;
                float swell = Mathf.Clamp01(t / 1.2f);
                d[i] += Mathf.Sin(2f * Mathf.PI * 41f * t) * (t < 1.2f ? swell * swell : Mathf.Exp(-(t - 1.2f) * 1.3f)) * 0.9f;
                d[i] += Synth.Saw(t * 82f) * 0.15f * (t < 1.2f ? swell : Mathf.Exp(-(t - 1.2f) * 2f));
            }
            AddNoiseBurst(d, (int)(1.2f * SRLow), SRLow, 0.6f, 3f, 400f, 30f, r);
            Echo(d, SRLow, 0.4f, 0.3f, 2);
            return Clip("sting_start", d, SRLow, 0.85f);
        }

        AudioClip MakeStingComplete(bool ending = false)
        {
            float len = ending ? 7f : 3.5f;
            var d = Buf(len, SRLow);
            float[] chord = ending ? new[] { 220f, 277.2f, 329.6f, 440f, 554.4f } : new[] { 261.6f, 329.6f, 392f, 523.3f };
            for (int n = 0; n < chord.Length; n++)
            {
                int st = (int)(n * 0.09f * SRLow);
                for (int i = 0; st + i < d.Length; i++) d[st + i] += Piano(i / (float)SRLow * (ending ? 0.5f : 1f), chord[n]) * 0.3f;
            }
            Echo(d, SRLow, 0.3f, 0.3f, 3);
            return Clip(ending ? "sting_end" : "sting_complete", d, SRLow, 0.8f);
        }

        AudioClip MakeChime(string name, float[] freqs, float len)
        {
            var d = Buf(len, SR);
            for (int n = 0; n < freqs.Length; n++)
                AddDecaySines(d, (int)(n * 0.08f * SR), SR, 0.5f, 6f, freqs[n], freqs[n] * 2f);
            return Clip(name, d, SR, 0.6f);
        }

        AudioClip MakeScare()
        {
            var d = Buf(2.2f, SR);
            float[] f = { 1480f, 1568f, 1661f, 1397f };
            float[] p = new float[4];
            for (int i = 0; i < d.Length; i++)
            {
                float t = i / (float)SR;
                float s = 0f;
                for (int k = 0; k < 4; k++) { p[k] += f[k] * (1f + 0.02f * Mathf.Sin(t * 40f + k)) / SR; s += Synth.Saw(p[k]); }
                float env = Mathf.Min(1f, t * 40f) * Mathf.Exp(-t * 1.8f);
                d[i] = s * 0.25f * env + Mathf.Sin(2f * Mathf.PI * 45f * t) * Mathf.Exp(-t * 3f) * 0.8f;
            }
            SoftClip(d, 1.5f);
            return Clip("sting_scare", d, SR, 0.85f);
        }

        // ---------------------------------------------------------------- misc / ui

        AudioClip MakePaper()
        {
            var d = Buf(0.5f, SR);
            for (int c = 0; c < 18; c++) AddNoiseBurst(d, (int)(r.NextDouble() * 0.35f * SR), SR, 0.4f, 60f, 9000f, 2500f, r, 0.005f);
            return Clip("paper", d, SR, 0.5f);
        }

        // ---------------------------------------------------------------- doors (natural: latch, air, wooden bump — no horror creak)

        AudioClip MakeDoorOpen(int v)
        {
            var rr = new System.Random(810 + v);
            var d = Buf(0.8f, SR);
            AddNoiseBurst(d, 0, SR, 0.45f, 260f, 6500f, 1500f, rr, 0.0005f);              // latch bolt
            AddDecaySines(d, 0, SR, 0.1f, 130f, 2350f + v * 300f, 3700f);
            AddNoiseBurst(d, (int)(0.035f * SR), SR, 0.25f, 300f, 6000f, 1800f, rr, 0.0005f);
            AddNoiseBurst(d, (int)(0.06f * SR), SR, 0.1f, 5f, 800f, 120f, rr, 0.12f);      // air of the swing
            AddDecaySines(d, (int)(0.05f * SR), SR, 0.08f, 40f, 140f + v * 30f, 260f);      // panel moving off the frame
            return Clip("door_open" + v, d, SR, 0.55f);
        }

        AudioClip MakeDoorClose(int v)
        {
            var rr = new System.Random(830 + v);
            var d = Buf(0.7f, SR);
            int hit = (int)(0.16f * SR);
            AddNoiseBurst(d, 0, SR, 0.09f, 7f, 700f, 120f, rr, 0.08f);                     // swing
            AddDecaySines(d, hit, SR, 0.42f, 32f, 105f + v * 25f, 185f + v * 30f, 330f);  // wooden panel meets the frame
            AddNoiseBurst(d, hit, SR, 0.35f, 60f, 2200f, 80f, rr, 0.001f);
            AddNoiseBurst(d, hit + (int)(0.012f * SR), SR, 0.3f, 320f, 7500f, 2000f, rr, 0.0005f); // latch catches
            AddDecaySines(d, hit + (int)(0.012f * SR), SR, 0.08f, 160f, 2600f, 4100f);
            return Clip("door_close" + v, d, SR, 0.62f);
        }

        AudioClip MakeRollUp()
        {
            var rr = new System.Random(850);
            float len = 2.4f;
            var d = Buf(len, SR);
            AddNoiseBurst(d, 0, SR, 0.25f, 0.6f, 280f, 40f, rr, 0.15f);                    // drum rumble
            for (float t = 0.05f; t < 2.0f; t += 0.035f + (float)rr.NextDouble() * 0.03f)   // slats rattling over the drum
                AddNoiseBurst(d, (int)(t * SR), SR, 0.06f + (float)rr.NextDouble() * 0.08f, 140f, 5000f, 900f, rr, 0.001f);
            AddDecaySines(d, (int)(2.05f * SR), SR, 0.35f, 22f, 160f, 410f, 950f);            // stop clunk
            AddNoiseBurst(d, (int)(2.05f * SR), SR, 0.3f, 50f, 3000f, 100f, rr, 0.001f);
            return Clip("rollup", d, SR, 0.6f);
        }

        /// <summary>Police-drama action cue for armed encounters: tom hits and a short low brass stab (not a horror scare).</summary>
        AudioClip MakeStingAction()
        {
            var rr = new System.Random(77);
            var d = Buf(1.6f, SR);
            foreach (float at in new[] { 0f, 0.18f, 0.36f })
            {
                int st = (int)(at * SR);
                AddDecaySines(d, st, SR, 0.5f, 9f, 82f, 123f);
                AddNoiseBurst(d, st, SR, 0.25f, 30f, 1500f, 60f, rr, 0.001f);
            }
            int b = (int)(0.36f * SR);
            float[] chord = { 98f, 146.8f, 196f, 233f };
            var lp = Biquad.LP(1400f, 0.8f, SR);
            for (int i = b; i < d.Length; i++)
            {
                float t = (i - b) / (float)SR;
                float env = Mathf.Min(1f, t / 0.02f) * Mathf.Exp(-t * 2.4f);
                float x = 0f;
                foreach (float f in chord) { float ph = f * t; x += (2f * (ph - Mathf.Floor(ph + 0.5f))) * 0.25f; }
                d[i] += lp.Process(x) * env * 0.6f;
            }
            return Clip("sting_action", d, SR, 0.75f);
        }

        // ---------------------------------------------------------------- daytime birds

        AudioClip MakeBirdSong(int v)
        {
            var rr = new System.Random(900 + v);
            var d = Buf(2.2f, SRLow);
            float baseF = 2300f + v * 420f + (float)rr.NextDouble() * 300f;
            int phrase = rr.Next(3, 9);
            float t = 0.02f;
            for (int n = 0; n < phrase; n++)
            {
                float len = 0.05f + (float)rr.NextDouble() * (v % 2 == 0 ? 0.08f : 0.16f);
                float f0 = baseF * (0.85f + (float)rr.NextDouble() * 0.35f);
                float f1 = f0 * (v % 3 == 0 ? 1.35f : (v % 3 == 1 ? 0.75f : 1.05f));
                Chirp(d, SRLow, (int)(t * SRLow), f0, f1, len, 0.35f * (0.6f + (float)rr.NextDouble() * 0.4f));
                t += len + 0.03f + (float)rr.NextDouble() * 0.12f;
                if (t > 2.0f) break;
            }
            return Clip("bird" + v, d, SRLow, 0.5f);
        }

        // ---------------------------------------------------------------- vehicle (pitched at runtime by RPM)

        AudioClip MakeEngine(bool load)
        {
            const float f0 = 40f;   // firing fundamental at idle; the AudioSource pitch scales it with RPM
            var rr = new System.Random(load ? 71 : 70);
            var d = Loopable(2f, 0.25f, SRLow, buf =>
            {
                var lp = Biquad.LP(load ? 2400f : 900f, 0.8f, SRLow);
                var nlp = Biquad.LP(load ? 1400f : 420f, 0.7f, SRLow); var nhp = Biquad.HP(120f, 0.7f, SRLow);
                float[] ph = new float[10];
                for (int k = 0; k < ph.Length; k++) ph[k] = (float)rr.NextDouble();
                float jitter = 0f;
                for (int i = 0; i < buf.Length; i++)
                {
                    float t = i / (float)SRLow;
                    if (i % 220 == 0) jitter = ((float)rr.NextDouble() - 0.5f) * 0.25f;
                    float burble = 0.75f + 0.25f * Mathf.Sin(2f * Mathf.PI * f0 * 0.5f * t) + jitter * 0.4f;
                    float x = 0f;
                    for (int k = 1; k <= 10; k++) x += Mathf.Sin(2f * Mathf.PI * (f0 * k * t + ph[k - 1])) / Mathf.Pow(k, load ? 0.8f : 1.25f);
                    x = lp.Process(x * burble);
                    float noise = nhp.Process(nlp.Process(Synth.Noise(rr))) * (load ? 0.45f : 0.18f) * (0.6f + 0.4f * burble);
                    buf[i] += x * 0.6f + noise;
                }
            });
            return Clip(load ? "engine_load" : "engine_idle", d, SRLow, 0.7f);
        }

        AudioClip MakeTireRoll()
        {
            var rr = new System.Random(72);
            var d = Loopable(3f, 0.5f, SRLow, buf =>
            {
                var lp = Biquad.LP(380f, 0.7f, SRLow); var hp = Biquad.HP(35f, 0.7f, SRLow); var lp2 = Biquad.LP(3500f, 0.7f, SRLow); var hp2 = Biquad.HP(900f, 0.7f, SRLow);
                for (int i = 0; i < buf.Length; i++)
                {
                    float n = Synth.Noise(rr);
                    buf[i] = hp.Process(lp.Process(n)) * 0.8f + hp2.Process(lp2.Process(n)) * 0.08f;
                }
            });
            return Clip("tire_roll", d, SRLow, 0.6f);
        }

        AudioClip MakeEngineStart()
        {
            var rr = new System.Random(73);
            var d = Buf(1.9f, SRLow);
            var lp = Biquad.LP(1200f, 0.8f, SRLow);
            float ph = 0f, ph2 = 0f;
            for (int i = 0; i < d.Length; i++)
            {
                float t = i / (float)SRLow;
                float x = 0f;
                if (t < 0.85f)
                {   // starter motor cranking: whine plus compression pulses
                    ph += (180f + t * 60f) / SRLow;
                    float crank = Mathf.Max(0f, Mathf.Sin(2f * Mathf.PI * (5.5f + t * 2f) * t));
                    x = Mathf.Sin(2f * Mathf.PI * ph) * 0.15f + lp.Process(Synth.Noise(rr)) * crank * 0.5f;
                }
                else
                {   // catches: revs up then settles to idle
                    float u = t - 0.85f;
                    float rpm = 40f * (1f + 1.2f * Mathf.Exp(-u * 3f) * Mathf.Min(1f, u * 8f));
                    ph2 += rpm / SRLow;
                    for (int k = 1; k <= 8; k++) x += Mathf.Sin(2f * Mathf.PI * ph2 * k) / Mathf.Pow(k, 1.1f);
                    x = lp.Process(x * 0.5f) * Mathf.Min(1f, u * 10f) * (1f - Mathf.Clamp01((t - 1.6f) / 0.3f));
                }
                d[i] += x;
            }
            return Clip("engine_start", d, SRLow, 0.7f);
        }

        AudioClip MakeCarDoor(bool close)
        {
            var rr = new System.Random(close ? 75 : 74);
            var d = Buf(0.6f, SR);
            if (close)
            {
                AddDecaySines(d, 0, SR, 0.5f, 26f, 85f, 140f, 410f);
                AddNoiseBurst(d, 0, SR, 0.4f, 45f, 1800f, 60f, rr, 0.001f);
                AddNoiseBurst(d, (int)(0.01f * SR), SR, 0.22f, 300f, 7000f, 2200f, rr, 0.0005f);
                AddDecaySines(d, (int)(0.01f * SR), SR, 0.06f, 90f, 1900f, 3300f);
            }
            else
            {
                AddNoiseBurst(d, 0, SR, 0.4f, 280f, 6500f, 1800f, rr, 0.0005f);
                AddDecaySines(d, 0, SR, 0.08f, 120f, 2100f, 3500f);
                AddDecaySines(d, (int)(0.04f * SR), SR, 0.12f, 35f, 120f, 260f);
            }
            return Clip(close ? "car_door_close" : "car_door_open", d, SR, 0.6f);
        }

        AudioClip MakeCarCrash()
        {
            var rr = new System.Random(76);
            var d = Buf(1.2f, SR);
            AddDecaySines(d, 0, SR, 0.6f, 12f, 55f, 95f);
            AddNoiseBurst(d, 0, SR, 0.7f, 9f, 3200f, 80f, rr, 0.001f);
            AddDecaySines(d, 0, SR, 0.25f, 7f, 310f, 527f, 880f, 1340f);
            for (int g = 0; g < 10; g++) AddNoiseBurst(d, (int)((0.05f + rr.NextDouble() * 0.4f) * SR), SR, 0.1f, 80f, 9000f, 2500f, rr);
            return Clip("car_crash", d, SR, 0.8f);
        }

        AudioClip MakeCreak()
        {
            var d = Buf(1.3f, SR); float ph = 0f;
            var bp = Biquad.BP(800f, 2f, SR);
            for (int i = 0; i < d.Length; i++)
            {
                float t = i / (float)SR, k = t / 1.3f;
                float f = 180f + 260f * k + 50f * Mathf.Sin(t * 9f);
                ph += f / SR;
                float stick = (Mathf.Sin(t * 2f * Mathf.PI * 23f) > 0.2f ? 1f : 0.3f);
                float src = Synth.Saw(ph) * stick;
                d[i] = (bp.Process(src) + src * 0.1f) * Mathf.Sin(k * Mathf.PI);
            }
            return Clip("creak", d, SR, 0.55f);
        }

        AudioClip MakeJingle()
        {
            var d = Buf(0.8f, SR);
            for (int k = 0; k < 7; k++) AddDecaySines(d, (int)(r.NextDouble() * 0.3f * SR), SR, 0.4f, 18f, 3200f + k * 410f, 5100f + k * 300f);
            return Clip("jingle", d, SR, 0.6f);
        }

        AudioClip MakeHeartbeat()
        {
            var d = Buf(1f, SR);
            float[] at = { 0f, 0.22f };
            foreach (var a in at)
            {
                int st = (int)(a * SR);
                for (int i = 0; i < SR * 0.2f; i++)
                {
                    float t = i / (float)SR;
                    d[st + i] += Mathf.Sin(2f * Mathf.PI * Mathf.Lerp(40f, 70f, Mathf.Exp(-t * 30f)) * t) * Mathf.Exp(-t * 25f) * (a == 0 ? 1f : 0.7f);
                }
            }
            return Clip("heartbeat", d, SR, 0.9f);
        }

        AudioClip MakeMedkit()
        {
            var d = Buf(1.2f, SR);
            AddNoiseBurst(d, 0, SR, 0.4f, 10f, 6000f, 1500f, r, 0.05f);
            AddNoiseBurst(d, (int)(0.4f * SR), SR, 0.5f, 6f, 5000f, 2000f, r, 0.1f);
            AddDecaySines(d, (int)(0.9f * SR), SR, 0.3f, 8f, 880f, 1320f);
            return Clip("medkit", d, SR, 0.6f);
        }

        AudioClip MakeLocked()
        {
            var d = Buf(0.5f, SR);
            MetalClick(d, 0f, 1f, 1500f); MetalClick(d, 0.12f, 0.8f, 1300f);
            AddNoiseBurst(d, 0, SR, 0.4f, 20f, 500f, 60f, r);
            return Clip("locked", d, SR, 0.7f);
        }

        AudioClip MakeBurn()
        {
            var d = Buf(3f, SRLow);
            AddNoiseBurst(d, 0, SRLow, 1f, 1.2f, 1200f, 80f, r, 0.4f);
            for (int c = 0; c < 60; c++) AddNoiseBurst(d, (int)(r.NextDouble() * 2.5f * SRLow), SRLow, 0.4f, 200f, 8000f, 1500f, r);
            return Clip("burn", d, SRLow, 0.8f);
        }
    }
}
