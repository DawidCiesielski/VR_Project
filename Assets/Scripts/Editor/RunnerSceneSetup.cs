using System;
using System.Collections.Generic;
using System.Linq;
using EndlessRunner.Core;
using EndlessRunner.Level;
using EndlessRunner.Player;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

namespace EndlessRunner.EditorTools
{
    /// <summary>
    /// Turns a copy of SampleScene into the playable runner: the existing character gets movement and
    /// animation, Ground + walls become a recycled track, and spawner, game systems and UI are added.
    /// The original SampleScene is left untouched.
    /// </summary>
    public static class RunnerSceneSetup
    {
        public const string SourceScenePath = "Assets/Scenes/SampleScene.unity";
        public const string ScenePath = "Assets/Scenes/SampleScene_Runner.unity";

        private const int TrackSegmentCount = 5;
        private const float CapsuleRadius = 0.35f;

        public static void Create(Avatar avatar, RuntimeAnimatorController animatorController,
            IReadOnlyDictionary<ObstacleType, GameObject> obstaclePrefabs, Coin coinPrefab)
        {
            AssetDatabase.DeleteAsset(ScenePath);
            if (!AssetDatabase.CopyAsset(SourceScenePath, ScenePath))
                throw new InvalidOperationException($"Could not copy {SourceScenePath}.");

            Scene scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            Object.DestroyImmediate(FindRoot(scene, "Obstacle"));
            Object.DestroyImmediate(FindRoot(scene, "PowerUP"));

            var systems = new GameObject("GameSystems");
            var difficulty = systems.AddComponent<DifficultyController>();
            var score = systems.AddComponent<ScoreManager>();
            var gameManager = systems.AddComponent<GameManager>();

            PlayerController player = SetupPlayer(FindRoot(scene, "Player"), difficulty, avatar, animatorController);
            SetupTrack(player.transform, FindRoot(scene, "Ground"), FindRoot(scene, "Wall"), FindRoot(scene, "Wall2"));
            SetupCamera(FindRoot(scene, "Main Camera"), player.transform);

            var spawner = new GameObject("LevelSpawner").AddComponent<LevelSpawner>();
            SerializedFields.Set(spawner, "player", player);
            SerializedFields.Set(spawner, "difficulty", difficulty);
            SerializedFields.Set(spawner, "coinPrefab", coinPrefab);
            AssignObstaclePrefabs(spawner, obstaclePrefabs);

            SerializedFields.Set(score, "player", player.transform);
            SerializedFields.Set(score, "difficulty", difficulty);
            SerializedFields.Set(gameManager, "player", player);
            SerializedFields.Set(gameManager, "difficulty", difficulty);
            SerializedFields.Set(gameManager, "score", score);

            RunnerUiBuilder.Create(gameManager, score, difficulty);

            EditorSceneManager.SaveScene(scene);
            SetBuildScenes();
        }

        /// <summary>The model instance becomes a child "Model" of a new root that carries movement and collision.</summary>
        private static PlayerController SetupPlayer(GameObject model, DifficultyController difficulty, Avatar avatar,
            RuntimeAnimatorController animatorController)
        {
            Vector3 start = model.transform.position;
            var root = new GameObject("Player") { tag = "Player" };
            root.transform.position = new Vector3(0f, start.y, start.z);

            model.name = "Model";
            model.transform.SetParent(root.transform, false);
            model.transform.localPosition = Vector3.zero;
            model.transform.localRotation = Quaternion.identity;

            if (!model.TryGetComponent(out Animator animator))
                animator = model.AddComponent<Animator>();
            animator.avatar = avatar;
            animator.runtimeAnimatorController = animatorController;
            animator.applyRootMotion = false;
            animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;

            float height = MeasureHeight(model, root.transform.position.y);
            var characterController = root.AddComponent<CharacterController>();
            characterController.radius = CapsuleRadius;
            characterController.height = height;
            characterController.center = new Vector3(0f, height * 0.5f + characterController.skinWidth, 0f);
            characterController.stepOffset = 0.3f;
            characterController.slopeLimit = 55f;

            var playerAnimator = root.AddComponent<PlayerAnimator>();
            SerializedFields.Set(playerAnimator, "animator", animator);

            var player = root.AddComponent<PlayerController>();
            SerializedFields.Set(player, "difficulty", difficulty);
            SerializedFields.Set(player, "playerAnimator", playerAnimator);
            return player;
        }

        private static float MeasureHeight(GameObject model, float groundY)
        {
            Renderer[] renderers = model.GetComponentsInChildren<Renderer>();
            if (renderers.Length == 0)
                throw new InvalidOperationException("The character model has no renderers.");

            Bounds bounds = renderers[0].bounds;
            foreach (Renderer meshRenderer in renderers)
                bounds.Encapsulate(meshRenderer.bounds);
            return bounds.max.y - groundY;
        }

        /// <summary>Ground and both walls form one segment that is repeated and recycled ahead of the player.</summary>
        private static void SetupTrack(Transform player, GameObject ground, params GameObject[] walls)
        {
            float segmentLength = ground.GetComponent<Renderer>().bounds.size.z;
            var track = new GameObject("Track").transform;

            var first = new GameObject("Segment_0").transform;
            first.SetParent(track, false);
            first.position = new Vector3(0f, 0f, ground.transform.position.z);
            foreach (GameObject part in walls.Prepend(ground))
            {
                GameObjectUtility.RemoveMonoBehavioursWithMissingScript(part);
                part.transform.SetParent(first, true);
            }

            var segments = new List<Object> { first };
            for (int i = 1; i < TrackSegmentCount; i++)
            {
                Transform segment = Object.Instantiate(first, track);
                segment.name = $"Segment_{i}";
                segment.position = first.position + Vector3.forward * (segmentLength * i);
                segments.Add(segment);
            }

            var recycler = track.gameObject.AddComponent<GroundRecycler>();
            SerializedFields.Set(recycler, "player", player);
            SerializedFields.Set(recycler, "tileLength", segmentLength);
            SerializedFields.SetArray(recycler, "tiles", segments);
        }

        /// <summary>Keeps the framing chosen in SampleScene and makes the camera follow the player.</summary>
        private static void SetupCamera(GameObject cameraObject, Transform player)
        {
            var follow = cameraObject.AddComponent<CameraFollow>();
            SerializedFields.Set(follow, "target", player);
            SerializedFields.Set(follow, "offset", cameraObject.transform.position - player.position);
            SerializedFields.Set(follow, "pitch", cameraObject.transform.eulerAngles.x);
        }

        private static void AssignObstaclePrefabs(LevelSpawner spawner, IReadOnlyDictionary<ObstacleType, GameObject> prefabs) =>
            SerializedFields.Apply(spawner, "obstacles", list =>
            {
                for (int i = 0; i < list.arraySize; i++)
                {
                    SerializedProperty element = list.GetArrayElementAtIndex(i);
                    var type = (ObstacleType)element.FindPropertyRelative(nameof(ObstacleDefinition.type)).enumValueIndex;
                    element.FindPropertyRelative(nameof(ObstacleDefinition.prefab)).objectReferenceValue = prefabs[type];
                }
            });

        private static void SetBuildScenes()
        {
            // Only the playable runner scene stays in the build; SampleScene is the source template only.
            EditorBuildSettings.scenes = new[]
            {
                new EditorBuildSettingsScene(ScenePath, true)
            };
        }

        private static GameObject FindRoot(Scene scene, string name) =>
            scene.GetRootGameObjects().FirstOrDefault(root => root.name == name)
            ?? throw new InvalidOperationException($"{scene.path} has no root object named '{name}'.");
    }
}
