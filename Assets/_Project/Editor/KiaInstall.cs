using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Titan.Awakening;
using Object=UnityEngine.Object;
using V=Titan.Editor.KiaCut.Vertex;
using static UnityEngine.Mathf;

namespace Titan.Editor
{
    [Unity.Scripting.LifecycleManagement.AutoStaticsCleanup]
    internal static partial class KiaInstall
    {
        const string Dir="Assets/_Project/Art/Kia/";
        static Dictionary<string,Material> palette=new();
        static Mesh library;
        static int serial;
        internal static void Save(Mesh m)
        {
            if(!library)
            {
                library=m;
                AssetDatabase.CreateAsset(m,AssetDatabase.GenerateUniqueAssetPath(Dir+"Frontage.asset"));
            }
            else AssetDatabase.AddObjectToAsset(m,library);
        }
        internal static Transform Child(Transform parent,string name)
        {
            var t=new GameObject(name).transform;t.SetParent(parent,false);return t;
        }
        internal static PracticeTarget Target(Collider c,Substance kind)
        {
            var t=c.gameObject.AddComponent<PracticeTarget>();
            t.surface=c;t.stableId="kia-"+(++serial);t.kind=kind;return t;
        }
        static void Prepare()
        {
            palette=new Dictionary<string,Material>();library=null;serial=0;
            var imp=(ModelImporter)AssetImporter.GetAtPath(Dir+"KiaBlock.fbx");
            imp.isReadable=true;
            imp.materialImportMode=ModelImporterMaterialImportMode.ImportStandard;
            imp.materialName=ModelImporterMaterialName.BasedOnMaterialName;
            imp.materialSearch=ModelImporterMaterialSearch.Local;imp.SaveAndReimport();
            var shader=AssetDatabase.LoadAssetAtPath<Shader>(Dir+"Travertine.shader");
            if(!shader || !shader.isSupported)throw new Exception("Kia shader unavailable");
            var names="Brick Joint Stone Trim Glass Frame Brown Green Red Walk Yellow Asphalt Iron Room Interior Leaf Bark Gold Photo Market Crack Soil Blossom Cypress".Split(' ');
            var colors="D3AE94 B28E7B B69070 E8D4BD 6290A7 30333A 624038 42832E BD2335 999597 E6BD57 525159 464245 383B3C E7DAC5 637742 685242 A68C4C FFFFFF FFFFFF 463329 513F33 D7A0E9 365347".Split(' ');
            for(int i=0;i<names.Length;i++)
            {
                var key=names[i];
                var path=Dir+key+".mat";
                var mat=AssetDatabase.LoadAssetAtPath<Material>(path);
                if(!mat){mat=new Material(shader){name=key};AssetDatabase.CreateAsset(mat,path);}
                ColorUtility.TryParseHtmlString("#"+colors[i],out var tint);mat.SetColor("_Tint",tint);
                int finish=key switch {"Glass"=>1,"Photo" or "Market"=>2,"Green" or "Red" or "Gold"=>3,"Crack"=>4,_=>0};
                if(finish==2)
                {
                    var src=Dir+(key=="Market"?"Market":"Kia")+".png";
                    var tex=(TextureImporter)AssetImporter.GetAtPath(src);
                    tex.npotScale=TextureImporterNPOTScale.None;tex.maxTextureSize=2048;
                    tex.wrapMode=TextureWrapMode.Clamp;tex.anisoLevel=4;tex.mipmapEnabled=true;tex.SaveAndReimport();
                    mat.SetTexture("_MainTex",AssetDatabase.LoadAssetAtPath<Texture2D>(src));
                }
                mat.SetFloat("_Finish",finish);mat.enableInstancing=true;EditorUtility.SetDirty(mat);palette[key]=mat;
            }
        }
        static void Facade(KiaBreach site)
        {
            var model=AssetDatabase.LoadAssetAtPath<GameObject>(Dir+"KiaBlock.fbx");
            var filters=model.GetComponentsInChildren<MeshFilter>(true).ToDictionary(m=>m.name.Split('.')[0]);
            Vector3 Centre(string name){var m=filters[name];return m.transform.TransformPoint(m.sharedMesh.bounds.center);}
            Vector3 garage=Centre("Kia_4_F0"),right=(Centre("Kia_5_F0")-garage).normalized,up=Vector3.up;
            var depth=Vector3.Cross(right,up).normalized;
            if(Vector3.Dot(Centre("Paving")-garage,depth)>0)depth=-depth;
            Vector3 Project(Vector3 w)=>new Vector3(Vector3.Dot(w,right),w.y,Vector3.Dot(w,depth));
            Vector3[] Points(MeshFilter f)=>f.sharedMesh.vertices.Select(p=>Project(f.transform.TransformPoint(p))).ToArray();
            var paving=Points(filters["Paving"]);
            float scale=26.4f/(paving.Max(p=>p.x)-paving.Min(p=>p.x));
            var door=Points(filters["Kia_4_F0"]);
            Vector3 delta=new Vector3(-19.8f-paving.Min(p=>p.x)*scale,-door.Min(p=>p.y)*scale,8-door.Max(p=>p.z)*scale);
            var road=new[]{new KiaCut(-15.4f,0,true),new KiaCut(-6.6f,0,true),new KiaCut(2.2f,0,true)};
            int photos=0,market=0;
            foreach(var pair in filters)
            {
                var name=pair.Key;var f=pair.Value;var mesh=f.sharedMesh;
                var mats=f.GetComponent<MeshRenderer>().sharedMaterials;
                bool street=name=="Paving";
                float x=street?0:(name[name.Length-4]-'4')*4.4f;
                int floor=street?0:name[name.Length-1]-'0';
                float y=floor*3.8f;
                var cut=new KiaCut(x,y);
                var pts=Points(f);
                var uv=mesh.uv;
                var data=new V[pts.Length];
                bool reverse=Vector3.Dot(Vector3.Cross(right,up),depth)*f.transform.localToWorldMatrix.determinant<0;
                for(int j=0;j<data.Length;j++)
                {
                    var p=pts[j]*scale+delta;
                    if(!street && floor>0 && x>=-4.5f)
                    {
                        p.z-=.36f*Clamp01(1-p.z);
                        if(p.z<-.4f && p.x< -5.95f)p.z+=.52f*Pow(Clamp01((-5.95f-p.x)/.65f),2);
                    }
                    data[j]=new V(p,uv.Length==pts.Length?uv[j]:default);
                }
                for(int k=0;k<mesh.subMeshCount;k++)
                {
                    string label=mats[k].name.Split('.')[0].Split('-').Last().Trim();
                    var mat=palette[label];
                    var tri=mesh.GetTriangles(k);
                    if(label=="Photo")photos+=tri.Length/3;
                    if(label=="Market")market+=tri.Length/3;
                    for(int j=0;j<tri.Length;j+=3)
                    {
                        var a=data[tri[j]];var b=data[tri[j+1]];var c=data[tri[j+2]];
                        float cx=(a.p.x+b.p.x+c.p.x)/3;
                        var dest=street?road[cx< -11?0:cx< -2.2f?1:2]:cut;
                        if(reverse)dest.Face(mat,a,c,b);else dest.Face(mat,a,b,c);
                    }
                }
                if(street)continue;
                void Box(string key,Vector3 p,Vector3 s,float ay=0)=>cut.Box(palette[key],p,s,Quaternion.Euler(0,ay,0));
                if(floor==0 && x< -5)
                {
                    cut.Box(palette["Red"],new Vector3(x,3.04f,-.5f),new Vector3(4.39f,.075f,1.08f),Quaternion.Euler(-10,0,0));
                    Box("Gold",new Vector3(x,2.935f,-1.03f),new Vector3(4.39f,.045f,.055f));
                    for(int a=-1;a<=1;a+=2)Box("Green",new Vector3(x+a*1.72f,1.5f,-.14f),new Vector3(.105f,3,.12f));
                }
                if(floor>0 && x>=-4.5f)
                {
                    Box("Trim",new Vector3(x,y+.13f,-.84f),new Vector3(4.39f,.087f,.08f));
                    if(x< -4)for(int j=0;j<14;j++)
                    {
                        float a=(j+.5f)*PI/28;
                        Box(j%4==0?"Frame":"Glass",new Vector3(-5.89f-.73f*Sin(a),y+1.86f,-.34f-.73f*Cos(a)),new Vector3(.084f,1.91f,.053f),a*Rad2Deg);
                    }
                }
                float time=x< -9?-1:1.88f+floor*.48f+Abs(x/4.4f)*.34f+(x< -5?.48f:0);
                cut.Build(site,name,time);
            }
            for(int branch=0;branch<5;branch++)
            {
                Vector3 p=new Vector3(0,.01f,-.04f);
                for(int j=0;j<7;j++)
                {
                    var end=p+new Vector3((branch-2)*.21f+.18f*Sin(j*16+branch),0,-.415f);
                    float high=j==4?.047f:.012f;
                    road[2].Box(palette["Crack"],(p+end)*.5f+Vector3.up*high,new Vector3(.05f,.012f,Vector3.Distance(p,end)+.03f),Quaternion.LookRotation(end-p));
                    p=end;
                }
            }
            for(int i=0;i<3;i++)road[i].Build(site,i==2?"Paving":"Paving "+i,i==0?-1:i==1?2.36f:1.68f);
            site.modules=site.frontage.GetComponentsInChildren<KiaModule>(true);
            Debug.Log($"[009] FBX modules={filters.Count} scale={scale} door {door.Min(p=>p.x)*scale+delta.x:F2}..{door.Max(p=>p.x)*scale+delta.x:F2} photo/market tris={photos}/{market} cells={site.modules.Sum(m=>m.pieces.Length)}");
        }

