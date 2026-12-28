// Standalone pure C# tests. Do not copy this console entry point into Assets.
using Titan.Awakening;
using System;
public static class RunGlideChecks {
    static TitanGlide g;
    static int checks;
    static float dt;
    static void Check(bool ok,string name) { if(!ok) throw new Exception(name); checks++; }
    static void Move(double angle=0, double dir=0, float h=1f, float duration=.9f) {
        double a=angle*Math.PI/180, b=dir*Math.PI/180;
        var i=new GlideInput { Valid=true, Nx=(float)(Math.Sin(a)*Math.Sin(b)),
            Ny=(float)Math.Cos(a), Nz=(float)(Math.Sin(a)*Math.Cos(b)), Height=h };
        for(int n=0;n<Math.Max(1,(int)Math.Round(duration/dt));++n) g.Step(i,dt);
    }
    static bool Still() { return Math.Abs(g.Vx)+Math.Abs(g.Vy)+Math.Abs(g.Vz)<.00001f; }
    public static void Main() {
        foreach(int hz in new[]{30,72,90,120}) {
            dt=1f/hz; g=new TitanGlide();
            Move(23); Check(!g.Armed && Still(),"no tilted rearm");
            Move(0,0,1,.28f); Check(!g.Armed,"hold before arm");
            Move(); Check(g.Armed && Still(),"neutral");
            Move(5,0,1.035f); Check(Still(),"jitter");
            Move(15); float mid=g.Vz; Move(35);
            Check(mid>.1f && mid<g.Vz && g.Vz>1.6f,"analog");
            Move(38,45); Check(g.Vx>1 && g.Vz>1 && Math.Sqrt(g.Vx*g.Vx+g.Vz*g.Vz)<1.651,"diagonal");
            Move(32,90); Check(g.Vx>1.6f,"right"); Move(32,-90); Check(g.Vx< -1.6f,"left");
            Move(32,180,1.16f); Check(g.Vz< -1.6f && g.Vy==0,"back no climb");
            Move(0,0,1.2f); Check(g.Vy>.71f,"rise"); Move(0,0,.8f); Check(g.Vy< -.71f,"sink");
            Move(); Check(Still(),"brake"); Move(30);
            g.Step(new GlideInput(),dt); Check(!g.Armed && Still(),"loss");
            Move(32); Check(Still()&&!g.Armed,"no restart");
            Move(0,0,1.2f); Check(g.Armed && Still() && Math.Abs(g.NeutralHeight-1.2f)<.0001f,"new neutral");
            Move(30); Move(70); Check(!g.Armed && Still(),"flip");
            Move(); Move(30); g.Step(new GlideInput{Valid=true,Ny=1,Height=1},.2f); Check(!g.Armed && Still(),"stale");
            Move(); Move(30); g.Step(new GlideInput{Valid=true,Ny=1,Height=float.NaN},dt); Check(!g.Armed && Still(),"bad height");
        }
        Check(TitanWake.Openness(0f)==0 && TitanWake.Openness(1.33f)==0,"blink");
        Check(TitanWake.Openness(3.45f)==1 && TitanWake.Openness(10)==1,"open");
        Console.WriteLine(checks+" assertions passed");
    }
}
