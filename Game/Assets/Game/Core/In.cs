using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;

namespace MLS
{
    /// <summary>Mouse and keyboard, in one place.</summary>
    public static class In
    {
        public static bool Off; static Mouse M => Off ? null : Mouse.current; static Keyboard K => Off ? null : Keyboard.current;
        public static Vector2 Pos => Off ? new Vector2(-60, -60) : M != null ? M.position.ReadValue() : new Vector2(Screen.width / 2f, Screen.height / 2f); public static Vector2 Delta => M != null ? M.delta.ReadValue() : Vector2.zero; public static float Scroll => M == null ? 0 : Mathf.Clamp(M.scroll.ReadValue().y / (Mathf.Abs(M.scroll.ReadValue().y) > 10 ? 120f : 1f), -3, 3);
        static ButtonControl B(int b) => M == null ? null : b == 0 ? M.leftButton : b == 1 ? M.rightButton : M.middleButton;
        public static bool Down(int b) => B(b)?.wasPressedThisFrame ?? false; public static bool Up(int b) => B(b)?.wasReleasedThisFrame ?? false; public static bool Held(int b) => B(b)?.isPressed ?? false;
        public static bool Key(Key k) => K != null && !Typing && K[k].wasPressedThisFrame; public static bool Hold(Key k) => K != null && !Typing && K[k].isPressed; public static bool RawKey(Key k) => K != null && K[k].wasPressedThisFrame;
        public static bool Shift => K != null && K.shiftKey.isPressed; public static bool Ctrl => K != null && K.ctrlKey.isPressed; public static bool Alt => K != null && K.altKey.isPressed;
        public static bool OverUi => EventSystem.current != null && EventSystem.current.IsPointerOverGameObject();
        public static bool Typing { get { var g = EventSystem.current != null ? EventSystem.current.currentSelectedGameObject : null; return g != null && g.TryGetComponent<UnityEngine.UI.InputField>(out var f) && f.isFocused; } }
    }

    /// <summary>Camera that circles a point. Used on the ground (from above) and in space.</summary>
    public class Rig
    {
        public Vector3 at, wantAt; public float yaw, pitch, dist, wantYaw, wantPitch, wantDist, min = 10, max = 200, lowPitch = -80, highPitch = 80; public float smooth = 9; Vector2 pressed; public float dragged;
        public void Set(Vector3 p, float y, float pi, float d) { at = wantAt = p; yaw = wantYaw = y; pitch = wantPitch = pi; dist = wantDist = d; }
        /// <summary>Right button turns, wheel zooms.</summary>
        public void Orbit(bool allow)
        {
            if (In.Down(1)) { pressed = In.Pos; dragged = 0; } if (In.Held(1)) { dragged = Mathf.Max(dragged, (In.Pos - pressed).magnitude); if (dragged > 6) { wantYaw += In.Delta.x * 0.22f; wantPitch = Mathf.Clamp(wantPitch - In.Delta.y * 0.18f, lowPitch, highPitch); } } if (allow && In.Scroll != 0) wantDist = Mathf.Clamp(wantDist * Mathf.Pow(0.86f, In.Scroll), min, max);
        }
        public void Apply(float dt) { float k = 1 - Mathf.Exp(-smooth * dt); at = Vector3.Lerp(at, wantAt, k); yaw = Mathf.LerpAngle(yaw, wantYaw, k); pitch = Mathf.Lerp(pitch, wantPitch, k); dist = Mathf.Lerp(dist, wantDist, k); var q = Quaternion.Euler(pitch, yaw, 0); Look.Cam.transform.SetPositionAndRotation(at - q * Vector3.forward * dist, q); }
    }
}
