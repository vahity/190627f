using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.UI;
using Titan.Awakening;
using Object=UnityEngine.Object;

namespace Titan.Editor
{
    // One explicit migration. Re-running verifies the installed landmarks without replacing a scene.
    public static class MeadowPlaytest
    {
        const string Art=EnvImport.Root;
        const string Meadow="Assets/_Project/Prefabs/FirstLightMeadow.prefab";
        const string Prefabs="Assets/_Project/Prefabs/";
        static readonly string[] Modules={"Pavilion","Span","Terminal","Sunfall"};

        static void Check(bool success,string what)
        {
            if(!success) throw new InvalidOperationException("[TITAN-005] "+what);
        }

        static Material Mat(string key,string shader)
        {
            string path=Art+key+".mat";
            var m=AssetDatabase.LoadAssetAtPath<Material>(path);
            if(!m)
            {
                m=new Material(Shader.Find(shader));
                AssetDatabase.CreateAsset(m,path);
            }
            m.enableInstancing=true;
            EditorUtility.SetDirty(m);
            return m;
        }

        static void Materials()
        {
            foreach(var key in new[]{"Shafaq","SunfallQ","Kashi"})
            {
                var m=Mat("M_ARC_"+key,"Universal Render Pipeline/Lit");
                Texture2D Load(string kind)=>AssetDatabase.LoadAssetAtPath<Texture2D>(Art+"T_"+key+"_"+kind+".png");
                m.SetTexture("_BaseMap",Load("BaseColor"));
                m.SetTexture("_BumpMap",Load("Normal"));
                m.SetTexture("_MetallicGlossMap",Load("MetalAO"));
                m.SetTexture("_OcclusionMap",Load("MetalAO"));
                m.SetFloat("_Smoothness",.92f);
                m.SetFloat("_SmoothnessTextureChannel",0);
                m.SetFloat("_BumpScale",1);
                m.SetFloat("_OcclusionStrength",1);
                m.EnableKeyword("_NORMALMAP");
                m.EnableKeyword("_OCCLUSIONMAP");
                m.EnableKeyword("_METALLICSPECGLOSSMAP");
            }
        }

        static GameObject MeshPart(Transform parent,string name,bool collision=false)
        {
            var model=AssetDatabase.LoadAssetAtPath<GameObject>(Art+name+".fbx");
            var source=model.GetComponentInChildren<MeshFilter>();
            var part=new GameObject(name);
            part.transform.SetParent(parent,false);
            part.transform.localRotation=source.transform.rotation;
            part.transform.localPosition=source.transform.position;
            part.transform.localScale=source.transform.lossyScale;
            if(collision) part.AddComponent<MeshCollider>().sharedMesh=source.sharedMesh;
            else
            {
                part.AddComponent<MeshFilter>().sharedMesh=source.sharedMesh;
                var r=part.AddComponent<MeshRenderer>();
                r.sharedMaterials=source.GetComponent<MeshRenderer>().sharedMaterials.Select(m=>
                    AssetDatabase.LoadAssetAtPath<Material>(Art+m.name+".mat")).ToArray();
                Check(r.sharedMaterials.All(m=>m) && source.sharedMesh.uv2.Length==source.sharedMesh.vertexCount,name);
                r.reflectionProbeUsage=ReflectionProbeUsage.BlendProbes;
            }
            return part;
        }

        static void ModulesToPrefabs()
        {
            foreach(var key in Modules)
            {
                string path=Prefabs+key+".prefab";
                if(File.Exists(path)) continue;
                var root=new GameObject(key);
                for(int i=0;i<3;i++) MeshPart(root.transform,"SM_ARC_"+key+"_A_LOD"+i);
                MeshPart(root.transform,"UCX_ARC_"+key+"_A",true);
                if(key=="Sunfall")
                {
                    var r=root.GetComponentsInChildren<MeshRenderer>();
                    var lod=root.AddComponent<LODGroup>();
                    lod.SetLODs(new[]{new LOD(.30f,new Renderer[]{r[0]}),new LOD(.13f,new Renderer[]{r[1]}),
                        new LOD(.006f,new Renderer[]{r[2]})});
                    lod.RecalculateBounds();
                }
                PrefabUtility.SaveAsPrefabAsset(root,path);
                Object.DestroyImmediate(root);
            }
        }

        static GameObject Part(string name,Transform parent,Vector3 position)
        {
            var asset=AssetDatabase.LoadAssetAtPath<GameObject>(Prefabs+name+".prefab");
            var o=(GameObject)PrefabUtility.InstantiatePrefab(asset,parent);
            o.transform.localPosition=position;
            return o;
        }

