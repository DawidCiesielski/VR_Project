using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

namespace EndlessRunner.EditorTools
{
    /// <summary>
    /// Generates the Humanoid clips missing from the project (Idle, Walk, Slide, Jump, Death).
    /// Poses are authored as bone directions in character space (+Z forward, +X right), grounded on
    /// the feet (or the body for lying poses) and converted to muscle curves through the avatar,
    /// so the clips retarget like any other Humanoid animation.
    /// </summary>
    public static class HumanoidClipBuilder
    {
        private const float FrameRate = 30f;
        private const float WalkCycleDuration = 0.75f;
        private const float IdleCycleDuration = 2.5f;

        private static readonly string[] FingerNames = { "Thumb", "Index", "Middle", "Ring", "Little" };

        public static void BuildAll(GameObject model, Avatar avatar, string folder)
        {
            using var rig = new PoseRig(model, avatar);
            Save(rig.SampleCycle(PoseIdle, IdleCycleDuration, 10, Contacts.Feet), folder, "Idle", true);
            Save(rig.SampleCycle(PoseWalk, WalkCycleDuration, 24, Contacts.Feet), folder, "Walk", true);
            Save(rig.SampleStill(PoseSlide, Contacts.Lying), folder, "Slide", true);
            Save(rig.SampleStill(PoseJump, Contacts.None), folder, "Jump", false);
            Save(rig.SampleStill(PoseDeath, Contacts.Lying), folder, "Death", false);
        }

        private static void PoseIdle(PoseRig rig, float phase)
        {
            float breath = Mathf.Sin(phase);
            rig.Torso(2f + breath, 1f + breath, 0f, 3f);
            rig.Leg(true, 0f, 3f, 0.06f);
            rig.Leg(false, 0f, 3f, 0.06f);
            rig.Arm(true, 3f + breath, 12f, 0.2f);
            rig.Arm(false, 3f + breath, 12f, 0.2f);
        }

        private static void PoseWalk(PoseRig rig, float phase)
        {
            rig.Torso(4f, 3f, 0f, 4f);
            WalkLeg(rig, true, phase);
            WalkLeg(rig, false, phase + Mathf.PI);
            rig.Arm(true, -20f * Mathf.Sin(phase), 25f, 0.12f);
            rig.Arm(false, -20f * Mathf.Sin(phase + Mathf.PI), 25f, 0.12f);
        }

        /// <summary>The thigh swings with the phase; the knee bends most while the leg swings forward.</summary>
        private static void WalkLeg(PoseRig rig, bool left, float phase)
        {
            float thigh = 26f * Mathf.Sin(phase);
            float swing = Mathf.Max(0f, Mathf.Cos(phase));
            float kneeBend = 5f + 45f * swing * swing;
            rig.Leg(left, thigh, kneeBend, 0.04f, 20f + 25f * swing);
        }

        /// <summary>
        /// Baseball slide: leaning back on the hip, leading leg stretched forward, trailing leg turned out
        /// at the hip with the shin flat on the ground under the leading leg.
        /// </summary>
        private static void PoseSlide(PoseRig rig, float phase)
        {
            rig.TiltHips(-55f);
            rig.Torso(-45f, -35f, -15f, 15f);
            rig.LegTowards(true, new Vector3(-0.08f, -0.2f, 1f), new Vector3(-0.04f, -0.12f, 1f), -35f);
            rig.LegTowards(false, new Vector3(0.5f, -0.3f, 0.8f), new Vector3(-0.9f, -0.1f, -0.35f), 0f, 60f);
            rig.ArmTowards(true, new Vector3(-0.45f, 0.35f, 0.8f), new Vector3(-0.2f, 0.45f, 0.9f));
            rig.ArmTowards(false, new Vector3(0.45f, -0.65f, -0.55f), new Vector3(0.25f, -0.9f, -0.2f));
        }

