using System.Collections.Generic;
using UnityEngine;

namespace TheLastCounty
{
    /// <summary>Pooled one-shot playback (2D and 3D), music layers and volume settings.</summary>
    public class AudioManager : MonoBehaviour
    {
        public static AudioManager I;
        public static float MasterVolume = 0.9f, MusicVolume = 0.6f, SfxVolume = 1f;

        readonly List<AudioSource> pool = new List<AudioSource>();
        int next;
        AudioSource music1, music2, combat, stinger;
        AudioClip currentMusic;
        float combatTarget, combatLevel;
        public float MusicDuck = 1f;

        void Awake()
        {
            I = this;
            for (int i = 0; i < 40; i++)
            {
                var go = new GameObject("sfx" + i);
                go.transform.SetParent(transform, false);
                var s = go.AddComponent<AudioSource>();
                s.playOnAwake = false;
                s.rolloffMode = AudioRolloffMode.Logarithmic;
                s.dopplerLevel = 0f;
                pool.Add(s);
            }
            music1 = MakeMusicSource("music1");
            music2 = MakeMusicSource("music2");
            combat = MakeMusicSource("combat");
            stinger = MakeMusicSource("stinger"); stinger.loop = false;
        }

        AudioSource MakeMusicSource(string n)
        {
            var go = new GameObject(n);
            go.transform.SetParent(transform, false);
            var s = go.AddComponent<AudioSource>();
            s.loop = true; s.spatialBlend = 0f; s.playOnAwake = false; s.volume = 0f; s.priority = 0;
            return s;
        }

        AudioSource NextSource()
        {
            for (int k = 0; k < pool.Count; k++)
            {
                var s = pool[(next + k) % pool.Count];
                if (!s.isPlaying) { next = (next + k + 1) % pool.Count; return s; }
            }
            next = (next + 1) % pool.Count;
            return pool[next];
        }

        public AudioSource Play2D(AudioClip clip, float vol = 1f, float pitch = 1f)
        {
            if (clip == null) return null;
            var s = NextSource();
            s.transform.position = Vector3.zero;
            s.spatialBlend = 0f;
            s.clip = clip; s.volume = vol * SfxVolume; s.pitch = pitch; s.loop = false;
            s.Play();
            return s;
        }

        public AudioSource PlayAt(AudioClip clip, Vector3 pos, float vol = 1f, float pitch = 1f, float minDist = 2f, float maxDist = 60f, float delay = 0f)
        {
            if (clip == null) return null;
            var s = NextSource();
            s.transform.position = pos;
            s.spatialBlend = 1f;
            s.minDistance = minDist; s.maxDistance = maxDist;
            s.clip = clip; s.volume = vol * SfxVolume; s.pitch = pitch; s.loop = false;
            if (delay > 0.01f) s.PlayDelayed(delay); else s.Play();
            return s;
        }

        public static void At(AudioClip clip, Vector3 pos, float vol = 1f, float pitchVar = 0.08f, float minDist = 2f, float maxDist = 60f)
        {
            if (I != null) I.PlayAt(clip, pos, vol, 1f + Random.Range(-pitchVar, pitchVar), minDist, maxDist);
        }
        public static void UI(AudioClip clip, float vol = 0.8f, float pitch = 1f)
        {
            if (I != null) I.Play2D(clip, vol, pitch);
        }
        public static AudioClip Pick(AudioClip[] arr) => arr == null || arr.Length == 0 ? null : arr[Random.Range(0, arr.Length)];

        public void SetMusic(AudioClip clip)
        {
            if (clip == currentMusic) return;
            currentMusic = clip;
            // crossfade: swap sources
            var tmp = music1; music1 = music2; music2 = tmp;
            music1.clip = clip;
            music1.volume = 0f;
            if (clip != null) music1.Play();
        }

        public void SetCombat(float level) { combatTarget = Mathf.Clamp01(level); }

        public static bool MuteStings;

        public void Sting(AudioClip clip, float vol = 0.9f)
        {
            if (clip == null || MuteStings) return;
            stinger.clip = clip; stinger.volume = vol * MusicVolume; stinger.Play();
        }

        void Update()
        {
            AudioListener.volume = MasterVolume;
            float dt = Time.unscaledDeltaTime;
            combatLevel = Mathf.MoveTowards(combatLevel, combatTarget, dt * (combatTarget > combatLevel ? 0.8f : 0.2f));
            float mv = MusicVolume * MusicDuck;
            music1.volume = Mathf.MoveTowards(music1.volume, mv * (1f - combatLevel * 0.85f), dt * 0.4f);
            music2.volume = Mathf.MoveTowards(music2.volume, 0f, dt * 0.4f);
            if (music2.volume <= 0f && music2.isPlaying) music2.Stop();

            if (combat.clip == null && SoundBank.I != null) combat.clip = SoundBank.I.MusicCombat;
            if (combatLevel > 0.01f && !combat.isPlaying && combat.clip != null) combat.Play();
            combat.volume = mv * combatLevel * 0.9f;
            if (combatLevel <= 0.01f && combat.isPlaying) combat.Stop();
        }
    }
}