        static GameObject Create(Transform parent,string name,Vector3 at)
        {
            var obj=new GameObject(name);
            obj.transform.SetParent(parent,false);
            obj.transform.localPosition=at;
            return obj;
        }

        static void Crossing(Transform parent)
        {
            var bridge=Create(parent,"Shafaq",new Vector3(-2.7f,0,38)).transform;
            var tiers=new[]{new List<Renderer>(),new List<Renderer>(),new List<Renderer>()};
            foreach(float x in new[]{-36,-28,-20,-12,0,12,20,28,36})
            {
                var obj=Part(x==0?"Pavilion":x==36?"Terminal":"Span",bridge,new Vector3(x,0,0));
                var r=obj.GetComponentsInChildren<MeshRenderer>();
                for(int i=0;i<3;i++) tiers[i].Add(r.Single(a=>a.name.EndsWith("LOD"+i)));
            }
            var far=MeshPart(bridge,"SM_ARC_Skyline_A").GetComponent<Renderer>();
            var group=bridge.gameObject.AddComponent<LODGroup>();
            group.SetLODs(new[]{new LOD(.34f,tiers[0].ToArray()),new LOD(.20f,tiers[1].ToArray()),
                new LOD(.128f,tiers[2].ToArray()),new LOD(.005f,new[]{far})});
            group.localReferencePoint=Vector3.up*2.7f;
            group.size=18;
            float x0=3.24f,z=4.72f;
            Part("Sunfall",parent,new Vector3(x0,FlightMath.Ground(x0,z)-.06f,z));
        }

        static void Stone(Transform parent)
        {
            var at=new Vector3(1.48f,0,7.6f);
            at.y=FlightMath.Ground(at.x,at.z);
            var obj=Create(parent,"Practice stone",at);
            string path=Art+"Basalt.asset";
            Mesh mesh=AssetDatabase.LoadAssetAtPath<Mesh>(path);
            if(!mesh)
            {
                mesh=new Mesh{name="Weathered practice stone"};
                var v=new List<Vector3>(); var uv=new List<Vector2>(); var indices=new List<int>();
                float[] radii={.88f,1,.93f,.79f,.55f,.01f};
                float[] y={-.16f,.21f,1.18f,1.68f,1.94f,2.01f};
                const int N=14;
                for(int row=0;row<y.Length;row++)
                for(int j=0;j<=N;j++)
                {
                    float a=2*Mathf.PI*j/N;
                    float r=radii[row]*(1+.088f*Mathf.Cos(5*a+row*.36f)+.058f*Mathf.Sin(3*a));
                    int n=v.Count;
                    v.Add(new Vector3(r*Mathf.Cos(a)-.04f*row,y[row]+.08f*Mathf.Cos(3*a+row*.2f),r*.77f*Mathf.Sin(a)));
                    uv.Add(new Vector2(2f*j/N,y[row]*.38f));
                    if(row==0 || j==0) continue;
                    indices.AddRange(new[]{n-N-2,n-1,n,n-N-2,n,n-N-1});
                }
                mesh.SetVertices(v); mesh.SetUVs(0,uv); mesh.SetTriangles(indices,0); mesh.RecalculateNormals();
                mesh.RecalculateTangents(); AssetDatabase.CreateAsset(mesh,path);
            }
            obj.AddComponent<MeshFilter>().sharedMesh=mesh;
            obj.AddComponent<MeshRenderer>().sharedMaterial=AssetDatabase.LoadAssetAtPath<Material>(Art+"M_ARC_Shafaq.mat");
            obj.AddComponent<MeshCollider>().sharedMesh=mesh;
            var mark=Create(obj.transform,"Practice seal",new Vector3(-.19f,1.16f,-.79f));
            var ring=mark.AddComponent<LineRenderer>();
            ring.useWorldSpace=false;
            ring.loop=true;
            ring.positionCount=48;
            ring.widthMultiplier=.036f;
            ring.startColor=ring.endColor=new Color(1,.48f,.05f,1);
            ring.sharedMaterial=AssetDatabase.LoadAssetAtPath<Material>("Assets/_Project/Art/MotionTrail.mat");
            for(int i=0;i<48;i++)
            {
                float a=i*Mathf.PI/24;
                float r=.32f+.043f*Mathf.Cos(a*8);
                ring.SetPosition(i,new Vector3(r*Mathf.Cos(a),r*Mathf.Sin(a),0));
            }
        }
        static RectTransform Box(Transform parent,string name,float x,float y,float w,float h)
        {
            var r=(RectTransform)new GameObject(name,typeof(RectTransform)).transform;
            r.SetParent(parent,false);
            r.anchoredPosition=new Vector2(x,y);
            r.sizeDelta=new Vector2(w,h);
            return r;
        }

