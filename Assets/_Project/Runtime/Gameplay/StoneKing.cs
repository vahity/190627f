using UnityEngine;
using Take=Titan.Awakening.MehrMotion.Take;
using UnityEngine.InputSystem;
using static UnityEngine.Mathf;

namespace Titan.Awakening
{
    // All targets are committed at wind-up. The rig faces local -Z.
    [DefaultExecutionOrder(-35)]
    public sealed class StoneKing : MonoBehaviour
    {
        public BattleField field;
        public MehrMotion motion;
        public Duel duel=new Duel();
        public bool LowHealth=>duel.Boss<=duel.ataMaximum*.35f;
        public float PhaseAge=>age;
#if UNITY_EDITOR
        internal Vector3 CommittedPoint=>State==Phase.Stride?rushTarget:aim;
        internal bool Charging=>State==Phase.Stride && gait==Gait.Charge;
        internal float ContactIn=>State==Phase.Warn?windup-age+StrikeDuration:
            State==Phase.Strike && !resolved?StrikeDuration-age:float.PositiveInfinity;
#endif
        float StrikeDuration=>Attack switch {Move.Hurl=>1.35f,Move.Scythe=>1.14f,Move.Slam=>.85f,_=>.69f};
        public bool Defeated=>duel.Boss==0;
        bool rising;
        float lastStagger=-10;
        Vector3 rushTarget;
        readonly int[] damage=new int[2];
        public Transform rig,torso,head,jaw;
        public Transform[] arms,forearms,hands,thighs,shins,feet,plates;
        public Transform projectile;
        public LineRenderer marker;
        public LineRenderer[] cracks;
        public Transform[] gravel;
        public GameObject recovery;
        public enum Phase { Practice, Quake, Rise, Roar, Stride, Warn, Strike, Recover, Stagger, Fallen }
        public Phase State { get; private set; }
        public enum Move { Hammer, Quake, Scythe, Hurl, Slam }
        public Move Attack {get; private set;}
        public int Wounds {get; private set;}
        public int PlayerHits {get; private set;}
        readonly Vector3[] handPos=new Vector3[2],foot=new Vector3[2];
        Vector3 launch,aim,travel,source;
        float age,clock,hurt,heat,windup;
        int leg,cycle;
        bool resolved,hit;
        MeshRenderer flashing;
        MaterialPropertyBlock block;
        int flashId;
        Vector3 Player=>field.Motor.wake.head.transform.position;
        Vector3 Front=>-rig.forward;
        static Vector3 Flat(Vector3 p)=>new Vector3(p.x,0,p.z);
        static Vector3 Floor(Vector3 p) => new Vector3(p.x,FlightMath.Ground(p.x,p.z),p.z);
        static float Ease(float t)=>SmoothStep(0,1,t);
        static Vector3 Arc(Vector3 a,Vector3 b,float t,float height)=>Vector3.Lerp(a,b,t)+Vector3.up*(4*height*t*(1-t));
        void Awake()
        {
            expression=new MaterialPropertyBlock();
            block=new MaterialPropertyBlock();
            flashId=Shader.PropertyToID("_Flash");
            ResetFight();
        }
        public void ResetFight()
        {
            State=Phase.Practice; clock=age=hurt=heat=0;
            duel.Reset();rising=false;lastStagger=-10;motion.Clear();damage[0]=damage[1]=0;
            foreach(var p in plates)p.GetComponent<Renderer>().SetPropertyBlock(null);
            pending=false; anger=0; parity=combo=0; reactions.Clear();
            if(audioDirector)audioDirector.Cancel();
            leg=cycle=Wounds=PlayerHits=0;
            rig.gameObject.SetActive(false); marker.enabled=false;
            recovery.SetActive(false); projectile.gameObject.SetActive(false);
            if(flashing) flashing.SetPropertyBlock(null);
            foreach(var p in plates) p.gameObject.SetActive(true);
            foreach(var c in cracks) c.enabled=false;
            foreach(var g in gravel) g.gameObject.SetActive(false);
            field.Motor.wake.WindEnvelope=1;
        }
        enum Gait { Approach, Retreat, Charge, Brake, Flank }
        Gait gait;
        int strides,combo,parity;
        float pace,anger;
        bool pending;
        public Mesh fallbackHead,fallbackJaw;
        public MehrDialogue audioDirector;
        public Renderer[] carving;
        readonly MehrReactions reactions=new MehrReactions();
        MaterialPropertyBlock expression;
        static Vector3 Inside(Vector3 p)=>Floor(new Vector3(Clamp(p.x,-75,75),0,Clamp(p.z,-75,75)));
        void Step(Gait mode,int count)
        {
            gait=mode; strides=count;
            if(mode==Gait.Charge)
            {
                rushTarget=Floor(Player);hit=false;
                audioDirector.Signal(MehrDialogue.Cue.Charge);
            }
            Enter(Phase.Stride);
        }
        void Enter(Phase phase)
        {
            State=phase; age=0;
            var to=Flat(Player-rig.position);
            float range=to.magnitude;
            if(phase==Phase.Stagger)lastStagger=clock;
            if(phase==Phase.Stride)
            {
                leg=1-leg;
                source=rig.position;
                var forward=range>.3f?to.normalized:Front;
                var side=Vector3.Cross(forward,Vector3.up)*(parity%2==0?1:-1);
                float distance=Clamp(range-10,0,4.35f);
                pace=1.07f;
                if(gait==Gait.Retreat){ distance=-5.15f; pace=.99f; }
                if(gait==Gait.Flank){ forward=side; distance=4; }
                if(gait==Gait.Charge)
                {
                    forward=Flat(rushTarget-source).normalized;
                    range=Flat(rushTarget-source).magnitude;
                    pace=.57f+.13f*strides;
                    distance=Clamp(range-4.5f,0,9.3f-1.42f*strides);
                }
                if(gait==Gait.Brake){ pace=.83f; distance=Clamp(range-10,-1,2.7f); }
                travel=Inside(source+forward*distance);
                if((travel-source).sqrMagnitude<1 && Abs(distance)>2)travel=Inside(source+side*4);
                if((travel-source).sqrMagnitude>.0001f && Physics.SphereCast(source+Vector3.up*3,1.66f,(travel-source).normalized,out var wall,
                    (travel-source).magnitude,1,QueryTriggerInteraction.Ignore))
                {
                    if(wall.collider.GetComponentInParent<PracticeTarget>())field.Crush(wall.point,3.8f,2,forward);
                    else travel=Inside(source+side*3.4f);
                }
                launch=foot[leg];
            }
            if(phase==Phase.Warn)
            {
                Move next=range>18?Move.Hurl:range>14 || field.Motor.Altitude>1.3f?Move.Quake:
                    (cycle%4) switch {0=>Move.Scythe,1=>Move.Hammer,2=>Move.Slam,_=>Move.Quake};
                if(cycle>0 && next==Attack && range<=18)
                    next=range>14?Move.Hurl:Attack==Move.Hammer?Move.Slam:Move.Hammer;
                Attack=next; cycle++;
                audioDirector.Signal(MehrDialogue.Cue.Threat);
                resolved=hit=false;
                windup=Attack==Move.Hurl?2.16f:Attack==Move.Slam?2.29f:combo>0?1.49f:1.83f;
                aim=Floor(Flat(Player));
                if(Attack==Move.Hammer || Attack==Move.Scythe) aim=Floor(rig.position+Vector3.ClampMagnitude(Flat(aim-rig.position),15));
                if(Attack==Move.Quake) aim=Floor(foot[leg]);
                if(Attack==Move.Hurl) projectile.gameObject.SetActive(true);
                field.sound.Play(field.sound.BattleRumble,head.position,.31f,false,0,1.46f);
            }
            if(phase==Phase.Strike)
            {
                launch=projectile.position;
                audioDirector.Signal(MehrDialogue.Cue.Attack);
            }
            if(phase==Phase.Recover || phase==Phase.Stagger)
            {
                marker.enabled=false; projectile.gameObject.SetActive(false);
                audioDirector.Signal(MehrDialogue.Cue.Recover);
            }
        }
        void Continue()
        {
            if(Down())return;
            float range=Flat(Player-rig.position).magnitude;
            if(pending){ pending=false; Enter(Phase.Stagger); return; }
            if(range>17)
            {
                combo=0;
                if(Attack!=Move.Hurl && range>26)Enter(Phase.Warn);
                else Step(Gait.Charge,3);
            }
            else if(combo++==0)Step(Gait.Flank,1);
            else { combo=0; parity++; Step(Gait.Retreat,2); }
        }
#if UNITY_EDITOR
        public void EditorSummon()
        {
            field.Motor.Tutorial(true);
            Summon();
        }
#endif
        public void Summon()
        {
            if(State!=Phase.Practice) return;
            if(!field.kia.Begin())return;
            source=Floor(field.kia.Garage+Vector3.forward*3.1f);
            var direction=Flat(source-Player);
            rig.SetPositionAndRotation(source-Vector3.up*40,direction.sqrMagnitude>.1f?Quaternion.LookRotation(direction):Quaternion.identity);
            rig.gameObject.SetActive(false);
            for(int i=0;i<2;i++) foot[i]=Floor(source+rig.right*(i==0?-3.15f:3.15f));
            field.sound.Play(field.sound.BattleRumble,source,1.37f);
            audioDirector.Begin();
            Enter(Phase.Quake);
        }
        public void Chip(EmberHit contact)
        {
            if(!rig.gameObject.activeSelf || duel.Ended || State==Phase.Rise)return;
            if(flashing) flashing.SetPropertyBlock(null);
            flashing=contact.target.GetComponent<MeshRenderer>();
            heat=.19f;
            bool heavy=reactions.Accept(this,contact);
            motion.Impact();
            heavy|=contact.charge>.87f;
            if(heavy && clock-lastStagger>6.4f && State!=Phase.Fallen && State!=Phase.Stagger)pending=true;
            audioDirector.Signal(MehrDialogue.Cue.Hurt,heavy);
            int k=rig.InverseTransformPoint(contact.point).x<0?0:1;
            ++Wounds;
            duel.HurtBoss(contact.charge);
            if(Defeated)
            {
                if(State!=Phase.Fallen || rising)Down();
                else audioDirector.Signal(MehrDialogue.Cue.Defeat,true);
            }
            if(contact.target.transform==plates[0])k=0;
            if(contact.target.transform==plates[1])k=1;
            if(!plates[k].gameObject.activeSelf)k=1-k;
            if(plates[k].gameObject.activeSelf)
            {
                damage[k]+=contact.target.transform==plates[k]?2:1;
                var r=plates[k].GetComponent<Renderer>();
                r.GetPropertyBlock(expression);
                expression.SetFloat("_Fracture",damage[k]*.22f);
                r.SetPropertyBlock(expression);
                if(damage[k]>=4)
                {
                    var point=plates[k].position;
                    plates[k].gameObject.SetActive(false);
                    var shock=new EmberHit(point,Front,null,Front,2.7f,4,Substance.Armor);
                    field.fx.Scatter(shock);field.effects.Burst(shock,ContactKind.Armor);
                    field.sound.Play(field.sound.Collapse,point,.86f);
                }
            }
        }
        void LandStep()
        {
            field.Crush(feet[leg].position,gait==Gait.Charge?3.15f:2.46f,1.46f,Front,ContactKind.Foot);
            foot[leg]=Floor(foot[leg]);
            if(Down())return;
            if(pending){pending=false;Enter(Phase.Stagger);}
            else if(--strides>0 && (gait!=Gait.Charge || Flat(rushTarget-rig.position).magnitude>5))Enter(Phase.Stride);
            else if(gait==Gait.Retreat)Step(Gait.Charge,3);
            else if(gait==Gait.Charge){marker.enabled=false;Step(Gait.Brake,1);}
            else if(gait==Gait.Brake && Flat(Player-rig.position).magnitude>18)Step(Gait.Approach,1);
            else Enter(Phase.Warn);
        }
        bool Down()
        {
            if(!Defeated && !duel.ConsumeFall())return false;
            rising=false;
            pending=false; marker.enabled=false;projectile.gameObject.SetActive(false);
            Enter(Phase.Fallen);audioDirector.Signal(Defeated?MehrDialogue.Cue.Defeat:MehrDialogue.Cue.Hurt,true);
            return true;
        }
        void Ring(Vector3 center,float radius,float thickness,bool hot)
        {
            marker.enabled=true;
            marker.startWidth=marker.endWidth=thickness;
            marker.startColor=marker.endColor=hot?new Color(1,.35f,.036f,.99f):new Color(1,.55f,.08f,.65f);
            for(int i=0;i<64;i++)
            {
                float a=i*PI/32;
                marker.SetPosition(i,Floor(center+new Vector3(Cos(a),0,Sin(a))*radius)+Vector3.up*.29f);
            }
        }
        void Damage(bool touching)
        {
            if(!touching || hit || hurt>0) return;
            hit=true; hurt=1.27f; ++PlayerHits;
            duel.HurtPlayer(Attack,State==Phase.Stride && gait==Gait.Charge);
            field.fx.Sound(Player,field.fx.crash,.5f,.66f);
        }
        void Splits(Vector3 p,float progress)
        {
            for(int i=0;i<cracks.Length;i++)
            {
                var line=cracks[i];
                line.enabled=progress>0;
                for(int j=0;j<9;j++)
                {
                    float a=i*2.4f+Sin(i*13+j*16)*.087f;
                    line.SetPosition(j,Floor(p+new Vector3(Cos(a),0,Sin(a))*(progress*j*.92f))+Vector3.up*.09f);
                }
            }
        }
        void Emerge()
        {
            float t=State==Phase.Quake?Ease(age/1.82f):1;
            field.Motor.wake.WindEnvelope=1-.96f*t;
            Splits(source,State==Phase.Quake?Ease((age-1.25f)/.57f):1);
            for(int j=0;j<gravel.Length;j++)
            {
                var g=gravel[j];
                float a=j*2.4f;
                g.gameObject.SetActive(State==Phase.Rise || age>1.36f);
                g.position=Floor(source+new Vector3(Cos(a),0,Sin(a))*(2.9f+j%6*.68f))+Vector3.up*t*(1.22f+j%4*.51f);
                g.Rotate(0,47*Time.deltaTime,27*Time.deltaTime);
            }
            if(State==Phase.Quake)
            {
                if(age<1.82f) return;
                Enter(Phase.Rise);
                rig.gameObject.SetActive(true);
                field.Crush(source+Front*3,6.45f,5,Vector3.up,ContactKind.Rise);
                field.sound.Play(field.sound.FistSlam,source,.63f);
            }
            motion.Sample(Take.Rise,age/3.6f);
            float rise=Lerp(Ease(age/3.6f),motion.Rise,.23f);
            rise=Lerp(rise,1,Ease((age-3)/.6f));
            rig.position=source-Vector3.up*(1-rise)*32;
            torso.localPosition=Vector3.up*12;
            torso.localRotation=Quaternion.Euler(-41*(1-rise)-8,0,0);
            head.localRotation=Quaternion.Euler(19-29*rise,0,0);
            jaw.localRotation=Quaternion.identity;
            for(int i=0;i<2;i++)
            {
                var a=arms[i];
                a.localPosition=new Vector3(i==0?-7.1f:7.1f,11,0);
                var palm=Floor(source+rig.right*(i==0?-9:9)+Front*8)+Vector3.up*1.45f;
                var rest=rig.position+rig.right*(i==0?-9:9)+Vector3.up*10+Front*4;
                if(i==0)
                {
                    float punch=Ease(age/1.1f)*(1-Ease((age-1.31f)/1.7f));
                    rest=Vector3.Lerp(rest,rig.position+Vector3.up*36+Front*4-rig.right*1.5f,punch);
                }
                var planted=(i==0?Ease((age-1.5f)/.8f):1)*Ease((rise-.07f)/.22f)*(1-Ease((rise-.6f)/.4f));
                Bend(a,forearms[i],hands[i],a.position,Vector3.Lerp(rest,palm,planted),rig.right*(i==0?-1:1)-Front,6.5f);
                hands[i].rotation=rig.rotation*Quaternion.Euler(52*planted,0,0);
                thighs[i].localPosition=Vector3.right*(i==0?-3.15f:3.15f);
                thighs[i].rotation=rig.rotation; shins[i].localPosition=Vector3.down*5.5f;
                feet[i].localPosition=Vector3.down*5; feet[i].rotation=shins[i].rotation=rig.rotation;
            }
            if(age<3.6f) return;
            foreach(var g in gravel) g.gameObject.SetActive(false);
            field.fx.Puff(source,2.4f,22);
            Enter(Phase.Roar);
            audioDirector.Signal(MehrDialogue.Cue.Emerge);
        }

