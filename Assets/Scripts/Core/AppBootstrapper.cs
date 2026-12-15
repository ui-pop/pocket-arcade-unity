using UnityEngine;
using UnityEngine.EventSystems;

namespace PocketArcade.Core
{
    /// <summary>
    /// Automatically initializes Pocket Arcade as soon as Play mode starts in any scene.
    /// </summary>
    public static class AppBootstrapper
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Bootstrap()
        {
            Application.targetFrameRate = 60;

            if (Object.FindObjectOfType<EventSystem>() == null)
            {
                GameObject esGo = new GameObject("EventSystem");
                esGo.AddComponent<EventSystem>();
                esGo.AddComponent<StandaloneInputModule>();
                Object.DontDestroyOnLoad(esGo);
            }

            if (ProceduralAudio.Instance == null)
            {
                GameObject audioGo = new GameObject("ProceduralAudio");
                audioGo.AddComponent<ProceduralAudio>();
                Object.DontDestroyOnLoad(audioGo);
            }

            if (GameManager.Instance == null)
            {
                GameObject gmGo = new GameObject("PocketArcadeManager");
                gmGo.AddComponent<GameManager>();
            }
        }
    }
}
