using UnityEngine;

namespace TheLastCounty
{
    /// <summary>
    /// The heavy vehicles of the rural roads (built from primitives, like the Q-17 box truck): a semi-trailer truck,
    /// a box truck and a utility van. Each wheel is its own renderer named "...Wheel", so <see cref="CarWheels"/> rigs
    /// them on steering and spin pivots exactly as it does for the car pack (front axle steers, every wheel rolls).
    /// Front is +Z, the ground is y = 0. "FrontAnchor" and "RearAnchor" mark where the lamps go.
    /// </summary>
    public static class RuralVehicles
    {
        public enum Kind { Semi, BoxTruck, Van }

        public static float Length(Kind k) => k == Kind.Semi ? 16.4f : k == Kind.BoxTruck ? 7.8f : 5.3f;

        static Material cab, trailer;

        public static GameObject Build(Transform parent, Vector3 pos, float yaw, Kind kind, Material paint, bool rigWheels)
        {
            if (cab == null) cab = Mats.Named("truck_cab") ?? Mats.Register("truck_cab", Mats.Lit(new Color(0.75f, 0.74f, 0.72f), null, 0.55f, 0.35f));
            if (trailer == null) trailer = Mats.Named("truck_trailer") ?? Mats.Register("truck_trailer", Mats.Lit(new Color(0.86f, 0.86f, 0.84f), null, 0.3f, 0.2f));
            string name = kind == Kind.Semi ? "Truck" : kind == Kind.BoxTruck ? "BoxTruck" : "Van";
            var k = new Kit(name, parent, pos, yaw);
            k.surface = Surface.Metal;
            paint = paint != null ? paint : cab;
            float frontFrom, wheelBase, front, rear;
            switch (kind)
            {
                case Kind.Semi:
                {
                    // tractor unit
                    k.Box(paint, new Vector3(0, 2.15f, 6.2f), new Vector3(2.5f, 2.3f, 2.2f), false);
                    k.Box(paint, new Vector3(0, 1.45f, 7.75f), new Vector3(2.4f, 1.3f, 1.1f), false);
                    k.Box(WM.Chrome, new Vector3(0, 1.4f, 8.33f), new Vector3(1.7f, 0.9f, 0.06f), false);
                    k.Box(WM.Glass, new Vector3(0, 2.75f, 7.32f), new Vector3(2.2f, 0.85f, 0.04f), false, 0f, -8f);
                    k.Box(WM.Black, new Vector3(0, 0.75f, 4.2f), new Vector3(1.2f, 0.35f, 7.2f), false);   // chassis
                    k.Box(WM.Chrome, new Vector3(-1.05f, 0.95f, 5.0f), new Vector3(0.5f, 0.55f, 1.4f), false);   // fuel tank
                    k.mb.Cylinder(WM.Chrome, new Vector3(1.1f, 1.1f, 5.05f), 3.4f, 0.09f, 0.09f, 8, true);   // exhaust stack
                    // trailer
                    k.Box(trailer, new Vector3(0, 2.75f, -1.4f), new Vector3(2.6f, 2.9f, 12.6f), false);
                    k.Box(WM.Black, new Vector3(0, 1.15f, -1.4f), new Vector3(2.4f, 0.3f, 12.6f), false);
                    k.Box(WM.Tail, new Vector3(0.95f, 1.05f, -7.72f), new Vector3(0.3f, 0.15f, 0.04f), false);
                    k.Box(WM.Tail, new Vector3(-0.95f, 1.05f, -7.72f), new Vector3(0.3f, 0.15f, 0.04f), false);
                    k.Collider(new Vector3(0, 1.7f, 6.6f), new Vector3(2.5f, 3.2f, 3.6f), Quaternion.identity, Surface.Metal);
                    k.Collider(new Vector3(0, 2.4f, -1.4f), new Vector3(2.6f, 3.6f, 12.6f), Quaternion.identity, Surface.Metal);
                    foreach (float z in new[] { 7.0f }) Wheels(k, z, 1.05f, 0.52f, false);
                    foreach (float z in new[] { 3.3f, 2.0f }) Wheels(k, z, 1.0f, 0.52f, true);
                    foreach (float z in new[] { -5.0f, -6.3f }) Wheels(k, z, 1.0f, 0.52f, true);
                    frontFrom = 5f; wheelBase = 4.4f; front = 8.4f; rear = -7.75f;
                    break;
                }
                case Kind.BoxTruck:
                {
                    k.Box(paint, new Vector3(0, 1.75f, 2.9f), new Vector3(2.3f, 1.9f, 1.9f), false);
                    k.Box(paint, new Vector3(0, 1.2f, 4.1f), new Vector3(2.2f, 0.9f, 0.7f), false);
                    k.Box(WM.Glass, new Vector3(0, 2.25f, 3.86f), new Vector3(2f, 0.7f, 0.04f), false);
                    k.Box(trailer, new Vector3(0, 2.25f, -1.2f), new Vector3(2.5f, 2.6f, 5.6f), false);
                    k.Box(WM.Black, new Vector3(0, 0.75f, 0.4f), new Vector3(1.4f, 0.3f, 7.4f), false);
                    k.Box(WM.Tail, new Vector3(0.95f, 1.0f, -4.02f), new Vector3(0.25f, 0.15f, 0.04f), false);
                    k.Box(WM.Tail, new Vector3(-0.95f, 1.0f, -4.02f), new Vector3(0.25f, 0.15f, 0.04f), false);
                    k.Collider(new Vector3(0, 1.6f, 0.2f), new Vector3(2.5f, 3.2f, 8f), Quaternion.identity, Surface.Metal);
                    Wheels(k, 2.9f, 1.0f, 0.46f, false);
                    Wheels(k, -2.4f, 1.0f, 0.46f, true);
                    frontFrom = 0.5f; wheelBase = 5.3f; front = 4.45f; rear = -4.05f;
                    break;
                }
                default:
                {
                    k.Box(paint, new Vector3(0, 1.35f, -0.4f), new Vector3(2.0f, 1.9f, 4.0f), false);
                    k.Box(paint, new Vector3(0, 0.95f, 2.15f), new Vector3(1.95f, 0.9f, 1.1f), false);
                    k.Box(WM.Glass, new Vector3(0, 1.75f, 1.62f), new Vector3(1.8f, 0.6f, 0.04f), false, 0f, -25f);
                    k.Box(WM.Black, new Vector3(0, 0.5f, 2.72f), new Vector3(1.9f, 0.25f, 0.1f), false);
                    k.Box(WM.Tail, new Vector3(0.85f, 1.1f, -2.42f), new Vector3(0.18f, 0.3f, 0.04f), false);
                    k.Box(WM.Tail, new Vector3(-0.85f, 1.1f, -2.42f), new Vector3(0.18f, 0.3f, 0.04f), false);
                    k.Collider(new Vector3(0, 1.2f, 0f), new Vector3(2f, 2.2f, 5.2f), Quaternion.identity, Surface.Metal);
                    Wheels(k, 1.75f, 0.88f, 0.36f, false);
                    Wheels(k, -1.55f, 0.88f, 0.36f, false);
                    frontFrom = 0f; wheelBase = 3.3f; front = 2.75f; rear = -2.45f;
                    break;
                }
            }
            k.Finish();
            // lamps: headlights (white) and the hooks the traffic hangs its lights on
            foreach (float sx in new[] { -1f, 1f })
                Prim.Part(k.root, PrimitiveType.Cube, new Vector3(sx * 0.8f, kind == Kind.Van ? 0.95f : 1.25f, front + 0.02f), new Vector3(0.28f, 0.2f, 0.04f), WM.Headlight, null, "HeadGlass", false);
            var fa = new GameObject("FrontAnchor").transform; fa.SetParent(k.root, false); fa.localPosition = new Vector3(0f, kind == Kind.Van ? 0.95f : 1.25f, front + 0.2f);
            var ra = new GameObject("RearAnchor").transform; ra.SetParent(k.root, false); ra.localPosition = new Vector3(0f, 1.05f, rear - 0.1f);
            if (rigWheels) CarWheels.Rig(k.root, k.root, frontFrom, wheelBase);
            return k.root.gameObject;
        }

        static void Wheels(Kit k, float z, float halfTrack, float r, bool dual)
        {
            foreach (float s in new[] { -1f, 1f })
            {
                float w = dual ? 0.55f : 0.32f;
                var go = Prim.Part(k.root, PrimitiveType.Cylinder, new Vector3(s * halfTrack, r, z), new Vector3(r * 2f, w * 0.5f, r * 2f), WM.Tire, Quaternion.Euler(0f, 0f, 90f), "TruckWheel");
                // hub cap so the roll is visible
                Prim.Part(go.transform, PrimitiveType.Cube, new Vector3(0f, s * 1.02f, 0f), new Vector3(0.5f, 0.04f, 0.12f), WM.Chrome, null, "hub", false);
            }
        }
    }
}
