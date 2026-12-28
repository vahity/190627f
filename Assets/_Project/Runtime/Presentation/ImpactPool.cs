using UnityEngine;

namespace Titan.Awakening
{
    public sealed class ImpactPool : MonoBehaviour
    {
        public Mesh[] chunks;
        public Material rock,smoke;
        public AudioClip crash,roar,rumble;
        public int Active {get; private set;}
        struct Piece { public Rigidbody body; public float life,wait; public Vector3 kick; }
        readonly Piece[] pieces=new Piece[48];
        readonly AudioSource[] voices=new AudioSource[6];
        int cursor,voice;
        ParticleSystem dust;
        PhysicsMaterial bounce;
        void OnDestroy() { if(bounce) Destroy(bounce); }
        void Awake()
        {
            bounce=new PhysicsMaterial("Chipped limestone"){bounciness=.31f,dynamicFriction=.55f,staticFriction=.67f};
            var o=new GameObject("Airborne dust");
            o.transform.SetParent(transform,false);
            dust=o.AddComponent<ParticleSystem>();
            dust.Stop(true,ParticleSystemStopBehavior.StopEmittingAndClear);
            var main=dust.main;
            main.simulationSpace=ParticleSystemSimulationSpace.World; main.maxParticles=280;
            main.gravityModifier=.23f; main.playOnAwake=false;
            var emission=dust.emission; emission.enabled=false;
            var shape=dust.shape; shape.enabled=false;
            var fade=dust.colorOverLifetime;
            var gradient=new Gradient();
            gradient.SetKeys(new[]{new GradientColorKey(Color.white,0),new GradientColorKey(Color.white,1)},
                new[]{new GradientAlphaKey(.85f,0),new GradientAlphaKey(.56f,.29f),new GradientAlphaKey(0,1)});
            fade.color=gradient; fade.enabled=true;
            var size=dust.sizeOverLifetime;
            size.size=new ParticleSystem.MinMaxCurve(1,AnimationCurve.EaseInOut(0,.24f,1,1)); size.enabled=true;
            o.GetComponent<ParticleSystemRenderer>().sharedMaterial=smoke;
            for(int i=0;i<voices.Length;i++)
            {
                var a=new GameObject("Impact voice").AddComponent<AudioSource>();
                a.transform.SetParent(transform,false);
                a.spatialBlend=.76f; a.dopplerLevel=0; a.minDistance=10; a.maxDistance=115;
                voices[i]=a;
            }
            for(int i=0;i<pieces.Length;i++)
            {
                var bit=new GameObject("Masonry chip");
                bit.transform.SetParent(transform,false); bit.layer=2;
                bit.AddComponent<MeshFilter>().sharedMesh=chunks[i%chunks.Length];
                bit.AddComponent<MeshRenderer>().sharedMaterial=rock;
                var col=bit.AddComponent<BoxCollider>();
                col.sharedMaterial=bounce;
                col.size=new Vector3(1.43f,1.08f,1.43f);
                var b=bit.AddComponent<Rigidbody>();
                b.isKinematic=true; pieces[i].body=b;
                if(i%3==0)bit.AddComponent<DebrisContact>().sound=GetComponent<CombatSound>();
                bit.SetActive(false);
            }
        }
        public void Sound(Vector3 p,AudioClip clip,float volume,float pitch=1)
        {
            var a=voices[voice++%voices.Length];
            a.transform.position=p; a.pitch=pitch; a.clip=clip; a.volume=volume; a.Play();
        }
        public void Puff(Vector3 p,float scale,int count)
        {
            if(!dust.isPlaying) dust.Play();
            for(int j=0;j<count;j++)
            {
                var d=Random.insideUnitSphere;
                var e=new ParticleSystem.EmitParams
                {
                    position=p+d*scale*.41f, velocity=(Vector3.up*.89f+d)*Random.Range(.46f,2.4f)*Mathf.Sqrt(scale),
                    startSize=Random.Range(.73f,1.9f)*scale,startLifetime=Random.Range(.94f,2.14f),
                    startColor=new Color(.64f,.45f,.29f,.42f)
                };
                dust.Emit(e,1);
            }
        }
        public void Scatter(EmberHit h)
        {
            float s=Mathf.Clamp(h.radius,.7f,4);
            bool wood=h.material==Substance.Cypress;
            Puff(h.point,s,20);
            int count=h.energy>2?19:13;
            for(int n=0;n<count;n++)
            {
                ref Piece piece=ref pieces[cursor++%pieces.Length];
                bool heavy=n<4;
                float scale=Random.Range(.064f,.21f)*(heavy?2.54f:1)*Mathf.Sqrt(s);
                var b=piece.body;
                b.gameObject.SetActive(true); b.isKinematic=true;
                b.transform.localScale=wood?new Vector3(scale*.35f,scale*4,scale*.32f):new Vector3(scale,scale*Random.Range(.52f,1.18f),scale*.88f);
                var radial=Vector3.ProjectOnPlane(Random.onUnitSphere,h.normal).normalized;
                b.position=h.point+radial*(s*.27f)+h.normal*(scale+.1f);
                b.rotation=Random.rotation;
                piece.wait=heavy?n*.116f:0;
                piece.life=6;
                piece.kick=(radial+Vector3.up*1.32f+h.direction*.46f)*Random.Range(2f,5.5f)*(heavy?.68f:1)*Mathf.Sqrt(s);
                if(piece.kick.y<1) piece.kick.y=1;
            }
        }
        public void Clear()
        {
            foreach(var a in voices) a.Stop();
            dust.Clear();
            for(int i=0;i<pieces.Length;i++) { pieces[i].body.gameObject.SetActive(false); pieces[i].life=0; }
        }
        void Update()
        {
            Active=0;
            for(int i=0;i<pieces.Length;i++)
            {
                ref var p=ref pieces[i];
                if(p.life<=0) continue;
                if((p.life-=Time.deltaTime)<=0) { p.body.gameObject.SetActive(false); continue; }
                ++Active;
                if(!p.body.isKinematic || (p.wait-=Time.deltaTime)>0) continue;
                p.body.isKinematic=false;
                p.body.linearVelocity=p.kick; p.body.angularVelocity=Random.insideUnitSphere*11;
            }
        }
    }
}
