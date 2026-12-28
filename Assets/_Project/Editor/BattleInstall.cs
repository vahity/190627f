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

namespace Titan.Editor
{
    internal static class BattleInstall
    {
        const string Art="Assets/_Project/Art/";
        const string Folder=Art+"Colossus/";
        static Material Surface(string name)
        {
            var shader=AssetDatabase.LoadAssetAtPath<Shader>(Art+"FirstLight/"+name+".shader");
            if(!shader) throw new InvalidOperationException(name);
            var path=Folder+name+".mat";
            var m=AssetDatabase.LoadAssetAtPath<Material>(path);
            if(!m) { m=new Material(shader); AssetDatabase.CreateAsset(m,path); }
            m.shader=shader;
            EditorUtility.SetDirty(m);
            return m;
        }
        static Transform Child(Transform parent,string name)
        {
            var t=new GameObject(name).transform;
            t.SetParent(parent,false);
            return t;
        }
        static Vector3 Read(BinaryReader reader)=>new Vector3(reader.ReadSingle(),reader.ReadSingle(),reader.ReadSingle());
        static void BuildKing(StoneKing king,Transform root)
        {
            var mat=Surface("Limestone");
            var actors=new Dictionary<string,Transform>();
            king.rig=Child(root,"Mehr | guardian of Shafaq");
            actors[""]=king.rig;
            using var reader=new BinaryReader(File.OpenRead("ArtSource/Exports/Colossus/SM_COL_Mehr_A.bin"));
            int count=reader.ReadInt32();
            for(int j=0;j<count;j++)
            {
                string name=reader.ReadString();
                var t=Child(actors[reader.ReadString()],name);
                actors.Add(name,t);
                t.localPosition=Read(reader);
                int n=reader.ReadInt32();
                var points=new Vector3[n]; var normals=new Vector3[n]; var colors=new Color[n]; var triangles=new int[n];
                for(int i=0;i<n;i++)
                {
                    points[i]=Read(reader); normals[i]=Read(reader);
                    int rgb=reader.ReadInt32();
                    var c=new Color((rgb>>16)/255f,((rgb>>8)&255)/255f,(rgb&255)/255f).linear;
                    c.a=rgb==0xff7900 || rgb==0xffd75a?1:rgb==0xe6a13d?.6f:0;
                    colors[i]=c; triangles[i]=i;
                }
                string path=Folder+name+".asset";
                var m=AssetDatabase.LoadAssetAtPath<Mesh>(path);
                if(!m)
                {
                    m=new Mesh{name=name,indexFormat=IndexFormat.UInt32,vertices=points,normals=normals,colors=colors,triangles=triangles};
                    m.RecalculateBounds();
                    AssetDatabase.CreateAsset(m,path);
                }
                t.gameObject.AddComponent<MeshFilter>().sharedMesh=m;
                t.gameObject.AddComponent<MeshRenderer>().sharedMaterial=mat;
                t.gameObject.layer=EmberFlight.ImpactLayer;
                var box=t.gameObject.AddComponent<BoxCollider>();
                box.center=m.bounds.center;
                box.size=m.bounds.size*(name.StartsWith("Plate")?.95f:.85f);
            }
            Transform[] Pair(string key)=>new[]{actors[key+"L"],actors[key+"R"]};
            king.torso=actors["Torso"]; king.head=actors["Head"]; king.jaw=actors["Jaw"];
            king.arms=Pair("Upper"); king.forearms=Pair("Lower"); king.hands=Pair("Hand");
            king.feet=Pair("Foot"); king.shins=Pair("Shin"); king.thighs=Pair("Thigh"); king.plates=Pair("Plate");
            king.rig.gameObject.SetActive(false);
            Debug.Log("[006B] Imported "+count+" articulated Blender meshes");
        }
        static void Mark(Object o)
        {
            EditorUtility.SetDirty(o);
            if(PrefabUtility.IsPartOfPrefabInstance(o)) PrefabUtility.RecordPrefabInstancePropertyModifications(o);
        }
        static void Targets(BattleField field,Transform meadow)
        {
            var garden=meadow.Find("Gardens of the dawn");
            field.ground.terrain=garden.Find("Terraced garden").GetComponent<MeshFilter>();
            field.ground.grass=garden.GetComponentsInChildren<MeshFilter>().Where(m=>m.name=="Sage").ToArray();
            var ground=field.ground.terrain.gameObject;
            ground.layer=EmberFlight.FloorLayer;
            Mark(ground);
            var floor=ground.AddComponent<MeshCollider>();
            floor.sharedMesh=field.ground.terrain.sharedMesh;
            field.ground.floor=floor;
            int k=0;
            foreach(var tree in garden.GetComponentsInChildren<CapsuleCollider>())
            {
                var t=tree.gameObject.AddComponent<PracticeTarget>();
                t.surface=tree; t.kind=Substance.Cypress; t.stableId="cypress-"+k++;
            }
            var bridge=meadow.Find("Shafaq");
            var skyline=bridge.Find("SM_ARC_Skyline_A").GetComponent<Renderer>();
            field.targets=meadow.GetComponentsInChildren<PracticeTarget>();
            foreach(var target in field.targets)
            {
                if(target.kind==Substance.Cypress) continue;
                if(target.stableId.StartsWith("shafaq-"))
                {
                    var bay=target.gameObject.AddComponent<BreakBay>();
                    target.kind=Substance.Masonry;
                    target.bay=bay;
                    bay.solid=(MeshCollider)target.surface;
                    bay.face=target.GetComponentsInChildren<MeshFilter>().Single(f=>f.name.EndsWith("LOD0"));
                    bay.tiers=target.GetComponentsInChildren<Renderer>();
                    bay.skyline=skyline;
                    // The proxy omits visible upper masonry. Use the exact visible model and its transform.
                    bay.solid.transform.localPosition=bay.face.transform.localPosition;
                    bay.solid.transform.localRotation=bay.face.transform.localRotation;
                    bay.solid.transform.localScale=bay.face.transform.localScale;
                    bay.solid.sharedMesh=bay.face.sharedMesh;
                    bay.solid.gameObject.layer=EmberFlight.ImpactLayer;
                    Mark(bay.solid); Mark(bay.solid.transform); Mark(bay.solid.gameObject);
                    bay.cells=new MasonryBake().Bake(bay.face.sharedMesh,Folder+bay.face.name+"-cells.asset");
                }
                else target.kind=target.stableId=="west-gate"?Substance.Column:Substance.Rock;
                Mark(target);
            }
            Debug.Log("[006B] Exact bridge meshes "+field.targets.Count(t=>t.bay)+" trees "+k);
        }
        static void Effects(BattleField field,Transform root)
        {
            var pool=field.fx;
            pool.rock=AssetDatabase.LoadAssetAtPath<Material>(Art+"Dawn/Dawn.mat");
            pool.rock.shader=AssetDatabase.LoadAssetAtPath<Shader>(Art+"FirstLight/Dawn.shader");
            EditorUtility.SetDirty(pool.rock);
            pool.smoke=Surface("Grit");
            pool.chunks=Enumerable.Range(0,4).Select(i=>AssetDatabase.LoadAssetAtPath<Mesh>(Art+"Dawn/Ochre boulder "+i+".asset")).ToArray();
            pool.crash=AssetDatabase.LoadAssetAtPath<AudioClip>(Folder+"Stone.wav");
            pool.roar=AssetDatabase.LoadAssetAtPath<AudioClip>(Folder+"Roar.wav");
            pool.rumble=AssetDatabase.LoadAssetAtPath<AudioClip>(Folder+"Rumble.wav");
            Transform Pebble(int index,float size)
            {
                var t=Child(root,"Ejecta");
                t.gameObject.AddComponent<MeshFilter>().sharedMesh=pool.chunks[index%4];
                t.gameObject.AddComponent<MeshRenderer>().sharedMaterial=pool.rock;
                t.localScale=Vector3.one*size; t.gameObject.SetActive(false);
                return t;
            }
            LineRenderer Line(string name,int n,float width,Color color)
            {
                var l=Child(root,name).gameObject.AddComponent<LineRenderer>();
                l.sharedMaterial=field.visuals.ribbon; l.useWorldSpace=true; l.positionCount=n;
                l.startWidth=l.endWidth=width; l.shadowCastingMode=ShadowCastingMode.Off;
                l.startColor=l.endColor=color; l.enabled=false; return l;
            }
            var king=field.king;
            king.gravel=Enumerable.Range(0,22).Select(i=>Pebble(i,.12f+.066f*(i%5))).ToArray();
            king.projectile=Pebble(0,1.66f);
            king.marker=Line("Strike radius",64,.16f,Color.yellow);
            king.marker.loop=true;
            king.cracks=Enumerable.Range(0,11).Select(i=>Line("Fault",9,.085f,new Color(1,.17f,.028f,.88f))).ToArray();
            var halo=Line("Hit recovery",33,.019f,new Color(1,.12f,.018f,.66f));
            halo.transform.SetParent(field.Motor.wake.head.transform,false);
            halo.useWorldSpace=false;
            for(int i=0;i<=32;i++) halo.SetPosition(i,new Vector3(Mathf.Sin(i*Mathf.PI/16)*.5f,Mathf.Cos(i*Mathf.PI/16)*.28f,.46f));
            halo.enabled=true; king.recovery=halo.gameObject; king.recovery.SetActive(false);
        }

