#if UNITY_EDITOR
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

    [DisallowMultipleComponent,DefaultExecutionOrder(-78)]
    public sealed class AtaFilmPilot : MonoBehaviour
    {
        public MonoBehaviour binding;
        [SerializeField] float targetKillTime = 100f;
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
            random=new System.Random(seed);UnityEngine.Random.InitState(seed);
            t=nextShot=nextDodge=nextTurn=hold=release=endAt=0;
            side=1;shots=zone=0;charging=done=false;
        }
        public float Seconds=>t;
        public float ReleaseIn=>charging?release-t:10;
        public bool Stopped=>endAt>0;
        bool started;
        float blocked,rearmAt,lastLaunch;
        void OnDisable(){ if(charging && a!=null) a.CancelCharge();charging=false; }
        void Update()
        {
            var take=(DawnTake)binding;
            if(done || !take.Running)return;
            if(!started){RestartTake();started=true;}
            float dt=Time.deltaTime;
            if(dt<=0)return;
            t+=dt;
            if(charging && !take.ChargingHand)
            {
                charging=false;rearmAt=t+.105f;
                Debug.LogWarning($"[010] hand rearm at {t:F2}");
            }
            if(a.PlayerDead || a.BossDead || t>=timeLimit || endAt>0)
            {
                if(charging){a.CancelCharge();charging=false;}
                if(endAt==0){endAt=t+(a.BossDead?6:0);take.Halt();}
                if(t>=endAt){done=true;a.Finish(a.BossDead && !a.PlayerDead,t);}
                return;
            }
            if(!a.BattleStarted || !a.CanDamage)
            {
                Vector3 goal=a.ApproachPoint;
                Vector3 v=Flat(goal-a.Position);
                float pace=Mathf.SmoothStep(0,6.1f,Mathf.Clamp01((t-4)/2));
                a.Drive(a.SafeVelocity(v.normalized*Mathf.Min(v.magnitude*3,pace)),goal,dt);
                if(!a.BattleStarted && t>21){done=true;take.Fail("stuck on approach");return;}
                if(t>5.25f && t<8.5f && !take.PropGone)
                {
                    if(!charging && t>=rearmAt){charging=a.BeginCharge();release=t+.87f;}
                    if(charging && t>=release)
                    {
                        if(!a.PunchRelease(take.PropPoint))a.CancelCharge();
                        charging=false;rearmAt=t+.105f;
                    }
                }
                else if(charging){a.CancelCharge();charging=false;}
                return;
            }
            if(t>=nextTurn){side=-side;nextTurn=t+Range(3.1f,5.6f);}
            Vector3 delta=Flat(a.AimPoint(0)-a.Position);
            Vector3 forward=delta.normalized;
            float radial=Mathf.Clamp((delta.magnitude-23)*.77f,-8,6);
            Vector3 lateral=Vector3.Cross(Vector3.up,forward);
            float threat=a.TimeToIncomingHit;
            if(threat>=0 && threat<.55f && t>=nextDodge && (a.Dodge(side)||a.Dodge(-side)))nextDodge=t+1.23f;
            Vector3 motion=forward*radial+lateral*(side*(3.25f+1.3f*Mathf.Sin(1.7f*t)));
            Vector3 aim=a.AimPoint(zone);
            bool line=a.CanAim(aim);
            for(int j=0;!line && j<4;j++){aim=a.AimPoint(j);line=a.CanAim(aim);}
            blocked=line?0:blocked+dt;
            if(blocked>.45f)motion=forward*4+lateral*(7*side);
            if(blocked>7){done=true;take.Fail("no clear target after rerouting");return;}
            a.Drive(a.SafeVelocity(motion),aim,dt);
            if(!charging)
            {
                if(t<rearmAt || t<nextShot && !take.Recovering)return;
                float budget=(targetKillTime-t)/Mathf.Max(1,Mathf.Ceil(a.BossHP/50f));
                zone=random.Next(4);
                hold=budget>2.66f && shots%6==2?Range(.63f,.91f):2.035f;
                charging=a.BeginCharge();
                if(charging)release=t+hold;
                else rearmAt=t+.105f;
                return;
            }
            if(t<release)return;
            if(!line)
            {
                if(t>release+.48f)
                {
                    zone=0;
                    if(t>release+1.25f && nextTurn>t+2)nextTurn=t+1.1f;
                }
                return;
            }
            if(a.PunchRelease(aim))
            {
                ++shots;charging=false;rearmAt=t+.075f;
                if(lastLaunch>0)Debug.Log($"[010] interval {t-lastLaunch:F2}s");
                lastLaunch=t;
                float slack=targetKillTime-t-2.23f*Mathf.Ceil(a.BossHP/50f);
                nextShot=t+(slack>3?Range(.30f,.51f):.095f);
            }
            else
            {
                Debug.LogWarning($"[010] punch rejected at {t:F2} ({take.field.Motor.Throw.Reason}), opening palm");
                a.CancelCharge();charging=false;rearmAt=t+.105f;
            }
        }
    }
}
#endif