        static void Interface(FlightMotor motor)
        {
            var hud=motor.monitor;
            var guide=motor.GetComponent<FlightGuide>();
            guide.forward="Tilt your left palm to glide";
            guide.sideways="Flick your left hand sideways";
            guide.jump="Flick open left hand up";
            guide.fire="Right fist - punch and open";
            guide.caption.text=guide.forward;
            guide.fingers=new RectTransform[5];
            for(int i=0;i<5;i++)
            {
                var finger=Box(guide.tray,"Digit "+i,(i-2)*19,8,13,i==0?21:34-Mathf.Abs(2-i)*4);
                finger.pivot=new Vector2(.5f,0);
                if(i==0) finger.localRotation=Quaternion.Euler(0,0,38);
                finger.gameObject.AddComponent<Image>().color=new Color(1,.82f,.48f);
                guide.fingers[i]=finger;
            }
            var tag=Box(motor.transform,"Build and wrist",0,0,980,94);
            var canvas=tag.gameObject.AddComponent<Canvas>();
            canvas.renderMode=RenderMode.WorldSpace;
            canvas.worldCamera=motor.wake.head;
            tag.gameObject.AddComponent<Image>().color=new Color(.064f,.056f,.13f,.87f);
            hud.tagText=Box(tag,"Status",24,0,895,83).gameObject.AddComponent<Text>();
            hud.tagText.font=hud.readout.font;
            hud.tagText.fontSize=32;
            hud.tagText.resizeTextForBestFit=true;
            hud.tagText.resizeTextMinSize=22;
            hud.tagText.resizeTextMaxSize=36;
            hud.tagText.alignment=TextAnchor.MiddleCenter;
            hud.indicator=Box(tag,"Action light",-446,0,26,26).gameObject.AddComponent<Image>();
            hud.stamp=DateTime.UtcNow.ToString("yyyyMMdd-HHmm")+"Z";
            tag.gameObject.SetActive(false);
            foreach(var text in hud.panel.GetComponentsInChildren<Text>(true))
                if(text.text.Contains("TITAN 004")) text.text="TITAN 005     /     Hold left pinch to close";
            hud.GetComponent<PalmLight>().motor=motor;
        }

        static void Probe(Transform parent,string name,Vector3 at,Vector3 size)
        {
            string path=Art+name+".exr";
            var probe=Create(parent,name,at).AddComponent<ReflectionProbe>();
            probe.size=size;
            probe.resolution=128;
            probe.hdr=true;
            probe.farClipPlane=85;
            probe.mode=ReflectionProbeMode.Baked;
            bool ok=Lightmapping.BakeReflectionProbe(probe,path);
            AssetDatabase.ImportAsset(path,ImportAssetOptions.ForceSynchronousImport);
            var importer=(TextureImporter)AssetImporter.GetAtPath(path);
            importer.textureShape=TextureImporterShape.TextureCube;
            importer.generateCubemap=TextureImporterGenerateCubemap.AutoCubemap;
            var options=new TextureImporterSettings();
            importer.ReadTextureSettings(options);
            options.cubemapConvolution=TextureImporterCubemapConvolution.Specular;
            importer.SetTextureSettings(options);
            importer.sRGBTexture=false;
            importer.mipmapEnabled=true;
            importer.SaveAndReimport();
            var tex=AssetDatabase.LoadAssetAtPath<Cubemap>(path);
            Debug.Log($"[TITAN-005] {name} bake={ok} size={tex?.width} bytes={new FileInfo(path).Length}");
            Check(ok && tex && new FileInfo(path).Length>4096,"probe "+name);
            probe.mode=ReflectionProbeMode.Custom;
            probe.customBakedTexture=tex;
            probe.intensity=.8f;
        }

        static void SetupMeadow()
        {
            var root=PrefabUtility.LoadPrefabContents(Meadow);
            try
            {
                var t=root.transform;
                if(t.Find("Shafaq")) return;
                t.Find("Silk tree").gameObject.SetActive(false);
                t.Find("Trailing petals").gameObject.SetActive(false);
                var light=t.GetComponentInChildren<Light>();
                light.transform.rotation=Quaternion.LookRotation(new Vector3(.66f,-.58f,.52f));
                light.intensity=1.44f;
                light.color=new Color(1,.829f,.62f);
                light.shadows=LightShadows.Hard;
                light.shadowStrength=.64f;
                Crossing(t);
                Stone(t);
                PrefabUtility.SaveAsPrefabAsset(root,Meadow);
            }
            finally { PrefabUtility.UnloadPrefabContents(root); }
        }

