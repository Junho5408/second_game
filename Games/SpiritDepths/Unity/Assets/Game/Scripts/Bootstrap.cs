using SpiritDepths.Runtime.Systems;
using UnityEngine;

namespace SpiritDepths.Runtime
{
    /// <summary>
    /// Code-first entry point. Runs after the first scene loads (the build has a single empty scene),
    /// creates the camera and the persistent root object that game systems attach to, then boots the app
    /// (<see cref="GameApp.Boot"/> with <see cref="AppOptions.Default"/> — the only line P12 adds to the template).
    /// </summary>
    public static class Bootstrap
    {
        public const string RootName = "[Bootstrap]";

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Init()
        {
            if (GameObject.Find(RootName) != null) return;

            if (Camera.main == null)
            {
                var camGo = new GameObject("Main Camera");
                camGo.tag = "MainCamera";
                var cam = camGo.AddComponent<Camera>();
                cam.orthographic = true;
                cam.clearFlags = CameraClearFlags.SolidColor;
                cam.backgroundColor = new Color(0.1f, 0.1f, 0.15f);
                camGo.transform.position = new Vector3(0f, 0f, -10f);
            }

            var root = new GameObject(RootName);
            Object.DontDestroyOnLoad(root);

            GameApp.Boot(AppOptions.Default());
        }
    }
}
