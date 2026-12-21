using UnityEngine;

namespace TheLastCounty
{
    /// <summary>
    /// Living County 2.0, map: four dirt roads that lead off the existing roads to the organisation's hideouts, with a
    /// levelled yard at each end and its name on the HUD. Added to <see cref="WorldMap"/>'s own lists while the map is
    /// built (from its static constructor, after the valley), so the terrain levels them, paints the dirt and the
    /// minimap draws them like any other drive. No traffic uses them (traffic follows named routes, not every road).
    /// Positions are written out here: nothing of the hideouts is read while the map is still being made.
    /// </summary>
    public static class LivingMap
    {
        public static bool Extended { get; private set; }

        public static void Extend()
        {
            if (Extended) return;
            Extended = true;
            var R = WorldMap.Roads; var Z = WorldMap.Zones; var L = WorldMap.Locations;
            R.Add(new WorldMap.Road("Estrada da Pedreira", 4.6f, false, new Vector2(210f, -120f), new Vector2(262f, -128f), new Vector2(312f, -144f), new Vector2(332f, -150f)));
            Z.Add(new WorldMap.Zone("lc_galpao", new Vector2(346f, -154f), 22f, 14f));
            L.Add(new WorldMap.Location("lc_galpao", "Galpão da Pedreira", new Vector2(346f, -154f), 34f));

            R.Add(new WorldMap.Road("Estrada do Sítio Kessler", 4.4f, false, new Vector2(-262f, -9f), new Vector2(-276f, 40f), new Vector2(-294f, 88f), new Vector2(-302f, 106f)));
            Z.Add(new WorldMap.Zone("lc_kessler", new Vector2(-308f, 120f), 26f, 14f));
            L.Add(new WorldMap.Location("lc_kessler", "Sítio Kessler", new Vector2(-308f, 122f), 36f));

            R.Add(new WorldMap.Road("Picada do Rio", 3f, false, new Vector2(768f, 150f), new Vector2(748f, 168f), new Vector2(732f, 182f)));
            Z.Add(new WorldMap.Zone("lc_rio", new Vector2(722f, 190f), 14f, 10f));
            L.Add(new WorldMap.Location("lc_rio", "Acampamento do Rio", new Vector2(722f, 192f), 26f));

            R.Add(new WorldMap.Road("Estrada da Mata Funda", 4f, false, new Vector2(1080f, -208f), new Vector2(1050f, -226f), new Vector2(1022f, -244f), new Vector2(1008f, -252f)));
            Z.Add(new WorldMap.Zone("lc_matafunda", new Vector2(996f, -258f), 16f, 12f));
            L.Add(new WorldMap.Location("lc_matafunda", "Casa da Mata Funda", new Vector2(996f, -258f), 28f));
        }
    }
}
