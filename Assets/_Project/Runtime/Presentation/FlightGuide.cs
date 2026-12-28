using UnityEngine;
using UnityEngine.UI;

namespace Titan.Awakening
{
    public sealed class FlightGuide : MonoBehaviour
    {
        public FlightMotor motor;
        public CanvasGroup card;
        public Text caption;
        public RectTransform tray, arrow;
        public Image positive, negative;
        public RectTransform[] fingers;
        public string forward="Tilt left palm to glide";
        public string sideways="Flick left hand sideways";
        public string jump="Flick open left hand up";
        public string turn="Move left fist sideways to turn";
        public string fire="Right fist • Punch and open";
        public string menu="Hold left pinch for options";
        int shown = -1;
        float age;
        bool anchored;
        Vector3 anchor;

        void LateUpdate()
        {
            var wake = motor.wake;
            var lesson = motor.Lesson;
            int wanted = !wake.Teach || motor.Blocked || lesson.Complete ? -1 :
                lesson.Acknowledged ? 6 : lesson.Stage+1;
            float dt = Time.unscaledDeltaTime;
            bool fading = shown != wanted;
            card.alpha = Mathf.MoveTowards(card.alpha, fading || wanted<0 ? 0 : 1, dt*(fading?4.5f:3f));
            if (card.alpha == 0)
            {
                if (fading)
                {
                    shown = wanted;
                    anchored = false;
                    age = 0;
                    caption.text = shown == 1 ? forward : shown == 2 ? sideways : shown == 3 ? jump :
                        shown==4 ? turn : shown==5 ? fire : "Good!";
                }
                card.gameObject.SetActive(shown >= 0);
            }
            if (shown < 0) return;
            var eye = wake.head.transform;
            var palm = motor.origin.CameraFloorOffsetObject.transform.TransformPoint(shown==5?motor.Right.localPalm:motor.Sample.localPalm);
            if (wake.Preview) palm = motor.origin.transform.TransformPoint(motor.Sample.localPalm);
            bool visible = shown!=5 && motor.InView && motor.Sample.valid;
            Vector3 local = visible ? eye.InverseTransformPoint(palm) : Vector3.zero;
            float depth = visible ? Mathf.Clamp(local.z+.42f,.92f,1.35f) : 1.28f;
            Vector3 aim = visible ? new Vector3(Mathf.Clamp(local.x,-.32f,.21f),
                Mathf.Clamp(local.y+.24f,-.21f,.16f),depth) : new Vector3(-.15f,-.17f,depth);
            Vector3 target = eye.TransformPoint(aim);
            // Anchor between glances. Only re-place a lost-hand cue after it leaves view.
            if (!anchored || Vector3.Angle(eye.forward,anchor-eye.position)>30 ||
                (anchor-eye.position).sqrMagnitude > 3.6f || (anchor-eye.position).sqrMagnitude < .45f)
            {
                if (!anchored) card.transform.position = target;
                anchored = true;
                anchor = target;
            }
            if (visible && (anchor-target).sqrMagnitude > .018f) anchor = target;
            card.transform.position = Vector3.Lerp(card.transform.position,anchor,1-Mathf.Exp(-7*dt));
            card.transform.rotation = Quaternion.LookRotation(card.transform.position-eye.position,Vector3.up);
            age += dt;
            if(!fading && age>8.5f && shown!=6) caption.text=menu;
            float pulse=.5f-.5f*Mathf.Cos(age*4);
            float sign=Mathf.Sin(age*3);
            float fold=shown==4?1:shown==5?1-Mathf.SmoothStep(0,1,(pulse-.55f)*3):0;
            tray.localRotation=Quaternion.Euler(0,0,shown==1?sign*22:0);
            tray.anchoredPosition=new Vector2(-335+(shown==2 || shown==4?42*sign:0),shown==3?pulse*48-34:shown==5?pulse*24-24:-18);
            tray.localScale=new Vector3(.65f,.96f,1);
            for(int i=0;i<fingers.Length;i++)
                fingers[i].localScale=new Vector3(1,1-fold*.83f,1);
            arrow.localRotation=Quaternion.Euler(0,0,shown==2 || shown==4?-90:0);
            arrow.anchoredPosition=new Vector2(-335,37)+(shown==2 || shown==4?Vector2.right*sign*43:Vector2.up*pulse*9);
            positive.fillAmount=shown==6?1:Mathf.Min(1,lesson.Age/4.5f);
            negative.fillAmount=shown==6?1:Mathf.Clamp01(lesson.Age/4.5f-1);
        }
    }
}
