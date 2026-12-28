using UnityEngine;

namespace Titan.Awakening
{
    public enum Substance { Soil, Rock, Cypress, Column, Masonry, Armor }

    public readonly struct EmberHit
    {
        public readonly Vector3 point,normal,direction;
        public readonly float radius,energy,charge;
        public readonly Substance material;
        public readonly Collider target;
        public EmberHit(Vector3 point,Vector3 normal,Collider target,Vector3 direction,
            float radius,float energy,Substance material,float charge=0)
        {
            this.point=point; this.normal=normal; this.target=target;
            this.direction=direction.normalized; this.radius=radius;
            this.energy=energy; this.charge=charge; this.material=material;
        }
    }

    public sealed class EmberFlight : MonoBehaviour
    {
        public const int ImpactLayer=8, FloorLayer=9;
        public const int ImpactMask=(1<<ImpactLayer)|(1<<FloorLayer)|1;
        public FlightMotor motor;
        public BattleField field;
        readonly RaycastHit[] contacts=new RaycastHit[96];
        readonly Collider[] origins=new Collider[16];
        public Collider practice;
        public event System.Action<EmberHit> Impact;
        public event System.Action<int> Released;
        public const int Capacity=6;
        public int Shots {get; private set;}
        public int Hits {get; private set;}
        public struct Bolt { public Vector3 point,velocity; public float life,charge; }
        readonly Bolt[] bolts=new Bolt[Capacity];
        public Bolt Get(int index)=>bolts[index];

        public void Launch(Vector3 from,Vector3 direction,float power=0)
        {
            var to=practice.bounds.center-from;
            if(practice.enabled && practice.gameObject.activeInHierarchy && to.sqrMagnitude<49 && Vector3.Angle(to,direction)<5) direction=Vector3.Slerp(direction,to.normalized,.8f);
            int i=Shots++%Capacity;
            float speed=Mathf.Max(1,motor.settings.projectileSpeed);
            bolts[i]=new Bolt {point=from,charge=Mathf.Clamp01(power),velocity=direction.normalized*speed,life=motor.settings.range/speed};
            Released?.Invoke(i);
        }

        public void Clear()
        {
            System.Array.Clear(bolts,0,bolts.Length);
            Shots=Hits=0;
        }

        void Update()
        {
            if(field.king.duel.Ended || motor.Diagnostic || !motor.wake.Focused && !motor.wake.Preview) return;
            for(int i=0;i<bolts.Length;i++)
            {
                ref var b=ref bolts[i];
                if(b.life<=0) continue;
                float dt=Mathf.Min(b.life,Time.deltaTime);
                b.life-=dt;
                var step=b.velocity*dt;
                if(step.sqrMagnitude<.0000001f) continue;
                var dir=step.normalized;
                float size=.105f+.14f*b.charge;
                int inside=Physics.OverlapSphereNonAlloc(b.point,size,origins,ImpactMask,QueryTriggerInteraction.Ignore);
                Collider initial=null;
                for(int j=0;j<inside;j++)
                {
                    var c=origins[j];
                    if(c.gameObject.layer!=0 || c.GetComponentInParent<PracticeTarget>()){ initial=c;break; }
                }
                int count=Physics.SphereCastNonAlloc(b.point,size,dir,contacts,step.magnitude,
                    ImpactMask,QueryTriggerInteraction.Ignore);
                int nearest=-1;
                float best=float.PositiveInfinity;
                for(int j=0;j<count;j++)
                {
                    var c=contacts[j].collider;
                    if(c.gameObject.layer==0 && !c.GetComponentInParent<PracticeTarget>()) continue;
                    if(contacts[j].distance<best) { best=contacts[j].distance; nearest=j; }
                }
                if(nearest<0 && !initial) { b.point+=step; continue; }
                var hit=nearest>=0?contacts[nearest]:default;
                b.life=0;
                ++Hits;
                var p=!initial && hit.distance>0?hit.point:b.point;
                b.point=p;
                var surface=initial?initial:hit.collider;
                var kind=field.Kind(surface);
                float radius=kind==Substance.Masonry?2.45f:kind==Substance.Soil?1.58f:1.21f;
                var contact=new EmberHit(p,initial?-dir:hit.normal,surface,dir,radius*(1+b.charge*.82f),1+2*b.charge,kind,b.charge);
                field.Strike(contact);
                // The segmented rig is one receiver. Resolve at most one indirect contact.
                if(kind!=Substance.Armor && b.charge>.05f && field.king.rig.gameObject.activeSelf)
                {
                    float reach=1+3.8f*b.charge;
                    int n=Physics.OverlapSphereNonAlloc(p,reach,origins,1<<ImpactLayer,QueryTriggerInteraction.Ignore);
                    Collider near=null;Vector3 at=default;
                    for(int j=0;j<n;j++)
                    {
                        var c=origins[j];
                        if(!c.transform.IsChildOf(field.king.rig))continue;
                        var point=c.ClosestPoint(p);
                        float d=(point-p).magnitude;
                        if(d<=reach){near=c;at=point;reach=d;}
                    }
                    if(near)field.king.Chip(new EmberHit(at,-dir,near,dir,1,1,Substance.Armor,b.charge*.53f));
                }
                Impact?.Invoke(contact);
            }
        }
    }
}
