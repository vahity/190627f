using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEditor;
using Titan.Awakening;

namespace Titan.Editor
{
    // All cuts in frontage metres. Each intersection inherits the UV on the original FBX triangle.
    internal sealed class KiaCut
    {
        internal struct Vertex
        {
            public Vector3 p;
            public Vector2 uv;
            public Vertex(Vector3 p,Vector2 uv=default){this.p=p;this.uv=uv;}
        }
        internal sealed class Group
        {
            readonly List<Vector3> pos=new();
            readonly List<Vector2> uv=new();
            readonly Dictionary<Material,List<int>> sub=new();
            public void Face(Material mat,List<Vertex> polygon)
            {
                if(!sub.TryGetValue(mat,out var ids))sub[mat]=ids=new();
                int start=pos.Count;
                foreach(var v in polygon){pos.Add(v.p);uv.Add(v.uv);}
                for(int j=2;j<polygon.Count;j++)
                {
                    ids.Add(start);ids.Add(start+j-1);ids.Add(start+j);
                }
            }
            public MeshRenderer Bake(Transform t,string key,bool pivot)
            {
                var m=new Mesh{name=key,indexFormat=UnityEngine.Rendering.IndexFormat.UInt32};
                m.SetVertices(pos);m.SetUVs(0,uv);m.subMeshCount=sub.Count;
                int i=0;
                foreach(var ids in sub.Values)m.SetTriangles(ids,i++,false);
                m.RecalculateBounds();
                if(pivot)
                {
                    var c=m.bounds.center;
                    for(i=0;i<pos.Count;i++)pos[i]-=c;
                    t.localPosition=c;m.SetVertices(pos);m.RecalculateBounds();
                }
                m.RecalculateNormals();
                KiaInstall.Save(m);
                t.gameObject.AddComponent<MeshFilter>().sharedMesh=m;
                var r=t.gameObject.AddComponent<MeshRenderer>();r.sharedMaterials=sub.Keys.ToArray();
                return r;
            }
        }
        readonly Group whole=new();
        readonly Dictionary<string,Group> pieces=new();
        readonly float x,y;
        readonly bool paving;
        readonly (int axis,float at)[] planes;
        public KiaCut(float x,float y,bool paving=false)
        {
            this.x=x;this.y=y;this.paving=paving;
            planes=paving?new[]{(0,x-3.3f),(0,x-1.1f),(0,x+1.1f),(0,x+3.3f),(2,-3.38f),(2,-1.6f)}:
                new[]{(0,x-.72f),(0,x+.72f),(1,y+1.93f),(2,.4f),(2,4.2f)};
        }
        void Cut(Material mat,List<Vertex> poly,int index,int key,string category)
        {
            if(index==planes.Length)
            {
                string label=category+" "+key;
                if(!pieces.TryGetValue(label,out var group))pieces[label]=group=new Group();
                group.Face(mat,poly);
                return;
            }
            var (axis,at)=planes[index];
            bool plus=false,minus=false;
            foreach(var v in poly){float d=v.p[axis]-at;plus|=d>.0001f;minus|=d<-.0001f;}
            if(!plus || !minus){Cut(mat,poly,index+1,key*2+(plus?1:0),category);return;}
            var lo=new List<Vertex>();var hi=new List<Vertex>();
            var prev=poly[poly.Count-1];float a=prev.p[axis]-at;
            foreach(var v in poly)
            {
                float b=v.p[axis]-at;
                if(a*b<0)
                {
                    float t=a/(a-b);
                    var p=new Vertex(Vector3.Lerp(prev.p,v.p,t),Vector2.Lerp(prev.uv,v.uv,t));
                    hi.Add(p);lo.Add(p);
                }
                if(b>=0)hi.Add(v);
                if(b<=0)lo.Add(v);
                prev=v;a=b;
            }
            Cut(mat,lo,index+1,key*2,category);Cut(mat,hi,index+1,key*2+1,category);
        }
        public void Face(Material mat,params Vertex[] corners)
        {
            var poly=new List<Vertex>(corners);
            whole.Face(mat,poly);
            var p=corners[0].p;
            bool sign=mat.name=="Market" || (mat.name=="Photo" && y>3 && y<5 && p.y<5.04f);
            string kind=mat.name switch {
                "Glass" or "Photo" when y>0 || x!=0=>"glass",
                "Brown" or "Photo"=>"shutter","Interior" when p.y>y+3.54f=>"beam",
                "Asphalt"=>"asphalt",_=>paving?"curb":"panel"};
            Cut(mat,poly,sign?planes.Length:0,0,sign?"sign":kind);
        }
        public void Box(Material mat,Vector3 c,Vector3 size,Quaternion q)
        {
            Vertex V(int j)=>new Vertex(c+q*Vector3.Scale(size,new Vector3((j&1)-.5f,((j>>1)&1)-.5f,((j>>2)&1)-.5f)));
            void Quad(int a,int b,int d,int e)=>Face(mat,V(a),V(b),V(d),V(e));
            Quad(0,2,3,1);Quad(4,5,7,6);Quad(0,1,5,4);Quad(2,6,7,3);Quad(0,4,6,2);Quad(1,3,7,5);
        }
        public KiaModule Build(KiaBreach site,string name,float delay)
        {
            var t=KiaInstall.Child(site.frontage,name);
            var m=t.gameObject.AddComponent<KiaModule>();m.site=site;m.delay=delay;m.paving=paving;
            m.glass=!paving && (y>0 || x!=0);
            m.intact=whole.Bake(t,name,false);
            var solid=t.gameObject.AddComponent<MeshCollider>();
            solid.sharedMesh=t.GetComponent<MeshFilter>().sharedMesh;
            m.solid=solid;
            var target=KiaInstall.Target(solid,Substance.Masonry);target.module=m;
            if(paving){t.gameObject.layer=8;target.walkOver=true;}
            m.pieces=new Transform[pieces.Count];int j=0;
            foreach(var pair in pieces)
            {
                var part=KiaInstall.Child(t,pair.Key);
                m.pieces[j++]=part;
                pair.Value.Bake(part,name+" "+pair.Key,true);
                var mesh=part.GetComponent<MeshFilter>().sharedMesh;
                if(mesh.bounds.size.sqrMagnitude>1.3f && !pair.Key.StartsWith("glass"))
                {
                    part.gameObject.layer=8;
                    var col=part.gameObject.AddComponent<MeshCollider>();col.enabled=false;col.sharedMesh=mesh;
                    KiaInstall.Target(col,Substance.Rock).walkOver=true;
                }
                part.gameObject.SetActive(false);
            }
            return m;
        }
    }
}
