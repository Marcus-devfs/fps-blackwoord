using UnityEngine;

namespace TheLastCounty
{
    /// <summary>
    /// Procedural car bodies built from lofted superellipse sections instead of boxes: a lower body whose
    /// silhouette follows the hood/belt/trunk line and is cut by round wheel arches, a glass greenhouse with
    /// a painted roof and pillars, dark wheel wells, wrap-around chrome bumpers, grille, lamps, plates, mirrors,
    /// door seams and a simple visible interior (dash, steering wheel, seats). Local frame: +Z forward, origin on
    /// the ground midway between the axles. Shared by the static cars (Props.Car) and the player's truck.
    /// </summary>
    public static class CarBody
    {
        public class Spec
        {
            public bool pickup;
            public float len, halfW, wheelR, track, axleF, axleR, belt, ride, noseBottom, tailBottom;
            public float lowerZ0;                       // the lower body starts here (pickups: behind the cab)
            public float[] topZ, topV;                  // hood / belt / trunk line
            public float[] cabZ, cabTop; public float cabHalfW, roofZ0, roofZ1;
            public float[] doorZ;                       // door seams
            public float bPillarZ = float.NaN;
            public float headX, headY, tailY, bumperY;
            public float bedTop, bedFloor;              // pickups
            public float FrontZ => len * 0.5f;
            public float RoofY => Max(cabTop) + 0.015f;
        }

        public static Spec Sedan() => new Spec
        {
            len = 4.9f, halfW = 0.92f, wheelR = 0.35f, track = 0.78f, axleF = 1.5f, axleR = -1.45f, belt = 1.01f, ride = 0.3f,
            noseBottom = 0.42f, tailBottom = 0.44f, lowerZ0 = -2.45f,
            topZ = new[] { -2.45f, -2.34f, -1.3f, 0.86f, 2.3f, 2.45f }, topV = new[] { 0.86f, 0.99f, 1.01f, 1.01f, 0.94f, 0.84f },
            cabZ = new[] { -1.34f, -0.86f, -0.66f, 0.1f, 0.28f, 0.88f }, cabTop = new[] { 1f, 1.36f, 1.4f, 1.41f, 1.38f, 1f },
            cabHalfW = 0.8f, roofZ0 = -0.74f, roofZ1 = 0.2f,
            doorZ = new[] { 0.84f, -0.2f, -1.1f }, bPillarZ = -0.2f,
            headX = 0.62f, headY = 0.7f, tailY = 0.74f, bumperY = 0.46f,
        };

        public static Spec Pickup(float axleF = 1.62f, float axleR = -1.6f, float wheelR = 0.38f, float track = 0.8f) => new Spec
        {
            pickup = true, len = 5.3f, halfW = 0.96f, wheelR = wheelR, track = track, axleF = axleF, axleR = axleR, belt = 1.12f, ride = 0.42f,
            noseBottom = 0.5f, tailBottom = 0.46f, lowerZ0 = -0.72f,
            topZ = new[] { -0.72f, 1f, 2.48f, 2.65f }, topV = new[] { 1.12f, 1.12f, 1.07f, 0.96f },
            cabZ = new[] { -0.66f, -0.6f, 0.3f, 0.4f, 1f }, cabTop = new[] { 1.12f, 1.84f, 1.86f, 1.84f, 1.12f },
            cabHalfW = 0.84f, roofZ0 = -0.56f, roofZ1 = 0.34f,
            doorZ = new[] { 0.98f, -0.58f },
            headX = 0.66f, headY = 0.8f, tailY = 0.86f, bumperY = 0.55f, bedTop = 1.16f, bedFloor = 0.86f,
        };

