using UnityEngine;

namespace Titan.Film
{
    // Implement on the isolated film player. Units are metres and simulation seconds.
    public interface IAtaTake
    {
        Vector3 Position { get; }
        Vector3 ApproachPoint { get; }
        Vector3 AimPoint(int zone); // 0 chest, 1 belly, 2 shoulder, 3 head
        bool CanAim(Vector3 point);
        bool BattleStarted { get; }
        bool CanDamage { get; }
        bool BossDead { get; }
        bool PlayerDead { get; }
        float BossHP { get; }
        float TimeToIncomingHit { get; } // infinity outside threatened region
        Vector3 SafeVelocity(Vector3 requested);
        void Drive(Vector3 velocity, Vector3 aimWorld, float dt);
        bool Dodge(int side);
        bool BeginCharge();
        bool PunchRelease(Vector3 aimWorld);
        void CancelCharge();
        void Finish(bool victory, float seconds);
    }

    [DisallowMultipleComponent]
    public sealed class AtaFilmPilot : MonoBehaviour
    {
        [SerializeField] MonoBehaviour binding;
        [SerializeField] float targetKillTime = 101f;
        [SerializeField] float timeLimit = 119f;
        [SerializeField] int seed = 109;
        IAtaTake a;
        System.Random random;
        float t, nextShot, nextDodge, nextTurn, hold, release, endAt;
        int side, shots, zone;
        bool charging, done;
        float Range(float min,float max) => Mathf.Lerp(min,max,(float)random.NextDouble());
        static Vector3 Flat(Vector3 v) => Vector3.ProjectOnPlane(v,Vector3.up);
        public void RestartTake()
        {
            if(charging && a!=null) a.CancelCharge();
            a=binding as IAtaTake;
            if(a==null){ Debug.LogError("Bind the film adapter before recording.",this);enabled=false;return; }
            random=new System.Random(seed);
            t=nextShot=nextDodge=nextTurn=hold=release=endAt=0;
            side=1;shots=zone=0;charging=done=false;
        }
        void Start()=>RestartTake();
        void OnDisable(){ if(charging && a!=null) a.CancelCharge();charging=false; }
        void FixedUpdate()
        {
            if(done || a==null) return;
            float dt=Time.fixedDeltaTime;t+=dt;
            if(a.PlayerDead || a.BossDead || t>=timeLimit || endAt>0)
            {
                if(charging){a.CancelCharge();charging=false;}
                if(endAt==0) endAt=Mathf.Min(timeLimit,t+6);
                if(t>=endAt){done=true;a.Finish(a.BossDead && !a.PlayerDead,t);}
                return;
            }
            if(!a.BattleStarted)
            {
                Vector3 goal=a.ApproachPoint;
                Vector3 v=Flat(goal-a.Position);
                float pace=Mathf.SmoothStep(0,7,Mathf.Clamp01((t-4)/2));
                a.Drive(a.SafeVelocity(v.normalized*Mathf.Min(v.magnitude*2,pace)),goal,dt);
                return;
            }
            if(t>=nextTurn){side=-side;nextTurn=t+Range(2.4f,5.4f);}
            Vector3 delta=Flat(a.AimPoint(0)-a.Position);
            Vector3 forward=delta.normalized;
            float radial=Mathf.Clamp((delta.magnitude-26)*.65f,-8,6);
            Vector3 lateral=Vector3.Cross(Vector3.up,forward);
            Vector3 motion=forward*radial+lateral*(side*(3.3f+1.6f*Mathf.Sin(1.7f*t)));
            float threat=a.TimeToIncomingHit;
            if(threat>=0 && threat<.42f && t>=nextDodge && (a.Dodge(side)||a.Dodge(-side))) nextDodge=t+1.25f;
            Vector3 aim=a.AimPoint(zone);
            if(!a.CanAim(aim)) aim=a.AimPoint(0);
            a.Drive(a.SafeVelocity(motion),aim,dt);
            if(!charging)
            {
                if(!a.CanDamage || t<nextShot || !a.CanAim(aim)) return;
                float budget=(targetKillTime-t)/Mathf.Max(1,Mathf.Ceil(a.BossHP/50f));
                zone=random.Next(4);
                hold=budget>2.65f && shots%4==0 ? Range(.23f,.65f):2.02f;
                charging=a.BeginCharge();
                if(charging) release=t+hold;
                return;
            }
            if(t<release) return;
            if(a.CanDamage && a.CanAim(aim) && a.PunchRelease(aim))
            {
                ++shots;charging=false;
                float slack=targetKillTime-t-2.25f*Mathf.Ceil(a.BossHP/50f);
                nextShot=t+(slack>3 ? Range(.32f,.74f):.12f);
            }
            else if(t>release+2){a.CancelCharge();charging=false;nextShot=t+.1f;}
        }
    }
}
