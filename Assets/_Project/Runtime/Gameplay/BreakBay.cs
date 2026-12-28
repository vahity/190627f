using System.Collections.Generic;
using UnityEngine;

namespace Titan.Awakening
{
    public sealed class BreakBay : MonoBehaviour
    {
        public MeshFilter face;
        public MeshCollider solid;
        public Mesh cells;
        public Renderer[] tiers;
        public Renderer skyline;
        public int Blows {get; private set;}
        Mesh damaged;
        MeshRenderer shell;
        Vector3[] vertices;
        int[][] groups;
        bool[] removed,chipped;
        readonly List<int> visible=new List<int>();
        void Prepare()
        {
            damaged=Instantiate(cells);
            vertices=cells.vertices;
            groups=new int[cells.subMeshCount][];
            removed=new bool[vertices.Length/6]; chipped=new bool[removed.Length];
            for(int i=0;i<groups.Length;i++) groups[i]=cells.GetTriangles(i);
            visible.Capacity=vertices.Length;
            var o=new GameObject("Exposed masonry");
            o.transform.SetParent(face.transform,false);
            o.AddComponent<MeshFilter>().sharedMesh=damaged;
            shell=o.AddComponent<MeshRenderer>();
            shell.sharedMaterials=face.GetComponent<MeshRenderer>().sharedMaterials;
            shell.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.TwoSided;
        }
        void Edge(int a,int b)
        {
            visible.Add(a); visible.Add(a+3); visible.Add(b);
            visible.Add(b); visible.Add(a+3); visible.Add(b+3);
        }
        public void Breach(EmberHit hit)
        {
            if(!damaged) Prepare();
            ++Blows;
            shell.enabled=true;
            if(skyline) skyline.forceRenderingOff=true;
            foreach(var r in tiers) r.forceRenderingOff=true;
            var local=face.transform.InverseTransformPoint(hit.point);
            var ray=hit.direction.sqrMagnitude>.01f?hit.direction:Vector3.down;
            var basis=face.transform.localToWorldMatrix;
            int remaining=0;
            float radius=hit.radius+Mathf.Min(1.7f,.53f*(Blows-1));
            for(int i=0;i<groups.Length;i++)
            {
                visible.Clear();
                var src=groups[i];
                for(int j=0;j<src.Length;j+=3)
                {
                    int k=src[j];
                    if(removed[k/6]) continue;
                    var p=(vertices[k]+vertices[k+1]+vertices[k+2])/3;
                    var displacement=basis.MultiplyVector(p-local);
                    float dist=Vector3.Cross(displacement,ray).magnitude;
                    if(!skyline) dist=Mathf.Max(dist,Mathf.Abs(Vector3.Dot(displacement,ray))*.38f);
                    float cut=radius+.08f*Mathf.Sin(11*p.x+7*p.z+3*p.y);
                    if(dist<cut || (skyline && Blows>=5)) { removed[k/6]=true; continue; }
                    remaining++; visible.Add(k); visible.Add(k+1); visible.Add(k+2);
                    chipped[k/6]|=dist<cut+.47f;
                    if(chipped[k/6]) { Edge(k,k+1); Edge(k+1,k+2); Edge(k+2,k); }
                }
                damaged.SetTriangles(visible,i,false);
            }
            solid.sharedMesh=null;
            if(remaining>0) solid.sharedMesh=damaged;
            else shell.enabled=false;
        }
        public void Restore()
        {
            if(!damaged) return;
            Blows=0;
            System.Array.Clear(removed,0,removed.Length);
            System.Array.Clear(chipped,0,chipped.Length);
            solid.sharedMesh=face.sharedMesh;
            shell.enabled=false;
            foreach(var r in tiers) r.forceRenderingOff=false;
            if(skyline) skyline.forceRenderingOff=false;
        }
        void OnDestroy() { if(damaged) Destroy(damaged); }
    }
}
