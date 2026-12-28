using UnityEngine;

namespace Titan.Awakening
{
    // Baked facade cells use a bounded ballistic solve. Only the shared chip pool needs rigidbodies.
    public sealed class KiaModule : MonoBehaviour
    {
        public KiaBreach site;
        public MeshRenderer intact;
        public Collider solid;
        public Transform[] pieces;
        public float delay=-1;
        public bool glass,paving;
        public bool Broken {get;private set;}
        struct Cell
        {
            public Vector3 start,velocity,axis,half;
            public float lag,spin;
            public bool settled;
            public Collider collider;
        }
        Cell[] cells;
        float age;
        int moving;
        void Awake()
        {
            cells=new Cell[pieces.Length];
            for(int i=0;i<cells.Length;i++)
            {
                var t=pieces[i];
                cells[i]=new Cell {start=t.localPosition,half=t.GetComponent<MeshFilter>().sharedMesh.bounds.extents,
                    collider=t.GetComponent<Collider>()};
            }
            enabled=false;
        }
        public void Fracture(Vector3 point)
        {
            if(Broken)return;
            Broken=true;age=0;enabled=true;moving=cells.Length;
            intact.enabled=false;solid.enabled=false;
            for(int i=0;i<cells.Length;i++)
            {
                var t=pieces[i];t.gameObject.SetActive(true);
                ref var c=ref cells[i];
                var v=t.position-point;
                float side=Mathf.Sign(v.x+.01f);
                float force=Mathf.Clamp01(1-v.magnitude/19);
                c.velocity=new Vector3(side*Random.Range(1.35f,4.7f)+Random.Range(-1f,1f),
                    Random.Range(2.4f,7.3f)+force*3,v.z<1?-Random.Range(2.7f,6.8f):Random.Range(.6f,3.8f));
                if(paving)c.velocity*=.72f;
                c.spin=Random.Range(48f,167f);
                c.axis=Random.onUnitSphere;
                c.lag=Random.Range(0,.19f)+v.magnitude*.017f;
                c.settled=false;
            }
            var p=intact.bounds.center;
            p.z=Mathf.Min(p.z,site.Garage.z);
            site.field.fx.Puff(p,2.4f,glass?15:9);
            site.field.sound.Play(site.field.sound.Collapse,p,.84f);
            if(glass || paving)site.field.fx.Scatter(new EmberHit(p,Vector3.back,null,Vector3.back,1.35f,1,Substance.Masonry));
        }
        void Update()
        {
            if(!site.field.Live)return;
            float dt=Mathf.Min(.06f,Time.deltaTime);age+=dt;
            for(int i=0;i<cells.Length;i++)
            {
                ref var c=ref cells[i];
                if(c.settled || age<c.lag)continue;
                var t=pieces[i];
                c.velocity.y-=13.8f*dt;
                t.Rotate(c.axis,c.spin*dt,Space.World);
                var p=t.position+c.velocity*dt;
                var up=t.InverseTransformDirection(Vector3.up);
                float radius=Mathf.Abs(up.x)*c.half.x+Mathf.Abs(up.y)*c.half.y+Mathf.Abs(up.z)*c.half.z;
                float surface=FlightMath.Ground(p.x,p.z)+radius*.79f;
                if(p.y<surface && c.velocity.y<0)
                {
                    p.y=surface;
                    if(c.velocity.y< -6 && age<2.6f)
                    {
                        c.velocity*=.24f;c.velocity.y*=-.75f;c.spin*=.48f;
                        if(i%3==0)site.field.fx.Puff(p,1.36f,4);
                        site.field.sound.Play(site.field.sound.RockBreak,p,.36f);
                    }
                    else
                    {
                        c.settled=true;moving--;
                        if(c.collider)c.collider.enabled=true;
                    }
                }
                t.position=p;
            }
            if(moving==0)enabled=false;
        }
        public void Restore()
        {
            if(!Broken)return;
            enabled=Broken=false;intact.enabled=true;solid.enabled=true;
            for(int i=0;i<cells.Length;i++)
            {
                pieces[i].gameObject.SetActive(false);
                pieces[i].SetLocalPositionAndRotation(cells[i].start,Quaternion.identity);
                if(cells[i].collider)cells[i].collider.enabled=false;
            }
        }
    }
}
