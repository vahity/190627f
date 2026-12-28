using UnityEngine;

namespace Titan.Awakening
{
    [System.Serializable]
    public sealed class HoverSettings
    {
        [Header("Open palm")]
        [Range(-15,15)] public float rollTrim;
        public float dead=5, full=22, forward=12, backward=9, lateral=14, response=.087f;
        public float sideReach=.08f, sideWindow=.23f, dashDistance=5, dashTime=.20f, cooldown=.45f;
        public float upReach=.08f, minStrokeSpeed=.36f;
        [Header("Sky leap")]
        public float jumpHeight=20, climb=.96f, summit=1.2f, descent=1.55f;
        public float airControl=39, carry=.86f;
        [Header("Closed left hand")]
        public float yawDead=.03f, yawFull=.15f, degreesPerSecond=100;
        public bool snapTurn;
        public float snapAngle=30;
        [Header("Reduced motion")]
        public bool lowComfort;
        public float reducedHeight=3, speedFactor=.55f, reducedYaw=50;
        [Header("Right hand")]
        public float punch=.09f, release=.36f;
        [Range(100,140)] public float projectileSpeed=120;
        [Min(100)] public float range=360;
    }

    public enum MotionCue { None, Left, Right, Lift, Apex, Land, Fire, Turn }

    // Fixed-capacity tracking-space history. No world travel or camera turns enter the samples.
    public sealed class Stroke
    {
        readonly Vector3[] points=new Vector3[64];
        readonly double[] times=new double[64];
        int head,count;
        public float Speed {get; private set;}
        public void Clear() { count=head=0; Speed=0; }
        public bool Push(Vector3 point,double now)
        {
            if(count>0)
            {
                double dt=now-times[head];
                var diff=point-points[head];
                if(dt<=0 || dt>.1 || diff.magnitude>Mathf.Max(.054f,(float)dt*5.5f))
                { Clear(); return false; }
                Speed=diff.magnitude/(float)dt;
            }
            head=(head+1)%points.Length;
            points[head]=point;
            times[head]=now;
            count=Mathf.Min(count+1,points.Length);
            return true;
        }

        public Vector3 OpenStroke(double window,float minSpeed)
        {
            Vector3 best=default;
            for(int j=1;j<count;j++)
            {
                int i=(head-j+points.Length)%points.Length;
                double dt=times[head]-times[i];
                if(dt>window) break;
                var d=points[head]-points[i];
                float axis=Mathf.Max(Mathf.Abs(d.x),Mathf.Abs(d.y));
                if(axis>=minSpeed*dt && axis>Mathf.Abs(d.z) && d.sqrMagnitude>best.sqrMagnitude) best=d;
            }
            return best;
        }

        public Vector3 Displacement(double window,bool sideways)
        {
            Vector3 best=default;
            for(int j=1;j<count;j++)
            {
                int i=(head-j+points.Length)%points.Length;
                if(times[head]-times[i]>window) break;
                var d=points[head]-points[i];
                if(sideways?Mathf.Abs(d.x)>Mathf.Abs(best.x):d.z>best.z) best=d;
            }
            return best;
        }
    }

    public sealed class HoverPilot
    {
        readonly HoverSettings s;
        readonly Stroke stroke=new Stroke();
        public HoverPilot(HoverSettings settings) { s=settings; }
        public bool Calibrated {get; private set;}
        public bool Armed {get; private set;}
        public Quaternion Basis {get; private set;}=Quaternion.identity;
        public Vector3 Neutral {get; private set;}
        public Vector2 Tilt {get; private set;}
        public float HandSpeed => stroke.Speed;
        public float Height {get; private set;}
        public int Dash {get; private set;}
        public float YawDelta {get; private set;}
        public bool Airborne {get; private set;}
        public float LandingWeight {get; private set;}=1;
        public MotionCue Cue {get; private set;}
        public string Reason {get; private set;}
        public Vector3 Velocity {get; private set;}
        Vector3 restNormal;
        public float RawRoll {get;private set;}
        public float Bias {get;private set;}
        public float Strafe {get;private set;}
        float pitchBias,dashElapsed;
        bool rollLive,pitchLive;
        Vector3 stable;
        float Axis(float degrees,ref bool active)
        {
            float a=Mathf.Abs(degrees);
            active=a>(active?s.dead-1.1f:s.dead+.6f);
            return active?Mathf.Sign(degrees)*Mathf.SmoothStep(0,1,Mathf.InverseLerp(s.dead-1.1f,s.full,a)):0;
        }
        static Vector2 Incline(Vector3 up)=>new Vector2(Mathf.Atan2(up.x,up.y),Mathf.Atan2(up.z,up.y))*Mathf.Rad2Deg;
        bool fist,snapped,falling,turnSignaled;
        float age,dropHeight,restSign,latch,peak,fallBlend;
        double cooldown;
        int samples;
        uint epoch;
        float SpeedScale=>s.lowComfort?s.speedFactor:1f;

