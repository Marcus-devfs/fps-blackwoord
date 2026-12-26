using System.Collections.Generic;
using UnityEngine;
using static TheLastCounty.Synth;

namespace TheLastCounty
{
    /// <summary>
    /// Recorded effects (CC0, see ASSET_CREDITS.md) under Resources/Audio, used in place of the synthesized
    /// shots, reload foley and human voices when present. Every getter falls back to the synthesized clip,
    /// so a build without the folder still has sound. Animal voices are untouched.
    /// </summary>
    public partial class SoundBank
    {
        // pistol (1911 .45), bolt rifles (1917, Tikka, Arisaka), shotguns (Nova, CD, Model 12) — near (player, stereo) and from in front of
        // the shooter (other men, mono for 3D)
        public AudioClip[] PistolNear, PistolFar, RifleNear, RifleFar, ShotgunNear, ShotgunFar;
        // the same shots heard from far away (no crack, long roll), what the place answers (valley, room), bullets passing by, a gun hitting the ground
        public AudioClip[] PistolDist, RifleDist, ShotgunDist, TailOut, TailIn, Whiz, GunDrop;
        public AudioClip[] MagOut, MagIn, SlideRack, RoundIn, ShellIn, MetalHits, Ricochets;
        public AudioClip[] HumanPainClips, HumanDeathClips;
        public AudioClip BreechClose;
        public int RecordedCount { get; private set; }
        readonly Dictionary<string, int> lastPick = new Dictionary<string, int>();

        void LoadRecorded()
        {
            PistolNear = Load("Audio/Weapons/Pistol", "shot_"); PistolFar = Load("Audio/Weapons/Pistol", "mid_"); PistolDist = Load("Audio/Weapons/Pistol", "dist_");
            RifleNear = Load("Audio/Weapons/Rifle", "shot_"); RifleFar = Load("Audio/Weapons/Rifle", "mid_"); RifleDist = Load("Audio/Weapons/Rifle", "dist_");
            ShotgunNear = Load("Audio/Weapons/Shotgun", "shot_"); ShotgunFar = Load("Audio/Weapons/Shotgun", "mid_"); ShotgunDist = Load("Audio/Weapons/Shotgun", "dist_");
            TailOut = Load("Audio/Weapons/Tails", "out_"); TailIn = Load("Audio/Weapons/Tails", "in_"); Whiz = Load("Audio/Weapons/Whiz", "whiz_"); GunDrop = Load("Audio/Foley", "gun_drop_");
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
        /// <summary>
        /// The player's own shot: the dry blast plus what the place gives back. In the open the valley answers for two seconds;
        /// inside a room it is short, close and louder. The blast alone never sounded like a .45, only like a snap.
        /// </summary>
        public void PlayPlayerShot(NpcGun kind, Vector3 at)
        {
            float vol = kind == NpcGun.Pistol ? 0.95f : 1f, pitch = Random.Range(0.97f, 1.03f);
            AudioManager.UI(PlayerShot(kind), vol, pitch);
            float room = Enclosure(at), weight = kind == NpcGun.Pistol ? 0.8f : 1f;
            if (room < 0.95f) AudioManager.UI(Pick(TailOut, "to", null), 0.85f * weight * (1f - room), pitch * (kind == NpcGun.Pistol ? 1.04f : 0.9f));
            if (room > 0.05f) AudioManager.UI(Pick(TailIn, "ti", null), 0.8f * weight * room, pitch * (kind == NpcGun.Pistol ? 1f : 0.86f));
        }

        static float encAt = -10f, encVal; static Vector3 encPos;
        /// <summary>0 = open air, 1 = closed room: roof close above and walls around. Kept for half a second, a burst does not repeat the rays.</summary>
        public static float Enclosure(Vector3 p)
        {
            if (Time.time - encAt < 0.5f && Time.time >= encAt && (p - encPos).sqrMagnitude < 1f) return encVal;
            encAt = Time.time; encPos = p;
            int mask = ~((1 << Layers.Player) | (1 << Layers.Viewmodel) | (1 << 2) | (1 << EnemyBase.EnemyLayer));
            if (!Physics.Raycast(p, Vector3.up, 7f, mask, QueryTriggerInteraction.Ignore)) { encVal = 0f; return encVal; }
            int walls = 0;
            for (int i = 0; i < 6; i++) if (Physics.Raycast(p, Quaternion.Euler(0, i * 60f + 15f, 0) * Vector3.forward, 11f, mask, QueryTriggerInteraction.Ignore)) walls++;
            encVal = Mathf.Clamp01((walls - 1) / 4f);
            return encVal;
        }

        public bool HasRecordedPistolReload => MagOut != null && MagOut.Length > 0 && MagIn != null && MagIn.Length > 0;
        public AudioClip PlayerShellIn(bool shotgun) => shotgun ? Pick(ShellIn, "psi", ShellInsert) : Pick(RoundIn, "pri", ShellInsert);

        // ---- other men (3D)
        /// <summary>
        /// Shot of an armed man at <paramref name="pos"/>. Close by it is the gun itself; with distance the crack goes and the roll of
        /// the valley stays, arriving late (sound does 343 m/s: the flash is seen first). Behind a wall it is duller and lower.
        /// </summary>
        public void PlayNpcShot(NpcGun kind, Vector3 pos)
        {
            AudioClip c, far; float min, max, vol;
            switch (kind)
            {
                case NpcGun.Rifle: c = Pick(RifleFar, "nr", RifleShot); far = Pick(RifleDist, "nrd", null); min = 9f; max = 260f; vol = 1f; break;
                case NpcGun.Shotgun: c = Pick(ShotgunFar, "ns", ShotgunBlast); far = Pick(ShotgunDist, "nsd", null); min = 8f; max = 170f; vol = 1f; break;
                case NpcGun.Pistol: c = Pick(PistolFar, "np", GunshotEnemy); far = Pick(PistolDist, "npd", null); min = 6f; max = 150f; vol = 1f; break;
                default: c = GunshotEnemy; far = null; min = 4f; max = 120f; vol = 1f; break;
            }
            var am = AudioManager.I; if (am == null) return;
            var ear = Camera.main != null ? Camera.main.transform.position : pos;
            float d = Vector3.Distance(ear, pos), delay = d / 343f, pitch = Random.Range(0.96f, 1.04f);
            bool wall = d > 3f && Physics.Linecast(pos, ear, ~((1 << Layers.Player) | (1 << Layers.Viewmodel) | (1 << 2) | (1 << EnemyBase.EnemyLayer)), QueryTriggerInteraction.Ignore);
            float away = far != null ? Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(30f, 110f, d)) : 0f;
            if (away < 0.98f) am.PlayAt(c, pos, vol * (1f - away) * (wall ? 0.5f : 1f), pitch, min, max, delay);
            if (far != null && (away > 0.02f || wall)) am.PlayAt(far, pos, vol * Mathf.Max(away, wall ? 0.7f : 0f), pitch, min * 2.2f, max * 2f, delay);
            // fired in the same room as the player: the room rings
            if (!wall && d < 14f) { float room = Enclosure(ear); if (room > 0.3f) am.Play2D(Pick(TailIn, "ti", null), 0.45f * room, pitch); }
        }

