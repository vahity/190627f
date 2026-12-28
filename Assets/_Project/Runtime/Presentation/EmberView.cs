using UnityEngine;
using UnityEngine.Rendering;

namespace Titan.Awakening
{
    public sealed class EmberView : MonoBehaviour
    {
        public EmberFlight flight;
        public Material flame,ash,ribbon;
        public Mesh sphere;
        public AudioClip impactClip;
        
        Transform charge;
        Light palm;
        readonly LineRenderer[] arcs=new LineRenderer[10];
        readonly Transform[] bolts=new Transform[EmberFlight.Capacity],scars=new Transform[8],bursts=new Transform[4];
        readonly TrailRenderer[] tails=new TrailRenderer[EmberFlight.Capacity];
        readonly LineRenderer[] beams=new LineRenderer[EmberFlight.Capacity];
        readonly float[] fade=new float[EmberFlight.Capacity];
        readonly Vector3[] source=new Vector3[EmberFlight.Capacity];
        readonly float[] ages=new float[4];
        int cursor;
        readonly LineRenderer[] sparks=new LineRenderer[16];
        Vector3 contact,normal;
        float sparkTime=1;

        Transform Orb(string label,Material material)
        {
            var o=new GameObject(label);
            o.transform.SetParent(transform,false);
            o.AddComponent<MeshFilter>().sharedMesh=sphere;
            var r=o.AddComponent<MeshRenderer>();
            r.sharedMaterial=material;
            r.shadowCastingMode=ShadowCastingMode.Off;
            r.receiveShadows=false;
            o.SetActive(false);
            return o.transform;
        }

        void Awake()
        {
            charge=Orb("Gathering ember",flame);
            palm=charge.gameObject.AddComponent<Light>();palm.range=1.6f;
            palm.color=new Color(1,.26f,.023f); palm.shadows=LightShadows.None;
            for(int j=0;j<arcs.Length;j++)
            {
                var a=arcs[j]=new GameObject("Filament").AddComponent<LineRenderer>();
                a.transform.SetParent(charge,false); a.useWorldSpace=false;
                a.sharedMaterial=ribbon;a.positionCount=4;a.shadowCastingMode=ShadowCastingMode.Off;
                a.startColor=new Color(2,.74f,.22f);a.endColor=Color.clear;
                a.startWidth=.013f;a.endWidth=.001f;
            }
            for(int i=0;i<sparks.Length;i++)
            {
                var ray=new GameObject("Cinder spark").AddComponent<LineRenderer>();
                ray.transform.SetParent(transform,false);
                ray.sharedMaterial=ribbon;
                ray.shadowCastingMode=ShadowCastingMode.Off;
                ray.positionCount=2;
                ray.enabled=false;
                sparks[i]=ray;
            }
            for(int i=0;i<scars.Length;i++) scars[i]=Orb("Cinder",ash);
            for(int i=0;i<bursts.Length;i++)
            {
                bursts[i]=Orb("Burst",flame);
                ages[i]=1;

            }
            for(int i=0;i<bolts.Length;i++)
            {
                bolts[i]=Orb("Sun spark",flame);
                var t=bolts[i].gameObject.AddComponent<TrailRenderer>();
                t.sharedMaterial=ribbon;
                var beam=beams[i]=new GameObject("Solar lance").AddComponent<LineRenderer>();
                beam.transform.SetParent(transform,false);
                beam.sharedMaterial=ribbon;beam.positionCount=2;beam.enabled=false;
                beam.startWidth=.055f;beam.endWidth=.33f;
                beam.shadowCastingMode=ShadowCastingMode.Off;
                t.time=.073f;
                t.minVertexDistance=.04f;
                t.startColor=new Color(1,.42f,.04f,1);
                t.endColor=new Color(1,.04f,0,0);
                t.startWidth=.32f;
                t.endWidth=.008f;
                t.shadowCastingMode=ShadowCastingMode.Off;
                tails[i]=t;
            }
        }
        public void ClearEffects()
        {
            sparkTime=1;
            foreach(var ray in sparks) ray.enabled=false;
            foreach(var mark in scars) mark.gameObject.SetActive(false);
            foreach(var b in bursts) b.gameObject.SetActive(false);
            foreach(var t in tails)t.Clear();
            for(int i=0;i<beams.Length;i++){beams[i].enabled=false;fade[i]=0;bolts[i].gameObject.SetActive(false);}
        }
        void OnEnable() { flight.Impact+=Hit; flight.Released+=Release; }
        void OnDisable() { flight.Impact-=Hit; flight.Released-=Release; }