        static Material glass, trim, plate, interior, seat;
        static void EnsureMats()
        {
            if (glass != null) return;
            glass = Mats.Register("car_glass", Mats.Transparent(new Color(0.09f, 0.11f, 0.12f, 0.5f), 0.96f));
            trim = Mats.Register("car_trim", Mats.Lit(new Color(0.045f, 0.045f, 0.05f), null, 1f, 0.3f));
            plate = Mats.Register("car_plate", Mats.Lit(new Color(0.86f, 0.82f, 0.6f), null, 1f, 0.35f));
            interior = Mats.Register("car_interior", Mats.Lit(new Color(0.13f, 0.11f, 0.1f), null, 1f, 0.1f));
            seat = Mats.Register("car_seat", Mats.Lit(Color.white, ProceduralTextures.Fabric(new Color(0.32f, 0.25f, 0.19f), new Color(0.22f, 0.17f, 0.13f), 64), 3f, 0.08f));
        }

        public static Material Glass { get { EnsureMats(); return glass; } }

        // ------------------------------------------------------------------ profile helpers

        static float Max(float[] v) { float m = float.MinValue; foreach (var x in v) m = Mathf.Max(m, x); return m; }

        static float PL(float z, float[] zs, float[] vs)
        {
            if (z <= zs[0]) return vs[0];
            for (int i = 1; i < zs.Length; i++)
                if (z <= zs[i]) return Mathf.Lerp(vs[i - 1], vs[i], Mathf.InverseLerp(zs[i - 1], zs[i], z));
            return vs[vs.Length - 1];
        }

        /// <summary>Lower body at z: x = bottom, y = top, z = half width.</summary>
        static Vector3 Lower(Spec s, float z)
        {
            float top = PL(z, s.topZ, s.topV);
            float f = s.FrontZ, r = -s.len * 0.5f;
            float b = s.ride;
            b = Mathf.Lerp(b, s.noseBottom, Mathf.InverseLerp(f - 0.25f, f, z));
            if (!s.pickup || z < s.lowerZ0 + 0.01f) b = Mathf.Lerp(b, s.tailBottom, Mathf.InverseLerp(r + 0.25f, r, z));
            b = Mathf.Max(b, Arch(s, z));
            b = Mathf.Min(b, top - 0.12f);
            float hw = s.halfW - 0.07f * Mathf.Max(Mathf.InverseLerp(f - 0.16f, f, z), s.pickup ? 0f : Mathf.InverseLerp(r + 0.16f, r, z));
            return new Vector3(b, top, hw);
        }

        static float Arch(Spec s, float z)
        {
            float ar = s.wheelR + 0.08f, b = float.MinValue;
            foreach (var a in new[] { s.axleF, s.axleR })
            {
                float dz = Mathf.Abs(z - a);
                if (dz < ar) b = Mathf.Max(b, s.wheelR + Mathf.Sqrt(ar * ar - dz * dz));
            }
            return b;
        }

        static void LoftProfile(MeshBuilder mb, Material m, float z0, float z1, float step, System.Func<float, Vector3> prof, float exponent, int seg, float xCenter = 0f)
        {
            int n = Mathf.Max(2, Mathf.CeilToInt((z1 - z0) / step) + 1);
            var sec = new Vector4[n];
            for (int i = 0; i < n; i++)
            {
                float z = Mathf.Lerp(z0, z1, i / (float)(n - 1));
                var p = prof(z);
                sec[i] = new Vector4(z, (p.x + p.y) * 0.5f, p.z, Mathf.Max(0.004f, (p.y - p.x) * 0.5f));
            }
            mb.Loft(m, sec, exponent, seg, true, xCenter);
        }

        /// <summary>Half width of a superellipse section (bottom..top, half width hw) at height y.</summary>
        static float SectionX(float bottom, float top, float hw, float y, float e)
        {
            float cy = (bottom + top) * 0.5f, hh = Mathf.Max(1e-4f, (top - bottom) * 0.5f);
            float u = Mathf.Clamp01(Mathf.Abs(y - cy) / hh);
            return hw * Mathf.Pow(1f - Mathf.Pow(u, e), 1f / e);
        }

