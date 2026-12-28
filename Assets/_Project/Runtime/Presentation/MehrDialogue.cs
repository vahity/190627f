using UnityEngine;
using System;
using Random=UnityEngine.Random;

namespace Titan.Awakening
{
    [DisallowMultipleComponent]
    public sealed class MehrDialogue : MonoBehaviour
    {
        public enum Cue { Emerge, Threat, Charge, Attack, Hurt, Recover, IdleTaunt, LowHealth, Defeat }
        [Serializable] public sealed class Lines
        {
            public AudioClip[] Emerge={}, Threat={}, Charge={}, Attack={}, Hurt={}, Recover={}, IdleTaunt={}, LowHealth={}, Defeat={};
            public AudioClip[] Get(Cue c)=>c switch {
                Cue.Emerge=>Emerge,Cue.Threat=>Threat,Cue.Charge=>Charge,Cue.Attack=>Attack,
                Cue.Hurt=>Hurt,Cue.Recover=>Recover,Cue.LowHealth=>LowHealth,Cue.Defeat=>Defeat,_=>IdleTaunt};
        }
        public Lines CombatDialogues=new Lines();
        [Min(0)] public float minimumSeconds=20,maximumSeconds=30;
        [Range(0,1)] public float volume=.89f;
        public float near=20,far=148;
        public AudioClip[] EntranceRoars, AttackRoars, ChargeRoars, PainRoars, HeavyDamageRoars;
        public AudioClip Arrival,BattleLoop,AlternateBattle;
        public bool useAlternate;
        public float crossfadeAt=10;
        [Range(0,1)] public float arrivalVolume=.29f;
        double segue;
        float returnTime;
        public bool BattlePlaying=>drums && drums.isPlaying;
        [Range(0,1)] public float musicVolume=.22f;
        StoneKing boss;
        FirstLight wake;
        AudioSource mouth,bed,drums;
        AudioClip lastSpeech;
        readonly AudioClip[] previous=new AudioClip[5];
        bool active,spoken;
        float deadline,protect,pressure;
        Cue context;
        AudioSource Channel(string channel,bool loop)
        {
            var obj=new GameObject(channel);
            obj.transform.SetParent(transform,false);
            var s=obj.AddComponent<AudioSource>();
            s.playOnAwake=false; s.loop=loop; s.dopplerLevel=0;
            return s;
        }
        void Awake()
        {
            boss=GetComponent<StoneKing>();
            wake=boss.field.Motor.wake;
            mouth=Channel("Head voice",false);
            mouth.spatialBlend=1; mouth.rolloffMode=AudioRolloffMode.Linear;
            mouth.minDistance=near; mouth.maxDistance=far;
            bed=Channel("Arrival",false);
            drums=Channel("Battle",true);
        }
        void Schedule()=>deadline=Time.time+Random.Range(minimumSeconds,Mathf.Max(minimumSeconds,maximumSeconds));
        public void Begin()
        {
            bed.Stop(); drums.Stop(); returnTime=0; active=true; Schedule(); context=Cue.Emerge;
            double start=AudioSettings.dspTime+.045;
            bed.clip=Arrival;
            drums.clip=useAlternate && AlternateBattle?AlternateBattle:BattleLoop;
            if(!drums.clip)drums.clip=AlternateBattle;
            if(!drums.clip && !bed.clip)return;
            if(bed.clip){bed.volume=arrivalVolume; bed.PlayScheduled(start);}
            segue=start+(bed.clip?Mathf.Clamp(crossfadeAt,0,Mathf.Max(0,bed.clip.length-.5f)):0);
            if(drums.clip){drums.volume=bed.clip?0:musicVolume; drums.PlayScheduled(segue);}
            wake.AmbientMix=.58f;
        }
        public void Cancel()
        {
            active=false; pressure=protect=0;
            if(!mouth)return;
            mouth.Stop();
            if(!isActiveAndEnabled || !wake || wake.AmbientMix>=1)
            {
                bed.Stop();drums.Stop();returnTime=0;
                if(wake)wake.AmbientMix=1;
            }
            else returnTime=.42f;
        }
        void OnDisable()=>Cancel();
        static AudioClip Pick(AudioClip[] bank,AudioClip avoid)
        {
            if(bank==null)return null;
            int n=0;
            AudioClip choice=null;
            foreach(var c in bank)
                if(c && c!=avoid && Random.Range(0,++n)==0) choice=c;
            if(choice)return choice;
            foreach(var c in bank)if(c)return c;
            return null;
        }
        public void Signal(Cue cue,bool heavy=false)
        {
            if(!active)return;
            context=cue;
            int index=cue switch {Cue.Emerge=>0,Cue.Attack=>1,Cue.Charge=>2,Cue.Hurt=>heavy?4:3,_=>-1};
            if(index<0)return;
            pressure=index==3?.76f:1;

            if(mouth.isPlaying && (spoken || (index!=0 && Time.time<protect)))return;
            var clips=index switch {0=>EntranceRoars,1=>AttackRoars,2=>ChargeRoars,3=>PainRoars,_=>HeavyDamageRoars};
            var c=Pick(clips,previous[index]);
            if(!c)return;
            previous[index]=c;
            Speak(c,false);
            protect=Time.time+(index==0?2.45f:index==4?.93f:.42f);
        }
        void Speak(AudioClip c,bool dialogue)
        {
            spoken=dialogue;
            mouth.Stop(); mouth.clip=c; mouth.volume=volume;
            mouth.pitch=dialogue?1:Random.Range(.89f,1.05f);
            mouth.transform.position=boss.head.position; mouth.Play();
        }
        void LateUpdate()
        {
            if(!active)
            {
                if(returnTime<=0)return;
                returnTime=Mathf.Max(0,returnTime-Time.unscaledDeltaTime);
                wake.AmbientMix=1-returnTime/.42f;
                drums.volume=Mathf.Min(drums.volume,musicVolume*returnTime/.42f);
                bed.volume=Mathf.Min(bed.volume,arrivalVolume*returnTime/.42f);
                if(returnTime==0){bed.Stop();drums.Stop();}
                return;
            }
            mouth.transform.position=boss.head.position;
            double now=AudioSettings.dspTime;
            bool silence=!drums.clip && !bed.isPlaying && now>=segue;
            wake.AmbientMix=Mathf.MoveTowards(wake.AmbientMix,silence?1:0,Time.unscaledDeltaTime*3);
            pressure=Mathf.MoveTowards(pressure,0,Time.deltaTime*.31f);
            float blend=bed.clip && drums.clip?Mathf.SmoothStep(0,1,(float)(now-segue)/Mathf.Max(.12f,bed.clip.length-crossfadeAt)):bed.clip?0:1;
            float duck=mouth.isPlaying?.75f:1;
            drums.volume=musicVolume*Mathf.Sqrt(blend)*duck*(.88f+.22f*pressure);
            bed.volume=arrivalVolume*Mathf.Sqrt(1-blend)*duck;
            if(!boss.field.Live || Time.time<deadline || mouth.isPlaying)return;
            var cue=boss.State==StoneKing.Phase.Fallen?Cue.Defeat:boss.LowHealth?Cue.LowHealth:context;
            var c=Pick(CombatDialogues.Get(cue),lastSpeech);
            int start=Random.Range(1,7);
            for(int i=0;i<6 && (!c || c==lastSpeech);i++)
            {
                var alt=Pick(CombatDialogues.Get((Cue)(1+(start+i)%6)),lastSpeech);
                if(alt)c=alt;
            }
            if(c){ Speak(c,true); lastSpeech=c; }
            Schedule();
        }
    }
}
