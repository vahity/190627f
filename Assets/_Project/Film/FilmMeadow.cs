#if UNITY_EDITOR
using System.Collections.Generic;
using UnityEngine;
using Titan.Awakening;
using static UnityEngine.Mathf;

namespace Titan.Film
{
    // Fixed world roots, distance-banded species and a shared imprint of the live ScarField.
    public sealed class FilmMeadow : MonoBehaviour
    {
        public Material foliage;
        public DawnTake take;
        readonly List<Mesh> owned=new();
        readonly List<Vector3> pos=new();
        readonly List<Color> colors=new();
        readonly List<Vector4> attr=new();
        readonly List<int> tris=new();
        readonly System.Random random=new(210);
        Texture2D map;
        const int W=221;
        readonly byte[] mask=new byte[W*W];
        Vector3 root;
        float density;
        int plays;
        float R(float a=0,float b=1)=>Lerp(a,b,(float)random.NextDouble());
        Vector3 Dir(float a)=>new Vector3(Cos(a),0,Sin(a));
        int Add(Vector3 p,Color c,float f)
        {
            pos.Add(p);colors.Add(c);attr.Add(new Vector4(root.x,root.z,f,density));return pos.Count-1;
        }
        void Face(int a,int b,int c){tris.Add(a);tris.Add(b);tris.Add(c);}
        void Rosette(Vector3 p,float size,Color c,int count,float flex)
        {
            int center=Add(p,c*.73f,flex);
            for(int i=0;i<count;i++)
            {
                float a=i*PI*2/count;
                int v=Add(p+(Dir(a)+Vector3.up*R(.12f,.58f))*size,c,flex);
                Add(p+Dir(a+2.94f/count)*size*.75f,c*1.41f,flex);
                Face(center,v,v+1);
            }
        }
        void Patch(int x,int z)
        {
            pos.Clear();colors.Clear();attr.Clear();tris.Clear();
            for(int i=0;i<470;i++)
            {
                float a=x+R(0,12),b=z+R(0,12);
                float path=Abs(a-1.6f*Sin(.095f*b));
                if(path<1.38f || b>72 && Abs(a+6.6f)<13.7f || b>83)continue;
                float patch=PerlinNoise(44+a*.41f,79+b*.32f);
                if(patch<R(.17f,.61f))continue;
                root=new Vector3(a,FlightMath.Bed(a,b)-.027f,b);
                density=R();
                if(path<1.92f || i%17==0)
                {
                    Rosette(root+Vector3.up*.034f,R(.035f,.138f),new Color(.31f,.218f,.146f),9,0);
                    continue;
                }
                int species=Clamp((int)((PerlinNoise(a*.24f+61,b*.19f+92)+R(-.15f,.15f))*4),0,3);
                float h=R(.13f,.29f)*(.66f+patch)*(species==1?1.54f:1);
                Color leaf=species switch{0=>new Color(.19f,.32f,.11f),1=>new Color(.39f,.35f,.109f),
                    2=>new Color(.071f,.219f,.115f),_=>new Color(.214f,.278f,.098f)};
                int count=species==1?6:9;
                for(int j=0;j<count;j++)
                {
                    float rot=j*2.39f+i;
                    var d=Dir(rot);
                    var foot=root+d*R(.01f,.18f);
                    var wing=Dir(rot+1.57f)*(species==2?.023f:.011f);
                    float length=h*R(.62f,1.19f);
                    float droop=R(.18f,.89f);
                    Vector3 top=foot;
                    for(int k=0;k<4;k++)
                    {
                        float f=k/3f;
                        top=foot+Vector3.up*length*(f-.21f*f*f* droop)+d*length*(.08f*f+droop*f*f);
                        var width=wing*(1-.98f*f*f);
                        int q=Add(top-width,leaf*(.31f+f*.88f),f);
                        Add(top+width,leaf*(.42f+.92f*f),f);
                        if(k>0){Face(q-2,q,q-1);Face(q-1,q,q+1);}
                    }
                    if(species==1 && j<2)
                        for(int k=0;k<5;k++)Rosette(top+Vector3.up*(k*.016f),.014f,new Color(.63f,.44f,.14f),3,1);
                    if(species==3 && j==1 || j==0 && patch>.64f)
                        Rosette(top,.047f,i%2==0?new Color(.78f,.36f,.81f):new Color(.94f,.66f,.31f),6,1);
                }
            }
            if(pos.Count==0)return;
            var m=new Mesh{name="Saffron and fescue",indexFormat=UnityEngine.Rendering.IndexFormat.UInt32};
            m.SetVertices(pos);m.SetColors(colors);m.SetUVs(0,attr);m.SetTriangles(tris,0);m.RecalculateNormals();
            owned.Add(m);
            var o=new GameObject("Garden "+x+" "+z);
            o.transform.SetParent(transform,false);
            o.AddComponent<MeshFilter>().sharedMesh=m;o.AddComponent<MeshRenderer>().sharedMaterial=foliage;
        }
        void Start()
        {
            map=new Texture2D(W,W,TextureFormat.R8,false,true){wrapMode=TextureWrapMode.Clamp};
            map.SetPixelData(mask,0);map.Apply();Shader.SetGlobalTexture("_Trampled",map);
            for(int x=-36;x<36;x+=12)for(int z=-12;z<84;z+=12)Patch(x,z);
        }
        void LateUpdate()
        {
            var p=take.Position;
            Shader.SetGlobalVector("_FilmWind",new Vector4(p.x,p.y,p.z,take.Seconds));
            if(plays==take.field.effects.Plays)return;
            plays=take.field.effects.Plays;
            for(int i=0;i<mask.Length;i++)
                mask[i]=(byte)(Abs(take.field.ground.Depth((i%W-110)*.8f,(i/W-110)*.8f))>.012f?255:0);
            map.SetPixelData(mask,0);map.Apply();
        }
        void OnDestroy(){foreach(var m in owned)Destroy(m);if(map)Destroy(map);Shader.SetGlobalTexture("_Trampled",null);}
    }
}
#endif
