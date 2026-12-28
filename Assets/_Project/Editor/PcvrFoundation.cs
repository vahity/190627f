using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using Unity.XR.CoreUtils.Editor;
using UnityEditor;
using UnityEditor.XR.Management;
using UnityEditor.XR.Management.Metadata;
using UnityEditor.XR.OpenXR;
using UnityEditor.XR.OpenXR.Features;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.XR.Hands.OpenXR;
using UnityEngine.XR.Management;
using UnityEngine.XR.OpenXR;
using UnityEngine.XR.OpenXR.Features;
using UnityEngine.XR.OpenXR.Features.Interactions;

namespace Titan.Editor
{
    // Explicit editor commands only. No startup hook or runtime dependency.
    public static class PcvrFoundation
    {
        const BuildTargetGroup Group = BuildTargetGroup.Standalone;
        const string SettingsPath = "Assets/XR/XRGeneralSettingsPerBuildTarget.asset";

        static void Require(bool condition, string message)
        {
            if (!condition)
                throw new InvalidOperationException("[TITAN-001] " + message);
        }

        static void CheckProject()
        {
            Require(string.Equals(Directory.GetParent(Application.dataPath).FullName,
                @"D:\Projet\190627f", StringComparison.OrdinalIgnoreCase), "Wrong project");
            Require(Application.unityVersion == "6000.7.1f1", "Unexpected Unity version");
            Require(!EditorApplication.isPlayingOrWillChangePlaymode, "Exit Play Mode first");
            Require(EditorUserBuildSettings.activeBuildTarget == BuildTarget.StandaloneWindows64 &&
                EditorUserBuildSettings.standaloneBuildSubtarget == StandaloneBuildSubtarget.Player,
                "Select Windows 64-bit Player");
            Require(GraphicsSettings.currentRenderPipeline is UniversalRenderPipelineAsset, "Expected URP");
#if !ENABLE_INPUT_SYSTEM
            throw new InvalidOperationException("Enable the Input System");
#endif
        }

        [MenuItem("Tools/TITAN/Configure PCVR")]
        public static void Configure()
        {
            CheckProject();
            if (!EditorBuildSettings.TryGetConfigObject(XRGeneralSettings.settingsKey,
                out XRGeneralSettingsPerBuildTarget targets) || !targets)
            {
                var assets = AssetDatabase.FindAssets("t:XRGeneralSettingsPerBuildTarget");
                Require(assets.Length <= 1, "Ambiguous XR settings");
                if (assets.Length == 1)
                    targets = AssetDatabase.LoadAssetAtPath<XRGeneralSettingsPerBuildTarget>(
                        AssetDatabase.GUIDToAssetPath(assets[0]));
                else
                {
                    Require(!File.Exists(SettingsPath), "XR settings path occupied");
                    if (!AssetDatabase.IsValidFolder("Assets/XR"))
                        AssetDatabase.CreateFolder("Assets", "XR");
                    targets = ScriptableObject.CreateInstance<XRGeneralSettingsPerBuildTarget>();
                    AssetDatabase.CreateAsset(targets, SettingsPath);
                }
                EditorBuildSettings.AddConfigObject(XRGeneralSettings.settingsKey, targets, true);
            }

            if (!targets.HasManagerSettingsForBuildTarget(Group))
                targets.CreateDefaultManagerSettingsForBuildTarget(Group);
            var general = targets.SettingsForBuildTarget(Group);
            var manager = general.Manager;
            Require(manager.activeLoaders.All(loader => loader is OpenXRLoader), "Unexpected XR provider");
            if (manager.activeLoaders.Count == 0)
                Require(XRPackageMetadataStore.AssignLoader(manager, typeof(OpenXRLoader).FullName, Group),
                    "OpenXR loader assignment failed");
            general.InitManagerOnStart = true;
            // Keep head pose updates running when the PC window loses focus.
            PlayerSettings.runInBackground = true;
            EditorUtility.SetDirty(general);
            EditorUtility.SetDirty(targets);

            FeatureHelpers.RefreshFeatures(Group);
            var settings = OpenXRSettings.GetSettingsForBuildTargetGroup(Group);
            settings.renderMode = OpenXRSettings.RenderMode.SinglePassInstanced;
            EditorUtility.SetDirty(settings);
            var hands = settings.GetFeature<HandTracking>();
            var profile = settings.GetFeature<HandInteractionProfile>();
            Require(hands && profile, "Hand features unavailable");
            hands.enabled = profile.enabled = true;
            using (var serialized = new SerializedObject(hands))
            {
                serialized.FindProperty("m_AutoStartSubsystem").boolValue = true;
                serialized.ApplyModifiedPropertiesWithoutUndo();
            }
            EditorUtility.SetDirty(hands);
            EditorUtility.SetDirty(profile);
            AssetDatabase.SaveAssets();
            Verify();
        }

        [MenuItem("Tools/TITAN/Verify PCVR")]
        public static void Verify()
        {
            CheckProject();
            Require(PlayerSettings.runInBackground, "Run In Background is disabled");
            Require(EditorBuildSettings.TryGetConfigObject(XRGeneralSettings.settingsKey,
                out XRGeneralSettingsPerBuildTarget targets) && targets, "XR settings not registered");
            var general = targets.SettingsForBuildTarget(Group);
            Require(general && general.InitManagerOnStart && general.Manager &&
                general.Manager.activeLoaders.Count == 1 && general.Manager.activeLoaders[0] is OpenXRLoader,
                "Expected OpenXR as sole startup provider");
            var xr = OpenXRSettings.GetSettingsForBuildTargetGroup(Group);
            Require(xr && xr.renderMode == OpenXRSettings.RenderMode.SinglePassInstanced, "Stereo mode");
            var hands = xr.GetFeature<HandTracking>();
            Require(hands && hands.enabled && xr.GetFeature<HandInteractionProfile>()?.enabled == true,
                "Hand features disabled");
            using (var serialized = new SerializedObject(hands))
                Require(serialized.FindProperty("m_AutoStartSubsystem").boolValue, "Hand auto-start disabled");

            var openIssues = new List<OpenXRFeature.ValidationRule>();
            OpenXRProjectValidation.GetCurrentValidationIssues(openIssues, Group);
            foreach (var issue in openIssues)
                Debug.Log($"[TITAN-001] OpenXR error={issue.error} {issue.message}");

            // Core Utils 6 exposes the Project Validation window's query internally.
            var issues = new HashSet<BuildValidationRule>();
            var query = typeof(BuildValidator).GetMethod("GetCurrentValidationIssues",
                BindingFlags.NonPublic | BindingFlags.Static);
            Require(query != null, "Project validation API changed");
            query.Invoke(null, new object[] { issues, Group });
            foreach (var issue in issues)
                Debug.Log($"[TITAN-001] {issue.Category} error={issue.Error} {issue.Message}");
            Require(!openIssues.Any(i => i.error || i.errorEnteringPlaymode) && !issues.Any(i => i.Error),
                "XR validation failed");
            Debug.Log($"[TITAN-001] PASS Win64 Player, {GraphicsSettings.currentRenderPipeline.name}, " +
                $"Input System, OpenXR startup, SPI, automatic hands, hand interaction. " +
                $"OpenXR issues={openIssues.Count}, project issues={issues.Count}");
        }
    }
}
