using System.Collections.Generic;
using UnityEngine;

namespace TheLastCounty
{
    /// <summary>
    /// Etapa 2: moves the new horse (Resources/Fauna/horse2, "Bay Horse" by vinish.dev, CC BY 4.0). One running phase drives
    /// walk, trot and gallop, whose clips land the left hind at the same moment, so the gaits blend without the legs crossing,
    /// and the stride rate comes from the real ground speed. On top: body pitch on slopes, lean and neck bend in turns, leg IK
    /// that plants every hoof on the ground under it, breathing, ears, tail, a look at whoever is near, grazing and rearing.
    /// Hoof beats play at the landing moment of each leg with the sound of the surface below.
    /// </summary>
    [DefaultExecutionOrder(-40)]
    public class HorseMotion : MonoBehaviour
    {
        public float speed, yawRate;
        public bool graze, airborne; public Transform follow; public Transform lookAt; public float volume = 1f;
        public Transform Model { get; private set; }
        /// <summary>0 idle, 1 walk, 2 trot, 3 gallop: the gait that dominates now (HUD, tests).</summary>
        public int Gait { get; private set; }
        public float Phase => phase;

        FaunaRig rig; FaunaModel m; Vector3[] pos; Quaternion[] rot; int[][] sub;
        FaunaClip idle, walk, trot, gallop, grazeC, rearC;
        float phase, idleT, grazeW, rearT = -1f, s, pitch, roll, lift, bend, lookYaw, lookPitch, breathT, snortT = 9f, lastBeat, earT, earL, earR, airW;
        int spine, chest, hips, n1, n2, n3, head, earLI, earRI; readonly int[] tail = new int[5];
        // legs: FL, FR, HL, HR (upper, lower, cannon, hoof)
        readonly int[,] leg = new int[4, 4]; readonly float[] off = new float[4], restY = new float[4]; readonly Surface[] under = new Surface[4]; readonly Vector3[] hoofW = new Vector3[4];
        static readonly float[][] Land = { new[] { 0.25f, 0.75f, 0f, 0.5f }, new[] { 0.5f, 0.02f, 0f, 0.53f }, new[] { 0.7f, 0.53f, 0.03f, 0.13f } };
        // metres covered by one cycle of each clip (measured by Tools/fauna/export_horse.py)
        const float StrideWalk = 1.32f, StrideTrot = 2.24f, StrideGallop = 4.42f;

        public static HorseMotion Attach(FaunaRig r)
        {
            if (r == null || !r.Has("gallop")) return null;
            var h = r.gameObject.AddComponent<HorseMotion>();
            h.Init(r); return h;
        }

        void Init(FaunaRig r)
        {
            rig = r; m = r.model; r.external = true; Model = r.bones[0].parent; int n = m.boneNames.Length;
            pos = new Vector3[n]; rot = new Quaternion[n]; sub = new int[n][];
            for (int i = 0; i < n; i++)
            {
                var l = new List<int>();
                for (int j = 0; j < n; j++) { int k = j; while (k >= 0 && k != i) k = m.parents[k]; if (k == i) l.Add(j); }
                sub[i] = l.ToArray();
            }
            int B(string s) => System.Array.IndexOf(m.boneNames, s);
            hips = B("Hips"); spine = B("Spine"); chest = B("Chest"); n1 = B("Neck1"); n2 = B("Neck2"); n3 = B("Neck3"); head = B("Head"); earLI = B("Ear_L"); earRI = B("Ear_R");
            for (int i = 0; i < 5; i++) tail[i] = B("Tail" + (i + 1));
            string[] ends = { "Front_{0}_L", "Front_{0}_R", "Hind_{0}_L", "Hind_{0}_R" }, seg = { "Upper", "Lower", "Cannon", "Hoof" };
            for (int l = 0; l < 4; l++) { for (int k = 0; k < 4; k++) leg[l, k] = B(string.Format(ends[l], seg[k])); restY[l] = m.restPos[leg[l, 3]].y; }
            m.clips.TryGetValue("idle", out idle); m.clips.TryGetValue("walk", out walk); m.clips.TryGetValue("trot", out trot); m.clips.TryGetValue("gallop", out gallop);
            m.clips.TryGetValue("graze", out grazeC); m.clips.TryGetValue("rear", out rearC);
            idleT = Random.value * 4f;
        }

