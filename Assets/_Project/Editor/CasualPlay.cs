using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace ChibiRealms.Editor
{
    internal static class CasualPlay
    {
        private const string ScenePath = "Assets/_Project/Scenes/Casual.unity";
        private const string Menu = "Chibi Realms/Play Casual";

        [MenuItem(Menu, true)]
        private static bool CanPlay() => !EditorApplication.isPlayingOrWillChangePlaymode;

        [MenuItem(Menu)]
        public static void Play()
        {
            if (AssetDatabase.LoadAssetAtPath<SceneAsset>(ScenePath) == null)
            {
                Debug.LogError("Missing game scene: " + ScenePath);
                return;
            }
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            EditorSceneManager.OpenScene(ScenePath);
            EditorApplication.isPlaying = true;
        }
    }
}