        // Compile just the failed DX12 material pass, without opening Boot or entering Play Mode.
        public static void CompileLimestone()
        {
            var m=AssetDatabase.LoadAssetAtPath<Material>(Folder+"Limestone.mat");
            const string cascades="_MAIN_LIGHT_SHADOWS_CASCADE";
            bool previous=Shader.IsKeywordEnabled(cascades);
            try
            {
                Shader.EnableKeyword(cascades);
                ShaderUtil.CompilePass(m,0,true);
                foreach(var message in ShaderUtil.GetShaderMessages(m.shader))
                    Debug.Log("[006B] "+message.severity+" "+message.message);
                if(ShaderUtil.ShaderHasError(m.shader) || !ShaderUtil.IsPassCompiled(m,0))
                    throw new InvalidOperationException("Mehr fragment pass");
                Debug.Log("[006B] Limestone compiled "+SystemInfo.graphicsDeviceType);
            }
            finally { if(!previous) Shader.DisableKeyword(cascades); }
        }

        public static void Run()
        {
            try
            {
                if(!Environment.GetCommandLineArgs().Contains("-titanBattle")) throw new InvalidOperationException("CLI only");
                var scene=EditorSceneManager.OpenScene(BootChecks.Boot);
                var motor=Object.FindAnyObjectByType<FlightMotor>();
                if(!motor.ember.field)
                {
                    var root=Child(motor.meadow.transform,"Mehr | encounter");
                    var f=root.gameObject.AddComponent<BattleField>();
                    f.flight=motor.ember;
                    motor.ember.field=f;
                    motor.monitor.stamp="006B / MEHR";
                    f.visuals=motor.ember.GetComponent<EmberView>();
                    f.ground=root.gameObject.AddComponent<ScarField>();
                    f.fx=root.gameObject.AddComponent<ImpactPool>();
                    f.king=root.gameObject.AddComponent<StoneKing>();
                    f.king.field=f;
                    Targets(f,motor.meadow.transform);
                    Effects(f,root);
                    BuildKing(f.king,root);
                    AssetDatabase.SaveAssets();
                    EditorSceneManager.MarkSceneDirty(scene);
                    if(!EditorSceneManager.SaveScene(scene)) throw new InvalidOperationException("Saving Boot");
                }
                BootSmoke.Run();
            }
            catch(Exception e) { Debug.LogException(e); EditorApplication.Exit(1); }
        }
    }
}
