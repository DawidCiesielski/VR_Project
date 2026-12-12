using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

namespace EndlessRunner.EditorTools
{
    /// <summary>
    /// Builds a separate Humanoid Avatar asset for the character, so Humanoid clips (Runs.fbx and the
    /// generated ones) retarget onto it while the model and its import settings stay untouched.
    /// The bone map matches the naming of Assets/Models/Player.fbx; its bind pose is a T-pose.
    /// </summary>
    public static class PlayerAvatarBuilder
    {
        private static readonly Dictionary<string, string> BodyBones = new Dictionary<string, string>
        {
            { "Hips", HumanBodyBones.Hips.ToString() },
            { "Spine1", HumanBodyBones.Spine.ToString() },
            { "Spine2", HumanBodyBones.Chest.ToString() },
            { "Neck", HumanBodyBones.Neck.ToString() },
            { "Head", HumanBodyBones.Head.ToString() },
            { "LeftShoulder", HumanBodyBones.LeftShoulder.ToString() },
            { "LeftUpperArm", HumanBodyBones.LeftUpperArm.ToString() },
            { "LeftArm", HumanBodyBones.LeftLowerArm.ToString() },
            { "LeftHand", HumanBodyBones.LeftHand.ToString() },
            { "RightShoulder", HumanBodyBones.RightShoulder.ToString() },
            { "RightUpperArm", HumanBodyBones.RightUpperArm.ToString() },
            { "RightArm", HumanBodyBones.RightLowerArm.ToString() },
            { "RightHand", HumanBodyBones.RightHand.ToString() },
            { "LeftUpperLeg", HumanBodyBones.LeftUpperLeg.ToString() },
            { "LeftLeg", HumanBodyBones.LeftLowerLeg.ToString() },
            { "LeftFoot", HumanBodyBones.LeftFoot.ToString() },
            { "LeftToe", HumanBodyBones.LeftToes.ToString() },
            { "RightUpperLeg", HumanBodyBones.RightUpperLeg.ToString() },
            { "RightLeg", HumanBodyBones.RightLowerLeg.ToString() },
            { "RightFoot", HumanBodyBones.RightFoot.ToString() },
            { "RightToe", HumanBodyBones.RightToes.ToString() }
        };

        /// <summary>Model finger name -> Unity human finger name.</summary>
        private static readonly (string Model, string Human)[] Fingers =
        {
            ("Thumb", "Thumb"), ("Index", "Index"), ("Middle", "Middle"), ("Ring", "Ring"), ("Pinky", "Little")
        };

        private static readonly string[] Phalanges = { "Proximal", "Intermediate", "Distal" };

        public static Avatar Build(GameObject model, string assetPath)
        {
            GameObject instance = Object.Instantiate(model);
            instance.name = model.name;
            try
            {
                Transform[] transforms = instance.GetComponentsInChildren<Transform>(true);
                var boneNames = new HashSet<string>(transforms.Select(t => t.name));

                var description = new HumanDescription
                {
                    human = CreateHumanBones(boneNames),
                    skeleton = transforms.Select(t => new SkeletonBone
                    {
                        name = t.name,
                        position = t.localPosition,
                        rotation = t.localRotation,
                        scale = t.localScale
                    }).ToArray(),
                    upperArmTwist = 0.5f,
                    lowerArmTwist = 0.5f,
                    upperLegTwist = 0.5f,
                    lowerLegTwist = 0.5f,
                    armStretch = 0.05f,
                    legStretch = 0.05f
                };

                Avatar avatar = AvatarBuilder.BuildHumanAvatar(instance, description);
                if (!avatar.isValid || !avatar.isHuman)
                    throw new InvalidOperationException($"Could not build a Humanoid avatar for '{model.name}'. Check the bone names in {nameof(PlayerAvatarBuilder)}.");

                avatar.name = Path.GetFileNameWithoutExtension(assetPath);
                EditorAssetUtility.EnsureFolderFor(assetPath);
                AssetDatabase.DeleteAsset(assetPath);
                AssetDatabase.CreateAsset(avatar, assetPath);
                return avatar;
            }
            finally
            {
                Object.DestroyImmediate(instance);
            }
        }

        private static HumanBone[] CreateHumanBones(HashSet<string> boneNames)
        {
            var bones = new List<HumanBone>();

            foreach (KeyValuePair<string, string> pair in BodyBones)
                Add(bones, boneNames, pair.Key, pair.Value);

            foreach (string side in new[] { "Left", "Right" })
            {
                foreach ((string modelFinger, string humanFinger) in Fingers)
                {
                    for (int i = 0; i < Phalanges.Length; i++)
                        Add(bones, boneNames, $"{side}{modelFinger}{i + 1}", $"{side} {humanFinger} {Phalanges[i]}");
                }
            }

            return bones.ToArray();
        }

        private static void Add(List<HumanBone> bones, HashSet<string> boneNames, string boneName, string humanName)
        {
            if (!boneNames.Contains(boneName))
                return;

            var bone = new HumanBone { boneName = boneName, humanName = humanName };
            bone.limit.useDefaultValues = true;
            bones.Add(bone);
        }
    }
}
