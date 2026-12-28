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
    internal static class MehrPreview
    {
        public static IEnumerator Run()
        {
            for(int i=0;i<5;i++)yield return null;
            var field=Object.FindAnyObjectByType<BattleField>();
            var boss=field.king;
            var wake=field.Motor.wake;
            var player=wake.head;
            wake.BeginPreview();
            while(!field.Live)yield return null;
            var voice=boss.audioDirector;
            var empty=System.Enum.GetValues(typeof(MehrDialogue.Cue)).Cast<MehrDialogue.Cue>()
                .All(c=>voice.CombatDialogues.Get(c)?.Length==0);
            Debug.Log($"[007] Saved scene targets {field.targets.Length}, empty dialogue banks={empty}, {voice.minimumSeconds}-{voice.maximumSeconds}s");
            boss.EditorSummon();
            var a=field.targets.Single(t=>t.stableId=="stone-01");
            var b=field.targets.Single(t=>t.stableId=="stone-05");
            foreach(var rock in new[]{a,b})
            {
                var bounds=rock.surface.bounds;
                field.flight.Launch(bounds.center+Vector3.up*(bounds.extents.y+2),Vector3.down);
            }
            while(boss.State!=StoneKing.Phase.Roar)yield return null;
            Debug.Log($"[007] F10 handler reached Roar, eye={player.transform.position}, base={boss.rig.position}, rock blows={a.bay.Blows}/{b.bay.Blows}, projectile hits={field.flight.Hits}");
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
                    File.WriteAllBytes("Logs/TITAN-007/"+name+".png",copy.EncodeToPNG());
                    Debug.Log($"[007] {name} {output.width}x{output.height} from {position}, {boss.State}");
                }
                finally{RenderTexture.active=old; Object.Destroy(copy);}
            }
            try
            {
                while(Time.time-t<1.17f || ShaderUtil.anythingCompiling)yield return null;
                Capture("emergence",player.transform.position,boss.rig.position+Vector3.up*15,46);
                while(Time.time-t<2.86f)yield return null;
                var focus=boss.head.TransformPoint(new Vector3(0,3,-1));
                Capture("face-inspection",focus+boss.head.TransformDirection(new Vector3(2.95f,.25f,-11.8f)),focus,37);
            }
            finally
            {
                view.targetTexture=null; output.Release(); Object.Destroy(output); Object.Destroy(view.gameObject);
            }
            while(boss.State!=StoneKing.Phase.Strike)yield return null;
            Debug.Log("[007] Committed "+boss.Attack);
            while(boss.State!=StoneKing.Phase.Recover)yield return null;
            var start=boss.rig.position;
            var skull=boss.head.GetComponent<BoxCollider>();
            var front=-boss.head.forward;
            var from=skull.bounds.center+front*6;
            field.flight.Launch(from,-front);
            while(boss.State!=StoneKing.Phase.Stride || Vector3.Distance(start,boss.rig.position)<1)yield return null;
            Debug.Log($"[007] Recovery to re-engagement, wounds={boss.Wounds}, displacement={Vector3.Distance(start,boss.rig.position):F2}, score sources playing={voice.GetComponentsInChildren<AudioSource>().Count(x=>x.loop && x.isPlaying)}");
        }
    }
}