        private static void PoseJump(PoseRig rig, float phase)
        {
            rig.Torso(12f, 6f, 0f, 5f);
            rig.Leg(true, 70f, 85f, 0.06f, 35f);
            rig.Leg(false, 35f, 75f, 0.06f, 40f);
            rig.Arm(true, 60f, 40f, 0.5f);
            rig.Arm(false, 40f, 50f, 0.5f);
        }

        private static void PoseDeath(PoseRig rig, float phase)
        {
            rig.TiltHips(-85f);
            rig.Torso(-85f, -88f, -80f, -90f);
            rig.Leg(true, 85f, 5f, 0.25f, -60f);
            rig.Leg(false, 80f, 25f, 0.15f, -50f);
            rig.Arm(true, -85f, 0f, 1.6f);
            rig.Arm(false, -60f, 10f, 1.2f);
        }

        private static void Save(AnimationClip clip, string folder, string name, bool loop)
        {
            AnimationClipSettings settings = AnimationUtility.GetAnimationClipSettings(clip);
            settings.loopTime = loop;
            settings.loopBlendOrientation = true;
            settings.keepOriginalOrientation = true;
            settings.loopBlendPositionY = true;
            settings.keepOriginalPositionY = true;
            settings.loopBlendPositionXZ = true;
            settings.keepOriginalPositionXZ = true;
            AnimationUtility.SetAnimationClipSettings(clip, settings);

            clip.name = name;
            EditorAssetUtility.CreateOrReplace(clip, $"{folder}/{name}.anim");
        }

        private enum Contacts
        {
            None,
            Feet,
            Lying
        }

        /// <summary>Temporary instance of the character used to author poses and read them back as muscles.</summary>
        private sealed class PoseRig : IDisposable
        {
            private readonly GameObject instance;
            private readonly Animator animator;
            private readonly HumanPoseHandler handler;
            private readonly HumanPose restPose;
            private readonly Quaternion restHeadRotation;
            private readonly float restHipsHeight;
            private readonly float restAnkleHeight;
            private readonly float restToeHeight;
            private readonly int[] bodyMuscles;

            public PoseRig(GameObject model, Avatar avatar)
            {
                instance = Object.Instantiate(model);
                instance.hideFlags = HideFlags.HideAndDontSave;
                instance.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);

                if (!instance.TryGetComponent(out animator))
                    animator = instance.AddComponent<Animator>();
                animator.avatar = avatar;
                handler = new HumanPoseHandler(avatar, instance.transform);

                restHeadRotation = Bone(HumanBodyBones.Head).rotation;
                restHipsHeight = Bone(HumanBodyBones.Hips).position.y;
                restAnkleHeight = Bone(HumanBodyBones.LeftFoot).position.y;
                restToeHeight = Bone(HumanBodyBones.LeftToes).position.y;
                handler.GetHumanPose(ref restPose);

                bodyMuscles = Enumerable.Range(0, HumanTrait.MuscleCount)
                    .Where(i => !FingerNames.Any(HumanTrait.MuscleName[i].Contains))
                    .ToArray();
            }

            public AnimationClip SampleCycle(Action<PoseRig, float> pose, float duration, int frames, Contacts contacts)
            {
                var samples = new List<(float Time, HumanPose Pose)>();
                for (int i = 0; i <= frames; i++)
                {
                    float t = (float)i / frames;
                    samples.Add((t * duration, Capture(rig => pose(rig, t * Mathf.PI * 2f), contacts)));
                }
                return CreateClip(samples);
            }

            public AnimationClip SampleStill(Action<PoseRig, float> pose, Contacts contacts)
            {
                HumanPose captured = Capture(rig => pose(rig, 0f), contacts);
                return CreateClip(new List<(float, HumanPose)> { (0f, captured), (1f, captured) });
            }

            public void TiltHips(float pitch)
            {
                Transform hips = Bone(HumanBodyBones.Hips);
                hips.rotation = Quaternion.AngleAxis(pitch, Vector3.right) * hips.rotation;
            }

