using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEditor;
using UnityEditor.SceneManagement;
using Titan.Awakening;
using Object=UnityEngine.Object;
using static UnityEngine.Mathf;

namespace Titan.Editor
{
    internal static class MehrUpgrade
    {
        const string Dir="Assets/_Project/Art/MehrB/";
        static void Mark(Object o)
        {
            EditorUtility.SetDirty(o);
            if(PrefabUtility.IsPartOfPrefabInstance(o))PrefabUtility.RecordPrefabInstancePropertyModifications(o);
        }
        static Transform Child(Transform parent,string name)
        {
            var t=new GameObject(name).transform;
            t.SetParent(parent,false); return t;
        }
        static Vector3 Point(BinaryReader b)=>new Vector3(b.ReadSingle(),b.ReadSingle(),b.ReadSingle());
        static void Sculpture(StoneKing king)
        {
            var shader=AssetDatabase.LoadAssetAtPath<Shader>("Assets/_Project/Art/FirstLight/Carving.shader");
            var mat=AssetDatabase.LoadAssetAtPath<Material>(Dir+"Carving.mat");
            if(!mat){mat=new Material(shader); AssetDatabase.CreateAsset(mat,Dir+"Carving.mat");}
            var pieces=king.rig.GetComponentsInChildren<MeshFilter>(true).ToDictionary(f=>f.name);
            var carved=new List<Renderer>();
            king.fallbackHead=pieces["Head"].sharedMesh;
            king.fallbackJaw=pieces["Jaw"].sharedMesh;
            foreach(string name in new[]{"SM_COL_Mehr_B","CarvedRelief"})
            {
                bool light=name=="CarvedRelief";
                using var reader=new BinaryReader(File.OpenRead("ArtSource/Exports/MehrB/"+name+".bin"));
                int count=reader.ReadInt32();
                for(int j=0;j<count;j++)
                {
                    var key=reader.ReadString();
                    reader.ReadString(); Point(reader);
                    int n=reader.ReadInt32();
                    var points=new Vector3[n]; var normals=new Vector3[n];
                    var colors=new Color[n]; var triangles=new int[n];
                    for(int i=0;i<n;i++)
                    {
                        points[i]=Point(reader); normals[i]=Point(reader);
                        int rgb=reader.ReadInt32();
                        var c=new Color((rgb>>16)/255f,((rgb>>8)&255)/255f,(rgb&255)/255f).linear;
                        c.a=rgb==0xff7900 || rgb==0xffd75a?1:rgb==0xe6a13d?.6f:0;
                        colors[i]=c; triangles[i]=i;
                    }
                    var path=Dir+key+(light?" Relief":"")+".asset";
                    var mesh=AssetDatabase.LoadAssetAtPath<Mesh>(path);
                    if(!mesh)
                    {
                        mesh=new Mesh{name=key,indexFormat=IndexFormat.UInt32,vertices=points,normals=normals,colors=colors,triangles=triangles};
                        mesh.RecalculateBounds(); AssetDatabase.CreateAsset(mesh,path);
                    }
                    var mf=pieces[key];
                    var r=mf.GetComponent<MeshRenderer>();
                    if(!light)
                    {
                        mf.sharedMesh=mesh;
                        if(key=="Head" || key=="Jaw")
                        {
                            r.sharedMaterial=mat; carved.Add(r);
                            var box=mf.GetComponent<BoxCollider>();
                            box.center=mesh.bounds.center; box.size=mesh.bounds.size*.94f;
                        }
                        continue;
                    }
                    var detail=Child(mf.transform,key+" relief");
                    detail.gameObject.AddComponent<MeshFilter>().sharedMesh=mesh;
                    var low=detail.gameObject.AddComponent<MeshRenderer>();
                    low.sharedMaterial=mat; carved.Add(low);
                    var group=mf.gameObject.AddComponent<LODGroup>();
                    group.fadeMode=LODFadeMode.CrossFade; group.animateCrossFading=true;
                    group.SetLODs(new[]{new LOD(.034f,new Renderer[]{r}),new LOD(.001f,new Renderer[]{low})});
                    group.RecalculateBounds();
                }
            }
            king.carving=carved.ToArray();
            PrefabUtility.SaveAsPrefabAsset(king.rig.gameObject,"Assets/_Project/Prefabs/MehrB.prefab");
            Debug.Log("[007] B rigid pieces "+pieces.Count+" carved renderers "+carved.Count);
        }
        static void Audio(StoneKing king)
        {
            var a=king.gameObject.GetComponent<MehrDialogue>();
            if(a){king.audioDirector=a;return;}
            a=king.gameObject.AddComponent<MehrDialogue>();
            AudioClip Clip(string key)
            {
                var path=Dir+key+".wav";
                var importer=(AudioImporter)AssetImporter.GetAtPath(path);
                var settings=importer.defaultSampleSettings;
                settings.loadType=AudioClipLoadType.DecompressOnLoad;
                settings.compressionFormat=AudioCompressionFormat.PCM;
                importer.defaultSampleSettings=settings;
                importer.SaveAndReimport();
                return AssetDatabase.LoadAssetAtPath<AudioClip>(path);
            }
            AudioClip[] Pair(string key)=>new[]{Clip(key+"1"),Clip(key+"2")};
            a.EntranceRoars=Pair("Emergence"); a.ChargeRoars=Pair("Rush"); a.AttackRoars=Pair("Attack");
            a.PainRoars=Pair("Pain"); a.HeavyDamageRoars=Pair("Wound");
            a.BattleLoop=Clip("Ramparts");
            king.audioDirector=a;
            Debug.Log("[007] Archived loop "+a.BattleLoop.samples);
        }
        static void Soil(BattleField f)
        {
            var g=f.ground;
            g.terrain.gameObject.SetActive(false);Mark(g.terrain.gameObject);
            var root=Child(f.transform,"Plain of Mehr");
            g.observer=f.Motor.wake.head.transform;
            g.tiles=new MeshFilter[121];
            const int w=41;
            var pts=new Vector3[w*w]; var colors=new Color[w*w];
            var uv=new List<Vector3>(); var indices=new List<int>();
            for(int j=0;j<w*w;j++)
            {
                uv.Add(new Vector3(0,0,5));
                if(j%w<40 && j/w<40)indices.AddRange(new[]{j,j+w,j+1,j+1,j+w,j+w+1});
            }
            for(int id=0;id<121;id++)
            {
                string key="Plain "+id;
                var t=Child(root,key);
                t.gameObject.layer=EmberFlight.FloorLayer;
                string path=Dir+key+".asset";
                var m=AssetDatabase.LoadAssetAtPath<Mesh>(path);
                if(!m)
                {
                    for(int j=0;j<pts.Length;j++)
                    {
                        float x=((id%11)*40+j%w-220)*.4f,z=((id/11)*40+j/w-220)*.4f;
                        pts[j]=new Vector3(x,FlightMath.Bed(x,z),z);
                        float moss=PerlinNoise(x*.29f+105,z*.27f+91);
                        float grain=PerlinNoise(x*1.83f+160,z*1.88f+160);
                        float pathWidth=Abs(x-2.9f*Sin(z*.22f)-.86f*Sin(z*.35f));
                        float trail=SmoothStep(0,1,(pathWidth-.35f+moss)*.42f)*SmoothStep(0,1,(Abs(z+Sin(x*.23f)*3)+moss)*.43f);
                        Color grass=Color.Lerp(new Color(.044f,.067f,.028f),new Color(.326f,.279f,.079f),moss);
                        colors[j]=Color.Lerp(new Color(.416f,.241f,.115f),grass,trail)*(.67f+.52f*grain);
                    }
                    m=new Mesh{name=key,vertices=pts,colors=colors};
                    m.SetUVs(0,uv); m.SetTriangles(indices,0); m.RecalculateNormals();
                    AssetDatabase.CreateAsset(m,path);
                }
                var mf=t.gameObject.AddComponent<MeshFilter>(); mf.sharedMesh=m; g.tiles[id]=mf;
                var r=t.gameObject.AddComponent<MeshRenderer>(); r.sharedMaterial=f.fx.rock;
                r.shadowCastingMode=ShadowCastingMode.Off;
                t.gameObject.AddComponent<MeshCollider>().sharedMesh=m;
            }
        }
        static void Landscape(BattleField f)
        {
            var meadow=f.Motor.meadow.transform;
            var garden=meadow.Find("Gardens of the dawn");
            var bridge=meadow.Find("Shafaq");
            var shift=new Vector3(0,1.3f,56);
            bridge.localPosition+=shift; Mark(bridge);
            var cells=new Dictionary<Mesh,Mesh>();
            void Cut(PracticeTarget target,MeshFilter face,Renderer[] levels)
            {
                var bay=target.gameObject.AddComponent<BreakBay>();
                target.bay=bay;
                if(target.kind!=Substance.Cypress)target.kind=Substance.Masonry;
                bay.solid=(MeshCollider)target.surface; bay.face=face; bay.tiers=levels;
                if(!cells.TryGetValue(face.sharedMesh,out var cell))
                {
                    var path=Dir+"Fracture "+cells.Count+".asset";
                    float scale=face.transform.lossyScale.magnitude;
                    float edge=(target.kind==Substance.Cypress || target.stableId.StartsWith("stone-")) ? .32f : 2.6f/scale;
                    cell=new MasonryBake().Bake(face.sharedMesh,path,Clamp(edge,.062f,1.24f));
                    cells.Add(face.sharedMesh,cell);
                }
                bay.cells=cell; Mark(target);
            }
            void Place(Transform t,Vector3 p)
            {
                t.localPosition=p; Mark(t);
            }
            Vector3 OnGround(Vector3 p)=>new Vector3(p.x,FlightMath.Bed(p.x,p.z),p.z);
            foreach(var target in f.targets)
            {
                if(target.bay)continue;
                var t=target.transform;
                var p=t.localPosition;
                if(target.stableId=="west-gate")
                {
                    p=new Vector3(-34,0,-18);
                    var face=t.GetComponentsInChildren<MeshFilter>(true).First(m=>m.name.EndsWith("LOD0"));
                    var c=(MeshCollider)target.surface;
                    c.sharedMesh=face.sharedMesh;
                    c.transform.localPosition=face.transform.localPosition;
                    c.transform.localRotation=face.transform.localRotation;
                    c.transform.localScale=face.transform.localScale;
                    Mark(c); Mark(c.transform);
                    Cut(target,face,t.GetComponentsInChildren<Renderer>(true));
                }
                else if(target.kind==Substance.Cypress)
                {
                    int n=int.Parse(target.stableId.Substring(8));
                    p.x=Sign(p.x)*(13+(n/5)*7)+p.x*.55f;
                    p.z=p.z*(n<10?2.36f:3.3f);
                    var trunk=target.surface;
                    trunk.enabled=false; Mark(trunk);
                    var foliage=t.gameObject.AddComponent<MeshCollider>();
                    foliage.sharedMesh=t.GetComponent<MeshFilter>().sharedMesh;
                    target.surface=foliage; Mark(target);
                    Cut(target,t.GetComponent<MeshFilter>(),new Renderer[]{t.GetComponent<MeshRenderer>()});
                }
                else if(target.stableId!="stone-00")
                {
                    p*=1.87f;
                    Cut(target,t.GetComponent<MeshFilter>(),new Renderer[]{t.GetComponent<MeshRenderer>()});
                    target.kind=Substance.Rock; Mark(target);
                }
                Place(t,OnGround(p));
            }
            int serial=0,arc=-1;
            var offsets=new[]{new Vector3(40,0,0),new Vector3(-28,0,0),new Vector3(0,6,-57),new Vector3(22,0,36)};
            Vector3 delta=shift;
            bool islands=false,arcs=false;
            foreach(Transform t in garden)
            {
                var mf=t.GetComponent<MeshFilter>();
                if(!mf || t.GetComponent<PracticeTarget>() || t.name=="Sage" || t.name=="Terraced garden" ||
                    t.name=="Cloud sea" || t.name=="Highlands")continue;
                var p=t.localPosition;
                if(t.name=="Suspended terrace")
                {
                    islands=true;
                    var horizontal=new Vector3(p.x,0,p.z);
                    delta=horizontal*(113/Max(Abs(p.x),Abs(p.z))-1);
                    delta.y=Max(0,12-p.y);
                }
                if(islands && t.name.StartsWith("Span"))arcs=true;
                if(arcs && arc<51)
                {
                    arc++;
                    delta=offsets[arc/13];
                }
                else if(arcs && arc==51)
                {
                    arc++; delta=new Vector3(0,3,-68);
                }
                if(t.name=="Ruined foundation")
                {
                    var dir=new Vector3(p.x,0,p.z);
                    delta=dir*(94/Max(Abs(p.x),Abs(p.z))-1)+Vector3.up*2;
                }
                if(t.name=="Shingle")Place(t,OnGround(p*1.77f));
                else Place(t,p+delta);
                var target=t.gameObject.AddComponent<PracticeTarget>();
                target.stableId="dawn-"+serial++;
                var collider=t.gameObject.AddComponent<MeshCollider>();
                collider.sharedMesh=mf.sharedMesh;
                target.surface=collider;
                t.gameObject.layer=EmberFlight.ImpactLayer; Mark(t.gameObject);
                if(t.name=="Sky cypress")target.kind=Substance.Cypress;
                if(t.name=="Shingle" || t.name=="Hanging stone")target.kind=Substance.Rock;
                else Cut(target,mf,new Renderer[]{t.GetComponent<MeshRenderer>()});
            }
            f.targets=meadow.GetComponentsInChildren<PracticeTarget>(true);
            Debug.Log("[007] targets "+f.targets.Length+" new "+serial+" bays "+f.targets.Count(t=>t.bay)+" tiles "+f.ground.tiles.Length);
        }
        public static void Run()
        {
            try
            {
                if(!Environment.GetCommandLineArgs().Contains("-titan007"))throw new InvalidOperationException("CLI only");
                var scene=EditorSceneManager.OpenScene(BootChecks.Boot);
                var f=Object.FindAnyObjectByType<BattleField>(FindObjectsInactive.Include);
                if(!f.king.audioDirector)
                {
                    Sculpture(f.king); Soil(f); Landscape(f); Audio(f.king);
                    Mark(f); Mark(f.ground); Mark(f.king);
                    AssetDatabase.SaveAssets();
                    EditorSceneManager.MarkSceneDirty(scene);
                    if(!EditorSceneManager.SaveScene(scene))throw new IOException("Boot");
                    Debug.Log("[007] Saved Boot");
                }
                BootSmoke.Run();
            }
            catch(Exception e){Debug.LogException(e);EditorApplication.Exit(1);}
        }
    }
}