        public void Reset(bool recalibrate)
        {
            if(recalibrate || !Calibrated) { Calibrated=false; restNormal=default; samples=0; }
            Armed=fist=snapped=false;
            YawDelta=0;
            Tilt=default; Strafe=0;rollLive=pitchLive=false;
            stroke.Clear();
            StopPlanar();
            if(Airborne && !falling) HitRoof(Height);
        }
        public void StopPlanar() { Velocity=Vector3.zero; Dash=0;Strafe=0;dashElapsed=0; }
        public void HitRoof(float h)
        {
            dropHeight=Height=Mathf.Max(0,h);
            age=0;
            falling=true;
            fallBlend=LandingWeight;
            StopPlanar();
        }
        public void Land()
        {
            Airborne=falling=false;
            LandingWeight=1;
            Height=0;
            Cue=MotionCue.Land;
            StopPlanar();
            stroke.Clear();
        }
        Vector3 Air(float dt,Vector3 desired)
        {
            float before=age;
            age+=dt;
            if(!falling && age<s.climb)
            {
                float t=age/Mathf.Max(.01f,s.climb);
                // Cubic Hermite with a fast take-off and a horizontal tangent at the summit.
                Height=peak*t*(1.55f+t*(-.10f-.45f*t));
            }
            else if(!falling && age<s.climb+s.summit)
            {
                Height=peak;
                if(before<s.climb) Cue=MotionCue.Apex;
            }
            else
            {
                float t=(age-(falling?0:s.climb+s.summit))/Mathf.Max(.1f,s.descent);
                float progress=Mathf.SmoothStep(0,1,t);
                LandingWeight=falling?Mathf.Lerp(fallBlend,1,progress):progress;
                Height=(falling?dropHeight:peak)*(1-progress);
                if(t>=1) { Land(); return Vector3.zero; }
            }
            if(!falling && !fist && Armed)
                Velocity=Vector3.MoveTowards(Velocity,desired,dt*s.airControl*SpeedScale);
            return Velocity*dt;
        }