            /// <param name="spine">Lean of each segment in degrees: positive forward, negative backward.</param>
            /// <param name="head">Head pitch relative to looking straight ahead, positive nods down.</param>
            public void Torso(float spine, float chest, float neck, float head)
            {
                Aim(HumanBodyBones.Spine, HumanBodyBones.Chest, Up(spine));
                Aim(HumanBodyBones.Chest, HumanBodyBones.Neck, Up(chest));
                Aim(HumanBodyBones.Neck, HumanBodyBones.Head, Up(neck));
                Bone(HumanBodyBones.Head).rotation = Quaternion.AngleAxis(head, Vector3.right) * restHeadRotation;
            }

            /// <param name="thigh">Thigh swing from straight down, positive forward.</param>
            /// <param name="kneeBend">How far the shin folds back relative to the thigh.</param>
            /// <param name="spread">Sideways offset of the leg direction (outwards).</param>
            /// <param name="toeDown">Foot angle below horizontal; negative points the toes up.</param>
            public void Leg(bool left, float thigh, float kneeBend, float spread, float toeDown = 25f)
            {
                float side = left ? -spread : spread;
                LegTowards(left, Down(thigh, side), Down(thigh - kneeBend, side * 0.5f), toeDown);
            }

            /// <param name="turnOut">Rotation of the thigh around its own axis that turns the knee outwards.</param>
            public void LegTowards(bool left, Vector3 thigh, Vector3 shin, float toeDown, float turnOut = 0f)
            {
                HumanBodyBones upper = left ? HumanBodyBones.LeftUpperLeg : HumanBodyBones.RightUpperLeg;
                HumanBodyBones lower = left ? HumanBodyBones.LeftLowerLeg : HumanBodyBones.RightLowerLeg;
                HumanBodyBones foot = left ? HumanBodyBones.LeftFoot : HumanBodyBones.RightFoot;

                Aim(upper, lower, thigh);
                if (turnOut != 0f)
                {
                    Transform upperBone = Bone(upper);
                    upperBone.rotation = Quaternion.AngleAxis(left ? turnOut : -turnOut, thigh) * upperBone.rotation;
                }
                Aim(lower, foot, shin);
                Aim(foot, left ? HumanBodyBones.LeftToes : HumanBodyBones.RightToes, Forward(toeDown));
            }

            /// <param name="upperArm">Arm swing from hanging down, positive forward.</param>
            /// <param name="elbowBend">Extra forward swing of the forearm.</param>
            public void Arm(bool left, float upperArm, float elbowBend, float spread)
            {
                float side = left ? -spread : spread;
                ArmTowards(left, Down(upperArm, side), Down(upperArm + elbowBend, side * 0.5f));
            }

            public void ArmTowards(bool left, Vector3 upperArm, Vector3 forearm)
            {
                Aim(left ? HumanBodyBones.LeftUpperArm : HumanBodyBones.RightUpperArm,
                    left ? HumanBodyBones.LeftLowerArm : HumanBodyBones.RightLowerArm, upperArm);
                Aim(left ? HumanBodyBones.LeftLowerArm : HumanBodyBones.RightLowerArm,
                    left ? HumanBodyBones.LeftHand : HumanBodyBones.RightHand, forearm);
            }

            public void Dispose()
            {
                handler.Dispose();
                Object.DestroyImmediate(instance);
            }

            private HumanPose Capture(Action<PoseRig> pose, Contacts contacts)
            {
                HumanPose reset = restPose;
                reset.bodyRotation = Quaternion.identity;
                reset.muscles = new float[HumanTrait.MuscleCount];
                handler.SetHumanPose(ref reset);

                pose(this);
                Ground(contacts);

                var captured = new HumanPose();
                handler.GetHumanPose(ref captured);
                return captured;
            }

