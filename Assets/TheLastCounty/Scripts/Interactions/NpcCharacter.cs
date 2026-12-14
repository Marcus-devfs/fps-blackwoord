using System;
using UnityEngine;

namespace TheLastCounty
{
    /// <summary>Friendly NPC: procedural body, idle animation, faces the player while talking.</summary>
    public class NpcCharacter : MonoBehaviour
    {
        public string npcName;
        public EnemyRig rig;
        public NpcTalk talk;
        Transform lookTarget;
        float lookT;
        float yaw, targetYaw;
        bool crouched;
        Vector3 moveTarget; bool moving; Action onArrive;

        public static NpcCharacter Create(Transform parent, Vector3 pos, float yaw, string name, Color shirt, Color pants, Color skin, bool hat, bool female, float scale = 1f)
        {
            var go = new GameObject("NPC_" + name);
            go.transform.SetParent(parent, true);
            go.transform.position = pos;
            go.transform.rotation = Quaternion.Euler(0, yaw, 0);
            go.transform.localScale = Vector3.one * scale;
            var n = go.AddComponent<NpcCharacter>();
            n.npcName = name;
            n.rig = EnemyBodies.BuildCivilian(go.transform, shirt, pants, skin, hat, female);
            EnemyBodies.DisableShadowsOnSmallParts(go.transform);
            n.talk = go.AddComponent<NpcTalk>();
            n.talk.npcName = name;
            n.yaw = n.targetYaw = yaw;
            return n;
        }

        public void SetLines(Func<DialogueLine[]> lines, Action onFinished = null)
        {
            talk.lines = lines;
            talk.onFinished = onFinished;
        }

        public void LookAt(Transform t) { lookTarget = t; lookT = 6f; }

        public void SetCrouched(bool c)
        {
            crouched = c;
        }

        public void Teleport(Vector3 pos, float newYaw)
        {
            moving = false;
            transform.position = pos;
            yaw = targetYaw = newYaw;
            transform.rotation = Quaternion.Euler(0, yaw, 0);
        }

        /// <summary>Simple straight-line walk (used for short scripted moves).</summary>
        public void WalkTo(Vector3 pos, Action arrive = null) { moveTarget = pos; moving = true; onArrive = arrive; }

        void Update()
        {
            float dt = Time.deltaTime;
            float speed = 0f;
            if (moving)
            {
                Vector3 d = moveTarget - transform.position; d.y = 0f;
                if (d.magnitude < 0.3f) { moving = false; onArrive?.Invoke(); }
                else
                {
                    Vector3 step = d.normalized * Mathf.Min(d.magnitude, 2.6f * dt);
                    Vector3 np = transform.position + step;
                    np.y = WorldMap.GroundHeight(np.x, np.z);
                    if (Physics.Raycast(np + Vector3.up * 1.5f, Vector3.down, out var hit, 3f, ~((1 << Layers.Player) | (1 << Layers.Viewmodel)), QueryTriggerInteraction.Ignore))
                        np.y = hit.point.y;
                    transform.position = np;
                    targetYaw = Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg;
                    speed = 0.55f;
                }
            }
            if (lookT > 0f && lookTarget != null)
            {
                lookT -= dt;
                Vector3 d = lookTarget.position - transform.position;
                targetYaw = Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg;
                if (crouched && lookT < 5.5f) SetCrouched(false);
            }
            yaw = Mathf.MoveTowardsAngle(yaw, targetYaw, 240f * dt);
            transform.rotation = Quaternion.Euler(0, yaw, 0);
            if (rig != null)
            {
                rig.Animate(speed, 0f, dt);
                if (crouched && rig.visual != null) rig.visual.localPosition += new Vector3(0, -0.42f, 0);
            }
        }
    }
}
