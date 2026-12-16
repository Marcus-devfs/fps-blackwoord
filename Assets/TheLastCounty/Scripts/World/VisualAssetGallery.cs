using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace TheLastCounty
{
    /// <summary>
    /// Fly camera for the asset gallery. It does not boot missions, saves, weapons or vehicles.
    /// Click and hold to look. WASD moves. Shift is faster. Space rises, Ctrl descends.
    /// </summary>
    public class VisualAssetGallery : MonoBehaviour
    {
        public const string ScenePath = "Assets/TheLastCounty/Scenes/VisualAssetGallery.unity";

        float m_Yaw = 35f;
        float m_Pitch = 28f;

        void Update()
        {
            float lookX = 0f, lookY = 0f, rise = 0f;
#if ENABLE_INPUT_SYSTEM
            var mouse = Mouse.current;
            var kb = Keyboard.current;
            if (mouse != null && mouse.leftButton.isPressed)
            {
                Vector2 d = mouse.delta.ReadValue();
                lookX = d.x * 0.12f;
                lookY = d.y * 0.12f;
            }
            if (kb != null)
            {
                if (kb.spaceKey.isPressed) rise += 1f;
                if (kb.leftCtrlKey.isPressed || kb.rightCtrlKey.isPressed) rise -= 1f;
            }
#else
            if (Input.GetMouseButton(0))
            {
                lookX = Input.GetAxis("Mouse X") * 4f;
                lookY = Input.GetAxis("Mouse Y") * 4f;
            }
            if (Input.GetKey(KeyCode.Space)) rise += 1f;
            if (Input.GetKey(KeyCode.LeftControl) || Input.GetKey(KeyCode.RightControl)) rise -= 1f;
#endif
            m_Yaw += lookX;
            m_Pitch = Mathf.Clamp(m_Pitch - lookY, -80f, 80f);
            transform.rotation = Quaternion.Euler(m_Pitch, m_Yaw, 0f);

            Vector2 move = GameInput.Move;
            float speed = (GameInput.SprintHeld ? 18f : 7f) * Time.deltaTime;
            transform.position += transform.forward * (move.y * speed) + transform.right * (move.x * speed);
            transform.position += Vector3.up * (rise * speed);
        }
    }
}
