using System;
using System.IO;
using System.Linq;
using Titan.Awakening;
using Unity.XR.CoreUtils;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace Titan.Editor
{
    public static class FirstLightSetup
    {
        static void Require(bool ok,string what)
        {
            if(!ok) throw new InvalidOperationException("[TITAN-003] "+what);
        }

        static T[] Find<T>() where T:Component => SceneManager.GetActiveScene().GetRootGameObjects()
            .SelectMany(r=>r.GetComponentsInChildren<T>(true)).ToArray();

        static AudioSource Source(Transform parent,string name,float gain,bool loop)
        {
            var audio=new GameObject(name).AddComponent<AudioSource>();
            audio.transform.SetParent(parent,false);
            audio.clip=AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/_Project/Audio/"+name+".wav");
            audio.playOnAwake=false;
            audio.loop=loop;
            audio.volume=gain;
            audio.spatialBlend=0;
            audio.dopplerLevel=0;
            return audio;
        }

        static MeshRenderer Mask(Camera camera)
        {
            var quad=GameObject.CreatePrimitive(PrimitiveType.Quad);
            quad.name="Awakening | eyelids";
            Object.DestroyImmediate(quad.GetComponent<Collider>());
            quad.transform.SetParent(camera.transform,false);
            quad.transform.localPosition=Vector3.forward*(camera.nearClipPlane+.018f);
            quad.transform.localScale=new Vector3(.38f,.26f,1);
            var renderer=quad.GetComponent<MeshRenderer>();
            const string path=MeadowFactory.Art+"Eyelids.mat";
            var mat=AssetDatabase.LoadAssetAtPath<Material>(path);
            if(!mat)
            {
                mat=new Material(Shader.Find("Titan/Awakening/Eyelids"));
                AssetDatabase.CreateAsset(mat,path);
            }
            renderer.sharedMaterial=mat;
            renderer.shadowCastingMode=ShadowCastingMode.Off;
            renderer.receiveShadows=false;
            using (var serialized = new SerializedObject(renderer))
            {
                serialized.FindProperty("m_DynamicOccludee").boolValue=false;
                serialized.ApplyModifiedPropertiesWithoutUndo();
            }
            renderer.lightProbeUsage=LightProbeUsage.Off;
            renderer.reflectionProbeUsage=ReflectionProbeUsage.Off;
            renderer.motionVectorGenerationMode=MotionVectorGenerationMode.ForceNoMotion;
            return renderer;
        }

        static RectTransform Box(Transform root,string name,float x,float y,float w,float h)
        {
            var rt=(RectTransform)new GameObject(name,typeof(RectTransform)).transform;
            rt.SetParent(root,false);
            rt.sizeDelta=new Vector2(w,h);
            rt.anchoredPosition=new Vector2(x,y);
            return rt;
        }

        static Image Bar(Transform root,float x,float y,float w,float h,float rotation=0)
        {
            var t=Box(root,"Guide line",x,y,w,h);
            t.localRotation=Quaternion.AngleAxis(rotation,Vector3.forward);
            var img=t.gameObject.AddComponent<Image>();
            img.color=new Color(1,.86f,.57f,1);
            img.raycastTarget=false;
            return img;
        }

        static void Guide(FlightMotor motor)
        {
            var guide=motor.gameObject.AddComponent<FlightGuide>();
            guide.motor=motor;
            var rt=Box(motor.transform,"Wind lesson",0,0,842,136);
            rt.localScale=Vector3.one*.00054f;
            var panel=rt.gameObject.AddComponent<Canvas>();
            panel.renderMode=RenderMode.WorldSpace;
            panel.worldCamera=motor.wake.head;
            guide.card=rt.gameObject.AddComponent<CanvasGroup>();
            guide.card.alpha=0;
            guide.card.blocksRaycasts=false;
            rt.gameObject.AddComponent<Image>().color=new Color(.074f,.062f,.165f,.84f);
            var text=Box(rt,"Hint",62,5,654,100).gameObject.AddComponent<Text>();
            text.font=Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            text.fontSize=49;
            text.resizeTextForBestFit=true;
            text.resizeTextMinSize=36;
            text.resizeTextMaxSize=49;
            text.alignment=TextAnchor.MiddleCenter;
            text.raycastTarget=false;
            text.text=guide.forward;
            guide.caption=text;
            guide.tray=Box(rt,"Tray",-335,-16,112,22);
            Bar(guide.tray,0,0,92,7);
            Bar(guide.tray,-50,6,18,6,-50); Bar(guide.tray,50,6,18,6,50);
            guide.arrow=Box(rt,"Arrow",-335,28,40,40);
            Bar(guide.arrow,0,0,5,32); Bar(guide.arrow,-7,9,22,5,45); Bar(guide.arrow,7,9,22,5,-45);
            guide.positive=Bar(rt,-201,-62,395,4);
            guide.negative=Bar(rt,201,-62,395,4);
            foreach(var fill in new[]{guide.negative,guide.positive})
            {
                fill.type=Image.Type.Filled;
                fill.fillMethod=Image.FillMethod.Horizontal;
                fill.sprite=AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/UISprite.psd");
                fill.fillAmount=0;
            }
            rt.gameObject.SetActive(false);
        }

        public static void RefreshForest()
        {
            Verify();
            new MeadowFactory().Forest();
            AssetDatabase.SaveAssets();
        }

        public static void Install()
        {
            if(AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Project/Prefabs/Sunfall.prefab"))
            {
                MeadowPlaytest.Install();
                return;
            }
            Require(Application.isBatchMode,"CLI only");
            var scene=EditorSceneManager.OpenScene(BootChecks.Boot);
            PcvrFoundation.Verify();
            if (Find<FirstLight>().Length==0)
            {
                var old=GameObject.Find("Dawn | garden");
                var props=GameObject.Find("Interaction | pinch");
                Require(old && props,"Expected TITAN-002 garden");
                var rig=Find<XROrigin>().Single();
                var hud=Find<FieldMonitor>().Single();
                var factory=new MeadowFactory();
                var meadow=factory.Make();
                RenderSettings.skybox=factory.Sky();
                RenderSettings.sun=meadow.GetComponentInChildren<Light>();
                RenderSettings.fogColor=new Color(.83f,.76f,.93f);
                RenderSettings.fogDensity=.029f;
                var root=new GameObject("First Light");
                var wake=root.AddComponent<FirstLight>();
                wake.head=rig.Camera;
                wake.lids=Mask(rig.Camera);
                wake.score=Source(root.transform,"FirstLight",.9f,false);
                wake.breeze=Source(root.transform,"MeadowWind",.6f,true);
                var motor=root.AddComponent<FlightMotor>();
                motor.origin=rig;
                motor.monitor=hud;
                motor.wake=wake;
                motor.meadow=meadow;
                motor.garden=old; motor.props=props;
                root.AddComponent<MeadowWave>().motor=motor;
                Guide(motor);
                hud.wake=wake; hud.motor=motor;
                hud.cameraData=rig.Camera.GetComponent<UniversalAdditionalCameraData>();
                var panel=(RectTransform)hud.panel.transform;
                panel.sizeDelta=new Vector2(882,534);
                foreach(var text in panel.GetComponentsInChildren<Text>())
                {
                    if(text==hud.readout)
                    {
                        text.rectTransform.sizeDelta=new Vector2(824,406);
                        text.fontSize=32;
                        text.horizontalOverflow=HorizontalWrapMode.Overflow;
                        continue;
                    }
                    bool title=text.rectTransform.anchoredPosition.y>0;
                    text.rectTransform.anchoredPosition=new Vector2(-60,title?227:-227);
                    text.text=title?"TITAN 004     /     Hold left pinch to close":"Left tap = center    Right tap = skip    Right hold 1s = replay";
                    text.fontSize=title?26:21;
                }
                hud.panel.gameObject.SetActive(false);
                old.SetActive(false);
                props.SetActive(false);
                AssetDatabase.SaveAssets();
                EditorSceneManager.MarkSceneDirty(scene);
                Require(EditorSceneManager.SaveScene(scene),"Save Boot");
            }
            string original=File.ReadAllText(BootChecks.Boot);
            Verify();
            Require(original==File.ReadAllText(BootChecks.Boot),"Validation rewrote scene");
        }

        public static void InstallMotion()
        {
            Require(Application.isBatchMode,"CLI only");
            QuestBuild.Configure();
            BootChecks.Verify();
            var motor=Find<FlightMotor>().Single();
            var wake=motor.wake;
            if(!motor.TryGetComponent<MotionFeedback>(out var feedback))
            {
                Require(!wake.second && !wake.breeze.GetComponent<AudioLowPassFilter>(),"Partial motion install");
                const string path="Assets/_Project/Art/MotionTrail.mat";
                var material=AssetDatabase.LoadAssetAtPath<Material>(path);
                if(!material)
                {
                    material=new Material(Shader.Find("Titan/MotionTrail"));
                    AssetDatabase.CreateAsset(material,path);
                }
                feedback=motor.gameObject.AddComponent<MotionFeedback>();
                feedback.trailMaterial=material;
                feedback.motor=motor;
                wake.motor=motor;
                wake.second=Source(wake.transform,"FirstLight",0,false);
                wake.second.name="FirstLight crossover";
                wake.windFilter=wake.breeze.gameObject.AddComponent<AudioLowPassFilter>();
                wake.windFilter.cutoffFrequency=1850;
                var scene=motor.gameObject.scene;
                EditorSceneManager.MarkSceneDirty(scene);
                Require(EditorSceneManager.SaveScene(scene),"Motion references");
            }
            Verify();
        }

        public static void ValidateOpenScene()
        {
            var wake=Find<FirstLight>().Single();
            var motor=Find<FlightMotor>().Single();
            var hud=Find<FieldMonitor>().Single();
            var guide=Find<FlightGuide>().Single();
            Require(motor.wake==wake && motor.origin.Camera==wake.head && motor.monitor==hud &&
                hud.motor==motor && hud.wake==wake && hud.cameraData && motor.meadow.activeSelf &&
                !motor.garden.activeSelf && !motor.props.activeSelf && !hud.panel.gameObject.activeSelf &&
                guide.motor==motor && guide.arrow && guide.tray && guide.caption && guide.card.alpha==0 &&
                Find<MeadowWave>().Single().motor==motor,"mode references");
            var mask=wake.lids;
            using var maskData=new SerializedObject(mask);
            Require(mask && mask.enabled && mask.transform.parent==wake.head.transform &&
                mask.transform.localPosition.z>wake.head.nearClipPlane && !maskData.FindProperty("m_DynamicOccludee").boolValue &&
                mask.shadowCastingMode==ShadowCastingMode.Off && !mask.GetComponent<Collider>() &&
                mask.sharedMaterial.GetFloat("_Open")==0 && Find<MeshRenderer>().Count(r=>r.sharedMaterial &&
                    r.sharedMaterial.shader.name=="Titan/Awakening/Eyelids")==1,"stereo mask");
            var uv=mask.GetComponent<MeshFilter>().sharedMesh.uv;
            Require(uv.Length==4 && uv.Contains(Vector2.zero) && uv.Contains(Vector2.one) &&
                uv.Contains(Vector2.right) && uv.Contains(Vector2.up),"quad UV");
            var feedback=Find<MotionFeedback>().Single();
            Require(Find<AudioSource>().Length==3 && !wake.score.loop && wake.breeze.loop &&
                wake.second && wake.second!=wake.score && !wake.second.loop && !wake.second.playOnAwake &&
                wake.second.clip==wake.score.clip && wake.windFilter && wake.motor==motor &&
                feedback.motor==motor && feedback.trailMaterial &&
                !ShaderUtil.ShaderHasError(feedback.trailMaterial.shader),"motion references");
            foreach(var a in new[]{wake.score,wake.breeze})
            {
                var importer=(AudioImporter)AssetImporter.GetAtPath(AssetDatabase.GetAssetPath(a.clip));
                Require(!a.playOnAwake && a.spatialBlend==0 && a.clip.channels==2 &&
                    a.clip.frequency==48000 && a.clip.samples==(a.loop?20:42)*48000 &&
                    importer.defaultSampleSettings.compressionFormat==AudioCompressionFormat.PCM &&
                    importer.defaultSampleSettings.preloadAudioData,"PCM "+a.name);
            }
            Require(RenderSettings.skybox.shader.name=="Titan/Awakening/Sky" &&
                RenderSettings.skybox.GetTexture("_Noise") && !ShaderUtil.ShaderHasError(RenderSettings.skybox.shader) &&
                Find<MeshFilter>().All(m=>m.sharedMesh),"landscape assets");
            string[] deps=AssetDatabase.GetDependencies(BootChecks.Boot,true);
            foreach (string suffix in new[]{"FirstLightMeadow.prefab","FirstLight.wav","MeadowWind.wav",
                "TitanEyelids.shader","FirstLight/Meadow.shader","FirstLight/Sky.shader",
                "LeftHand.fbx","RightHand.fbx"})
            {
                Require(deps.Count(path=>path.EndsWith("/"+suffix,StringComparison.Ordinal))==1,"dependency "+suffix);
            }
            Require(!deps.Any(path=>path.Contains("Staging-TITAN") || path.Contains("RunGlideChecks")),"staging import");
            var urp=(UniversalRenderPipelineAsset)GraphicsSettings.currentRenderPipeline;
            string info=$"Unity {Application.unityVersion} | {hud.RenderInfo()} | Camera MSAA allowed {wake.head.allowMSAA} | URP {urp.renderScale:F2} | SPI\n";
            Debug.Log("[TITAN-003] setup PASS\n"+info);
            File.WriteAllText("Logs/TITAN-005/settings.txt",info);
        }

        public static void Verify()
        {
            BootChecks.Verify();
            ValidateOpenScene();
            FlightChecks.Run();
        }

        public static void Build() => BootChecks.Build();
    }
}
