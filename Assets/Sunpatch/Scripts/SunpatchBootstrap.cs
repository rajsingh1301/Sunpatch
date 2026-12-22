using UnityEngine;

namespace Sunpatch
{
    /// <summary>
    /// Starts Sunpatch in whatever scene loads first, so the project runs without
    /// hand-built scene files. Add a SunpatchApp yourself to opt out of this.
    /// </summary>
    public static class SunpatchBootstrap
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Boot()
        {
            if (Object.FindObjectOfType<SunpatchApp>() != null) return;
            foreach (var cam in Object.FindObjectsOfType<Camera>())
            {
                // Our rig brings its own head camera.
                cam.gameObject.SetActive(false);
            }
            new GameObject("Sunpatch").AddComponent<SunpatchApp>();
        }
    }
}
