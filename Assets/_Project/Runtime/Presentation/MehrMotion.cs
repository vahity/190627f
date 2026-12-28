using UnityEngine;
using static UnityEngine.Mathf;

namespace Titan.Awakening
{
    // Mixamo tracks in giant space. Translation belongs to StoneKing, swing and weight to the driver.
    public sealed class MehrMotion : MonoBehaviour
    {
        public enum Take { Idle,Walk,Back,Run,Roar,Punch,Pound,Throw,Hit,Recoil,Stagger,Fall,Rise }
        public Animator driver;
        public Transform[] tracks;
        public Transform visualRoot;
        [System.Serializable] public struct Socket
        {
            public Transform source,recipient;
            public Vector3 localOffset,rotationOffset;
        }
        public Socket[] replacementBindings=System.Array.Empty<Socket>();
        void LateUpdate()
        {
            if(!visualRoot.gameObject.activeInHierarchy)return;
            foreach(var pair in replacementBindings)
                if(pair.source && pair.recipient)
                    pair.recipient.SetPositionAndRotation(pair.source.TransformPoint(pair.localOffset),
                        pair.source.rotation*Quaternion.Euler(pair.rotationOffset));
        }
        public AnimationCurve[] reactions;
        [Range(.2f,1)] public float influence=.91f;
        [Range(.08f,.48f)] public float blendTime=.22f;
        public float roarDuration=4.5f;
        readonly int[] states=new int[13];
        readonly Vector3[] now=new Vector3[12],from=new Vector3[12];
        int current=-1,variant;
        Animator overlay;
        readonly Transform[] hurtBones=new Transform[12];
        readonly Vector3[] rest=new Vector3[12];
        float hurtAge=2;
        public int Mask {get;private set;}
        public float PhaseTime {get;private set;}
        public void Impact()
        {
            if(hurtAge<.38f)return;
            hurtAge=0;
            variant=variant==(int)Take.Hit?(int)Take.Recoil:(int)Take.Hit;
            overlay.Play(states[variant],0,0);
            overlay.Update(0);
            for(int i=0;i<rest.Length;i++)rest[i]=hurtBones[i].localPosition;
        }
        public void Clear(){current=-1;hurtAge=2;}
        float age;
        public int Samples {get; private set;}
        public Take Active=>(Take)current;
        void Awake()
        {
            for(int i=0;i<states.Length;i++)states[i]=Animator.StringToHash("Base Layer."+((Take)i).ToString());
            driver.applyRootMotion=false;
            driver.cullingMode=AnimatorCullingMode.AlwaysAnimate;
            driver.speed=0;
            overlay=Instantiate(driver,driver.transform.parent);
            overlay.name="Mixamo | localized additive";
            overlay.speed=0;
            overlay.cullingMode=AnimatorCullingMode.AlwaysAnimate;
            for(int i=0;i<tracks.Length;i++)hurtBones[i]=overlay.transform.Find(tracks[i].name);
#if UNITY_EDITOR
            Debug.Log($"[009] Generic driver avatar={driver.avatar!=null} tracks={tracks.Length} layers={driver.layerCount} culling={driver.cullingMode} root={driver.applyRootMotion} unbound={System.Array.FindIndex(hurtBones,x=>!x)}");
#endif
        }
        public void Sample(Take take,float phase)
        {
            if(!driver || !driver.isActiveAndEnabled)return;
            int id=(int)take;
            if(id!=current)
            {
                age=current<0?blendTime:0;
                current=id;System.Array.Copy(now,from,now.Length);
            }
            PhaseTime=Clamp(phase,0,.99997f);
            driver.Play(states[id],0,PhaseTime);
            driver.Update(0);
            age+=Min(.06f,Time.deltaTime);
            float t=SmoothStep(0,1,age/blendTime);
            for(int i=0;i<now.Length;i++)now[i]=Vector3.Lerp(from[i],tracks[i].localPosition,t);
            if(now[1].sqrMagnitude>.16f && driver.GetCurrentAnimatorStateInfo(0).fullPathHash==states[id])
            { Samples++;Mask|=1<<id; }
            if(hurtAge<1)
            {
                hurtAge=Min(1,hurtAge+Time.deltaTime/.95f);
                overlay.Play(states[variant],0,hurtAge*.999f);overlay.Update(0);
                if(overlay.GetCurrentAnimatorStateInfo(0).fullPathHash==states[variant])Mask|=1<<variant;
                if(take==Take.Fall || take==Take.Rise)return;
                float gain=Sin(PI*hurtAge)*(take==Take.Punch || take==Take.Pound || take==Take.Throw?.17f:.55f);
                for(int i=1;i<10;i++)
                    if(i!=6 && i!=7)now[i]+=(hurtBones[i].localPosition-rest[i])*gain;
            }
        }
        public Vector3 Elbow(int i)=>now[5+i*4];
        public Vector3 Knee(int i)=>now[7+i*4];
        public float Clearance(int i)=>Clamp01((now[6+i*4].y+.93f)*3.9f);
        public float Rise=>Clamp01(now[0].y/.87f);
        public float Knock(int i,float t)=>reactions[i%reactions.Length].Evaluate(t);
        public void Apply(StoneKing b,ref float lean,ref float lift,ref float sway,Vector3[] wrists,float pinLeft,float pinRight)
        {
            if(now[1].sqrMagnitude<.16f)return;
            float w=influence;
            // The adapter stores rest-normalized directions, not human translations.
            float back=Atan2(now[1].z,now[1].y)*Rad2Deg;
            bool falling=Active==Take.Fall;
            float mask=Min(pinLeft,pinRight);
            lean=Lerp(lean,Clamp(back,falling?-90:-57,falling?93:28),w*(1-mask)*.61f);
            lift+=Clamp(now[0].y*9,falling?-8:-2.3f,1.35f)*w*(1-mask);
            sway+=Clamp(now[2].y*3,-1.12f,1.12f)*w;
            for(int i=0;i<2;i++)
            {
                float side=i==0?-1:1;
                Vector3 shoulder=Quaternion.Euler(lean,0,0)*new Vector3(side*7.1f,11,0)+new Vector3(sway,12+lift,0);
                var limb=now[4+i*4];
                var rotation=Quaternion.FromToRotation(Vector3.down,limb.normalized);
                var reach=rotation*Vector3.down*(12.84f*Min(1,limb.magnitude));
                var point=shoulder+reach;
                if(point.z>-6 && point.y<22)point.x=side*Max(8.7f,side*point.x);
                point.y=Max(2.6f,point.y);
                wrists[i]=Vector3.Lerp(wrists[i],b.rig.TransformPoint(point),w*(1-(i==0?pinLeft:pinRight)));
            }
        }
        public Vector3 ClearBelly(StoneKing b,Vector3 position,int side,float radius)
        {
            var p=b.torso.InverseTransformPoint(position);
            Vector3 center=new Vector3(0,4.35f,-.87f);
            Vector3 v=p-center;
            float ax=6.4f+radius,ay=6.6f+radius,az=5.8f+radius;
            if(v.y<-ay || v.y>ay)return position;
            float safe=1-v.y*v.y/(ay*ay)-v.z*v.z/(az*az);
            if(safe<=0 || Abs(v.x)>=ax*Sqrt(safe))return position;
            if(v.z< -3 && Abs(v.x)<4.5f)
                p.z=center.z-az*Sqrt(Max(0,1-v.x*v.x/(ax*ax)-v.y*v.y/(ay*ay)));
            else p.x=side*ax*Sqrt(safe);
            return b.torso.TransformPoint(p);
        }
        public void Follow(StoneKing b,float weight)
        {
            if(now[3].sqrMagnitude<.1f)return;
            var gaze=now[3];
            float pitch=Clamp(Asin(Clamp(gaze.y,-1,1))*Rad2Deg,-38,30);
            float yaw=Clamp(Atan2(-gaze.x,-gaze.z)*Rad2Deg,-44,44);
            b.head.rotation=Quaternion.Slerp(b.head.rotation,b.rig.rotation*Quaternion.Euler(pitch-16,yaw,0),weight*influence);
        }
    }
}
