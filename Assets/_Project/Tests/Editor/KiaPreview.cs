using System.Collections;
using System.IO;
using System.Linq;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using UnityEditor;
using Titan.Awakening;
using Object=UnityEngine.Object;
using Phase=Titan.Awakening.StoneKing.Phase;

namespace Titan.Editor
{
    // One unsaved accelerated journey. Read the completed pose from the editor tick after player updates.
    [Unity.Scripting.LifecycleManagement.AutoStaticsCleanup]
    internal static partial class KiaPreview
    {
        static StoneKing subject;
        static string previous;
        static Quaternion rotation;
        static Vector3 wrist,source;
        static float angle,travel,driverTravel;
        static int frames;
        public static void Trace()
        {
            if(!subject || !subject.rig.gameObject.activeInHierarchy)return;
            var b=subject;
            var key=b.State+" / "+b.motion.Active;
            var hand=b.rig.InverseTransformPoint(b.hands[0].position);
            var bone=b.arms[0].localRotation;
            var raw=b.motion.tracks[4].localPosition;
            if(key!=previous)
            {
                if(frames>1)Debug.Log($"[009] final {previous} frames={frames} arm arc={angle:F1}deg wrist path={travel:F2}m source delta={driverTravel:F3}");
                Debug.Log($"[009] {key} {b.Attack} at {b.field.kia.Elapsed:F2} HP={b.duel.Boss}/{b.duel.Player}");
                angle=travel=driverTravel=0;frames=0;previous=key;
            }
            else
            {
                angle+=Quaternion.Angle(rotation,bone);travel+=Vector3.Distance(wrist,hand);
                driverTravel+=Vector3.Distance(source,raw);
            }
            wrist=hand;rotation=bone;source=raw;frames++;
        }
        static void Inputs(FlightMotor m)
        {
            var pilot=new HoverPilot(m.settings);
            var h=new HandFrame {tracked=true,valid=true,curlValid=true,open=true,fingers=4,
                outward=Quaternion.Euler(0,0,-6)*Vector3.down,localPalm=new Vector3(-.2f,.96f,.32f)};
            Vector3 integrated=default;
            for(int j=0;j<68;j++)
            {
                h.sampleTime=1+j/90d;
                if(j>=16 && j<23)h.localPalm.x+=.021f;
                integrated+=pilot.Tick(h,true,true,false,Vector3.forward,1f/90);
                if(j==15)Debug.Log($"[009] roll={pilot.RawRoll:F1} bias={pilot.Bias:F1} neutral strafe={pilot.Strafe:F3} armed={pilot.Armed}");
            }
            Physics.SyncTransforms();
            var clear=new Vector3(-2.5f,.5f,32);var wall=new Vector3(0,.64f,74);
            var free=m.Slide(clear,clear+Vector3.up,integrated);
            var stop=m.Slide(wall,wall+Vector3.up,Vector3.forward*integrated.magnitude);
            Debug.Log($"[009] dash integrated={integrated.magnitude:F3} free={free.magnitude:F3} wall={stop.magnitude:F3}");
            foreach(int hold in new[]{0,90,180})
            {
                var g=new ThrowGesture();bool fired=false;
                for(int j=0;j<hold+7;j++)
                {
                    h.open=j==0 || j==hold+6;h.curledFingers=h.open?0:4;h.sampleTime=3+j/90d;
                    h.localPalm.z=.38f+.024f*Mathf.Max(0,j-hold-1);
                    fired|=g.Read(h,true,Quaternion.identity,m.settings);
                }
                Debug.Log($"[009] hold {hold/90}s punch={fired} power={g.ReleasedPower:F3}");
            }
        }
        public static IEnumerator Run()
        {
            for(int i=0;i<5;i++)yield return null;
            var field=Object.FindAnyObjectByType<BattleField>();
            var boss=subject=field.king;
            var m=field.Motor;var site=field.kia;var player=m.wake.head;
            var hp=boss.duel;
            var input=(OpenXRHands)m.monitor.left.source;
            var left=new BootSmoke.Hand {pos=new Vector3(-.2f,-.79f,.38f)};
            var right=new BootSmoke.Hand {pos=new Vector3(.25f,-.22f,.33f)};
            input.synthetic=(data,r)=>(r?right:left).Feed(data,r);
            m.wake.BeginPreview();
            while(!field.Live)yield return null;
            m.Tutorial(true);
            Inputs(m);
            var hud=site.GetComponent<AtaHud>();
            var origin=m.origin.transform;
            origin.position=new Vector3(-4,0,41);
            var view=new GameObject("Mehr inspection only").AddComponent<Camera>();
            view.CopyFrom(player);
            view.enabled=false;
            var data=view.gameObject.AddComponent<UniversalAdditionalCameraData>();
            var settings=player.GetComponent<UniversalAdditionalCameraData>();
            if(settings)EditorUtility.CopySerialized(settings,data);
            data.allowXRRendering=false;
            view.stereoTargetEye=StereoTargetEyeMask.None;
            view.usePhysicalProperties=false;
            view.rect=new Rect(0,0,1,1);
            var output=new RenderTexture(1600,900,24,RenderTextureFormat.ARGB32);
            output.Create();
            view.targetTexture=output; view.aspect=1600f/900;
            void Capture(string name,Vector3 position,Vector3 focus,float fov)
            {
                var old=RenderTexture.active;
                var copy=new Texture2D(1600,900,TextureFormat.RGB24,false);
                try
                {
                    view.transform.SetPositionAndRotation(position,Quaternion.LookRotation(focus-position));
                    view.fieldOfView=fov;
                    view.ResetWorldToCameraMatrix(); view.ResetProjectionMatrix(); view.ResetCullingMatrix();
                    view.Render();
                    RenderTexture.active=output;
                    copy.ReadPixels(new Rect(0,0,1600,900),0,0,false);
                    copy.Apply(false);
                    File.WriteAllBytes("Logs/TITAN-009/"+name+".png",copy.EncodeToPNG());
                    Debug.Log($"[009] {name} {output.width}x{output.height} from {position}, {boss.State}");
                }
                finally{RenderTexture.active=old; Object.Destroy(copy);}
            }

            try
            {
                Time.timeScale=2.8f;
                for(int i=0;i<14 || ShaderUtil.anythingCompiling && i<96;i++)yield return null;
                Capture("Kia",player.transform.position,new Vector3(-6.6f,5.25f,78),25.5f);
                origin.position=new Vector3(0,0,44);
                yield return null;
                view.transform.SetPositionAndRotation(player.transform.position,Quaternion.LookRotation(new Vector3(0,14.4f,78)-player.transform.position));
                hud.observer=view.transform;
                while(site.Elapsed<4.96f)yield return null;
                Capture("ATA",player.transform.position,new Vector3(0,14.4f,78),58);
                Debug.Log($"[009] broken {site.modules.Count(a=>a.Broken)} intact {site.modules.Count(a=>!a.Broken)} disabled={site.modules.All(a=>a.Broken!=a.solid.enabled)}");
                while(boss.State!=Phase.Roar)yield return null;
                var torso=boss.torso.GetComponent<Collider>();
                if(!torso)torso=boss.rig.GetComponentsInChildren<Collider>().OrderByDescending(c=>c.bounds.size.sqrMagnitude).First();
                foreach(float charge in new[]{0f,1f})
                {
                    var p=torso.bounds.center;
                    int before=hp.Boss;
                    field.flight.Launch(p-Vector3.forward*16,Vector3.forward,charge);
                    float until=site.Elapsed+.66f;
                    while(site.Elapsed<until)yield return null;
                    Debug.Log($"[009] bolt {charge} delta={before-hp.Boss} speed={field.flight.Get(field.flight.Shots-1).velocity.magnitude} hits={field.flight.Hits}");
                }
                void Burst(int goal)
                {
                    for(int j=0;j<32 && hp.Boss>goal;j++)
                        boss.Chip(new EmberHit(torso.bounds.center,Vector3.back,torso,Vector3.forward,2.1f,3,Substance.Armor,1));
                }
                while(boss.State!=Phase.Recover && site.Elapsed<23)yield return null;
                Debug.Log($"[009] first recovery {boss.Attack} HP={hp.Boss}/{hp.Player} music={boss.audioDirector.BattlePlaying}");
                foreach(int goal in new[]{1050,525})
                {
                    Burst(goal);
                    float until=site.Elapsed+15;
                    while(boss.State!=Phase.Fallen && site.Elapsed<until)yield return null;
                    while(boss.State==Phase.Fallen && site.Elapsed<until)yield return null;
                    Debug.Log($"[009] threshold {goal} HP={hp.Boss} state after pause={boss.State} time={site.Elapsed:F2}");
                }
                Burst(0);
                float end=site.Elapsed+5.65f;
                while(site.Elapsed<end)yield return null;
                Debug.Log($"[009] defeat HP={hp.Boss} {boss.State} age={boss.PhaseAge:F2} mask={boss.motion.Mask:X} samples={boss.motion.Samples} arm arc={angle:F2} wrist={travel:F2}");
                m.Tutorial(false);
                for(int j=0;j<8;j++)yield return null;
                Debug.Log($"[009] reset HP={hp.Boss}/{hp.Player} {boss.State} started={site.Started} tiles={site.modules.All(a=>!a.Broken && a.solid.enabled && a.intact.enabled && a.pieces.All(p=>!p.gameObject.activeSelf))} eye={player.transform.position} twilight={Shader.GetGlobalFloat("_AtaTwilight")}");
            }
            finally
            {
                subject=null;hud.observer=null;input.synthetic=null;Time.timeScale=1;
                view.targetTexture=null;output.Release();Object.Destroy(output);Object.Destroy(view.gameObject);
            }
        }
    }
}
