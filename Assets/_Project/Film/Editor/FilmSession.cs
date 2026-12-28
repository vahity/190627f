using System;
using System.Linq;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using UnityEngine.XR.Management;
using Object=UnityEngine.Object;

namespace Titan.Film.Editor
{
    [InitializeOnLoad]
    internal static class FilmSession
    {
        const string Menu="Tools/TITAN/Film/",Key="TITAN010.Session";
        [Serializable] sealed class Snapshot
        {
            public string mode,dir,pipeline;
            public string[] paths;
            public bool[] loaded,active;
            public bool xr,paused,failed,entered;
            public float scale,step,capture,volume;
            public int sync,interval;
        }
        [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup] static Snapshot saved;
        [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup] static DawnTake take;
        [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup] static TakeOutput output;
        [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup] static int frame,warm;
        [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup] static bool stopping;
        static void Remember()=>SessionState.SetString(Key,JsonUtility.ToJson(saved));
        static FilmSession()
        {
            var json=SessionState.GetString(Key,"");
            if(json.Length>0)saved=JsonUtility.FromJson<Snapshot>(json);
            EditorApplication.playModeStateChanged+=Changed;
            AssemblyReloadEvents.beforeAssemblyReload+=Reload;
            EditorApplication.quitting+=Clear;
            if(saved!=null && saved.entered)EditorApplication.delayCall+=Recover;
        }
        [MenuItem(Menu+"Preview Take",false,10)]static void Preview()=>Begin("preview");
        [MenuItem(Menu+"Render 5s Sample",false,11)]static void Sample()=>Begin("sample");
        [MenuItem(Menu+"Render Full Take",false,12)]static void Full()=>Begin("full");
        [MenuItem(Menu+"Stop and Restore",false,30)]static void Stop()
        {
            if(saved==null)return;
            if(EditorApplication.isPlayingOrWillChangePlaymode)End(false);
            else Restore();
        }
        public static void Verify()=>Begin("check");
        static bool Film=>SceneManager.GetActiveScene().path==FilmInstall.ScenePath;
        static void Save(string mode)
        {
            var setup=EditorSceneManager.GetSceneManagerSetup();
            saved=new Snapshot{mode=mode,paths=setup.Select(s=>s.path).ToArray(),
                loaded=setup.Select(s=>s.isLoaded).ToArray(),active=setup.Select(s=>s.isActive).ToArray(),
                scale=Time.timeScale,step=Time.fixedDeltaTime,capture=Time.captureDeltaTime,
                volume=AudioListener.volume,paused=AudioListener.pause,sync=QualitySettings.vSyncCount,
                interval=OnDemandRendering.renderFrameInterval,pipeline=AssetDatabase.GetAssetPath(QualitySettings.renderPipeline),
                xr=XRGeneralSettings.Instance && XRGeneralSettings.Instance.InitManagerOnStart};
            Remember();
        }
        static void Guard()
        {
            if(XRGeneralSettings.Instance)XRGeneralSettings.Instance.InitManagerOnStart=false;
        }
        static void Begin(string mode)
        {
            if(saved!=null || EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isCompiling)
                throw new InvalidOperationException("Film session or compilation already in progress");
            if(!File.Exists(FilmInstall.ScenePath))throw new FileNotFoundException(FilmInstall.ScenePath);
            if(!Film && Enumerable.Range(0,SceneManager.sceneCount).Any(i=>SceneManager.GetSceneAt(i).isDirty || string.IsNullOrEmpty(SceneManager.GetSceneAt(i).path)))
                throw new InvalidOperationException("Save open scenes first so the film can restore every scene without losing edits.");
            Save(mode);
            try
            {
                if(!Film)EditorSceneManager.OpenScene(FilmInstall.ScenePath,OpenSceneMode.Single);
                var film=Object.FindAnyObjectByType<DawnTake>();
                if(!film || !film.pilot || film.pilot.binding!=film)throw new InvalidOperationException("Dawnfall bindings missing");
                if(mode!="preview")
                {
                    long bytes=mode=="check"?50000000L:mode=="sample"?7000000000L:film.look.linearEXR?246000000000L:96000000000L;
                    saved.dir=TakeOutput.Reserve(mode,bytes);Remember();
                }
                Guard();EditorApplication.EnterPlaymode();
            }
            catch{Restore();throw;}
        }
        static void Changed(PlayModeStateChange change)
        {
            if(change==PlayModeStateChange.ExitingEditMode && Film)
            {
                if(saved==null)Save("preview");
                Guard();return;
            }
            if(saved==null)return;
            if(change==PlayModeStateChange.EnteredPlayMode)
            {
                saved.entered=true;Remember();
                stopping=false;frame=-1;warm=0;
                try
                {
                    take=Object.FindAnyObjectByType<DawnTake>();
                    if(!take || !Film)throw new Exception("Dawnfall is not active");
                    output=new TakeOutput(take,saved.mode,saved.dir);
                    output.Prepare();
                    EditorApplication.update+=Tick;
                    Application.logMessageReceived+=Log;
                }
                catch(Exception e){Debug.LogException(e);End(true);}
            }
            if(change==PlayModeStateChange.ExitingPlayMode)Clear();
            if(change==PlayModeStateChange.EnteredEditMode)Restore();
        }
        static void Log(string message,string trace,LogType kind)
        {
            if(kind==LogType.Exception || kind==LogType.Assert || kind==LogType.Error && message.Contains("Recorder"))
                EditorApplication.delayCall+=Abort;
        }
        static void Abort(){if(saved!=null && !stopping)End(true);}
        static void Tick()
        {
            if(stopping || !EditorApplication.isPlaying || EditorApplication.isPaused || frame==Time.frameCount)return;
            frame=Time.frameCount;
            try
            {
                if(!take)throw new InvalidOperationException("Film scene unloaded");
                if(!take.Running && !take.Complete)
                {
                    if(++warm<16 || ShaderUtil.anythingCompiling && warm<120)return;
                    Debug.Log($"[010] {saved.mode} active cameras={Camera.allCamerasCount} listeners={Object.FindObjectsByType<AudioListener>().Count(x=>x.isActiveAndEnabled)} XR init={XRGeneralSettings.Instance?.InitManagerOnStart} pipeline={QualitySettings.renderPipeline.name}");
                    output.Start();take.Roll();return;
                }
                output.Tick();
                if(take.Complete || output.Done)End(take.Complete && !take.Victory);
            }
            catch(Exception e){Debug.LogException(e);End(true);}
        }
        static void End(bool failure)
        {
            if(saved==null || stopping)return;
            stopping=true;saved.failed|=failure;Remember();
            Clear();
            EditorApplication.isPlaying=false;
        }
        static void Reload()
        {
            if(saved==null || !saved.entered || !EditorApplication.isPlaying)return;
            saved.failed=true;Remember();Clear();
        }
        static void Recover()
        {
            if(saved==null)return;
            if(EditorApplication.isPlaying)End(true);
            else if(!EditorApplication.isPlayingOrWillChangePlaymode)Restore();
        }
        static void Clear()
        {
            EditorApplication.update-=Tick;
            Application.logMessageReceived-=Log;
            var active=output;output=null;
            try{active?.Dispose();}
            catch(Exception e){Debug.LogException(e);if(saved!=null){saved.failed=true;Remember();}}
        }
        static void Restore()
        {
            if(saved==null)return;
            Clear();
            var old=saved;stopping=false;take=null;
            if(XRGeneralSettings.Instance)XRGeneralSettings.Instance.InitManagerOnStart=old.xr;
            Time.timeScale=old.scale;Time.captureDeltaTime=old.capture;Time.fixedDeltaTime=old.step;
            AudioListener.volume=old.volume;AudioListener.pause=old.paused;
            OnDemandRendering.renderFrameInterval=old.interval;QualitySettings.vSyncCount=old.sync;
            var pipeline=string.IsNullOrEmpty(old.pipeline)?null:AssetDatabase.LoadAssetAtPath<RenderPipelineAsset>(old.pipeline);
            if(QualitySettings.renderPipeline!=pipeline)QualitySettings.renderPipeline=pipeline;
            if(!old.paths.Contains(FilmInstall.ScenePath))
            {
                var layout=old.paths.Select((p,i)=>new SceneSetup{path=p,isActive=old.active[i],isLoaded=old.loaded[i]}).ToArray();
                EditorSceneManager.RestoreSceneManagerSetup(layout);
            }
            saved=null;SessionState.EraseString(Key);
            Debug.Log($"[010] restored {SceneManager.GetActiveScene().path} XR={XRGeneralSettings.Instance?.InitManagerOnStart} RP={QualitySettings.renderPipeline?.name} failed={old.failed}");
            if(old.mode=="check")EditorApplication.Exit(old.failed?1:0);
        }
    }
}
