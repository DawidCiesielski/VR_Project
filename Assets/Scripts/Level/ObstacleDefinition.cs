using System;
using System.Collections.Generic;
using UnityEngine;

namespace EndlessRunner.Level
{
    public enum ObstacleType
    {
        LowShort,
        HighShort,
        TallShort,
        LowLong,
        HighLong,
        TallLong,
        Fence,
        RollingBall
    }

    [Flags]
    public enum AvoidMethod
    {
        None = 0,
        Jump = 1 << 0,
        Slide = 1 << 1,
        Dodge = 1 << 2
    }

    /// <summary>
    /// Spawn settings for one obstacle type. A prefab is optional: without it a coloured box
    /// of <see cref="size"/> is generated. Prefabs must have their pivot at the bottom-centre.
    /// </summary>
    [Serializable]
    public sealed class ObstacleDefinition
    {
        public ObstacleType type;
        public GameObject prefab;
        [Tooltip("Width, height and length (Z) of the obstacle in metres.")]
        public Vector3 size = Vector3.one;
        [Tooltip("Height of the obstacle's bottom above the ground. Above zero leaves room to slide under.")]
        [Min(0f)] public float bottomHeight;
        [Tooltip("Ways the player can get past it. Used to always keep at least one lane passable.")]
        public AvoidMethod avoidBy = AvoidMethod.Dodge;
        [Tooltip("Run time in seconds after which this obstacle starts appearing.")]
        [Min(0f)] public float unlockTime;
        [Min(0f)] public float weight = 1f;
        public Color placeholderColor = Color.gray;

        public bool CanPassWithoutDodging => (avoidBy & (AvoidMethod.Jump | AvoidMethod.Slide)) != 0;

        public static List<ObstacleDefinition> CreateDefaults() => new List<ObstacleDefinition>
        {
            Create(ObstacleType.LowShort, new Vector3(1.8f, 0.7f, 1f), 0f, AvoidMethod.Jump | AvoidMethod.Dodge, 0f, 1.1f, new Color(0.95f, 0.55f, 0.15f)),
            Create(ObstacleType.Fence, new Vector3(1.8f, 0.9f, 0.8f), 0f, AvoidMethod.Jump | AvoidMethod.Dodge, 0f, 1.2f, new Color(0.55f, 0.36f, 0.18f)),
            Create(ObstacleType.HighShort, new Vector3(2.3f, 0.45f, 1f), 1.4f, AvoidMethod.Slide | AvoidMethod.Dodge, 0f, 1f, new Color(0.2f, 0.6f, 0.95f)),
            Create(ObstacleType.RollingBall, new Vector3(1.15f, 1.15f, 1.15f), 0f, AvoidMethod.Dodge, 0f, 0.75f, new Color(0.95f, 0.82f, 0.15f)),
            Create(ObstacleType.TallShort, new Vector3(1.8f, 2.4f, 1f), 0f, AvoidMethod.Dodge, 8f, 0.6f, new Color(0.85f, 0.2f, 0.25f)),
            Create(ObstacleType.LowLong, new Vector3(1.8f, 0.7f, 6f), 0f, AvoidMethod.Jump | AvoidMethod.Dodge, 18f, 0.8f, new Color(0.95f, 0.75f, 0.2f)),
            Create(ObstacleType.HighLong, new Vector3(2.3f, 0.45f, 6f), 1.4f, AvoidMethod.Slide | AvoidMethod.Dodge, 28f, 0.7f, new Color(0.35f, 0.4f, 0.95f)),
            Create(ObstacleType.TallLong, new Vector3(1.8f, 2.4f, 8f), 0f, AvoidMethod.Dodge, 40f, 0.5f, new Color(0.6f, 0.15f, 0.2f))
        };

        private static ObstacleDefinition Create(ObstacleType type, Vector3 size, float bottomHeight,
            AvoidMethod avoidBy, float unlockTime, float weight, Color color) => new ObstacleDefinition
        {
            type = type,
            size = size,
            bottomHeight = bottomHeight,
            avoidBy = avoidBy,
            unlockTime = unlockTime,
            weight = weight,
            placeholderColor = color
        };
    }
}
