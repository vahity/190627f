using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using Titan.Awakening;
using Titan.Editor;
using Object=UnityEngine.Object;
using static UnityEngine.Mathf;

namespace Titan.Film.Editor
{
    internal static partial class FilmInstall
    {
        public const string Root="Assets/_Project/Film/";
        public const string ScenePath=Root+"Dawnfall.unity";
        const string Art=Root+"Art/", Settings=Root+"Settings/";
        static Transform Child(Transform parent,string name)
        {
            var t=new GameObject(name).transform;t.SetParent(parent,false);return t;
        }
        static void SaveChange(Object o)
        {
            EditorUtility.SetDirty(o);
            if(PrefabUtility.IsPartOfPrefabInstance(o))PrefabUtility.RecordPrefabInstancePropertyModifications(o);
        }
        static T Store<T>(T a,string path) where T:Object
        {
            AssetDatabase.CreateAsset(a,AssetDatabase.GenerateUniqueAssetPath(path));return a;
        }
        static UniversalRenderPipelineAsset Pipeline()
        {
            var path=AssetDatabase.GenerateUniqueAssetPath(Settings+"Dawnfall.asset");
            var render=AssetDatabase.GenerateUniqueAssetPath(Settings+"Forward Plus.asset");
            if(!AssetDatabase.CopyAsset("Assets/Settings/PC_RPAsset.asset",path) ||
                !AssetDatabase.CopyAsset("Assets/Settings/PC_Renderer.asset",render))throw new IOException("Copy film pipeline");
            var asset=AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>(path);
            var rd=AssetDatabase.LoadAssetAtPath<UniversalRendererData>(render);
            var copy=new SerializedObject(asset);
            copy.FindProperty("m_RendererDataList").GetArrayElementAtIndex(0).objectReferenceValue=rd;
            copy.FindProperty("m_ColorGradingMode").intValue=1;
            copy.FindProperty("m_UseAdaptivePerformance").boolValue=false;
            copy.ApplyModifiedPropertiesWithoutUndo();
            asset.msaaSampleCount=1;asset.mainLightShadowmapResolution=4096;asset.shadowDistance=126;
            asset.shadowCascadeCount=4;asset.supportsHDR=true;asset.supportsCameraDepthTexture=true;asset.supportsCameraOpaqueTexture=true;
            rd.renderingMode=RenderingMode.ForwardPlus;
            foreach(var feature in rd.rendererFeatures)
            {
                if(!feature || AssetDatabase.GetAssetPath(feature)!=render || !feature.name.Contains("AmbientOcclusion"))continue;
                var so=new SerializedObject(feature);
                var ao=so.FindProperty("m_Settings");
                if(ao==null)continue;
                ao.FindPropertyRelative("Source").intValue=0;
                ao.FindPropertyRelative("AfterOpaque").boolValue=true;
                ao.FindPropertyRelative("Intensity").floatValue=.74f;
                ao.FindPropertyRelative("Radius").floatValue=.48f;
                so.ApplyModifiedPropertiesWithoutUndo();feature.SetActive(true);SaveChange(feature);
            }
            SaveChange(rd);SaveChange(asset);return asset;
        }
        static void Lighting(DawnTake take)
        {
            var l=take.look;
            l.pipeline=Pipeline();
            var volume=l.grade=take.gameObject.AddComponent<Volume>();
            volume.isGlobal=true;volume.priority=100;
            var grade=volume.sharedProfile=Store(ScriptableObject.CreateInstance<VolumeProfile>(),Settings+"Amber hour.asset");
            T Effect<T>() where T:VolumeComponent
            {
                var fx=grade.Add<T>();fx.name=typeof(T).Name;AssetDatabase.AddObjectToAsset(fx,grade);return fx;
            }
            Effect<Tonemapping>().mode.Override(TonemappingMode.ACES);
            var bloom=Effect<Bloom>();bloom.threshold.Override(1.09f);bloom.intensity.Override(.205f);bloom.scatter.Override(.59f);
            var colors=Effect<ColorAdjustments>();colors.postExposure.Override(.22f);colors.contrast.Override(7);colors.saturation.Override(-4);
            var vignette=Effect<Vignette>();vignette.intensity.Override(.169f);vignette.smoothness.Override(.63f);
            var focus=Effect<DepthOfField>();focus.mode.Override(DepthOfFieldMode.Gaussian);
            focus.gaussianStart.Override(2);focus.gaussianEnd.Override(17);focus.gaussianMaxRadius.Override(.81f);
            focus.highQualitySampling.Override(true);focus.active=false;SaveChange(grade);
            foreach(var c in grade.components)SaveChange(c);
            var key=RenderSettings.sun;
            key.transform.rotation=Quaternion.LookRotation(new Vector3(.62f,-.41f,-.76f));
            key.color=new Color(1,.782f,.559f);key.intensity=2.44f;
            key.shadows=LightShadows.Soft;key.shadowStrength=.91f;key.shadowBias=.023f;key.shadowNormalBias=.29f;
            SaveChange(key);SaveChange(key.transform);
            RenderSettings.ambientMode=AmbientMode.Trilight;
            RenderSettings.ambientSkyColor=new Color(.49f,.51f,.69f);
            RenderSettings.ambientEquatorColor=new Color(.49f,.34f,.29f);
            RenderSettings.ambientGroundColor=new Color(.18f,.128f,.15f);
            RenderSettings.reflectionIntensity=.86f;
            l.backlight=Child(l.transform,"Dusk bounce").gameObject.AddComponent<Light>();
            l.backlight.type=LightType.Directional;l.backlight.intensity=.58f;
            l.backlight.transform.rotation=Quaternion.LookRotation(new Vector3(-.84f,-.44f,.56f));
            l.reflections=new ReflectionProbe[2];
            var probes=new List<Vector3>();
            for(int j=0;j<2;j++)
            {
                var r=l.reflections[j]=Child(l.transform,"Road reflections "+j).gameObject.AddComponent<ReflectionProbe>();
                r.mode=ReflectionProbeMode.Realtime;r.refreshMode=ReflectionProbeRefreshMode.ViaScripting;
                r.timeSlicingMode=ReflectionProbeTimeSlicingMode.NoTimeSlicing;
                r.transform.position=new Vector3(0,4,19+j*47);r.boxProjection=true;r.size=new Vector3(82,73,62);
                r.hdr=true;r.resolution=128;r.blendDistance=9;r.farClipPlane=280;
            }
            for(int j=-2;j<=2;j++)for(int z=0;z<=80;z+=10)foreach(float y in new[]{.7f,6f,19f,34f})
                probes.Add(new Vector3(j*11,y+FlightMath.Bed(j*11,z),z));
            Child(l.transform,"Arena probes").gameObject.AddComponent<LightProbeGroup>().probePositions=probes.ToArray();
        }
        static Texture2D Strata()
        {
            const int n=512;
            var t=new Texture2D(n,n,TextureFormat.RGBA32,true,true){name="Shafaq soil",wrapMode=TextureWrapMode.Repeat,filterMode=FilterMode.Trilinear,anisoLevel=8};
            var p=new Color32[n*n];
            for(int i=0;i<p.Length;i++)
            {
                float u=(i%n)/(float)n,v=(i/n)/(float)n;
                float Noise(float period)
                {
                    float x=u*period+50,y=v*period+50;
                    return Lerp(Lerp(PerlinNoise(x,y),PerlinNoise(x-period,y),u),Lerp(PerlinNoise(x,y-period),PerlinNoise(x-period,y-period),u),v);
                }
                float grain=Noise(134),ridge=Noise(13),sediment=Noise(44);
                float flecks=SmoothStep(0,1,(grain-.63f)*7)*sediment;
                p[i]=new Color(.44f*grain+.36f*sediment+.20f*ridge,.57f*ridge+.25f*grain+.18f*sediment-.19f*Exp(-1300*Pow(sediment-.5f,2)),flecks,1);
            }
            t.SetPixels32(p);t.Apply(true,true);return Store(t,Art+"Strata.asset");
        }
        static void Surfaces(DawnTake take)
        {
            var strata=Strata();
            var map=new Dictionary<Material,Material>();
            Material Copy(Material old)
            {
                if(!old)return null;
                if(map.TryGetValue(old,out var copy))return copy;
                var name=old.shader.name switch {
                    "Titan/Awakening/DawnSurface"=>"Dawn","Titan/Mehr"=>"Limestone","Titan/Carving"=>"Carving",
                    "Titan/Kia/Travertine"=>"Travertine","Titan/Grit"=>"Grit","Titan/Awakening/Sky"=>"Sky",_=>null};
                if(name==null)return old;
                var m=new Material(old){name="Cinema "+old.name};
                m.shader=AssetDatabase.LoadAssetAtPath<Shader>(Art+name+".shader");
                if(name=="Dawn")m.SetTexture("_Strata",strata);
                map[old]=Store(m,Art+m.name+".mat");return m;
            }
            foreach(var r in take.field.Motor.meadow.GetComponentsInChildren<Renderer>(true))
            {
                var list=r.sharedMaterials;
                bool changed=false;
                for(int j=0;j<list.Length;j++){var m=Copy(list[j]);changed|=m!=list[j];list[j]=m;}
                if(changed){r.sharedMaterials=list;SaveChange(r);}
            }
            RenderSettings.skybox=Copy(RenderSettings.skybox);
            var fx=take.field.fx;
            fx.smoke=Copy(fx.smoke);fx.rock=Copy(fx.rock);SaveChange(fx);
            var meadow=take.gameObject.AddComponent<FilmMeadow>();meadow.take=take;
            meadow.foliage=Store(new Material(AssetDatabase.LoadAssetAtPath<Shader>(Art+"Fescue.shader")),Art+"Seed heads.mat");
            Debug.Log("[010] Cinema material copies "+map.Count);
        }

