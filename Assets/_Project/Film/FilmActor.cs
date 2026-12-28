#if UNITY_EDITOR
using UnityEngine;
using System.Linq;
using static UnityEngine.Mathf;

namespace Titan.Film
{
    // Use the rest axes of the shipped hand, independent of the XR skeleton driver.
    public sealed class FilmActor : MonoBehaviour
    {
        public Transform hand,wrist,body,shoulder,sleeve,bracer,ring,hip,hood;
        public Transform[] legs;
        Transform[] fingers;
        Quaternion[] rest;
        Quaternion bind;
        float curl,travel;
        Vector3 last;
        public Vector3 Palm{get;private set;}
        void Awake()
        {
            var bones=hand.GetComponentsInChildren<Transform>(true);
            Vector3 Joint(string name)=>bones.First(t=>t.name.EndsWith(name)).position;
            var z=Joint("MiddleProximal")-wrist.position;
            var x=Joint("IndexProximal")-Joint("LittleProximal");
            bind=Quaternion.Inverse(Quaternion.LookRotation(z,Vector3.Cross(z,x)))*wrist.rotation;
            fingers=bones.Where(t=>t.name.EndsWith("Proximal") || t.name.EndsWith("Intermediate") || t.name.EndsWith("Distal")).ToArray();
            rest=fingers.Select(t=>t.localRotation).ToArray();
        }
        static void Link(Transform t,Vector3 a,Vector3 b,float diameter)
        {
            t.position=(a+b)*.5f;t.rotation=Quaternion.FromToRotation(Vector3.up,b-a);
            t.localScale=new Vector3(diameter,(a-b).magnitude*.54f,diameter);
        }
        public void Pose(DawnTake take,bool closed,float punch)
        {
            var p=take.Position;
            var eye=take.Eye;
            var face=Quaternion.LookRotation(take.Forward);
            float extension=Max(punch,1-SmoothStep(0,1,(take.Seconds-take.LastShot)/.39f));
            var d=(take.Sight-eye).normalized;
            var aim=Quaternion.LookRotation(d.sqrMagnitude>.1f?d:take.Forward);
            var grip=eye+aim*new Vector3(.255f-.12f*extension,-.192f+.095f*extension,.355f+.365f*extension);
            wrist.rotation=aim*Quaternion.Euler(-14,1,-29)*bind;
            hand.position+=grip-wrist.position;
            Palm=grip+aim*new Vector3(0,.045f,.093f);
            curl=MoveTowards(curl,closed?1:0,Time.deltaTime*6);
            for(int j=0;j<fingers.Length;j++)
            {
                var t=fingers[j];t.localRotation=rest[j];
                t.Rotate(aim*Vector3.right,(t.name.Contains("Thumb")?31:73)*curl,Space.World);
            }
            body.SetPositionAndRotation(p,face);
            Vector3 start=eye+face*new Vector3(.20f,-.265f,-.065f);
            var elbow=Vector3.Lerp(start,grip,.46f)+Vector3.down*(.20f-.14f*extension)+face*Vector3.right*.075f;
            Link(shoulder,start,elbow,.139f);
            Link(sleeve,elbow,grip,.099f);
            Link(bracer,elbow,Vector3.Lerp(elbow,grip,.83f),.136f);
            Link(ring,Vector3.Lerp(elbow,grip,.78f),Vector3.Lerp(elbow,grip,.91f),.146f);
            var step=(p-last).magnitude;last=p;travel+=Min(step,.34f)*5;
            for(int j=0;j<2;j++)
            {
                int side=j*2-1;
                float stride=side*Sin(travel)*Clamp01(step*11);
                var a=p+face*new Vector3(side*.1f,.88f,0);
                var b=p+face*new Vector3(side*.11f,.07f+Max(0,stride)*.21f,stride*.34f);
                Link(legs[j],a,b,.18f);
            }
        }
        public void FirstPerson(bool value)
        {
            if(body.gameObject.activeSelf==value)body.gameObject.SetActive(!value);
            shoulder.gameObject.SetActive(!value);
        }
    }
}
#endif
