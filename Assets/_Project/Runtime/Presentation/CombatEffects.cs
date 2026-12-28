using UnityEngine;
using UnityEngine.Rendering;

namespace Titan.Awakening
{
    public enum ContactKind { Bolt,Foot,Slam,Rise,Armor,Collapse }
    public sealed class CombatEffects : MonoBehaviour
    {
        public ParticleSystem[] explosions;
        public Material ringMaterial;
        [Range(1,4)] public int copiesPerVariant=2;
        [Range(.5f,1.8f)] public float scale=1;
        public bool shockwaves=true,illumination=true;
        ParticleSystem[] pool;
        readonly int[] cursors=new int[4];
        readonly LineRenderer[] waves=new LineRenderer[5];
        readonly Vector3[] source=new Vector3[5];
        readonly float[] ages=new float[5],radii=new float[5];
        int cursor;
        int copies;
        Light flash;
        float heat,energy;
        static readonly int Glow=Shader.PropertyToID("_TitanFire");
        public int Plays {get;private set;}
        void Awake()
        {
            copies=Mathf.Clamp(copiesPerVariant,1,4);
            pool=new ParticleSystem[4*copies];
            for(int i=0;i<pool.Length;i++)
                pool[i]=Instantiate(explosions[i%4],transform);
            for(int i=0;i<waves.Length;i++)
            {
                var r=waves[i]=new GameObject("Air pressure").AddComponent<LineRenderer>();
                r.transform.SetParent(transform,false);
                r.sharedMaterial=ringMaterial;r.useWorldSpace=true;r.positionCount=48;r.loop=true;
                r.shadowCastingMode=ShadowCastingMode.Off;r.enabled=false;ages[i]=1;
            }
            flash=new GameObject("Reflected flame").AddComponent<Light>();
            flash.transform.SetParent(transform,false);flash.shadows=LightShadows.None;
            flash.color=new Color(1,.38f,.085f);flash.enabled=false;
        }
        public void Clear()
        {
            foreach(var p in pool)p.Stop(true,ParticleSystemStopBehavior.StopEmittingAndClear);
            for(int i=0;i<ages.Length;i++){ages[i]=1;waves[i].enabled=false;}
            heat=0;flash.enabled=false;
            Shader.SetGlobalVector(Glow,Vector4.zero);
        }
        void OnDisable()=>Shader.SetGlobalVector(Glow,Vector4.zero);
        public void Burst(EmberHit h,ContactKind kind)
        {
            bool foot=kind==ContactKind.Foot, rise=kind==ContactKind.Rise;
            bool soil=h.material==Substance.Soil;
            int id=rise || kind==ContactKind.Slam?2:foot || h.material==Substance.Cypress?3:
                h.material==Substance.Masonry || kind==ContactKind.Armor?1:0;
            float size=kind switch
            {
                ContactKind.Foot=>5.4f,ContactKind.Slam=>13,ContactKind.Rise=>17,
                ContactKind.Armor=>7.2f,ContactKind.Collapse=>8.2f,
                _=>h.material switch { Substance.Cypress=>4.8f,Substance.Armor=>6.3f,
                    Substance.Masonry=>8.8f,Substance.Rock=>4.3f,_=>5.7f }
            };
            size*=1+h.charge*.72f;
            var p=pool[id+4*(cursors[id]++%copies)];
            p.Stop(true,ParticleSystemStopBehavior.StopEmittingAndClear);
            var main=p.main;
            main.startSize=size*scale;main.startLifetime=foot?1.03f:rise?3:2;
            main.startColor=foot?new Color(.83f,.77f,.68f,.61f):Color.white;
            p.transform.position=h.point+h.normal*.42f+Vector3.up*(size*(soil?.19f:.04f));
            p.Play();
            if(foot)p.Simulate(.38f,true,false,false);
            if(foot)p.Play();
            Plays++;
            if(illumination && !foot)
            {
                flash.transform.position=h.point+h.normal*1.6f;
                flash.range=size*1.43f;heat=1;energy=size*2.7f;
                flash.enabled=true;
            }
            if(!shockwaves || !soil || foot)return;
            int index=cursor++%waves.Length;
            source[index]=h.point;ages[index]=0;radii[index]=size*.89f;
        }
        void Update()
        {
            if(heat>0)
            {
                heat=Mathf.Max(0,heat-Time.deltaTime*3.1f);
                flash.intensity=energy*heat*heat;
                var p=flash.transform.position;
                Shader.SetGlobalVector(Glow,new Vector4(p.x,p.y,p.z,flash.intensity));
                if(heat==0)flash.enabled=false;
            }
            for(int i=0;i<ages.Length;i++)
            {
                if(ages[i]>=1)continue;
                float t=ages[i]=Mathf.Min(1,ages[i]+Time.deltaTime*1.67f);
                var r=waves[i];r.enabled=t<1;
                r.startWidth=r.endWidth=.63f*(1-t);
                r.startColor=r.endColor=new Color(1,.56f,.24f,.75f*(1-t));
                for(int j=0;j<48;j++)
                {
                    float a=j*Mathf.PI/24;
                    var p=source[i]+new Vector3(Mathf.Cos(a),0,Mathf.Sin(a))*radii[i]*Mathf.Sqrt(t);
                    p.y=FlightMath.Ground(p.x,p.z)+.16f;r.SetPosition(j,p);
                }
            }
        }
    }
}
