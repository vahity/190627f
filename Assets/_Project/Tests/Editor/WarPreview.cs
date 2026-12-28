using System.Collections;
using System.IO;
using System.Linq;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using UnityEditor;
using Titan.Awakening;
using Object=UnityEngine.Object;

namespace Titan.Editor
{
    // One unsaved, monoscopic Editor witness. Never redirect the XR camera.
    internal static class WarPreview
    {
        public static IEnumerator Run()
        {
            for(int i=0;i<5;i++)yield return null;
            var field=Object.FindAnyObjectByType<BattleField>();
            var boss=field.king;
            var wake=field.Motor.wake;
            var player=wake.head;
            var m=field.Motor;
            var input=(OpenXRHands)m.monitor.left.source;
            var left=new BootSmoke.Hand {pos=new Vector3(-.2f,-.79f,.38f)};
            var right=new BootSmoke.Hand {pos=new Vector3(.25f,-.22f,.33f)};
            input.synthetic=(data,r)=>(r?right:left).Feed(data,r);
            wake.BeginPreview();
            while(!field.Live)yield return null;
            var voice=boss.audioDirector;
            var empty=System.Enum.GetValues(typeof(MehrDialogue.Cue)).Cast<MehrDialogue.Cue>()
                .All(c=>voice.CombatDialogues.Get(c)?.Length==0);
            Debug.Log($"[008] Saved scene targets {field.targets.Length}, empty dialogue banks={empty}, {voice.minimumSeconds}-{voice.maximumSeconds}s");
            for(int i=0;i<8;i++)yield return null;
            var start=m.origin.transform.position;
            for(int i=0;i<6;i++){left.pos.x+=.021f;yield return null;}
            float observeUntil=Time.unscaledTime+m.settings.dashTime+.08f;
            while(Time.unscaledTime<observeUntil)yield return null;
            Debug.Log($"[008] Dash window travel {(m.origin.transform.position-start).magnitude:F2} cue={m.Accepted} rejected={m.Rejected}");
            right.fist=true;
            for(int i=0;i<6;i++)yield return null;
            bool charged=m.Throw.Charged;
            for(int i=0;i<6;i++){right.pos.z+=.028f;yield return null;}
            right.fist=false;
            for(int i=0;i<4;i++)yield return null;
            Debug.Log($"[008] Synthetic dash travel {(m.origin.transform.position-start).magnitude:F2}, charged={charged}, shots={field.flight.Shots}, left armed={m.Pilot.Armed}");
            boss.EditorSummon();
            var a=field.targets.Single(t=>t.stableId=="stone-01");
            var b=field.targets.Single(t=>t.stableId=="stone-05");
            foreach(var rock in new[]{a,b})
            {
                var bounds=rock.surface.bounds;
                field.flight.Launch(bounds.center+Vector3.up*(bounds.extents.y+2),Vector3.down);
            }
            Debug.Log($"[008] speed {field.flight.Get((field.flight.Shots-1)%EmberFlight.Capacity).velocity.magnitude} VFX={field.effects.explosions.Length}");
            while(boss.State!=StoneKing.Phase.Roar)yield return null;
            Debug.Log($"[008] F10 handler reached Roar, eye={player.transform.position}, base={boss.rig.position}, rock blows={a.bay.Blows}/{b.bay.Blows}, projectile hits={field.flight.Hits}");
            float t=Time.time;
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
                    File.WriteAllBytes("Logs/TITAN-008/"+name+".png",copy.EncodeToPNG());
                    Debug.Log($"[008] {name} {output.width}x{output.height} from {position}, {boss.State}");
                }
                finally{RenderTexture.active=old; Object.Destroy(copy);}
            }
            try
            {
                while(Time.time-t<1.17f || ShaderUtil.anythingCompiling)yield return null;
                Capture("emergence",player.transform.position,boss.rig.position+Vector3.up*15,46);
                var from=player.transform.position;
                var point=boss.torso.TransformPoint(new Vector3(1,8,-3));
                field.flight.Launch(from,(point-from).normalized);
                float end=Time.time+1.4f;
                while(boss.Wounds==0 && Time.time<end)yield return null;
                end=Time.time+.135f;
                while(Time.time<end)yield return null;
                Capture("impact",boss.rig.TransformPoint(new Vector3(12,9,-30)),boss.rig.position+Vector3.up*20,49);
                Debug.Log($"[008] Impact wounds={boss.Wounds}, VFX bursts={field.effects.Plays}, driver={boss.motion.Active}, samples={boss.motion.Samples}");
            }
            finally
            {
                view.targetTexture=null; output.Release(); Object.Destroy(output); Object.Destroy(view.gameObject);
            }
            while(boss.State!=StoneKing.Phase.Strike)yield return null;
            Debug.Log("[008] Committed "+boss.Attack);
            while(boss.State!=StoneKing.Phase.Recover)yield return null;
            var last=boss.rig.position;
            while(boss.State!=StoneKing.Phase.Stride || Vector3.Distance(last,boss.rig.position)<1)yield return null;
            Debug.Log($"[008] Re-engaged driver={boss.motion.Active}, samples={boss.motion.Samples}, battle={voice.BattlePlaying}, contacts={field.effects.Plays}, displacement={Vector3.Distance(last,boss.rig.position):F2}");
            input.synthetic=null;
        }
    }
}
