using UnityEngine;

namespace Titan
{
    // Interaction poses use world space. Flight samples stay in tracking space.
    public abstract class HandSource : MonoBehaviour
    {
        public abstract HandFrame Read(bool right);
        public abstract string RuntimeLabel { get; }
    }

    public struct HandFrame
    {
        public Pose palm;
        public Vector3 pinchPoint;
        public int validJoints;
        public bool valid, armed, pinching;
        public Vector3 localPalm, outward;
        public bool open, tracked, curlValid;
        public float curl, rawSpeed;
        public int curledFingers, openFingers, fingers;
        public bool Fist => curlValid && curledFingers>=2 && curledFingers*2>fingers;
        public int sampleFrame;
        public double sampleTime;
        public uint epoch;
    }

    public struct PinchGate
    {
        public bool Armed { get; private set; }
        public bool Closed { get; private set; }
        double last, since;
        bool timing;

        // Distances in metres. Require a deliberate open hand after any interruption.
        public bool Sample(bool valid, float gap, double now)
        {
            if (!valid || !(gap >= 0f && gap < .35f))
            {
                this = default;
                return false;
            }
            if (now < last || now - last > .12) this = default;
            last = now;
            if (Closed)
            {
                if (gap >= .038f) Closed = false;
                return Closed;
            }
            bool qualifying = Armed ? gap <= .023f : gap >= .038f;
            if (!qualifying) timing = false;
            else if (!timing) { timing = true; since = now; }
            else if (now - since >= (Armed ? .025 : .06))
            {
                if (Armed) Closed = true;
                Armed = true;
                timing = false;
            }
            return Closed;
        }
    }
}
