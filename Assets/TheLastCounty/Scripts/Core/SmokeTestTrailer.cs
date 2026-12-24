using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace TheLastCounty
{
    /// <summary>
    /// The launch trailer: the real county filmed frame by frame, in four groups that can run on different machines at once
    /// (-tlcWorldParts trailer_noite / trailer_rostos / trailer_ashford / trailer_campo; "trailer" films them all). The game clock is
    /// locked to 30 frames a second however long each one takes to draw. Every take goes to its own folder of pictures;
    /// Tools/trailer/montar.py cuts them, grades them and lays voices, effects and music. Adding "prova" keeps two small pictures a
    /// second, to check the framing. Harper's truck stays out of the picture: its model may not be sold.
    /// </summary>
    public partial class SmokeTest
    {
        const int TrFps = 30; static int trW = 1920, trH = 1080;
        static string trDir; static bool trDraft; static RenderTexture trRt; static Texture2D trTex; static int trMask; static string trName = ""; static Volume trVol; static DepthOfField trDof; static ColorAdjustments trCol; static float trFog = -1f, trMist = 1f; static PlayerController trP;

        /// <summary>Where the camera stands, what it looks at, the lens (vertical angle), what is in focus (0 = everything) and how much the hand shakes.</summary>
        struct Look { public Vector3 pos, at; public float fov, focus, shake; public Look(Vector3 p, Vector3 a, float f, float focus = 0f, float shake = 0.25f) { pos = p; at = a; fov = f; this.focus = focus; this.shake = shake; } }

        static float Ease(float u) => u * u * (3f - 2f * u);
        static Vector3 At(float x, float z, float up) => WorldMap.Ground(new Vector2(x, z)) + Vector3.up * up;
        static Vector3 Dir(float yaw) => Quaternion.Euler(0f, yaw, 0f) * Vector3.forward;

        /// <summary>Between takes (and between the kept frames of a rehearsal) nothing is drawn: the world only goes on living.</summary>
        static void Blind(bool on)
        {
            labCam.cullingMask = on ? 0 : trMask; labCam.GetUniversalAdditionalCameraData().renderPostProcessing = !on; labCam.GetUniversalAdditionalCameraData().renderShadows = !on;
        }

        static void PlaceCam(Look l, float t)
        {
            labCam.fieldOfView = l.fov; labCam.transform.position = l.pos; float k = l.shake * l.fov / 45f;
            var hand = Quaternion.Euler((Mathf.PerlinNoise(t * 0.9f, 3.1f) - 0.5f) * 3.2f * k, (Mathf.PerlinNoise(7.7f, t * 0.8f) - 0.5f) * 3.2f * k, (Mathf.PerlinNoise(t * 0.6f, 11.3f) - 0.5f) * 1.6f * k);
            labCam.transform.rotation = Quaternion.LookRotation(l.at - l.pos) * hand;
            if (trFog >= 0f) { RenderSettings.fogDensity = trFog; if (DayNight.I != null) DayNight.I.Apply(); RenderSettings.fogDensity = trFog; RenderSettings.fogColor *= trMist; } trDof.active = l.focus > 0.01f; if (trDof.active) { trDof.focusDistance.Override(l.focus); }
        }

        /// <summary>Films one take: where the camera stands at each moment (0..1), and what happens meanwhile (seconds).</summary>
        static IEnumerator Take(string name, float secs, Func<float, Look> cam, Action<float> tick = null)
        {
            if (!Wanted(name)) yield break;
            trName = name; string d = Path.Combine(trDir, name); Directory.CreateDirectory(d); int n = Mathf.RoundToInt(secs * TrFps); float real = Time.realtimeSinceStartup; GraphicsQuality.SetAmbientOcclusion(cam(0f).focus < 0.01f);   // up close the half-size contact shadows stain the skin
            // what is drawn follows the main camera (districts, grass, interiors, lamps): stand at the first frame until it settles
            for (int i = 0; i < 26; i++) { Blind(i < 18); PlaceCam(cam(0f), 0f); yield return null; }
            for (int i = 0; i < n; i++)
            {
                bool keep = !trDraft || i % 15 == 7; Blind(!keep);
                tick?.Invoke(i / (float)TrFps); PlaceCam(cam(n > 1 ? i / (n - 1f) : 0f), i / (float)TrFps);
                yield return new WaitForEndOfFrame();
                if (keep) Keep(d, i);
                yield return null;
            }
            GraphicsQuality.SetAmbientOcclusion(true); Blind(true); Debug.Log("TLC_SMOKE trailer " + name + ": " + n + " quadros em " + (Time.realtimeSinceStartup - real).ToString("0") + " s");
        }

        /// <summary>"so_ruth_volte,so_incendio" among the parts: only those takes of the group are filmed again.</summary>
        static bool Wanted(string name) => trOnly.Count == 0 || trOnly.Contains(name);
        static readonly HashSet<string> trOnly = new HashSet<string>();
        /// <summary>Street and porch lamps around a close-up go out: the film lights do the work.</summary>
        static List<GameObject> LampsOff(Vector3 at, float reach)
        {
            var off = new List<GameObject>(); foreach (var l in FindObjectsByType<Light>(FindObjectsSortMode.None)) if (l != null && l.type != LightType.Directional && !l.transform.IsChildOf(trP.transform) && LC.Flat(l.transform.position, at) < reach) { l.gameObject.SetActive(false); off.Add(l.gameObject); } return off;
        }

        static void Keep(string d, int i)
        {
            var a = RenderTexture.active; RenderTexture.active = trRt; trTex.ReadPixels(new Rect(0, 0, trW, trH), 0, 0); RenderTexture.active = a;
            File.WriteAllBytes(Path.Combine(d, "f" + i.ToString("0000") + ".jpg"), trTex.EncodeToJPG(96));
        }

        /// <summary>No passing traffic between the camera and the shooting.</summary>
        static void Quiet(float reach) { foreach (var o in RoadVehicle.All.ToArray()) if (o != null && o.traffic && LC.Flat(o.transform.position, trP.transform.position) < reach) o.gameObject.SetActive(false); }

        /// <summary>One take through Harper's own eyes, weapon and hands included: exactly what the player sees.</summary>
        static IEnumerator Eyes(string name, float secs, Action<float> tick = null)
        {
            if (!Wanted(name)) yield break;
            trName = name; string d = Path.Combine(trDir, name); Directory.CreateDirectory(d); int n = Mathf.RoundToInt(secs * TrFps); var c = trP.cam; trDof.active = false; int mask = c.cullingMask, vm = trP.viewCam != null ? trP.viewCam.cullingMask : 0;
            labCam.enabled = false; labCam.tag = "Untagged"; c.targetTexture = trRt; c.enabled = true;
            for (int i = -20; i < n; i++)
            {
                bool keep = i >= 0 && (!trDraft || i % 15 == 7); bool see = keep || i > -8 && i < 0; c.cullingMask = see ? mask : 0; if (trP.viewCam != null) trP.viewCam.cullingMask = see ? vm : 0;
                tick?.Invoke(i / (float)TrFps); if (i % 10 == 0) Quiet(16f); yield return new WaitForEndOfFrame(); if (keep) Keep(d, i); yield return null;
            }
            Debug.Log("TLC_SMOKE trailer " + name + ": " + n + " quadros"); c.cullingMask = mask; if (trP.viewCam != null) trP.viewCam.cullingMask = vm; c.targetTexture = null; c.enabled = false; labCam.tag = "MainCamera"; labCam.enabled = true;
        }

        // ------------------------------------------------------------------ actors

        /// <summary>The mouth of a recorded line, measured from its samples: the film clock is not the clock of the sound card.</summary>
        class TrMouth
        {
            readonly float[] x, lo, hi; readonly int sr;
            public TrMouth(string clip)
            {
                var c = Resources.Load<AudioClip>("Voice/" + clip); if (c == null) { Debug.LogError("TLC_SMOKE world: trailer sem a fala " + clip); return; }
                c.LoadAudioData(); var raw = new float[c.samples * c.channels]; if (!c.GetData(raw, 0)) { Debug.LogError("TLC_SMOKE world: trailer não leu a fala " + clip); return; }
                sr = c.frequency; x = new float[c.samples]; lo = new float[c.samples]; hi = new float[c.samples]; float a = 1f - Mathf.Exp(-2f * Mathf.PI * 800f / sr), b = 1f - Mathf.Exp(-2f * Mathf.PI * 2700f / sr), l = 0f, m = 0f;
                for (int i = 0; i < x.Length; i++) { float s = raw[i * c.channels]; l += (s - l) * a; m += (s - m) * b; x[i] = s; lo[i] = l; hi[i] = s - m; }
            }
            public void Say(HumanAnimator h, float t)
            {
                if (h == null || x == null) return; int c = (int)(t * sr), w = sr / 45; if (c < 0 || c >= x.Length) { h.talking = false; h.Lip(0f, -1); return; }
                float e = 0f, el = 0f, eh = 0f; int n = 0; for (int i = Mathf.Max(0, c - w); i < Mathf.Min(x.Length, c + w); i++) { e += x[i] * x[i]; el += lo[i] * lo[i]; eh += hi[i] * hi[i]; n++; }
                float level = Mathf.Clamp01((Mathf.Sqrt(e / Mathf.Max(1, n)) - 0.012f) * 7f); h.talking = true; e += 1e-6f;
                h.Lip(level * 0.52f, level < 0.05f ? -1 : eh / e > 0.4f ? 1 : el / e > 0.8f ? 0 : el / e > 0.45f ? 3 : 2);
            }
        }

        static NpcCharacter Actor(string who, Vector2 at, float yaw, bool woman, Mood mood, float amount)
        {
            var n = NpcCharacter.Create(null, WorldMap.Ground(at), yaw, who, Color.gray, Color.gray, Color.gray, false, woman); n.baseMood = mood; n.baseMoodAmount = amount; n.mortal = false; return n;
        }

        /// <summary>A close-up of someone saying a recorded line, lit like a film set (key across the face, soft fill, a rim that lifts the hair off the
        /// background), a long lens that follows the head, nobody else and no parked car in the way.</summary>
        static IEnumerator Close(string name, float secs, NpcCharacter n, string clip, float from, float side, float d0, float d1, Color key, Color rim, float power = 1f, float fov = 24f, float up = 0f, Vector3 front = default)
        {
            var mouth = new TrMouth(clip); var eye = new GameObject("OlharDoTrailer").transform; var t = n.transform; Vector3 f = front.sqrMagnitude > 0.1f ? front : t.forward, r = Vector3.Cross(Vector3.up, f); float sg = Mathf.Sign(side); var h = n.human;
            float tall = h != null && h.body != null ? h.body.def.height : 1.75f; Vector3 Eyes() => h != null && h.body != null && h.body.head != null ? h.body.head.position + Vector3.up * 0.07f : t.position + Vector3.up * (tall * 0.93f);
            var hid = new List<GameObject>(); foreach (var o in NpcCharacter.All.ToArray()) if (o != null && o != n && o.gameObject.activeSelf && LC.Flat(o.transform.position, t.position) < 7f) hid.Add(o.gameObject);
            foreach (var o in FindObjectsByType<RoadVehicle>(FindObjectsSortMode.None)) if (o != null && o.gameObject.activeInHierarchy && LC.Flat(o.transform.position, t.position + f * 1.5f) < 5f) hid.Add(o.gameObject);
            foreach (var o in hid) o.SetActive(false);
            if (h != null) h.film = true; Vector3 e0 = Eyes(); eye.position = e0 + (f + r * side * 0.35f).normalized * d0 - Vector3.up * 1.6f; n.LookAt(eye); for (float w = 0f; w < 1.6f; w += Time.deltaTime) { n.LookAt(eye); yield return null; }
            Vector3 sm = Eyes(); e0 = sm; eye.position = e0 + (f + r * side * 0.35f).normalized * d0 - Vector3.up * 1.6f;
            Look L(float u) { sm = Vector3.Lerp(sm, Eyes(), 0.07f); float d = Mathf.Lerp(d0, d1, Ease(u)); Vector3 p = e0 + (f + r * side).normalized * d + Vector3.up * (0.03f + up); return new Look(p, sm - Vector3.up * 0.06f + r * 0.05f * sg, fov, Vector3.Distance(p, Eyes()) - 0.06f, 0.14f); }
            var lights = new List<Light> { Lamp(e0 + f * 1.15f - r * sg * 1.35f + Vector3.up * 0.75f, e0, key, 6.2f * power, 3.6f, 50f), Lamp(e0 + f * 1.6f + r * sg * 0.9f - Vector3.up * 0.4f, e0, Color.Lerp(key, Color.white, 0.5f), 1.9f * power, 3.6f, 55f), Lamp(e0 - f * 1.3f + r * sg * 0.95f + Vector3.up * 0.85f, e0 - Vector3.up * 0.1f, rim, 8.5f * power, 3.2f, 60f) };
            foreach (var l in lights) l.shadows = LightShadows.None;
            // the light from behind stops at the skull: without a shadow it went through the head and painted the inside of the open mouth blue
            lights[2].shadows = LightShadows.Soft; lights[2].shadowBias = 0.03f; lights[2].shadowNormalBias = 0.3f; lights[2].shadowNearPlane = 0.1f;
            yield return Take(name, secs, L, s => { n.LookAt(eye); mouth.Say(h, s - 0.6f + from); });   // the voice starts 0.6 s into the take
            foreach (var l in lights) if (l != null) Destroy(l.gameObject); foreach (var o in hid) if (o != null) o.SetActive(true);
            if (h != null) { h.talking = false; h.film = false; } Destroy(eye.gameObject);
        }

        static void Third(bool on) { if (PlayerView.Third != on) PlayerView.I.Toggle(); }
        static void Stand(Vector2 at, float yaw) { trP.Teleport(WorldMap.Ground(at) + Vector3.up * 0.1f, yaw); trP.SetPitch(0f); }
        /// <summary>Weather and hour, how open the lens is (stops) and, when the shot wants its own, how thick the fog is and how much light it catches.</summary>
        static void Sky(DayNight.Weather w, float hour, float stops = 0.42f, float fog = -1f, float mist = 1f) { var d = DayNight.I; if (d == null) return; d.weather = w; d.SetHour(hour); trCol?.postExposure.Override(stops); trFog = fog; trMist = mist; }
        static readonly Color Warm = new Color(1f, 0.78f, 0.55f), Day = new Color(1f, 0.93f, 0.84f), Cold = new Color(0.55f, 0.72f, 1f), Sunset = new Color(1f, 0.55f, 0.28f);
        static Light Lamp(Vector3 at, Vector3 to, Color c, float power, float range, float angle)
        {
            var l = new GameObject("LuzDoTrailer").AddComponent<Light>(); l.type = LightType.Spot; l.transform.position = at; l.transform.rotation = Quaternion.LookRotation(to - at); l.color = c; l.intensity = power; l.range = range; l.spotAngle = angle; l.innerSpotAngle = angle * 0.4f; l.shadows = LightShadows.Soft; return l;
        }

        /// <summary>Turns Harper to the nearest living man of the group and, when the aim is there, fires every so often.</summary>
        static Action<float> Gunfight(string group, float every, float first)
        {
            float next = first; EnemyBase foe = null; var P = trP;
            return t =>
            {
                P.health = P.maxHealth; GameInput.DebugFire = false; if (foe == null || !foe.IsAlive) foe = EnemyBase.All.Where(e => e != null && e.group == group && e.IsAlive).OrderBy(e => LC.Flat(e.transform.position, P.transform.position)).FirstOrDefault(); if (foe == null) return;
                Vector3 d = foe.transform.position + Vector3.up * 1.15f - (P.transform.position + Vector3.up * 1.62f); float want = Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg, now = Mathf.MoveTowardsAngle(P.transform.eulerAngles.y, want, 4f);
                P.Teleport(P.transform.position, now); P.SetPitch(-Mathf.Atan2(d.y, new Vector2(d.x, d.z).magnitude) * Mathf.Rad2Deg);
                if (t >= next && Mathf.Abs(Mathf.DeltaAngle(now, want)) < 3f) { GameInput.DebugFire = true; next = t + every; Debug.Log("TLC_SMOKE trailer tiro " + trName + " " + t.ToString("0.00", System.Globalization.CultureInfo.InvariantCulture)); }
            };
        }

        static void Clean(LcScene s) { LivingCounty.I?.ClearAll(); if (s != null) foreach (var e in EnemyBase.All.ToArray()) if (e != null && e.group == s.group) Destroy(e.gameObject); GameInput.DebugAim = GameInput.DebugFire = false; if (trP != null) { trP.health = trP.maxHealth; trP.Weapons?.HolsterNow(); } LawDirector.I?.Unit?.Dismiss(); }

        // ------------------------------------------------------------------ the day of filming

        static IEnumerator TrailerLab(PlayerController P, string dir, bool draft)
        {
            if (string.IsNullOrEmpty(dir)) { Debug.LogError("TLC_SMOKE world: trailer sem pasta de saída"); yield break; }
            trP = P; trDir = Path.Combine(dir, "trailer"); trDraft = draft; trW = draft ? 960 : 1920; trH = draft ? 540 : 1080; Directory.CreateDirectory(trDir);
            trRt = new RenderTexture(trW, trH, 24, RenderTextureFormat.ARGB32); trTex = new Texture2D(trW, trH, TextureFormat.RGB24, false);
            GraphicsQuality.Apply(GraphicsQuality.Ultra); int cap = Time.captureFramerate; Time.captureFramerate = TrFps; HumanAnimator.LabLive = true; ActivityDirector.AllowInSmoke = true; FarmDirector.AllowInSmoke = true;
            bool third = PlayerView.Third; P.cam.enabled = false; labCam.tag = "MainCamera"; labCam.enabled = true; labCam.targetTexture = trRt; labCam.farClipPlane = P.cam.farClipPlane; labCam.nearClipPlane = 0.08f; trMask = labCam.cullingMask;
            var data = labCam.GetUniversalAdditionalCameraData(); data.antialiasing = AntialiasingMode.SubpixelMorphologicalAntiAliasing; data.antialiasingQuality = AntialiasingQuality.High;
            trVol = new GameObject("LenteDoTrailer").AddComponent<Volume>(); trVol.isGlobal = true; trVol.priority = 50f; var prof = ScriptableObject.CreateInstance<VolumeProfile>(); trVol.profile = prof;
            trDof = prof.Add<DepthOfField>(true); trDof.mode.Override(DepthOfFieldMode.Bokeh); trDof.focalLength.Override(85f); trDof.aperture.Override(2.8f); trDof.active = false; trCol = prof.Add<ColorAdjustments>(true); trCol.postExposure.Override(0.42f);
            var truck = Vehicle.PlayerTruck; if (truck != null) truck.gameObject.SetActive(false);
            P.Weapons?.HolsterNow(); GameInput.DebugMove = Vector2.zero; Blind(true); trOnly.Clear(); { var a = Environment.GetCommandLineArgs(); int i = Array.IndexOf(a, "-tlcWorldParts"); if (i >= 0 && i + 1 < a.Length) foreach (var w in a[i + 1].Split(',')) if (w.Trim().StartsWith("so_")) trOnly.Add(w.Trim().Substring(3)); }
            bool all = AskedPart("trailer");
            if (all || AskedPart("trailer_rostos")) yield return TrailerFaces();
            if (all || AskedPart("trailer_noite")) yield return TrailerNight();
            if (all || AskedPart("trailer_ashford")) yield return TrailerAshford();
            if (all || AskedPart("trailer_campo")) yield return TrailerCountry();
            Blind(false); Time.captureFramerate = cap; labCam.targetTexture = null; Destroy(trVol.gameObject); GameInput.DebugMove = null; ActivityDirector.AllowInSmoke = FarmDirector.AllowInSmoke = HumanAnimator.LabLive = false; Sky(DayNight.Weather.Clear, 9f); Third(third); if (truck != null) truck.gameObject.SetActive(true); P.cam.enabled = true;
        }

        /// <summary>The people: they look at Harper and say it to his face.</summary>
        static IEnumerator TrailerFaces()
        {
            // the sheriff, outside her station in the morning
            Third(false); Sky(DayNight.Weather.Overcast, 8.2f); Stand(new Vector2(-30f, -12f), 0f); yield return GameWait(2f);
            var a = Actor(StoryContent.Sheriff, new Vector2(-37f, 7.6f), 96f, true, Mood.Angry, 0.25f);
            yield return Close("ruth_sumico", 5.6f, a, "ruth/200de52d", 0f, 0.42f, 1.75f, 1.45f, Day, Cold);
            Sky(DayNight.Weather.Clear, 17.5f, 0.6f); a.baseMood = Mood.Sad; a.baseMoodAmount = 0.35f; yield return GameWait(1f); var off = LampsOff(a.transform.position, 14f); yield return Close("ruth_volte", 5.6f, a, "ruth/de3450f8", 0f, -0.38f, 1.7f, 1.35f, Day, Sunset, 0.55f); foreach (var o in off) if (o != null) o.SetActive(true); Destroy(a.gameObject);
            // the gravedigger among his graves, at nightfall
            Sky(DayNight.Weather.Fog, 4.9f, 1.1f, 0.014f, 2f); Stand(new Vector2(-2f, 70f), 0f); yield return GameWait(2f); a = Actor("Eli Marsh", new Vector2(-8.5f, 83f), 118f, false, Mood.Afraid, 0.35f);
            yield return Close("eli_some", 6.4f, a, "eli/7c399e67", 2.75f, 0.35f, 1.6f, 1.25f, Warm, Cold, 0.55f); Destroy(a.gameObject);
            // the man behind his counter
            Sky(DayNight.Weather.Clear, 21f); Third(false); var hank = NpcCharacter.All.FirstOrDefault(n => n != null && n.npcName == StoryContent.Bartender);
            if (hank == null) Debug.LogError("TLC_SMOKE world: trailer sem o Hank");
            else
            {
                Vector3 hp = hank.transform.position + hank.transform.forward * 3.2f; trP.Teleport(hp + hank.transform.right * 2f + Vector3.up * 0.05f, hank.transform.eulerAngles.y + 180f); yield return GameWait(2f);
                Vector3 hf = hank.transform.forward; yield return Close("hank_estrada", 6.2f, hank, "hank/c5505090", 0f, 0.3f, 1.38f, 1.2f, Warm, Cold, 0.85f, 25f, 0.07f, hf); hank.baseMood = Mood.Smile; hank.baseMoodAmount = 0.35f; yield return Close("hank_conta", 5f, hank, "hank/f08b7d02", 0f, 0.32f, 1.24f, 1.08f, Warm, Cold, 0.7f, 26f, 0.05f, hf);
            }
            // Ashford: the owner of the town, the witness, the prosecutor
            Sky(DayNight.Weather.Clear, 17.7f); Stand(new Vector2(925f, 12f), 0f); yield return GameWait(4f); a = Actor("Malcolm Voss", new Vector2(931f, 29.6f), 268f, false, Mood.Smile, 0.4f);
            yield return Close("voss_cidade", 5.4f, a, "voss/555ce34a", 0f, 0.4f, 1.7f, 1.4f, Day, Sunset, 0.75f, 24f, -0.1f); a.baseMood = Mood.Angry; a.baseMoodAmount = 0.35f; yield return Close("voss_melhor", 5.2f, a, "voss/953195a5", 0f, 0.22f, 1.45f, 1.2f, Day, Cold, 0.6f, 24f, -0.22f); Destroy(a.gameObject);
            Sky(DayNight.Weather.Clear, 20.6f); Stand(new Vector2(890f, 26f), 180f); yield return GameWait(3f); a = Actor("Rosa Delgado", new Vector2(878f, 13.4f), 80f, true, Mood.Afraid, 0.8f);
            yield return Close("rosa_morro", 5f, a, "rosa/1492ddf1", 0f, -0.35f, 1.6f, 1.3f, Warm, Cold, 0.8f); Destroy(a.gameObject);
            Sky(DayNight.Weather.Clear, 17.4f); Stand(new Vector2(860f, 12f), 0f); yield return GameWait(3f); a = Actor("Grace Okafor", new Vector2(866f, 29.6f), 88f, true, Mood.Doubt, 0.3f);
            yield return Close("okafor_deve", 5.8f, a, "okafor/4998851a", 0f, -0.38f, 1.7f, 1.4f, Warm, Cold, 0.75f); Destroy(a.gameObject);
            // Harper: coming down the main street, seen through a long lens
            Third(true); Sky(DayNight.Weather.Clear, 17.6f, 0.75f); Stand(new Vector2(-46f, 1.2f), 90f); GameInput.DebugMove = new Vector2(0f, 0.42f); yield return GameWait(1.5f);
            var hk = Lamp(Vector3.up * 50f, Vector3.zero, Sunset, 7f, 4.5f, 55f); var hr = Lamp(Vector3.up * 50f, Vector3.zero, Cold, 8f, 4f, 60f); hk.shadows = hr.shadows = LightShadows.None;
            yield return Take("harper_rosto", 4f, u => { Vector3 h = trP.transform.position; hk.transform.position = h + new Vector3(1.5f, 2.3f, 1.4f); hk.transform.LookAt(h + Vector3.up * 1.6f); hr.transform.position = h + new Vector3(-1.4f, 2.4f, -1.1f); hr.transform.LookAt(h + Vector3.up * 1.55f); Vector3 p = h + new Vector3(2.5f, 1.5f, -0.75f); Vector3 at = h + new Vector3(0f, 1.6f, 0.12f); return new Look(p, at, 24f, Vector3.Distance(p, at), 0.4f); });
            Destroy(hk.gameObject); Destroy(hr.gameObject); Stand(new Vector2(-46f, 1.2f), 90f); yield return GameWait(1f);
            yield return Take("harper_costas", 5f, u => { Vector3 h = trP.transform.position; Vector3 p = h + new Vector3(-2.6f - u * 0.7f, 1.15f + u * 0.25f, 0.75f); return new Look(p, h + new Vector3(6f, 1.7f, -0.35f), 42f, 0f, 0.4f); });
            GameInput.DebugMove = Vector2.zero;
        }

        /// <summary>Night: fog on Route 9, the torch, the church, the roadblock, the fire.</summary>
        static IEnumerator TrailerNight()
        {
            Third(false); Sky(DayNight.Weather.Fog, 4.3f, 1.3f, 0.019f, 2.6f); Stand(new Vector2(-150f, 8f), 90f); yield return GameWait(2f); var beam = new List<Light>(); for (int i = 0; i < 2; i++) { var l = Lamp(Vector3.up * 50f, Vector3.zero, new Color(1f, 0.92f, 0.76f), 130f, 60f, 48f); l.transform.SetParent(labCam.transform, false); l.transform.localPosition = new Vector3(i == 0 ? -0.75f : 0.75f, -0.15f, 0f); l.transform.localRotation = Quaternion.Euler(2.5f, 0f, 0f); l.shadows = LightShadows.None; beam.Add(l); }
            yield return Take("noite_estrada", 5f, u => { float x = Mathf.Lerp(-150f, -112f, u); float z(float q) { WorldMap.DistanceToRoad(new Vector2(q, -6f), WorldMap.Roads[0], out Vector2 m); return m.y; } return new Look(At(x, z(x), 0.75f), At(x + 34f, z(x + 34f), 1.6f), 40f, 0f, 0.3f); });
            foreach (var l in beam) Destroy(l.gameObject); Sky(DayNight.Weather.Fog, 4.9f, 1.4f, 0.011f, 1.8f); Stand(new Vector2(-6f, 52f), 0f); yield return GameWait(2f);
            yield return Take("noite_igreja", 5f, u => new Look(Vector3.Lerp(At(-17f, 66f, 1.1f), At(-14f, 68.5f, 1.5f), Ease(u)), At(2f, 92f, 6.5f), 46f));
            Sky(DayNight.Weather.Clear, 21.8f, 1.05f); Stand(new Vector2(-20f, 24f), 90f); yield return GameWait(3f);
            foreach (var o in FindObjectsByType<RoadVehicle>(FindObjectsSortMode.None)) if (o != null && LC.Flat(o.transform.position, At(-38f, 7f, 0f)) < 16f) o.gameObject.SetActive(false);
            yield return Take("noite_cidade", 5f, u => new Look(Vector3.Lerp(At(-46f, 1.5f, 1.6f), At(-54f, 1.5f, 7f), Ease(u)), At(12f, -1f, 3f), 46f));

            // the torch in the woods: from behind, then coming at us
            Third(true); Sky(DayNight.Weather.Fog, 4.2f, 1.35f, 0.022f, 2.2f); Stand(new Vector2(-75f, 235f), -20f); yield return GameWait(1f); if (!trP.FlashlightOn) trP.ToggleFlashlight(); GameInput.DebugMove = new Vector2(0f, 0.38f); trP.SetPitch(5f); yield return GameWait(0.8f);
            yield return Take("lanterna_costas", 5f, u => { var t = trP.transform; return new Look(t.position - t.forward * (2.7f - u * 0.4f) + t.right * Mathf.Lerp(1.1f, 0.6f, u) + Vector3.up * 1.6f, t.position + t.forward * 5f + Vector3.up * 1.15f, 46f, 0f, 0.5f); }, t => trP.SetPitch(5f + Mathf.Sin(t * 1.3f) * 3f));
            yield return Take("lanterna_frente", 3.5f, u => { var t = trP.transform; Vector3 p = t.position + t.forward * 3.1f + t.right * 0.75f; p.y = WorldMap.GroundHeight(p.x, p.z) + 1.45f; return new Look(p, t.position + Vector3.up * 1.42f, 34f, 0f, 0.4f); }, t => { trP.SetPitch(2f); });
            GameInput.DebugMove = Vector2.zero;
            // the same torch through his eyes, inside the church
            trCol.postExposure.Override(0.95f); foreach (var l in FindObjectsByType<Light>(FindObjectsSortMode.None)) if (l != null && l.type != LightType.Directional && !l.transform.IsChildOf(trP.transform) && LC.Flat(l.transform.position, WorldMap.Ground(WorldMap.Church)) < 13f) l.gameObject.SetActive(false);   // somebody cut the power
            Third(false); Vector3 aisle = WorldMap.Ground(WorldMap.Church + new Vector2(0f, -5.5f)); trP.Teleport(aisle + Vector3.up * 0.4f, 0f); yield return GameWait(1f); GameInput.DebugMove = new Vector2(0f, 0.3f);
            yield return Eyes("olhos_igreja", 3.5f, t => { trP.Teleport(trP.transform.position, Mathf.Sin(t * 0.9f) * 14f); trP.SetPitch(2f + Mathf.Sin(t * 0.7f) * 5f); }); GameInput.DebugMove = Vector2.zero; if (trP.FlashlightOn) trP.ToggleFlashlight();

            // men across the road, headlights in the fog
            var lc = LivingCounty.I; LcScene s = null; Sky(DayNight.Weather.Fog, 4.3f, 1.35f, 0.013f, 2.4f);
            for (int k = 0; k < 20 && lc != null && s == null; k++) { lc.ClearAll(); Stand(new Vector2(330f + k * 8f, 21f), 90f); yield return GameWait(0.3f); if (lc.Stage(LcKind.EmbBloqueio, true)) s = lc.Scenes[lc.Scenes.Count - 1]; }
            if (s == null) Debug.LogError("TLC_SMOKE world: trailer sem bloqueio");
            else
            {
                s.seen = true; s.warned = true; Vector3 c = s.pos, to = trP.transform.position - c; to.y = 0f; to = new Vector3(s.dir.x, 0f, s.dir.y) * Mathf.Sign(Vector3.Dot(to, new Vector3(s.dir.x, 0f, s.dir.y))); Vector3 r = Vector3.Cross(Vector3.up, to); var lamps = new List<Light>();
                foreach (var o in s.cars) if (o != null && Vector3.Dot(o.transform.position - c, to) > 1f) { Vector3 q = o.transform.position; c = new Vector3(q.x, c.y, q.z); }   // the truck nearest to the camera is the one that counts
                Stand(LC.V2(c + to * 120f), LC.Yaw(LC.V2(-to)));   // far from them: nobody shoots before the time
                void Empty() { foreach (var o in RoadVehicle.All.ToArray()) if (o != null && o.traffic && !s.cars.Contains(o.gameObject) && LC.Flat(o.transform.position, c) < 90f) o.gameObject.SetActive(false); }
                foreach (var q in s.crooks.ToArray()) if (q != null && q.gun == NpcGun.None) { s.crooks.Remove(q); Destroy(q.gameObject); }   // the one with bare hands runs at the camera
                foreach (float sx in new[] { -2.6f, 1.2f }) lamps.Add(Lamp(c - to * 7f + r * sx + Vector3.up * 1.5f, c + to * 10f + r * sx * 0.4f, new Color(1f, 0.9f, 0.72f), 130f, 45f, 62f));
                Vector3 G(Vector3 q, float up) => WorldMap.Ground(LC.V2(q)) + Vector3.up * up; { var l = Lamp(c + to * 30f + r * 7f + Vector3.up * 1.4f, c + Vector3.up * 0.8f, new Color(0.8f, 0.88f, 1f), 620f, 70f, 32f); l.innerSpotAngle = 20f; lamps.Add(l); }   // the headlights of the car Harper came in
                yield return GameWait(0.6f);
                // the men stand in front of their trucks, the light behind them
                { int k = 0; foreach (var q in s.crooks) if (q != null) { q.Stop(); q.lookAt = trP.transform; q.Teleport(c + to * (3.4f + (k % 2) * 1.1f) + r * new[] { -1.5f, 0.7f, -3.6f, 2.8f }[k++ % 4]); q.Face(c + to * 20f - r * 1.6f); } if (k < 2) Debug.LogError("TLC_SMOKE world: trailer sem os homens do bloqueio"); }
                yield return GameWait(0.8f);
                yield return Take("bloqueio", 4f, u => new Look(G(c + to * Mathf.Lerp(13.5f, 10.5f, u) - r * 1.6f, 0.9f), c + to * 2f - r * 0.5f + Vector3.up * 1.25f, 34f, 0f, 0.3f), t => Empty());
                // and the shooting starts
                Third(true); Vector3 me = c + to * 17f - r * 2.6f; lamps.Add(Lamp(me + to * 3f - r * 3.5f + Vector3.up * 3.6f, me + Vector3.up * 1.1f, new Color(0.62f, 0.76f, 1f), 40f, 9f, 50f)); lamps[lamps.Count - 1].shadows = LightShadows.None; Stand(LC.V2(me), LC.Yaw(LC.V2(c - me).normalized)); trP.Weapons?.Give(WeaponCatalog.Rifle, false); trP.Weapons?.Equip(WeaponCatalog.Rifle); yield return GameWait(1.4f); GameInput.DebugAim = true; trCol.postExposure.Override(1.6f); for (int i = 0; i < 450 && EnemyBase.AliveInGroup(s.group) == 0; i++) { Empty(); GameEvents.MakeNoise(trP.transform.position, 90f); yield return null; } if (EnemyBase.AliveInGroup(s.group) == 0) Debug.LogError("TLC_SMOKE world: trailer sem tiroteio no bloqueio"); yield return GameWait(0.3f); var gunsN = Gunfight(s.group, 0.95f, 0.3f);
                yield return Take("bloqueio_tiros", 4f, u => { var t = trP.transform; return new Look(t.position - t.forward * 2.2f + t.right * 1.05f + Vector3.up * 1.6f, t.position + t.forward * 10f + Vector3.up * 1.1f, 46f, 0f, 0.8f); }, t => { Empty(); gunsN(t); });
                foreach (var l in lamps) if (l != null) Destroy(l.gameObject);
            }
            Clean(s); yield return GameWait(0.5f);

            // the barn burns, Harper walks toward it
            Third(true); Sky(DayNight.Weather.Clear, 22.5f, 0.35f); Vector2 barn = WorldMap.Barn; Vector3 door = WorldMap.Ground(barn); var fires = new List<GameObject>(); Vector2 fromB = barn + new Vector2(6f, 26f); Vector2 fd = (barn - fromB).normalized;
            for (int i = 0; i < 11; i++) { Vector2 q = barn - fd * 7.5f + LC.Perp(fd) * ((i - 5) * 1.3f); fires.Add(FX.Fire(null, WorldMap.Ground(q) + Vector3.up * (i % 3 == 1 ? 3.2f : 0.3f), 2.6f + i % 3 * 0.8f, false)); }
            var glow = new GameObject("ClaraoDoTrailer").AddComponent<Light>(); glow.type = LightType.Point; glow.color = new Color(1f, 0.5f, 0.18f); glow.range = 45f; glow.intensity = 24f; glow.shadows = LightShadows.Soft; glow.transform.position = WorldMap.Ground(barn - fd * 10f) + Vector3.up * 3.5f;
            Stand(barn - fd * 18.5f, LC.Yaw(fd)); GameInput.DebugMove = new Vector2(0f, 0.18f); yield return GameWait(1.2f);
            yield return Take("incendio", 4.5f, u => { var t = trP.transform; Vector3 p = t.position - t.forward * (4.4f + u * 0.8f) - t.right * 1f; p.y = WorldMap.GroundHeight(p.x, p.z) + 1.25f; return new Look(p, t.position + t.forward * 6f + Vector3.up * 2.6f, 44f, 0f, 0.5f); }, t => glow.intensity = 24f * (0.8f + 0.4f * Mathf.PerlinNoise(t * 7f, 0.3f)));
            GameInput.DebugMove = Vector2.zero; foreach (var f in fires) if (f != null) Destroy(f); Destroy(glow.gameObject);
        }

        /// <summary>Ashford: the street, the robbery, the shooting from three sides, the getaway.</summary>
        static IEnumerator TrailerAshford()
        {
            Third(false); Sky(DayNight.Weather.Clear, 17.2f, 0.7f); Stand(new Vector2(880f, 40f), 90f); yield return GameWait(10f);
            yield return Take("ashford", 5f, u => { float e = Ease(u); return new Look(Vector3.Lerp(At(850f, 16.2f, 1.5f), At(860f, 16.2f, 9.5f), e), Vector3.Lerp(At(900f, 21f, 2.8f), At(935f, 21f, 1f), e), 46f); });
            var lc = LivingCounty.I; LcScene s = null; Sky(DayNight.Weather.Clear, 16.8f);
            IEnumerator Rob() { s = null; for (int k = 0; k < 20 && lc != null; k++) { lc.ClearAll(); Stand(new Vector2(984f, 29f), 85f); yield return GameWait(0.3f); if (lc.Stage(LcKind.AssaltoLoja, true)) { s = lc.Scenes[lc.Scenes.Count - 1]; if (s.placeId == "rota9") { s.offered = true; break; } } s = null; } }
            void Clear(Vector2 at) { foreach (var o in FindObjectsByType<RoadVehicle>(FindObjectsSortMode.None)) if (o != null && LC.Flat(o.transform.position, WorldMap.Ground(at)) < 8f && (s == null || !s.cars.Contains(o.gameObject))) o.gameObject.SetActive(false); }   // parked cars out of the line of fire
            IEnumerator Draw(Vector2 at, float yaw) { Clear(at); Stand(at, yaw); trP.Weapons?.Give(WeaponCatalog.Rifle, false); trP.Weapons?.Equip(WeaponCatalog.Rifle); yield return GameWait(1.4f); GameInput.DebugAim = true; s.armedT = 20f; for (int i = 0; i < 90 && EnemyBase.AliveInGroup(s.group) == 0; i++) { s.armedT = 20f; yield return null; } if (EnemyBase.AliveInGroup(s.group) == 0) Debug.LogError("TLC_SMOKE world: trailer sem tiroteio"); yield return GameWait(0.25f); }
            yield return Rob(); if (s == null) { Debug.LogError("TLC_SMOKE world: trailer sem assalto"); yield break; }
            Vector3 c = s.pos; Vector3 Round(float yaw, float dist, float up) { Vector3 q = c + Dir(yaw) * dist; return WorldMap.Ground(new Vector2(q.x, q.z)) + Vector3.up * up; }
            s.seen = true; yield return GameWait(3f); var gun = s.crooks.FirstOrDefault(q => q != null);
            yield return Take("assalto", 4f, u => new Look(Round(Mathf.Lerp(236f, 218f, u), 6.6f, 1.25f), c + Vector3.up * 1.25f, 36f, 0f, 0.6f));
            if (gun != null) { var gt = gun.transform; yield return Take("assalto_arma", 2.5f, u => { Vector3 p = gt.position + gt.forward * 2.3f + gt.right * 0.55f + Vector3.up * 1.35f, at = gt.position + Vector3.up * 1.42f; return new Look(p, at, 30f, Vector3.Distance(p, at), 0.7f); }); }
            // the shooting: behind him, facing him, and through the sights
            Vector2 to = LC.V2(c), from = LC.V2(Round(222f, 12.5f, 0f)); float yaw0 = Mathf.Atan2(to.x - from.x, to.y - from.y) * Mathf.Rad2Deg; Third(true); yield return Draw(from, yaw0); var shoot = Gunfight(s.group, 1.15f, 0.4f);
            yield return Take("tiros_costas", 4f, u => { var t = trP.transform; return new Look(t.position - t.forward * 2.3f + t.right * Mathf.Lerp(1.25f, 0.95f, u) + Vector3.up * 1.68f, t.position + t.forward * 9f + Vector3.up * 1.15f, 46f, 0f, 0.8f); }, shoot);
            Clean(s); yield return Rob(); if (s != null)
            {
                s.seen = true; yield return GameWait(1f); Third(true); yield return Draw(from, yaw0);
                yield return Take("tiros_frente", 3.5f, u => { var t = trP.transform; Vector3 p = t.position + t.forward * 2.5f - t.right * 0.95f + Vector3.up * 1.38f, at = t.position + Vector3.up * 1.45f; Quiet(16f); return new Look(p, at, 34f, Vector3.Distance(p, at), 0.8f); }, Gunfight(s.group, 0.9f, 0.3f));
                Clean(s); yield return Rob();
            }
            if (s != null)
            {
                s.seen = true; yield return GameWait(1f); Third(false); yield return Draw(from, yaw0);
                GameInput.DebugAim = false; yield return GameWait(0.4f); yield return Eyes("olhos_tiros", 3.5f, Gunfight(s.group, 1.1f, 0.4f)); Clean(s);
            }
            // two cars on the open road, one running from the other
            s = null; Sky(DayNight.Weather.Clear, 17.35f, 1.15f); var gate = WorldBuilder.I?.Refs?.eastRoadblock; bool shut = gate != null && gate.activeSelf; if (shut) gate.SetActive(false);
            for (int k = 0; k < 40 && lc != null && s == null; k++) { lc.ClearAll(); Stand(new Vector2(330f + (k % 20) * 12f, 21f + (k % 2) * 6f), k % 4 < 2 ? 0f : 180f); yield return GameWait(0.15f); if (lc.Stage(LcKind.Perseguicao, true)) s = lc.Scenes[lc.Scenes.Count - 1]; }
            if (s == null || s.cars.Count < 2) Debug.LogError("TLC_SMOKE world: trailer sem perseguição");
            else
            {
                s.seen = true; Transform a = s.cars[0].transform, b = s.cars[1].transform; yield return GameWait(3.2f); var fill = Lamp(a.position, a.position, new Color(1f, 0.86f, 0.7f), 46f, 22f, 70f); fill.shadows = LightShadows.None;
                yield return Take("perseguicao", 3.5f, u => { Vector3 p = a.position + a.forward * Mathf.Lerp(7.5f, 6f, u) + a.right * 2.1f; p.y = Mathf.Max(WorldMap.GroundHeight(p.x, p.z), a.position.y - 0.3f) + 0.7f; return new Look(p, Vector3.Lerp(a.position, b.position, 0.35f) + Vector3.up * 0.9f, 44f, 0f, 1.1f); }, t =>
                {
                    // the one behind almost touches the bumper
                    Vector3 q = a.position - a.forward * (6.6f + Mathf.Sin(t * 1.7f) * 0.9f) + a.right * (2.3f + Mathf.Sin(t * 1.1f) * 0.5f); q.y += WorldMap.GroundHeight(q.x, q.z) - WorldMap.GroundHeight(a.position.x, a.position.z); b.SetPositionAndRotation(q, a.rotation * Quaternion.Euler(0f, Mathf.Cos(t * 1.1f) * 2.5f, 0f));
                    fill.transform.position = a.position + a.forward * 8f + a.right * 3.5f + Vector3.up * 2.4f; fill.transform.LookAt(a.position + Vector3.up * 0.6f);
                    trP.Teleport(WorldMap.Ground(LC.V2(a.position + a.right * 40f)) + Vector3.up * 0.1f, 0f);
                });
                Destroy(fill.gameObject);
            }
            if (shut) gate.SetActive(true); Clean(s);
        }

        /// <summary>The county by day: the valley, the horse, the lake, the herd.</summary>
        static IEnumerator TrailerCountry()
        {
            Third(false); Sky(DayNight.Weather.Clear, 6.45f, 1.05f, 0.005f); Stand(new Vector2(-60f, 14f), 90f); yield return GameWait(3f);
            yield return Take("vale_amanhecer", 6f, u => { float e = Ease(u); return new Look(Vector3.Lerp(At(-175f, -34f, 26f), At(-100f, -14f, 13f), e), Vector3.Lerp(At(-40f, 6f, 6f), At(10f, 2f, 5f), e), 46f, 0f, 0.12f); });
            var H = HorseDirector.I;
            if (H == null || H.Rig == null || !TestStretch(out Vector2 open, out Vector2 way)) Debug.LogError("TLC_SMOKE world: trailer sem cavalo");
            else
            {
                Third(true); Sky(DayNight.Weather.Clear, 17.45f, 0.9f); var ht = H.Rig.transform; Vector3 by = ht.position - ht.right * 4f; trP.Teleport(WorldMap.Ground(LC.V2(by)) + Vector3.up * 0.1f, 0f); yield return GameWait(1f); H.Mount(); yield return GameWait(2f);
                float yaw = Mathf.Atan2(way.x, way.y) * Mathf.Rad2Deg; void Ride() { H.Face(yaw); trP.Teleport(WorldMap.Ground(open) + Vector3.up * 0.1f, yaw); H.WalkPace = false; GameInput.DebugMove = new Vector2(0f, 1f); GameInput.DebugSprint = true; }
                Ride(); yield return GameWait(3f);
                yield return Take("cavalo_lado", 4f, u => { Vector3 b = ht.position, q = b + ht.right * 5.2f + ht.forward * Mathf.Lerp(3.4f, -0.6f, u); q.y = Mathf.Max(WorldMap.GroundHeight(q.x, q.z) + 0.6f, b.y + 0.6f); return new Look(q, b + ht.forward * 0.5f + Vector3.up * 1.4f, 44f, 0f, 0.7f); });
                Ride(); yield return GameWait(2.2f); trCol.postExposure.Override(1.5f);
                yield return Take("cavalo_frente", 3f, u => { Vector3 b = ht.position, q = b + ht.forward * Mathf.Lerp(5.2f, 4f, u) + ht.right * 1.2f; q.y = Mathf.Max(WorldMap.GroundHeight(q.x, q.z) + 0.55f, b.y + 0.55f); return new Look(q, b + Vector3.up * 1.55f, 34f, 0f, 0.8f); });
                trCol.postExposure.Override(0.9f); GameInput.DebugSprint = false; GameInput.DebugMove = new Vector2(0f, -1f); yield return GameWait(3f); GameInput.DebugMove = Vector2.zero;
                H.Motion.Rear(); yield return GameWait(0.35f); yield return Take("cavalo_empina", 2.2f, u => { Vector3 b = ht.position, q = b + (ht.right * 5.2f + ht.forward * 2.6f); q.y = WorldMap.GroundHeight(q.x, q.z) + 0.55f; return new Look(q, b + Vector3.up * 1.75f, 44f, 0f, 0.3f); });
                yield return GameWait(1.5f); H.Dismount(); yield return GameWait(2f);
            }
            var D = FishingDirector.I;
            if (D == null || D.Spots.Count == 0) Debug.LogError("TLC_SMOKE world: trailer sem pesca");
            else
            {
                Third(true); Sky(DayNight.Weather.Clear, 17.5f, 0.9f); if (Needs.Count(FishingDirector.RodId) == 0) Needs.Add(FishingDirector.RodId); Needs.Add(FishingDirector.BaitIds[0], 6); var sp = D.Spots[0]; trP.Teleport(sp.stand + Vector3.up * 0.1f, sp.yaw); yield return GameWait(1.5f);
                FishingDirector.AutoPlay = true; if (!D.Begin(sp, 0)) Debug.LogError("TLC_SMOKE world: trailer não pescou");
                float lim = Time.time + 120f; while (FishingDirector.Active && D.State != FishingDirector.St.Fight && Time.time < lim) yield return null; DayNight.I?.SetHour(17.5f);
                yield return Take("pesca", 4f, u => { var t = trP.transform; return new Look(t.position - t.forward * 2.8f + t.right * Mathf.Lerp(2.6f, 1.8f, Ease(u)) + Vector3.up * 1.35f, t.position + t.forward * 4f + Vector3.up * 1.35f, 44f); });
                D.Release(); FishingDirector.AutoPlay = false; yield return GameWait(0.5f);
            }
            var yd = FarmDirector.I?.Yards.Find(q => q.id == "vacas_miller"); Third(false);
            if (yd == null) Debug.LogError("TLC_SMOKE world: trailer sem fazenda");
            else
            {
                Sky(DayNight.Weather.Clear, 7.8f); Stand(yd.c + new Vector2(78f, 3f), 270f); for (int i = 0; i < 40 && yd.alive.Count < yd.n; i++) yield return GameWait(0.5f); Stand(yd.c + new Vector2(30f, 3f), 270f); yield return GameWait(4f); var cow = yd.alive.Count > 0 ? yd.alive[0].transform : null; Vector3 c = cow != null ? cow.position : WorldMap.Ground(yd.c), cr = cow != null ? (cow.right + cow.forward * 0.7f).normalized : Vector3.right;
                yield return Take("fazenda", 3f, u => { if (cow != null) c = Vector3.Lerp(c, cow.position, 0.08f); return new Look(WorldMap.Ground(LC.V2(c + cr * 6.2f + Vector3.Cross(Vector3.up, cr) * Mathf.Lerp(-2f, 1f, u))) + Vector3.up * 1.3f, c + Vector3.up * 1f, 40f); });
            }
            Third(false); Sky(DayNight.Weather.Clear, 17.75f, 0.9f, 0.004f); Stand(new Vector2(WorldMap.Lake.x - 2f, WorldMap.Lake.y - 56f), 0f); yield return GameWait(2f);
            yield return Take("lago", 4f, u => new Look(At(WorldMap.Lake.x - 8f + u * 5f, WorldMap.Lake.y - 53f, 2f), new Vector3(WorldMap.Lake.x, WorldMap.LakeWaterLevel + 3f, WorldMap.Lake.y), 46f, 0f, 0.12f));
        }
    }
}
