using UnityEngine;

namespace Titan.Awakening
{
    public sealed class ThrowGesture
    {
        readonly Stroke stroke=new Stroke();
        public bool Charged {get; private set;}
        public float Speed => stroke.Speed;
        public string Reason {get; private set;}
        public Quaternion Basis {get; private set;}
        public Vector3 Direction {get; private set;}
        Vector3 launch;
        double punched,started;
        public float Power {get;private set;}
        public float ReleasedPower {get;private set;}
        bool ready;

        uint epoch;

        public void Clear()
        {
            ready=Charged=false;
            Power=ReleasedPower=0;
            launch=default;
            stroke.Clear();
        }

        public bool Read(HandFrame hand,bool valid,Quaternion heading,HoverSettings s)
        {
            Reason=null;
            if(!valid || !hand.valid || !hand.curlValid || epoch!=hand.epoch)
            {
                epoch=hand.epoch;
                Clear();
                Reason=!hand.tracked?"Lost":"Palm / fingers";
                return false;
            }
            if(!Charged)
            {
                if(hand.open) ready=true;
                if(!ready || !hand.Fist)return false;
                started=hand.sampleTime;ready=false;
                Basis=heading;
                Charged=true;
                stroke.Clear();
            }
            Power=Mathf.Clamp01((float)(hand.sampleTime-started)*.5f);
            Vector3 local=Quaternion.Inverse(Basis)*hand.localPalm;
            if(!stroke.Push(local,hand.sampleTime))
            {
                Clear(); Reason="Pose jump"; return false;
            }
            var reach=stroke.Displacement(.28,false);
            if(reach.z>=s.punch && reach.z>=reach.magnitude*.55f && reach.z>launch.z)
            {
                launch=reach;
                punched=hand.sampleTime;
            }
            if(hand.sampleTime-punched>s.release) launch=default;
            if(!hand.open) return false;
            bool fire=launch.z>0;
            if(!fire) Reason="Punch first";
            Direction=Basis*launch.normalized;
            float amount=Power;
            Clear();
            ReleasedPower=fire?amount:0;
            ready=true;
            return fire;
        }
    }
}
