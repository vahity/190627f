using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEditor;
using Titan.Awakening;
using static UnityEngine.Mathf;

namespace Titan.Editor
{
    // Geometry is authored once in the Editor. No world generator runs during gameplay.
    internal sealed class DawnGeometry
    {
        public const string Folder="Assets/_Project/Art/Dawn/";
        readonly List<Vector3> v=new List<Vector3>(),uv=new List<Vector3>();
        readonly List<Color> colors=new List<Color>();
        readonly List<int> indices=new List<int>();
        readonly System.Random random=new System.Random(9347);
        float R(float min=0,float max=1)=>Mathf.Lerp(min,max,(float)random.NextDouble());
        static Vector3 Y=>Vector3.up;
        static Vector3 Dir(float a)=>new Vector3(Cos(a),0,Sin(a));
        static float Ground(Vector3 p)=>FlightMath.Ground(p.x,p.z);
        static Color C(int rgb)=>new Color((rgb>>16)/255f,((rgb>>8)&255)/255f,(rgb&255)/255f).linear;
        static Color Mix(int x,int y,float t)=>Color.Lerp(C(x),C(y),t);
        void Point(Vector3 p,Color c,float kind,float x=0,float y=0)
        {
            v.Add(p); uv.Add(new Vector3(x,y,kind)); colors.Add(c);
        }
        void Tri(int a,int b,int c)
        {
            indices.Add(a); indices.Add(b); indices.Add(c);
        }
        void Quad(int a,int b,int c,int d) { Tri(a,b,c); Tri(a,c,d); }
        void Join(int n)
        {
            int k=v.Count-1;
            Quad(k-n-2,k-1,k,k-n-1);
        }
        public Mesh Save(string name)
        {
            string path=Folder+name+".asset";
            var m=AssetDatabase.LoadAssetAtPath<Mesh>(path);
            if(!m) { m=new Mesh{name=name}; AssetDatabase.CreateAsset(m,path); }
            m.Clear();
            m.indexFormat=v.Count>65000?IndexFormat.UInt32:IndexFormat.UInt16;
            m.SetVertices(v); m.SetColors(colors); m.SetUVs(0,uv); m.SetTriangles(indices,0);
            m.RecalculateNormals(); m.RecalculateBounds();
            EditorUtility.SetDirty(m);
            v.Clear(); colors.Clear(); uv.Clear(); indices.Clear();
            return m;
        }
        static float Path(Vector3 p)
        {
            float x=p.x-1.6f*Sin(.31f*p.z)-.21f*Sin(p.z*1.35f);
            float fork=(p.x+4+p.z*.61f)+.84f*Sin(p.z*.73f);
            float rough=PerlinNoise(p.x*1.24f+40,p.z*.92f+80);
            return SmoothStep(0,1,(Min(Abs(x),Abs(fork)*1.75f)-.15f-.66f*rough)*1.34f);
        }
        public Mesh Shelf()
        {
            const int n=172;
            for(int j=0;j<=96;j++)
            for(int i=0;i<=n;i++)
            {
                float a=i*PI*2/n;
                float r=j<90?Max(.004f,j*.2f):18+(j-90);
                var p=Dir(a)*(r+Clamp01(r-17)*(.48f*Sin(9*a)+.3f*Cos(15*a)));
                p.y=Ground(p);
                float moss=PerlinNoise(p.x*.33f+50,p.z*.31f+16);
                Color col=Color.Lerp(Mix(0x926447,0xd4a26b,moss),Mix(0x435039,0x93904e,moss),Path(p));
                if(r>=18) col=Color.Lerp(col,C(0x544658),Clamp01(r-18));
                Point(p,col*R(.86f,1.08f),5);
                if(i*j>0) Join(n);
            }
            indices.Reverse();
            return Save("Garden escarpment");
        }
        void Blade(Vector3 p,Vector3 side,Vector3 end,Color c,bool flower)
        {
            int i=v.Count;
            var bend=Vector3.Lerp(p,end,.54f)+Y*.037f;
            Point(p-side,c*.18f,1,0,0);
            Point(p+side,c*.18f,1,1,0);
            Point(bend-side*.74f,c*.7f,1,0,.54f);
            Point(bend+side*.74f,c*.7f,1,1,.54f);
            Point(end,c,1,.5f,1);
            Quad(i,i+2,i+3,i+1); Tri(i+2,i+4,i+3);
            if(!flower) return;
            Color petals=R()<.14f?C(0xffedb5):Mix(0x955eda,0xefbcff,R());
            for(int j=0;j<7;j++)
            {
                var axis=Dir(j*2.4f);
                var b=end-Y*(j*.013f);
                var wing=Vector3.Cross(axis,Y)*(.012f+j*.0015f);
                int k=v.Count;
                Point(b,petals*.7f,1,0,1);
                Point(b+wing+axis*.032f+Y*.018f,petals*1.45f,1,.5f,1);
                Point(b-wing+axis*.032f+Y*.018f,petals*1.15f,1,1,1);
                Tri(k,k+1,k+2);
            }
        }
        public Mesh Grass(int q)
        {
            for(int i=0;i<1950;i++)
            {
                var p=Dir((q+R())*PI*.5f)*(17.45f*Pow(R(),.61f));
                float mass=PerlinNoise(p.x*.56f+24,p.z*.48f+52);
                if(Path(p)<R(.08f,.96f) || mass<R(.08f,.49f)) continue;
                float h=R(.13f,.36f)*(.45f+mass);
                float a=R(-.68f,.9f);
                var tint=Mix(0x52806a,0xb7b268,PerlinNoise(p.x*.18f+30,p.z*.2f+91));
                bool patch=PerlinNoise(p.x*.46f+53,p.z*.37f+131)>.63f;
                for(int j=0;j<9;j++)
                {
                    var b=p+Dir(j*2.4f)*R(.01f,.167f);
                    b.y=Ground(b)-.025f;
                    var top=b+Y*h*R(.53f,1.14f)+Dir(a+R(-1,1))*h*R(.19f,.89f);
                    bool flower=patch && j%3==0;
                    if(flower) top+=Y*.167f;
                    Blade(b,Dir(R(0,PI))*R(.012f,.026f),top,tint*R(.73f,1.38f),flower);
                }
            }
            return Save("Sage and salvia "+q);
        }
        // Profile pairs are height and radius in local metres.
        void Lathe(Vector3 o,float scale,int n,Color c,int kind,params float[] profile)
        {
            for(int j=0;j<profile.Length;j+=2)
            for(int i=0;i<=n;i++)
            {
                var p=o+scale*(Dir(2*PI*i/n)*profile[j+1]+Y*profile[j]);
                Point(p,c,kind,(float)i/n,(float)j/(profile.Length-2));
                if(i*j>0) Join(n);
            }
        }
        public Mesh Cypress(int seed)
        {
            Lathe(Vector3.zero,1,8,C(0x714833),4,0,.17f,1,.11f,5,.008f);
            var tilt=Dir(seed*2.18f)*.21f;
            for(int j=0;j<92;j++)
            {
                float f=j/92f;
                var dir=Dir(j*2.384f+R(-.3f,.3f));
                var side=Vector3.Cross(dir,Y);
                var start=Y*(.42f+5.23f*f)+tilt*f;
                float radius=(.33f+.52f*Sin(PI*Pow(f,.59f)))*R(.72f,1.1f)*(1-.67f*f);
                var tip=start+dir*radius+Y*R(.2f,.72f);
                int k=v.Count;
                Point(start-side*.047f,C(0x483a27),0);
                Point(start+side*.047f,C(0x483a27),0);
                Point(tip,C(0x896046),0);
                Tri(k,k+1,k+2);
                for(int b=0;b<3;b++)
                {
                    var foot=Vector3.Lerp(start,tip,.23f+b*.27f);
                    var top=foot+dir*(radius*.32f)+Y*R(.56f,1.34f)*(1-.31f*f);
                    var wing=Dir(j*2.38f+1.57f+R(-1,1))*(.21f+radius*.48f);
                    var col=Mix(0x153332,0x688350,.12f+f*.42f+R(0,.35f));
                    k=v.Count;
                    Point(foot-wing,col*.44f,2,0,0); Point(foot+wing,col*.44f,2,1,0);
                    Point(top+wing*.44f,col*1.38f,2,1,1); Point(top-wing*.44f,col*1.38f,2,0,1);
                    Quad(k,k+1,k+2,k+3);
                }
            }
            return Save("Cypress "+seed);
        }
        public Mesh Rock(int id,bool cliff)
        {
            int n=cliff?26:12;
            float[] ring=cliff?new[]{.05f,.32f,.53f,.68f,.89f,1,.95f,.61f,.009f}:new[]{.64f,.97f,1,.81f,.5f,.008f};
            float[] level=cliff?new[]{-1.6f,-1.23f,-.89f,-.64f,-.35f,-.21f,-.058f,-.014f,0}:new[]{-.38f,-.04f,.46f,.81f,.99f,1.05f};
            for(int j=0;j<ring.Length;j++)
            for(int i=0;i<=n;i++)
            {
                float a=2*PI*i/n;
                float r=ring[j]*(1+.12f*Sin(3*a+id)+.084f*Cos(5*a+id)+.067f*Sin(8*a+.61f*j));
                var p=Dir(a)*r;
                p.y=level[j]+ring[j]*.067f*Sin(a*3+id+.65f*j);
                p.x+=p.y*.19f;
                Color stone=Mix(0x41384a,0xb68363,.18f+.65f*j/ring.Length+.12f*Cos(a*5));
                if(cliff && j>=7) stone=C(0x657248);
                Point(p,stone,4);
                if(i*j>0) Join(n);
            }
            return Save((cliff?"Hanging basalt ":"Ochre boulder ")+id);
        }
        public Mesh Ranges()
        {
            for(int layer=0;layer<3;layer++)
            {
                const int n=190;
                for(int j=0;j<=8;j++)
                for(int i=0;i<=n;i++)
                {
                    float a=2*PI*i/n;
                    var dir=Dir(a);
                    float f=j/8f;
                    float ridges=PerlinNoise(dir.x*7+layer*11+23,dir.z*7+63);
                    float rim=1-SmoothStep(0,1,(dir.z-.87f)/.12f);
                    float h=Lerp(-57,(12+layer*14+ridges*ridges*82)*rim-9,f);
                    float dist=92+layer*55+f*36+12*Sin(9*a+layer+f)+7*Cos(28*a+.5f*f);
                    var p=dir*dist+Y*(h+3*Cos(39*a+f*.42f));
                    Point(p,Mix(0x292843,0x897494,f),4);
                    if(i*j>0) Join(n);
                }
            }
            indices.Reverse();
            return Save("Zagros ridgelines");
        }
        public Mesh Spire()
        {
            var gold=C(0xedac48);
            var teal=C(0x168895);
            Lathe(Vector3.zero,1,16,C(0xb3895e),4,0,1.54f,1,1.6f,1.24f,1.2f,14,.77f,14.4f,1.32f,15,1.34f,15.2f,.74f,19,.58f);
            Lathe(Vector3.zero,1,20,teal,3,2,1.22f,3,1.18f,11,.94f,13.8f,.82f);
            foreach(float h in new[]{3f,7,10,12,13.9f,15,17,19})
            {
                float radius=h==15?1.38f:h>15?.74f:1.35f-.032f*h;
                Lathe(Vector3.up*h,1,16,gold,0,0,radius,.16f,radius,.26f,radius*.92f);
            }
            Lathe(Vector3.zero,1,20,teal,3,19,.79f,19.5f,.81f,20.1f,.58f,21.3f,.03f);
            Lathe(Vector3.zero,1,12,gold,0,20.53f,.12f,21.62f,.08f,21.8f,.24f,22.02f,.1f,22.9f,.01f);
            return Save("Minaret");
        }
        public Mesh Dome()
        {
            Lathe(Vector3.zero,1,16,C(0xbe966b),4,0,6.12f,4.6f,6.12f,4.75f,6.31f,5.1f,6.31f,5.3f,5.4f,7.14f,5.4f);
            Lathe(Vector3.zero,1,48,C(0x167e8b),3,5.2f,5.48f,6.4f,5.48f,7,5.3f,7.9f,5.54f,8.8f,5.48f,9.55f,5.2f,10.5f,4.51f,11.43f,3.54f,12.41f,2.1f,13.56f,.59f,14,.05f);
            foreach(float h in new[]{5.14f,6.7f,7.3f})
                Lathe(Y*h,1,40,C(0xf6b346),0,0,5.56f,.17f,5.56f);
            Lathe(Vector3.zero,1,12,C(0xfbc45b),0,13.35f,.48f,14,.42f,14.4f,.12f,14.7f,.28f,15,.12f,16.3f,.01f);
            return Save("Turquoise gonbad");
        }
        public Mesh Clouds()
        {
            for(int j=2;j>=0;j--)
            {
                int i=v.Count;
                for(int k=0;k<4;k++) Point(Dir(.785398f+k*PI*.5f)*345-Y*(15+9*j),Color.white,0);
                Quad(i,i+1,i+2,i+3);
            }
            return Save("Cloud strata");
        }
    }
}
