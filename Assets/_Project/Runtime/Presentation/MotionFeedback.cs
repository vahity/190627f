using UnityEngine;
using UnityEngine.Rendering;

namespace Titan.Awakening
{
    // One resident pool, including short non-tonal noise transients when no authored cue exists.
    public sealed class MotionFeedback : MonoBehaviour
    {
        public FlightMotor motor;
        public Material trailMaterial;
        public MeshRenderer peripheral;
        MaterialPropertyBlock pulse;
        int prepareFrames;
        public AudioClip dodge,lift,apex,land;
        [Range(0,1)] public float cueGain=.24f;
        readonly AudioSource[] channels=new AudioSource[4];
        readonly AudioClip[] temporary=new AudioClip[4];
        readonly LineRenderer[] lines=new LineRenderer[21];
        readonly Vector3[] circle=new Vector3[49];
        float age=2;
        Vector3 anchor,side,front;
        MotionCue active;

        AudioClip Noise(int index,float length,int seed)
        {
            var random=new System.Random(seed);
            int count=(int)(24000*length);
            var samples=new float[count];
            float low=0,body=0,peak=.001f;
            for(int i=0;i<count;i++)
            {
                float t=i/(float)count;
                float white=(float)random.NextDouble()*2-1;
                float cutoff=index==0?.24f:index==1?.05f+.48f*t:index==2?.55f:.065f;
                low+=cutoff*(white-low);
                body+=.035f*(low-body);
                float envelope=index==3?Mathf.Exp(-8*t)*Mathf.Clamp01(65*t):
                    Mathf.Sin(Mathf.PI*t)*Mathf.Lerp(.95f,.2f,t);
                samples[i]=(index==3?low+body:low-body)*envelope;
                peak=Mathf.Max(peak,Mathf.Abs(samples[i]));
            }
            for(int i=0;i<count;i++) samples[i]*=.74f/peak;
            var clip=AudioClip.Create("TITAN noise "+index,count,1,24000,false);
            clip.SetData(samples,0);
            temporary[index]=clip;
            return clip;
        }

        void Awake()
        {
            pulse=new MaterialPropertyBlock();
            // Request the peripheral pass under the closed lids, before the first flick.
            if(peripheral)
            {
                pulse.SetFloat("_Pulse",0);
                peripheral.SetPropertyBlock(pulse);
                prepareFrames=3;
            }
            if(!motor.ember.field || !motor.ember.field.sound)
            {
            if(!dodge) dodge=Noise(0,.32f,501);
            if(!lift) lift=Noise(1,.38f,502);
            if(!apex) apex=Noise(2,.19f,503);
            if(!land) land=Noise(3,.31f,504);
            }
            for(int i=0;i<channels.Length;i++)
            {
                var a=gameObject.AddComponent<AudioSource>();
                a.playOnAwake=false;
                a.spatialBlend=0;
                a.dopplerLevel=0;
                channels[i]=a;
            }
            for(int i=0;i<lines.Length;i++)
            {
                var line=new GameObject(i==0?"Wake ring":"Mote").AddComponent<LineRenderer>();
                line.transform.SetParent(transform,false);
                line.sharedMaterial=trailMaterial;
                line.useWorldSpace=true;
                line.positionCount=i==0?circle.Length:2;
                line.shadowCastingMode=ShadowCastingMode.Off;
                line.receiveShadows=false;
                line.enabled=false;
                lines[i]=line;
            }
        }

        void OnEnable() => motor.Feedback+=Play;
        void OnDisable()
        {
            motor.Feedback-=Play;
            if(peripheral)peripheral.enabled=false;
            foreach(var l in lines) if(l) l.enabled=false;
        }
        void OnDestroy() { foreach(var clip in temporary) if(clip) Destroy(clip); }

        void Play(MotionCue cue)
        {
            int dir=cue==MotionCue.Left?-1:cue==MotionCue.Right?1:0;
            int k=dir!=0?0:cue==MotionCue.Lift?1:cue==MotionCue.Apex?2:3;
            var a=channels[k];
            a.clip=k==0?dodge:k==1?lift:k==2?apex:land;
            a.volume=cueGain*(k==2?.32f:k==1?.74f:1);
            a.panStereo=dir*.72f;
            if(!motor.ember.field || !motor.ember.field.sound)a.Play();
            if(k==2) return;
            active=cue;
            age=0;
            var eye=motor.wake.head.transform;
            anchor=dir!=0?eye.position:motor.origin.transform.position;
            if(dir==0) anchor.y-=motor.Altitude;
            side=eye.right*(dir==0?1:dir);
            front=eye.forward;
        }

