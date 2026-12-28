#if UNITY_EDITOR
using Titan.Awakening;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using static UnityEngine.Mathf;

namespace Titan.Film
{
    // One axis. Cut on commitments, launch and recovery, then keep the entire fall on one crane.
    [DefaultExecutionOrder(320)]
    public sealed class DawnCamera : MonoBehaviour
    {
        public DawnTake take;
        enum Shot { Grass, Road, Shop, Breach, Shoulder, Charge, Dash, Strike, Fall, Finish, Eyes }
        Shot shot;
        float cut,lastStrike=-15,lastInsert=-15;
        bool first=true;
        Vector3 p,target,axis,lockTarget;
        float fov;
        readonly RaycastHit[] obstacles=new RaycastHit[40];
        Vector3 Safe(Vector3 eye,Vector3 desired)
        {
            var move=desired-eye;
            float len=move.magnitude;
            if(len<.1f)return desired;
            int count=Physics.SphereCastNonAlloc(eye,.235f,move/len,obstacles,len,EmberFlight.ImpactMask,QueryTriggerInteraction.Ignore);
            for(int j=0;j<count;j++)
            {
                var h=obstacles[j];
                if(h.distance<.36f || h.collider.transform.IsChildOf(take.King.rig))continue;
                if(h.distance<len)len=Max(.32f,h.distance-.16f);
            }
            var result=eye+move.normalized*len;
            result.y=Max(result.y,FlightMath.Ground(result.x,result.z)+.18f);
            return result;
        }
        Shot Select(float t,StoneKing k)
        {
            if(take.continuousPOV)return Shot.Eyes;
            if(!take.BattleStarted)return t<4?Shot.Grass:take.Position.z>30?Shot.Shop:Shot.Road;
            if(take.BossDead)return Shot.Finish;
            if(k.State==StoneKing.Phase.Fallen)return Shot.Fall;
            if(!take.CanDamage || k.State==StoneKing.Phase.Roar && k.PhaseAge<1.6f)return Shot.Breach;
            if(t-take.LastDash<1.42f || take.field.Motor.Pilot.Airborne)return Shot.Dash;
            if(shot==Shot.Charge && t-cut<1.8f)return Shot.Charge;
            if(shot==Shot.Strike && t-cut<1.88f)return Shot.Strike;
            if(t-take.LastShot<.15f && t-lastStrike>9 && t-cut>1.7f)return Shot.Strike;
            if(take.pilot.ReleaseIn<1.12f && t-lastInsert>8 && t-cut>2.65f)return Shot.Charge;
            return Shot.Shoulder;
        }
        void LateUpdate()
        {
            var k=take.King;
            float t=take.Seconds;
            var next=Select(t,k);
            bool change=first || shot!=next;
            var eye=take.Eye;
            var pos=take.Position;
            var dir=take.Forward;
            var right=Vector3.Cross(Vector3.up,dir);
            var boss=k.rig.position;
            if(change)
            {
                shot=next;first=false;cut=t;
                if(shot==Shot.Strike)lastStrike=t;
                if(shot==Shot.Charge)lastInsert=t;
                axis=dir;lockTarget=boss;
                take.lens.GetUniversalAdditionalCameraData().resetHistory=true;
                Debug.Log($"[010] cut {shot} at {t:F2}");
            }
            var garage=take.field.kia.Garage;
            float u=t-cut;
            Vector3 at,look;
            float angle;
            bool eyes=shot==Shot.Charge || shot==Shot.Eyes;
            take.actor.FirstPerson(eyes);
            switch(shot)
            {
                case Shot.Grass:
                    float glide=SmoothStep(0,1,t/4);
                    at=new Vector3(-3.89f+2.6f*glide,.29f+1.48f*glide,1+6*glide);
                    at.y+=FlightMath.Ground(at.x,at.z);
                    look=new Vector3(1,6+glide*6,39);angle=50-10*glide;break;
                case Shot.Road:
                    at=eye+new Vector3(-2.2f+.36f*Sin(t),.13f,-3.69f);
                    look=Vector3.Lerp(eye+dir*6,garage+Vector3.up*6,.30f);angle=44;break;
                case Shot.Shop:
                    at=eye+new Vector3(-.25f,.19f,.44f);
                    look=garage+new Vector3(-4.42f,5.08f,0);angle=24;break;
                case Shot.Breach:
                    float rise=SmoothStep(0,1,(take.field.kia.Elapsed-.85f)/3.84f);
                    at=eye+new Vector3(-3.2f+1.8f*rise,-.87f,-5.7f);
                    look=garage+new Vector3(-2.7f*(1-rise),5.9f+8.67f*rise,1);
                    angle=34+19*rise;break;
                case Shot.Dash:
                    at=eye-dir*8-right*10+Vector3.up*17;
                    look=Vector3.Lerp(pos,boss,.32f)+Vector3.up*2;angle=54;break;
                case Shot.Fall:
                case Shot.Finish:
                    float track=SmoothStep(0,1,u/(shot==Shot.Fall?9:6));
                    var side=Vector3.Cross(Vector3.up,axis);
                    at=lockTarget-axis*(39-4*track)-side*(15+10*track)+Vector3.up*(3.7f+track*6);
                    look=Vector3.Lerp(lockTarget+Vector3.up*11,k.torso.position,.35f);
                    angle=52-6*track;break;
                case Shot.Strike:
                    at=eye-dir*3.1f-right*7.9f+Vector3.up*3;
                    look=t-take.LastHit<1.52f?take.Impact:take.Sight;angle=37;break;
                case Shot.Eyes:
                case Shot.Charge:
                    at=eye;look=take.Sight;angle=65;break;
                default:
                    at=eye-dir*4.45f-right*(1.9f+.39f*Sin(u*.63f))+Vector3.up*.39f;
                    look=Vector3.Lerp(eye,boss+Vector3.up*14.7f,.63f);angle=64;break;
            }
            float blend=change?1:1-Exp(-Time.deltaTime*(eyes?14:5.7f));
            if(shot!=Shot.Grass && !eyes)at=Safe(eye,at);
            p=eyes?eye:Vector3.Lerp(p,at,blend);
            target=Vector3.Lerp(target,look,blend);
            fov=Lerp(fov,angle,blend);
            var lens=take.lens;
            lens.transform.SetPositionAndRotation(p,Quaternion.LookRotation(target-p));lens.fieldOfView=fov;
            take.look.Focus(shot==Shot.Charge,shot==Shot.Grass);
        }
    }
}
#endif
