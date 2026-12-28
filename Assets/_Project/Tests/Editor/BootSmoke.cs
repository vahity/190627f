using System;
using System.Collections;
using System.IO;
using System.Linq;
using UnityEditor.SceneManagement;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEditor;
using UnityEngine;
using UnityEngine.InputSystem.XR;
using UnityEngine.XR.Management;
using Object = UnityEngine.Object;
using Titan.Awakening;
using J=UnityEngine.XR.Hands.XRHandJointID;

namespace Titan.Editor
{
    // CLI only. Synthetic frames replace the device adapter in the unsaved play session.
    internal sealed class BootSmoke
    {
        static bool Requested => (Application.isBatchMode || Environment.GetCommandLineArgs().Contains("-titanGameView")) &&
            Environment.GetCommandLineArgs().Contains("-titanSmoke");

        public static void InstallDawn()
        {
            if(!Requested) throw new InvalidOperationException("CLI only");
            try { new Isfahan().Install(); Run(); }
            catch(Exception e) { Debug.LogException(e); EditorApplication.Exit(1); }
        }

        public static void Run()
        {
            if (!Requested) throw new InvalidOperationException("Missing -titanSmoke");
            try
            {
                EditorSceneManager.OpenScene(BootChecks.Boot);
                XRGeneralSettings.Instance.InitManagerOnStart = false;
                EditorApplication.EnterPlaymode();
            }
            catch(Exception e) { Debug.LogException(e); EditorApplication.Exit(1); }
        }

        [InitializeOnLoadMethod]
        static void Listen()
        {
            if (!Requested) return;
            EditorApplication.playModeStateChanged += state =>
            {
                if (state == PlayModeStateChange.EnteredPlayMode)
                {
                    var test = new BootSmoke();
                    test.steps = Environment.GetCommandLineArgs().Contains("-titan009") ? KiaPreview.Run() :
                        Environment.GetCommandLineArgs().Contains("-titan008") ? WarPreview.Run() :
                        Environment.GetCommandLineArgs().Contains("-titan007") ? MehrPreview.Run() :
                        Environment.GetCommandLineArgs().Contains("-titanBattle") ?
                        BattlePreview.Run() : test.Sequence();
                    EditorApplication.update += test.Tick;
                }
            };
        }

        IEnumerator steps;
        int previous = -1;
        double start = EditorApplication.timeSinceStartup;

        void Tick()
        {
            try
            {
                if (EditorApplication.timeSinceStartup - start > 58) throw new TimeoutException();
                if (previous == Time.frameCount) return;
                previous = Time.frameCount;
                KiaPreview.Trace();
                if (steps.MoveNext()) return;
                Debug.Log(Environment.GetCommandLineArgs().Contains("-titan009")?"[009] focused pass finished":
                    Environment.GetCommandLineArgs().Contains("-titan008")?"[008] focused pass finished":
                    Environment.GetCommandLineArgs().Contains("-titan007")?"[007] focused pass finished":
                    Environment.GetCommandLineArgs().Contains("-titanBattle")?"[006B] PLAY PASS":"[TITAN-006A] PLAY PASS");
                Finish(0);
            }
            catch (Exception e) { Debug.LogException(e); Finish(1); }
        }

        void Finish(int code)
        {
            EditorApplication.update -= Tick;
            XRGeneralSettings.Instance.InitManagerOnStart = true;
            EditorApplication.Exit(code);
        }

        static void Assert(bool value, string what)
        {
            if (!value) throw new InvalidOperationException(what);
            Debug.Log("[TITAN-006A] PLAY " + what);
        }

        internal sealed class Hand
        {
            public bool fist;
            public int fingers=4;
            public Vector3 pos;

            public bool Feed(HandDecoder decoder,bool right)
            {
                var q=Quaternion.identity;
                void Joint(J id,Vector3 offset) => decoder.Put(id,new Pose(pos+q*new Vector3(right?-offset.x:offset.x,offset.y,offset.z),q));
                Joint(J.Palm,Vector3.zero);
                Joint(J.Wrist,Vector3.back*.043f);
                for(int i=0;i<fingers;i++)
                {
                    var finger=J.IndexProximal+i*5;
                    float x=(1-i)*.019f;
                    Joint(finger,new Vector3(x,0,.043f));
                    Joint(finger+1,new Vector3(x,fist?-.031f:0,fist?.048f:.078f));
                    Joint(finger+3,new Vector3(x,fist?-.013f:0,fist?.012f:.114f));
                }
                Joint(J.ThumbTip,new Vector3(.084f,0,.04f));
                return true;
            }
        }

