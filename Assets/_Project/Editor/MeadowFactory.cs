using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using Titan.Awakening;
using Random = System.Random;
using Object = UnityEngine.Object;

namespace Titan.Editor
{
    // One deterministic authoring pass. No procedural geometry work in the player.
    internal sealed class MeadowFactory
    {
        internal const string Art = "Assets/_Project/Art/FirstLight/";
        const string Prefab = "Assets/_Project/Prefabs/FirstLightMeadow.prefab";
        readonly Random dice = new Random(1117);
        float R(float min=0,float max=1) => Mathf.Lerp(min,max,(float)dice.NextDouble());
        static Color C(string code)
        {
            if (!ColorUtility.TryParseHtmlString("#"+code, out var c)) throw new ArgumentException(code);
            return c.linear;
        }
        static Vector3 Polar(float a,float r) => new Vector3(Mathf.Cos(a)*r,0,Mathf.Sin(a)*r);
        static Vector3 Surface(float x,float z) => new Vector3(x, FlightMath.Ground(x,z), z);

        sealed class Batch
        {
            readonly List<Vector3> pos = new();
            readonly List<Color32> color = new();
            readonly List<Vector2> data = new(), roots = new();
            readonly List<int> indices = new();
            public int V(Vector3 p,Color c,float weight=0,float seed=0,Vector2 root=default)
            {
                pos.Add(p); color.Add(c); data.Add(new Vector2(weight,seed)); roots.Add(root);
                return pos.Count-1;
            }
            public void T(int a,int b,int c) {indices.Add(a); indices.Add(b); indices.Add(c);}
            public void Face(Vector3 a,Vector3 b,Vector3 c,Color col,float wind=0)
                => T(V(a,col,wind),V(b,col,wind),V(c,col,wind));
            public Mesh Save(string name)
            {
                var m=new Mesh {name=name, indexFormat=pos.Count>65000?IndexFormat.UInt32:IndexFormat.UInt16};
                m.SetVertices(pos); m.SetColors(color); m.SetUVs(0,data); m.SetUVs(1,roots);
                m.SetTriangles(indices,0);
                var bounds=m.bounds;
                bounds.Expand(new Vector3(.65f,3,.65f));
                m.bounds=bounds;
                return Store(m,name+".asset");
            }
        }

        static T Store<T>(T asset,string name) where T:Object
        {
            var path=Art+name;
            var old=AssetDatabase.LoadAssetAtPath<T>(path);
            if (!old)
            {
                AssetDatabase.CreateAsset(asset,path);
                return asset;
            }
            EditorUtility.CopySerialized(asset,old);
            Object.DestroyImmediate(asset);
            EditorUtility.SetDirty(old);
            return old;
        }

        Material MaterialFor(string name, params string[] keywords)
        {
            var m=new Material(Shader.Find("Titan/Awakening/Meadow")) {name=name,enableInstancing=true};
            foreach(var k in keywords)
            {
                m.SetFloat("_"+k[0]+k.Substring(1).ToLowerInvariant(),1);
                m.EnableKeyword("_"+k);
            }
            return Store(m,name+".mat");
        }

        public Material Sky()
        {
            // Periodic octave noise, packed once for clouds without ray marching.
            const int size=512;
            var tex=new Texture2D(size,size,TextureFormat.R8,true,true) {name="Cloud bank",wrapMode=TextureWrapMode.Repeat,filterMode=FilterMode.Trilinear};
            var pixels=new byte[size*size];
            for(int j=0;j<size;j++)
                for(int i=0;i<size;i++)
                {
                    float u=i/(float)size,v=j/(float)size,n=0,w=.52f;
                    for(int f=6;f<=192;f*=2)
                    {
                        float Noise(int x,int y)=>Mathf.PerlinNoise(31.44f+(u-x)*f,77.24f+(v-y)*f);
                        float a=Mathf.SmoothStep(0,1,u),b=Mathf.SmoothStep(0,1,v);
                        n+=w*Mathf.Lerp(Mathf.Lerp(Noise(0,0),Noise(1,0),a),Mathf.Lerp(Noise(0,1),Noise(1,1),a),b);
                        w*=.5f;
                    }
                    pixels[j*size+i]=(byte)Mathf.Clamp((n-.46f)*380+121,0,255);
                }
            tex.SetPixelData(pixels,0); tex.Apply();
            var material=new Material(Shader.Find("Titan/Awakening/Sky")){name="Daybreak"};
            material.SetTexture("_Noise",Store(tex,"Cloud bank.asset"));
            return Store(material,"Daybreak.mat");
        }

