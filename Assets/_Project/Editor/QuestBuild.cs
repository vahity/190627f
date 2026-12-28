using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using Unity.XR.CoreUtils.Editor;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Profile;
using UnityEditor.Build.Reporting;
using UnityEditor.XR.Management;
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
using UnityEngine.XR.OpenXR.Features.MetaQuestSupport;

namespace Titan.Editor
{
    // Explicit, Android-only recipe. Unity can materialize a native profile only with the module installed.
    public static class QuestBuild
    {
        const BuildTargetGroup Group = BuildTargetGroup.Android;
        const BuildTarget Target = BuildTarget.Android;
        const string Id = "com.titan.firstlight.quest";
        const string ProfileName = "TITAN Quest 3";
        const string ProfilePath = "Assets/Settings/Build Profiles/" + ProfileName + ".asset";
        const string Output = "Builds/TITAN-005/Quest3/TITAN-005.apk";
        static readonly NamedBuildTarget Platform = NamedBuildTarget.Android;
        static bool Installed => BuildPipeline.IsBuildTargetSupported(Group,Target);

        static void Check(bool success, string reason)
        {
            if (!success) throw new InvalidOperationException("[TITAN-005] " + reason);
        }

        static XRGeneralSettingsPerBuildTarget Targets()
        {
            Check(Application.unityVersion=="6000.7.1f1" &&
                Directory.GetParent(Application.dataPath).FullName==@"D:\Projet\190627f" &&
                !EditorApplication.isPlayingOrWillChangePlaymode,"project or editor");
            Check(EditorBuildSettings.TryGetConfigObject(XRGeneralSettings.settingsKey,
                out XRGeneralSettingsPerBuildTarget targets) && targets,"XR settings");
            return targets;
        }

        static void Profile()
        {
            if (!Installed)
            {
                Debug.LogWarning("[TITAN-005] Android module missing. Native BuildProfile creation and APK blocked.");
                return;
            }
            var p=AssetDatabase.LoadAssetAtPath<BuildProfile>(ProfilePath);
            if (!p)
            {
                var info=BuildProfile.GetInstalledPlatformModules().Single(t=>t.displayName=="Android");
                p=BuildProfile.CreateBuildProfile(info.platformGuid,ProfileName,null);
            }
            Check(p && AssetDatabase.GetAssetPath(p)==ProfilePath,"Android profile path");
            p.overrideGlobalScenes=true;
            p.scenes=new[]{new EditorBuildSettingsScene(BootChecks.Boot,true)};
            using var so = new SerializedObject(p);
            var dev=so.FindProperty("m_PlatformBuildProfile.m_Development");
            if(dev!=null) dev.boolValue=true;
            so.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(p);
        }

        [MenuItem("Tools/TITAN/Configure Quest 3")]
        public static void Configure()
        {
            var targets=Targets();
            Debug.Log("[TITAN-005] Android module installed="+Installed);
            PlayerSettings.SetApplicationIdentifier(Platform,Id);
            PlayerSettings.Android.bundleVersionCode=5;
            PlayerSettings.SetScriptingBackend(Platform,ScriptingImplementation.IL2CPP);
            PlayerSettings.Android.targetArchitectures=AndroidArchitecture.ARM64;
            PlayerSettings.Android.minSdkVersion=(AndroidSdkVersions)32;
            PlayerSettings.Android.targetSdkVersion=AndroidSdkVersions.AndroidApiLevelAuto;
            PlayerSettings.SetUseDefaultGraphicsAPIs(Target,false);
            PlayerSettings.SetGraphicsAPIs(Target,new[]{GraphicsDeviceType.Vulkan});
            if(!targets.HasManagerSettingsForBuildTarget(Group))
                targets.CreateDefaultManagerSettingsForBuildTarget(Group);
            var general=targets.SettingsForBuildTarget(Group);
            var manager=general.Manager;
            Check(manager.activeLoaders.All(x=>x is OpenXRLoader),"unexpected Android provider");
            if(manager.activeLoaders.Count==0)
            {
                var loader=targets.SettingsForBuildTarget(BuildTargetGroup.Standalone).Manager.activeLoaders.OfType<OpenXRLoader>().Single();
                Check(manager.TryAddLoader(loader),"OpenXR assignment");
            }
            general.InitManagerOnStart=true;
            EditorUtility.SetDirty(general);
            EditorUtility.SetDirty(manager);
            EditorUtility.SetDirty(targets);
            // 1.19 skips automatic subasset creation on workstations without the Android module.
            // Author only the missing project entry. Use normal package discovery and validation.
            if (!Installed && !OpenXRSettings.GetSettingsForBuildTargetGroup(Group))
            {
                var asset=AssetDatabase.LoadMainAssetAtPath("Assets/XR/Settings/OpenXR Package Settings.asset");
                var settings=asset.GetType().GetField("Settings",BindingFlags.NonPublic|BindingFlags.Instance)
                    ?.GetValue(asset) as Dictionary<BuildTargetGroup,OpenXRSettings>;
                Check(settings!=null && !settings.ContainsKey(Group) && settings.ContainsKey(BuildTargetGroup.Standalone),
                    "unexpected OpenXR settings schema");
                var entry=ScriptableObject.CreateInstance<OpenXRSettings>();
                entry.name=Group.ToString();
                settings.Add(Group,entry);
                AssetDatabase.AddObjectToAsset(entry,asset);
                EditorUtility.SetDirty(asset);
                AssetDatabase.SaveAssets();
            }
            FeatureHelpers.RefreshFeatures(Group);
            var xr=OpenXRSettings.GetSettingsForBuildTargetGroup(Group);
            Check(xr,"Android OpenXR settings");
            xr.renderMode=OpenXRSettings.RenderMode.SinglePassInstanced;
            xr.latencyOptimization=OpenXRSettings.LatencyOptimization.PrioritizeInputPolling;
            EditorUtility.SetDirty(xr);
            var hands=xr.GetFeature<HandTracking>();
            var profile=xr.GetFeature<HandInteractionProfile>();
            var quest=xr.GetFeature<MetaQuestFeature>();
            Check(quest && hands && profile,"missing Android features");
            foreach(var feature in new OpenXRFeature[]{quest,hands,profile})
            {
                feature.enabled=true;
                EditorUtility.SetDirty(feature);
            }
            using(var data=new SerializedObject(hands))
            {
                data.FindProperty("m_AutoStartSubsystem").boolValue=true;
                data.ApplyModifiedPropertiesWithoutUndo();
            }
            Profile();
            AssetDatabase.SaveAssets();
            Verify();
        }

