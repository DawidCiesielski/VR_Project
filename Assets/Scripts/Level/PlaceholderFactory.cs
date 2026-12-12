using System.Collections.Generic;
using UnityEngine;

namespace EndlessRunner.Level
{
    /// <summary>
    /// Builds primitive stand-ins for obstacles and coins, so the game is playable
    /// before final art prefabs are assigned in the LevelSpawner.
    /// </summary>
    public static class PlaceholderFactory
    {
        private static readonly Dictionary<Color, Material> Materials = new Dictionary<Color, Material>();
        private static readonly Color CoinColor = new Color(1f, 0.82f, 0.2f);

        public static GameObject CreateObstacle(ObstacleDefinition definition, Transform parent)
        {
            var root = new GameObject();
            root.transform.SetParent(parent, false);

            GameObject body = GameObject.CreatePrimitive(PrimitiveType.Cube);
            body.name = "Body";
            body.transform.SetParent(root.transform, false);
            body.transform.localPosition = new Vector3(0f, definition.size.y * 0.5f, 0f);
            body.transform.localScale = definition.size;
            ApplyColor(body, definition.placeholderColor);
            return root;
        }

        public static Coin CreateCoin(Transform parent)
        {
            var root = new GameObject("Coin");
            root.transform.SetParent(parent, false);

            var trigger = root.AddComponent<SphereCollider>();
            trigger.isTrigger = true;
            trigger.radius = 0.6f;

            GameObject visual = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            visual.name = "Visual";
            Object.Destroy(visual.GetComponent<Collider>());
            visual.transform.SetParent(root.transform, false);
            visual.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            visual.transform.localScale = new Vector3(0.7f, 0.05f, 0.7f);
            ApplyColor(visual, CoinColor);

            return root.AddComponent<Coin>();
        }

        private static void ApplyColor(GameObject target, Color color)
        {
            var meshRenderer = target.GetComponent<MeshRenderer>();
            if (!Materials.TryGetValue(color, out Material material) || material == null)
            {
                material = new Material(meshRenderer.sharedMaterial) { color = color };
                Materials[color] = material;
            }
            meshRenderer.sharedMaterial = material;
        }
    }
}
