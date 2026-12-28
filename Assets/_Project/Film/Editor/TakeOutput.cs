#if UNITY_EDITOR
using System;
using System.IO;
using System.Linq;
using UnityEngine;
using UnityEditor.Recorder;
using UnityEditor.Recorder.Input;
using UnityEngine.Rendering;
using Unity.Collections;
using Object=UnityEngine.Object;

namespace Titan.Film.Editor
{
    internal sealed class TakeOutput : IDisposable
    {
        readonly DawnTake take;
        readonly bool sample,verify,exr,record;
        readonly string dir;
        RenderTexture target;
        Texture2D buffer;
        RecorderController recorder;
        RecorderControllerSettings settings;
        bool audio,started,breach,combat,loggedMix,loggedFinal;
        int frames,firstFrame;
        int lastAudio=-1;
        double dsp;
        long samples;
        float maxWave;
        public bool Done=>sample && started && Time.frameCount-firstFrame>=150;
        public static string Reserve(string label,long guard)
        {
            string root=Path.GetFullPath("Captures/TITAN-010");
            if(new DriveInfo(Path.GetPathRoot(root)).AvailableFreeSpace<guard)
                throw new IOException("Insufficient capture space. Required GB "+guard/1000000000L);
            foreach(string path in new[]{Path.GetFullPath("Captures"),root})
                if(Directory.Exists(path) && (File.GetAttributes(path)&FileAttributes.ReparsePoint)!=0)
                    throw new IOException("Redirected capture path");
            var dir=Path.Combine(root,label+"-"+DateTime.Now.ToString("yyyyMMdd-HHmmss")+"-"+Guid.NewGuid().ToString("N").Substring(0,8));
            if(Directory.Exists(dir))throw new IOException(dir);
            Directory.CreateDirectory(dir);Debug.Log("[010] Output "+dir);
            return dir;
        }
        public TakeOutput(DawnTake owner,string mode,string path)
        {
            take=owner;dir=path;sample=mode=="sample";verify=mode=="check";
            record=mode=="full" || sample;exr=record && take.look.linearEXR;
        }
        public void Prepare()
        {
            if(!record && !verify)return;
            int w=verify?960:sample?1920:3840;
            target=new RenderTexture(w,w*9/16,24,exr?RenderTextureFormat.ARGBHalf:RenderTextureFormat.ARGB32,
                exr?RenderTextureReadWrite.Linear:RenderTextureReadWrite.sRGB);
            target.antiAliasing=take.look.msaaFallback?4:1;target.useDynamicScale=false;
            if(!target.Create())throw new IOException("Film target unavailable");
            take.lens.targetTexture=target;take.lens.aspect=16f/9;
            if(exr || verify)
            {
                buffer=new Texture2D(w,w*9/16,exr?TextureFormat.RGBAHalf:TextureFormat.RGB24,false,exr);
                RenderPipelineManager.endCameraRendering+=Read;
            }
            if(exr && take.look.grade.profile.TryGet<UnityEngine.Rendering.Universal.Tonemapping>(out var tone))tone.active=false;
        }
        void Read(ScriptableRenderContext context,Camera camera)
        {
            if(!started || camera!=take.lens || !target)return;
            bool first=verify && !breach && take.field.kia.Elapsed>=4.76f;
            bool second=verify && !combat && take.Hits>=3 && take.Seconds-take.LastHit<.135f;
            if(verify && !first && !second || sample && frames>=150)return;
            string file=verify?(first?"breach.png":"combat.png"):"ATA_"+frames.ToString("D4")+".exr";
            var old=RenderTexture.active;
            try
            {
                RenderTexture.active=target;
                buffer.ReadPixels(new Rect(0,0,target.width,target.height),0,0,false);buffer.Apply(false);
                var bytes=exr?buffer.EncodeToEXR(Texture2D.EXRFlags.CompressZIP):buffer.EncodeToPNG();
                using(var fs=new FileStream(Path.Combine(dir,file),FileMode.CreateNew,FileAccess.Write))fs.Write(bytes,0,bytes.Length);
                if(verify)Debug.Log($"[010] {file} {take.Seconds:F2}s depth flags={camera.depthTextureMode}");
                breach|=first;combat|=second;frames++;
            }
            catch(Exception e){take.Fail(e.Message);}
            finally{RenderTexture.active=old;}
        }
        public void Start()
        {
            if(sample || verify)
            {
                AudioRenderer.Start();audio=true;dsp=AudioSettings.dspTime;
            }
            if(!sample)StartRecorders();
        }
        void StartRecorders()
        {
            started=true;firstFrame=Time.frameCount;
            if(!record)return;
            if(audio){AudioRenderer.Stop();audio=false;}
            if(AudioSettings.speakerMode!=AudioSpeakerMode.Stereo)throw new InvalidOperationException("Film requires stereo game audio");
            settings=ScriptableObject.CreateInstance<RecorderControllerSettings>();
            settings.SetRecordModeToManual();
            settings.FrameRatePlayback=FrameRatePlayback.Constant;settings.FrameRate=30;
            settings.CapFrameRate=false;settings.ExitPlayMode=false;
            if(!exr)
            {
                var png=ScriptableObject.CreateInstance<ImageRecorderSettings>();
                png.name="Dawnfall PNG";png.Enabled=true;
                png.OutputFormat=ImageRecorderSettings.ImageRecorderOutputFormat.PNG;
                png.imageInputSettings=new RenderTextureInputSettings{RenderTexture=target,FlipFinalOutput=false};
                png.OutputFile=Path.Combine(dir,"ATA_"+DefaultWildcard.Frame);
                settings.AddRecorderSettings(png);
            }
            var wav=ScriptableObject.CreateInstance<AudioRecorderSettings>();
            wav.name="Dawnfall stereo";wav.Enabled=true;wav.OutputFile=Path.Combine(dir,"ATA_mix");
            settings.AddRecorderSettings(wav);
            recorder=new RecorderController(settings);
            recorder.PrepareRecording();
            if(!recorder.StartRecording())throw new InvalidOperationException("Recorder failed to start");
            Debug.Log($"[010] Recorder {target.width}x{target.height} from {take.Seconds:F3}s");
        }
        public void Tick()
        {
            if(audio && lastAudio!=Time.frameCount)
            {
                lastAudio=Time.frameCount;
                int count=(int)AudioRenderer.GetSampleCountForCaptureFrame();
                if(count>0)
                {
                    using(var a=new NativeArray<float>(count*2,Allocator.Temp))
                    {
                        AudioRenderer.Render(a);samples+=count;
                        for(int i=0;i<a.Length;i+=4)maxWave=Mathf.Max(maxWave,Mathf.Abs(a[i]));
                    }
                }
                if(verify)
                {
                    var music=take.King.audioDirector;
                    if(!loggedMix && take.field.kia.Elapsed>music.crossfadeAt+.45f)
                    {
                        loggedMix=true;
                        var s=music.GetComponentsInChildren<AudioSource>().FirstOrDefault(v=>v.clip==music.BattleLoop);
                        Debug.Log($"[010] segue {take.Seconds:F3} playing={music.BattlePlaying} loop samples={(s?s.timeSamples:-1)} audio={samples/(double)AudioSettings.outputSampleRate:F3}s DSP={AudioSettings.dspTime-dsp:F3}");
                    }
                    if(!take.BossDead)maxWave=0;
                    if(!loggedFinal && take.DeathTime>0 && take.Seconds-take.DeathTime>.25f)
                    {
                        loggedFinal=true;Debug.Log($"[010] impact at {take.LastHit:F3} time={take.Seconds:F3} audio={samples/(double)AudioSettings.outputSampleRate:F3}s peak={maxWave:F3}");
                    }
                }
            }
            if(sample && !started && (take.look.combatSample?take.Hits>0:take.field.kia.Elapsed>=.91f))StartRecorders();
            if(record && started && !Done && !recorder.IsRecording())throw new IOException("Recorder interrupted");
            if(record && Time.frameCount%30==0 && new DriveInfo(Path.GetPathRoot(dir)).AvailableFreeSpace<4000000000L)
                throw new IOException("Capture stopped before disk exhaustion");
        }
        public void Dispose()
        {
            RenderPipelineManager.endCameraRendering-=Read;
            try
            {
                if(audio){audio=false;AudioRenderer.Stop();}
                if(recorder!=null)recorder.StopRecording();
            }
            finally
            {
                if(take && take.lens)take.lens.targetTexture=null;
                if(target){target.Release();Object.Destroy(target);}
                if(buffer)Object.Destroy(buffer);
                if(settings)Object.Destroy(settings);
            }
        }
    }
}
#endif