        static void Mark(Object item)
        {
            EditorUtility.SetDirty(item);
            if(PrefabUtility.IsPartOfPrefabInstance(item))PrefabUtility.RecordPrefabInstancePropertyModifications(item);
        }
        public static void Run()
        {
            try
            {
                if(!Environment.GetCommandLineArgs().Contains("-titan009"))throw new InvalidOperationException("CLI only");
                var scene=EditorSceneManager.OpenScene(BootChecks.Boot);
                var f=Object.FindAnyObjectByType<BattleField>(FindObjectsInactive.Include);
                if(!f.kia)
                {
                    Prepare();
                    if(!RenderSettings.sun)RenderSettings.sun=Object.FindObjectsByType<Light>().First(l=>l.type==LightType.Directional);
                    var site=f.gameObject.AddComponent<KiaBreach>();site.field=f;f.kia=site;
                    site.frontage=Child(f.transform,"Kia | Daily Market");site.frontage.position=new Vector3(0,.2f,78);
                    site.fissure=Child(site.frontage,"Fault light").gameObject.AddComponent<Light>();
                    site.fissure.transform.localPosition=new Vector3(0,1,-2);site.fissure.type=LightType.Point;
                    site.fissure.color=new Color(1,.46f,.113f);site.fissure.range=16;site.fissure.enabled=false;
                    Facade(site);Garden(f);
                    f.gameObject.AddComponent<AtaHud>().site=site;
                    f.Motor.settings.release=.57f;
                    f.targets=f.Motor.meadow.GetComponentsInChildren<PracticeTarget>(true);
                    Mark(f);Mark(f.Motor);Mark(f.king);Mark(f.ground);Mark(site);
                    AssetDatabase.SaveAssets();
                    EditorSceneManager.MarkSceneDirty(scene);
                    if(!EditorSceneManager.SaveScene(scene))throw new IOException("Boot");
                    Debug.Log($"[009] Saved Boot {f.targets.Length} solids, frontage {site.frontage.lossyScale}, sun {RenderSettings.sun.name}");
                }
                BootSmoke.Run();
            }
            catch(Exception e){Debug.LogException(e);EditorApplication.Exit(1);}
        }
    }
}
