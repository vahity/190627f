using UnityEditor;
using UnityEngine;
using Titan.Awakening;
using V=Titan.Editor.KiaCut.Vertex;
using static UnityEngine.Mathf;

namespace Titan.Editor
{
    internal static partial class KiaInstall
    {
        static void Trunk(PracticeTarget target,float radius,float height)
        {
            var t=Child(target.transform,"Heartwood");t.gameObject.layer=8;
            var c=t.gameObject.AddComponent<CapsuleCollider>();
            c.radius=radius;c.height=height;c.center=Vector3.up*height*.5f;
            target.trunk=c;Mark(target);
        }
        static void PlaneTree(Transform front)
        {
            var tree=Child(front,"Chenar");tree.localPosition=new Vector3(-3.24f,.024f,-2.81f);
            var shape=new KiaCut.Group();
            void Band(Vector3 a,Vector3 b,float ra,float rb,string key,int n=9)
            {
                var q=Quaternion.FromToRotation(Vector3.up,(b-a).normalized);
                Vector3 Dir(int j)=>q*new Vector3(Cos(j*2*PI/n),0,Sin(j*2*PI/n));
                for(int j=0;j<n;j++)
                {
                    var r=Dir(j);var s=Dir(j+1);
                    shape.Face(palette[key],new(){new V(a+r*ra),new V(b+r*rb),new V(b+s*rb),new V(a+s*ra)});
                }
            }
            var fork=new Vector3(-.14f,1.94f,0);
            Band(Vector3.down*.14f,fork,.27f,.16f,"Bark");
            for(int j=0;j<7;j++)
            {
                float a=j*2.4f;
                Vector3 limb=fork+new Vector3(Cos(a)*.78f-.3f,1.84f+j*.14f,Sin(a)*.69f);
                Band(fork,limb,.124f,.076f,"Bark");
                for(int i=0;i<8;i++)
                {
                    float b=i*2.42f+a;
                    var top=limb+new Vector3(Cos(b)*1.13f-.29f,1.03f+.38f*(i%4),Sin(b)*1.25f);
                    Band(limb,top,.048f,.017f,"Bark",5);
                    for(int k=0;k<6;k++)
                    {
                        float c=k*2.41f+b;
                        var p=top+new Vector3(Cos(c)*.56f,.37f*Sin(c*3),Sin(c)*.53f);
                        string leaf=k%3==0?"Cypress":"Leaf";
                        Band(p-Vector3.up*.39f,p,.018f,.39f,leaf,5);
                        Band(p,p+Vector3.up*.54f,.39f,.01f,leaf,5);
                    }
                }
            }
            shape.Bake(tree,"Chenar",false);tree.gameObject.layer=8;
            var hit=tree.gameObject.AddComponent<MeshCollider>();
            hit.sharedMesh=tree.GetComponent<MeshFilter>().sharedMesh;
            Trunk(Target(hit,Substance.Cypress),.24f,3.8f);
        }
        static void Garden(BattleField f)
        {
            var root=Child(f.transform,"Royal road");
            foreach(var mf in f.ground.tiles)
            {
                var old=mf.sharedMesh;
                if(old.bounds.max.z<=0)continue;
                var m=Object.Instantiate(old);m.name=old.name+" | road";
                var p=m.vertices;var c=m.colors;
                for(int i=0;i<p.Length;i++)
                {
                    float x=p[i].x,z=p[i].z;
                    p[i].y=FlightMath.Bed(x,z);
                    float d=Abs(x-1.6f*Sin(z*.095f));
                    float edge=1.94f+.68f*PerlinNoise(45+x,56+z*.74f);
                    c[i]=Color.Lerp(c[i],new Color(.43f,.31f,.194f),SmoothStep(0,1,(edge-d)*1.4f)*SmoothStep(0,1,z*.33f));
                }
                m.vertices=p;m.colors=c;m.RecalculateNormals();m.RecalculateBounds();Save(m);
                mf.sharedMesh=m;var floor=mf.GetComponent<MeshCollider>();floor.sharedMesh=m;Mark(floor);Mark(mf);
            }
            foreach(var a in f.targets)
            {
                if(a.kind==Substance.Cypress)Trunk(a,.2f,4.7f);
                var p=a.transform.position;
                if(p.z<=6 || p.z>79 || Abs(p.x)>78 || Abs(p.y)>1.2f || a.bay && a.bay.skyline)continue;
                if(a.kind==Substance.Cypress || a.name=="Shingle" || a.stableId.StartsWith("stone-"))
                {
                    p.y=FlightMath.Bed(p.x,p.z)-.09f;
                    a.transform.position=p;Mark(a.transform);
                }
            }
            PlaneTree(f.kia.frontage);
            var mat=f.ground.tiles[0].GetComponent<MeshRenderer>().sharedMaterial;
            Transform Place(string name,Vector3 p,Vector3 scale,float yaw)
            {
                var t=Child(root,name);
                t.position=p;t.localScale=scale;t.localRotation=Quaternion.Euler(0,yaw,0);
                return t;
            }
            Vector3 Bed(float x,float z)=>new Vector3(x,FlightMath.Bed(x,z),z);
            for(int j=0;j<8;j++)
            {
                float side=(j%2)*2-1;
                float z=14+j*7.7f,x=side*(15+6*Sin(j*2.1f)+4);
                for(int k=0;k<7;k++)
                {
                    bool tree=k<4;
                    string key=tree?"Cypress "+k%3:"Ochre boulder "+k%4;
                    var t=Place(key,Bed(x+Cos(k*2.4f)*k,z+Sin(k*2.4f)*k)-Vector3.up*.11f,
                        tree?new Vector3(1.22f,1+.88f*Abs(Sin(k+j)),1.18f):Vector3.one*(1.3f+.7f*Cos(k+j)),k*47);
                    var mesh=AssetDatabase.LoadAssetAtPath<Mesh>("Assets/_Project/Art/Dawn/"+key+".asset");
                    t.gameObject.layer=8;
                    t.gameObject.AddComponent<MeshFilter>().sharedMesh=mesh;
                    t.gameObject.AddComponent<MeshRenderer>().sharedMaterial=mat;
                    var c=t.gameObject.AddComponent<MeshCollider>();c.sharedMesh=mesh;
                    var a=Target(c,tree?Substance.Cypress:Substance.Rock);
                    if(tree)Trunk(a,.2f,4.7f);
                }
                if(j%3==1)continue;
                for(int k=0;k<11;k++)
                {
                    bool pier=k>6;
                    float h=pier?1.46f+.45f*(k-6):.42f+.18f*k;
                    var block=GameObject.CreatePrimitive(PrimitiveType.Cube);
                    block.name=pier?"Apadana | ashlar":"Split stair";
                    var t=block.transform;t.SetParent(root,false);
                    t.position=Bed(x-side*6+(pier?(k%2==0?1.72f:-1.72f):.22f*Sin(k)),z+(pier?k%3: -5+k*.67f))+Vector3.up*(h*.5f-.34f);
                    t.localScale=new Vector3(pier?1.04f:3+.57f*Sin(k*7),h,pier?1.05f:.69f);
                    t.rotation=Quaternion.Euler(0,6*Sin(k),pier?6*Sin(j+k):0);
                    block.GetComponent<MeshRenderer>().sharedMaterial=palette[k%2==0?"Stone":"Trim"];
                    var a=Target(block.GetComponent<BoxCollider>(),pier?Substance.Column:Substance.Masonry);
                    block.layer=8;a.walkOver=!pier;
                }
            }
        }
    }
}
