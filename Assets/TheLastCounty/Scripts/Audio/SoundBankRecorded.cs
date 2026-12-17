using System.Collections.Generic;
using UnityEngine;
using static TheLastCounty.Synth;

namespace TheLastCounty
{
    /// <summary>
    /// Recorded effects (CC0, see ASSET_CREDITS.md) under Resources/Audio, used in place of the synthesized
    /// shots, reload foley and human voices when present. Every getter falls back to the synthesized clip,
    /// so a build without the folder still has sound. Animal, creature and possessed voices are untouched.
    /// </summary>
    public partial class SoundBank
    {
        // pistol (1911 .45), bolt rifles (1917, Tikka, Arisaka), shotguns (Nova, CD, Model 12) — near (player, stereo) and from in front of
        // the shooter (other men, mono for 3D)
        public AudioClip[] PistolNear, PistolFar, RifleNear, RifleFar, ShotgunNear, ShotgunFar;
        public AudioClip[] MagOut, MagIn, SlideRack, RoundIn, ShellIn, MetalHits, Ricochets;
        public AudioClip[] HumanPainClips, HumanDeathClips;
        public AudioClip BreechClose;
        public int RecordedCount { get; private set; }
        readonly Dictionary<string, int> lastPick = new Dictionary<string, int>();

        void LoadRecorded()
        {
            PistolNear = Load("Audio/Weapons/Pistol", "near_"); PistolFar = Load("Audio/Weapons/Pistol", "far_");
            RifleNear = Load("Audio/Weapons/Rifle", "near_"); RifleFar = Load("Audio/Weapons/Rifle", "far_");
            ShotgunNear = Load("Audio/Weapons/Shotgun", "near_"); ShotgunFar = Load("Audio/Weapons/Shotgun", "far_");
            MagOut = Load("Audio/Foley", "mag_out_"); MagIn = Load("Audio/Foley", "mag_in_"); SlideRack = Load("Audio/Foley", "slide_");
            RoundIn = Load("Audio/Foley", "round_in_"); ShellIn = Load("Audio/Foley", "shell_in_");
            MetalHits = Load("Audio/Impacts", "metal_");
            HumanPainClips = Load("Audio/Voice/HumanPain", "");
            HumanDeathClips = Load("Audio/Voice/HumanDeath", "");
            // ricochets are synthesized: no CC0 recording was found (see ASSET_CREDITS.md)
            Ricochets = new AudioClip[3];
            for (int i = 0; i < Ricochets.Length; i++) Ricochets[i] = MakeRicochet(i);
            BreechClose = MakeMechanism("breech", 21, (0f, 1500f, 0.9f), (0.05f, 2600f, 0.6f));
            // recorded metal rings join the synthesized metal hits
            if (MetalHits.Length > 0 && ImpactMetal != null)
            {
                var all = new List<AudioClip>(ImpactMetal); all.AddRange(MetalHits);
                ImpactMetal = all.ToArray();
            }
            Debug.Log("[SoundBank] gravados: " + RecordedCount + " clipes (pistola " + PistolNear.Length + "/" + PistolFar.Length + ", rifle " + RifleNear.Length + "/" + RifleFar.Length +
                      ", escopeta " + ShotgunNear.Length + "/" + ShotgunFar.Length + ", dor " + HumanPainClips.Length + ", morte " + HumanDeathClips.Length + ")");
        }

        AudioClip[] Load(string folder, string prefix)
        {
            var all = Resources.LoadAll<AudioClip>(folder);
            var l = new List<AudioClip>();
            foreach (var c in all) if (c != null && c.name.StartsWith(prefix)) l.Add(c);
            l.Sort((a, b) => string.CompareOrdinal(a.name, b.name));
            RecordedCount += l.Count;
            return l.ToArray();
        }

        /// <summary>Random variant, never the same one twice in a row.</summary>
        AudioClip Pick(AudioClip[] set, string key, AudioClip fallback)
        {
            if (set == null || set.Length == 0) return fallback;
            if (set.Length == 1) return set[0];
            lastPick.TryGetValue(key, out int last);
            int i = Random.Range(0, set.Length - 1);
            if (i >= last) i++;
            lastPick[key] = i;
            return set[i];
        }

