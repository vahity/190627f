using Unity.XR.CoreUtils;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.XR;
using UnityEngine.XR.Management;

namespace Titan.Awakening
{
    [DefaultExecutionOrder(-100)]
    public sealed class FlightMotor : MonoBehaviour
    {
        public XROrigin origin;
        public FirstLight wake;
        public FieldMonitor monitor;
        public GameObject meadow, garden, props;
        public HoverSettings settings = new HoverSettings();
        public HoverPilot Pilot { get; private set; }
        public readonly FlightLesson Lesson = new FlightLesson();
        public bool Diagnostic => garden.activeSelf;
        public readonly ThrowGesture Throw=new ThrowGesture();
        public EmberFlight ember;
        public HandFrame Right {get; private set;}
        public string StateLabel => $"{(Pilot.Calibrated?"Auto":"Rest")}  {Speed:F1}m/s   {Accepted}   {Rejected}";
        public string Accepted {get;private set;}="-";
        public string Rejected {get;private set;}="-";
        public float Pulse {get;private set;}
        float reasonUntil;
        void Note(MotionCue cue)
        {
            Accepted=cue.ToString();
            Pulse=Time.unscaledTime+.55f;
            if(cue!=MotionCue.Fire && cue!=MotionCue.Turn) Feedback?.Invoke(cue);
        }
        public float Speed {get; private set;}
        public event System.Action<MotionCue> Feedback;
        float simSide,simLift,launchPlane;
        [ContextMenu("Switch full and reduced motion")]
        public void SwitchComfort() => settings.lowComfort=!settings.lowComfort;
        public int LessonRun { get; private set; }
        public void Tutorial(bool skip)
        {
            if(skip) Lesson.Skip(); else { Lesson.Reset(); LessonRun++; }
            monitor.Show(false);
        }
        public void ResetTravel()
        {
            Pilot=new HoverPilot(settings);Throw.Clear();Altitude=Speed=0;reset=true;
        }
        public void Recenter() { Pilot.Reset(true); monitor.Show(false); }
        public bool InView { get; private set; }
        public bool Blocked => Diagnostic || monitor.panel.gameObject.activeSelf || !wake.Open;
        public float Altitude { get; private set; }
        public HandFrame Sample { get; private set; }
        public event System.Action Completed;
        XRInputSubsystem input;
        Transform simulatedSpace;
        Vector3 originalOffset;
        int run;
        bool reset;


        readonly RaycastHit[] blockers=new RaycastHit[48];
        public Vector3 Slide(Vector3 low,Vector3 high,Vector3 step)
        {
            Vector3 moved=default;
            for(int j=0;j<3 && step.sqrMagnitude>.0000001f;j++)
            {
                float distance=step.magnitude;
                Vector3 dir=step/distance;
                int count=Physics.CapsuleCastNonAlloc(low+moved,high+moved,.23f,dir,blockers,distance+.014f,
                    1|(1<<EmberFlight.ImpactLayer),QueryTriggerInteraction.Ignore);
                Vector3 normal=default;
                for(int i=0;i<count;i++)
                {
                    var r=blockers[i];
                    if(r.distance>distance+.014f || r.collider.transform.IsChildOf(origin.transform))continue;
                    var target=r.collider.GetComponentInParent<PracticeTarget>();
                    if(target && (target.kind==Substance.Cypress && target.trunk!=null && target.trunk!=r.collider ||
                        target.kind==Substance.Cypress && target.Broken || target.walkOver))continue;
                    if(!target && r.collider.gameObject.layer!=0)continue;
                    var n=Vector3.ProjectOnPlane(r.normal,Vector3.up).normalized;
                    if(Vector3.Dot(dir,n)>-.005f)continue;
                    distance=Mathf.Max(0,r.distance-.014f);normal=n;
                }
                var delta=dir*distance;
                moved+=delta;
                if(normal.sqrMagnitude<.1f)break;
                step=Vector3.ProjectOnPlane(step-delta,normal);
            }
            return moved;
        }
        void Awake() => Pilot = new HoverPilot(settings);

        public void SetDiagnostic(bool enabled)
        {
            if (Pilot.Airborne || monitor.left.hasSelection || monitor.right.hasSelection) return;
            Pilot.Reset(true);
            if (enabled)
            {
                var point = origin.transform.position;
                props.transform.position = garden.transform.position = point;
            }
            garden.SetActive(enabled);
            props.SetActive(enabled);
            meadow.SetActive(!enabled);
            monitor.Show(enabled);
            reset = true;
        }

        void OriginChanged(XRInputSubsystem _) { reset = true; Pilot.Reset(true); }
        void OnApplicationFocus(bool focused) { if (!focused) reset = true; }
        void OnApplicationPause(bool paused) { if (paused) reset = true; }
        void OnDisable()
        {
            RestoreOffset();
            if (input != null) input.trackingOriginUpdated -= OriginChanged;
            input = null;
            Pilot?.Reset(true);
        }