        static void Actor(DawnTake take)
        {
            var a=take.actor=Child(take.transform,"Ash runner").gameObject.AddComponent<FilmActor>();
            Material Metal(string name,Color tint,float metallic)
            {
                var m=new Material(Shader.Find("Universal Render Pipeline/Lit")){name=name};
                m.SetColor("_BaseColor",tint);m.SetFloat("_Metallic",metallic);m.SetFloat("_Smoothness",.27f+.31f*metallic);
                return Store(m,Art+name+".mat");
            }
            var lapis=Metal("Lapis",new Color(.066f,.144f,.194f),.28f);
            var brass=Metal("Chased brass",new Color(.91f,.57f,.17f),.68f);
            var ash=Metal("Smoked alabaster",new Color(.416f,.325f,.293f),.08f);
            Transform Part(Transform parent,string label,PrimitiveType type,Material surface,Vector3 position=default,Vector3 scale=default)
            {
                var o=GameObject.CreatePrimitive(type);Object.DestroyImmediate(o.GetComponent<Collider>());
                o.name=label;o.transform.SetParent(parent,false);o.transform.localPosition=position;
                if(scale!=default)o.transform.localScale=scale;
                o.GetComponent<MeshRenderer>().sharedMaterial=surface;return o.transform;
            }
            var hand=AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Project/Art/XRHands/RightHand.fbx");
            a.hand=Object.Instantiate(hand,a.transform,false).transform;
            a.wrist=a.hand.GetComponentsInChildren<Transform>(true).First(t=>t.name.EndsWith("R_Wrist"));
            foreach(var r in a.hand.GetComponentsInChildren<SkinnedMeshRenderer>(true))
            {
                r.sharedMaterial=ash;r.updateWhenOffscreen=true;
            }
            a.body=Child(a.transform,"Mantle");
            a.shoulder=Part(a.transform,"Right upper arm",PrimitiveType.Capsule,lapis);
            a.sleeve=Part(a.transform,"Sleeve",PrimitiveType.Capsule,ash);
            a.bracer=Part(a.transform,"Vambrace",PrimitiveType.Cylinder,lapis);
            a.ring=Part(a.transform,"Cuff",PrimitiveType.Cylinder,brass);
            a.legs=new Transform[2];
            for(int j=0;j<2;j++)a.legs[j]=Part(a.body,"Boot "+j,PrimitiveType.Capsule,lapis);
            a.hip=Part(a.body,"Tunic",PrimitiveType.Capsule,lapis,new Vector3(0,1.128f,0),new Vector3(.438f,.415f,.3f));
            a.hood=Part(a.body,"Hood",PrimitiveType.Sphere,lapis,new Vector3(0,1.615f,0),new Vector3(.302f,.369f,.33f));
            Part(a.body,"Circlet",PrimitiveType.Cylinder,brass,new Vector3(0,1.659f,0),new Vector3(.306f,.013f,.338f));
            Part(a.body,"Belt",PrimitiveType.Cylinder,brass,new Vector3(0,1,0),new Vector3(.457f,.033f,.324f));
            Part(a.body,"Collar",PrimitiveType.Sphere,brass,new Vector3(0,1.40f,0),new Vector3(.53f,.115f,.37f));
            Part(a.body,"Guard",PrimitiveType.Capsule,lapis,new Vector3(-.25f,1.21f,.048f),new Vector3(.164f,.274f,.157f)).localRotation=Quaternion.Euler(-22,0,-12);
            Part(a.body,"Left glove",PrimitiveType.Sphere,ash,new Vector3(-.29f,.959f,.156f),new Vector3(.143f,.17f,.146f));
            var o=GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            o.name="Offering | breakaway";o.layer=EmberFlight.ImpactLayer;
            o.transform.SetParent(take.field.transform,false);
            o.transform.position=new Vector3(3.28f,FlightMath.Bed(3.28f,21)+.76f,21);
            o.transform.localScale=new Vector3(1,.80f,1);
            o.GetComponent<MeshRenderer>().sharedMaterial=ash;
            Part(o.transform,"Lip",PrimitiveType.Cylinder,brass,Vector3.up*.92f,new Vector3(1.09f,.093f,1.09f));
            Part(o.transform,"Plinth",PrimitiveType.Cylinder,lapis,Vector3.down*.81f,new Vector3(1.18f,.18f,1.18f));
            var prop=take.urn=o.AddComponent<PracticeTarget>();
            prop.stableId="film-offering";prop.kind=Substance.Masonry;prop.surface=o.GetComponent<Collider>();
            var targets=take.field.targets;Array.Resize(ref targets,targets.Length+1);targets[targets.Length-1]=prop;
            take.field.targets=targets;SaveChange(take.field);
        }
        static void Isolate(DawnTake take)
        {
            var f=take.field;var m=f.Motor;var old=m.wake.head;
            var hud=f.GetComponent<AtaHud>();
            if(hud)Object.DestroyImmediate(hud);
            foreach(var root in f.gameObject.scene.GetRootGameObjects())
            {
                foreach(var c in root.GetComponentsInChildren<Canvas>(true)){c.enabled=false;SaveChange(c);}
                foreach(var b in root.GetComponentsInChildren<Behaviour>(true))
                {
                    if(!b)continue;
                    if(b is FieldMonitor || b is FlightGuide || b is MotionFeedback || b is AtaHud || b is Camera ||
                        b is AudioListener || b is PinchInteractor || b is OpenXRHands || b is FlightMotor || b is Volume ||
                        b is PalmLight || b==m.origin || b.GetType().Name=="TrackedPoseDriver")
                    {b.enabled=false;SaveChange(b);}
                }
            }
            foreach(Transform t in m.origin.CameraFloorOffsetObject.transform)
                if(t!=old.transform){t.gameObject.SetActive(false);SaveChange(t.gameObject);}
            foreach(Transform t in old.transform){t.gameObject.SetActive(false);SaveChange(t.gameObject);}
            old.tag="Untagged";SaveChange(old.gameObject);
            var cam=take.lens=Child(take.transform,"Dawnfall | mono").gameObject.AddComponent<Camera>();
            cam.CopyFrom(old);cam.enabled=true;cam.tag="MainCamera";cam.stereoTargetEye=StereoTargetEyeMask.None;
            cam.usePhysicalProperties=false;cam.allowDynamicResolution=false;cam.allowMSAA=false;cam.allowHDR=true;
            cam.nearClipPlane=.04f;cam.farClipPlane=650;
            cam.depthTextureMode=DepthTextureMode.Depth|DepthTextureMode.MotionVectors;
            cam.gameObject.AddComponent<AudioListener>();
            var data=cam.GetUniversalAdditionalCameraData();
            data.allowXRRendering=false;data.renderPostProcessing=true;data.renderShadows=true;
            data.antialiasing=AntialiasingMode.TemporalAntiAliasing;data.taaSettings.quality=TemporalAAQuality.High;
            data.requiresDepthTexture=true;data.requiresColorTexture=true;data.dithering=true;
            m.wake.lids.enabled=false;SaveChange(m.wake.lids);
            f.king.marker.gameObject.SetActive(false);SaveChange(f.king.marker.gameObject);
            foreach(var r in f.king.recovery.GetComponentsInChildren<Renderer>(true)){r.enabled=false;SaveChange(r);}
        }
        public static void Run()
        {
            try
            {
                if(!Environment.GetCommandLineArgs().Contains("-titan010"))throw new InvalidOperationException("Film CLI only");
                if(!File.Exists(ScenePath))
                {
                    if(!AssetDatabase.CopyAsset(BootChecks.Boot,ScenePath))throw new IOException(ScenePath);
                    var scene=EditorSceneManager.OpenScene(ScenePath);
                    var f=Object.FindAnyObjectByType<BattleField>(FindObjectsInactive.Include);
                    var take=new GameObject("DAWNFALL | Film").AddComponent<DawnTake>();
                    take.field=f;
                    Isolate(take);
                    take.look=take.gameObject.AddComponent<FilmLook>();
                    take.pilot=take.gameObject.AddComponent<AtaFilmPilot>();
                    take.pilot.binding=take;
                    take.gameObject.AddComponent<DawnCamera>().take=take;
                    Lighting(take);Surfaces(take);Actor(take);
                    AssetDatabase.SaveAssets();EditorSceneManager.MarkSceneDirty(scene);
                    if(!EditorSceneManager.SaveScene(scene))throw new IOException("Cannot save film");
                    Debug.Log("[010] Dawnfall saved, source "+BootChecks.Boot);
                    EditorSceneManager.OpenScene(BootChecks.Boot);
                }
                FilmSession.Verify();
            }
            catch(Exception e){Debug.LogException(e);EditorApplication.Exit(1);}
        }
    }
}
