#if UNITY_EDITOR
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using Titan.Awakening;

namespace Titan.Film
{
    [DefaultExecutionOrder(-500)]
    public sealed class FilmLook : MonoBehaviour
    {
        public UniversalRenderPipelineAsset pipeline;
        public Volume grade;
        public ReflectionProbe[] reflections;
        public Light backlight;
        public bool msaaFallback;
        public bool linearEXR;
        public bool combatSample;
        public bool Verify=>System.Array.IndexOf(System.Environment.GetCommandLineArgs(),"-titan010")>=0;
        RenderPipelineAsset previous;
        UniversalRenderPipelineAsset live;
        DepthOfField focus;
        DawnTake take;
        bool night;
        Random.State rng;
        float oldScale,oldFixed,oldDelta,oldVolume;
        bool oldPause;
        int sync,interval;
        bool lightweight;
        void Awake()
        {
            take=GetComponent<DawnTake>();
            previous=QualitySettings.renderPipeline;
            rng=Random.state;Random.InitState(109);
            oldScale=Time.timeScale;oldFixed=Time.fixedDeltaTime;oldDelta=Time.captureDeltaTime;
            oldVolume=AudioListener.volume;oldPause=AudioListener.pause;sync=QualitySettings.vSyncCount;
            Time.timeScale=1;Time.fixedDeltaTime=1f/60;Time.captureFramerate=30;
            AudioListener.volume=1;AudioListener.pause=false;QualitySettings.vSyncCount=0;
            live=Instantiate(pipeline);
            interval=OnDemandRendering.renderFrameInterval;lightweight=Verify;
            OnDemandRendering.renderFrameInterval=1;
            if(lightweight)live.mainLightShadowmapResolution=1024;
            live.msaaSampleCount=msaaFallback?4:1;
            QualitySettings.renderPipeline=live;
            var data=take.lens.GetUniversalAdditionalCameraData();
            data.antialiasing=msaaFallback?AntialiasingMode.None:AntialiasingMode.TemporalAntiAliasing;
            take.lens.allowMSAA=msaaFallback;
            data.taaSettings.quality=TemporalAAQuality.High;
            grade.profile.TryGet(out focus);
        }
        public void Warm(DawnTake owner)
        {
            foreach(var r in reflections)r.RenderProbe();
            foreach(var particles in owner.field.GetComponentsInChildren<ParticleSystem>(true))
            {
                if(particles.isPlaying)particles.Stop(true,ParticleSystemStopBehavior.StopEmittingAndClear);
                particles.useAutoRandomSeed=false;
                particles.randomSeed=(uint)Random.Range(1,10000000);
            }
        }
        public void Begin()
        {
            take.lens.GetUniversalAdditionalCameraData().resetHistory=true;
            Shader.SetGlobalFloat("_AtaSign",1);
        }
        public void Focus(bool insert,bool grass)
        {
            if(!focus)return;
            focus.active=insert || grass;
            focus.gaussianStart.value=insert?2:6;
            focus.gaussianEnd.value=insert?18:32;
        }
        void LateUpdate()
        {
            float t=take.field.kia.Elapsed;
            if(lightweight && take.Running)
                OnDemandRendering.renderFrameInterval=(t>4.35f && t<5.05f || take.Hits==2 || take.Seconds-take.LastHit<.25f)?1:6;
            if(t>6.5f && !night){night=true;foreach(var r in reflections)r.RenderProbe();}
            backlight.color=Color.Lerp(new Color(1,.66f,.32f),new Color(.31f,.70f,1),Mathf.SmoothStep(0,1,t/6));
            var pos=take.actor.Palm;
            float energy=take.field.Motor.Throw.Charged?1+take.field.Motor.Throw.Power*2.7f:0;
            var flight=take.field.flight;
            for(int i=0;i<EmberFlight.Capacity;i++)
            {
                var bolt=flight.Get(i);
                if(bolt.life<=0)continue;
                pos=bolt.point;energy=7+bolt.charge*10;
            }
            Shader.SetGlobalVector("_FilmFlame",new Vector4(pos.x,pos.y,pos.z,energy));
        }
        void OnDestroy()
        {
            QualitySettings.renderPipeline=previous;QualitySettings.vSyncCount=sync;
            OnDemandRendering.renderFrameInterval=interval;
            Time.captureDeltaTime=oldDelta;Time.timeScale=oldScale;Time.fixedDeltaTime=oldFixed;
            AudioListener.volume=oldVolume;AudioListener.pause=oldPause;
            Random.state=rng;Shader.SetGlobalVector("_FilmFlame",Vector4.zero);
            if(live)Destroy(live);
        }
    }
}
#endif