        public static void Verify()
        {
            var general=Targets().SettingsForBuildTarget(Group);
            Check(general && general.InitManagerOnStart && general.Manager.activeLoaders.Single() is OpenXRLoader,
                "Android OpenXR startup");
            var xr=OpenXRSettings.GetSettingsForBuildTargetGroup(Group);
            var hands=xr.GetFeature<HandTracking>();
            Check(xr.renderMode==OpenXRSettings.RenderMode.SinglePassInstanced &&
                hands && hands.enabled && xr.GetFeature<HandInteractionProfile>().enabled &&
                xr.GetFeature<MetaQuestFeature>().enabled,"multiview and hand features");
            using(var data=new SerializedObject(hands))
                Check(data.FindProperty("m_AutoStartSubsystem").boolValue,"automatic hands");
            Check(PlayerSettings.GetApplicationIdentifier(Platform)==Id &&
                PlayerSettings.GetScriptingBackend(Platform)==ScriptingImplementation.IL2CPP &&
                PlayerSettings.Android.targetArchitectures==AndroidArchitecture.ARM64 &&
                (int)PlayerSettings.Android.minSdkVersion==32 &&
                PlayerSettings.Android.targetSdkVersion==AndroidSdkVersions.AndroidApiLevelAuto &&
                !PlayerSettings.GetUseDefaultGraphicsAPIs(Target) &&
                PlayerSettings.GetGraphicsAPIs(Target).First()==GraphicsDeviceType.Vulkan,"Android player settings");
            var mobile=AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>("Assets/Settings/Mobile_RPAsset.asset");
            var renderer=AssetDatabase.LoadAssetAtPath<UniversalRendererData>("Assets/Settings/Mobile_Renderer.asset");
            Check(mobile && renderer && renderer.renderingMode==RenderingMode.Forward,"Mobile Forward");
            if(EditorUserBuildSettings.activeBuildTarget==Target)
                Check(GraphicsSettings.currentRenderPipeline==mobile,"active Android URP");
            var open=new List<OpenXRFeature.ValidationRule>();
            var all=new HashSet<BuildValidationRule>();
            // MetaQuestFeature 1.19 reads the selected group for multiview rules.
            var previous=EditorUserBuildSettings.selectedBuildTargetGroup;
            try
            {
                EditorUserBuildSettings.selectedBuildTargetGroup=Group;
                OpenXRProjectValidation.GetCurrentValidationIssues(open,Group);
                typeof(BuildValidator).GetMethod("GetCurrentValidationIssues",BindingFlags.NonPublic|BindingFlags.Static)
                    .Invoke(null,new object[]{all,Group});
            }
            finally { EditorUserBuildSettings.selectedBuildTargetGroup=previous; }
            foreach(var i in open) Debug.Log($"[TITAN-005] OpenXR error={i.error} {i.message}");
            foreach(var i in all) Debug.Log($"[TITAN-005] {i.Category} error={i.Error} {i.Message}");
            Check(!open.Any(i=>i.error || i.errorEnteringPlaymode) && !all.Any(i=>i.Error),"Android validation");
            Debug.Log($"[TITAN-005] Android settings PASS {Id} ARM64 Vulkan IL2CPP Mobile Forward, Quest, automatic hands, OpenXR issues={open.Count}, project issues={all.Count}, module={Installed}");
        }

