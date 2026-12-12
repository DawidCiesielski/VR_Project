using System;
using System.Collections.Generic;
using EndlessRunner.Level;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

namespace EndlessRunner.EditorTools
{
    /// <summary>
    /// Creates the obstacle prefabs (pivot at the bottom-centre, sizes from <see cref="ObstacleDefinition.CreateDefaults"/>)
    /// and the collectible coin as a variant of the PowerUP prefab. Colour tells the player what to do:
    /// orange = jump, blue = slide, red = change lane.
    /// </summary>
    public static class ObstaclePrefabBuilder
    {
        public const string ObstacleFolder = "Assets/PreFabs/Obstacles";
        public const string CoinPath = "Assets/PreFabs/Coin.prefab";
        private const string PowerUpPath = "Assets/PreFabs/PowerUP.prefab";
        private const string BaseMaterialPath = "Assets/Materials/Obstacle.mat";
        private const float EmissionStrength = 0.5f;
        private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
        private static readonly int EmissionColorId = Shader.PropertyToID("_EmissionColor");

        private static readonly Dictionary<AvoidMethod, (string Name, Color Color)> Looks = new Dictionary<AvoidMethod, (string, Color)>
        {
            { AvoidMethod.Jump, ("ObstacleJump", new Color(0.95f, 0.55f, 0.15f)) },
            { AvoidMethod.Slide, ("ObstacleSlide", new Color(0.2f, 0.6f, 0.95f)) },
            { AvoidMethod.Dodge, ("ObstacleDodge", new Color(0.85f, 0.2f, 0.25f)) }
        };

        public static Dictionary<ObstacleType, GameObject> BuildObstacles()
        {
            var baseMaterial = AssetDatabase.LoadAssetAtPath<Material>(BaseMaterialPath)
                ?? throw new InvalidOperationException($"Missing {BaseMaterialPath}.");

            var materials = new Dictionary<AvoidMethod, Material>();
            foreach (KeyValuePair<AvoidMethod, (string Name, Color Color)> look in Looks)
                materials[look.Key] = CreateMaterial(baseMaterial, look.Value.Name, look.Value.Color);

            Material fence = CreateMaterial(baseMaterial, "ObstacleFence", new Color(0.55f, 0.36f, 0.18f));
            Material ball = CreateMaterial(baseMaterial, "ObstacleBall", new Color(0.95f, 0.78f, 0.1f));
            Material stripe = CreateMaterial(baseMaterial, "ObstacleBallStripe", new Color(0.15f, 0.15f, 0.15f));

            var prefabs = new Dictionary<ObstacleType, GameObject>();
            foreach (ObstacleDefinition definition in ObstacleDefinition.CreateDefaults())
            {
                Material material = definition.type switch
                {
                    ObstacleType.Fence => fence,
                    ObstacleType.RollingBall => ball,
                    _ => materials[PrimaryAction(definition)]
                };
                prefabs[definition.type] = BuildObstacle(definition, material, stripe);
            }
            return prefabs;
        }

        public static Coin BuildCoin()
        {
            var powerUp = AssetDatabase.LoadAssetAtPath<GameObject>(PowerUpPath)
                ?? throw new InvalidOperationException($"Missing {PowerUpPath}.");

            var instance = (GameObject)PrefabUtility.InstantiatePrefab(powerUp);
            try
            {
                instance.name = "Coin";
                instance.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);

                if (!instance.TryGetComponent(out Collider trigger))
                    trigger = instance.AddComponent<SphereCollider>();
                trigger.isTrigger = true;

                if (instance.TryGetComponent(out Rigidbody body))
                {
                    body.isKinematic = true;
                    body.useGravity = false;
                }

                if (!instance.TryGetComponent(out Coin _))
                    instance.AddComponent<Coin>();

                PrefabUtility.SaveAsPrefabAsset(instance, CoinPath);
            }
            finally
            {
                Object.DestroyImmediate(instance);
            }

            // Saving reimports the variant, which invalidates components taken from the returned object.
            return AssetDatabase.LoadAssetAtPath<Coin>(CoinPath);
        }

        private static AvoidMethod PrimaryAction(ObstacleDefinition definition)
        {
            if ((definition.avoidBy & AvoidMethod.Slide) != 0)
                return AvoidMethod.Slide;
            return (definition.avoidBy & AvoidMethod.Jump) != 0 ? AvoidMethod.Jump : AvoidMethod.Dodge;
        }

