using UnityEngine;

namespace TheLastCounty
{
    /// <summary>Furniture and equipment for working interiors (sheriff's station, offices, shops), early-90s small-town America.</summary>
    public static partial class Props
    {
        static Material screenMat, flagMat;

        /// <summary>Beige CRT computer: monitor on a desktop case, keyboard in front. p = desk-top point, faces local -Z (toward the sitter).</summary>
        public static void Computer(Kit k, Vector3 p, float rot, bool on = true)
        {
            if (screenMat == null) screenMat = Mats.Emissive(new Color(0.05f, 0.09f, 0.08f), new Color(0.06f, 0.22f, 0.16f));
            B(k, WM.Beige, p, rot, new Vector3(0, 0.06f, 0.05f), new Vector3(0.46f, 0.12f, 0.42f), false);          // desktop case
            B(k, WM.Black, p, rot, new Vector3(0.12f, 0.08f, -0.162f), new Vector3(0.14f, 0.025f, 0.01f), false);    // floppy slot
            B(k, WM.Beige, p, rot, new Vector3(0, 0.31f, 0.1f), new Vector3(0.38f, 0.34f, 0.36f), false);           // CRT body
            B(k, WM.Beige, p, rot, new Vector3(0, 0.3f, 0.3f), new Vector3(0.26f, 0.24f, 0.1f), false);             // tube back
            B(k, on ? screenMat : WM.Black, p, rot, new Vector3(0, 0.32f, -0.081f), new Vector3(0.29f, 0.23f, 0.01f), false);
            B(k, WM.Beige, p, rot, new Vector3(0, 0.012f, -0.32f), new Vector3(0.44f, 0.024f, 0.16f), false);       // keyboard
            B(k, WM.Fabric, p, rot, new Vector3(0, 0.026f, -0.33f), new Vector3(0.4f, 0.006f, 0.12f), false);
            k.Collider(p + Quaternion.Euler(0, rot, 0) * new Vector3(0, 0.25f, 0.08f), new Vector3(0.46f, 0.5f, 0.45f), Quaternion.Euler(0, rot, 0), Surface.Metal);
        }

        /// <summary>Desk telephone with coiled handset.</summary>
        public static void Phone(Kit k, Vector3 p, float rot, Material body = null)
        {
            body = body ?? WM.Beige;
            B(k, body, p, rot, new Vector3(0, 0.035f, 0), new Vector3(0.2f, 0.07f, 0.22f), false, -8f);
            B(k, body, p, rot, new Vector3(0, 0.085f, 0.02f), new Vector3(0.21f, 0.04f, 0.06f), false);
            B(k, WM.Black, p, rot, new Vector3(0, 0.073f, -0.06f), new Vector3(0.11f, 0.01f, 0.08f), false, -8f);  // keypad
        }

        /// <summary>Four-drawer steel filing cabinet (front faces local -Z).</summary>
        public static void FilingCabinet(Kit k, Vector3 p, float rot, Material m = null)
        {
            m = m ?? WM.Metal;
            B(k, m, p, rot, new Vector3(0, 0.66f, 0), new Vector3(0.46f, 1.32f, 0.64f));
            for (int i = 0; i < 4; i++)
            {
                float y = 0.17f + i * 0.32f;
                B(k, m, p, rot, new Vector3(0, y, -0.325f), new Vector3(0.42f, 0.29f, 0.012f), false);
                B(k, WM.Chrome, p, rot, new Vector3(0, y + 0.03f, -0.338f), new Vector3(0.12f, 0.02f, 0.02f), false);
                B(k, WM.Paper, p, rot, new Vector3(0, y + 0.09f, -0.333f), new Vector3(0.08f, 0.035f, 0.004f), false);
            }
        }

        /// <summary>Cork bulletin board with pinned notices; p is the wall point, the board faces local -Z.</summary>
        public static void CorkBoard(Kit k, Vector3 p, float rot, float w = 1.5f, float h = 0.9f, int seed = 0)
        {
            B(k, WM.TrimDark, p, rot, Vector3.zero, new Vector3(w + 0.06f, h + 0.06f, 0.03f), false);
            B(k, WM.Corkboard, p, rot, new Vector3(0, 0, -0.016f), new Vector3(w, h, 0.01f), false);
            var rng = new Rng(seed + 11);
            int n = Mathf.RoundToInt(w * h * 9f);
            for (int i = 0; i < n; i++)
            {
                float pw = rng.Range(0.14f, 0.24f), ph = rng.Range(0.17f, 0.3f);
                float x = rng.Range(-w * 0.5f + pw * 0.5f + 0.03f, w * 0.5f - pw * 0.5f - 0.03f);
                float y = rng.Range(-h * 0.5f + ph * 0.5f + 0.03f, h * 0.5f - ph * 0.5f - 0.03f);
                B(k, rng.Chance(0.15f) ? WM.Sign : WM.Paper, p, rot, new Vector3(x, y, -0.023f - i * 0.0006f), new Vector3(pw, ph, 0.002f), false, 0f, rng.Range(-6f, 6f));
                B(k, rng.Chance(0.5f) ? WM.CarRed : WM.CarBlue, p, rot, new Vector3(x, y + ph * 0.42f, -0.03f - i * 0.0006f), Vector3.one * 0.015f, false);
            }
        }

