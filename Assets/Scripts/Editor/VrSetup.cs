using System.IO;
using UnityEditor;
using UnityEditor.XR.Management;
using UnityEditor.XR.Management.Metadata;
using UnityEngine;
using UnityEngine.XR.Management;
using UnityEngine.XR.OpenXR;
using UnityEngine.XR.OpenXR.Features;
using UnityEngine.XR.OpenXR.Features.Interactions;

namespace EndlessRunner.EditorTools
{
    /// <summary>
    /// Turns on VR for PC (Standalone): XR Plug-in Management with the OpenXR loader started on launch,
    /// plus controller profiles for Meta Quest (Link / Air Link), Valve Index, HTC Vive and generic OpenXR controllers.
    /// Without a headset the game starts in normal desktop mode.
    /// Batch mode: -executeMethod EndlessRunner.EditorTools.VrSetup.EnableOpenXr
    /// </summary>
    public static class VrSetup
    {
        private const string SettingsFolder = "Assets/XR";
        private const string SettingsPath = SettingsFolder + "/XRGeneralSettingsPerBuildTarget.asset";
        private const string OpenXrLoaderType = "UnityEngine.XR.OpenXR.OpenXRLoader";

        [MenuItem("Tools/Endless Runner/Enable VR (OpenXR)")]
        public static void EnableOpenXr()
        {
            const BuildTargetGroup target = BuildTargetGroup.Standalone;

            XRGeneralSettingsPerBuildTarget perTarget = GetOrCreatePerTargetSettings();
            if (!perTarget.HasManagerSettingsForBuildTarget(target))
                perTarget.CreateDefaultManagerSettingsForBuildTarget(target);

            XRGeneralSettings general = perTarget.SettingsForBuildTarget(target);
            // XR is started by VrRig when the player switches VR on (V), so Play without a headset logs no OpenXR errors.
            general.InitManagerOnStart = false;
            XRManagerSettings manager = general.Manager;
            if (!XRPackageMetadataStore.AssignLoader(manager, OpenXrLoaderType, target))
                Debug.LogWarning("[Endless Runner] OpenXR loader was not assigned (already assigned or package missing).");

            EnableControllerProfiles(target);

            EditorUtility.SetDirty(perTarget);
            EditorUtility.SetDirty(general);
            EditorUtility.SetDirty(manager);
            AssetDatabase.SaveAssets();
            Debug.Log("[Endless Runner] VR (OpenXR) enabled for Standalone. Connect a headset (e.g. Quest Link) and press Play.");
        }

        private static XRGeneralSettingsPerBuildTarget GetOrCreatePerTargetSettings()
        {
            if (EditorBuildSettings.TryGetConfigObject(XRGeneralSettings.settingsKey, out XRGeneralSettingsPerBuildTarget existing)
                && existing != null)
                return existing;

            string[] found = AssetDatabase.FindAssets("t:XRGeneralSettingsPerBuildTarget");
            var settings = found.Length > 0
                ? AssetDatabase.LoadAssetAtPath<XRGeneralSettingsPerBuildTarget>(AssetDatabase.GUIDToAssetPath(found[0]))
                : null;

            if (settings == null)
            {
                Directory.CreateDirectory(SettingsFolder);
                settings = ScriptableObject.CreateInstance<XRGeneralSettingsPerBuildTarget>();
                AssetDatabase.CreateAsset(settings, SettingsPath);
                AssetDatabase.SaveAssets();
            }

            EditorBuildSettings.AddConfigObject(XRGeneralSettings.settingsKey, settings, true);
            return settings;
        }

        private static void EnableControllerProfiles(BuildTargetGroup target)
        {
            OpenXRSettings openXr = OpenXRSettings.GetSettingsForBuildTargetGroup(target);
            if (openXr == null)
            {
                Debug.LogWarning("[Endless Runner] OpenXR settings not found. Enable controller profiles in Project Settings > XR Plug-in Management > OpenXR.");
                return;
            }

            foreach (OpenXRFeature feature in openXr.GetFeatures())
            {
                if (feature is OculusTouchControllerProfile
                    || feature is MetaQuestTouchPlusControllerProfile
                    || feature is ValveIndexControllerProfile
                    || feature is HTCViveControllerProfile
                    || feature is KHRSimpleControllerProfile)
                {
                    feature.enabled = true;
                    EditorUtility.SetDirty(feature);
                }
            }
            EditorUtility.SetDirty(openXr);
        }
    }
}
