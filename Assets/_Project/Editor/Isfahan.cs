using System;
using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using Titan.Awakening;
using Object=UnityEngine.Object;
using static UnityEngine.Mathf;

namespace Titan.Editor
{
    internal sealed class Isfahan
    {
        const string Prefabs="Assets/_Project/Prefabs/";
        const string Meadow=Prefabs+"FirstLightMeadow.prefab";
        readonly DawnGeometry geo=new DawnGeometry();
        readonly System.Random random=new System.Random(1717);
        readonly Mesh[] cliffs=new Mesh[3],rocks=new Mesh[4],trees=new Mesh[3];
        Mesh tower,dome;
        Transform world;
        Material surface,cloud;
        float R(float min=0,float max=1)=>Lerp(min,max,(float)random.NextDouble());
        static Vector3 Y=>Vector3.up;
        static Vector3 Ground(float x,float z)=>new Vector3(x,FlightMath.Ground(x,z),z);
        static Material MaterialAsset(string name,Texture noise)
        {
            string path=DawnGeometry.Folder+name+".mat";
            var m=AssetDatabase.LoadAssetAtPath<Material>(path);
            var shader=AssetDatabase.LoadAssetAtPath<Shader>("Assets/_Project/Art/FirstLight/"+name+".shader");
            if(!shader)
                throw new InvalidOperationException("Missing landscape shader "+name);
            if(!m)
            {
                m=new Material(shader){enableInstancing=true};
                AssetDatabase.CreateAsset(m,path);
            }
            m.shader=shader;
            m.SetTexture("_Noise",noise);
            EditorUtility.SetDirty(m);
            return m;
        }
        Transform Place(string name,Mesh mesh,Vector3 at,Vector3 size,float yaw=0,bool casts=true)
        {
            var t=new GameObject(name).transform;
            t.SetParent(world,false);
            t.localPosition=at;
            t.localScale=size;
            t.localRotation=Quaternion.Euler(0,yaw,0);
            t.gameObject.AddComponent<MeshFilter>().sharedMesh=mesh;
            var r=t.gameObject.AddComponent<MeshRenderer>();
            r.sharedMaterial=surface;
            r.shadowCastingMode=casts?ShadowCastingMode.On:ShadowCastingMode.Off;
            r.reflectionProbeUsage=ReflectionProbeUsage.Off;
            return t;
        }

        // Scenic mesh references only. No colliders or overlapping LODs.
        Transform Ruin(string key,Vector3 p,float scale,float yaw=0,int lod=2)
        {
            var asset=AssetDatabase.LoadAssetAtPath<GameObject>(Prefabs+key+".prefab");
            var part=asset.transform.Find("SM_ARC_"+key+"_A_LOD"+lod);
            var rot=Quaternion.Euler(0,yaw,0);
            var t=Place(key+" • distant",part.GetComponent<MeshFilter>().sharedMesh,p+rot*part.localPosition*scale,
                part.localScale*scale,yaw,false);
            t.localRotation=rot*part.localRotation;
            t.GetComponent<MeshRenderer>().sharedMaterials=part.GetComponent<MeshRenderer>().sharedMaterials;
            return t;
        }
        static void Tag(Transform t,Collider collider,string id)
        {
            var target=t.gameObject.AddComponent<PracticeTarget>();
            target.stableId=id;
            target.surface=collider;
        }
        void Bridge(Transform root)
        {
            var bridge=root.Find("Shafaq");
            bridge.localPosition=new Vector3(-3.1f,0,43);
            bridge.localScale=Vector3.one*1.94f;
            foreach(Transform bay in bridge)
            {
                var proxy=bay.GetComponentInChildren<MeshCollider>();
                if(!proxy) continue;
                Tag(bay,proxy,"shafaq-"+RoundToInt(bay.localPosition.x+36).ToString("00"));
            }
            var pillar=root.Find("Sunfall");
            pillar.localPosition=Ground(-12,-7);
            pillar.localScale=Vector3.one*1.83f;
            Tag(pillar,pillar.GetComponentInChildren<MeshCollider>(),"west-gate");
            foreach(int sign in new[]{-1,1})
            {
                float x=-3.1f+sign*16;
                Place("Shafaq beacon",tower,new Vector3(x,8.48f,43),Vector3.one*.68f);
                for(int j=0;j<3;j++)
                {
                    float d=sign*(59+j*14);
                    Place("Valley buttress",cliffs[j],new Vector3(d,5-j*3,45),new Vector3(14,32,14),j*57);
                    Ruin("Sunfall",new Vector3(d,4-j*3,44),2.7f+j*.52f);
                }
            }
        }