        Transform root;
        GameObject Render(string name,Mesh mesh,Material mat,Vector3 pos=default)
        {
            var go=new GameObject(name,typeof(MeshFilter),typeof(MeshRenderer));
            go.transform.SetParent(root,false);
            go.transform.localPosition=pos;
            go.GetComponent<MeshFilter>().sharedMesh=mesh;
            var r=go.GetComponent<MeshRenderer>();
            r.sharedMaterial=mat;
            r.shadowCastingMode=ShadowCastingMode.Off;
            r.receiveShadows=false;
            r.lightProbeUsage=LightProbeUsage.Off;
            r.reflectionProbeUsage=ReflectionProbeUsage.Off;
            return go;
        }

        void Land()
        {
            var b=new Batch();
            Color low=C("536574"),high=C("B8ADA8");
            const int n=144;
            for(int i=0;i<=n;i++) for(int j=0;j<=n;j++)
            {
                float x=(i-n/2)*.5f,z=(j-n/2)*.5f;
                Vector3 p=Surface(x,z);
                float r=p.magnitude;
                p.y-=.018f+Mathf.SmoothStep(0,.72f,(r-19)/8);
                b.V(p,Color.Lerp(low,high,.13f+.54f*Mathf.PerlinNoise(x*.34f+9,z*.31f+8)));
                if(i==0||j==0)continue;
                int a=i*(n+1)+j;
                b.T(a,a-1,a-n-1); b.T(a-1,a-n-2,a-n-1);
            }
            Render("Heather slopes",b.Save("Field"),MaterialFor("Heather","GROUND"));
            var mt=MaterialFor("Distant violet");
            for(int ring=0;ring<4;ring++)
            {
                // A continuous skyline around all 360 degrees, with a bright valley in front.
                var band=new Batch();
                const int count=288, rows=8;
                Color foot=C("A9A2C0"), peak=C("544D80");
                for(int j=0;j<=count;j++)
                {
                    float a=2*Mathf.PI*(j%count)/count;
                    float x=Mathf.Cos(a),z=Mathf.Sin(a);
                    float valley=1-Mathf.SmoothStep(0,1,(z*.948f-x*.318f-.75f)*4.3f);
                    float ridged=1-Mathf.Abs(Mathf.PerlinNoise(x*(4+ring)+17*ring+.7f,z*5+23)*2-1);
                    float h=1.6f+valley*(.9f+ring*3.1f)*(ridged+.37f+.24f*Mathf.Cos(9*a+ring));
                    h+=ring*.77f+.41f*Mathf.Sin(21*a+ring)+.15f*Mathf.Cos(47*a);
                    for(int k=0;k<=rows;k++)
                    {
                        float u=k/(float)rows;
                        float r=21+ring*10+u*(ring==0?7:9)+2.5f*Mathf.Sin(6*a+u+ring);
                        Vector3 p=Polar(a+.09f*(1-u),r);
                        p.y=Mathf.Lerp(-2,h,Mathf.Pow(u,1.3f));
                        float shade=.74f+.22f*Mathf.Sin(14*a+u*3)+.09f*Mathf.Cos(41*a);
                        Color color=Color.Lerp(foot,peak*shade,Mathf.SmoothStep(0,1,u));
                        if(ring>1 && p.y>9+1.6f*Mathf.Sin(a*39)) color=Color.Lerp(color,C("FFE2DE"),.61f);
                        int idx=band.V(p,color);
                        if(k>0 && j>0) {band.T(idx,idx-1,idx-rows-1);band.T(idx-1,idx-rows-2,idx-rows-1);}
                    }
                }
                Render("Haze "+ring,band.Save("Fold "+ring),mt);
            }
        }

        Mesh Blades(bool sparse)
        {
            var b=new Batch();
            Color baseA=C("414F6C"),baseB=C("697A80"),tipA=C("A6BFC9"),tipB=C("FFEBC8");
            for(int j=0;j<(sparse?620:2700);j++)
            {
                float x=R(-2,2),z=R(-2,2),a=R(0,6.283f);
                Vector2 anchor=new Vector2(x,z);
                var p=new Vector3(x,-.018f,z);
                float seed=R();
                float height=R(.13f,.46f)*(.75f+.45f*Mathf.PerlinNoise(x+5,z+13));
                var side=Polar(a,R(.009f,.023f)*(sparse?1.9f:1));
                var lean=Polar(a+R(-1,1),R(.04f,.16f));
                Color bottom=Color.Lerp(baseA,baseB,R()), top=Color.Lerp(tipA,tipB,R());
                Color mid=Color.Lerp(bottom,top,.47f);
                var center=p+Vector3.up*height*.56f+lean*.28f;
                int k=b.V(p-side,bottom,0,seed,anchor);
                b.V(p+side,bottom,0,seed,anchor);
                b.V(center-side*.61f,mid,.56f,seed,anchor); b.V(center+side*.61f,mid,.56f,seed,anchor);
                b.V(p+Vector3.up*height+lean,top,1,seed,anchor);
                b.T(k,k+1,k+2); b.T(k+1,k+2,k+3); b.T(k+2,k+3,k+4);
            }
            return b.Save(sparse?"Far grass":"Silver blades");
        }

