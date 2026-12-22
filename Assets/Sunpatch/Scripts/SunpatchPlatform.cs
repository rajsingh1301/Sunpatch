using UnityEngine;
#if UNITY_ANDROID && !UNITY_EDITOR
using Unity.XR.PXR;
#endif

namespace Sunpatch
{
    /// <summary>
    /// The PICO-specific calls, kept in one place: video passthrough so the window and
    /// sunlight sit on top of the real room, and controller haptics.
    /// They only run in the Android build; in the Unity Editor they do nothing.
    /// </summary>
    public static class SunpatchPlatform
    {
        /// <summary>PICO's manager component lives on the XR rig, as in PICO's own samples.</summary>
        public static void AttachManager(GameObject rig)
        {
#if UNITY_ANDROID && !UNITY_EDITOR
            if (rig.GetComponent<PXR_Manager>() == null) rig.AddComponent<PXR_Manager>();
#endif
        }

        public static void EnablePassthrough(bool on)
        {
#if UNITY_ANDROID && !UNITY_EDITOR
            PXR_Manager.EnableVideoSeeThrough = on;
#endif
        }

        public static void Haptic(bool right, float amplitude, int milliseconds)
        {
#if UNITY_ANDROID && !UNITY_EDITOR
            PXR_Input.SendHapticImpulse(
                right ? PXR_Input.VibrateType.RightController : PXR_Input.VibrateType.LeftController,
                Mathf.Clamp01(amplitude), Mathf.Clamp(milliseconds, 0, 65535), 150);
#endif
        }
    }
}
