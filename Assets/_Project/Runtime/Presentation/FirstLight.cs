using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.XR;
using UnityEngine.XR.Management;
using UnityEngine.XR.OpenXR;

namespace Titan.Awakening
{
    [DefaultExecutionOrder(-280)]
    public sealed class FirstLight : MonoBehaviour
    {
        public Camera head;
        public MeshRenderer lids;
        public AudioSource score, second, breeze;
        public AudioLowPassFilter windFilter;
        public FlightMotor motor;
        public event System.Action<double> WakeCue;
        public int Crossfades {get; private set;}
        public int MusicStarts {get; private set;}
        public float MaxLoopError {get; private set;}
        [Range(0,1)] public float musicGain = .9f, windGain = .6f, quietWind = .38f;
        public float AmbientMix { get; set; }=1;
        public float WindEnvelope { get; set; }=1;
        public float Elapsed { get; private set; }
        public bool Preview { get; private set; }
        public bool Ready { get; private set; }
        public bool Focused { get; private set; }
        public bool Open => skipped || Elapsed >= TitanWake.Duration;
        public bool Teach => Open && Elapsed >= TitanWake.Duration + 5;
        public XRDisplaySubsystem Display { get; private set; }
        public int Run { get; private set; }
        public bool Scheduled { get; private set; }
        MaterialPropertyBlock block;
        double waitStart, dspStart, wallStart, lastDsp, lastChange;
        double musicStart;
        float air;
        bool skipped, fallback, paused, canDraw;
        int openId;

        void Awake()
        {
            block = new MaterialPropertyBlock();
            openId = Shader.PropertyToID("_Open");
            canDraw = lids && lids.sharedMaterial && lids.sharedMaterial.HasProperty(openId) &&
                lids.sharedMaterial.shader.isSupported;
            if (!canDraw && lids) lids.enabled = false;
            Replay();
        }

        public void Replay()
        {
            ++Run;
            waitStart = Time.realtimeSinceStartupAsDouble;
            Elapsed = 0;
            skipped = Scheduled = fallback = false;
            Draw(0);
        }

        void Draw(float value)
        {
            if (!canDraw || !lids) return;
            if (value >= 1) { lids.enabled = false; return; }
            block.SetFloat(openId, value);
            lids.SetPropertyBlock(block);
            lids.enabled = true;
        }

        void Schedule(double now)
        {
            lastDsp = AudioSettings.dspTime;
            lastChange = now;
            dspStart = lastDsp + .16;
            wallStart = now + .16;
            Scheduled = true;
            if(MusicStarts==0)
            {
                ++MusicStarts;
                musicStart=dspStart;
                Queue(score,0);
                Queue(second,1);
                if(breeze && breeze.clip)
                {
                    breeze.volume=windGain;
                    breeze.PlayScheduled(dspStart);
                }
            }
            WakeCue?.Invoke(dspStart);
        }

        void Queue(AudioSource source,int index)
        {
            if (!source || !source.clip || source.clip.loadState == AudioDataLoadState.Failed) return;
            // Discard the finished DSP voice before seeking its next window.
            source.Stop();
            source.volume=index==0?musicGain*.14f:0;
            source.timeSamples=index==0?0:(int)(ScoreLoop.In*source.clip.frequency);
            source.PlayScheduled(musicStart+ScoreLoop.Start(index));
            source.SetScheduledEndTime(musicStart+ScoreLoop.End(index));
        }

        void Mix(double time)
        {
            if(!score || !second || time<0) return;
            var current=Crossfades%2==0?score:second;
            var next=current==score?second:score;
            current.volume=AmbientMix*musicGain*Mathf.SmoothStep(.14f,1,(float)time/3.45f)*ScoreLoop.Gain(Crossfades,time);
            next.volume=AmbientMix*musicGain*ScoreLoop.Gain(Crossfades+1,time);
            if(time<ScoreLoop.End(Crossfades)) return;
            ++Crossfades;
            float expected=(float)(ScoreLoop.In+time-ScoreLoop.Start(Crossfades));
            MaxLoopError=Mathf.Max(MaxLoopError,Mathf.Abs(next.time-expected));
            Queue(current,Crossfades+1);
            if(Debug.isDebugBuild && Crossfades<=2)
                Debug.Log($"[TITAN-006B] DSP transition {Crossfades} at {time:F3}s, deck playing={next.isPlaying}, sample={next.timeSamples}");
        }