        void Island(Vector3 p,float r,int variant,bool city=false)
        {
            Place("Suspended terrace",cliffs[variant%3],p,new Vector3(r,r*R(.79f,1.56f),r*.84f),R(0,360),false);
            for(int j=0;j<7;j++)
            {
                var side=new Vector3(Cos(j*2.4f),0,Sin(j*2.4f));
                var q=p+side*(r*R(.59f,.93f))-Y*r*R(.12f,.33f);
                Place("Basalt keel",cliffs[j%3],q,new Vector3(r*.26f,r*R(.35f,.97f),r*.22f),j*19,false);
                if(j%2==0) Place("Hanging stone",rocks[j%4],p+side*r*1.16f-Y*r*R(.6f,1.44f),Vector3.one*r*R(.045f,.14f),j*27,false);
            }
            if(city)
            {
                Place("Celestial court",dome,p,Vector3.one*r*.08f,0,false);
                for(int j=0;j<6;j++)
                {
                    var q=p+new Vector3(Cos(j*PI/3),0,Sin(j*PI/3))*r*.66f;
                    if(j%3==0) Place("Royal minaret",tower,q-Y,Vector3.one*r*.055f,0,false);
                    else Place("Satellite dome",dome,q-Y,Vector3.one*r*R(.023f,.038f),10,false);
                }
            }
            else
            {
                if(r>8) Ruin("Pavilion",p,r*.1f,variant*42);
                for(int j=-1;j<=1;j+=2)
                {
                    var q=p+Vector3.right*(j*r*.63f);
                    Ruin("Sunfall",q-Y*.31f,r*R(.083f,.214f),variant*28);
                    for(int n=0;n<3;n++) Place("Sky cypress",trees[n],q+new Vector3(n-1,-.28f,2),Vector3.one*R(.58f,1.17f),n*46,false);
                }
            }
        }
        void Aqueduct(Vector3 p,float size,float yaw)
        {
            var dir=Quaternion.Euler(0,yaw,0)*Vector3.right;
            for(int i=-4;i<=4;i++)
            {
                if(i==1 || i==-3) continue;
                var q=p+dir*(8*i*size);
                Ruin(i==0?"Terminal":"Span",q,size,yaw);
                if(i==-2 || i==2 || i==4)
                {
                    Place("Spire outcrop",cliffs[Abs(i)%3],q-Y*6*size,new Vector3(5,22,6)*size,i*19,false);
                    Ruin("Sunfall",q+Y*4.6f*size,size*1.25f,yaw);
                }
            }
        }
        void Panorama()
        {
            Place("Highlands",geo.Ranges(),Vector3.zero,Vector3.one,0,false);
            Place("Cloud sea",geo.Clouds(),Vector3.zero,Vector3.one,0,false).GetComponent<MeshRenderer>().sharedMaterial=cloud;
            Island(new Vector3(-58,23,76),17,1,true);
            Island(new Vector3(42,22,64),10,2);
            Island(new Vector3(67,35,82),6,4);
            Island(new Vector3(-32,31,86),5,6);
            Island(new Vector3(47,4,8),14,4);
            Island(new Vector3(-49,15,-9),12,2);
            Island(new Vector3(-27,6,-52),16,5);
            Island(new Vector3(21,9,-77),27,3,true);
            Island(new Vector3(58,30,-32),8,2);
            Island(new Vector3(-8,-9,-33),6,4);
            Aqueduct(new Vector3(74,7,5),1.43f,68);
            Aqueduct(new Vector3(-89,8,7),1.81f,-62);
            Aqueduct(new Vector3(2,-4,-54),1.69f,16);
            Aqueduct(new Vector3(64,15,104),1.31f,-19);
            Ruin("Pavilion",new Vector3(6,0,-29),1.52f,171,1);
            Place("South garden cliff",cliffs[1],new Vector3(6,-2,-29),new Vector3(16,26,12),120);
            for(int j=0;j<8;j++)
            {
                float a=PI*(.82f+j*.147f);
                var p=new Vector3(Cos(a),0,Sin(a))*R(23,29);
                Place("Ruined foundation",cliffs[j%3],p-Y*2,new Vector3(5,18,6),j*43);
                Ruin("Sunfall",p-Y*2,R(1.33f,3.47f),35*j,1);
            }
        }

