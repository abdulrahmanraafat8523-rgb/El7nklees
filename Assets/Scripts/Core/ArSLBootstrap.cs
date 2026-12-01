using UnityEngine;

namespace ArSL.Core
{
    /// <summary>
    /// Ensures the ArSLAppController boots automatically even if the user hits Play
    /// on an empty scene before running the Editor scene setup menu.
    /// </summary>
    public static class ArSLBootstrap
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void AutoBootIfMissing()
        {
#if UNITY_2023_1_OR_NEWER
            if (Object.FindFirstObjectByType<ArSLAppController>() != null)
#else
            if (Object.FindObjectOfType<ArSLAppController>() != null)
#endif
                return;

            GameObject appGo = new GameObject("ArSL_App");
            ArSLAppController controller = appGo.AddComponent<ArSLAppController>();
            controller.InitializeApp();
        }
    }
}