        void LateUpdate()
        {
            if(MusicStarts==0) return;
            double elapsed=AudioSettings.dspTime-musicStart;
            Mix(elapsed);
            if(!breeze) return;
            air=Mathf.Lerp(air,Mathf.Clamp01(motor.Speed/12f+.24f*Mathf.Clamp01(motor.Altitude/16f)),1-Mathf.Exp(-7*Time.unscaledDeltaTime));
            float t=(float)elapsed;
            float gust=.025f*Mathf.Pow(Mathf.Max(0,Mathf.Sin(t*.34f)),8);
            float bed=Mathf.SmoothStep(windGain,quietWind,t/8f);
            bed=Mathf.Lerp(bed,quietWind*.42f+gust,Mathf.SmoothStep(0,1,(t-9)/6f));
            breeze.volume=WindEnvelope*Mathf.Lerp(bed,.58f,air);
            breeze.pitch=.97f+.18f*air;
            if(windFilter) windFilter.cutoffFrequency=Mathf.Lerp(410,Mathf.Lerp(2500,10800,air),Mathf.SmoothStep(0,1,t/3.3f));
        }

        void OnApplicationPause(bool value) => paused = value;

#if UNITY_EDITOR
        bool film;
        internal void StartFilm()
        {
            film=Preview=skipped=true;
            Draw(1);
            Schedule(Time.timeAsDouble);
        }
#endif

        void Update()
        {
#if UNITY_EDITOR
            if(film){Elapsed+=Time.deltaTime;return;}
#endif
            double now = Time.realtimeSinceStartupAsDouble;
            var loader = XRGeneralSettings.Instance?.Manager?.activeLoader;
            if (Display == null || !Display.running)
                Display = loader?.GetLoadedSubsystem<XRDisplaySubsystem>();
            Ready = Display != null && Display.running && Display.GetRenderPassCount() > 0;
            Focused = Ready && !paused && Application.isFocused && OpenXRUtility.IsSessionFocused;
            if (Debug.isDebugBuild)
            {
                var keys = Keyboard.current;
                if (Preview && Display != null && Display.running) { Preview = false; Replay(); }
                if (!Ready && keys != null && keys.f8Key.wasPressedThisFrame) BeginPreview();
                if (keys != null && keys.f5Key.wasPressedThisFrame) Replay();
                if (keys != null && keys.f6Key.wasPressedThisFrame) skipped = true;
            }
            if (!Scheduled)
            {
                if (Focused || Preview) Schedule(now);
                else
                {
                    // A missing runtime must not strand the player behind an opaque overlay.
                    if (!Ready && now - waitStart >= 12) skipped = true;
                    if (skipped) Draw(1);
                    return;
                }
            }

            double dsp = AudioSettings.dspTime;
            if (dsp > lastDsp) { lastChange = now; lastDsp = dsp; }
            if (now - lastChange > .55 && !fallback)
            {
                fallback = true;
                wallStart = now - Elapsed;
            }
            Elapsed = Mathf.Max(Elapsed,(float)(fallback ? now-wallStart : dsp-dspStart));
            if (lids && lids.enabled) Draw(skipped ? 1 : TitanWake.Openness(Elapsed));
        }

        public void BeginPreview()
        {
            if (!Debug.isDebugBuild || Ready || Display != null && Display.running) return;
            Preview = true;
            Replay();
            Debug.Log("[TITAN-006B] DEVELOPMENT SIMULATION - no headset data");
        }
    }
}
