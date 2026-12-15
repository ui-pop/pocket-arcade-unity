#if UNITY_EDITOR
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace PocketArcade.EditorTools
{
    /// <summary>
    /// Editor utility to configure Main.unity and Build Settings with a single menu click.
    /// </summary>
    public static class PocketArcadeSetup
    {
        [MenuItem("Tools/Pocket Arcade/Setup Main Scene & Build Settings")]
        public static void SetupMainScene()
        {
            const string scenePath = "Assets/Scenes/Main.unity";
            var scene = EditorSceneManager.OpenScene(scenePath, OpenSceneMode.Single);

            if (Camera.main == null)
            {
                GameObject camGo = new GameObject("Main Camera");
                camGo.tag = "MainCamera";
                camGo.AddComponent<Camera>();
                camGo.AddComponent<AudioListener>();
                camGo.transform.position = new Vector3(0f, 1f, -10f);
            }

#if UNITY_6000_0_OR_NEWER
            if (Object.FindFirstObjectByType<Light>() == null)
#else
            if (Object.FindObjectOfType<Light>() == null)
#endif
            {
                GameObject lightGo = new GameObject("Directional Light");
                Light l = lightGo.AddComponent<Light>();
                l.type = LightType.Directional;
                l.intensity = 1.15f;
                lightGo.transform.rotation = Quaternion.Euler(50f, -30f, 0f);
            }

            EditorSceneManager.SaveScene(scene);

            EditorBuildSettings.scenes = new[]
            {
                new EditorBuildSettingsScene(scenePath, true)
            };

            Debug.Log("[PocketArcade] Main.unity と Build Settings のセットアップが完了しました。Playボタンですぐに遊べます！");
        }
    }
}
#endif
