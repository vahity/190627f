// TITAN-003. Independent from Unity, XR, scene transforms and rendering.
// Feed exactly once per rendered frame in Update. Components are velocities in m/s.
// X = avatar right, Y = world up, Z = avatar forward. Lock heading when arming.
using System;

namespace Titan.Awakening
{
    [Serializable]
    public sealed class GlideSettings
    {
        public float LevelHoldSeconds = .45f;
        public float LevelDegrees = 9f;
        public float DeadDegrees = 6f;
        public float FullDegrees = 32f;
        public float HeightDeadMetres = .045f;
        public float HeightFullMetres = .18f;
        public float VerticalFadeFromDegrees = 10f;
        public float VerticalFadeToDegrees = 20f;
        public float MaxPlanarSpeed = 1.65f;
        public float MaxClimbSpeed = .72f;
        public float Acceleration = 2.8f;
        public float Braking = 5f;
    }

    public struct GlideInput
    {
        // Valid means fresh tracking, left palm visible and deliberate open pose,
        // focused app, no conflicting grab/pinch/cinematic. False stops instantly.
        public bool Valid;
        // Unit palm normal pointing OUT of palm, in level flight heading space.
        public float Nx, Ny, Nz;
        // Use the palm centre in tracking space, unaffected by artificial flight.
        public float Height;
    }

    public sealed class TitanGlide
    {
        public readonly GlideSettings Settings;
        public bool Armed { get; private set; }
        public float Vx { get; private set; }
        public float Vy { get; private set; }
        public float Vz { get; private set; }
        public float NeutralHeight { get; private set; }
        public float LevelTime { get; private set; }
        float anchor;

        public TitanGlide(GlideSettings settings = null) { Settings = settings ?? new GlideSettings(); }

        public void Stop()
        {
            Armed = false;
            Vx = Vy = Vz = LevelTime = NeutralHeight = anchor = 0;
        }

        static bool Finite(float v) { return !float.IsNaN(v) && !float.IsInfinity(v); }
        static float Clamp01(float x) { return Math.Min(1f, Math.Max(0f,x)); }
        static float Range(float a, float b, float v)
        {
            return Clamp01((v-a)/Math.Max(b-a, .0001f));
        }

        public void Step(GlideInput i, float dt)
        {
            if (!i.Valid || !Finite(i.Height) || !Finite(i.Nx) || !Finite(i.Ny) ||
                !Finite(i.Nz) || !Finite(dt) || dt<=0 || dt>.10f || i.Ny<=0)
            { Stop(); return; }
            var s = Settings;
            float radius = (float)Math.Sqrt(i.Nx*i.Nx+i.Nz*i.Nz);
            float lengthSquared = radius*radius+i.Ny*i.Ny;
            float angle = (float)(Math.Atan2(radius,i.Ny)*180/Math.PI);
            if (lengthSquared < .8f || lengthSquared > 1.2f || angle>65f)
            { Stop(); return; }
            if (!Armed)
            {
                if (angle>s.LevelDegrees) { LevelTime=0; return; }
                if (LevelTime==0 || Math.Abs(i.Height-anchor)>.022f)
                { LevelTime=0; anchor=i.Height; NeutralHeight=anchor; }
                LevelTime += dt;
                NeutralHeight += (i.Height-NeutralHeight)*(dt/LevelTime);
                if (LevelTime>=s.LevelHoldSeconds) Armed=true;
                return;
            }
            // Radial mapping preserves a circular speed cap, including diagonals.
            float u = Range(s.DeadDegrees,s.FullDegrees,angle);
            float gain = u*(.38f+.62f*u)*s.MaxPlanarSpeed/Math.Max(.0001f,radius);
            float dx = i.Nx*gain - Vx, dz = i.Nz*gain - Vz;
            float delta = (float)Math.Sqrt(dx*dx+dz*dz);
            float step = dt*((dx*Vx+dz*Vz)<0 ? s.Braking : s.Acceleration);
            float factor = delta>0 ? Clamp01(step/delta) : 0f;
            Vx += dx*factor;
            Vz += dz*factor;

            float h = i.Height-NeutralHeight;
            float lift = Math.Sign(h)*Range(s.HeightDeadMetres,s.HeightFullMetres,Math.Abs(h));
            lift *= 1f-Range(s.VerticalFadeFromDegrees,s.VerticalFadeToDegrees,angle);
            float dy=lift*s.MaxClimbSpeed-Vy;
            float dv=dt*(dy*Vy<0 ? s.Braking : s.Acceleration);
            Vy+=Math.Max(-dv,Math.Min(dv,dy));
        }
    }

    // Only the eyelid mask is animated. A = 0 means closed, 1 means fully open.
    public static class TitanWake
    {
        public const float Duration = 3.45f;
        static readonly float[] Time = { 0f,.38f,1.05f,1.33f,1.56f,2.38f,2.64f,2.78f,Duration };
        static readonly float[] A    = { 0f,0f,.42f,0f,0f,.84f,.07f,.07f,1f };
        public static float Openness(float seconds)
        {
            if (seconds<=0) return 0;
            for (int j=1;j<Time.Length;j++)
            {
                if (seconds>Time[j]) continue;
                float t=(seconds-Time[j-1])/(Time[j]-Time[j-1]);
                return A[j-1]+(A[j]-A[j-1])*t*t*(3-2*t);
            }
            return 1f;
        }
    }
}
