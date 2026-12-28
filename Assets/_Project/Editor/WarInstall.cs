using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using Titan.Awakening;
using Object=UnityEngine.Object;

namespace Titan.Editor
{
    internal static class WarInstall
    {
        const string Root="Assets/_Project/";
        const string AssetsDir=Root+"Art/War/";
        const string Pack="Assets/Mirza Beig/Cinematic Explosions FREE/";
        const string AudioRoot=Root+"Audio/TITAN-Audio/TITAN-Audio/";
        static readonly string[] Names={"Monster Idle","Zombie Walk","Walking Backwards","Monster Run","Roaring",
            "Standing Melee Attack","Ground Pound","Throwing","Getting Hit","Hit Reaction","Stagger","Death","Getting Up"};
        static readonly string[] Bones={"Pelvis","Spine","Shoulders","Look","RHand","RElbow","RFoot","RKnee","LHand","LElbow","LFoot","LKnee"};
        static Transform Child(Transform parent,string name)
        {
            var t=new GameObject(name).transform;t.SetParent(parent,false);return t;
        }
        static void BuildMotion(StoneKing b)
        {
            var map=b.gameObject.AddComponent<MehrMotion>();b.motion=map;
            map.visualRoot=b.rig;
            map.driver=Child(b.transform,"Mixamo | motion only").gameObject.AddComponent<Animator>();
            map.tracks=Bones.Select(n=>Child(map.driver.transform,n)).ToArray();
            map.reactions=new AnimationCurve[3];
            var path=AssetsDir+"Mehr.controller";
            var controller=AssetDatabase.LoadAssetAtPath<AnimatorController>(path);
            if(!controller)controller=AnimatorController.CreateAnimatorControllerAtPath(path);
            var machine=controller.layers[0].stateMachine;
            for(int n=0;n<Names.Length;n++)
            {
                string key=Names[n];
                string file=Root+"Animations/Mixamo/"+key+".fbx";
                var raw=AssetDatabase.LoadAllAssetsAtPath(file).OfType<AnimationClip>().FirstOrDefault(c=>!c.name.StartsWith("__preview__"));
                var bytes=File.ReadAllBytes("Logs/TITAN-008/"+key+".pose");
                var values=new float[bytes.Length/4];
                Buffer.BlockCopy(bytes,0,values,0,bytes.Length);
                int frames=values.Length/36;
                string clipPath=AssetsDir+key+".anim";
                var clip=AssetDatabase.LoadAssetAtPath<AnimationClip>(clipPath);
                if(!clip)
                {
                    clip=new AnimationClip{name=key,frameRate=30};
                    var bindings=new EditorCurveBinding[36];
                    var curves=new AnimationCurve[36];
                    for(int j=0;j<36;j++)
                    {
                        bindings[j]=EditorCurveBinding.FloatCurve(Bones[j/3],typeof(Transform),"m_LocalPosition."+"xyz"[j%3]);
                        var keys=new Keyframe[frames];
                        for(int i=0;i<frames;i++)
                        {
                            float slope=(values[Math.Min(i+1,frames-1)*36+j]-values[Math.Max(0,i-1)*36+j])*15;
                            keys[i]=new Keyframe(i/30f,values[i*36+j],slope,slope);
                        }
                        curves[j]=new AnimationCurve(keys);
                    }
                    AnimationUtility.SetEditorCurves(clip,bindings,curves);
                    AssetDatabase.CreateAsset(clip,clipPath);
                }
                string id=((MehrMotion.Take)n).ToString();
                var state=machine.states.Select(x=>x.state).FirstOrDefault(x=>x.name==id);
                if(!state)state=machine.AddState(id,new Vector3(265+n%3*260,40+n/3*72,0));
                state.motion=clip;
                if(n==0)machine.defaultState=state;
                if(n>=8 && n<=10)
                {
                    float peak=.001f;
                    var curve=new float[frames];
                    for(int i=0;i<frames;i++)
                    {
                        float travel=0;
                        for(int j=3;j<15;j++)travel+=Mathf.Abs(values[i*36+j]-values[j]);
                        curve[i]=travel*Mathf.Sin(Mathf.PI*i/(frames-1));peak=Mathf.Max(peak,curve[i]);
                    }
                    var keys=new Keyframe[frames];
                    for(int i=0;i<frames;i++)keys[i]=new Keyframe((float)i/(frames-1),curve[i]/peak);
                    map.reactions[n-8]=new AnimationCurve(keys);
                }
                Debug.Log($"[008] {key} {raw?.length:F2}s -> {id}, {frames} frames");
            }
            map.driver.runtimeAnimatorController=controller;
            EditorUtility.SetDirty(controller);
        }
        static void Music(BattleField f)
        {
            var a=f.king.audioDirector;
            AudioClip Track(string name)
            {
                var path=AudioRoot+"Music/"+name+".wav";
                var imp=AssetImporter.GetAtPath(path) as AudioImporter;
                var opts=imp.defaultSampleSettings;
                if(opts.compressionFormat!=AudioCompressionFormat.PCM || opts.loadType!=AudioClipLoadType.DecompressOnLoad)
                {
                    opts.compressionFormat=AudioCompressionFormat.PCM;opts.loadType=AudioClipLoadType.DecompressOnLoad;
                    imp.defaultSampleSettings=opts;imp.SaveAndReimport();
                }
                return AssetDatabase.LoadAssetAtPath<AudioClip>(path);
            }
            a.Arrival=Track("Arrival");a.BattleLoop=Track("BattleLoop");a.AlternateBattle=Track("Battle");
            a.crossfadeAt=10;a.musicVolume=.22f;a.arrivalVolume=.28f;a.volume=.64f;
            int total=0;
            AudioClip[] Group(string name)
            {
                var clips=AssetDatabase.FindAssets("t:AudioClip",new[]{AudioRoot+"SFX/"+name})
                    .Select(AssetDatabase.GUIDToAssetPath).OrderBy(s=>s).Select(s=>AssetDatabase.LoadAssetAtPath<AudioClip>(s)).ToArray();
                total+=clips.Length;return clips;
            }
            var v=Group("Roar");var hurt=Group("Hurt");
            a.EntranceRoars=new[]{v[0],v[3]};a.AttackRoars=new[]{v[2],v[4],v[1]};
            a.ChargeRoars=new[]{v[1],v[4]};a.PainRoars=new[]{hurt[1],hurt[2],hurt[3]};
            a.HeavyDamageRoars=new[]{hurt[0],hurt[3]};
            var s=f.sound=f.gameObject.AddComponent<CombatSound>();s.field=f;
            foreach(var slot in typeof(CombatSound).GetFields())
                if(slot.FieldType==typeof(CombatSound.Bank))slot.SetValue(s,new CombatSound.Bank{clips=Group(slot.Name)});
            s.RockBreak.cooldown=.17f;s.Collapse.cooldown=.29f;s.BattleRumble.cooldown=.8f;
            s.Footfall.gain=.47f;s.Dash.gain=.56f;s.FireCast.gain=.54f;
            f.visuals.impactClip=s.FireImpact.clips[0];
            f.fx.crash=s.RockBreak.clips[0];f.fx.rumble=s.BattleRumble.clips[0];f.fx.roar=v[0];
            Debug.Log($"[008] SFX {total} music {a.Arrival.length}/{a.BattleLoop.length} alternate {a.AlternateBattle.length}");
        }
        static Material Surface(string name,string shader)
        {
            var path=AssetsDir+name+".mat";
            var m=AssetDatabase.LoadAssetAtPath<Material>(path);
            if(m)return m;
            var s=AssetDatabase.LoadAssetAtPath<Shader>(Root+"Art/FirstLight/"+shader+".shader");
            m=new Material(s);AssetDatabase.CreateAsset(m,path);return m;
        }
        static void Blasts(BattleField f)
        {
            var effects=f.effects=f.gameObject.AddComponent<CombatEffects>();
            effects.ringMaterial=f.visuals.ribbon;
            effects.explosions=new ParticleSystem[4];
            for(int i=0;i<4;i++)
            {
                string name="Explosion FREE "+(i+1);
                var original=AssetDatabase.LoadAssetAtPath<GameObject>(Pack+"Prefabs/Explosions/"+name+" Variant.prefab");
                var system=original.GetComponentInChildren<ParticleSystem>(true);
                var tex=AssetDatabase.LoadAssetAtPath<Texture2D>(Pack+"Textures/Explosions/"+name+".png");
                var mat=Surface(name,"Blast");mat.mainTexture=tex;EditorUtility.SetDirty(mat);
                var go=new GameObject(name+" | URP");
                var p=go.AddComponent<ParticleSystem>();
                // Retain the source flipbook animation and timing without the demo camera impulse hierarchy.
                p.Stop(true,ParticleSystemStopBehavior.StopEmittingAndClear);
                var main=p.main;main.playOnAwake=false;main.loop=false;main.duration=3;
                main.maxParticles=1;main.startLifetime=2;main.startSpeed=0;main.startSize=6;
                main.simulationSpace=ParticleSystemSimulationSpace.World;
                var shape=p.shape;shape.enabled=false;
                var em=p.emission;em.enabled=true;em.rateOverTime=0;
                em.SetBursts(new[]{new ParticleSystem.Burst(0,(short)1)});
                var uv=p.textureSheetAnimation;uv.enabled=true;
                var source=system.textureSheetAnimation;
                uv.numTilesX=source.numTilesX>1?source.numTilesX:16;
                uv.numTilesY=source.numTilesY>1?source.numTilesY:8;
                uv.frameOverTime=source.enabled?source.frameOverTime:new ParticleSystem.MinMaxCurve(1,AnimationCurve.Linear(0,0,1,.999f));
                var r=p.GetComponent<ParticleSystemRenderer>();
                r.renderMode=ParticleSystemRenderMode.Billboard;r.sharedMaterial=mat;r.maxParticleSize=.84f;
                r.shadowCastingMode=ShadowCastingMode.Off;
                var prefab=PrefabUtility.SaveAsPrefabAsset(go,AssetsDir+name+".prefab");
                effects.explosions[i]=prefab.GetComponent<ParticleSystem>();
                Debug.Log($"[008] {original.name} -> {uv.numTilesX}x{uv.numTilesY} {tex.name}");
                Object.DestroyImmediate(go);
            }
            var feedback=f.Motor.GetComponent<MotionFeedback>();
            var quad=GameObject.CreatePrimitive(PrimitiveType.Quad);
            quad.name="Dash | peripheral refractive veil";quad.transform.SetParent(feedback.transform,false);
            Object.DestroyImmediate(quad.GetComponent<Collider>());
            var renderer=feedback.peripheral=quad.GetComponent<MeshRenderer>();
            renderer.sharedMaterial=Surface("Dash","Dash");renderer.enabled=false;
            renderer.shadowCastingMode=ShadowCastingMode.Off;renderer.receiveShadows=false;
        }
        static void Coverage(BattleField f)
        {
            var meadow=f.Motor.meadow.transform;
            var garden=meadow.Find("Gardens of the dawn");
            int added=0;
            foreach(var m in garden.GetComponentsInChildren<MeshFilter>(true))
            {
                if(!m.sharedMesh || m.GetComponentInParent<PracticeTarget>() || m.name=="Sage" ||
                   m.name=="Terraced garden" || m.name=="Cloud sea" || m.name=="Highlands")continue;
                var c=m.GetComponent<MeshCollider>();
                if(!c)c=m.gameObject.AddComponent<MeshCollider>();
                c.sharedMesh=m.sharedMesh;
                var t=m.gameObject.AddComponent<PracticeTarget>();
                t.stableId="war-"+added++;t.surface=c;
                t.kind=Substance.Rock;
                if(m.GetComponent<Renderer>().bounds.extents.magnitude>3)
                {
                    var bay=t.bay=m.gameObject.AddComponent<BreakBay>();bay.solid=c;bay.face=m;
                    bay.tiers=new[]{m.GetComponent<Renderer>()};
                    bay.cells=new MasonryBake().Bake(m.sharedMesh,AssetsDir+t.stableId+".asset");
                    t.kind=Substance.Masonry;
                }
            }
            f.targets=meadow.GetComponentsInChildren<PracticeTarget>(true);
            Debug.Log($"[008] Reachable set {f.targets.Length}, local bays {f.targets.Count(t=>t.bay)}, added {added}");
        }
        public static void Run()
        {
            try
            {
                if(!Environment.GetCommandLineArgs().Contains("-titan008"))throw new InvalidOperationException("CLI only");
                var scene=EditorSceneManager.OpenScene(BootChecks.Boot);
                var f=Object.FindAnyObjectByType<BattleField>(FindObjectsInactive.Include);
                if(!f.king.motion)
                {
                    if(!AssetDatabase.IsValidFolder(Root+"Art/War"))AssetDatabase.CreateFolder(Root+"Art","War");
                    BuildMotion(f.king);Music(f);Blasts(f);Coverage(f);
                    var settings=f.Motor.settings;
                    settings.forward=12;settings.backward=9;settings.lateral=14;settings.response=.087f;
                    settings.dashDistance=5;settings.dashTime=.2f;settings.cooldown=.45f;
                    settings.airControl=39;settings.carry=.86f;settings.projectileSpeed=120;settings.range=360;
                    foreach(var component in new Component[]{f,f.king,f.fx,f.visuals,f.Motor,f.king.audioDirector,f.Motor.GetComponent<MotionFeedback>()})
                    {
                        EditorUtility.SetDirty(component);
                        if(PrefabUtility.IsPartOfPrefabInstance(component))PrefabUtility.RecordPrefabInstancePropertyModifications(component);
                    }
                    AssetDatabase.SaveAssets();
                    EditorSceneManager.MarkSceneDirty(scene);
                    if(!EditorSceneManager.SaveScene(scene))throw new IOException("Boot");
                    Debug.Log("[008] Boot saved");
                }
                BootSmoke.Run();
            }
            catch(Exception e){Debug.LogException(e);EditorApplication.Exit(1);}
        }
    }
}