        const float BodyExp = 5f, CabExp = 4f;
        static float CabBottom(Spec s) => s.belt - 0.08f;
        static float CabTop(Spec s, float z) => PL(z, s.cabZ, s.cabTop);
        static float GlassX(Spec s, float z, float y) => SectionX(CabBottom(s), CabTop(s, z), s.cabHalfW, y, CabExp);
        static float SideX(Spec s, float z, float y) { var p = Lower(s, z); return SectionX(p.x, p.y, p.z, y, BodyExp); }

        static void Strut(MeshBuilder mb, Material m, Vector3 a, Vector3 b, float broad, float thick)
        {
            var d = b - a;
            mb.Box(m, (a + b) * 0.5f, new Vector3(broad, thick, d.magnitude), Quaternion.LookRotation(d.normalized, Vector3.right));
        }

        // ------------------------------------------------------------------ build

        /// <summary>Adds the body to mb. roof: material for roof (two-tone trucks); null = paint.</summary>
        public static void Build(MeshBuilder mb, Spec s, Material paint, Material roof = null, bool wheels = true, bool lamps = true, bool interiorOn = true)
        {
            EnsureMats();
            roof = roof ?? paint;
            float F = s.FrontZ, Rz = -s.len * 0.5f;

            // lower body (hood, sides with wheel arches, trunk)
            LoftProfile(mb, paint, s.lowerZ0, F, 0.08f, z => Lower(s, z), BodyExp, 22);
            // pickup bed: two side panels with the rear arch, floor, front wall, tailgate
            if (s.pickup)
            {
                float bz0 = Rz, bz1 = s.lowerZ0 - 0.06f;
                foreach (float sx in new[] { -1f, 1f })
                    LoftProfile(mb, paint, bz0, bz1, 0.08f, z =>
                    {
                        float b = Mathf.Max(Mathf.Lerp(s.ride, s.tailBottom, Mathf.InverseLerp(Rz + 0.25f, Rz, z)), Arch(s, z));
                        return new Vector3(Mathf.Min(b, s.bedTop - 0.14f), s.bedTop, 0.065f);
                    }, 6f, 12, sx * (s.halfW - 0.065f));
                mb.Box(trim, new Vector3(0, s.bedFloor, (bz0 + bz1) * 0.5f), new Vector3(2f * s.halfW - 0.2f, 0.04f, bz1 - bz0));
                mb.Box(paint, new Vector3(0, (s.bedFloor + s.bedTop) * 0.5f, bz1 + 0.02f), new Vector3(2f * s.halfW - 0.16f, s.bedTop - s.bedFloor, 0.06f));
                mb.Box(paint, new Vector3(0, (s.tailBottom + s.bedTop) * 0.5f, Rz + 0.04f), new Vector3(2f * s.halfW - 0.12f, s.bedTop - s.tailBottom, 0.07f));
                mb.Box(WM.Chrome, new Vector3(0, s.bedTop - 0.12f, Rz + 0.002f), new Vector3(0.5f, 0.05f, 0.02f));            // tailgate latch
                // the space under the bed (seen through the rear arches)
                mb.Box(trim, new Vector3(0, (s.ride + s.bedFloor) * 0.5f, (bz0 + bz1) * 0.5f), new Vector3(2f * (s.track - 0.14f), s.bedFloor - s.ride, bz1 - bz0 - 0.1f));
            }

            // greenhouse: tinted glass, painted roof, pillars
            float c0 = s.cabZ[0], c1 = s.cabZ[s.cabZ.Length - 1];
            LoftProfile(mb, glass, c0, c1, 0.06f, z => new Vector3(CabBottom(s), CabTop(s, z), s.cabHalfW), CabExp, 20);
            LoftProfile(mb, roof, s.roofZ0, s.roofZ1, 0.06f, z =>
            {
                float t = CabTop(s, z);
                return new Vector3(t - 0.05f, t + 0.015f, GlassX(s, z, t - 0.05f) + 0.025f);
            }, 6f, 16);
            foreach (float sx in new[] { -1f, 1f })
            {
                // A pillars along the windshield edge
                float za = c1 - 0.12f, ya = s.belt, yr1 = CabTop(s, s.roofZ1) - 0.03f;
                Strut(mb, roof, new Vector3(sx * GlassX(s, za, ya), ya, za), new Vector3(sx * GlassX(s, s.roofZ1, yr1), yr1, s.roofZ1), 0.07f, 0.06f);
                // C pillars (sedan: broad, slanted; pickup: cab back corners)
                float zc = c0 + 0.12f, yr0 = CabTop(s, s.roofZ0) - 0.03f;
                Strut(mb, roof, new Vector3(sx * GlassX(s, zc, ya), ya, zc), new Vector3(sx * GlassX(s, s.roofZ0, yr0), yr0, s.roofZ0), s.pickup ? 0.1f : 0.26f, 0.06f);
                if (!float.IsNaN(s.bPillarZ))
                {
                    float zb = s.bPillarZ, yb = CabTop(s, zb) - 0.03f;
                    Strut(mb, roof, new Vector3(sx * GlassX(s, zb, ya), ya, zb), new Vector3(sx * GlassX(s, zb, yb), yb, zb), 0.09f, 0.06f);
                }
                // door seams, handles, belt chrome strip, rocker trim
                foreach (float dz in s.doorZ)
                {
                    var p = Lower(s, dz);
                    float x = SideX(s, dz, (p.x + p.y) * 0.5f);
                    mb.Box(trim, new Vector3(sx * (x + 0.002f), (p.x + p.y) * 0.5f, dz), new Vector3(0.008f, p.y - p.x - 0.08f, 0.012f));
                }
                for (int i = 0; i < s.doorZ.Length - 1; i++)
                {
                    float hz = s.doorZ[i + 1] + 0.16f, hy = s.belt - 0.13f;
                    mb.Box(WM.Chrome, new Vector3(sx * (SideX(s, hz, hy) + 0.012f), hy, hz), new Vector3(0.025f, 0.035f, 0.17f));
                }
                float stripY = s.belt - 0.1f, sz0 = s.pickup ? s.lowerZ0 + 0.1f : Rz + 0.35f, sz1 = F - 0.5f;
                for (float z = sz0; z < sz1 - 0.01f; z += 0.5f)
                {
                    float z2 = Mathf.Min(z + 0.5f, sz1), zm = (z + z2) * 0.5f;
                    mb.Box(WM.Chrome, new Vector3(sx * (SideX(s, zm, stripY) + 0.004f), stripY, zm), new Vector3(0.012f, 0.022f, z2 - z + 0.01f));
                }
                // mirrors
                float mz = c1 - 0.16f, my = s.belt + 0.07f;
                mb.Box(trim, new Vector3(sx * (s.halfW - 0.04f), my - 0.03f, mz), new Vector3(0.18f, 0.03f, 0.05f));
                mb.Box(paint, new Vector3(sx * (s.halfW + 0.08f), my, mz), new Vector3(0.06f, 0.12f, 0.17f));
                mb.Box(WM.Chrome, new Vector3(sx * (s.halfW + 0.08f), my, mz - 0.087f), new Vector3(0.05f, 0.1f, 0.005f));
            }

            // wheel wells (dark, so the arches never show daylight through the car)
            foreach (float az in new[] { s.axleF, s.axleR })
                mb.Box(trim, new Vector3(0, s.wheelR + 0.1f, az), new Vector3(2f * (s.track - 0.135f), 2f * s.wheelR + 0.12f, 2f * s.wheelR + 0.16f));
            // floor pan / chassis
            mb.Box(trim, new Vector3(0, s.ride - 0.02f, (s.axleF + s.axleR) * 0.5f), new Vector3(1.3f, 0.08f, s.axleF - s.axleR - 0.9f));

            // front: grille, lamps, bumper, plate
            float nb = s.noseBottom, nt = PL(F, s.topZ, s.topV);
            float gw = s.headX - 0.2f;
            mb.Box(WM.Chrome, new Vector3(0, s.headY, F - 0.005f), new Vector3(2f * gw + 0.06f, 0.24f, 0.04f));
            mb.Box(trim, new Vector3(0, s.headY, F + 0.012f), new Vector3(2f * gw, 0.19f, 0.02f));
            for (int i = 0; i < 4; i++) mb.Box(WM.Chrome, new Vector3(0, s.headY - 0.075f + i * 0.05f, F + 0.024f), new Vector3(2f * gw - 0.02f, 0.012f, 0.01f));
            foreach (float sx in new[] { -1f, 1f })
            {
                mb.Box(WM.Chrome, new Vector3(sx * s.headX, s.headY, F - 0.005f), new Vector3(0.3f, 0.2f, 0.04f));
                if (lamps)
                {
                    if (s.pickup) mb.Cylinder(WM.Headlight, new Vector3(sx * s.headX, s.headY, F + 0.01f), 0.02f, 0.085f, 0.085f, 14, true, Quaternion.Euler(90, 0, 0));
                    else { mb.Box(WM.Headlight, new Vector3(sx * (s.headX - 0.07f), s.headY, F + 0.016f), new Vector3(0.12f, 0.13f, 0.01f)); mb.Box(WM.Headlight, new Vector3(sx * (s.headX + 0.07f), s.headY, F + 0.016f), new Vector3(0.12f, 0.13f, 0.01f)); }
                    // amber parking lamp in the bumper
                    mb.Box(WM.Tail, new Vector3(sx * (s.headX + 0.02f), s.bumperY + 0.01f, F + 0.13f), new Vector3(0.14f, 0.05f, 0.01f));
                }
            }
            Bumper(mb, s, F, 1f);
            mb.Box(plate, new Vector3(0, s.bumperY, F + 0.136f), new Vector3(0.3f, 0.15f, 0.008f));

            // rear: lamps, bumper, plate
            Bumper(mb, s, Rz, -1f);
            mb.Box(plate, new Vector3(0, s.pickup ? s.bumperY : s.tailBottom + 0.14f, Rz - (s.pickup ? 0.136f : 0.012f)), new Vector3(0.3f, 0.15f, 0.008f));
            if (lamps)
                foreach (float sx in new[] { -1f, 1f })
                {
                    if (s.pickup) mb.Box(WM.Tail, new Vector3(sx * (s.halfW - 0.07f), s.tailY, Rz - 0.006f), new Vector3(0.12f, 0.3f, 0.02f));
                    else
                    {
                        mb.Box(WM.Tail, new Vector3(sx * (s.halfW - 0.27f), s.tailY, Rz - 0.006f), new Vector3(0.4f, 0.14f, 0.02f));
                        mb.Box(WM.Headlight, new Vector3(sx * (s.halfW - 0.53f), s.tailY, Rz - 0.006f), new Vector3(0.1f, 0.1f, 0.02f));
                    }
                }

            // interior: carpet at belt height, dash, steering wheel, seats, rear-view mirror
            if (interiorOn)
            {
                float iz0 = c0 + 0.12f, iz1 = c1 - 0.12f;
                mb.Box(interior, new Vector3(0, s.belt + 0.004f, (iz0 + iz1) * 0.5f), new Vector3(2f * (GlassX(s, (iz0 + iz1) * 0.5f, s.belt) - 0.05f), 0.008f, iz1 - iz0));
                float dz0 = c1 - 0.58f, dz1 = c1 - 0.24f;
                mb.Box(trim, new Vector3(0, s.belt + 0.05f, (dz0 + dz1) * 0.5f), new Vector3(2f * (s.cabHalfW - 0.1f), 0.1f, dz1 - dz0));
                mb.Box(WM.Chrome, new Vector3(-0.38f, s.belt + 0.08f, dz0 - 0.001f), new Vector3(0.3f, 0.06f, 0.004f));            // gauges
                mb.Cylinder(trim, new Vector3(-0.38f, s.belt + 0.14f, dz0 - 0.12f), 0.025f, 0.19f, 0.19f, 16, true, Quaternion.Euler(-60f, 0, 0));
                mb.Cylinder(trim, new Vector3(-0.38f, s.belt + 0.05f, dz0 + 0.02f), 0.16f, 0.025f, 0.025f, 6, true, Quaternion.Euler(-60f, 0, 0) * Quaternion.Euler(180f, 0, 0));
                float fs = s.pickup ? s.cabZ[0] + 0.2f : -0.08f;
                if (s.pickup) SeatBack(mb, 0f, s.belt, fs, 1.5f, 0.5f);
                else
                {
                    SeatBack(mb, -0.38f, s.belt, fs, 0.55f, 0.3f); SeatBack(mb, 0.38f, s.belt, fs, 0.55f, 0.3f);
                    SeatBack(mb, 0f, s.belt, c0 + 0.4f, 1.42f, 0.26f);
                }
                mb.Box(trim, new Vector3(0, CabTop(s, s.roofZ1) - 0.1f, s.roofZ1 - 0.06f), new Vector3(0.22f, 0.06f, 0.03f));
            }

            // wheels
            if (wheels)
                foreach (float az in new[] { s.axleF, s.axleR })
                    foreach (float sx in new[] { -1f, 1f })
                        Wheel(mb, new Vector3(sx * s.track, s.wheelR, az), sx, s.wheelR);
        }

