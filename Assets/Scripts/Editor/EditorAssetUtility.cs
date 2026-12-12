using System.IO;
using UnityEditor;
using UnityEngine;

namespace EndlessRunner.EditorTools
{
    public static class EditorAssetUtility
    {
        /// <summary>Creates every missing folder of an "Assets/..." asset path.</summary>
        public static void EnsureFolderFor(string assetPath)
        {
            string folder = Path.GetDirectoryName(assetPath)?.Replace('\\', '/');
            if (string.IsNullOrEmpty(folder) || AssetDatabase.IsValidFolder(folder))
                return;

            EnsureFolderFor(folder);
            AssetDatabase.CreateFolder(Path.GetDirectoryName(folder)?.Replace('\\', '/'), Path.GetFileName(folder));
        }

        /// <summary>Saves the asset, overwriting an existing one in place so references to its GUID survive.</summary>
        public static T CreateOrReplace<T>(T asset, string assetPath) where T : Object
        {
            var existing = AssetDatabase.LoadAssetAtPath<T>(assetPath);
            if (existing == null)
            {
                EnsureFolderFor(assetPath);
                AssetDatabase.CreateAsset(asset, assetPath);
                return asset;
            }

            EditorUtility.CopySerialized(asset, existing);
            existing.name = Path.GetFileNameWithoutExtension(assetPath);
            EditorUtility.SetDirty(existing);
            return existing;
        }
    }
}
