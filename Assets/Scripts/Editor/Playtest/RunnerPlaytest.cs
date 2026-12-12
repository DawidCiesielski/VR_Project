using EndlessRunner.Playtest;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace EndlessRunner.EditorTools.Playtest
{
    [InitializeOnLoad]
    public static class RunnerPlaytest
    {
        private const string ActiveKey = "EndlessRunner.Playtest.Active";

        public static void Run()
        {
            EditorSceneManager.OpenScene(RunnerSceneSetup.ScenePath);
            EditorPrefs.SetBool(ActiveKey, true);
            Subscribe();
            EditorApplication.EnterPlaymode();
        }

        static RunnerPlaytest()
        {
            if (EditorPrefs.GetBool(ActiveKey, false))
                Subscribe();
        }

        private static void Subscribe()
        {
            EditorApplication.playModeStateChanged -= OnPlayModeChanged;
            EditorApplication.playModeStateChanged += OnPlayModeChanged;
        }

        private static void OnPlayModeChanged(PlayModeStateChange state)
        {
            if (state != PlayModeStateChange.EnteredPlayMode || !EditorPrefs.GetBool(ActiveKey, false))
                return;
            EditorPrefs.SetBool(ActiveKey, false);
            new GameObject("Playtest").AddComponent<PlaytestDriver>();
        }
    }
}