        void RestoreOffset()
        {
            if (simulatedSpace && simulatedSpace.localPosition == Vector3.up*1.52f)
                simulatedSpace.localPosition = originalOffset;
            simulatedSpace = null;
        }

        public static bool Fresh(HandFrame hand, int frame, double now)
        {
            double age = now - hand.sampleTime;
            return hand.valid && hand.sampleFrame == frame && age >= 0 && age <= .08;
        }

        static bool Visible(Camera camera, Vector3 point, Camera.MonoOrStereoscopicEye eye)
        {
            var v = camera.WorldToViewportPoint(point, eye);
            return v.z > camera.nearClipPlane && v.x > .02f && v.x < .98f && v.y > .02f && v.y < .98f;
        }

        void Update()
        {
            if (input == null || !input.running)
            {
                if (input != null) input.trackingOriginUpdated -= OriginChanged;
                input = XRGeneralSettings.Instance?.Manager?.activeLoader?.GetLoadedSubsystem<XRInputSubsystem>();
                if (input != null) input.trackingOriginUpdated += OriginChanged;
                
            }
            var key = Keyboard.current;
            if (key != null && key.f4Key.wasPressedThisFrame && wake.Open) SetDiagnostic(!Diagnostic);
            if (run != wake.Run || key != null && key.f7Key.wasPressedThisFrame)
            {
                run = wake.Run;
                LessonRun++;
                Lesson.Reset();
                reset = true;
            }
#if UNITY_EDITOR
            if(key!=null && key.f9Key.wasPressedThisFrame) SwitchComfort();
#endif
            var left = monitor.left;
            var hand = left.source.Read(false);
            var view = wake.head;
            var space = origin.CameraFloorOffsetObject.transform;
            if (simulatedSpace && !wake.Preview) RestoreOffset();
            Vector3 worldPoint = space.TransformPoint(hand.localPalm);
            InView = hand.valid && wake.Ready &&
                Visible(view,worldPoint,Camera.MonoOrStereoscopicEye.Left) &&
                Visible(view,worldPoint,Camera.MonoOrStereoscopicEye.Right);
            bool focused=wake.Focused;
            bool valid =
                Fresh(hand,Time.frameCount,Time.realtimeSinceStartupAsDouble);
            if (Debug.isDebugBuild && wake.Preview && !wake.Ready)
            {
                if (!simulatedSpace)
                {
                    simulatedSpace = space;
                    originalOffset = space.localPosition;
                    space.localPosition = Vector3.up*1.52f;
                }
                focused=Application.isFocused || Application.isBatchMode;
                bool replay=Application.isBatchMode;
#if UNITY_EDITOR
                replay|=left.source is OpenXRHands replaySource && replaySource.synthetic!=null;
#endif
                if(replay) focused=true;
                else
                {
                    hand=Simulated(key);
                    valid=hand.valid;
                }
                InView=valid;
            }
            Sample=hand;
            float dt=Time.unscaledDeltaTime;
            if(Pilot.Dash!=0 && dt>.05f && focused && valid)dt=.05f;
            if(reset) { Pilot.Reset(false); Throw.Clear(); }
            bool blocked=Blocked || left.hasSelection || reset || ember.field.king.duel.Ended;
            reset=false;
            var facing=space.InverseTransformDirection(view.transform.forward);
            var delta=Pilot.Tick(hand,valid,focused,blocked,facing,dt);
            Right=monitor.right.source.Read(true);
            var flat=Vector3.ProjectOnPlane(facing,Vector3.up);
            var heading=Pilot.Calibrated || flat.sqrMagnitude<.01f?Pilot.Basis:Quaternion.LookRotation(flat);
            bool fire=Throw.Read(Right,!blocked && focused && !monitor.right.hasSelection &&
                Fresh(Right,Time.frameCount,Time.realtimeSinceStartupAsDouble),heading,settings);
            if(Pilot.Cue!=MotionCue.None) Note(Pilot.Cue);
            if(fire) Note(MotionCue.Fire);
            string reason=blocked?null:Pilot.Reason??Throw.Reason;
            if(reason!=null && (Time.unscaledTime>reasonUntil || reason=="Punch first" || reason=="Pose jump" || reason=="Discontinuity"))
            {
                Rejected=(Pilot.Reason!=null?"L ":"R ")+reason;
                reasonUntil=Time.unscaledTime+2;
            }
            else if(reason==null && Time.unscaledTime>reasonUntil) Rejected="-";
            Speed=0;
            if(!focused || Diagnostic || dt<=0 || dt>.1f) return;
            if(Pilot.YawDelta!=0)
                origin.transform.RotateAround(view.transform.position,Vector3.up,Pilot.YawDelta);
            var motion=MovePlayer(space.TransformDirection(delta),view,dt);
            if(fire) ember.Launch(space.TransformPoint(Right.localPalm),space.TransformDirection(Throw.Direction),Throw.ReleasedPower);
            if(wake.Teach && !blocked && Lesson.Tick(dt,new Vector2(motion.x,motion.z).magnitude,fire?MotionCue.Fire:Pilot.Cue))
                Completed?.Invoke();
        }

#if UNITY_EDITOR
        // Film disables Update and submits one collision-resolved movement per rendered frame.
        internal void FilmMove(Vector3 delta,float dt)
        {
            if(Pilot.Cue!=MotionCue.None)Note(Pilot.Cue);
            MovePlayer(delta,wake.head,dt);
        }
        internal bool FilmHand(HandFrame sample,Vector3 palm,Vector3 target)
        {
            bool fired=Throw.Read(sample,true,Quaternion.identity,settings);
            sample.localPalm=origin.CameraFloorOffsetObject.transform.InverseTransformPoint(palm);
            Right=sample;
            if(fired)
            {
                Note(MotionCue.Fire);
                ember.Launch(palm,(target-palm).normalized,Throw.ReleasedPower);
            }
            return fired;
        }
#endif
        Vector3 MovePlayer(Vector3 delta,Camera view,float dt)
        {
            Vector3 start=origin.transform.position;
            var foot=start+Vector3.ProjectOnPlane(view.transform.position-start,Vector3.up);
            var motion=delta.sqrMagnitude>0 ? FlightMath.Limit(foot,delta)-foot : Vector3.zero;
            var goal=foot+motion;
            var ground=FlightMath.Ground(foot.x,foot.z);
            var next=FlightMath.Ground(goal.x,goal.z);
            var low=foot+Vector3.up*.29f;
            var high=foot+Vector3.up*Mathf.Max(.3f,view.transform.position.y-start.y);
            // Extend down to the authored floor so a jump cannot strand the player on scenery.
            var basePoint=low-Vector3.up*Mathf.Max(Altitude,start.y-ground);
            if(Pilot.Cue==MotionCue.Lift) launchPlane=start.y;
            if(motion.sqrMagnitude>0)
            {
                var safe=Slide(basePoint,high,motion);
                goal=foot+safe;next=FlightMath.Ground(goal.x,goal.z);
                if(!Pilot.Airborne && !FlightMath.Walkable(ground,next,safe.magnitude))safe=default;
                if(safe.sqrMagnitude<.0000001f)
                {
                    next=ground;Pilot.StopPlanar();
                    Rejected="Wall";reasonUntil=Time.unscaledTime+2;
                }
                motion=safe;
            }
            float plane=start.y-Altitude;
            float terrain=Pilot.Airborne ? Mathf.Lerp(launchPlane,next,Pilot.LandingWeight) :
                Pilot.Cue==MotionCue.Land ? next : Mathf.Lerp(plane,next,1-Mathf.Exp(-16*dt));
            if(Mathf.Abs(terrain-next)<.0001f) terrain=next;
            float desiredY=Mathf.Max(next,terrain+Pilot.Height);
            float rise=desiredY-start.y;
            if(Mathf.Abs(rise)>.000001f && Physics.CapsuleCast(low+motion,high+motion,.23f,
                Vector3.up*Mathf.Sign(rise),out _,Mathf.Abs(rise)+.01f,1,QueryTriggerInteraction.Ignore))
            {
                if(rise>0)
                {
                    if(Pilot.Airborne) { launchPlane=plane; Pilot.HitRoof(Altitude); Rejected="Roof"; reasonUntil=Time.unscaledTime+2; }
                    else Pilot.StopPlanar();
                }
                rise=0;
                terrain=plane;
                motion=Vector3.zero;
            }
            motion.y=rise;
            if(motion.sqrMagnitude>0) origin.transform.position=start+motion;
            Speed=motion.magnitude/dt;
            Altitude=Mathf.Max(0,start.y+rise-terrain);
            return motion;
        }

        HandFrame Simulated(Keyboard keys)
        {
            float x=0,z=0,reach=0;
            bool fist=false;
            if(keys!=null)
            {
                x=(keys.dKey.isPressed?1:0)-(keys.aKey.isPressed?1:0);
                z=(keys.wKey.isPressed?1:0)-(keys.sKey.isPressed?1:0);
                reach=((keys.eKey.isPressed?1:0)-(keys.qKey.isPressed?1:0))*.12f;
                fist=keys.fKey.isPressed;
                simSide=Mathf.MoveTowards(simSide,keys.leftShiftKey.isPressed || fist?x*.16f:0,Time.unscaledDeltaTime);
                simLift=Mathf.MoveTowards(simLift,keys.rKey.isPressed?.16f:0,Time.unscaledDeltaTime);
            }
            return new HandFrame { valid=keys==null || !keys.spaceKey.isPressed, open=!fist, armed=true,
                sampleTime=Time.realtimeSinceStartupAsDouble, fingers=4,tracked=true,curlValid=true,curl=fist?1:0,curledFingers=fist?4:0,
                localPalm=new Vector3(-.2f+simSide,1+simLift,.45f+reach),
                outward=new Vector3(x*.61f,1,z*.61f).normalized };
        }
    }
}