        private static Material CreateMaterial(Material baseMaterial, string name, Color color)
        {
            var material = new Material(baseMaterial);
            material.SetColor(BaseColorId, color);
            material.SetColor(EmissionColorId, color * EmissionStrength);
            return EditorAssetUtility.CreateOrReplace(material, $"Assets/Materials/{name}.mat");
        }

        /// <summary>
        /// Placeholder shapes. Overhead obstacles are a beam on posts, with a gap wide enough to slide through.
        /// </summary>
        private static GameObject BuildObstacle(ObstacleDefinition definition, Material material, Material stripe)
        {
            string path = $"{ObstacleFolder}/{definition.type}.prefab";
            var root = new GameObject(definition.type.ToString());
            try
            {
                root.AddComponent<Obstacle>();
                switch (definition.type)
                {
                    case ObstacleType.Fence:
                        BuildFence(root.transform, definition.size, material);
                        break;
                    case ObstacleType.RollingBall:
                        BuildBall(root.transform, definition.size.x, material, stripe);
                        break;
                    default:
                        if (definition.bottomHeight > 0f)
                            BuildGantry(root.transform, definition, material);
                        else
                            AddBox(root.transform, "Body", new Vector3(0f, definition.size.y * 0.5f, 0f), definition.size, material);
                        break;
                }

                EditorAssetUtility.EnsureFolderFor(path);
                PrefabUtility.SaveAsPrefabAsset(root, path);
            }
            finally
            {
                Object.DestroyImmediate(root);
            }

            return AssetDatabase.LoadAssetAtPath<GameObject>(path);
        }

        private static void BuildFence(Transform root, Vector3 size, Material material)
        {
            float post = 0.14f;
            float rail = 0.12f;
            float x = (size.x - post) * 0.5f;
            AddBox(root, "Post", new Vector3(-x, size.y * 0.5f, 0f), new Vector3(post, size.y, post), material);
            AddBox(root, "Post", new Vector3(x, size.y * 0.5f, 0f), new Vector3(post, size.y, post), material);
            AddBox(root, "Rail", new Vector3(0f, size.y * 0.38f, 0f), new Vector3(size.x, rail, size.z), material);
            AddBox(root, "Rail", new Vector3(0f, size.y * 0.78f, 0f), new Vector3(size.x, rail, size.z), material);
        }

        /// <summary>Beam held above the lane. Posts sit at the edges so a slide fits between them.</summary>
        private static void BuildGantry(Transform root, ObstacleDefinition definition, Material material)
        {
            Vector3 size = definition.size;
            const float post = 0.16f;
            float x = (size.x - post) * 0.5f;
            AddBox(root, "Beam", new Vector3(0f, size.y * 0.5f, 0f), size, material);

            float postHeight = definition.bottomHeight;
            var postSize = new Vector3(post, postHeight, post);
            float postY = -postHeight * 0.5f;
            float zExtent = Mathf.Max(0f, (size.z - post) * 0.5f);
            float[] ends = zExtent > 0.4f ? new[] { -zExtent, zExtent } : new[] { 0f };
            foreach (float z in ends)
            {
                AddBox(root, "Post", new Vector3(-x, postY, z), postSize, material);
                AddBox(root, "Post", new Vector3(x, postY, z), postSize, material);
            }
        }

        private static void BuildBall(Transform root, float diameter, Material material, Material stripe)
        {
            var spin = new GameObject("Spin").transform;
            spin.SetParent(root, false);

            GameObject sphere = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            sphere.name = "Sphere";
            sphere.transform.SetParent(spin, false);
            sphere.transform.localScale = Vector3.one * diameter;
            sphere.transform.localPosition = new Vector3(0f, diameter * 0.5f, 0f);
            sphere.GetComponent<MeshRenderer>().sharedMaterial = material;

            GameObject band = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            band.name = "Band";
            band.transform.SetParent(spin, false);
            band.transform.localRotation = Quaternion.Euler(0f, 0f, 90f);
            band.transform.localPosition = new Vector3(0f, diameter * 0.5f, 0f);
            band.transform.localScale = new Vector3(diameter * 1.04f, 0.07f, diameter * 1.04f);
            Object.DestroyImmediate(band.GetComponent<Collider>());
            band.GetComponent<MeshRenderer>().sharedMaterial = stripe;

            root.gameObject.AddComponent<RollingBall>();
        }

        private static void AddBox(Transform parent, string name, Vector3 position, Vector3 size, Material material)
        {
            GameObject box = GameObject.CreatePrimitive(PrimitiveType.Cube);
            box.name = name;
            box.transform.SetParent(parent, false);
            box.transform.localPosition = position;
            box.transform.localScale = size;
            box.GetComponent<MeshRenderer>().sharedMaterial = material;
        }
    }
}
