using System;
using System.IO;
using System.Linq;
using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem.XR;
using UnityEngine.Rendering.Universal;
using UnityEditor;
using Titan.Awakening;
using Object=UnityEngine.Object;

namespace Titan.Editor
{
    // One isolated Play Mode session. The witness camera is never part of saved Boot.
    internal static class BattlePreview
    {
        public static IEnumerator Run()
        {
            for(int i=0;i<5;i++) yield return null;
            var field=Object.FindAnyObjectByType<BattleField>();
            var motor=field.Motor;
            var flight=field.flight;
            var head=motor.wake.head;
            head.GetComponent<TrackedPoseDriver>().enabled=false;
            motor.wake.BeginPreview();
            while(!motor.wake.Open || ShaderUtil.anythingCompiling) yield return null;
            motor.Tutorial(true);
            var view=new GameObject("Editor witness").AddComponent<Camera>();
            view.CopyFrom(head);
            view.gameObject.AddComponent<UniversalAdditionalCameraData>();
            view.stereoTargetEye=StereoTargetEyeMask.None;
            // Keep the witness output independent of a collapsed Game View in the user's layout.
            var output=new RenderTexture(1600,900,24,RenderTextureFormat.ARGB32);
            view.targetTexture=output;
            view.aspect=1600f/900;
            void SaveFrame(string path)
            {
                var old=RenderTexture.active;
                var copy=new Texture2D(output.width,output.height,TextureFormat.RGB24,false);
                try
                {
                    RenderTexture.active=output;
                    copy.ReadPixels(new Rect(0,0,output.width,output.height),0,0,false);
                    copy.Apply(false);
                    File.WriteAllBytes(path,copy.EncodeToPNG());
                }
                finally { RenderTexture.active=old; Object.Destroy(copy); }
            }
            head.enabled=false;
            view.enabled=true;
            view.transform.position=new Vector3(1,2.4f,0);
            view.transform.LookAt(new Vector3(0,0,10));
            for(int i=0;i<12;i++) yield return null;
            var start=DateTime.UtcNow;
            var rock=flight.practice;
            var origin=new Vector3(.3f,1.3f,.6f);
            flight.Launch(origin,(rock.bounds.center-origin).normalized);
            double until=Time.timeAsDouble+1.6;
            while(rock.gameObject.activeInHierarchy && Time.timeAsDouble<until) yield return null;
            bool shattered=!rock.gameObject.activeInHierarchy;
            yield return null;
            Debug.Log("[006B] Rock shattered="+shattered+" debris="+field.fx.Active);
            var bay=field.targets.Single(t=>t.stableId=="shafaq-48").bay;
            var center=bay.solid.bounds.center;
            var from=new Vector3(center.x,1.45f,10);
            var dir=Vector3.forward;
            RaycastHit chosen=default;
            bool found=false;
            foreach(float y in new[]{.02f,.8f,-.5f,6f,7.8f,-2f})
            {
                var ray=new Ray(from,(new Vector3(center.x,y,center.z)-from).normalized);
                if(!bay.solid.Raycast(ray,out chosen,60)) continue;
                dir=ray.direction; found=true; break;
            }
            Debug.Log("[006B] Intact bay ray="+found+" point="+chosen.point+" layer="+bay.solid.gameObject.layer);
            view.transform.position=new Vector3(center.x-4.1f,3.8f,19.5f);
            view.fieldOfView=54;
            view.transform.LookAt(found?chosen.point:center);
            flight.Launch(from,dir);
            until=Time.timeAsDouble+3.46;
            while(bay.Blows==0 && Time.timeAsDouble<until) yield return null;
            until=Time.timeAsDouble+.31;
            while(Time.timeAsDouble<until) yield return null;
            string breach=Path.GetFullPath("Logs/TITAN-006B/breach.png");
            string rage=Path.GetFullPath("Logs/TITAN-006B/roar.png");
            SaveFrame(breach);
            for(int j=0;j<12;j++) yield return null;
            int shot=flight.Shots%EmberFlight.Capacity;
            flight.Launch(from,dir);
            until=Time.timeAsDouble+4.5;
            while(flight.Get(shot).life>0 && flight.Get(shot).point.z<=bay.solid.bounds.max.z+.3f && Time.timeAsDouble<until)
                yield return null;
            bool passed=found && bay.Blows==1 && flight.Get(shot).point.z>bay.solid.bounds.max.z
                && flight.Get(shot).life>0 && !bay.solid.Raycast(new Ray(from,dir),out _,60);
            Debug.Log("[006B] Local breach="+bay.Blows+" second shot through="+passed+" z="+flight.Get(shot).point.z);
            field.king.Summon();
            while(field.king.State!=StoneKing.Phase.Roar) yield return null;
            until=Time.timeAsDouble+1.38;
            view.fieldOfView=39;
            while(Time.timeAsDouble<until)
            {
                var anchor=field.king.head.position;
                view.transform.position=anchor+new Vector3(2.93f,-2.36f,-11.72f);
                view.transform.LookAt(anchor+new Vector3(0,2.08f,-1.59f));
                yield return null;
            }
            SaveFrame(rage);
            view.targetTexture=null; output.Release(); Object.Destroy(output);
            for(int i=0;i<22;i++) yield return null;
            bool fresh=File.GetLastWriteTimeUtc(breach)>=start && File.GetLastWriteTimeUtc(rage)>=start;
            var surface=field.fx.rock.shader;
            var stone=field.king.head.GetComponent<MeshRenderer>().sharedMaterial.shader;
            bool shaders=surface.isSupported && !ShaderUtil.ShaderHasError(surface) && stone.isSupported && !ShaderUtil.ShaderHasError(stone);
            Debug.Log("[006B] "+surface.name+" + "+stone.name+" shaders="+shaders+" phase="+field.king.State+" fresh="+fresh);
            if(!fresh || !shattered || !passed || !shaders) throw new InvalidOperationException("See [006B] observations");
        }
    }
}
