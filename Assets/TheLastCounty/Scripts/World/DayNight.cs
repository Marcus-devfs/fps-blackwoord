using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace TheLastCounty
{
    /// <summary>
    /// Day/night cycle: sun & moon light, procedural sky, stars, fog, ambient light,
    /// street lights and post-processing grading. One in-game hour = SecondsPerHour.
    /// </summary>
    public class DayNight : MonoBehaviour
    {
        public static DayNight I;
        public float hour = 8.5f;
        public float SecondsPerHour = 75f;        // daytime pace (real seconds per in-game hour)
        public float NightSecondsPerHour = 42f;   // nights pass faster; the player can also sleep through them
        public bool paused;

        // calendar & weather: each day rolls its own weather (clear, overcast, morning fog), saved with the game
        public int day = 1;
        public enum Weather { Clear, Overcast, Fog }
        public Weather weather = Weather.Clear;
        float cloud, fogBoost;            // current blend (eased)
        public string WeatherName => weather == Weather.Overcast ? "nublado" : weather == Weather.Fog ? "neblina" : "céu limpo";

        Light sun;
        Material sky;
        Transform starDome, moonQuad;
        Material starMat, moonMat;
        ReflectionProbe probe;
        float probeT;
        bool lightsOn = true;

        public float SunAltitude { get; private set; }
        public bool IsNight => SunAltitude < -3f;
        public float Night01 => Mathf.Clamp01(Mathf.InverseLerp(4f, -10f, SunAltitude));

        public static DayNight Create(Transform parent)
        {
            var go = new GameObject("DayNight");
            go.transform.SetParent(parent, false);
            return go.AddComponent<DayNight>();
        }

        void Awake()
        {
            I = this;
            var sgo = new GameObject("Sun");
            sgo.transform.SetParent(transform, false);
            sun = sgo.AddComponent<Light>();
            sun.type = LightType.Directional;
            sun.shadows = LightShadows.Soft;
            sun.shadowStrength = 0.9f;
            sun.shadowBias = 0.04f; sun.shadowNormalBias = 0.5f;
            RenderSettings.sun = sun;

            sky = Mats.Skybox();
            if (sky != null)
            {
                if (sky.HasProperty("_SunDisk")) sky.SetFloat("_SunDisk", 2f);
                sky.SetFloat("_SunSize", 0.035f);
                sky.SetFloat("_SunSizeConvergence", 6f);
                RenderSettings.skybox = sky;
            }
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.ExponentialSquared;
            RenderSettings.defaultReflectionMode = DefaultReflectionMode.Skybox;

            BuildStars();

            var pgo = new GameObject("SkyProbe");
            pgo.transform.SetParent(transform, false);
            probe = pgo.AddComponent<ReflectionProbe>();
            probe.mode = ReflectionProbeMode.Realtime;
            probe.refreshMode = ReflectionProbeRefreshMode.ViaScripting;
            probe.timeSlicingMode = ReflectionProbeTimeSlicingMode.AllFacesAtOnce;
            probe.resolution = 64;
            probe.size = new Vector3(3000, 3000, 3000);
            probe.cullingMask = 0;
            probe.clearFlags = ReflectionProbeClearFlags.Skybox;
            probe.importance = 0;
            probe.intensity = 1f;
        }

        void BuildStars()
        {
            // hemisphere dome around the camera; occluded by nearby geometry, fades at the horizon
            var tex = ProceduralTextures.Stars(7);
            starMat = Mats.Glow(tex, Color.white, true);   // pinned to the far plane: hills cover the stars
            starMat.renderQueue = 2990;
            var mesh = new Mesh { name = "stardome" };
            int lon = 32, lat = 10;
            var v = new System.Collections.Generic.List<Vector3>();
            var uv = new System.Collections.Generic.List<Vector2>();
            var col = new System.Collections.Generic.List<Color>();
            var tri = new System.Collections.Generic.List<int>();
            for (int y = 0; y <= lat; y++)
            {
                float el = Mathf.Lerp(-0.05f, 1f, y / (float)lat) * Mathf.PI * 0.5f;
                for (int x = 0; x <= lon; x++)
                {
                    float az = x / (float)lon * Mathf.PI * 2f;
                    Vector3 d = new Vector3(Mathf.Cos(el) * Mathf.Cos(az), Mathf.Sin(el), Mathf.Cos(el) * Mathf.Sin(az));
                    v.Add(d);
                    uv.Add(new Vector2(d.x * 1.6f + 0.5f, d.z * 1.6f + 0.5f));
                    float a = Mathf.Clamp01((Mathf.Sin(el) - 0.08f) / 0.25f);
                    col.Add(new Color(1, 1, 1, a));
                }
            }
            for (int y = 0; y < lat; y++)
                for (int x = 0; x < lon; x++)
                {
                    int i0 = y * (lon + 1) + x, i1 = i0 + 1, i2 = i0 + lon + 1, i3 = i2 + 1;
                    // inward facing
                    tri.Add(i0); tri.Add(i1); tri.Add(i2);
                    tri.Add(i1); tri.Add(i3); tri.Add(i2);
                }
            mesh.SetVertices(v); mesh.SetUVs(0, uv); mesh.SetColors(col); mesh.SetTriangles(tri, 0);
            mesh.RecalculateBounds();
            mesh.bounds = new Bounds(Vector3.zero, Vector3.one * 2f);
            var go = new GameObject("StarDome");
            go.transform.SetParent(transform, false);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var mr = go.AddComponent<MeshRenderer>();
            mr.sharedMaterial = starMat;
            mr.shadowCastingMode = ShadowCastingMode.Off; mr.receiveShadows = false;
            starDome = go.transform;
            starDome.localScale = Vector3.one * 70f;

            moonMat = Mats.Glow(ProceduralTextures.Moon(), Color.white, true);
            moonMat.renderQueue = 2991;
            var mgo = new GameObject("Moon");
            mgo.transform.SetParent(transform, false);
            mgo.AddComponent<MeshFilter>().sharedMesh = Prim.Get(PrimitiveType.Quad);
            var mmr = mgo.AddComponent<MeshRenderer>();
            mmr.sharedMaterial = moonMat; mmr.shadowCastingMode = ShadowCastingMode.Off;
            moonQuad = mgo.transform;
            moonQuad.localScale = Vector3.one * 5f;
        }

        static Color G(float alt, Color night, Color dusk, Color day)
        {
            if (alt < 0f) return Color.Lerp(dusk, night, Mathf.Clamp01(-alt / 12f));
            return Color.Lerp(dusk, day, Mathf.Clamp01(alt / 18f));
        }

        static float G(float alt, float night, float dusk, float day)
        {
            if (alt < 0f) return Mathf.Lerp(dusk, night, Mathf.Clamp01(-alt / 12f));
            return Mathf.Lerp(dusk, day, Mathf.Clamp01(alt / 18f));
        }

        void Update()
        {
            if (!paused && GameManager.I != null && GameManager.I.State == GameState.Playing)
            {
                float sph = Mathf.Lerp(SecondsPerHour, NightSecondsPerHour, Night01);
                float nh = hour + Time.deltaTime / Mathf.Max(1f, sph);
                if (nh >= 24f) NewDay();
                hour = Mathf.Repeat(nh, 24f);
            }
            EaseWeather(Time.deltaTime / 20f);
            Apply();
        }

        public void SetHour(float h) { hour = Mathf.Repeat(h, 24f); EaseWeather(1f); Apply(); probeT = 0f; }

        /// <summary>Moves the clock forward to h (crossing midnight starts a new day).</summary>
        public void AdvanceTo(float h)
        {
            h = Mathf.Repeat(h, 24f);
            if (h <= hour) NewDay();
            SetHour(h);
        }

        public void SetDay(int d) { day = Mathf.Max(1, d); weather = RollWeather(day); EaseWeather(1f); }

        void NewDay() { day++; weather = RollWeather(day); }

        static Weather RollWeather(int d)
        {
            if (d <= 1) return Weather.Clear;     // the first day is always clear
            int r = (int)((uint)(d * 7919 + 104729) % 100u);
            return r < 55 ? Weather.Clear : r < 80 ? Weather.Overcast : Weather.Fog;
        }

        void EaseWeather(float k)
        {
            float tc = weather == Weather.Overcast ? 1f : weather == Weather.Fog ? 0.45f : 0f;
            // fog banks sit in the valleys between ~3h and ~10h and burn off by late morning
            float tf = weather == Weather.Fog ? Mathf.Clamp01(Mathf.Min(Mathf.InverseLerp(2f, 4f, hour), Mathf.InverseLerp(11f, 8.5f, hour))) : 0f;
            k = Mathf.Clamp01(k);
            cloud = Mathf.Lerp(cloud, tc, k);
            fogBoost = Mathf.Lerp(fogBoost, tf, k);
        }

        /// <summary>Moonlight strength from a simple 8-day lunar cycle (full moon on day 4).</summary>
        float MoonPhase01 => 0.45f + 0.55f * (0.5f + 0.5f * Mathf.Cos((day - 4) / 8f * Mathf.PI * 2f));

        /// <summary>
        /// The light turns in small steps instead of every frame: a sun that never stops makes the edges of every shadow crawl over the
        /// texels of the shadow map, and the whole street seemed to shiver. A quarter of a degree is about one step a second.
        /// </summary>
        internal static float SunStep = 0.25f;
        void AimSun(Vector3 dir)
        {
            var q = Quaternion.LookRotation(dir);
            if (Quaternion.Angle(sun.transform.rotation, q) >= SunStep) sun.transform.rotation = q;
        }

        public void Apply()
        {
            float a = ((hour / 24f) * 360f - 90f) * Mathf.Deg2Rad;     // 6h -> 0 (east horizon), 12h -> 90 deg
            Vector3 toSun = Quaternion.Euler(0f, -30f, 0f) * new Vector3(Mathf.Cos(a), Mathf.Sin(a), -0.35f).normalized;
            Vector3 sunDir = -toSun;                                    // direction light travels
            SunAltitude = Mathf.Asin(Mathf.Clamp(toSun.y, -1f, 1f)) * Mathf.Rad2Deg;
            float alt = SunAltitude;

            // moon roughly opposite the sun, so it is up during the night
            Vector3 moonTravel = Quaternion.AngleAxis(20f, Vector3.right) * toSun;
            if (moonTravel.y > -0.3f) moonTravel = (moonTravel + Vector3.down * 0.5f).normalized;

            float dayW = Mathf.Clamp01((alt + 2f) / 8f);
            if (alt > -2f)
            {
                AimSun(sunDir);
                sun.color = G(Mathf.Max(alt, 0f), new Color(1f, 0.5f, 0.3f), new Color(1f, 0.55f, 0.32f), new Color(1f, 0.95f, 0.86f));
                sun.intensity = (Mathf.Lerp(0.5f, 2.15f, Mathf.Clamp01(alt / 25f)) * dayW + 0.02f) * Mathf.Lerp(1f, 0.42f, cloud) * Mathf.Lerp(1f, 0.6f, fogBoost);   // golden hour keeps a real key light
                sun.shadowStrength = Mathf.Lerp(0.84f, 0.4f, Mathf.Max(cloud, fogBoost));
            }
            else
            {
                AimSun(moonTravel);
                sun.color = new Color(0.55f, 0.66f, 0.95f);
                // moonlight: dimmer than before so lamps, headlights and the flashlight carry the night
                // a touch brighter than before so the road reads at night (still dark: headlights and lamps lead)
                sun.intensity = Mathf.Lerp(0.05f, 1.2f, Mathf.Clamp01((-alt - 2f) / 8f)) * Mathf.Lerp(0.45f, 1f, MoonPhase01) * Mathf.Lerp(1f, 0.45f, cloud);
                sun.shadowStrength = Mathf.Lerp(0.8f, 0.3f, cloud);
            }

            // blue hour: a cool, luminous transition between sunset and full night
            float blue = Mathf.Clamp01(1f - Mathf.Abs(alt + 6f) / 5f);
            Color amb = G(alt, new Color(0.5f, 0.58f, 0.76f), new Color(0.5f, 0.42f, 0.44f), new Color(0.7f, 0.78f, 0.88f));
            amb = Color.Lerp(amb, new Color(0.4f, 0.48f, 0.68f), blue * 0.5f);
            Color grey = new Color(0.52f, 0.55f, 0.58f) * Mathf.Clamp01(0.2f + (alt + 6f) / 20f);
            RenderSettings.ambientSkyColor = Color.Lerp(amb, grey, cloud * 0.6f);
            RenderSettings.ambientEquatorColor = Color.Lerp(G(alt, new Color(0.35f, 0.39f, 0.48f), new Color(0.42f, 0.3f, 0.24f), new Color(0.58f, 0.57f, 0.52f)), grey * 0.85f, cloud * 0.6f);
            RenderSettings.ambientGroundColor = G(alt, new Color(0.2f, 0.21f, 0.245f), new Color(0.17f, 0.13f, 0.1f), new Color(0.34f, 0.31f, 0.25f));
            Color fogC = G(alt, new Color(0.052f, 0.066f, 0.1f), new Color(0.45f, 0.32f, 0.26f), new Color(0.63f, 0.7f, 0.76f));
            fogC = Color.Lerp(fogC, new Color(0.12f, 0.155f, 0.235f), blue * 0.6f);
            RenderSettings.fogColor = Color.Lerp(fogC, grey * 1.1f, Mathf.Max(cloud * 0.5f, fogBoost * 0.7f));
            RenderSettings.fogDensity = G(alt, 0.0052f, 0.0034f, 0.0013f) * (1f + cloud * 0.6f + fogBoost * 4.5f);

            if (sky != null)
            {
                sky.SetFloat("_Exposure", G(alt < 0f ? alt * 1.7f : alt, 0.17f, 1f, 1.25f) * Mathf.Lerp(1f, 0.78f, cloud));
                sky.SetColor("_SkyTint", Color.Lerp(G(alt, new Color(0.25f, 0.3f, 0.45f), new Color(0.03f, 0.27f, 0.13f), new Color(0.5f, 0.55f, 0.6f)), new Color(0.5f, 0.5f, 0.5f), cloud * 0.8f));
                if (sky.HasProperty("_SunSize")) sky.SetFloat("_SunSize", Mathf.Lerp(0.035f, 0.06f, cloud));
                sky.SetColor("_GroundColor", G(alt, new Color(0.03f, 0.03f, 0.04f), new Color(0.35f, 0.25f, 0.2f), new Color(0.4f, 0.38f, 0.33f)));
                // fitted offline on the same scattering formula: with less thickness the horizon at sunset turned olive green
                sky.SetFloat("_AtmosphereThickness", G(alt, 0.6f, 2.29f, 1.0f));
            }

            float n = Night01;
            if (starMat != null) starMat.SetColor("_BaseColor", new Color(1f, 1f, 1f, n * 0.9f * (1f - cloud * 0.85f)));
            if (moonMat != null) moonMat.SetColor("_BaseColor", new Color(0.9f, 0.92f, 1f, Mathf.Clamp01(n * 1.2f) * MoonPhase01 * (1f - cloud * 0.6f)));
            var cam = Camera.main;
            if (cam != null)
            {
                starDome.position = cam.transform.position;
                starDome.gameObject.SetActive(n > 0.01f);
                moonQuad.gameObject.SetActive(n > 0.01f);
                moonQuad.position = cam.transform.position - moonTravel * 60f;
                moonQuad.rotation = Quaternion.LookRotation(-moonTravel);
                probe.transform.position = cam.transform.position;
            }

            bool wantLights = alt < 5f;
            if (wantLights != lightsOn)
            {
                lightsOn = wantLights;
                foreach (var l in Props.NightLights) if (l != null) l.enabled = wantLights && Near(l, cam);
                foreach (var r in Props.NightEmissives) if (r != null) r.enabled = wantLights;
                lightCullT = 0.5f;
            }
            // light budget: at night only the lamps near the camera cast real light; the far ones keep their glowing bulb
            // (the bigger county has many more street lamps, and each is a real-time light)
            if (lightsOn && cam != null)
            {
                lightCullT -= Time.unscaledDeltaTime;
                if (lightCullT <= 0f)
                {
                    lightCullT = 0.5f;
                    foreach (var l in Props.NightLights) if (l != null) { bool on = Near(l, cam); if (l.enabled != on) l.enabled = on; }
                }
            }

            PostFX.I?.SetNight(n);

            probeT -= Time.unscaledDeltaTime;
            if (probeT <= 0f)
            {
                probeT = 8f;
                probe.RenderProbe();
            }
        }

        float lightCullT;
        /// <summary>Lamps farther than this from the camera are switched off at night (their bulbs still glow).</summary>
        public const float LampLightRange = 150f;
        static bool Near(Light l, Camera cam) => cam == null || (l.transform.position - cam.transform.position).sqrMagnitude < LampLightRange * LampLightRange;

        public string ClockText()
        {
            int h = Mathf.FloorToInt(hour);
            int m = Mathf.FloorToInt((hour - h) * 60f);
            return h.ToString("00") + ":" + m.ToString("00");
        }
    }

    /// <summary>Global URP post-processing volume.</summary>
    public class PostFX : MonoBehaviour
    {
        public static PostFX I;
        Volume vol;
        ColorAdjustments color;
        Vignette vignette;
        Bloom bloom;
        ChromaticAberration chroma;
        float hurt, nightBlend, lowHealth;

        public static PostFX Create(Transform parent)
        {
            var go = new GameObject("PostFX");
            go.transform.SetParent(parent, false);
            return go.AddComponent<PostFX>();
        }

        void Awake()
        {
            I = this;
            vol = gameObject.AddComponent<Volume>();
            vol.isGlobal = true;
            vol.priority = 10;
            var p = ScriptableObject.CreateInstance<VolumeProfile>();
            vol.profile = p;
            var tone = p.Add<Tonemapping>(true);
            tone.mode.Override(TonemappingMode.ACES);
            bloom = p.Add<Bloom>(true);
            bloom.intensity.Override(0.65f);
            bloom.threshold.Override(1.0f);
            bloom.scatter.Override(0.65f);
            color = p.Add<ColorAdjustments>(true);
            color.postExposure.Override(0.15f);
            color.contrast.Override(8f);
            color.saturation.Override(-2f);
            vignette = p.Add<Vignette>(true);
            vignette.intensity.Override(0.22f);
            vignette.smoothness.Override(0.45f);
            vignette.color.Override(Color.black);
            chroma = p.Add<ChromaticAberration>(true);
            chroma.intensity.Override(0.06f);
            // no film grain: over the dark interiors it read as television static (1.0)
            var smh = p.Add<ShadowsMidtonesHighlights>(true);
            smh.shadows.Override(new Vector4(0.95f, 1f, 1.08f, 0f));
            smh.highlights.Override(new Vector4(1.05f, 1f, 0.95f, 0f));
        }

        public void SetNight(float n) { nightBlend = n; }
        public void Hurt(float amount) { hurt = Mathf.Clamp01(hurt + amount); }
        public void SetLowHealth(float v) { lowHealth = v; }

        void Update()
        {
            hurt = Mathf.MoveTowards(hurt, 0f, Time.unscaledDeltaTime * 1.4f);
            float pulse = lowHealth > 0f ? (0.5f + 0.5f * Mathf.Sin(Time.time * 6f)) * lowHealth : 0f;
            float h = Mathf.Max(hurt, pulse * 0.6f);
            vignette.intensity.Override(Mathf.Lerp(0.22f, 0.32f, nightBlend) + h * 0.25f);
            vignette.color.Override(Color.Lerp(Color.black, new Color(0.45f, 0f, 0f), h));
            color.saturation.Override(Mathf.Lerp(7f, -8f, nightBlend) - lowHealth * 40f);
            color.postExposure.Override(Mathf.Lerp(0.42f, 0.42f, nightBlend));
            color.colorFilter.Override(Color.Lerp(Color.white, new Color(0.82f, 0.9f, 1.05f), nightBlend));
            chroma.intensity.Override(0.06f + h * 0.5f);
        }
    }

    /// <summary>Low ground mist that follows the player; thicker at night.</summary>
    public class MistFollower : MonoBehaviour
    {
        ParticleSystem ps;
        ParticleSystem.MainModule main;
        Material mat;

        public static MistFollower Create(Transform parent)
        {
            var go = new GameObject("Mist");
            go.transform.SetParent(parent, false);
            return go.AddComponent<MistFollower>();
        }

        void Awake()
        {
            ps = gameObject.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            main = ps.main;
            main.loop = true; main.playOnAwake = true;
            main.startLifetime = 16f;
            main.startSpeed = 0.25f;
            main.startSize = new ParticleSystem.MinMaxCurve(7f, 13f);
            main.startRotation = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.maxParticles = 220;
            main.startColor = new Color(0.7f, 0.72f, 0.75f, 0.08f);
            var em = ps.emission; em.rateOverTime = 14f;
            var sh = ps.shape; sh.shapeType = ParticleSystemShapeType.Box; sh.scale = new Vector3(90f, 1.5f, 90f);
            var col = ps.colorOverLifetime; col.enabled = true;
            var g = new Gradient();
            g.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, 0.3f), new GradientAlphaKey(1f, 0.7f), new GradientAlphaKey(0f, 1f) });
            col.color = g;
            var rot = ps.rotationOverLifetime; rot.enabled = true; rot.z = new ParticleSystem.MinMaxCurve(-0.05f, 0.05f);
            var r = GetComponent<ParticleSystemRenderer>();
            mat = Mats.ParticleAlpha(FX.I != null ? FX.I.smokeTex : ProceduralTextures.Smoke(3), Color.white);
            if (mat.HasProperty("_CameraFadingEnabled"))
            {
                mat.SetFloat("_CameraFadingEnabled", 1f);
                mat.EnableKeyword("_FADING_ON");
                mat.SetVector("_CameraFadeParams", new Vector4(2f, 1f / 6f, 0, 0));
            }
            r.sharedMaterial = mat;
            r.renderMode = ParticleSystemRenderMode.HorizontalBillboard;
            r.maxParticleSize = 4f;
            r.shadowCastingMode = ShadowCastingMode.Off;
            r.receiveShadows = false;
            ps.Play();
        }

        void LateUpdate()
        {
            var p = PlayerController.I;
            if (p == null) return;
            Vector3 pos = p.transform.position;
            pos.y = WorldMap.GroundHeight(pos.x, pos.z) + 0.6f;
            transform.position = pos;
            float n = DayNight.I != null ? DayNight.I.Night01 : 0f;
            float forest = WorldMap.ForestDensity(pos.x, pos.z);
            float a = Mathf.Lerp(0.0f, 0.05f, n) * forest;   // light mist in the woods at night only
            Color c = RenderSettings.fogColor * 1.6f + new Color(0.08f, 0.08f, 0.09f);
            c.a = a;
            main.startColor = c;
        }
    }
}
