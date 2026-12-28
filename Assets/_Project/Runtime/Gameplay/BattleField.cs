using UnityEngine;

namespace Titan.Awakening
{
    [DefaultExecutionOrder(-50)]
    public sealed class BattleField : MonoBehaviour
    {
        public EmberFlight flight;
        public ScarField ground;
        public ImpactPool fx;
        public CombatEffects effects;
        public CombatSound sound;
        public PracticeTarget[] targets;
        public StoneKing king;
        public KiaBreach kia;
        Vector3 home;
        public EmberView visuals;
        public FlightMotor Motor=>flight.motor;
        public bool Live=>!Motor.Diagnostic && Motor.wake.Open && (Motor.wake.Focused || Motor.wake.Preview);
        int session=-1;
        LODGroup bridge;
        LOD[] intact,modular;
        bool breached;
        void Awake()
        {
            home=Motor.origin.transform.position;
            foreach(var t in targets)
            {
                if(!t.bay || !t.bay.skyline) continue;
                bridge=t.GetComponentInParent<LODGroup>();
                intact=bridge.GetLODs();
                modular=new LOD[intact.Length-1];
                System.Array.Copy(intact,modular,modular.Length);
                modular[modular.Length-1].screenRelativeTransitionHeight=.005f;
                bridge.SetLODs(modular);
                breached=true;
                break;
            }
        }
        public Substance Kind(Collider c)
        {
            if(c.gameObject.layer==EmberFlight.FloorLayer) return Substance.Soil;
            var target=c.GetComponentInParent<PracticeTarget>();
            return target?target.kind:Substance.Armor;
        }
        public void Strike(EmberHit hit,ContactKind cue=ContactKind.Bolt)
        {
            var target=hit.target?hit.target.GetComponentInParent<PracticeTarget>():null;
            if(target && target.bay && target.bay.skyline && !breached)
            {
                bridge.SetLODs(modular);
                breached=true;
            }
            if(target) target.Break(hit);
            if(hit.material==Substance.Soil)
                ground.Dent(hit.point,hit.radius,Mathf.Min(hit.radius*.43f,.34f*hit.energy));
            if(hit.material==Substance.Armor) king.Chip(hit);
            fx.Scatter(hit);
            effects.Burst(hit,cue);
            if(hit.material==Substance.Cypress)sound.Play(sound.TreeBreak,hit.point);
            else if(hit.material==Substance.Masonry)sound.Play(sound.Collapse,hit.point);
            else if(hit.material!=Substance.Soil || cue==ContactKind.Bolt)sound.Play(sound.RockBreak,hit.point,.74f);
            if(cue==ContactKind.Foot)sound.Play(sound.Footfall,hit.point,1.3f);
            if(cue==ContactKind.Slam)sound.Play(sound.FistSlam,hit.point,1.4f);
            if(cue==ContactKind.Rise)sound.Play(sound.Collapse,hit.point,1.19f);
        }
        public void Crush(Vector3 at,float radius,float energy,Vector3 direction,ContactKind cue=ContactKind.Slam)
        {
            at.y=FlightMath.Ground(at.x,at.z);
            Strike(new EmberHit(at,Vector3.up,null,direction,radius,energy,Substance.Soil),cue);
            foreach(var t in targets)
            {
                if(t.module && king.State==StoneKing.Phase.Rise)continue;
                if((t.Broken && !t.bay) || !t.surface.enabled || !t.surface.gameObject.activeInHierarchy) continue;
                if((t.surface.bounds.ClosestPoint(at)-at).sqrMagnitude>radius*radius) continue;
                var point=t.surface.bounds.ClosestPoint(at);
                var d=(point-at).normalized;
                if(t.bay)
                {
                    if(!t.bay.solid.sharedMesh)continue;
                    var ray=new Ray(at+Vector3.up*(radius+1),Vector3.down);
                    if(t.surface.Raycast(ray,out var contact,2*(radius+1)))point=contact.point;
                    else
                    {
                        ray=new Ray(at+Vector3.up*.55f,(t.surface.bounds.center-at).normalized);
                        if(!t.surface.Raycast(ray,out contact,radius))continue;
                        point=contact.point;
                    }
                }
                Strike(new EmberHit(point,Vector3.up,t.surface,d.sqrMagnitude>.01f?d:direction,radius,energy,t.kind),ContactKind.Collapse);
            }
        }
        void Update()
        {
            if(session==Motor.LessonRun) return;
            bool initial=session<0;
            session=Motor.LessonRun;
            if(initial) return;
            if(kia.Started)Motor.origin.transform.position=home;
            foreach(var t in targets) t.Restore();
            kia.Restore();
            Motor.ResetTravel();
            if(bridge)bridge.SetLODs(modular);
            ground.Restore(); flight.Clear(); visuals.ClearEffects(); fx.Clear(); effects.Clear(); sound.ResetVoices(); king.ResetFight();
        }
    }
}
