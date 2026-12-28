#if UNITY_EDITOR
using UnityEngine;
using Titan.Awakening;
using static UnityEngine.Mathf;

namespace Titan.Film
{
    [DefaultExecutionOrder(-74)]
    public sealed class DawnTake : MonoBehaviour,IAtaTake
    {
        public BattleField field;
        public Camera lens;
        public AtaFilmPilot pilot;
        public FilmActor actor;
        public FilmLook look;
        public PracticeTarget urn;
        public bool continuousPOV;
        public bool Running{get;private set;}
        public bool Complete{get;private set;}
        public bool Victory{get;private set;}
        public string Error{get;private set;}
        public StoneKing King=>field.king;
        FlightMotor M=>field.Motor;
        public Vector3 Position=>M.origin.transform.position;
        public Vector3 Eye=>M.wake.head.transform.position;
        public Vector3 ApproachPoint=>field.kia.Garage-Vector3.forward*31;
        public bool BattleStarted=>field.kia.Started;
        public bool CanDamage=>BattleStarted && King.State!=StoneKing.Phase.Quake && King.State!=StoneKing.Phase.Rise && !BossDead;
        public bool Recovering=>King.State==StoneKing.Phase.Recover || King.State==StoneKing.Phase.Stagger;
        public bool BossDead=>King.duel.Boss<=0;
        public bool PlayerDead=>King.duel.Player<=0;
        public float BossHP=>King.duel.Boss;
        public bool PropGone=>urn.Broken;
        public Vector3 PropPoint=>urn.surface.bounds.center;
        public float LastShot{get;private set;}=-10;
        public float LastHit{get;private set;}=-10;
        public Vector3 Impact{get;private set;}
        public float LastDash{get;private set;}=-10;
        public Vector3 Forward{get;private set;}=Vector3.forward;
        public Vector3 Sight{get;private set;}
        public float Seconds=>pilot.Seconds;
        public float DeathTime{get;private set;}=-1;
        public int Hits{get;private set;}
        public float TimeToIncomingHit
        {
            get
            {
                if(King.Charging)return Flat(King.rig.position-Position).magnitude<12?.31f:float.PositiveInfinity;
                float r=Flat(Position-King.CommittedPoint).magnitude;
                return r<10 || King.Attack==StoneKing.Move.Quake?Max(0,King.ContactIn):float.PositiveInfinity;
            }
        }
        Collider[] zones;
        readonly RaycastHit[] rays=new RaycastHit[64];
        Vector3 velocity,lastBase,anchor;
        Vector3 dashAxis,stroke;
        int dash,frame=-1,previousHP;
        bool leap,jumped,holding,needsOpen=true;
        public bool ChargingHand=>holding && M.Throw.Charged;
        float jam;
        StoneKing.Phase state;
        static Vector3 Flat(Vector3 p)=>Vector3.ProjectOnPlane(p,Vector3.up);
        void Start()
        {
            var bones=new[]{King.torso,King.torso,King.arms[0],King.head};
            zones=new Collider[bones.Length];
            for(int j=0;j<bones.Length;j++)zones[j]=bones[j].GetComponentInChildren<Collider>(true);
            field.flight.Impact+=Contact;
            previousHP=King.duel.Boss;
            M.wake.head.transform.position=Position+Vector3.up*1.63f;
            if(M.Pilot==null)M.ResetTravel();
            Sight=Eye+Vector3.forward*20;
            look.Warm(this);
        }
        void OnDestroy(){if(field && field.flight)field.flight.Impact-=Contact;}
        void Contact(EmberHit hit)
        {
            bool damaged=King.duel.Boss<previousHP;
            if(damaged){Hits++;LastHit=Seconds;Impact=hit.point;}
            Debug.Log($"[010] {Seconds:F2}s contact {hit.material} damage={previousHP-King.duel.Boss} ATA={BossHP} player={King.duel.Player} prop={PropGone}");
            previousHP=King.duel.Boss;
        }
        public void Roll()
        {
            if(Running || Complete)return;
            Running=true;
            M.wake.StartFilm();
            M.Lesson.Skip();
            field.flight.Clear();
            field.visuals.ClearEffects();
            field.effects.Clear();
            look.Begin();
            Debug.Log($"[010] rolling dt={Time.captureDeltaTime:F5} physics={Time.fixedDeltaTime:F5} stereo={lens.stereoTargetEye} avatar={actor.wrist.name}");
        }
        public Vector3 AimPoint(int zone)
        {
            var c=zones[zone]?zones[zone]:zones[0];
            var p=c?c.bounds.center:King.rig.position+Vector3.up*17;
            if(c && zone<2)p.y+=c.bounds.extents.y*(zone==0?.23f:-.22f);
            float lead=Clamp((p-Eye).magnitude/M.settings.projectileSpeed,0,.39f);
            return p+velocity*lead;
        }
        public bool CanAim(Vector3 point)
        {
            if(!CanDamage)return false;
            var from=actor.Palm;
            var d=point-from;
            float closest=d.magnitude+9;
            int n=Physics.SphereCastNonAlloc(from,.23f,d.normalized,rays,closest,EmberFlight.ImpactMask,QueryTriggerInteraction.Ignore);
            bool sees=false;
            for(int j=0;j<n;j++)
            {
                var h=rays[j];
                if(h.distance>=closest || h.transform.IsChildOf(M.origin.transform))continue;
                if(h.collider.gameObject.layer==0 && !h.collider.GetComponentInParent<PracticeTarget>())continue;
                closest=h.distance;sees=h.collider.transform.IsChildOf(King.rig);
            }
            return sees;
        }
        Vector3 Sweep(Vector3 step)
        {
            var low=Position+Vector3.up*(.33f-M.Altitude);
            return M.Slide(low,Eye,step);
        }
        public Vector3 SafeVelocity(Vector3 requested)
        {
            if(requested.sqrMagnitude<.02f)return default;
            if(!BattleStarted)
            {
                float path=1.6f*Sin(.095f*(Position.z+2.7f));
                requested.x=Clamp((path-Position.x)*1.6f,-3.6f,3.6f);
            }
            var p=Position;
            if(Flat(p-anchor).sqrMagnitude>.26f){anchor=p;jam=0;}else jam+=Time.deltaTime;
            if(jam>.68f)requested=Quaternion.Euler(0,jam<2?68:-68,0)*requested;
            float high=-100;Vector3 best=default;
            for(int j=0;j<7;j++)
            {
                float angle=(j%2==0?1:-1)*((j+1)/2)*33;
                var dir=Quaternion.Euler(0,angle,0)*requested.normalized;
                var q=p+dir*1.6f;
                if(Abs(q.x)>78 || Abs(q.z)>78)continue;
                var safe=Sweep(dir*1.6f);
                float rise=Abs(FlightMath.Ground(q.x,q.z)-FlightMath.Ground(p.x,p.z));
                float value=Vector3.Dot(dir,safe)-rise*.44f-Abs(angle)*.008f;
                if(value>high){high=value;best=dir*requested.magnitude;}
                if(j==0 && value>1.41f)break;
            }
            return best;
        }
        public bool Dodge(int side)
        {
            if(dash!=0 || leap || M.Pilot.Dash!=0 || M.Pilot.Airborne)return false;
            dashAxis=Vector3.Cross(Vector3.up,Forward).normalized;
            if(Sweep(dashAxis*(side*M.settings.dashDistance)).magnitude<4.7f)return false;
            dash=side;return true;
        }
        public void Drive(Vector3 v,Vector3 aim,float dt)
        {
            var dir=Flat(aim-Eye);
            if(dir.sqrMagnitude>.01f)Forward=Vector3.RotateTowards(Forward,dir.normalized,dt*3.1f,0);
            if(!CanDamage)aim=field.kia.Garage+Vector3.up*(BattleStarted?4+Min(14,field.kia.Elapsed*3):4);
            var focus=PropGone || Seconds<5?aim:PropPoint;
            Sight=Vector3.Lerp(Sight,focus,1-Exp(-dt*9));
            if(!jumped && dash==0 && M.Pilot.Dash==0 && field.kia.Elapsed>23 && King.State!=StoneKing.Phase.Fallen &&
                !Physics.SphereCast(Eye,.38f,Vector3.up,out _,21,1|1<<8,QueryTriggerInteraction.Ignore))leap=true;
            stroke=Vector3.MoveTowards(stroke,dash!=0?Vector3.right*(.145f*dash):leap?Vector3.up*.15f:default,dt*(leap || dash!=0?1.5f:.22f));
            var h=new HandFrame{valid=true,tracked=true,open=true,curlValid=true,fingers=4,outward=Vector3.down,
                localPalm=new Vector3(-.2f,.96f,.32f)+stroke,sampleTime=Seconds};
            var p=M.Pilot;
            bool dashing=p.Dash!=0;
            var step=p.Tick(h,true,true,false,Vector3.forward,dt);
            if(p.Cue==MotionCue.Lift){leap=false;jumped=true;Debug.Log($"[010] {Seconds:F2}s leap");}
            if(p.Dash!=0){if(!dashing){LastDash=Seconds;Debug.Log($"[010] {Seconds:F2}s dodge vs {King.Attack}");}dash=0;}
            bool dashFrame=dashing || p.Dash!=0;
            M.FilmMove(dashFrame?dashAxis*step.x:v*dt,dt);
        }
        bool Submit(bool fist,float reach,Vector3 target)
        {
            frame=Time.frameCount;
            var h=new HandFrame{valid=true,tracked=true,open=!fist,curlValid=true,curledFingers=fist?4:0,
                fingers=4,localPalm=new Vector3(.26f,1.31f,.34f+reach),sampleTime=Seconds};
            bool fired=M.FilmHand(h,actor.Palm,target);
            if(!fist)needsOpen=false;
            return fired;
        }
        public bool BeginCharge()
        {
            // A cancellation clears ThrowGesture.ready. Let Update sample an open
            // palm before offering another fist, including during boss recovery.
            if(needsOpen || frame==Time.frameCount)return false;
            Submit(true,0,default);
            holding=M.Throw.Charged;
            if(!holding)needsOpen=true;
            return holding;
        }
        public bool PunchRelease(Vector3 aimWorld)
        {
            if(!holding)return false;
            bool fire=Submit(false,.165f,aimWorld);
            holding=false;
            if(fire)
            {
                LastShot=Seconds;
                Debug.Log($"[010] {Seconds:F2}s shot {field.flight.Shots} power={M.Throw.ReleasedPower:F2} {King.State}");
            }
            return fire;
        }
        public void CancelCharge(){M.Throw.Clear();holding=false;needsOpen=true;}
        public void Halt(){CancelCharge();DeathTime=Seconds;M.Pilot.StopPlanar();}
        void Update()
        {
            if(!Running)return;
            if(CanDamage)
            {
                if(lastBase!=default)velocity=Vector3.Lerp(velocity,Vector3.ClampMagnitude((King.rig.position-lastBase)/Max(.001f,Time.deltaTime),11),.47f);
                lastBase=King.rig.position;
            }
            actor.Pose(this,holding,Clamp01(1-pilot.ReleaseIn/.125f));
            if(frame!=Time.frameCount)
            {
                // Reserve 11.5 cm for the final stroke even when cover delays release.
                // No throw occurs here. The punch command alone opens a charged hand.
                Submit(holding,holding?.05f*Clamp01(1-pilot.ReleaseIn/.125f):0,default);
                if(holding && !M.Throw.Charged)
                {
                    Debug.LogWarning($"[010] {Seconds:F2}s interrupted charge {M.Throw.Reason}");
                    CancelCharge();
                }
            }
            if(state!=King.State)
            {
                state=King.State;
                Debug.Log($"[010] {Seconds:F2}s {state}/{King.Attack} at {Position} HP={BossHP}/{King.duel.Player} music={King.audioDirector.BattlePlaying}");
            }
        }
        public void Finish(bool victory,float seconds)
        {
            if(!victory){Fail(PlayerDead?"player defeated":"take timeout");return;}
            Victory=Complete=true;Running=false;
            Debug.Log($"[010] victory at {DeathTime:F2}s hold to {seconds:F2}s hits={Hits}/{field.flight.Shots} HP={BossHP}/{King.duel.Player} leap={jumped} prop={PropGone}");
        }
        public void Fail(string why)
        {
            Error=why;Complete=true;Running=false;
            Debug.LogError($"[010] {Seconds:F2}s failed {why} hits={Hits} HP={BossHP}/{King.duel.Player}");
        }
    }
}
#endif