        Mesh Flowers()
        {
            var b=new Batch();
            Color stem=C("4B6072"), deep=C("8550C2"),tip=C("F5CEFF"), ivory=C("FFF2D3");
            for(int cluster=0;cluster<6;cluster++)
            {
                Vector3 point=Polar(R(0,6.28f),R(.3f,1.85f));
                for (int j=0;j<7;j++)
                {
                    var p=point+Polar(R(0,6.28f),R(.04f,.47f));
                    float seed=R(),h=R(.29f,.62f);
                    bool pale=seed>.72f;
                    Vector2 rootXZ=new Vector2(p.x,p.z);
                    int Add(Vector3 pos,Color c)=>b.V(pos,c,Mathf.Clamp01(pos.y/h),seed,rootXZ);
                    var top=p+Vector3.up*h;
                    var width=Polar(R(0,6.28f),.006f);
                    b.T(Add(p-width,stem),Add(p+width,stem),Add(top,deep));
                    for (int k=0;k<(pale?7:16);k++)
                    {
                        float a=k*(pale?.898f:2.4f);
                        float u=k/16f;
                        float s=pale?.039f:.034f*(1-.5f*u);
                        var center=top-Vector3.up*(pale?0:(1-u)*.165f);
                        var edge=center+Polar(a,s)+Vector3.up*(pale?.018f:.032f);
                        var side=Polar(a+1.57f,s*.47f);
                        var color=pale?ivory:Color.Lerp(C("C990FF"),tip,u);
                        int t=Add(center,pale?C("FFC15D"):deep);
                        b.T(t,Add(edge+side,color),Add(edge-side,color));
                    }
                }
            }
            return b.Save("Lupines");
        }

        void Plants()
        {
            var rich=Blades(false); var thin=Blades(true); var flowers=Flowers();
            var leaves=MaterialFor("Silver wind","BLADES");
            var lilac=MaterialFor("Lilac","BLADES","FLOWERS");
            for(int i=-6;i<=6;i++) for(int j=-6;j<=6;j++)
            {
                Vector3 p=new Vector3(i*4,0,j*4);
                if (p.magnitude>25) continue;
                var tile=Render("Meadow",p.magnitude<11?rich:thin,leaves,p);
                tile.transform.localRotation=Quaternion.Euler(0,90*dice.Next(4),0);
                if(p.magnitude<18 && R()<.84f || p==Vector3.zero)
                {
                    var detail=Render("Flowers",flowers,lilac,p);
                    detail.transform.localRotation=Quaternion.Euler(0,R(0,360),0);
                }
            }
        }

        void Limb(Batch b,Vector3 start,Vector3 end,float r0,float r1)
        {
            Vector3 axis=(end-start).normalized;
            var u=Vector3.Cross(axis,Vector3.forward).normalized;
            var v=Vector3.Cross(axis,u);
            Color dark=C("392C53"),lit=C("C3847B");
            Vector3 Radial(int i)=>u*Mathf.Cos(i*.785398f)+v*Mathf.Sin(i*.785398f);
            for(int i=0;i<8;i++)
            {
                var a=Radial(i); var d=Radial(i+1);
                var color=Color.Lerp(dark,lit,Mathf.Max(0,Vector3.Dot(a,new Vector3(-.4f,.35f,.86f))));
                b.Face(start+a*r0,start+d*r0,end+a*r1,color);
                b.Face(end+a*r1,start+d*r0,end+d*r1,color);
            }
        }

