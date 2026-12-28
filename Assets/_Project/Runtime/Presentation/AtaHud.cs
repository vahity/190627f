using UnityEngine;
using UnityEngine.UI;

namespace Titan.Awakening
{
    [DefaultExecutionOrder(110)]
    public sealed class AtaHud : MonoBehaviour
    {
        public KiaBreach site;
        [Range(1.7f,3.8f)]public float distance=2.3f;
        RectTransform root,arrow,guide;
        CanvasGroup bars;
        Text metres,message;
        Gauge boss,player;
        int previous=-1;
        bool snapped;
        readonly Color gold=new Color(1,.79f,.38f),ink=new Color(.073f,.029f,.075f);
#if UNITY_EDITOR
        [System.NonSerialized]public Transform observer;
#endif
        sealed class Gauge
        {
            public Image fill,delay;
            public float width,old=1,trail=1,pulse;
            public Color pigment;
            public void Show(float value,float dt)
            {
                if(value<old)pulse=.32f;
                if(value>=1)pulse=0;
                old=value;pulse=Mathf.Max(0,pulse-dt);
                if(value>=trail || dt==0)trail=value;
                else if(pulse<.14f)trail=Mathf.MoveTowards(trail,value,.38f*dt);
                fill.color=Color.Lerp(pigment,Color.white,pulse*2);
                fill.rectTransform.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal,value*width);
                delay.rectTransform.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal,trail*width);
            }
        }
        RectTransform Rect(Transform parent,string label,float x,float y,float w,float h)
        {
            var t=(RectTransform)new GameObject(label,typeof(RectTransform)).transform;
            t.SetParent(parent,false);t.sizeDelta=new Vector2(w,h);t.anchoredPosition=new Vector2(x,y);
            return t;
        }
        Image Box(Transform parent,float x,float y,float width,float height,Color c)
        {
            var img=Rect(parent,"Inlay",x,y,width,height).gameObject.AddComponent<Image>();
            img.raycastTarget=false;img.color=c;return img;
        }
        Text Label(Transform parent,string value,float y,int size)
        {
            var t=Rect(parent,"Legend",0,y,950,size*2).gameObject.AddComponent<Text>();
            t.font=site.field.Motor.monitor.readout.font;t.fontSize=size;t.alignment=TextAnchor.MiddleCenter;
            t.raycastTarget=false;t.color=new Color(1,.92f,.72f);t.text=value;
            var shadow=t.gameObject.AddComponent<Shadow>();shadow.effectDistance=new Vector2(1,-2);shadow.effectColor=new Color(0,0,0,.93f);
            return t;
        }
        Gauge Bar(float y,float width,float h,Color color)
        {
            var t=Rect(bars.transform,"Vitality",0,y,width,h);
            Box(t,0,0,width+14,h+14,ink);
            Box(t,0,0,width+9,h+9,gold);Box(t,0,0,width+5,h+5,ink);
            for(int i=-1;i<=1;i+=2)
                Box(t,i*(width/2+6),0,h*.95f,h*.95f,gold).transform.localRotation=Quaternion.Euler(0,0,45);
            var g=new Gauge{width=width,pigment=color,delay=Box(t,0,0,width,h,gold),fill=Box(t,0,0,width,h,color)};
            foreach(var img in new[]{g.delay,g.fill})
            {
                img.rectTransform.pivot=new Vector2(0,.5f);img.rectTransform.anchoredPosition=new Vector2(-width*.5f,0);
            }
            Box(t,0,h*.36f,width,2,new Color(1,.89f,.7f,.28f));
            return g;
        }
        void Awake()
        {
            root=Rect(transform,"ATA | sight",0,0,1800,1280);
            var canvas=root.gameObject.AddComponent<Canvas>();canvas.renderMode=RenderMode.WorldSpace;
            canvas.worldCamera=site.field.Motor.wake.head;
            root.localScale=Vector3.one*.00167f;
            bars=Rect(root,"Encounter",0,0,1800,1280).gameObject.AddComponent<CanvasGroup>();
            bars.alpha=0;Label(bars.transform,"A T A",673,43);
            boss=Bar(627,768,23,new Color(.63f,.056f,.083f));
            player=Bar(-454,348,16,new Color(.09f,.76f,.72f));
            message=Label(bars.transform,"",-343,36);
            guide=Rect(root,"Pavement",0,196,200,125);
            arrow=Rect(guide,"Bearing",0,0,70,42);
            for(int i=-1;i<=1;i+=2)
                Box(arrow,11*i,0,7,33,gold).transform.localRotation=Quaternion.Euler(0,0,46*i);
            metres=Label(guide,"",-39,30);
        }
        void LateUpdate()
        {
            var f=site.field;
            bool live=f.Live && !f.Motor.Blocked;
            if(root.gameObject.activeSelf!=live)root.gameObject.SetActive(live);
            if(!live){snapped=false;return;}
            var eye=f.Motor.wake.head.transform;
#if UNITY_EDITOR
            if(observer)eye=observer;
#endif
            float dt=Mathf.Min(.08f,Time.unscaledDeltaTime);
            var rot=Quaternion.LookRotation(eye.forward,Vector3.up);
            root.rotation=snapped?Quaternion.Slerp(root.rotation,rot,1-Mathf.Exp(-9*dt)):rot;
            snapped=true;root.position=eye.position+root.forward*distance;
            if(guide.gameObject.activeSelf==site.Started)guide.gameObject.SetActive(!site.Started);
            if(!site.Started)
            {
                bars.alpha=0;message.text="";boss.Show(1,0);player.Show(1,0);
                var d=site.Garage-Vector3.forward*3-eye.position;d.y=0;
                int range=Mathf.RoundToInt(d.magnitude);
                if(range!=previous){metres.text=range+" m";previous=range;}
                float yaw=Vector3.SignedAngle(Vector3.ProjectOnPlane(root.forward,Vector3.up),d,Vector3.up);
                guide.anchoredPosition=new Vector2(Mathf.Clamp(yaw*21,-660,660),Mathf.Lerp(290,199,Mathf.InverseLerp(30,75,range)));
                arrow.localRotation=Quaternion.Euler(0,0,-yaw);
                return;
            }
            bars.alpha=Mathf.SmoothStep(0,1,(site.Elapsed-1.97f)/.92f);
            var hp=f.king.duel;
            boss.Show((float)hp.Boss/hp.ataMaximum,dt);player.Show((float)hp.Player/hp.playerMaximum,dt);
            message.text=hp.Ended?(hp.Boss==0?"VICTORY    /    Right pinch to restart":"DEFEAT    /    Right pinch to restart"):"";
        }
    }
}