        /// <summary>A bullet that passed close to the player's head: snap and hiss at the point of the path nearest to the ear.</summary>
        public void BulletPass(Vector3 from, Vector3 to)
        {
            if (Whiz == null || Whiz.Length == 0 || Camera.main == null || AudioManager.I == null) return;
            Vector3 ear = Camera.main.transform.position, ab = to - from; float len = ab.sqrMagnitude; if (len < 4f) return;
            float k = Vector3.Dot(ear - from, ab) / len; if (k < 0.05f || k > 1f) return;
            Vector3 p = from + ab * k; float miss = Vector3.Distance(p, ear); if (miss > 3f) return;
            AudioManager.I.PlayAt(Pick(Whiz, "wz", null), p, Mathf.Lerp(1f, 0.45f, miss / 3f), Random.Range(0.92f, 1.1f), 2f, 25f);
            NearMisses++;
        }
        public static int NearMisses;
        public AudioClip NpcMagOut() => Pick(MagOut, "nmo", SlideClick);
        public AudioClip NpcMagIn() => Pick(MagIn, "nmi", SlideClick);
        public AudioClip NpcSlide() => Pick(SlideRack, "nsl", SlideClick);
        public AudioClip NpcBolt() => RifleBolt;
        public AudioClip NpcRound() => Pick(RoundIn, "nro", ShellInsert);
        public AudioClip NpcShell() => Pick(ShellIn, "nsh", ShellInsert);
        public AudioClip NpcBreechClose() => BreechClose != null ? BreechClose : SlideClick;
        public AudioClip Ricochet() => Pick(Ricochets, "ric", null);

        // ---- human voices: men of Lyle's gang and Voss's guards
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