            /// <summary>Moves the body vertically so the lowest contact point touches the ground (y = 0).</summary>
            private void Ground(Contacts contacts)
            {
                Transform hips = Bone(HumanBodyBones.Hips);
                if (contacts == Contacts.None)
                {
                    hips.position = new Vector3(hips.position.x, restHipsHeight, hips.position.z);
                    return;
                }

                var points = new List<(HumanBodyBones Bone, float Clearance)>
                {
                    (HumanBodyBones.LeftFoot, restAnkleHeight), (HumanBodyBones.RightFoot, restAnkleHeight),
                    (HumanBodyBones.LeftToes, restToeHeight), (HumanBodyBones.RightToes, restToeHeight)
                };
                if (contacts == Contacts.Lying)
                {
                    points.Add((HumanBodyBones.Hips, 0.12f));
                    points.Add((HumanBodyBones.Chest, 0.12f));
                    points.Add((HumanBodyBones.Head, 0.1f));
                    points.Add((HumanBodyBones.LeftLowerLeg, 0.06f));
                    points.Add((HumanBodyBones.RightLowerLeg, 0.06f));
                    points.Add((HumanBodyBones.LeftHand, 0.03f));
                    points.Add((HumanBodyBones.RightHand, 0.03f));
                }

                float lowest = points.Min(point => Bone(point.Bone).position.y - point.Clearance);
                hips.position += Vector3.down * lowest;
            }

            private AnimationClip CreateClip(List<(float Time, HumanPose Pose)> samples)
            {
                var clip = new AnimationClip { frameRate = FrameRate };
                SetCurve(clip, "RootT.x", samples, pose => pose.bodyPosition.x);
                SetCurve(clip, "RootT.y", samples, pose => pose.bodyPosition.y);
                SetCurve(clip, "RootT.z", samples, pose => pose.bodyPosition.z);
                SetCurve(clip, "RootQ.x", samples, pose => pose.bodyRotation.x);
                SetCurve(clip, "RootQ.y", samples, pose => pose.bodyRotation.y);
                SetCurve(clip, "RootQ.z", samples, pose => pose.bodyRotation.z);
                SetCurve(clip, "RootQ.w", samples, pose => pose.bodyRotation.w);

                foreach (int muscle in bodyMuscles)
                    SetCurve(clip, HumanTrait.MuscleName[muscle], samples, pose => pose.muscles[muscle]);

                return clip;
            }

            private static void SetCurve(AnimationClip clip, string attribute, List<(float Time, HumanPose Pose)> samples,
                Func<HumanPose, float> value)
            {
                var curve = new AnimationCurve(samples.Select(sample => new Keyframe(sample.Time, value(sample.Pose))).ToArray());
                for (int i = 0; i < curve.length; i++)
                    curve.SmoothTangents(i, 0f);

                AnimationUtility.SetEditorCurve(clip, EditorCurveBinding.FloatCurve(string.Empty, typeof(Animator), attribute), curve);
            }

            private Transform Bone(HumanBodyBones bone) => animator.GetBoneTransform(bone)
                ?? throw new InvalidOperationException($"Avatar has no {bone} bone.");

            /// <summary>Rotates <paramref name="bone"/> so the segment towards <paramref name="child"/> points along the direction.</summary>
            private void Aim(HumanBodyBones bone, HumanBodyBones child, Vector3 direction)
            {
                Transform from = Bone(bone);
                Vector3 current = Bone(child).position - from.position;
                from.rotation = Quaternion.FromToRotation(current, direction) * from.rotation;
            }

            private static Vector3 Up(float pitch) =>
                new Vector3(0f, Mathf.Cos(pitch * Mathf.Deg2Rad), Mathf.Sin(pitch * Mathf.Deg2Rad));

            private static Vector3 Down(float pitch, float side) =>
                new Vector3(side, -Mathf.Cos(pitch * Mathf.Deg2Rad), Mathf.Sin(pitch * Mathf.Deg2Rad)).normalized;

            private static Vector3 Forward(float pitchDown) =>
                new Vector3(0f, -Mathf.Sin(pitchDown * Mathf.Deg2Rad), Mathf.Cos(pitchDown * Mathf.Deg2Rad));
        }
    }
}