        // Two articulated links with a preferred bend plane. Feet and fists have independent pivots.
        void Bend(Transform upper,Transform lower,Transform end,Vector3 start,Vector3 target,Vector3 pole,float length)
        {
            var axis=(target-start).normalized;
            var elbow=(start+target)*.5f+Vector3.ProjectOnPlane(pole,axis).normalized*
                Sqrt(Max(.02f,length*length-(target-start).sqrMagnitude*.25f));
            if(upper==arms[0] || upper==arms[1])
                elbow=motion.ClearBelly(this,elbow,upper==arms[0]?-1:1,1.92f);
            upper.position=start;
            upper.rotation=Quaternion.FromToRotation(Vector3.down,(elbow-start).normalized)*rig.rotation;
            lower.position=elbow;
            lower.rotation=Quaternion.FromToRotation(Vector3.down,(target-elbow).normalized)*rig.rotation;
            end.position=target;
        }

        void Pose(float lean,float lift,float sway,float jawOpen)
        {
            torso.localPosition=new Vector3(sway,12+lift,0);
            torso.localRotation=Quaternion.Euler(lean,3*sway,-sway*4);
            head.localRotation=Quaternion.Euler(-22-lean*.7f+Sin(clock*1.9f)*3,0,0);
            jaw.localRotation=Quaternion.Euler(-jawOpen,0,0);
            for(int i=0;i<2;i++)
            {
                int sign=i==0?-1:1;
                Vector3 side=rig.right*sign;
                Bend(thighs[i],shins[i],feet[i],torso.position+side*3.15f,foot[i]+Vector3.up*1.5f,Front+side*.36f+rig.rotation*motion.Knee(i)*.45f,5.3f);
                feet[i].rotation=rig.rotation;
                var shoulder=torso.TransformPoint(new Vector3(sign*7.1f,11,0));
                var wrist=motion.ClearBelly(this,handPos[i],sign,1.96f);
                Bend(arms[i],forearms[i],hands[i],shoulder,wrist,side*1.7f-Front*.22f+rig.rotation*motion.Elbow(i)*.96f,6.5f);
                hands[i].rotation=rig.rotation*Quaternion.Euler(11,0,sign*-6);
            }
        }