        /// <summary>Small counter with a drip coffee maker, glass pot and mugs.</summary>
        public static void CoffeeStation(Kit k, Vector3 p, float rot)
        {
            B(k, WM.WoodLight, p, rot, new Vector3(0, 0.45f, 0), new Vector3(0.9f, 0.9f, 0.5f));
            B(k, WM.Black, p, rot, new Vector3(-0.15f, 1.05f, 0.06f), new Vector3(0.22f, 0.3f, 0.24f), false);
            B(k, WM.Black, p, rot, new Vector3(-0.15f, 1.19f, -0.04f), new Vector3(0.22f, 0.04f, 0.18f), false);
            var q = Quaternion.Euler(0, rot, 0);
            k.mb.Cylinder(WM.Glass, p + q * new Vector3(-0.15f, 0.92f, -0.06f), 0.15f, 0.07f, 0.065f, 10, true);
            k.mb.Cylinder(WM.Black, p + q * new Vector3(-0.15f, 0.92f, -0.06f), 0.05f, 0.072f, 0.072f, 10, true);
            for (int i = 0; i < 3; i++)
                k.mb.Cylinder(i == 1 ? WM.CarRed : WM.White, p + q * new Vector3(0.12f + i * 0.1f, 0.9f, -0.05f + (i % 2) * 0.08f), 0.09f, 0.04f, 0.04f, 8, true);
        }

        /// <summary>Office water cooler with a blue bottle.</summary>
        public static void WaterCooler(Kit k, Vector3 p, float rot)
        {
            B(k, WM.White, p, rot, new Vector3(0, 0.5f, 0), new Vector3(0.34f, 1f, 0.34f));
            B(k, WM.Black, p, rot, new Vector3(0, 0.82f, -0.172f), new Vector3(0.12f, 0.06f, 0.01f), false);
            k.mb.Cylinder(WM.Glass, p + Vector3.up * 1f, 0.42f, 0.14f, 0.14f, 12, true);
        }

        /// <summary>Indoor flag on a stand (stripes + canton, generated texture).</summary>
        public static void FlagStand(Kit k, Vector3 p, float rot)
        {
            if (flagMat == null)
            {
                var t = new Texture2D(76, 40, TextureFormat.RGBA32, false) { filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp, name = "flag" };
                for (int y = 0; y < 40; y++)
                    for (int x = 0; x < 76; x++)
                    {
                        int stripe = (39 - y) * 13 / 40;
                        Color c = stripe % 2 == 0 ? new Color(0.62f, 0.1f, 0.12f) : new Color(0.92f, 0.9f, 0.86f);
                        if (x < 30 && y >= 18)
                        {
                            c = new Color(0.12f, 0.16f, 0.36f);
                            if ((x % 5 == 2) && ((y - 18) % 4 == 2)) c = new Color(0.92f, 0.9f, 0.86f);
                        }
                        t.SetPixel(x, y, c);
                    }
                t.Apply();
                flagMat = Mats.Lit(Color.white, t, 1f, 0.05f);
                flagMat.SetFloat("_Cull", 0f);
            }
            var q = Quaternion.Euler(0, rot, 0);
            k.mb.Cylinder(WM.Brass, p, 0.05f, 0.16f, 0.12f, 10, true);
            k.mb.Cylinder(WM.Wood, p, 2.3f, 0.018f, 0.018f, 8, true);
            k.mb.Sphere(WM.Brass, p + Vector3.up * 2.33f, Vector3.one * 0.04f, 6, 4);
            // draped cloth: three slightly angled panels hanging from the pole
            for (int i = 0; i < 3; i++)
            {
                Vector3 off = new Vector3(0.04f + i * 0.2f, 1.82f - i * 0.03f, 0.02f * (i % 2 == 0 ? 1 : -1));
                k.mb.QuadM(flagMat,
                    p + q * (off + new Vector3(-0.1f, -0.42f + i * 0.05f, 0)), p + q * (off + new Vector3(0.1f, -0.42f + (i + 1) * 0.05f, 0)),
                    p + q * (off + new Vector3(0.1f, 0.42f, 0)), p + q * (off + new Vector3(-0.1f, 0.42f, 0)), true);
            }
            k.Collider(p + Vector3.up * 1.1f, new Vector3(0.3f, 2.2f, 0.3f), Quaternion.identity, Surface.Wood);
        }

