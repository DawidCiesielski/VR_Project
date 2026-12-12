using UnityEngine;

namespace EndlessRunner.Level
{
    /// <summary>
    /// Marks a solid object the player crashes into. Colliders may live on child objects.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class Obstacle : MonoBehaviour
    {
        public ObstacleType Type { get; private set; }
        public float Length { get; private set; }

        public void Initialize(ObstacleType type, float length)
        {
            Type = type;
            Length = length;
        }
    }
}