        void Trees()
        {
            var wood=new Batch(); var leaves=new Batch();
            Color shade=C("634379"), mid=C("D37DAB"), light=C("FFCABA");
            Vector3 tree=Surface(6.7f,6.6f);
            var elbow=tree+new Vector3(.35f,1.52f,.06f);
            var crown=tree+new Vector3(-.17f,2.95f,.12f);
            Limb(wood,tree-Vector3.up*.27f,elbow,.55f,.34f);
            Limb(wood,elbow,crown,.34f,.23f);
            for(int j=0;j<10;j++)
            {
                var toe=tree+Polar(j*.628f,R(.7f,1.7f));
                Limb(wood,tree+Vector3.up*.5f,Surface(toe.x,toe.z)-Vector3.up*.15f,.25f,.07f);
            }
            for(int j=0;j<14;j++)
            {
                float a=j*2.4f;
                var origin=j%4==0?elbow:crown;
                var bend=origin+Polar(a,R(.73f,1.62f))+Vector3.up*R(.31f,1.5f);
                Limb(wood,origin,bend,.19f,.095f);
                for(int k=0;k<4;k++)
                {
                    var p=bend+Polar(a+R(-1.25f,1.25f),R(.25f,1.65f))+Vector3.up*R(.21f,1.27f);
                    Limb(wood,bend,p,.102f,.024f);
                    float radius=R(.75f,1.53f);
                    for(int i=0;i<110;i++)
                    {
                        var rel=Polar(R(0,6.283f),Mathf.Sqrt(R())*radius);
                        float y=R(-.26f,.58f)-.36f*rel.sqrMagnitude/(radius*radius);
                        var center=p+rel+Vector3.up*y;
                        var col=Color.Lerp(shade,mid,Mathf.Clamp01(y+.67f));
                        col=Color.Lerp(col,light,Mathf.Clamp01(y-.23f*rel.x+R(-.15f,.25f)));
                        float s=R(.11f,.41f);
                        var flat=Polar(R(0,6.28f),s);
                        var up=Vector3.up*s*.61f+Polar(R(0,6.28f),s*.7f);
                        leaves.Face(center-flat,center+up,center+flat,col,1);
                        leaves.Face(center-flat,center-up,center+flat,col*.93f,1);
                        if(i%13!=0)continue;
                        int count=dice.Next(4,17);
                        for(int t=0;t<count;t++)
                        {
                            var q=center-Vector3.up*(t*.069f);
                            var w=Vector3.right*.047f*(1-t/(float)count);
                            leaves.Face(q-w,q+w,q-Vector3.up*.124f,Color.Lerp(mid,light,t/(float)count),1);
                        }
                    }
                }
            }
            var treeObject=Render("Silk tree",wood.Save("Copper bark"),MaterialFor("Bark"));
            var trunk=treeObject.AddComponent<CapsuleCollider>();
            trunk.center=tree+Vector3.up*2; trunk.radius=1.05f; trunk.height=5.5f;
            var canopy=Render("Trailing petals",leaves.Save("Orchid crown"),MaterialFor("Petals","CANOPY"));
            var shield=canopy.AddComponent<SphereCollider>();
            shield.center=tree+Vector3.up*5; shield.radius=3.45f;
            Render("Tree line",Forest(),MaterialFor("Spruce"));
        }

        internal Mesh Forest()
        {
            var treeline=new Batch();
            var random=new Random(272);
            float Scale(float a,float b)=>Mathf.Lerp(a,b,(float)random.NextDouble());
            for(int j=0;j<710;j++)
            {
                float angle=Scale(0,6.283f);
                var point=Polar(angle,Scale(23,36));
                float gap=Mathf.SmoothStep(0,1,(Mathf.Abs(point.x+point.z*.34f)-4)/9);
                if (point.z>0 && gap<.06f) continue;
                float high=Scale(1.6f,4.7f)*(.48f+.52f*gap)+.47f*Mathf.Sin(angle*15);
                point.y=FlightMath.Ground(point.x,point.z)-.82f;
                var across=Polar(angle+1.57f,1);
                var top=point+Vector3.up*high+across*Scale(-.14f,.14f);
                Color treeColor=Color.Lerp(C("525683"),C("ABA0C2"),Scale(.1f,.88f));
                for(int i=0;i<11;i++)
                {
                    var b=Vector3.Lerp(point,top,i*.078f);
                    var w=across*high*(.163f-.012f*i);
                    treeline.Face(b-w*Scale(.78f,1.27f),b+w*Scale(.77f,1.22f)+Vector3.up*.03f,
                        Vector3.Lerp(point,top,.22f+i*.078f),treeColor*(.96f+.013f*i));
                }
            }
            return treeline.Save("Blue spruce");
        }

        public GameObject Make()
        {
            root=new GameObject("First Light Meadow").transform;
            Land(); Plants(); Trees();
            var sun=new GameObject("Apricot sunlight").AddComponent<Light>();
            sun.transform.SetParent(root,false);
            sun.type=LightType.Directional;
            sun.color=C("FFE2BD");
            sun.intensity=1.24f;
            sun.transform.rotation=Quaternion.LookRotation(new Vector3(.395f,-.35f,-1));
            sun.shadows=LightShadows.None;
            sun.gameObject.AddComponent<UnityEngine.Rendering.Universal.UniversalAdditionalLightData>();
            var prefab=PrefabUtility.SaveAsPrefabAsset(root.gameObject,Prefab);
            Object.DestroyImmediate(root.gameObject);
            return (GameObject)PrefabUtility.InstantiatePrefab(prefab);
        }
    }
}
