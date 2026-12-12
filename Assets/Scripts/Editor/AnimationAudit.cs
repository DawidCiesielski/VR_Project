using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEngine;

namespace EndlessRunner.EditorTools
{
    public enum AnimationRole
    {
        Idle,
        Walk,
        Run,
        RunLeft,
        RunRight,
        Jump,
        Slide,
        Death
    }

    /// <summary>
    /// Scans the project's Assets folder for animation clips (standalone .anim files and clips
    /// inside FBX models) and matches them to the roles the runner needs.
    /// </summary>
    public static class AnimationAudit
    {
        private static readonly Dictionary<AnimationRole, string[]> Keywords = new Dictionary<AnimationRole, string[]>
        {
            { AnimationRole.Idle, new[] { "idle" } },
            { AnimationRole.Walk, new[] { "walk" } },
            { AnimationRole.Run, new[] { "run", "sprint", "jog" } },
            { AnimationRole.RunLeft, new[] { "left" } },
            { AnimationRole.RunRight, new[] { "right" } },
            { AnimationRole.Jump, new[] { "jump", "leap" } },
            { AnimationRole.Slide, new[] { "slide", "sliding", "roll", "duck" } },
            { AnimationRole.Death, new[] { "death", "die", "dying", "knock", "fall" } }
        };

        public sealed class Result
        {
            public readonly Dictionary<AnimationRole, List<AnimationClip>> Matches = new Dictionary<AnimationRole, List<AnimationClip>>();
            public readonly List<AnimationClip> AllClips = new List<AnimationClip>();

            public AnimationClip Best(AnimationRole role) =>
                Matches.TryGetValue(role, out List<AnimationClip> clips) && clips.Count > 0 ? clips[0] : null;

            public IEnumerable<AnimationRole> MissingRoles =>
                Enum.GetValues(typeof(AnimationRole)).Cast<AnimationRole>().Where(role => Best(role) == null);
        }

        public static Result Run()
        {
            var result = new Result();
            foreach (AnimationClip clip in FindClips())
            {
                result.AllClips.Add(clip);
                string label = Describe(clip).ToLowerInvariant();

                foreach (KeyValuePair<AnimationRole, string[]> pair in Keywords)
                {
                    if (!pair.Value.Any(label.Contains))
                        continue;

                    if (!result.Matches.TryGetValue(pair.Key, out List<AnimationClip> list))
                        result.Matches[pair.Key] = list = new List<AnimationClip>();
                    list.Add(clip);
                }
            }

            foreach (KeyValuePair<AnimationRole, List<AnimationClip>> pair in result.Matches)
                pair.Value.Sort((a, b) => Rank(pair.Key, a).CompareTo(Rank(pair.Key, b)));

            return result;
        }

        /// <summary>Mixamo names every clip "mixamo.com", so the file name is the useful part.</summary>
        public static string Describe(AnimationClip clip)
        {
            string fileName = Path.GetFileNameWithoutExtension(AssetDatabase.GetAssetPath(clip));
            return clip.name == fileName ? clip.name : $"{fileName} / {clip.name}";
        }

        public static string BuildReport(Result result)
        {
            var report = new StringBuilder();
            report.AppendLine($"[Endless Runner] Found {result.AllClips.Count} animation clip(s) in Assets.");

            foreach (AnimationRole role in Enum.GetValues(typeof(AnimationRole)))
            {
                AnimationClip best = result.Best(role);
                if (best == null)
                {
                    report.AppendLine($"  {role,-8} MISSING");
                    continue;
                }

                string loop = best.isLooping ? "loop" : "no loop";
                report.AppendLine($"  {role,-8} OK  -> {Describe(best)} ({best.length:0.00}s, {loop})  [{AssetDatabase.GetAssetPath(best)}]");
            }

            return report.ToString();
        }

        private static IEnumerable<AnimationClip> FindClips()
        {
            var searchFolders = new[] { "Assets" };
            IEnumerable<string> paths = AssetDatabase.FindAssets("t:AnimationClip", searchFolders)
                .Concat(AssetDatabase.FindAssets("t:Model", searchFolders))
                .Select(AssetDatabase.GUIDToAssetPath)
                .Distinct();

            foreach (string path in paths)
            {
                foreach (AnimationClip clip in AssetDatabase.LoadAllAssetsAtPath(path).OfType<AnimationClip>())
                {
                    if (!clip.name.StartsWith("__preview__", StringComparison.Ordinal))
                        yield return clip;
                }
            }
        }

        /// <summary>Lower is better: prefer clips that match only this role, then shorter names.</summary>
        private static int Rank(AnimationRole role, AnimationClip clip)
        {
            string label = Describe(clip).ToLowerInvariant();
            int otherRoles = Keywords.Count(pair => pair.Key != role && pair.Value.Any(label.Contains));
            return otherRoles * 1000 + label.Length;
        }
    }
}
