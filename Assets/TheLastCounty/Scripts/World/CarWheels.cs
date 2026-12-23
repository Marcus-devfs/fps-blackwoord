using System.Collections.Generic;
using UnityEngine;

namespace TheLastCounty
{
    /// <summary>
    /// Turning wheels for the cars that wear a shell from the car pack (traffic and parked town cars; never the player's
    /// truck, which has its own WheelColliders). The pack's wheels are plain meshes inside the shell, so they stood still
    /// while the car slid along its route. Each wheel is moved under two pivots built on the car's own axes, at the
    /// wheel's centre: a steering pivot (vertical axis, front wheels only) and a spin pivot (the car's sideways axis).
    /// The wheel mesh keeps its exact place and shape; only the pivots turn. Rolling follows the distance the car really
    /// covered along its nose (forward, reverse, braking, stopped); steering follows how fast the car is turning.
    /// </summary>
    public class CarWheels : MonoBehaviour
    {
        public static readonly List<CarWheels> All = new List<CarWheels>();

        class Wheel { public Transform steer, spin; public bool front; }
        readonly List<Wheel> wheels = new List<Wheel>();
        float radius = 0.34f, wheelBase = 2.7f, roll, steerAngle;
        Vector3 lastPos; float lastYaw, appliedSteer; bool primed;

        /// <summary>Degrees the wheels have rolled so far (tests).</summary>
        public float Roll => roll;
        /// <summary>Current steering angle of the front wheels, degrees (tests).</summary>
        public float Steer => steerAngle;
        public int Count => wheels.Count;
        public int FrontCount { get { int n = 0; foreach (var w in wheels) if (w.front) n++; return n; } }
        public float Radius => radius;
        /// <summary>Wheel centres in the car's own space (tests: the four make a rectangle along the nose).</summary>
        public Vector3 Centre(int i) => wheels[i].steer.localPosition;
        /// <summary>Where the tyre of a wheel touches the ground, in the world (tests: no car hangs in the air).</summary>
        public Vector3 Under(int i) => wheels[i].steer.position - transform.up * radius;

        /// <summary>Finds the wheel meshes inside the shell and hangs them on pivots under the car root.</summary>
        public static CarWheels Rig(Transform car, Transform shell) => Rig(car, shell, float.NaN, 0f);

        /// <summary>
        /// Same, for long vehicles (the rural trucks): only wheels ahead of <paramref name="frontFrom"/> (car space z) steer,
        /// and <paramref name="wheelBase"/> (front axle to the driven axles) drives the steering angle.
        /// </summary>
        public static CarWheels Rig(Transform car, Transform shell, float frontFrom, float wheelBase)
        {
            if (car == null || shell == null) return null;
            var found = new List<Transform>();
            foreach (var r in shell.GetComponentsInChildren<Renderer>(true))
                if (r.name.ToLowerInvariant().Contains("wheel")) found.Add(r.transform);
            if (found.Count < 2) return null;
            var cw = car.gameObject.GetComponent<CarWheels>() ?? car.gameObject.AddComponent<CarWheels>();
            var centres = new List<Vector3>();
            float rad = 0f;
            foreach (var w in found)
            {
                var b = w.GetComponent<Renderer>().bounds;
                Vector3 local = car.InverseTransformPoint(b.center);
                centres.Add(local);
                rad += b.extents.y;
            }
            cw.radius = Mathf.Clamp(rad / found.Count, 0.2f, 0.6f);
            float zMin = float.MaxValue, zMax = float.MinValue;
            foreach (var c in centres) { zMin = Mathf.Min(zMin, c.z); zMax = Mathf.Max(zMax, c.z); }
            cw.wheelBase = wheelBase > 0f ? wheelBase : Mathf.Max(1.5f, zMax - zMin);
            float mid = float.IsNaN(frontFrom) ? (zMin + zMax) * 0.5f : frontFrom;
            for (int i = 0; i < found.Count; i++)
            {
                var steer = new GameObject("WheelSteer").transform;
                steer.SetParent(car, false);
                steer.localPosition = centres[i];
                steer.localRotation = Quaternion.identity;
                var spin = new GameObject("WheelSpin").transform;
                spin.SetParent(steer, false);
                found[i].SetParent(spin, true);   // same place, same shape: only the pivots move
                cw.wheels.Add(new Wheel { steer = steer, spin = spin, front = centres[i].z > mid });
            }
            cw.primed = false;
            return cw;
        }

        void OnEnable() { All.Add(this); primed = false; }
        void OnDisable() { All.Remove(this); }

        void LateUpdate()
        {
            float dt = Time.deltaTime;
            Vector3 pos = transform.position;
            float yaw = transform.eulerAngles.y;
            if (!primed || dt <= 0f) { lastPos = pos; lastYaw = yaw; primed = true; return; }
            Vector3 move = pos - lastPos;
            float along = Vector3.Dot(move, transform.forward);
            // a jump (the route wrapped around out of sight, a teleport) is not a roll
            // (traffic updated every few frames on a slow machine moves up to ~20 m at once: still a roll)
            if (move.sqrMagnitude > 900f) along = 0f;
            float speed = along / dt;
            float yawRate = Mathf.DeltaAngle(lastYaw, yaw) * Mathf.Deg2Rad / dt;
            lastPos = pos; lastYaw = yaw;

            roll = Mathf.Repeat(roll + along / radius * Mathf.Rad2Deg, 360f);
            // bicycle model: the front wheels point where the car is turning (none when stopped or crawling)
            float want = Mathf.Abs(speed) > 0.5f ? Mathf.Atan(wheelBase * yawRate / speed) * Mathf.Rad2Deg : steerAngle;
            want = Mathf.Clamp(want, -35f, 35f);
            steerAngle = Mathf.MoveTowards(steerAngle, want, 120f * dt);
            if (Mathf.Abs(along) < 1e-5f && Mathf.Abs(steerAngle - appliedSteer) < 0.01f) return;   // parked: nothing to turn
            appliedSteer = steerAngle;
            var spinRot = Quaternion.Euler(roll, 0f, 0f);
            var steerRot = Quaternion.Euler(0f, steerAngle, 0f);
            foreach (var w in wheels)
            {
                if (w.steer == null) continue;
                w.steer.localRotation = w.front ? steerRot : Quaternion.identity;
                w.spin.localRotation = spinRot;
            }
        }
    }
}