        void Battle()
        {
            float lean=-7, lift=.19f*Sin(clock*2), sway=.33f*Sin(clock*1.72f), open=4;
            var up=Vector3.up;
            float pin0=0,pin1=0,follow=.54f;
            bool apply=false,sweep=false,throwing=false,land=false;
            float radius=0;
            var take=Take.Idle;
            float phase=Repeat(clock/11,1);
            for(int i=0;i<2;i++)handPos[i]=rig.position+rig.right*(i==0?-8:8)+up*(10+lift)+Front*3;
            if(State==Phase.Roar)
            {
                phase=Clamp01(age/motion.roarDuration); take=Take.Roar;
                float f=Sin(PI*phase);
                lean=-9+13*f; open=4+23*f+Sin(age*27)*2;
                field.Motor.wake.WindEnvelope=.04f+.96f*Ease(phase);
                if(phase>=1 && !Down())Step(Gait.Approach,1);
            }
            else if(State==Phase.Stride)
            {
                bool rushing=gait==Gait.Charge;
                take=rushing?Take.Run:gait==Gait.Retreat?Take.Back:Take.Walk;
                float t=Clamp01(age/pace);
                if((travel-source).sqrMagnitude<.1f)take=Take.Idle;
                phase=Repeat((leg==0?.25f:.75f)+t*.5f,1);
                motion.Sample(take,phase);
                float step=Ease(t);
                rig.position=Vector3.Lerp(source,travel,step);
                var toward=Flat((rushing?rushTarget:Player)-rig.position);
                if(toward.sqrMagnitude>.04f)
                    rig.rotation=Quaternion.RotateTowards(rig.rotation,Quaternion.LookRotation(-toward),Time.deltaTime*65);
                float sign=leg==0?-1:1;
                foot[leg]=Arc(launch,Floor(travel+rig.right*3.15f*sign+Front*.96f),step,1.08f+motion.Clearance(leg)*1.57f);
                sway=-sign*Sin(PI*t);
                lean+=gait==Gait.Charge?-16*Sin(PI*t):gait==Gait.Brake?12*Sin(PI*t):-3*Sin(PI*t);
                lift=-.68f*Sin(PI*t);
                if(rushing)
                {
                    Ring(rushTarget,4.8f,.36f,true);
                    Damage(Flat(Player-rig.position).magnitude<6 && field.Motor.Altitude<14);
                }
                land=t>=1;
            }
            else if(State==Phase.Fallen)
            {
                float t=Clamp01(age/4.5f);
                take=Take.Fall;phase=t;
                lean=73*Ease((t-.18f)*2);lift=-6.1f*Ease((t-.26f)*1.6f);open=14*(1-t);
                if(age>5.35f && !Defeated)
                {
                    rising=true;take=Take.Rise;phase=Clamp01((age-5.35f)/3.9f);
                    lean=72*(1-Ease(phase));lift=-7*(1-Ease(phase));
                    if(phase>=1){rising=false;combo=0;if(!Down())Step(Gait.Approach,1);}
                }
            }
            else if(State==Phase.Stagger)
            {
                take=Take.Stagger;phase=Clamp01(age/2.09f);
                lean+=24*Sin(PI*phase);open=18;
                if(phase>=1 && !Down())Step(Gait.Approach,1);
            }
            else if(State==Phase.Recover)
            {
                float slump=Sin(PI*Clamp01(age/1.74f));
                bool deep=!hit || cycle==1;
                lift-=(deep?5.7f:1.8f)*slump;
                lean-=(deep?48:12)*slump;
                open+=7*slump;
                pin0=pin1=slump;
                for(int i=0;i<2;i++)handPos[i]+=slump*(Front*7-up*5);
                if(age>1.74f)Continue();
            }
            else
            {
                bool warning=State==Phase.Warn;
                float w=warning?Ease(age/windup):1;
                float duration=StrikeDuration;
                float t=warning?0:Clamp01(age/duration);
                float release=Ease(t),hold=warning?1:1-Ease((age-duration)/.97f);
                float weight=w*hold;
                radius=Attack switch {Move.Hammer=>3.9f,Move.Quake=>3.2f,Move.Hurl=>3.15f,Move.Slam=>5.9f,_=>4};
                if(warning)Ring(aim,radius,.14f+.19f*w,w>.65f);
                var high=rig.position+rig.right*5+up*30+Front*3;
                float crest=.35f,contact=.53f;
                if(Attack==Move.Hammer || Attack==Move.Slam)
                {
                    bool pair=Attack==Move.Slam;
                    take=pair?Take.Pound:Take.Punch;
                    if(pair){crest=.12f;contact=.67f;}
                    lean+=weight*(17-58*release);
                    lift-=5*release*hold;
                    sway-=(pair?0:1.7f)*release*hold;
                    for(int i=0;i<(pair?2:1);i++)
                    {
                        var dir=rig.right*(i==0?-1:1);
                        var down=aim+up*3.22f+(pair?dir*2.13f:Vector3.zero);
                        handPos[i]=Vector3.Lerp(handPos[i],Vector3.Lerp(high-rig.right*5+dir*(pair?3:6),down,release),weight);
                    }
                    pin0=weight*(pair?.74f:.24f)+(1-(pair?.74f:.24f))*release*hold;
                    if(pair)pin1=pin0;
                    if(pair && !warning && !resolved)pin0=pin1=1;
                }
                else if(Attack==Move.Quake)
                {
                    take=Take.Run;crest=leg==0?.41f:.86f;contact=crest+.22f;
                    foot[leg]=aim+up*6.2f*(w-release);
                    sway=(leg==0?1:-1)*1.51f*(w-release);
                    if(resolved)
                    {
                        float wave=radius+13*(age-duration);
                        Ring(aim,wave,.74f,true);
                        Damage(Abs(wave-Flat(Player-aim).magnitude)<1.17f && field.Motor.Altitude<1.17f);
                    }
                }
                else if(Attack==Move.Scythe)
                {
                    take=Take.Punch;
                    lean-=weight*34;lift-=3.9f*weight;
                    var point=Floor(aim+rig.right*Lerp(-7,7,release));
                    handPos[0]=Vector3.Lerp(handPos[0],point+up*4.05f,weight);
                    pin0=weight;sweep=!warning && !resolved;
                }
                else
                {
                    take=Take.Throw;crest=.52f;contact=.72f;
                    handPos[0]=Vector3.Lerp(handPos[0],Vector3.Lerp(high-rig.right*9,rig.position+up*19+Front*12,Ease(t*3)),weight);
                    pin0=.48f*weight;throwing=warning;
                    if(!warning && !resolved)
                    {
                        var next=Arc(launch,aim,t,4.7f);
                        var step=next-projectile.position;
                        if(step.sqrMagnitude>.0001f && Physics.SphereCast(projectile.position,1.08f,step.normalized,
                            out var obstacle,step.magnitude,EmberFlight.ImpactMask,QueryTriggerInteraction.Ignore)
                            && obstacle.collider.GetComponentInParent<PracticeTarget>())
                        {
                            resolved=true;marker.enabled=false;projectile.gameObject.SetActive(false);
                            field.Strike(new EmberHit(obstacle.point,obstacle.normal,obstacle.collider,step.normalized,3.8f,4,
                                field.Kind(obstacle.collider)),ContactKind.Collapse);
                        }
                        projectile.position=next;
                    }
                    projectile.Rotate(0,0,Time.deltaTime*240);
                }
                phase=warning?Lerp(0,crest,w):t<1?Lerp(crest,contact,t):Lerp(contact,1,1-hold);
                if(warning && age>=windup){hitSoil=false;Enter(Phase.Strike);}
                else if(!warning)
                {
                    if(!resolved && t>=1){resolved=true;apply=true;}
                    if(age>=duration+(Attack==Move.Quake?2.45f:1.04f))Enter(Phase.Recover);
                }
            }
            if(take!=Take.Walk && take!=Take.Back && !(take==Take.Run && State==Phase.Stride))motion.Sample(take,phase);
            motion.Apply(this,ref lean,ref lift,ref sway,handPos,pin0,pin1);
            if(take==Take.Fall)lift=Max(lift,-9.6f);
            Pose(lean,lift,sway,open);
            motion.Follow(this,follow);
            if(throwing)
            {
                projectile.position=hands[0].position+Front*2.35f;
                launch=projectile.position;
            }
            if(land)LandStep();
            if(sweep)
            {
                var point=Floor(hands[0].position);
                Ring(point,2.4f,.32f,true);
                Damage(Flat(Player-point).magnitude<2.8f && field.Motor.Altitude<4.2f);
                if(age>.49f && !hitSoil){field.Crush(point,2.9f,2.7f,rig.right);hitSoil=true;}
            }
            if(apply)
            {
                marker.enabled=false;projectile.gameObject.SetActive(false);
                if(Attack!=Move.Scythe)
                {
                    aim=Floor(Attack switch {
                        Move.Hammer=>hands[0].position,Move.Slam=>(hands[0].position+hands[1].position)*.5f,
                        Move.Quake=>feet[leg].position,_=>projectile.position});
                    field.Crush(aim,radius,Attack==Move.Slam?7:Attack==Move.Hammer?5:3,Vector3.down);
                    Damage(Flat(Player-aim).magnitude<=radius && field.Motor.Altitude<(Attack==Move.Hammer || Attack==Move.Slam?6:2.5f));
                    if(Attack==Move.Hammer || Attack==Move.Slam)Splits(aim,Attack==Move.Slam?1.54f:.95f);
                    if(Attack==Move.Quake)foot[leg]=Floor(aim);
                }
            }
            if(State==Phase.Recover && (!hit || cycle==1))
            {
                var gaze=Flat(Player-head.position);
                float pitch=Atan2(head.position.y-Player.y,Max(3,gaze.magnitude))*Rad2Deg;
                var look=Quaternion.LookRotation(gaze.sqrMagnitude>1?-gaze.normalized:rig.forward)*Quaternion.Euler(-Min(57,pitch),0,0);
                if(gaze.sqrMagnitude>1)head.rotation=Quaternion.Slerp(head.rotation,look,Sin(PI*age/1.74f));
            }
        }
        bool hitSoil;
        void Update()
        {
            if(!field.Live || duel.Player<=0)return;
            float dt=Min(.06f,Time.deltaTime);
            clock+=dt; age+=dt;
            hurt=Max(0,hurt-dt);
            recovery.SetActive(hurt>.76f);
            if(heat>0 && flashing)
            {
                heat=Max(0,heat-dt);
                block.SetFloat(flashId,heat*5);
                flashing.SetPropertyBlock(block);
            }
#if UNITY_EDITOR
            if(Keyboard.current!=null && Keyboard.current.f10Key.wasPressedThisFrame) EditorSummon();
#endif
            if(State==Phase.Practice)
            {
                if(field.kia.Approach(Player,field.Motor.Pilot.Airborne))Summon();
                return;
            }
            if(State==Phase.Quake || State==Phase.Rise) Emerge();
            else Battle();
            if(State==Phase.Quake)return;
            reactions.Apply(this,dt);
            for(int i=0;i<2;i++)
            {
                int sign=i==0?-1:1;
                var wrist=motion.ClearBelly(this,hands[i].position,sign,1.94f);
                forearms[i].position=motion.ClearBelly(this,forearms[i].position,sign,1.86f);
                hands[i].position=wrist;
            }
            float target=State==Phase.Roar || State==Phase.Strike || State==Phase.Warn || heat>0?1:State==Phase.Rise?0:.28f;
            anger=MoveTowards(anger,target,dt*3);
            foreach(var r in carving)
            {
                r.GetPropertyBlock(expression);
                expression.SetFloat("_Anger",anger);
                r.SetPropertyBlock(expression);
            }
        }
    }
}