        static void SeatBack(MeshBuilder mb, float x, float belt, float z, float w, float h)
        {
            mb.Box(seat, new Vector3(x, belt + h * 0.5f - 0.04f, z), new Vector3(w, h, 0.13f), Quaternion.Euler(-12f, 0, 0));
            mb.Box(seat, new Vector3(x, belt + 0.03f, z + 0.27f), new Vector3(w, 0.07f, 0.42f));
        }

        static void Bumper(MeshBuilder mb, Spec s, float z, float dir)
        {
            float y = s.bumperY, w = s.halfW - 0.02f;
            mb.Box(WM.Chrome, new Vector3(0, y, z + dir * 0.07f), new Vector3(2f * w - 0.16f, 0.15f, 0.13f));
            foreach (float sx in new[] { -1f, 1f })
                mb.Box(WM.Chrome, new Vector3(sx * (w - 0.1f), y, z + dir * 0.01f), new Vector3(0.13f, 0.15f, 0.3f), Quaternion.Euler(0, sx * dir * 28f, 0));
            mb.Box(trim, new Vector3(0, y - 0.1f, z + dir * 0.03f), new Vector3(2f * w - 0.4f, 0.05f, 0.08f));
        }

        /// <summary>A tyre with a chrome rim and hub cap; centre at c, outer face towards sx.</summary>
        public static void Wheel(MeshBuilder mb, Vector3 c, float sx, float r, Material rim = null)
        {
            var q = Quaternion.Euler(0, 0, -90f * sx);
            mb.Cylinder(WM.Tire, c - new Vector3(sx * 0.115f, 0, 0), 0.23f, r * 0.97f, r * 0.97f, 20, true, q);
            mb.Cylinder(WM.Tire, c - new Vector3(sx * 0.1f, 0, 0), 0.2f, r, r, 20, false, q);
            mb.Cylinder(rim ?? WM.Chrome, c + new Vector3(sx * 0.113f, 0, 0), 0.01f, r * 0.64f, r * 0.6f, 16, true, q);
            mb.Cylinder(WM.Chrome, c + new Vector3(sx * 0.12f, 0, 0), 0.025f, r * 0.22f, r * 0.15f, 12, true, q);
        }
    }
}