        // ---- player (2D)
        public AudioClip PlayerShot(NpcGun kind)
        {
            switch (kind)
            {
                case NpcGun.Rifle: return Pick(RifleNear, "pr", RifleShot);
                case NpcGun.Shotgun: return Pick(ShotgunNear, "ps", ShotgunBlast);
                default: return Pick(PistolNear, "pp", Gunshot);
            }
        }
        public bool HasRecordedPistolReload => MagOut != null && MagOut.Length > 0 && MagIn != null && MagIn.Length > 0;
        public AudioClip PlayerShellIn(bool shotgun) => shotgun ? Pick(ShellIn, "psi", ShellInsert) : Pick(RoundIn, "pri", ShellInsert);

        // ---- other men (3D)
        /// <summary>Shot of an armed man at <paramref name="pos"/>: its own recording per gun, 3D with distance falloff.</summary>
        public void PlayNpcShot(NpcGun kind, Vector3 pos)
        {
            AudioClip c; float min, max, vol;
            switch (kind)
            {
                case NpcGun.Rifle: c = Pick(RifleFar, "nr", RifleShot); min = 6f; max = 260f; vol = 1f; break;
                case NpcGun.Shotgun: c = Pick(ShotgunFar, "ns", ShotgunBlast); min = 5f; max = 170f; vol = 1f; break;
                case NpcGun.Pistol: c = Pick(PistolFar, "np", GunshotEnemy); min = 4f; max = 130f; vol = 0.95f; break;
                default: c = GunshotEnemy; min = 4f; max = 120f; vol = 1f; break;
            }
            AudioManager.At(c, pos, vol, 0.04f, min, max);
        }
        public AudioClip NpcMagOut() => Pick(MagOut, "nmo", SlideClick);
        public AudioClip NpcMagIn() => Pick(MagIn, "nmi", SlideClick);
        public AudioClip NpcSlide() => Pick(SlideRack, "nsl", SlideClick);
        public AudioClip NpcBolt() => RifleBolt;
        public AudioClip NpcRound() => Pick(RoundIn, "nro", ShellInsert);
        public AudioClip NpcShell() => Pick(ShellIn, "nsh", ShellInsert);
        public AudioClip NpcBreechClose() => BreechClose != null ? BreechClose : SlideClick;
        public AudioClip Ricochet() => Pick(Ricochets, "ric", null);

        // ---- human voices: men of Lyle's gang and Voss's guards (not animals, creatures or the possessed)
        public AudioClip HumanPain() => Pick(HumanPainClips, "hp", PlayerHurt);
        public AudioClip HumanDeath() => Pick(HumanDeathClips, "hd", PlayerDeath);

        /// <summary>Bullet glancing off metal or stone: a short crack and a falling, doppler-like whine.</summary>
        AudioClip MakeRicochet(int seed)
        {
            var rr = new System.Random(300 + seed);
            float len = 0.7f + seed * 0.08f;
            var d = Buf(len, SR);
            AddNoiseBurst(d, 0, SR, 0.7f, 120f, 7000f, 1500f, rr);
            float f0 = 2600f + seed * 420f, f1 = 900f + seed * 120f, ph = 0f;
            for (int i = 0; i < d.Length; i++)
            {
                float t = i / (float)SR;
                float k = t / len;
                float f = Mathf.Lerp(f0, f1, Mathf.Sqrt(k)) * (1f + 0.02f * Mathf.Sin(t * 70f));
                ph += 2f * Mathf.PI * f / SR;
                float env = Mathf.Clamp01(t / 0.012f) * Mathf.Exp(-t * (5.5f - seed * 0.6f));
                d[i] += (Mathf.Sin(ph) * 0.55f + Mathf.Sin(ph * 2.01f) * 0.12f) * env * 0.6f;
            }
            return Clip("ricochet" + seed, d, SR, 0.6f);
        }
    }
}