        void Release(int i)
        {
            var b=flight.Get(i);
            bolts[i].position=source[i]=b.point;
            bolts[i].rotation=Quaternion.LookRotation(b.velocity);
            fade[i]=.15f;
            bolts[i].gameObject.SetActive(true);
            tails[i].Clear();tails[i].startWidth=.32f+b.charge*.43f;tails[i].time=.073f+.055f*b.charge;
        }

        void Hit(EmberHit hit)
        {
            contact=hit.point; normal=hit.normal; sparkTime=0;
            int k=cursor++%scars.Length;
            var scar=scars[k];
            scar.SetPositionAndRotation(hit.point+hit.normal*.007f,Quaternion.FromToRotation(Vector3.forward,hit.normal));
            scar.localScale=new Vector3(.58f,.52f,.044f);
            scar.gameObject.SetActive(hit.material==Substance.Soil);
            k%=bursts.Length;
            bursts[k].position=hit.point+hit.normal*.18f;
            bursts[k].gameObject.SetActive(true);
            ages[k]=0;

        }

        void LateUpdate()
        {
            if(sparkTime<1)
            {
                sparkTime=Mathf.Clamp01(sparkTime+Time.deltaTime*2.15f);
                var rotation=Quaternion.FromToRotation(Vector3.forward,normal);
                for(int i=0;i<sparks.Length;i++)
                {
                    var r=sparks[i];
                    r.enabled=sparkTime<1;
                    float a=2.4f*i;
                    Vector3 direction=rotation*new Vector3(Mathf.Cos(a),Mathf.Sin(a),.28f+i%4*.19f);
                    float k=1-(1-sparkTime)*(1-sparkTime);
                    var p=contact+direction*((.58f+.16f*(i%6))*k+.08f)-Vector3.up*(sparkTime*sparkTime*.65f);
                    r.SetPosition(0,p);
                    r.SetPosition(1,p-direction*(.26f*(1-k)+.028f));
                    r.startWidth=.046f*(1-sparkTime);
                    r.endWidth=.004f;
                    r.startColor=new Color(1,.66f,.11f,1-sparkTime);
                    r.endColor=new Color(1,.13f,.01f,.13f);
                }
            }
            var m=flight.motor;
            charge.gameObject.SetActive(m.Throw.Charged);
            if(m.Throw.Charged)
            {
                charge.position=m.origin.CameraFloorOffsetObject.transform.TransformPoint(m.Right.localPalm)+Vector3.up*.105f;
                float q=m.Throw.Power;
                charge.localScale=Vector3.one*(.18f+.36f*q+.024f*Mathf.Sin(Time.time*16));
                palm.intensity=.41f+1.65f*q;
                for(int j=0;j<arcs.Length;j++)
                {
                    var r=arcs[j];
                    r.enabled=j<3+7*q;
                    for(int k=0;k<4;k++)
                    {
                        float a=j*2.39f+Time.time*(2+3*q)+k*.32f;
                        r.SetPosition(k,new Vector3(Mathf.Cos(a),Mathf.Sin(a),.44f*Mathf.Sin(a*4))*(.21f+k*.14f));
                    }
                }
            }
            for(int i=0;i<bolts.Length;i++)
            {
                var b=flight.Get(i);
                if(fade[i]>0)
                {
                    if(b.life<=0)fade[i]=Mathf.Max(0,fade[i]-Time.deltaTime);
                    var r=beams[i]; r.enabled=fade[i]>0;
                    r.endWidth=.33f+.52f*b.charge;
                    r.SetPosition(0,Vector3.MoveTowards(b.point,source[i],17+b.charge*10));
                    r.SetPosition(1,b.point);
                    r.startColor=new Color(1,.17f,.015f,fade[i]*.32f);
                    r.endColor=new Color(4,1.61f,.28f,fade[i]*6);
                }
                if(!bolts[i].gameObject.activeSelf) continue;
                bolts[i].position=b.point;
                bolts[i].localScale=new Vector3(.43f,.43f,2.52f)*(1+b.charge*.76f);
                if(b.life<=0) bolts[i].gameObject.SetActive(false);
            }
            for(int i=0;i<bursts.Length;i++)
            {
                if(ages[i]>=1) continue;
                float t=Mathf.Clamp01(ages[i]+=Time.deltaTime*1.45f);
                bursts[i].localScale=Vector3.one*(1.55f*Mathf.Pow(1-t,2)*Mathf.Min(1,t*13));
                if(t>=1) bursts[i].gameObject.SetActive(false);
            }
        }
    }
}
