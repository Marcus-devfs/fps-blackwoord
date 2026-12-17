using UnityEngine;

namespace TheLastCounty
{
    /// <summary>Amber warning lamp of the slope works: blinks once a second (the light is culled with the night lamps).</summary>
    public class WorksBeacon : MonoBehaviour
    {
        public Renderer glow; public float phase;
        Light l;
        void Awake() { l = GetComponent<Light>(); }
        void Update()
        {
            bool on = Mathf.Repeat(Time.time + phase, 1f) < 0.5f;
            if (glow != null && glow.enabled != on) glow.enabled = on;
            if (l != null) l.intensity = on ? 14f : 0f;
        }
    }
}
