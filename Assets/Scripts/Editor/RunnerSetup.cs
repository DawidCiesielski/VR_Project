using System;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace EndlessRunner.EditorTools
{
    /// <summary>
    /// One-click setup: Humanoid avatar for the character, generated clips, Animator Controller,
    /// obstacle and coin prefabs, and the runner scene built from a copy of SampleScene.
    /// Batch mode: -executeMethod EndlessRunner.EditorTools.RunnerSetup.SetupRunnerScene
    /// </summary>
    public static class RunnerSetup
    {
        public const string PlayerModelPath = "Assets/Models/Player.fbx";
        public const string AnimationFolder = "Assets/Animations";
        public const string AvatarPath = AnimationFolder + "/PlayerAvatar.asset";
        public const string ControllerPath = AnimationFolder + "/PlayerRunner.controller";
        public const float WalkSpeed = 2.5f;
        public const float RunSpeed = 8f;

        [MenuItem("Tools/Endless Runner/Setup Runner Scene")]
        public static void SetupRunnerSceneFromMenu()
        {
            bool sceneExists = AssetDatabase.LoadAssetAtPath<SceneAsset>(RunnerSceneSetup.ScenePath) != null;
            if (sceneExists && !EditorUtility.DisplayDialog("Endless Runner",
                    $"{RunnerSceneSetup.ScenePath} zostanie utworzona od nowa z kopii SampleScene. Kontynuować?", "Tak", "Anuluj"))
                return;
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
                return;

            SetupRunnerScene();
        }

        [MenuItem("Tools/Endless Runner/Audit Animations")]
        public static void LogAudit() => Debug.Log(AnimationAudit.BuildReport(AnimationAudit.Run()));

        public static void SetupRunnerScene()
        {
            var model = AssetDatabase.LoadAssetAtPath<GameObject>(PlayerModelPath)
                ?? throw new InvalidOperationException($"Missing character model {PlayerModelPath}.");
            Avatar avatar = PlayerAvatarBuilder.Build(model, AvatarPath);
            HumanoidClipBuilder.BuildAll(model, avatar, AnimationFolder);
            AssetDatabase.SaveAssets();

            AnimationAudit.Result audit = AnimationAudit.Run();
            AnimatorController controller = BuildController(audit);

            RunnerSceneSetup.Create(avatar, controller, ObstaclePrefabBuilder.BuildObstacles(), ObstaclePrefabBuilder.BuildCoin());
            AssetDatabase.SaveAssets();

            string missing = string.Join(", ", audit.MissingRoles);
            Debug.Log(AnimationAudit.BuildReport(audit)
                      + (missing.Length > 0 ? $"Missing animations: {missing}." : "All animations found.")
                      + $"\n[Endless Runner] Scene ready: {RunnerSceneSetup.ScenePath}");
        }

        private static AnimatorController BuildController(AnimationAudit.Result audit)
        {
            AssetDatabase.DeleteAsset(ControllerPath);
            return AnimatorControllerBuilder.Build(audit, ControllerPath, WalkSpeed, RunSpeed);
        }
    }
}
