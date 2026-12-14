using UnityEngine;

namespace TheLastCounty
{
    /// <summary>
    /// Layered ambience (wind, day/night forest, interior room tone), random night one-shots
    /// and music direction (exploration / combat / tension).
    /// </summary>
    public class AmbientAudio : MonoBehaviour
    {
        AudioSource wind, forestDay, forestNight, room, heartbeat;
        float oneShotT = 8f, combatHold;
        public bool musicEnabled = true;

        public static AmbientAudio Create(Transform parent)
        {
            var go = new GameObject("AmbientAudio");
            go.transform.SetParent(parent, false);
            return go.AddComponent<AmbientAudio>();
        }

        AudioSource Loop(string n, AudioClip c)
        {
            var go = new GameObject(n);
            go.transform.SetParent(transform, false);
            var s = go.AddComponent<AudioSource>();
            s.clip = c; s.loop = true; s.spatialBlend = 0f; s.volume = 0f; s.playOnAwake = false;
            if (c != null) { s.time = Random.Range(0f, Mathf.Max(0f, c.length - 0.1f)); s.Play(); }
            return s;
        }

        void Start()
        {
            var sb = SoundBank.I;
            wind = Loop("Wind", sb.Wind);
            forestDay = Loop("ForestDay", sb.ForestDay);
            forestNight = Loop("ForestNight", sb.ForestNight);
            room = Loop("Room", sb.RoomTone);
            heartbeat = Loop("Heartbeat", sb.Heartbeat);
        }

        void Update()
        {
            var p = PlayerController.I;
            var gm = GameManager.I;
            if (p == null || gm == null) return;
            float dt = Time.unscaledDeltaTime;
            bool playing = gm.State == GameState.Playing || gm.State == GameState.Paused || gm.State == GameState.Dead;
            float n = DayNight.I != null ? DayNight.I.Night01 : 0f;
            Vector3 pos = p.transform.position;
            float forest = WorldMap.ForestDensity(pos.x, pos.z);
            float alt = Mathf.Clamp01((pos.y - 25f) / 60f);
            float indoor = p.IsIndoors ? 1f : 0f;
            float outdoor = 1f - indoor * 0.75f;
            float mul = playing ? 1f : 0f;

            Fade(wind, (0.12f + alt * 0.3f + n * 0.05f) * outdoor * mul, dt);
            Fade(forestDay, (1f - n) * (0.25f + forest * 0.35f) * outdoor * mul, dt);
            Fade(forestNight, n * (0.3f + forest * 0.35f) * outdoor * mul, dt);
            Fade(room, indoor * 0.22f * mul, dt);
            float lowHp = Mathf.Clamp01(1f - p.health / 35f);
            Fade(heartbeat, p.IsDead ? 0f : lowHp * 0.8f * mul, dt * 2f);
            PostFX.I?.SetLowHealth(p.IsDead ? 0f : lowHp);

            if (gm.State != GameState.Playing) return;

            // random night/forest one-shots
            oneShotT -= Time.deltaTime;
            if (oneShotT <= 0f)
            {
                oneShotT = Random.Range(9f, 22f) * (n > 0.5f ? 0.7f : 1.4f);
                var sb = SoundBank.I;
                Vector3 dir = Quaternion.Euler(0, Random.Range(0f, 360f), 0) * Vector3.forward;
                float r = Random.value;
                bool oco = GameEvents.Has("oco_started") && !GameEvents.Has("boss_dead");   // eerie sounds only during the optional supernatural case
                float town = Ext.FlatDistance(pos, Vector3.zero);
                if (n > 0.5f)
                {
                    if (r < 0.35f) AudioManager.At(sb.Owl, pos + dir * Random.Range(30f, 60f) + Vector3.up * 8f, 0.35f, 0.1f, 10f, 120f);
                    else if (r < 0.55f && town < 160f) AudioManager.At(sb.DogBark, pos + dir * 70f, 0.3f, 0.1f, 10f, 150f);
                    else if (oco && r < 0.75f) AudioManager.At(sb.Howl, pos + dir * 90f, 0.5f, 0.15f, 30f, 400f);
                    else if (oco && forest > 0.3f) AudioManager.At(sb.TwigSnap, pos + dir * Random.Range(8f, 16f), 0.55f, 0.2f, 3f, 40f);
                }
                else
                {
                    // daytime: songbirds everywhere outdoors, dogs in town
                    if (!p.IsIndoors && r < 0.7f && sb.BirdSongs != null)
                    {
                        oneShotT *= 0.35f;
                        Vector3 bp = pos + dir * Random.Range(8f, 30f) + Vector3.up * Random.Range(3f, 9f);
                        AudioManager.At(AudioManager.Pick(sb.BirdSongs), bp, Random.Range(0.18f, 0.32f), 0.12f, 4f, 60f);
                    }
                    else if (r < 0.85f && town < 160f) AudioManager.At(sb.DogBark, pos + dir * 50f, 0.3f, 0.1f, 10f, 150f);
                }
            }

            // music direction
            if (!musicEnabled || AudioManager.I == null) return;
            int chasing = EnemyBase.ChasingCount();
            if (chasing > 0) combatHold = 5f; else combatHold -= Time.deltaTime;
            AudioManager.I.SetCombat(combatHold > 0f ? Mathf.Clamp01(0.6f + chasing * 0.2f) : 0f);
            AudioManager.I.SetMusic(n < 0.45f && SoundBank.I.MusicDay != null ? SoundBank.I.MusicDay : SoundBank.I.MusicExplore);
            AudioManager.I.MusicDuck = Mathf.Lerp(0.55f, 1f, n);
        }

        static void Fade(AudioSource s, float target, float dt)
        {
            if (s == null) return;
            s.volume = Mathf.MoveTowards(s.volume, target * AudioManager.SfxVolume, dt * 0.5f);
        }
    }
}