        void Rocks(Transform root)
        {
            var original=root.Find("Practice stone");
            original.Find("Practice seal").gameObject.SetActive(false);
            original.localPosition=Ground(3.55f,4.78f);
            original.localRotation=Quaternion.Euler(0,37,0);
            original.localScale=new Vector3(1.63f,2.38f,1.31f);
            original.GetComponent<MeshFilter>().sharedMesh=rocks[0];
            original.GetComponent<MeshCollider>().sharedMesh=rocks[0];
            original.GetComponent<MeshRenderer>().sharedMaterial=surface;
            Tag(original,original.GetComponent<MeshCollider>(),"stone-00");
            var points=new[]{Ground(-5.4f,5.7f),Ground(9,1),Ground(-8,-4),Ground(4,-11),Ground(-10,7),Ground(7.7f,9)};
            for(int j=0;j<points.Length;j++)
            {
                var stone=Place("Ochre",rocks[(j+1)%4],points[j],new Vector3(R(1.14f,2),R(1.7f,3.35f),R(.88f,1.45f)),R(0,360));
                var collider=stone.gameObject.AddComponent<MeshCollider>();
                collider.sharedMesh=stone.GetComponent<MeshFilter>().sharedMesh;
                Tag(stone,collider,"stone-0"+(j+1));
            }
            for(int j=0;j<74;j++)
            {
                float a=j*2.39f, r=R(2,17), scale=R(.045f,.24f);
                Place("Shingle",rocks[j%4],Ground(Cos(a)*r,Sin(a)*r),new Vector3(1,.54f,.78f)*scale,j*11);
            }
        }
        void Garden()
        {
            Place("Terraced garden",geo.Shelf(),Vector3.zero,Vector3.one,0,false);
            for(int i=0;i<4;i++) Place("Sage",geo.Grass(i),Vector3.zero,Vector3.one,0,false);
            foreach(var center in new[]{Ground(-8,8),Ground(10,9),Ground(13,-6),Ground(-14,-3),Ground(-5,-13),Ground(7,-12)})
            {
                for(int j=0;j<5;j++)
                {
                    var q=center+new Vector3(R(-1.9f,1.9f),0,R(-1.6f,1.6f));
                    float h=R(.65f,1.73f);
                    var t=Place("Cypress",trees[j%3],Ground(q.x,q.z)-Y*.14f,new Vector3(R(.76f,1.26f),h,R(.71f,1.22f)),R(0,360));
                    var trunk=t.gameObject.AddComponent<CapsuleCollider>();
                    trunk.radius=.185f;
                    trunk.height=4;
                    trunk.center=Y*2;
                }
            }
        }