        public static void InspectApk()
        {
            Targets();
            Check(File.Exists(Output),"Quest APK missing");
            var tools=Path.Combine(EditorApplication.applicationContentsPath,"PlaybackEngines","AndroidPlayer","SDK","build-tools");
            var aapt=Directory.GetFiles(tools,"aapt.exe",SearchOption.AllDirectories)
                .OrderByDescending(x=>x).First();
            using(var zip=System.IO.Compression.ZipFile.OpenRead(Output))
            {
                foreach(string lib in new[]{"libil2cpp.so","libUnityOpenXR.so","libUnityOpenXRHands.so"})
                    Check(zip.GetEntry("lib/arm64-v8a/"+lib)!=null,lib);
                Check(!zip.Entries.Any(e=>e.FullName.StartsWith("lib/") &&
                    !e.FullName.StartsWith("lib/arm64-v8a/") && e.FullName.EndsWith(".so")),"unexpected ABI");
            }
            var options=new System.Diagnostics.ProcessStartInfo(aapt,
                "dump xmltree \""+Path.GetFullPath(Output)+"\" AndroidManifest.xml")
                {UseShellExecute=false,CreateNoWindow=true,RedirectStandardOutput=true};
            using var proc=System.Diagnostics.Process.Start(options);
            var xml=proc.StandardOutput.ReadToEnd();
            proc.WaitForExit();
            File.WriteAllText("Logs/TITAN-005/AndroidManifest.txt",xml);
            Check(proc.ExitCode==0 && xml.Contains("\""+Id+"\""),"package name");
            var version=xml.Split('\n').Single(x=>x.Contains("android:versionCode("));
            var versionName=xml.Split('\n').Single(x=>x.Contains("android:versionName("));
            Check(version.Trim().EndsWith("0x5") && versionName.Contains("\""+PlayerSettings.bundleVersion+"\""),"APK version");
            Debug.Log("[TITAN-005] "+Id+" "+versionName.Trim()+" "+version.Trim());
            string node="";
            int permission=0,feature=0;
            foreach(string raw in xml.Split('\n'))
            {
                var line=raw.TrimStart();
                if(line.StartsWith("E: ")) node=line.Split(' ')[1];
                if(!line.StartsWith("A: android:name")) continue;
                if(node=="uses-permission" && line.Contains("\"com.oculus.permission.HAND_TRACKING\"")) permission++;
                if(node=="uses-feature" && line.Contains("\"oculus.software.handtracking\"")) feature++;
            }
            Check(permission==1 && feature==1 && xml.Contains("android.hardware.vr.headtracking") &&
                xml.Contains("eureka"),"Quest 3 support and unique hand declarations");
            Debug.Log("[TITAN-005] APK verified ARM64, IL2CPP, OpenXR, XR Hands, Quest 3, manifest");
        }

        public static void Build()
        {
            Check(Installed && EditorUserBuildSettings.activeBuildTarget==Target,"Run CLI with -buildTarget Android after installing Android support");
            Check(!Directory.Exists(Path.GetDirectoryName(Output)),"refusing to overwrite Quest build");
            Configure();
            FirstLightSetup.Verify();
            MeadowPlaytest.Verify();
            var profile=AssetDatabase.LoadAssetAtPath<BuildProfile>(ProfilePath);
            Check(profile.overrideGlobalScenes && profile.scenes.Single().path==BootChecks.Boot,"Boot profile");
            bool old=EditorUserBuildSettings.buildAppBundle;
            try
            {
                EditorUserBuildSettings.buildAppBundle=false;
                var report=BuildPipeline.BuildPlayer(new BuildPlayerWithProfileOptions {
                    buildProfile=profile, locationPathName=Output, options=BuildOptions.Development });
                Check(report.summary.result==BuildResult.Succeeded && report.summary.platform==Target &&
                    (report.summary.options & BuildOptions.Development)!=0 && File.Exists(Output),"Quest APK failed");
                InspectApk();
                Debug.Log("[TITAN-005] APK "+Path.GetFullPath(Output));
            }
            finally { EditorUserBuildSettings.buildAppBundle=old; }
        }
    }
}