        public Vector3 Tick(HandFrame h,bool fresh,bool focus,bool blocked,Vector3 heading,float dt)
        {
            Reason=null;
            Cue=MotionCue.None;
            YawDelta=0;
            if(!focus || !float.IsFinite(dt) || dt<=0 || dt>.1f && Dash==0)
            {
                Reason="Focus / paused";
                Reset(false);
                return Vector3.zero;
            }
            if(epoch!=h.epoch) { epoch=h.epoch; Reset(false); }
            if(blocked || !fresh || !h.valid || !Armed && !h.open)
            {
                Reason=blocked?"Panel / wake":!h.tracked?"Lost":!fresh?"Palm / stale":"Reopen";
                Reset(false);
                return Airborne?Air(dt,default):Vector3.zero;
            }
            if(!Calibrated)
            {
                heading.y=0;
                if(samples==0)
                {
                    Basis=heading.sqrMagnitude>.001f?Quaternion.LookRotation(heading):Quaternion.identity;
                    stable=h.localPalm;
                    restSign=h.outward.y<0?-1f:1f;
                }
                var up=Quaternion.Inverse(Basis)*(h.outward*restSign);
                var angle=Incline(up);
                if(!h.open || h.pinching || h.localPalm.y>1.47f || up.y<.94f || Mathf.Abs(angle.x)>12 ||
                    Mathf.Abs(angle.y)>12 || (stable-h.localPalm).sqrMagnitude>.0016f ||
                    samples>0 && Vector3.Angle(restNormal,up)>3)
                {samples=0;restNormal=default;Reason="Rest palm";return default;}
                Neutral=Vector3.Lerp(Neutral,h.localPalm,1f/(samples+1));
                restNormal+=up;
                if(++samples<7)return default;
                var rest=Incline(restNormal);
                Bias=rest.x;pitchBias=rest.y;Calibrated=true;
            }
            Armed=true;
            var inv=Quaternion.Inverse(Basis);
            var pos=inv*(h.localPalm-Neutral);
            double now=h.sampleTime;
            if(h.Fist)
            {
                if(!fist)
                {
                    fist=true;
                    latch=pos.x;
                    turnSignaled=snapped=false;
                    stroke.Clear();
                }
                StopPlanar();
                float d=pos.x-latch;
                float gain=Mathf.InverseLerp(s.yawDead,s.yawFull,Mathf.Abs(d));
                if(gain<=0) snapped=false;
                if(s.snapTurn)
                {
                    if(!snapped && gain>=.55f) { YawDelta=Mathf.Sign(d)*s.snapAngle; snapped=true; }
                }
                else YawDelta=Mathf.Sign(d)*gain*(s.lowComfort?s.reducedYaw:s.degreesPerSecond)*dt;
                if(!turnSignaled && YawDelta!=0) { Cue=MotionCue.Turn; turnSignaled=true; }
                return Airborne?Air(dt,default):Vector3.zero;
            }
            if(fist)
            {
                fist=false;
                stroke.Clear();
                if(!h.open) { Reset(false); return Airborne?Air(dt,default):Vector3.zero; }
            }
            var angles=Incline((inv*h.outward)*restSign);
            RawRoll=angles.x;
            Tilt=new Vector2(Mathf.DeltaAngle(Bias,RawRoll)-s.rollTrim,Mathf.DeltaAngle(pitchBias,angles.y));
            var local=Vector2.ClampMagnitude(new Vector2(Axis(Tilt.x,ref rollLive),Axis(Tilt.y,ref pitchLive)),1);
            if(!h.open || h.pinching)local=default;
            Strafe=local.x*s.lateral*SpeedScale;
            var target=Basis*new Vector3(Strafe,0,local.y*(local.y>0?s.forward:s.backward)*SpeedScale);
            if(Airborne) return Air(dt,target);
            if(!h.open || !h.curlValid || h.pinching || Dash!=0 || now<cooldown) stroke.Clear();
            else if(stroke.Push(pos,now))
            {
                Vector3 d=stroke.OpenStroke(s.sideWindow,s.minStrokeSpeed);
                if(d.y>=s.upReach && d.y>Mathf.Abs(d.x))
                {
                    Airborne=true;
                    peak=s.lowComfort?s.reducedHeight:s.jumpHeight;
                    LandingWeight=age=0;
                    Velocity*=Mathf.Clamp01(s.carry);
                    stroke.Clear();
                    Cue=MotionCue.Lift;
                    return Air(dt,target);
                }
                if(Mathf.Abs(d.x)>=s.sideReach && Mathf.Abs(d.x)>Mathf.Abs(d.y))
                {
                    Dash=d.x>0?1:-1;
                    Cue=Dash>0?MotionCue.Right:MotionCue.Left;
                    dashElapsed=0;
                    cooldown=now+Mathf.Max(s.cooldown,s.dashTime+s.sideWindow);
                    stroke.Clear();
                }
            }
            else { Reason="Discontinuity"; StopPlanar(); return Vector3.zero; }
            if(Dash!=0)
            {
                float duration=Mathf.Max(.08f,s.dashTime);
                float from=dashElapsed/duration;
                dashElapsed+=Mathf.Min(.05f,dt);
                float to=Mathf.Clamp01(dashElapsed/duration);
                float step=Mathf.SmoothStep(0,1,to)-Mathf.SmoothStep(0,1,from);
                var delta=Basis*Vector3.right*(Dash*s.dashDistance*SpeedScale*step);
                Velocity=delta/dt;
                if(to>=1) StopPlanar();
                return delta;
            }
            float response=Vector3.Dot(target,Velocity)<0?1.38f:1;
            Velocity=Vector3.MoveTowards(Velocity,target,dt*Mathf.Max(s.forward,s.lateral)*response*SpeedScale/Mathf.Max(.025f,s.response));
            return Velocity*dt;
        }
    }
}
