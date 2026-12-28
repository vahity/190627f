using UnityEngine;

namespace Titan.Awakening
{
    [Unity.Scripting.LifecycleManagement.AutoStaticsCleanup]
    public static partial class FlightMath
    {
        public const float Radius = 80f;
        public static bool Walkable(float ground,float next,float run)
        {
            float rise=Mathf.Abs(next-ground);
            return float.IsFinite(rise) && rise<=(scars ? .52f : .12f) && rise<=run*(scars ? 2.45f : .65f)+.002f;
        }

        public static bool LeftNormal(Vector3 wrist, Vector3 middle, Vector3 index, Vector3 little, out Vector3 n)
        {
            Vector3 a = middle - wrist, b = index - little;
            Vector3 cross = Vector3.Cross(a, b);
            n = Vector3.zero;
            if (!(a.sqrMagnitude > .000004f && b.sqrMagnitude > .000004f &&
                cross.sqrMagnitude > .03f * a.sqrMagnitude * b.sqrMagnitude)) return false;
            n = cross / cross.magnitude;
            return n.sqrMagnitude > .99f;
        }

        // This surface is also sampled by the meadow mesh and plant authoring code.
        internal static ScarField scars;
        public static float Ground(float x,float z) => Bed(x,z)+(scars?scars.Depth(x,z):0);
        public static float Bed(float x,float z)
        {
            float edge=Mathf.Max(Mathf.Abs(x),Mathf.Abs(z));
            float ridge=Mathf.SmoothStep(0,1,(Mathf.Abs(x)-5)/14)*Mathf.SmoothStep(0,1,(z-6)/12);
            float hill=ridge*(1.1f+.76f*Mathf.Sin(x*.18f+z*.13f)+.67f*Mathf.Cos(z*.29f-x*.083f));
            float y=hill+Mathf.SmoothStep(0,1,(edge-3)/12)*(.19f*Mathf.Sin(.098f*x)*Mathf.Cos(.113f*z)
                +.08f*Mathf.Sin(.23f*x+.156f*z));
            float pad=Mathf.SmoothStep(0,1,(z-64)/8)*Mathf.SmoothStep(0,1,(18-Mathf.Abs(x+6.6f))/4.6f);
            float street=-.038f+.198f*Mathf.SmoothStep(0,1,(z-74.34f)/.56f);
            return Mathf.Lerp(y,street,pad)-8*Mathf.SmoothStep(0,1,(edge-86)/2);
        }
        internal static float LegacyBed(float x, float z)
        {
            float r = Mathf.Sqrt(x*x + z*z);
            float bank=Mathf.Clamp01((r-2)/12);
            float slope=z<=0?0:z<2?z*z*.25f:z-1;
            float roll=.29f*Mathf.Sin(x*.32f+z*.16f)+.21f*Mathf.Cos(z*.37f-x*.13f);
            return bank*roll-.475f*slope-39*Mathf.SmoothStep(0,1,(r-18)/6);
        }

        public static Vector3 Limit(Vector3 position, Vector3 delta)
        {
            return new Vector3(Mathf.Clamp(position.x+delta.x,-Radius,Radius),position.y,
                Mathf.Clamp(position.z+delta.z,-Radius,Radius));
        }
    }

    public sealed class FlightLesson
    {
        public int Stage { get; private set; }
        public bool Complete => Stage>=5;
        public float Age {get; private set;}
        public float Success {get; private set;}
        public bool Acknowledged {get; private set;}
        float travel;
        public void Reset() { Stage=0; Age=Success=travel=0; Acknowledged=false; }
        public void Skip() { Stage=5; Success=0; }
        public bool Tick(float dt,float metres,MotionCue action)
        {
            if(Complete) return false;
            if(Success>0)
            {
                if((Success-=dt)<=0)
                {
                    Stage++;
                    Age=travel=0;
                    Acknowledged=false;
                    return Complete;
                }
                return false;
            }
            travel+=metres;
            Age+=dt;
            bool done=Stage==0?travel>.22f:Stage==1?action==MotionCue.Right || action==MotionCue.Left:
                Stage==2?action==MotionCue.Lift:Stage==3?action==MotionCue.Turn:action==MotionCue.Fire;
            if(done || Age>=9)
            {
                Acknowledged=done;
                Success=.85f;
            }
            return false;
        }
    }
}