        /// <summary>Wood wainscot strip (0.95 m) with a chair rail, mounted on a wall face. a→b along the wall, inward = direction into the room.</summary>
        public static void Wainscot(Kit k, Vector3 a, Vector3 b, Vector3 inward, float h = 0.95f)
        {
            Vector3 mid = (a + b) * 0.5f + inward * 0.075f;
            float len = Vector3.Distance(a, b);
            if (len < 0.05f) return;
            float yaw = Quaternion.LookRotation(inward).eulerAngles.y;
            k.Box(WM.Panel, mid + Vector3.up * (h * 0.5f), new Vector3(len, h, 0.025f), false, yaw);
            k.Box(WM.TrimDark, mid + Vector3.up * h + inward * 0.01f, new Vector3(len, 0.06f, 0.045f), false, yaw);
            k.Box(WM.TrimDark, mid + Vector3.up * 0.05f + inward * 0.01f, new Vector3(len, 0.1f, 0.04f), false, yaw);
        }

        /// <summary>Waist-high wooden railing with a swing gate gap (the classic station "bullpen" divider).</summary>
        public static void Railing(Kit k, Vector3 a, Vector3 b)
        {
            float len = Vector3.Distance(a, b);
            Vector3 dir = (b - a).normalized;
            float yaw = Quaternion.LookRotation(Vector3.Cross(dir, Vector3.up)).eulerAngles.y;
            Vector3 mid = (a + b) * 0.5f;
            k.Box(WM.Panel, mid + Vector3.up * 0.45f, new Vector3(len, 0.9f, 0.05f), true, yaw);
            k.Box(WM.WoodLight, mid + Vector3.up * 0.93f, new Vector3(len + 0.04f, 0.06f, 0.14f), false, yaw);
            k.Box(WM.TrimDark, a + Vector3.up * 0.5f, new Vector3(0.1f, 1f, 0.1f), false, yaw);
            k.Box(WM.TrimDark, b + Vector3.up * 0.5f, new Vector3(0.1f, 1f, 0.1f), false, yaw);
        }

        /// <summary>Wall-mounted framed county map.</summary>
        public static void WallMap(Kit k, Vector3 p, float rot)
        {
            B(k, WM.TrimDark, p, rot, Vector3.zero, new Vector3(1.3f, 0.95f, 0.03f), false);
            B(k, WM.Paper, p, rot, new Vector3(0, 0, -0.017f), new Vector3(1.2f, 0.85f, 0.005f), false);
            var rng = new Rng(5);
            for (int i = 0; i < 9; i++)
                B(k, i % 3 == 0 ? WM.Grass : (i % 3 == 1 ? WM.PaintBlue : WM.Sign), p, rot, new Vector3(rng.Range(-0.5f, 0.5f), rng.Range(-0.35f, 0.35f), -0.021f), new Vector3(rng.Range(0.1f, 0.3f), rng.Range(0.06f, 0.2f), 0.002f), false);
            B(k, WM.CarRed, p, rot, new Vector3(-0.1f, 0.05f, -0.024f), new Vector3(0.9f, 0.012f, 0.002f), false, 0f, 8f);     // Route 9
            B(k, WM.CarRed, p, rot, new Vector3(0.18f, -0.08f, -0.024f), new Vector3(0.012f, 0.6f, 0.002f), false, 0f, -15f);
        }

        /// <summary>Doormat at an entrance.</summary>
        public static void Doormat(Kit k, Vector3 p, float rot)
            => B(k, WM.Fabric, p, rot, new Vector3(0, 0.006f, 0), new Vector3(1.3f, 0.012f, 0.8f), false);

        /// <summary>Articulated desk lamp (real model when available) with a small warm light.</summary>
        public static void DeskLamp(Kit k, Vector3 p, float rot)
        {
            if (!R(k, "desklamp", p, rot, 0.8f, null, false))
            {
                k.mb.Cylinder(WM.Black, p, 0.02f, 0.07f, 0.07f, 10, true);
                B(k, WM.Black, p, rot, new Vector3(0, 0.2f, 0), new Vector3(0.02f, 0.4f, 0.02f), false, 15f);
            }
        }
    }
}