        void Compose(Transform root)
        {
            foreach(Transform t in root)
                if(t.name=="Flowers" || t.name=="Meadow" || t.name=="Heather slopes" ||
                   t.name=="Tree line" || t.name.StartsWith("Haze ")) t.gameObject.SetActive(false);
            // Old batched patches can also be nested under the terrain.
            foreach(var f in root.GetComponentsInChildren<MeshFilter>(true))
                if(f.name=="Flowers" || f.name=="Meadow") f.gameObject.SetActive(false);
            world=new GameObject("Gardens of the dawn").transform;
            world.SetParent(root,false);
            for(int i=0;i<3;i++)
            {
                cliffs[i]=geo.Rock(i,true);
                trees[i]=geo.Cypress(i);
            }
            for(int i=0;i<4;i++) rocks[i]=geo.Rock(i,false);
            tower=geo.Spire();
            dome=geo.Dome();
            Bridge(root);
            Garden();
            Rocks(root);
            Panorama();
            var light=root.Find("Apricot sunlight").GetComponent<Light>();
            light.transform.rotation=Quaternion.LookRotation(new Vector3(.11f,-.218f,-1));
            light.intensity=2.04f;
            light.color=new Color(1,.825f,.60f);
            light.shadows=LightShadows.Soft;
            light.shadowStrength=.89f;
        }

        public void Install()
        {
            var scene=EditorSceneManager.OpenScene(BootChecks.Boot);
            var noise=RenderSettings.skybox.GetTexture("_Noise");
            if(!AssetDatabase.IsValidFolder("Assets/_Project/Art/Dawn"))
                AssetDatabase.CreateFolder("Assets/_Project/Art","Dawn");
            surface=MaterialAsset("Dawn",noise);
            cloud=MaterialAsset("CloudSea",noise);
            var meadow=PrefabUtility.LoadPrefabContents(Meadow);
            try
            {
                if(!meadow.transform.Find("Gardens of the dawn"))
                {
                    Compose(meadow.transform);
                    AssetDatabase.SaveAssets();
                    if(!PrefabUtility.SaveAsPrefabAsset(meadow,Meadow)) throw new InvalidOperationException("Saving existing meadow");
                }
            }
            finally { PrefabUtility.UnloadPrefabContents(meadow); }
            scene=EditorSceneManager.OpenScene(BootChecks.Boot);
            var motor=Object.FindAnyObjectByType<FlightMotor>();
            if(!motor.meadow.transform.Find("Gardens of the dawn")) throw new InvalidOperationException("Boot meadow");
            var guide=motor.GetComponent<FlightGuide>();
            if(motor.monitor.stamp!="006A • DAWN")
            {
                var old=motor.settings;
                motor.settings=new HoverSettings{punch=old.punch, release=old.release, projectileSpeed=old.projectileSpeed};
                guide.jump="Flick open left hand up";
                guide.turn="Move closed left fist to turn";
                motor.monitor.stamp="006A • DAWN";
                motor.monitor.Show(false);
                motor.wake.head.farClipPlane=285;
                motor.wake.head.allowMSAA=true;
                RenderSettings.fog=true;
                RenderSettings.fogMode=FogMode.ExponentialSquared;
                RenderSettings.fogDensity=.0081f;
                RenderSettings.fogColor=new Color(.53f,.59f,.755f);
                RenderSettings.ambientMode=AmbientMode.Trilight;
                RenderSettings.ambientSkyColor=new Color(.55f,.633f,.858f);
                RenderSettings.ambientEquatorColor=new Color(.43f,.423f,.59f);
                RenderSettings.ambientGroundColor=new Color(.257f,.201f,.29f);
                RenderSettings.reflectionIntensity=.62f;
                foreach(var probe in motor.GetComponentsInChildren<ReflectionProbe>())
                    probe.intensity=.42f;
                RenderSettings.sun=motor.meadow.GetComponentInChildren<Light>();
                EditorSceneManager.MarkSceneDirty(scene);
                if(!EditorSceneManager.SaveScene(scene)) throw new InvalidOperationException("Boot save");
            }
            var pc=AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>("Assets/Settings/PC_RPAsset.asset");
            if(GraphicsSettings.currentRenderPipeline==pc)
            {
                pc.msaaSampleCount=4;
                pc.shadowDistance=68;
                EditorUtility.SetDirty(pc);
            }
            AssetDatabase.SaveAssets();
            Debug.Log("[006A] Saved Boot and garden with "+motor.meadow.GetComponentsInChildren<PracticeTarget>().Length+" stable targets");
        }
    }
}