        public void Rear() { if (rearT < 0f && rearC != null && speed < 1.5f) { rearT = 0f; HorseAudio.Whinny(transform.position + Vector3.up * 2f, 0.9f); } }
        public bool Rearing => rearT >= 0f;

        /// <summary>World position of a point given in the horse's rest pose, carried by the saddle.</summary>
        public Vector3 Saddle(Vector3 rest) => rig.bones[spine].TransformPoint(rest - m.restPos[spine]);
        public static readonly Vector3 Seat = new Vector3(0f, 1.70f, -0.09f), StirrupL = new Vector3(-0.335f, 0.70f, -0.02f), StirrupR = new Vector3(0.335f, 0.70f, -0.02f), HandL = new Vector3(-0.075f, 1.96f, 0.19f), HandR = new Vector3(0.075f, 1.96f, 0.19f);

        void LateUpdate()
        {
            float dt = Time.deltaTime; if (dt <= 0f || m == null) return;
            if (follow != null) transform.position = follow.position;
            var cam = Camera.main; float cd = cam != null ? Vector3.Distance(cam.transform.position, transform.position) : 0f;
            s = Mathf.Lerp(s, Mathf.Abs(speed), 1f - Mathf.Exp(-dt * 7f));
            float turning = Mathf.Abs(yawRate); float eff = Mathf.Max(s, Mathf.Min(0.9f, turning / 70f));
            // gait weights
            float wMove = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.08f, 0.55f, eff)), wT = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(1.9f, 2.9f, eff)), wG = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(5f, 6.2f, eff));
            float fW = Mathf.Clamp(eff / StrideWalk, 0.42f, 1.55f), fT = Mathf.Clamp(eff / StrideTrot, 1.05f, 2.2f), fG = Mathf.Clamp(eff / StrideGallop, 1.5f, 2.55f);
            float f = Mathf.Lerp(Mathf.Lerp(fW, fT, wT), fG, wG);
            if (wMove < 0.02f) f = 0f;
            Gait = eff < 0.3f ? 0 : wG > 0.5f ? 3 : wT > 0.5f ? 2 : 1;
            float prev = phase; if (!airborne) phase += f * dt * (speed < -0.05f ? -1f : 1f);
            idleT += dt; grazeW = Mathf.MoveTowards(grazeW, graze && eff < 0.2f && rearT < 0f ? 1f : 0f, dt * 0.8f);
            airW = Mathf.MoveTowards(airW, airborne ? 1f : 0f, dt * 6f);
            if (!rig.skin.isVisible && cd > 25f) { if (!airborne) Beats(prev, phase, cd); return; }

            // ---- pose
            float gw = Mathf.SmoothStep(0f, 1f, grazeW), rw = 0f;
            if (rearT >= 0f) { rearT += dt; float L = rearC.Length; rw = Mathf.Clamp01(Mathf.Min(rearT / 0.25f, (L - rearT) / 0.35f)); if (rearT >= L) rearT = -1f; }
            for (int b = 0; b < pos.Length; b++)
            {
                idle.Sample(idleT, b, out var p, out var q);
                void Mix(FaunaClip c, float t, float w) { if (c == null || w < 0.003f) return; c.Sample(t, b, out var p1, out var q1); p = Vector3.LerpUnclamped(p, p1, w); q = Quaternion.Slerp(q, q1, w); }
                Mix(grazeC, idleT, gw); Mix(walk, phase * walk.Length, wMove); Mix(trot, phase * trot.Length, wMove * wT); Mix(gallop, phase * gallop.Length, wMove * wG);
                if (airW > 0f) Mix(gallop, 0.32f * gallop.Length, airW * 0.85f);
                if (rw > 0f) Mix(rearC, rearT, rw);
                pos[b] = p; rot[b] = q;
            }
            // ---- turns: neck and shoulders look into the curve; idle: she looks at who is near
            bend = Mathf.Lerp(bend, Mathf.Clamp(yawRate * 0.2f, -20f, 20f), 1f - Mathf.Exp(-dt * 5f));
            float wantY = 0f, wantP = 0f;
            if (lookAt != null && eff < 0.4f && gw < 0.3f && rw < 0.1f)
            {
                Vector3 to = transform.InverseTransformPoint(lookAt.position + Vector3.up * 1.5f); float d = new Vector2(to.x, to.z).magnitude;
                if (d < 9f && d > 0.9f) { wantY = Mathf.Clamp(Mathf.Atan2(to.x, to.z) * Mathf.Rad2Deg, -75f, 75f) * 0.75f; wantP = Mathf.Clamp((2f - to.y) * 8f, 0f, 14f); }
            }
            float lk = 1f - Mathf.Exp(-dt * 2.2f); lookYaw = Mathf.Lerp(lookYaw, wantY, lk); lookPitch = Mathf.Lerp(lookPitch, wantP, lk);
            float ny = bend + lookYaw;
            Turn(chest, Quaternion.Euler(0f, bend * 0.25f, 0f)); Turn(n1, Quaternion.Euler(lookPitch * 0.5f, ny * 0.3f, 0f)); Turn(n2, Quaternion.Euler(0f, ny * 0.35f, 0f)); Turn(n3, Quaternion.Euler(lookPitch * 0.5f, ny * 0.35f, 0f));
            Ears(dt, eff); Tail(eff);
            Ground(dt, eff, 1f - rw, cd);
            for (int b = 0; b < pos.Length; b++) { rig.bones[b].localPosition = pos[b]; rig.bones[b].localRotation = rot[b]; }
            float br = 1f + 0.011f * Mathf.Sin(breathT * Mathf.PI * 2f); breathT += dt * Mathf.Lerp(0.24f, 1.6f, s / 12f);
            rig.bones[spine].localScale = new Vector3(br, br * 0.998f + 0.002f, 1f);
            bool sh = cd < 70f; var sm = sh ? UnityEngine.Rendering.ShadowCastingMode.On : UnityEngine.Rendering.ShadowCastingMode.Off; if (rig.skin.shadowCastingMode != sm) rig.skin.shadowCastingMode = sm;
            if (!airborne && rearT < 0f) Beats(prev, phase, cd);
            Breath(dt, prev, eff, cd);
        }

        /// <summary>Turns a bone and everything it carries about its own joint (model axes).</summary>
        void Turn(int b, Quaternion q)
        {
            Vector3 o = pos[b];
            foreach (int c in sub[b]) { pos[c] = o + q * (pos[c] - o); rot[c] = q * rot[c]; }
        }

        void Ears(float dt, float eff)
        {
            earT -= dt; if (earT <= 0f) { earT = Random.Range(0.5f, 3.2f); earL = Random.Range(-28f, 22f); earR = Random.value < 0.5f ? earL : Random.Range(-28f, 22f); }
            float back = eff > 8f ? -26f : 0f, k = 0.5f + 0.5f * Mathf.Sin(Time.time * 1.7f);
            Turn(earLI, Quaternion.Euler(back, earL * k, 0f)); Turn(earRI, Quaternion.Euler(back, earR * k, 0f));
        }

        void Tail(float eff)
        {
            float t = Time.time, sw = Mathf.Max(0f, Mathf.Sin(t * 0.37f) - 0.35f) * 1.5f * (eff < 1f ? 1f : 0.25f), bob = eff > 2f ? Mathf.Sin(phase * Mathf.PI * 2f) * 4f : 0f;
            for (int i = 1; i < 5; i++) Turn(tail[i], Quaternion.Euler(bob, -yawRate * 0.05f, Mathf.Sin(t * 3.1f - i * 0.7f) * (2f + sw * 13f)));
        }

        static readonly RaycastHit[] rh = new RaycastHit[10];
        bool Under(Vector3 p, out float y, out Collider col)
        {
            y = 0f; col = null; float top = transform.position.y; bool ok = false; float best = -999f;
            int n = Physics.RaycastNonAlloc(new Vector3(p.x, top + 0.75f, p.z), Vector3.down, rh, 2.2f, LC.SightMask, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < n; i++)
            {
                if (rh[i].collider.transform.IsChildOf(transform) || rh[i].normal.y < 0.5f || rh[i].point.y <= best) continue;
                best = rh[i].point.y; col = rh[i].collider; ok = true;
            }
            y = best; return ok;
        }

        void Ground(float dt, float eff, float w, float cd)
        {
            if (cd > 60f) { Model.localRotation = Quaternion.identity; Model.localPosition = Vector3.zero; return; }
            // the body follows the ground from the fore to the hind feet
            float y0 = transform.position.y, wp = 0f, wl = 0f; bool fo = Under(transform.TransformPoint(0f, 0f, 0.55f), out float yf, out _), ho = Under(transform.TransformPoint(0f, 0f, -0.6f), out float yh, out _);
            if (fo && ho && !airborne) { wp = Mathf.Clamp(Mathf.Atan2(yh - yf, 1.15f) * Mathf.Rad2Deg, -28f, 28f); wl = Mathf.Clamp(yh + (yf - yh) * (0.6f / 1.15f) - y0, -0.3f, 0.3f); }
            if (airborne) wp = Mathf.Clamp(-airW * 9f, -9f, 9f);
            float k = 1f - Mathf.Exp(-dt * 9f); pitch = Mathf.Lerp(pitch, wp, k); lift = Mathf.Lerp(lift, wl, k);
            roll = Mathf.Lerp(roll, -Mathf.Clamp(yawRate * s * 0.0135f, -11f, 11f), 1f - Mathf.Exp(-dt * 5f));
            Model.localRotation = Quaternion.Euler(pitch, 0f, roll); Model.localPosition = Vector3.up * lift;
            if (airborne) return;
            for (int l = 0; l < 4; l++)
            {
                int hoof = leg[l, 3]; Vector3 hw = Model.TransformPoint(pos[hoof]); hoofW[l] = hw; float plane = Model.TransformPoint(new Vector3(pos[hoof].x, 0f, pos[hoof].z)).y, want = 0f;
                if (Under(hw, out float gy, out var col)) { want = Mathf.Clamp(gy - plane, -0.24f, 0.3f); under[l] = SurfaceTag.Of(col); }
                float up = Mathf.Clamp01((pos[hoof].y - restY[l]) / 0.3f);             // in the air the leg only half follows
                off[l] = Mathf.Lerp(off[l], want * (1f - 0.45f * up) * w, 1f - Mathf.Exp(-dt * 16f));
                if (Mathf.Abs(off[l]) < 0.004f) continue;
                Leg(l, Quaternion.Inverse(Model.rotation) * (Vector3.up * off[l]));
            }
        }

        /// <summary>Shifts cannon and hoof by d and re-solves shoulder/elbow (hip/stifle) so the bones keep their length.</summary>
        void Leg(int l, Vector3 d)
        {
            int u = leg[l, 0], lo = leg[l, 1], c = leg[l, 2], h = leg[l, 3]; Vector3 a = pos[u], k = pos[lo], e = pos[c], t = e + d;
            float la = (k - a).magnitude, lb = (e - k).magnitude; Vector3 at = t - a; float D = Mathf.Clamp(at.magnitude, Mathf.Abs(la - lb) + 0.005f, la + lb - 0.002f); Vector3 dir = at.normalized; t = a + dir * D;
            float x = (la * la - lb * lb + D * D) / (2f * D), y = Mathf.Sqrt(Mathf.Max(0f, la * la - x * x)); Vector3 pole = Vector3.ProjectOnPlane(k - a, dir); if (pole.sqrMagnitude < 1e-7f) return;
            Vector3 nk = a + dir * x + pole.normalized * y; var qa = Quaternion.FromToRotation(k - a, nk - a); var qb = Quaternion.FromToRotation(e - k, t - nk); Vector3 mv = t - e;
            rot[u] = qa * rot[u]; rot[lo] = qb * rot[lo]; pos[lo] = nk; pos[c] = t; pos[h] += mv;
        }

        void Beats(float a, float b, float cd)
        {
            if (cd > 55f || Gait == 0 || b <= a) return;
            var land = Land[Gait - 1];
            for (int l = 0; l < 4; l++)
            {
                if (Mathf.Floor(b - land[l]) <= Mathf.Floor(a - land[l]) || Time.time - lastBeat < 0.035f) continue;
                lastBeat = Time.time; Vector3 at = hoofW[l] == Vector3.zero ? transform.position : hoofW[l];
                HorseAudio.Hoof(under[l], at, (Gait == 1 ? 0.4f : Gait == 2 ? 0.55f : 0.75f) * volume, l < 2 ? 1.04f : 0.96f);
                if (Gait == 3 && cd < 35f && (under[l] == Surface.Grass || under[l] == Surface.Dirt || under[l] == Surface.Gravel)) FX.Smoke(at, Vector3.up * 0.5f - transform.forward * 0.6f, 1, new Color(0.42f, 0.36f, 0.27f, 0.22f), 0.45f);
            }
        }

        void Breath(float dt, float prev, float eff, float cd)
        {
            if (cd > 18f) return;
            Vector3 nose = rig.bones[head].position + transform.forward * 0.35f;
            if (Gait == 3 && Mathf.Floor(phase) > Mathf.Floor(prev)) HorseAudio.Blow(nose, 0.3f * volume, 1.25f);      // one breath per stride, as real horses do
            snortT -= dt * (Gait == 2 ? 3f : 1f);
            if (snortT <= 0f && rearT < 0f) { snortT = Random.Range(9f, 22f); if (Gait == 2) HorseAudio.Blow(nose, 0.35f * volume, 1.05f); else HorseAudio.Snort(nose, 0.45f * volume); }
        }
    }

    /// <summary>Synthesised horse sounds: hoof beats per surface, breath, snort and whinny.</summary>
    public static class HorseAudio
    {
        const int Rate = 22050;
        static AudioClip[] hard, soft, wood, blow, snort; static AudioClip whinny;

        static AudioClip[] Make(int n, System.Func<int, AudioClip> f) { var a = new AudioClip[n]; for (int i = 0; i < n; i++) a[i] = f(i); return a; }

        static void Init()
        {
            if (hard != null && hard[0] != null) return;
            hard = Make(4, i =>
            {
                // clop: hollow hoof wall on stone, plus the iron ring of the shoe
                var d = Synth.Buf(0.16f, Rate); var r = new System.Random(10 + i); float k = 1f + (i - 1.5f) * 0.05f;
                Synth.AddDecaySines(d, 0, Rate, 0.62f, 52f, 610f * k, 1010f * k); Synth.AddDecaySines(d, 0, Rate, 0.1f, 34f, 2350f * k, 3480f * k); Synth.AddNoiseBurst(d, 0, Rate, 0.5f, 170f, 5200f, 500f, r); Synth.AddNoiseBurst(d, (int)(Rate * 0.028f), Rate, 0.16f, 90f, 3000f, 400f, r);
                return Synth.Clip("hoof_hard" + i, d, Rate, 0.8f);
            });
            soft = Make(4, i =>
            {
                // thud on turf or dirt: low body, a brush of grass after it
                var d = Synth.Buf(0.22f, Rate); var r = new System.Random(30 + i); float k = 1f + (i - 1.5f) * 0.07f;
                Synth.AddDecaySines(d, 0, Rate, 0.8f, 30f, 82f * k, 128f * k); Synth.AddNoiseBurst(d, 0, Rate, 0.55f, 55f, 620f, 60f, r, 0.003f); Synth.AddNoiseBurst(d, (int)(Rate * 0.03f), Rate, 0.1f, 28f, 4200f, 1300f, r, 0.02f);
                return Synth.Clip("hoof_soft" + i, d, Rate, 0.8f);
            });
            wood = Make(3, i =>
            {
                var d = Synth.Buf(0.24f, Rate); var r = new System.Random(50 + i); float k = 1f + (i - 1f) * 0.06f;
                Synth.AddDecaySines(d, 0, Rate, 0.7f, 26f, 176f * k, 298f * k, 520f * k); Synth.AddNoiseBurst(d, 0, Rate, 0.4f, 110f, 2600f, 200f, r);
                return Synth.Clip("hoof_wood" + i, d, Rate, 0.8f);
            });
            blow = Make(3, i => Air("horse_blow" + i, 0.34f, 60 + i, 0f, 1100f));
            snort = Make(3, i => Air("horse_snort" + i, 0.75f, 70 + i, 1f, 1500f));
            whinny = Neigh();
        }

        /// <summary>Air through the nostrils; flutter shakes it into a snort.</summary>
        static AudioClip Air(string name, float len, int seed, float flutter, float tone)
        {
            var d = Synth.Buf(len, Rate); var r = new System.Random(seed); float lp = 0f, lp2 = 0f, hp = 0f, prev = 0f; float a = 1f - Mathf.Exp(-2f * Mathf.PI * tone / Rate);
            for (int i = 0; i < d.Length; i++)
            {
                float t = i / (float)Rate, u = t / len; lp += (Synth.Noise(r) - lp) * a; lp2 += (lp - lp2) * a; hp = 0.985f * (hp + lp2 - prev); prev = lp2;
                float env = Mathf.Clamp01(t * 22f) * Mathf.Pow(1f - u, 1.6f), fl = 1f - flutter * 0.75f * (0.5f + 0.5f * Mathf.Sin(2f * Mathf.PI * t * Mathf.Lerp(27f, 17f, u)));
                d[i] = hp * env * fl;
            }
            return Synth.Clip(name, d, Rate, 0.7f);
        }

        static AudioClip Neigh()
        {
            // glottal pulse train sliding down with a fast wobble, through three moving formants
            float len = 1.55f; var d = Synth.Buf(len, Rate); var r = new System.Random(5); float ph = 0f; var y1 = new float[3]; var y2 = new float[3];
            for (int i = 0; i < d.Length; i++)
            {
                float t = i / (float)Rate, u = t / len, f = Mathf.Lerp(880f, 390f, Mathf.Pow(u, 0.75f)) * (1f + 0.085f * Mathf.Sin(2f * Mathf.PI * t * 11.5f) * Mathf.Clamp01(t * 5f)); if (t < 0.12f) f *= 0.75f + 2.1f * t;
                ph += f / Rate; float saw = 2f * (ph - Mathf.Floor(ph + 0.5f)), x = saw * 0.7f + Synth.Noise(r) * (0.14f + 0.35f * u), o = 0f;
                for (int k = 0; k < 3; k++)
                {
                    float fc = k == 0 ? Mathf.Lerp(1050f, 700f, u) : k == 1 ? Mathf.Lerp(2100f, 1500f, u) : 3100f, bw = 180f + 120f * k, R = Mathf.Exp(-Mathf.PI * bw / Rate), y = x * (1f - R) + 2f * R * Mathf.Cos(2f * Mathf.PI * fc / Rate) * y1[k] - R * R * y2[k];
                    y2[k] = y1[k]; y1[k] = y; o += y * (k == 0 ? 1f : k == 1 ? 0.75f : 0.35f);
                }
                d[i] = o * Mathf.Clamp01(t * 14f) * Mathf.Pow(1f - u, 1.15f) * (0.82f + 0.18f * Mathf.Sin(2f * Mathf.PI * t * 11.5f + 1f));
            }
            return Synth.Clip("horse_neigh", d, Rate, 0.85f);
        }

        public static void Hoof(Surface s, Vector3 at, float vol, float pitch)
        {
            Init(); if (AudioManager.I == null) return;
            var set = s == Surface.Wood ? wood : s == Surface.Concrete || s == Surface.Asphalt || s == Surface.Tile || s == Surface.Metal ? hard : soft;
            AudioManager.I.PlayAt(AudioManager.Pick(set), at, vol, pitch * Random.Range(0.93f, 1.07f), 2.5f, 55f);
        }
        public static void Blow(Vector3 at, float vol, float pitch) { Init(); if (AudioManager.I != null) AudioManager.I.PlayAt(AudioManager.Pick(blow), at, vol, pitch * Random.Range(0.92f, 1.08f), 1.5f, 22f); }
        public static void Snort(Vector3 at, float vol) { Init(); if (AudioManager.I != null) AudioManager.I.PlayAt(AudioManager.Pick(snort), at, vol, Random.Range(0.9f, 1.1f), 1.5f, 26f); }
        public static void Whinny(Vector3 at, float vol) { Init(); if (AudioManager.I != null) AudioManager.I.PlayAt(whinny, at, vol, Random.Range(0.95f, 1.06f), 6f, 260f); }
    }
}