        IEnumerator Sequence()
        {
            for(int i=0;i<5;i++) yield return null;
            var motor=Object.FindAnyObjectByType<FlightMotor>();
            var hud=motor.monitor;
            var wake=motor.wake;
            var head=wake.head;
            var origin=motor.origin.transform;
            var input=(OpenXRHands)hud.left.source;
            var left=new Hand {pos=new Vector3(-.2f,-.79f,.38f)};
            var right=new Hand {pos=new Vector3(.25f,-.22f,.33f)};
            input.synthetic=(data,r)=>(r?right:left).Feed(data,r);
            head.GetComponent<TrackedPoseDriver>().enabled=false;
            wake.BeginPreview();
            while(!wake.Open || wake.Elapsed<8.15f || ShaderUtil.anythingCompiling) yield return null;
            motor.Tutorial(true);
            var pc=(UniversalRenderPipelineAsset)GraphicsSettings.currentRenderPipeline;
            var light=RenderSettings.sun;
            Debug.Log($"[006A] {QualitySettings.names[QualitySettings.GetQualityLevel()]} {pc.name} scale={pc.renderScale} MSAA={pc.msaaSampleCount} allow={head.allowMSAA} cameraAA={hud.cameraData.antialiasing} RT={QualitySettings.antiAliasing} shadows={light.shadows} distance={pc.shadowDistance} cascades={pc.shadowCascadeCount} far={head.farClipPlane}");
            Assert(motor.meadow.activeInHierarchy && motor.meadow.transform.Find("Gardens of the dawn").gameObject.activeInHierarchy &&
                motor.meadow.GetComponentsInChildren<PracticeTarget>().Count(t=>t.kind!=Substance.Cypress)==17 && !hud.panel.gameObject.activeSelf,"active garden, bridge and targets");
            var stamp=DateTime.UtcNow;
            string rest=Path.GetFullPath("Logs/TITAN-006A/rest.png");
            string apex=Path.GetFullPath("Logs/TITAN-006A/apex.png");
            var start=origin.position;
            ScreenCapture.CaptureScreenshot(rest,2);
            for(int i=0;i<20;i++) yield return null;
            for(int i=0;i<6;i++) { left.pos.y+=.023f; yield return null; }
            double until=Time.timeAsDouble+1.8;
            while(motor.Altitude<19.98f && Time.timeAsDouble<until) yield return null;
            float peak=origin.position.y-start.y;
            Assert(Mathf.Abs(peak-20)<.04f,"upward flick height "+peak);
            until=Time.timeAsDouble+.62;
            while(Time.timeAsDouble<until) yield return null;
            ScreenCapture.CaptureScreenshot(apex,2);
            while(motor.Pilot.Airborne) yield return null;
            Assert(Mathf.Abs(origin.position.y-start.y)<.04f,"landed");
            left.fist=true;
            for(int i=0;i<5;i++) yield return null;
            var pivot=head.transform.position;
            for(int i=0;i<7;i++) { left.pos.x+=.0215f; yield return null; }
            until=Time.timeAsDouble+.24;
            while(Time.timeAsDouble<until) yield return null;
            float yaw=Vector3.SignedAngle(Vector3.forward,origin.forward,Vector3.up);
            Assert(yaw>12 && Vector3.Distance(pivot,head.transform.position)<.01f &&
                !motor.Pilot.Airborne && motor.Pilot.Dash==0,"fist yaw about head "+yaw);
            left.fist=false;
            for(int i=0;i<6;i++) yield return null;
            Assert(motor.Pilot.YawDelta==0 && File.GetLastWriteTimeUtc(rest)>=stamp &&
                File.GetLastWriteTimeUtc(apex)>=stamp,"released and both views saved");
        }
    }
}
