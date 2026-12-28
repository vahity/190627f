using System;
using System.IO;
using System.Linq;
using Unity.XR.CoreUtils;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.InputSystem.XR;
using UnityEngine.SceneManagement;
using UnityEngine.XR.Hands;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactors;
using UnityEngine.XR.Interaction.Toolkit.Interactables;

namespace Titan.Editor
{
    public static class BootChecks
    {
        public const string Boot = "Assets/_Project/Scenes/Boot.unity";

        static void Check(bool success, string name)
        {
            if (!success) throw new InvalidOperationException("[TITAN-002] " + name);
        }

        static void ExerciseInput()
        {
            PinchGate g = default;
            Check(!g.Sample(true,.01f,0) && !g.Sample(true,.01f,.08), "pinched on startup");
            g.Sample(true,.05f,.1);
            g.Sample(true,.05f,.18);
            Check(g.Armed && !g.Sample(true,.02f,.2), "close debounce");
            Check(!g.Sample(true,.03f,.21) && !g.Sample(true,.018f,.22), "jitter");
            Check(g.Sample(true,.018f,.25) && g.Sample(true,.034f,.26), "hysteresis");
            Check(!g.Sample(true,.04f,.27) && g.Armed, "release");
            g.Sample(true,.01f,.28);
            Check(g.Sample(true,.01f,.31) && !g.Sample(false,.01f,.32), "loss");
            Check(!g.Sample(true,.01f,.33) && !g.Sample(true,.01f,.41) && !g.Armed, "closed reacquisition");
            g.Sample(true,.05f,.42);
            g.Sample(true,.05f,.5);
            g.Sample(true,.02f,.51);
            Check(g.Sample(true,.02f,.54) && !g.Sample(true,.02f,.8) && !g.Armed, "timeout");
            Check(!g.Sample(true,float.NaN,.81) && !g.Armed, "invalid joint");
            PinchIntent intent = default;
            var frame = new HandFrame { valid=true, pinching=true };
            intent.Step(frame,true);
            intent.Step(frame,false);
            Check(intent.Use == PinchUse.Grab, "grab turned into free pinch");
            intent.Step(default,false);
            Check(intent.Use == PinchUse.None, "loss did not release");
            intent.Step(frame,false);
            intent.Step(frame,true);
            Check(intent.Use == PinchUse.Free, "free pinch grabbed while moving");
            Debug.Log("[TITAN-002] 12 input checks passed");
        }

