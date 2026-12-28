using UnityEngine;
using UnityEngine.XR.Hands;
using Joint=UnityEngine.XR.Hands.XRHandJointID;

namespace Titan
{
    // One persistent joint buffer per side. The Editor replay supplies poses at this boundary.
    public sealed class HandDecoder
    {
        readonly Pose[] poses=new Pose[Joint.EndMarker.ToIndex()];
        uint mask;
        Vector3 previous;
        double last;
        PinchGate pinch;
        public void Clear() => mask=0;
        public void Reset() { Clear(); pinch=default; last=0; }

        public void Put(Joint id,Pose p)
        {
            if(!(p.position.sqrMagnitude<10000 && Quaternion.Dot(p.rotation,p.rotation)>.95f &&
                Quaternion.Dot(p.rotation,p.rotation)<1.05f)) return;
            int k=id.ToIndex();
            poses[k]=p;
            mask|=1u<<k;
        }
        public void Collect(XRHand hand,bool updated)
        {
            Clear();
            if(!updated || !hand.isTracked) return;
            for(int i=0;i<poses.Length;i++)
            {
                var id=XRHandJointIDUtility.FromIndex(i);
                if(hand.GetJoint(id).TryGetPose(out var pose)) Put(id,pose);
            }
        }

        bool Get(Joint id,out Vector3 p)
        {
            int k=id.ToIndex();
            p=poses[k].position;
            return (mask & (1u<<k))!=0;
        }

        public HandFrame Decode(Transform space,bool tracked,bool right,uint epoch,double now,int frame)
        {
            var h=new HandFrame {tracked=tracked,epoch=epoch,sampleTime=now,sampleFrame=frame};
            for(uint m=mask;m!=0;m&=m-1) ++h.validJoints;
            if(!tracked || !Get(Joint.Palm,out var center)) { last=0; pinch=default; return h; }
            var rotation=poses[Joint.Palm.ToIndex()].rotation;
            h.valid=true;
            if(now>last && now-last<.10 && last>0) h.rawSpeed=Vector3.Distance(previous,center)/(float)(now-last);
            previous=center;
            last=now;
            h.localPalm=center;
            h.palm=new Pose(space.TransformPoint(center),space.rotation*rotation);
            // Wrist-to-middle cross little-to-index is dorsal on the left.
            // XR Hands defines the palm face as -Y, so both branches must use +Y.
            h.outward=rotation*Vector3.up;
            bool wristOK=Get(Joint.Wrist,out var wrist);
            if(wristOK && Get(Joint.MiddleProximal,out var mid) && Get(Joint.IndexProximal,out var a)
                && Get(Joint.LittleProximal,out var b) &&
                Awakening.FlightMath.LeftNormal(wrist,mid,a,b,out var normal))
                h.outward=right?-normal:normal;

            float size=wristOK && Get(Joint.MiddleProximal,out var basePoint)?
                Mathf.Clamp(Vector3.Distance(wrist,basePoint),.055f,.115f):.085f;
            for(int i=0;i<4;i++)
            {
                var start=Joint.IndexProximal+i*5;
                if(!Get(start,out var root) || !Get(start+1,out var bend) || !Get(start+3,out var tip)) continue;
                var first=bend-root;
                var last=tip-bend;
                if(first.sqrMagnitude<.000025f || last.sqrMagnitude<.000016f) continue;
                float curl=Mathf.InverseLerp(.85f,-.35f,Vector3.Dot(first.normalized,last.normalized));
                float near=Mathf.InverseLerp(1.13f,.46f,Vector3.Distance(center,tip)/size);
                float score=near*.56f+curl*.44f;
                h.curl+=score;
                if(score>=.5f) ++h.curledFingers;
                if(score<.34f) ++h.openFingers;
                ++h.fingers;
            }
            if(h.fingers!=0) h.curl/=h.fingers;
            h.curlValid=h.fingers>=2;
            h.open=h.openFingers>=2 && h.openFingers*2>=h.fingers && !h.Fist;
            if(Get(Joint.ThumbTip,out var thumb) && Get(Joint.IndexTip,out var index))
            {
                h.pinchPoint=space.TransformPoint((thumb+index)*.5f);
                h.pinching=pinch.Sample(!h.Fist,Vector3.Distance(thumb,index),now);
                h.armed=pinch.Armed;
            }
            else pinch=default;
            return h;
        }
    }
}