        public static void Install()
        {
            Check(Application.isBatchMode,"CLI only");
            BootChecks.Verify();
            Materials();
            ModulesToPrefabs();
            SetupMeadow();
            var scene=EditorSceneManager.OpenScene(BootChecks.Boot);
            var motor=Object.FindAnyObjectByType<FlightMotor>();
            if(!motor.ember)
            {
                motor.settings=new HoverSettings();
                motor.ember=motor.gameObject.AddComponent<EmberFlight>();
                motor.ember.motor=motor;
                motor.ember.practice=motor.meadow.transform.Find("Practice stone").GetComponent<Collider>();
                var view=motor.gameObject.AddComponent<EmberView>();
                view.flight=motor.ember;
                view.sphere=Resources.GetBuiltinResource<Mesh>("Sphere.fbx");
                view.flame=Mat("Solar","Titan/Ember");
                view.ash=Mat("Scorch","Titan/Ember");
                view.ash.SetFloat("_Char",1);
                view.ribbon=motor.GetComponent<MotionFeedback>().trailMaterial;
                Interface(motor);
                RenderSettings.fogMode=FogMode.ExponentialSquared;
                RenderSettings.fogDensity=.0105f;
                RenderSettings.fogColor=new Color(.79f,.67f,.81f);
                RenderSettings.ambientMode=AmbientMode.Trilight;
                RenderSettings.ambientSkyColor=new Color(.69f,.70f,.92f);
                RenderSettings.ambientEquatorColor=new Color(.53f,.45f,.66f);
                RenderSettings.ambientGroundColor=new Color(.39f,.29f,.42f);
                RenderSettings.sun=motor.meadow.GetComponentInChildren<Light>();
                var probes=Create(motor.transform,"Local reflections",Vector3.zero).transform;
                Probe(probes,"Courtyard",new Vector3(1.7f,2.1f,3.8f),new Vector3(14,12,16));
                Probe(probes,"Arcade",new Vector3(-2.7f,3,32),new Vector3(90,36,28));
                AssetDatabase.SaveAssets();
                EditorSceneManager.MarkSceneDirty(scene);
                Check(EditorSceneManager.SaveScene(scene),"save Boot");
            }
            FirstLightSetup.Verify();
            Verify();
        }

        public static void Finish()
        {
            Check(Application.isBatchMode,"CLI only");
            QuestBuild.Configure();
            var ash=AssetDatabase.LoadAssetAtPath<Material>(Art+"Scorch.mat");
            ash.shader=Shader.Find("Titan/Ember");
            ash.renderQueue=-1;
            ash.SetFloat("_Char",1);
            EditorUtility.SetDirty(ash);
            AssetDatabase.SaveAssets();
            FirstLightSetup.Verify();
            Verify();
        }

        public static void Verify()
        {
            var motor=Object.FindAnyObjectByType<FlightMotor>();
            Check(motor && motor.isActiveAndEnabled && motor.ember && motor.ember.practice &&
                motor.ember.GetComponent<EmberView>().sphere && motor.monitor.tagText &&
                motor.GetComponent<FlightGuide>().fingers.Length==5,"gameplay wiring");
            var root=motor.meadow.transform;
            var lod=root.Find("Shafaq").GetComponent<LODGroup>().GetLODs();
            Check(lod.Length==4 && lod[0].renderers.Length==9 && lod[3].renderers.Length==1 &&
                root.Find("Sunfall").GetComponent<LODGroup>().lodCount==3,"LOD wiring");
            var targets=root.GetComponentsInChildren<PracticeTarget>().Where(t=>t.kind!=Substance.Cypress).ToArray();
            Check(targets.Length==17 && targets.All(t=>t.surface) &&
                targets.Select(t=>t.stableId).Distinct().Count()==17 &&
                root.GetComponentsInChildren<MeshCollider>().Count(c=>c.gameObject.layer!=EmberFlight.FloorLayer)==17 &&
                motor.GetComponentsInChildren<ReflectionProbe>().Count(p=>p.customBakedTexture)==2,"colliders and probes");
            var paths=AssetDatabase.GetDependencies(BootChecks.Boot,true).Where(p=>p.StartsWith(Art)).ToArray();
            Check(paths.Count(p=>p.EndsWith(".fbx"))==17 && paths.Count(p=>p.EndsWith(".png"))==9,"source imports");
            Debug.Log("[TITAN-006A] Boot PASS 17 FBX, 9 maps, 2 probes, 17 distinct targets. Stamp "+motor.monitor.stamp);
        }
    }
}