        public static void Verify()
        {
            Check(Application.isBatchMode || (Environment.GetCommandLineArgs().Contains("-titanGameView")
                && Environment.GetCommandLineArgs().Contains("Titan.Editor.BootSmoke.Run")
                && Environment.GetCommandLineArgs().Contains("-titanSmoke")), "Run this check from the command line");
            var scene = EditorSceneManager.OpenScene(Boot);
            if (EditorUserBuildSettings.activeBuildTarget == BuildTarget.Android) QuestBuild.Verify();
            else PcvrFoundation.Verify();
            ExerciseInput();
            Check(EditorBuildSettings.scenes.First(s => s.enabled).path == Boot, "Boot must start first");
            var all = scene.GetRootGameObjects().SelectMany(r=>r.GetComponentsInChildren<Transform>(true)).ToArray();
            T[] Find<T>() where T: Component => all.SelectMany(t=>t.GetComponents<T>()).ToArray();
            var origin = Find<XROrigin>().Single();
            var camera = Find<Camera>().Single();
            var pose = Find<TrackedPoseDriver>().Single();
            var space = origin.CameraFloorOffsetObject.transform;
            Check(origin.isActiveAndEnabled && origin.Origin == origin.gameObject && origin.Camera == camera &&
                origin.RequestedTrackingOriginMode == XROrigin.TrackingOriginMode.Floor &&
                space.parent == origin.transform && camera.transform.parent == space &&
                camera.isActiveAndEnabled && camera.CompareTag("MainCamera") &&
                camera.stereoTargetEye == StereoTargetEyeMask.Both &&
                Find<AudioListener>().Single().gameObject == camera.gameObject &&
                camera.GetComponent<AudioListener>().enabled, "rig");
            Check(pose.isActiveAndEnabled && pose.gameObject == camera.gameObject &&
                pose.trackingType == TrackedPoseDriver.TrackingType.RotationAndPosition &&
                pose.updateType == TrackedPoseDriver.UpdateType.UpdateAndBeforeRender && !pose.ignoreTrackingState &&
                pose.positionInput.action.bindings.Single().path == "<XRHMD>/centerEyePosition" &&
                pose.rotationInput.action.bindings.Single().path == "<XRHMD>/centerEyeRotation" &&
                pose.trackingStateInput.action.bindings.Single().path == "<XRHMD>/trackingState", "HMD bindings");

            var source = Find<OpenXRHands>().Single();
            var manager = Find<XRInteractionManager>().Single();
            var props = Find<XRGrabInteractable>();
            var hands = Find<PinchInteractor>();
            var skeletons = Find<XRHandSkeletonDriver>();
            Check(source.isActiveAndEnabled && source.trackingSpace == space && manager.isActiveAndEnabled &&
                props.Length == 3 && hands.Length == 2 && skeletons.Length == 2, "component counts");
            foreach (var prop in props)
            {
                var body = prop.GetComponent<Rigidbody>();
                Check(prop.enabled && prop.gameObject.activeSelf && prop.interactionManager == manager && body && body.useGravity &&
                    !body.isKinematic && prop.colliders.Single().GetComponentInParent<Rigidbody>(true) == body &&
                    prop.selectMode == InteractableSelectMode.Single && !prop.throwOnDetach &&
                    prop.GetComponentInChildren<MeshRenderer>(true), "physical target " + prop.name);
            }

            foreach (var side in new[]{InteractorHandedness.Left,InteractorHandedness.Right})
            {
                var hand = hands.Single(h=>h.handedness == side);
                Check(hand.isActiveAndEnabled && hand.source == source && hand.interactionManager == manager &&
                    hand.transform.parent == space && hand.keepSelectedTargetValid && hand.attachTransform &&
                    hand.targets.Length == 3 && props.All(p=>hand.targets.Contains(p)), "interactor " + side);
                var sk = skeletons.Single(s=>s.handTrackingEvents.handedness.ToString() == side.ToString());
                var ctrl = sk.GetComponent<XRHandMeshController>();
                var mesh = ctrl.handMeshRenderer as SkinnedMeshRenderer;
                Check(sk.isActiveAndEnabled && sk.transform.parent == space && sk.rootTransform &&
                    sk.handTrackingEvents.isActiveAndEnabled && ctrl.isActiveAndEnabled &&
                    ctrl.handTrackingEvents == sk.handTrackingEvents && ctrl.showMeshWhenTrackingIsAcquired &&
                    ctrl.hideMeshWhenTrackingIsLost && mesh && mesh.sharedMesh && mesh.bones.Length >= 20 &&
                    mesh.bones.All(b=>b) && mesh.sharedMaterial.shader.name == "Universal Render Pipeline/Lit" &&
                    AssetDatabase.GetAssetPath(mesh.sharedMesh).EndsWith(side+"Hand.fbx"), "mesh " + side);
                Check(sk.jointTransformReferences.Count == 26 &&
                    sk.jointTransformReferences.Select(j=>j.xrHandJointID).Distinct().Count() == 26 &&
                    sk.jointTransformReferences.All(j=>j.jointTransform), "26 joint map " + side);
            }
            var orb = Find<PalmLight>().Single();
            var hud = Find<FieldMonitor>().Single();
            Check(orb.isActiveAndEnabled && orb.right.handedness == InteractorHandedness.Right &&
                orb.orb && !orb.orb.gameObject.activeSelf && orb.orb.GetComponentsInChildren<Collider>(true).Length == 0 &&
                orb.orb.GetComponentsInChildren<Renderer>(true).Length >= 2, "orb");
            Check(hud.isActiveAndEnabled && hud.left.handedness == InteractorHandedness.Left &&
                hud.right == orb.right && hud.panel.renderMode == RenderMode.WorldSpace && hud.panel.worldCamera == camera &&
                hud.readout && hud.readout.font && hud.readout.transform.IsChildOf(hud.panel.transform), "diagnostics");
            Check(RenderSettings.sun && RenderSettings.fog && RenderSettings.skybox, "landscape");
            foreach (var t in all)
            {
                Check(GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(t.gameObject)==0, "missing script " + t.name);
                foreach (var component in t.GetComponents<Component>())
                {
                    Check(component, "missing component " + t.name);
                    using var data = new SerializedObject(component);
                    var it = data.GetIterator();
                    while (it.Next(true))
                        if (it.propertyType == SerializedPropertyType.ObjectReference && !it.objectReferenceValue)
                            Check(it.objectReferenceEntityIdValue == EntityId.None, t.name + " missing " + it.propertyPath);
                }
            }
            foreach (var r in Find<Renderer>())
                Check(r.sharedMaterials.All(m=>m && m.shader && !ShaderUtil.ShaderHasError(m.shader)), "material " + r.name);
            Debug.Log($"[TITAN-002] PASS {all.Length} objects, no missing scripts or broken references, 1 rig/camera/listener, 2 x 26 joints, 3 grabs, HUD and orb");
        }

        public static void Build()
        {
            Verify();
            FirstLightSetup.ValidateOpenScene();
            FlightChecks.Run();
            const string folder = "Builds/TITAN-003/Win64";
            Check(!Directory.Exists(folder), "Refusing to overwrite a build");
            var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions {
                scenes = new[]{ Boot }, locationPathName = folder + "/Titan.exe",
                target = BuildTarget.StandaloneWindows64, subtarget = (int)StandaloneBuildSubtarget.Player,
                options = BuildOptions.Development
            });
            var s = report.summary;
            Debug.Log($"[TITAN-003] {s.platform} {s.options} {s.result} errors={s.totalErrors} warnings={s.totalWarnings}");
            Check(s.result == BuildResult.Succeeded && s.totalErrors == 0 &&
                (s.options & BuildOptions.Development) != 0, "Development build failed");
        }
    }
}
