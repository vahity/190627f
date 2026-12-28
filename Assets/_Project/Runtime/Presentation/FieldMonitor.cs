using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using Titan.Awakening;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace Titan
{
    [DefaultExecutionOrder(-150)]
    public sealed class FieldMonitor : MonoBehaviour
    {
        public Canvas panel;
        public Text readout;
        public PinchInteractor left, right;
        public FirstLight wake;
        public FlightMotor motor;
        public UniversalAdditionalCameraData cameraData;
        public Text tagText;
        public Image indicator;
        public string stamp;
        string tier;
        public string BuildLabel => $"TITAN-006B  /  {stamp}  /  {Application.platform}  /  {tier}";
        int tierIndex = -1;
        int width, height, samples;
        Vector2 leftSize, rightSize;
        bool reported;
        float hold, elapsed;
        int frames;
        bool toggled;

        static string Status(PinchInteractor interactor, bool right)
        {
            var hand = interactor.source.Read(right);
            bool fresh=FlightMotor.Fresh(hand,Time.frameCount,Time.realtimeSinceStartupAsDouble);
            string pose=hand.Fist?"fist":hand.pinching?"pinch":hand.open?"open":"partial";
            return $"{(hand.tracked?"track":"lost")} {hand.validJoints}/26  palm {fresh}  curl {(hand.curlValid?hand.curl.ToString("F2"):"--")} {hand.curledFingers}/{hand.fingers} {pose}";
        }

        void OnEnable() { tier=QualitySettings.names[QualitySettings.GetQualityLevel()]; readout.fontSize=23; RenderPipelineManager.beginCameraRendering += Measure; }
        void OnDisable() => RenderPipelineManager.beginCameraRendering -= Measure;

        void Measure(ScriptableRenderContext context, Camera camera)
        {
            if (!wake || camera != wake.head || !wake.Ready || (!panel.gameObject.activeSelf && reported)) return;
            var display = wake.Display;
            int eyes = 0;
            for (int i=0; i<display.GetRenderPassCount() && eyes<2; ++i)
            {
                display.GetRenderPass(i,out var pass);
                var descriptor = pass.renderTargetDesc;
                width = descriptor.width;
                height = descriptor.height;
                samples = descriptor.msaaSamples;
                for (int j=0; j<pass.GetRenderParameterCount() && eyes<2; ++j)
                {
                    pass.GetRenderParameter(camera,j,out var parameter);
                    var size=parameter.viewport.size;
                    if(size.x<=1.01f && size.y<=1.01f) size=Vector2.Scale(size,new Vector2(width,height));
                    if (eyes++ == 0) leftSize = size;
                    else rightSize = size;
                }
            }
            if (!reported && eyes == 2 && width > 0)
            {
                reported = true;
                Debug.Log("[TITAN-006B] XR display\n" + RenderInfo());
            }
        }

        public string RenderInfo()
        {
            var urp = GraphicsSettings.currentRenderPipeline as UniversalRenderPipelineAsset;
            if (!urp || !wake || !cameraData) return "Render data unavailable";
            if (tierIndex != QualitySettings.GetQualityLevel())
            {
                tierIndex = QualitySettings.GetQualityLevel();
                tier = QualitySettings.names[tierIndex];
            }
            string display = !wake.Ready || !reported ? "Eye buffers unavailable" :
                $"RT {width}x{height}   XR scale {wake.Display.scaleOfAllRenderTargets:F2}   MSAA {samples}x\n" +
                $"L {leftSize.x:0}x{leftSize.y:0}   R {rightSize.x:0}x{rightSize.y:0}   viewport {wake.Display.scaleOfAllViewports:F2}";
            return $"{tier} / {urp.name}  scale {urp.renderScale:F2}   MSAA {urp.msaaSampleCount}x\n" +
                $"Dynamic {wake.head.allowDynamicResolution}  AA {cameraData.antialiasing}  Post {cameraData.renderPostProcessing}\n" + display;
        }

        public void Show(bool value)
        {
            if (value && wake)
            {
                var head = wake.head.transform;
                Vector3 ray = (head.forward - head.right*.45f - head.up*.08f).normalized;
                panel.transform.SetPositionAndRotation(head.position+ray*1.35f,Quaternion.LookRotation(ray));
            }
            panel.gameObject.SetActive(value);
        }

        bool menuReady;
        float nextLog,rightHeld;
        void LateUpdate()
        {
            if(!wake || !tagText) return;
            var eye=wake.head.transform;
            bool pulse=motor.Pulse>Time.unscaledTime;
            bool visible=pulse;
            var rt=tagText.transform.parent;
            rt.gameObject.SetActive(visible && !panel.gameObject.activeSelf);
            if(!visible) return;
            Vector3 p=eye.TransformPoint(new Vector3(0,-.29f,1.35f));
            rt.position=p;
            rt.rotation=Quaternion.LookRotation(p-eye.position,Vector3.up);
            rt.localScale=Vector3.one*.00042f;
            indicator.color=pulse?new Color(.39f,1,.65f):new Color(1,.72f,.28f);
            tagText.text=motor.Accepted;
        }

        string Report()
        {
            var device=left.source as OpenXRHands;
            bool runtime=UnityEngine.XR.Management.XRGeneralSettings.Instance?.Manager?.activeLoader != null;
            string ext=runtime && wake.Ready ?
                (UnityEngine.XR.OpenXR.OpenXRRuntime.IsExtensionEnabled("XR_EXT_hand_tracking")?"on":"off"):"?";
            return BuildLabel+"\n"+$"{left.source.RuntimeLabel}   init {runtime}   EXT {ext}   hands {device && device.Running}\n"+
                $"L   {Status(left,false)}\nR   {Status(right,true)}\n"+
                $"{frames/elapsed:0.0} FPS     {1000f*elapsed/frames:0.0} ms   {(wake.Preview?"SIM":"XR")}\n"+
                $"L roll {motor.Pilot.RawRoll:F1} neutral {motor.Pilot.Bias:F1} strafe {motor.Pilot.Strafe:F1}  R {Vector3.Angle(motor.Right.outward,Vector3.up):F0}°   speed {motor.Sample.rawSpeed:F1}/{motor.Right.rawSpeed:F1} m/s\n"+
                RenderInfo()+"\n"+motor.StateLabel;
        }

        void Update()
        {
            float dt=Time.unscaledDeltaTime;
            bool mobile=Debug.isDebugBuild && panel.gameObject.activeSelf;
            bool toggle=Keyboard.current!=null && Keyboard.current.f3Key.wasPressedThisFrame;
            if (!left.FreePinch)
            {
                if(menuReady && hold>.06f && hold<.75f && left.source.Read(false).valid)
                    motor.Recenter();
                hold=0; toggled=false;
            }
            else if (!toggled && (hold+=dt)>=1f) { toggled=toggle=true; }
            if (toggle && wake.Open) Show(!panel.gameObject.activeSelf);
            if(!panel.gameObject.activeSelf || motor.Diagnostic || !wake.Open)
            {
                menuReady=false;
                rightHeld=0;
            }
            else if(!menuReady) menuReady=!left.FreePinch && !right.FreePinch;
            else if(right.FreePinch) rightHeld+=dt;
            else if(rightHeld>0)
            {
                if(rightHeld>.06f && right.source.Read(true).valid) motor.Tutorial(rightHeld<1f);
                rightHeld=0;
            }
            elapsed+=dt;
            ++frames;
            if (elapsed < .25f) return;
            bool log=mobile && Time.unscaledTime>=nextLog;
            if (panel.gameObject.activeSelf || log)
            {
                string report=Report();
                if(panel.gameObject.activeSelf) readout.text=report;
                if(log)
                {
                    Debug.Log("[TITAN-006B] "+report.Replace("\n"," | "));
                    nextLog=Time.unscaledTime+(wake.Elapsed<8?1f:2f);
                }
            }
            frames=0;
            elapsed=0;
        }
    }
}
