using UnityEngine;
using static UnityEngine.Mathf;

namespace Titan.Awakening
{
    // Bounded additive poses. Base IK and attack timelines are evaluated first.
    internal sealed class MehrReactions
    {
        enum Zone { Face,Head,Chest,Belly,Arm,Leg }
        struct Impulse
        {
            public Zone zone;
            public int side,variation;
            public Vector3 turn;
            public float age,length;
        }
        readonly Impulse[] hits=new Impulse[5];
        int cursor;
        float strain,cooldown;
        public void Clear()
        {
            System.Array.Clear(hits,0,hits.Length);
            cursor=0; strain=cooldown=0;
        }
        public bool Accept(StoneKing b,EmberHit h)
        {
            var t=h.target.transform;
            var p=b.rig.InverseTransformPoint(h.point);
            var d=b.rig.InverseTransformDirection(h.direction);
            int side=p.x<0?0:1;
            Zone zone=b.torso.InverseTransformPoint(h.point).y>6.9f?Zone.Chest:Zone.Belly;
            if(t==b.head || t==b.jaw)
            {
                var face=b.head.InverseTransformPoint(h.point);
                zone=t==b.jaw || (face.z<-1 && face.y<4.52f)?Zone.Face:Zone.Head;
            }
            for(int i=0;i<2;i++)
            {
                if(t==b.arms[i] || t==b.forearms[i] || t==b.hands[i]){zone=Zone.Arm; side=i;}
                if(t==b.thighs[i] || t==b.shins[i] || t==b.feet[i]){zone=Zone.Leg; side=i;}
            }
            float sign=side==0?-1:1;
            Vector3 lever=b.rig.InverseTransformDirection(h.point-t.position).normalized;
            var axis=Vector3.Cross(lever,d)+new Vector3(d.z,-sign*.45f*d.z-d.x,-d.x+sign*d.y*.43f);
            int variant=cursor%3;
            axis+=new Vector3(variant==1?-.22f:.18f,variant==0?.23f:-.17f,sign*(variant==2?.4f:.11f));
            float gain=zone switch {Zone.Face=>24,Zone.Head=>18,Zone.Chest=>8,Zone.Belly=>10,Zone.Arm=>17,_=>12};
            hits[cursor++%hits.Length]=new Impulse{zone=zone,side=side,variation=variant,turn=axis.normalized*gain*1.22f,length=.61f+.102f*variant};
            if(cooldown>0)return false;
            strain+=zone==Zone.Face?1.55f:zone==Zone.Head?1.28f:1;
            if(strain<2.8f)return false;
            strain=0; cooldown=6.4f;
            return true;
        }
        public void Apply(StoneKing b,float dt)
        {
            cooldown=Max(0,cooldown-dt); strain=Max(0,strain-dt*.083f);
            for(int i=0;i<hits.Length;i++)
            {
                ref var h=ref hits[i];
                if(h.age>=h.length)continue;
                h.age+=dt;
                float t=Clamp01(h.age/h.length);
                float kick=Sin(10*t)*Exp(-3.9f*t)*1.71f*(1-t*t);
                float trail=Sin(10*Max(0,t-.11f))*Exp(-3*t)*2*(1-t);
                kick+=b.motion.Knock(h.variation,t)*.35f;
                var a=h.turn*kick;
                var c=h.turn*trail;
                int s=h.side;
                switch(h.zone)
                {
                    case Zone.Face: case Zone.Head:
                        b.head.localRotation*=Quaternion.Euler(a);
                        b.jaw.localRotation*=Quaternion.Euler(-14*Abs(trail),c.y*.17f,0);
                        b.torso.localRotation*=Quaternion.Euler(c*.14f);
                        break;
                    case Zone.Arm:
                        b.arms[s].rotation=Quaternion.Euler(b.rig.TransformDirection(a))*b.arms[s].rotation;
                        b.forearms[s].localRotation*=Quaternion.Euler(c*.7f);
                        b.torso.localRotation*=Quaternion.Euler(c*.17f); break;
                    case Zone.Leg:
                        var foot=b.feet[s].position;
                        b.thighs[s].localRotation*=Quaternion.Euler(a);
                        b.shins[s].localRotation*=Quaternion.Euler(-c);
                        b.feet[s].position=foot;
                        b.torso.localPosition+=new Vector3(.02f*a.z,-.016f*Abs(a.x),0);
                        b.torso.localRotation*=Quaternion.Euler(c*.23f); break;
                    default:
                        if(h.zone==Zone.Belly)a.x=-Abs(a.x)*Sign(kick);
                        b.torso.localRotation*=Quaternion.Euler(a);
                        b.head.localRotation*=Quaternion.Euler(-c*.92f);
                        b.arms[s].localRotation*=Quaternion.Euler(c*.6f); break;
                }
            }
        }
    }
}
