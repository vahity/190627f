using UnityEngine;

namespace Titan.Awakening
{
    // One bank per supplied folder. Player transients are panned, world sources use metres.
    public sealed class CombatSound : MonoBehaviour
    {
        [System.Serializable] public class Bank
        {
            public AudioClip[] clips;
            [Range(0,1)] public float gain=.38f;
            public float cooldown=.085f;
            float next;
            int last=-1;
            public AudioClip Pick()
            {
                if(clips==null || clips.Length==0 || Time.time<next)return null;
                int index=Random.Range(0,clips.Length);
                if(index==last)index=(index+1)%clips.Length;
                for(int n=0;n<clips.Length;n++,index=(index+1)%clips.Length)
                    if(clips[index]){last=index;next=Time.time+cooldown;return clips[index];}
                return null;
            }
        }
        public Bank BattleRumble,Collapse,Dash,FireCast,FireCharge,FireImpact,FistSlam,Footfall,Landing,Leap,RockBreak,TreeBreak;
        public BattleField field;
        [Range(0,1)] public float effects=.88f;
        readonly AudioSource[] voices=new AudioSource[12],air=new AudioSource[EmberFlight.Capacity];
        AudioSource charging;
        bool charged;
        int cursor;
        AudioSource Source(string id)
        {
            var s=new GameObject(id).AddComponent<AudioSource>();
            s.transform.SetParent(transform,false);
            s.playOnAwake=false;s.rolloffMode=AudioRolloffMode.Linear;
            s.minDistance=9;s.maxDistance=149;s.dopplerLevel=0;
            return s;
        }
        void Awake()
        {
            for(int i=0;i<voices.Length;i++)voices[i]=Source("World transient");
            for(int i=0;i<air.Length;i++)air[i]=Source("Fire flight");
            charging=Source("Palm");
        }
        void OnEnable()
        {
            field.flight.Released+=Shoot;field.flight.Impact+=Hit;
            field.Motor.Feedback+=Player;field.Motor.wake.WakeCue+=Wake;
        }
        void OnDisable()
        {
            field.flight.Released-=Shoot;field.flight.Impact-=Hit;
            field.Motor.Feedback-=Player;field.Motor.wake.WakeCue-=Wake;
            ResetVoices();
        }
        public void ResetVoices()
        {
            foreach(var v in voices)if(v)v.Stop();
            foreach(var v in air)if(v)v.Stop();
            if(charging)charging.Stop();
            charged=false;
        }
        public void Play(Bank bank,Vector3 position,float gain=1,bool local=false,float pan=0,float pitch=1,double when=0)
        {
            var c=bank?.Pick();
            if(!c)return;
            var s=voices[cursor++%voices.Length];
            s.Stop();s.clip=c;s.transform.position=position;
            s.spatialBlend=local?0:1;s.panStereo=pan;
            s.volume=effects*gain*bank.gain;s.pitch=pitch*Random.Range(.92f,1.04f);
            if(when>AudioSettings.dspTime)s.PlayScheduled(when);else s.Play();
        }
        void Wake(double when)=>Play(BattleRumble,default,.18f,true,0,.68f,when);
        void Player(MotionCue cue)
        {
            if(cue==MotionCue.Left || cue==MotionCue.Right)Play(Dash,default,1,true,cue==MotionCue.Left?-.79f:.79f);
            if(cue==MotionCue.Lift)Play(Leap,default,1,true);
            if(cue==MotionCue.Land)Play(Landing,default,.96f,true);
        }
        void Shoot(int index)
        {
            var b=field.flight.Get(index);
            Play(FireCast,b.point,1+b.charge*.65f,false,0,1.14f-b.charge*.33f);
            var s=air[index];s.Stop();
            s.clip=Dash.Pick();s.transform.position=b.point;
            s.volume=effects*.17f;s.spatialBlend=1;s.pitch=1.27f;
            if(s.clip)s.Play();
        }
        void Hit(EmberHit h)=>Play(FireImpact,h.point,1.08f+h.charge*.48f,false,0,1.08f-h.charge*.31f);
        void LateUpdate()
        {
            var m=field.Motor;
            if(m.Throw.Charged!=charged)
            {
                charged=m.Throw.Charged;
                charging.Stop();
                if(charged)
                {
                    charging.clip=FireCharge.Pick();
                    charging.loop=true;charging.spatialBlend=1;charging.volume=effects*FireCharge.gain;
                    if(charging.clip)charging.Play();
                }
            }
            if(charged)charging.pitch=.74f+m.Throw.Power*.63f;
            if(charged)charging.transform.position=m.origin.CameraFloorOffsetObject.transform.TransformPoint(m.Right.localPalm);
            for(int i=0;i<air.Length;i++)
            {
                if(!air[i].isPlaying)continue;
                var b=field.flight.Get(i);
                air[i].transform.position=b.point;
                if(b.life<=0)air[i].Stop();
            }
        }
    }
}
