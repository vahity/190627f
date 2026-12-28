using UnityEngine;

namespace Titan.Awakening
{
    [DefaultExecutionOrder(-32)]
    public sealed class KiaBreach : MonoBehaviour
    {
        public BattleField field;
        public Transform frontage;
        public KiaModule[] modules;
        public Light fissure;
        public float trigger=35,transition=5;
        public Color key=new Color(.64f,.58f,1),haze=new Color(.29f,.22f,.53f);
        public Vector3 Garage=>frontage.position;
        public bool Started {get;private set;}
        public float Elapsed {get;private set;}
        public bool Ended=>field.king.duel.Ended;
        Vector3 last;
        bool sampled,queued,restartReady;
        float wait;
        Color initialKey,initialFog,sky,equator,earth;
        float brightness,fog,reflection,shadow;
        Quaternion orientation;
        Light sun;
        static readonly int Twilight=Shader.PropertyToID("_AtaTwilight");
        static readonly int Surge=Shader.PropertyToID("_AtaSign");
        void Awake()
        {
            sun=RenderSettings.sun;
            initialKey=sun.color;orientation=sun.transform.rotation;
            brightness=sun.intensity;shadow=sun.shadowStrength;
            initialFog=RenderSettings.fogColor;fog=RenderSettings.fogDensity;
            reflection=RenderSettings.reflectionIntensity;
            sky=RenderSettings.ambientSkyColor;earth=RenderSettings.ambientGroundColor;
            equator=RenderSettings.ambientEquatorColor;
        }
        public bool Approach(Vector3 p,bool airborne)
        {
            var a=p-Garage;a.y=0;
            if(sampled)
            {
                var step=a-last;
                float u=Mathf.Clamp01(-Vector3.Dot(last,step)/Mathf.Max(.000001f,step.sqrMagnitude));
                queued|=(last+step*u).sqrMagnitude<=trigger*trigger;
            }
            else queued=a.sqrMagnitude<=trigger*trigger;
            sampled=true;last=a;
            return !Started && queued && !airborne;
        }
        public bool Begin()
        {
            if(Started)return false;
            Started=true;Elapsed=0;
            return true;
        }
        public void Restore()
        {
            foreach(var m in modules)m.Restore();
            Started=sampled=queued=restartReady=false;Elapsed=wait=0;
            LightScene(0);
        }
        void LightScene(float t)
        {
            Shader.SetGlobalFloat(Twilight,t);
            Shader.SetGlobalFloat(Surge,Elapsed>1.17f && Elapsed<2.6f?.55f+.34f*Mathf.Cos(9*Elapsed):1);
            sun.color=Color.Lerp(initialKey,key,t);
            sun.intensity=Mathf.Lerp(brightness,1.55f,t);
            sun.shadowStrength=Mathf.Lerp(shadow,.78f,t);
            sun.transform.rotation=Quaternion.Slerp(orientation,Quaternion.LookRotation(new Vector3(-.72f,-.58f,.39f)),t);
            RenderSettings.fogColor=Color.Lerp(initialFog,haze,t);
            RenderSettings.fogDensity=Mathf.Lerp(fog,.008f,t);
            RenderSettings.ambientSkyColor=Color.Lerp(sky,new Color(.39f,.39f,.72f),t);
            RenderSettings.ambientEquatorColor=Color.Lerp(equator,haze,t);
            RenderSettings.ambientGroundColor=Color.Lerp(earth,new Color(.16f,.095f,.19f),t);
            RenderSettings.reflectionIntensity=Mathf.Lerp(reflection,.62f,t);
            if(!fissure)return;
            fissure.enabled=Elapsed>1.54f && Elapsed<8;
            Shader.SetGlobalFloat("_AtaCrack",Mathf.Clamp01((Elapsed-1.42f)*4)*Mathf.Clamp01((8-Elapsed)/2));
            fissure.intensity=8*Mathf.SmoothStep(0,1,(Elapsed-1.54f)/.72f)*Mathf.SmoothStep(0,1,(8-Elapsed)/3);
        }
        void OnDisable(){if(sun){float resume=Elapsed;Elapsed=0;LightScene(0);Elapsed=resume;if(fissure)fissure.enabled=false;Shader.SetGlobalFloat(Surge,1);}}
        void OnEnable(){if(sun && Started)LightScene(Mathf.SmoothStep(0,1,(Elapsed-1.44f)/transition));}
        void Update()
        {
            if(!field.Live || !Started)return;
            float before=Elapsed;Elapsed+=Mathf.Min(.06f,Time.deltaTime);
            if(before<Mathf.Max(8.2f,transition+1.6f))
            {
                LightScene(Mathf.SmoothStep(0,1,(Elapsed-1.44f)/transition));
                foreach(var m in modules)
                    if(!m.Broken && m.delay>=0 && Elapsed>=m.delay)m.Fracture(Garage+Vector3.forward*3);
            }
            if(!Ended)return;
            wait+=Time.deltaTime;
            var hand=field.Motor.Right;
            if(wait<1 || !FlightMotor.Fresh(hand,Time.frameCount,Time.realtimeSinceStartupAsDouble)){restartReady=false;return;}
            if(hand.open && !hand.pinching)restartReady=true;
            if(restartReady && field.Motor.monitor.right.FreePinch)
            {
                restartReady=false;field.Motor.Tutorial(false);
            }
        }
    }
}
