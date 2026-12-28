using System;
using Titan.Awakening;
using UnityEngine;

namespace Titan.Editor
{
    internal static class FlightChecks
    {
        public static void Run()
        {
            int count=0;
            void Test(bool ok,string reason)
            {
                if (!ok) throw new InvalidOperationException("[TITAN-005] "+reason);
                ++count;
            }

            var index=Vector3.right*.025f;
            var middle=Vector3.forward*.03f;
            Test(FlightMath.LeftNormal(Vector3.zero,middle,index,-index,out var n) &&
                n.y>.999f,"flat left normal");
            index.y=-.01f;
            Test(FlightMath.LeftNormal(Vector3.zero,middle,index,-index,out n) && n.x>.3f,"lower right edge");
            Test(FlightMath.LeftNormal(Vector3.zero,middle,-index,index,out n) && n.y<0,"never flip");
            Test(!FlightMath.LeftNormal(Vector3.zero,middle,middle,-middle,out _),"collinear");
            Test(!FlightMath.LeftNormal(Vector3.zero,Vector3.zero,index,-index,out _),"no wrist baseline");
            var sample=new HandFrame { valid=true, armed=true, open=true, localPalm=Vector3.up,
                outward=Vector3.up, sampleFrame=42, sampleTime=12 };
            Test(FlightMotor.Fresh(sample,42,12.01) && !FlightMotor.Fresh(sample,43,12.01) &&
                !FlightMotor.Fresh(sample,42,12.11),"fresh current frame only");
            Test(!FlightMath.Walkable(0,float.NaN,.02f) && !FlightMath.Walkable(0,.1f,.01f) &&
                !FlightMath.Walkable(0,-.8f,.3f) && FlightMath.Walkable(0,.014f,.04f),"slope, ledge, drop");
            Test(FlightMath.Limit(Vector3.right*15.99f,Vector3.right*.1f).x<16,"boundary");
            sample.curlValid=true;
            sample.fingers=4;
            sample.tracked=true;
            foreach(int hz in new[]{72,90})
            {
                var h=sample;
                float dt=1f/hz;
                var cfg=new HoverSettings();
                var pilot=new HoverPilot(cfg);
                var fire=new ThrowGesture();
                int shots=0,jumps=0,dashes=0;
                float high=0;
                bool fresh=true,focus=true;
                var heading=Vector3.forward;
                double clock=0;
                Vector3 Step(int frames)
                {
                    Vector3 metres=default;
                    for(int i=0;i<frames;i++)
                    {
                        h.sampleTime=clock+=dt;
                        metres+=pilot.Tick(h,fresh,focus,false,heading,dt);
                        if(pilot.Cue==MotionCue.Left || pilot.Cue==MotionCue.Right) dashes++;
                        if(pilot.Cue==MotionCue.Lift) jumps++;
                        if(fire.Read(h,fresh && focus,Quaternion.identity,cfg)) shots++;
                        high=Mathf.Max(high,pilot.Height);
                    }
                    return metres;
                }
                void Arm()
                {
                    h=sample;
                    h.localPalm=Vector3.up*.57f;
                    h.armed=false;
                    fresh=focus=true;
                    heading=Vector3.forward;
                    pilot=new HoverPilot(cfg);
                    fire.Clear();
                    high=0;
                    shots=jumps=dashes=0;
                    Step(4);
                    Test(pilot.Armed,"auto without pinch prerequisites");
                }
                void Fist()
                {
                    h.fingers=h.curledFingers=2;
                    h.curl=.59f; h.open=false; h.pinching=true;
                }
                void Slide(Vector3 distance,float seconds)
                {
                    int ticks=Mathf.RoundToInt(seconds*hz);
                    for(int i=0;i<ticks;i++) { h.localPalm+=distance/ticks; Step(1); }
                }
                h.outward=Quaternion.AngleAxis(26,Vector3.right)*Vector3.up;
                Test(Step(hz)==Vector3.zero && pilot.Armed,"relaxed tilted rest");
                Arm();
                h.localPalm.y+=.46f;
                Test(Step(hz)==Vector3.zero && pilot.Armed,"height");
                h.outward=Quaternion.AngleAxis(22,Vector3.right)*Vector3.up;
                heading=Vector3.left;
                var travel=Step(hz);
                Test(travel.z>6.4f && travel.z<7.01f && Mathf.Abs(travel.x)<.001f,"heading and speed");
                h.curlValid=false; h.open=false;
                Test(Step(1).z>.01f && pilot.Armed,"palm alone");
                fresh=false;
                Test(Step(1)==Vector3.zero && pilot.Velocity==Vector3.zero && pilot.Calibrated,"no drift");
                Step(2*hz); fresh=true; h.curlValid=true; Fist(); Step(6);
                Test(!pilot.Armed && jumps==0,"closed return");
                h=sample; h.localPalm.x=.23f;
                Step(1);
                Test(pilot.Armed && pilot.Neutral.y<.6f,"retain reference");
                foreach(int dir in new[]{-1,1})
                {
                    Arm();
                    Slide(Vector3.right*dir*.085f,.13f);
                    Test(dashes==1 && pilot.Dash==dir,"flick alone");
                    fresh=false;
                    Test(Step(1)==Vector3.zero && pilot.Dash==0,"cancel dash");
                    Arm();
                    Slide(Vector3.right*dir*.09f,.14f);
                    Slide(Vector3.left*dir*.09f,.14f); Step(hz);
                    Test(dashes==1,"no return stroke");
                    Arm(); Slide(Vector3.right*dir*.09f,.6f);
                    Test(dashes==0,"slow");
                    h.localPalm.x+=.45f;
                    Step(5); Test(dashes==0,"teleport");
                }
                Arm(); Fist(); Step(3); Slide(Vector3.right*.15f,.2f);
                Test(pilot.YawDelta>0 && jumps==0 && dashes==0,"turn only");
                h=sample; Step(1); Test(pilot.YawDelta==0,"release yaw");
                Arm(); Slide(Vector3.up*.12f,.15f); Step(hz*4);
                Test(jumps==1 && Mathf.Abs(high-20)<.01f && pilot.Height==0,"sky leap");
                Arm(); Slide(Vector3.up*.12f,.15f); Step(hz); fresh=false;
                float y=pilot.Height;
                Test(Step(1)==Vector3.zero && pilot.Height<=y,"loss in air");
                Step(2*hz); Test(pilot.Height==0 && !pilot.Armed,"descent");
                Arm(); h.pinching=true; h.curledFingers=1;
                Step(10); Test(jumps==0 && shots==0,"pinch only");
                Arm(); Fist(); Step(3); h=sample; Step(6); Test(shots==0,"no stationary release");
                Arm(); Fist(); Step(4); Slide(Vector3.forward*.14f,.16f);
                h.open=true; h.curledFingers=0;
                Step(hz); Test(shots==1,"single punch release");
                Arm(); Fist(); Step(4); Slide(Vector3.forward*.14f,.16f);
                Step(Mathf.RoundToInt(.4f*hz));
                h.open=true; h.curledFingers=0;
                Step(4); Test(shots==0,"expired thrust");
                Arm(); Fist(); Step(4); Slide(Vector3.forward*.14f,.16f); fresh=false; Step(1);
                fresh=true; Step(3); h=sample; Step(4); Test(shots==0,"drop and return closed");
                Arm(); h.outward=new Vector3(1,1,1).normalized;
                Step(hz); Test(pilot.Velocity.magnitude<=7.01f,"diagonal cap");
                focus=false; Test(Step(1)==Vector3.zero,"pause");
                Debug.Log($"[TITAN-005] {hz}Hz planar {travel.z:F3}m");
            }
            var lesson=new FlightLesson();
            for(int i=0;i<55*90;i++) lesson.Tick(1f/90,0,MotionCue.None);
            Test(lesson.Complete,"no softlock");
            lesson.Reset(); Test(lesson.Stage==0,"replay");
            lesson.Skip(); Test(lesson.Complete,"skip");
            Debug.Log($"[TITAN-005] {count} movement assertions passed");
            for(int boundary=1;boundary<=2;boundary++)
            for(int i=0;i<=180;i++)
            {
                double clock=ScoreLoop.Start(boundary)+i/90.0;
                float a=ScoreLoop.Gain(boundary-1,clock), b=ScoreLoop.Gain(boundary,clock);
                Test(Mathf.Abs(a*a+b*b-1)<.00001f && ScoreLoop.Gain(boundary+1,clock)==0,
                    "continuous equal-power crossover");
            }
            Debug.Log("[TITAN-005] 362 crossover samples passed");
        }
    }
}