        void LateUpdate()
        {
            if(prepareFrames>0 && peripheral)
            {
                var viewer=motor.wake.head.transform;
                peripheral.transform.SetPositionAndRotation(viewer.position+viewer.forward,viewer.rotation);
                peripheral.enabled=--prepareFrames>0 && !motor.wake.Open;
            }
            if(age>1 && active==MotionCue.Lift && motor.Pilot.Airborne)
            {
                var eye=motor.wake.head.transform;
                for(int i=1;i<=12;i++)
                {
                    float phase=Mathf.Repeat(i*.618f+Time.time*1.35f,1);
                    var p=eye.position+eye.right*((i%2==0?1:-1)*(.7f+.089f*(i%4)))+
                        eye.forward*(.86f+.12f*(i%5))+Vector3.up*(1.15f-2.4f*phase);
                    var line=lines[i];
                    line.enabled=true;
                    line.startWidth=.008f;
                    line.startColor=new Color(1,.79f,.42f,.5f*Mathf.Sin(phase*Mathf.PI));
                    line.endColor=Color.clear;
                    line.SetPosition(0,p);
                    line.SetPosition(1,p+Vector3.up*.14f);
                }
                return;
            }
            if(age>1) return;
            age+=Time.unscaledDeltaTime;
            bool dash=active==MotionCue.Left || active==MotionCue.Right;
            float t=Mathf.Clamp01(age/(dash?.27f:.43f));
            if(peripheral)
            {
                peripheral.enabled=dash && !motor.settings.lowComfort && t<1;
                if(peripheral.enabled)
                {
                    peripheral.transform.SetPositionAndRotation(motor.wake.head.transform.position+motor.wake.head.transform.forward,motor.wake.head.transform.rotation);
                    pulse.SetFloat("_Pulse",Mathf.Sin(Mathf.PI*t)*(active==MotionCue.Left?-1:1));
                    peripheral.SetPropertyBlock(pulse);
                }
            }
            var color=new Color(.9f,.83f,.52f,Mathf.Sin(Mathf.PI*t)*(dash?.36f:.64f));
            for(int i=0;i<lines.Length;i++)
            {
                var l=lines[i];
                l.enabled=t<1 && (!dash || i>0 && i<10);
                if(!l.enabled) continue;
                l.startColor=color;
                l.endColor=color;
                float width=dash?.009f:i==0?.024f:.012f;
                l.startWidth=width; l.endWidth=i==0?width:width*.1f;
                if(dash && i>=6)
                {
                    var p=anchor+front*(.75f+(i-6)*.18f)+side*t*.72f;
                    p.y=FlightMath.Ground(p.x,p.z)+.16f+.15f*t;
                    l.SetPosition(0,p); l.SetPosition(1,p-side*.46f+Vector3.up*.03f);
                    l.startWidth=.09f;
                }
                else if(dash)
                {
                    Vector3 p=motor.wake.head.transform.position+front*(.78f+i*.042f)+side*(.8f+t*.68f)+Vector3.up*(i-3)*.153f;
                    l.SetPosition(0,p);
                    l.SetPosition(1,p-side*.13f+front*.035f);
                }
                else if(i==0)
                {
                    for(int j=0;j<circle.Length;j++)
                    {
                        float a=j*Mathf.PI/24;
                        var p=anchor+new Vector3(Mathf.Cos(a),0,Mathf.Sin(a))*(.2f+t*2.15f);
                        p.y=FlightMath.Ground(p.x,p.z)+.19f;
                        circle[j]=p;
                    }
                    l.SetPositions(circle);
                }
                else
                {
                    float a=i*2.4f;
                    bool trail=active==MotionCue.Lift && i%4==0;
                    var radial=new Vector3(Mathf.Cos(a),0,Mathf.Sin(a));
                    var p=anchor+radial*(.28f+i%5*.08f+t*1.24f)+Vector3.up*(.08f+
                        (trail?1.32f*t:Mathf.Sin(t*Mathf.PI)*(.16f+.048f*(i%7))));
                    l.SetPosition(0,p);
                    l.SetPosition(1,p-Vector3.up*(trail?.32f:.038f)-radial*.016f);
                }
            }
            if(t>=1) age=2;
        }
    }
}
