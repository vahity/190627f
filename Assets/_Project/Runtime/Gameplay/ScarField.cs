using UnityEngine;
using static UnityEngine.Mathf;

namespace Titan.Awakening
{
    // One bounded height field drives the visual shelf, locomotion and the cooked impact mesh.
    public sealed class ScarField : MonoBehaviour
    {
        public MeshFilter terrain;
        public MeshCollider floor;
        public MeshFilter[] grass;
        public MeshFilter[] tiles;
        public Transform observer;
        const int N=441;
        sealed class Tile
        {
            public Mesh mesh;
            public MeshCollider floor;
            public Color[] tint,original;
            public Vector3[] basePos,pos;
            public bool marked;
        }
        Tile[] sections;
        Vector3[] offsets;
        readonly float[] depth=new float[N*N];
        readonly byte[] flat=new byte[N*N];

        Mesh[] plants;
        Vector3[][] roots,leaves;

        void Awake()
        {
            sections=new Tile[tiles.Length];
            for(int i=0;i<tiles.Length;i++)
            {
                Mesh m=tiles[i].mesh;
                sections[i]=new Tile{mesh=m,basePos=m.vertices,pos=m.vertices,tint=m.colors,original=m.colors,
                    floor=tiles[i].GetComponent<MeshCollider>()};
            }
            offsets=new Vector3[grass.Length];
            plants=new Mesh[grass.Length];
            roots=new Vector3[grass.Length][]; leaves=new Vector3[grass.Length][];
            for(int i=0;i<grass.Length;i++)
            {
                plants[i]=grass[i].mesh;
                roots[i]=plants[i].vertices;
                leaves[i]=plants[i].vertices;
                var src=roots[i];
                for(int j=0;j<src.Length;j++)src[j].y-=FlightMath.LegacyBed(src[j].x,src[j].z);
                Plant(i);
            }
        }
        void Plant(int k)
        {
            var source=roots[k]; var dest=leaves[k];
            for(int i=0;i<source.Length;i++)
            {
                var p=source[i]+offsets[k];
                bool street=p.z>72 && Mathf.Abs(p.x+6.6f)<13.4f;
                bool lane=p.z>0 && Mathf.Abs(p.x-1.6f*Mathf.Sin(p.z*.095f))<1.53f;
                dest[i]=p+Vector3.up*(FlightMath.Ground(p.x,p.z)-(flat[Cell(p)]>0 || street || lane?1.09f:0));
            }
            plants[k].vertices=dest; plants[k].RecalculateBounds();
        }
        void LateUpdate()
        {
            // Periodic quadrants, rebased only as the viewer crosses a cell boundary.
            for(int i=0;i<plants.Length;i++)
            {
                var p=observer.position;
                var center=plants[i].bounds.center;
                var x=RoundToInt((p.x-center.x)/34);
                var z=RoundToInt((p.z-center.z)/34);
                if(x==0 && z==0)continue;
                offsets[i]+=new Vector3(x*34,0,z*34);
                Plant(i);
            }
        }
        void OnEnable()=>FlightMath.scars=this;
        void OnDisable(){ if(FlightMath.scars==this) FlightMath.scars=null; }
        void OnDestroy()
        {
            if(sections!=null)foreach(var a in sections)if(a.mesh)Destroy(a.mesh);
            if(plants!=null) foreach(var m in plants) if(m) Destroy(m);
        }
        public float Depth(float x,float z)
        {
            float u=x*2.5f+220,v=z*2.5f+220;
            if(u<0 || v<0 || u>=N-1 || v>=N-1) return 0;
            int k=(int)v*N+(int)u;
            return Lerp(Lerp(depth[k],depth[k+1],u%1),Lerp(depth[k+N],depth[k+N+1],u%1),v%1);
        }
        int Cell(Vector3 p)=>Clamp(RoundToInt(p.x*2.5f)+220,0,N-1)+N*Clamp(RoundToInt(p.z*2.5f)+220,0,N-1);
        public void Dent(Vector3 p,float radius,float strength)
        {
            float reach=radius*1.56f;
            int lo=Cell(p-Vector3.one*reach),hi=Cell(p+Vector3.one*reach);
            for(int iz=lo/N;iz<=hi/N;iz++)
            for(int ix=lo%N;ix<=hi%N;ix++)
            {
                int i=iz*N+ix;
                float x=(ix-220)*.4f-p.x,z=(iz-220)*.4f-p.z;
                float r=Sqrt(x*x+z*z)/radius;
                if(r>1.55f) continue;
                float a=Atan2(x,z);
                float crack=Abs(Sin(a*6+.51f*Sin(14*r)+.28f*Cos(a*13)));
                float channel=(1-SmoothStep(0,1,crack*6))*(1-SmoothStep(0,1,(r-1)/.54f));
                float rim=Exp(-46*(r-.87f)*(r-.87f))*(.29f+.074f*Sin(a*17));
                float sink=1-SmoothStep(0,1,r/.82f);
                depth[i]=Clamp(depth[i]+strength*(rim-sink-.11f*channel),-2.1f,.62f);
                if(channel>.33f) flat[i]=2;
                else if(r<1.02f && flat[i]==0) flat[i]=1;
            }
            Refresh(p,reach);
        }
        public void Restore()
        {
            System.Array.Clear(depth,0,depth.Length); System.Array.Clear(flat,0,flat.Length);
            Refresh(default,0);
        }
        void Refresh(Vector3 at,float radius)
        {
            foreach(var a in sections)
            {
                var bounds=a.mesh.bounds;
                at.y=bounds.center.y;
                if(radius==0?!a.marked:bounds.SqrDistance(at)>radius*radius)continue;
                a.marked=radius!=0;
                for(int i=0;i<a.pos.Length;i++)
                {
                    var p=a.basePos[i]; a.pos[i]=p+Vector3.up*Depth(p.x,p.z);
                    var state=flat[Cell(p)];
                    a.tint[i]=state==0?a.original[i]:state==1?Color.Lerp(new Color(.047f,.018f,.012f),new Color(.32f,.127f,.049f),Mathf.InverseLerp(-.38f,.06f,depth[Cell(p)])):new Color(.014f,.005f,.004f);
                }
                a.mesh.vertices=a.pos; a.mesh.colors=a.tint;
                a.mesh.RecalculateNormals(); a.mesh.RecalculateBounds();
                a.floor.sharedMesh=null; a.floor.sharedMesh=a.mesh;
            }
            for(int k=0;k<plants.Length;k++)
            {
                var bounds=plants[k].bounds; at.y=bounds.center.y;
                if(radius==0 || bounds.SqrDistance(at)<=radius*radius)Plant(k);
            }
        }
    }
}
