using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace TheLastCounty
{
    /// <summary>
    /// Input abstraction that works with both the new Input System package and the
    /// legacy Input Manager (whichever backend is enabled in Player Settings).
    /// </summary>
    public static class GameInput
    {
        public static float MouseSensitivity = 1f;
        public static bool InvertY = false;
        public static bool BlockGameplay;
        /// <summary>Smoke test: overrides the movement keys.</summary>
        public static Vector2? DebugMove;
        /// <summary>Lab: holds Shift.</summary>
        public static bool DebugSprint;
        /// <summary>Trailer: holds the right button; presses the left one once (cleared after a frame by whoever set it).</summary>
        public static bool DebugAim, DebugFire;

#if ENABLE_INPUT_SYSTEM
        static bool K(Key k) { var kb = Keyboard.current; return kb != null && kb[k].isPressed; }
        static bool KD(Key k) { var kb = Keyboard.current; return kb != null && kb[k].wasPressedThisFrame; }
        static bool KU(Key k) { var kb = Keyboard.current; return kb != null && kb[k].wasReleasedThisFrame; }

        public static Vector2 Move
        {
            get
            {
                if (DebugMove.HasValue) return DebugMove.Value;
                float x = (K(Key.D) || K(Key.RightArrow) ? 1f : 0f) - (K(Key.A) || K(Key.LeftArrow) ? 1f : 0f);
                float y = (K(Key.W) || K(Key.UpArrow) ? 1f : 0f) - (K(Key.S) || K(Key.DownArrow) ? 1f : 0f);
                var v = new Vector2(x, y);
                return v.sqrMagnitude > 1f ? v.normalized : v;
            }
        }

        public static Vector2 LookDelta
        {
            get
            {
                var m = Mouse.current;
                if (m == null) return Vector2.zero;
                Vector2 d = m.delta.ReadValue() * 0.08f;
                if (InvertY) d.y = -d.y;
                return d * MouseSensitivity;
            }
        }

        public static bool SprintHeld => DebugSprint || K(Key.LeftShift) || K(Key.RightShift);
        public static bool CrouchPressed => KD(Key.LeftCtrl) || KD(Key.C) || KD(Key.RightCtrl);
        public static bool CrouchHeld => K(Key.LeftCtrl) || K(Key.C) || K(Key.RightCtrl);
        public static bool JumpPressed => KD(Key.Space);
        public static bool InteractPressed => KD(Key.E);
        public static bool FlashlightPressed => KD(Key.F);
        public static bool ReloadPressed => KD(Key.R);
        public static bool MeleePressed => KD(Key.V);
        public static bool PausePressed => KD(Key.Escape) || KD(Key.P);
        public static bool FpsPressed => KD(Key.F3);
        public static bool MapPressed => KD(Key.M);
        public static bool PageNextPressed => KD(Key.RightArrow) || KD(Key.D);
        public static bool PagePrevPressed => KD(Key.LeftArrow) || KD(Key.A);
        public static bool InventoryPressed => KD(Key.Tab) || KD(Key.I);
        public static bool MedkitPressed => KD(Key.H);
        public static bool EatPressed => KD(Key.G);
        public static bool SleepPressed => KD(Key.Z);
        public static bool HolsterPressed => KD(Key.Q);
        public static bool PartnerPressed => KD(Key.T);
        public static bool HorsePressed => KD(Key.B);
        public static bool ViewPressed => KD(Key.X);
        /// <summary>1-based weapon slot pressed this frame (1..3), 0 if none.</summary>
        public static int MenuTabPressed => KD(Key.Digit1) ? 1 : KD(Key.Digit2) ? 2 : KD(Key.Digit3) ? 3 : KD(Key.Digit4) ? 4 : KD(Key.Digit5) ? 5 : KD(Key.Digit6) ? 6 : 0;
        public static int WeaponSlotPressed => KD(Key.Digit1) ? 1 : KD(Key.Digit2) ? 2 : KD(Key.Digit3) ? 3 : 0;
        public static int WeaponScroll { get { var m = Mouse.current; if (m == null) return 0; float y = m.scroll.ReadValue().y; return y > 0.1f ? 1 : y < -0.1f ? -1 : 0; } }
        public static bool HandbrakeHeld => K(Key.Space);
        public static bool SubmitPressed => KD(Key.Enter) || KD(Key.Space) || KD(Key.E) || KD(Key.NumpadEnter);
        public static bool FirePressed { get { if (DebugFire) return true; var m = Mouse.current; return m != null && m.leftButton.wasPressedThisFrame; } }
        public static bool FireHeld { get { var m = Mouse.current; return m != null && m.leftButton.isPressed; } }
        public static bool AimHeld { get { if (DebugAim) return true; var m = Mouse.current; return m != null && m.rightButton.isPressed; } }
        public static Vector2 MousePosition { get { var m = Mouse.current; return m != null ? m.position.ReadValue() : Vector2.zero; } }
        public static bool AnyKeyPressed
        {
            get
            {
                var kb = Keyboard.current; var m = Mouse.current;
                return (kb != null && kb.anyKey.wasPressedThisFrame) || (m != null && m.leftButton.wasPressedThisFrame);
            }
        }
#else
        static bool K(KeyCode k) => Input.GetKey(k);
        static bool KD(KeyCode k) => Input.GetKeyDown(k);

        public static Vector2 Move
        {
            get
            {
                if (DebugMove.HasValue) return DebugMove.Value;
                float x = (K(KeyCode.D) || K(KeyCode.RightArrow) ? 1f : 0f) - (K(KeyCode.A) || K(KeyCode.LeftArrow) ? 1f : 0f);
                float y = (K(KeyCode.W) || K(KeyCode.UpArrow) ? 1f : 0f) - (K(KeyCode.S) || K(KeyCode.DownArrow) ? 1f : 0f);
                var v = new Vector2(x, y);
                return v.sqrMagnitude > 1f ? v.normalized : v;
            }
        }

        public static Vector2 LookDelta
        {
            get
            {
                Vector2 d = new Vector2(Input.GetAxisRaw("Mouse X"), Input.GetAxisRaw("Mouse Y")) * 0.8f;
                if (InvertY) d.y = -d.y;
                return d * MouseSensitivity;
            }
        }

        public static bool SprintHeld => DebugSprint || K(KeyCode.LeftShift) || K(KeyCode.RightShift);
        public static bool CrouchPressed => KD(KeyCode.LeftControl) || KD(KeyCode.C) || KD(KeyCode.RightControl);
        public static bool CrouchHeld => K(KeyCode.LeftControl) || K(KeyCode.C) || K(KeyCode.RightControl);
        public static bool JumpPressed => KD(KeyCode.Space);
        public static bool InteractPressed => KD(KeyCode.E);
        public static bool FlashlightPressed => KD(KeyCode.F);
        public static bool ReloadPressed => KD(KeyCode.R);
        public static bool MeleePressed => KD(KeyCode.V);
        public static bool PausePressed => KD(KeyCode.Escape) || KD(KeyCode.P);
        public static bool FpsPressed => KD(KeyCode.F3);
        public static bool MapPressed => KD(KeyCode.M);
        public static bool PageNextPressed => KD(KeyCode.RightArrow) || KD(KeyCode.D);
        public static bool PagePrevPressed => KD(KeyCode.LeftArrow) || KD(KeyCode.A);
        public static bool InventoryPressed => KD(KeyCode.Tab) || KD(KeyCode.I);
        public static bool MedkitPressed => KD(KeyCode.H);
        public static bool EatPressed => KD(KeyCode.G);
        public static bool SleepPressed => KD(KeyCode.Z);
        public static bool HolsterPressed => KD(KeyCode.Q);
        public static bool PartnerPressed => KD(KeyCode.T);
        public static bool HorsePressed => KD(KeyCode.B);
        public static bool ViewPressed => KD(KeyCode.X);
        public static int MenuTabPressed => KD(KeyCode.Alpha1) ? 1 : KD(KeyCode.Alpha2) ? 2 : KD(KeyCode.Alpha3) ? 3 : KD(KeyCode.Alpha4) ? 4 : KD(KeyCode.Alpha5) ? 5 : KD(KeyCode.Alpha6) ? 6 : 0;
        public static int WeaponSlotPressed => KD(KeyCode.Alpha1) ? 1 : KD(KeyCode.Alpha2) ? 2 : KD(KeyCode.Alpha3) ? 3 : 0;
        public static int WeaponScroll { get { float y = Input.mouseScrollDelta.y; return y > 0.1f ? 1 : y < -0.1f ? -1 : 0; } }
        public static bool HandbrakeHeld => K(KeyCode.Space);
        public static bool SubmitPressed => KD(KeyCode.Return) || KD(KeyCode.Space) || KD(KeyCode.E) || KD(KeyCode.KeypadEnter);
        public static bool FirePressed => DebugFire || Input.GetMouseButtonDown(0);
        public static bool FireHeld => Input.GetMouseButton(0);
        public static bool AimHeld => DebugAim || Input.GetMouseButton(1);
        public static Vector2 MousePosition => Input.mousePosition;
        public static bool AnyKeyPressed => Input.anyKeyDown;
#endif
    }
}
