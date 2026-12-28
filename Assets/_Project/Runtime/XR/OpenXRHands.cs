using System.Collections.Generic;
using UnityEngine;
using UnityEngine.XR.Hands;
using UnityEngine.XR.OpenXR;
using Flags = UnityEngine.XR.Hands.XRHandSubsystem.UpdateSuccessFlags;

namespace Titan
{
    [DefaultExecutionOrder(-300)]
    public sealed class OpenXRHands : HandSource
    {
        public Transform trackingSpace;
        readonly List<XRHandSubsystem> systems = new List<XRHandSubsystem>(2);
        XRHandSubsystem system;
        HandFrame left, right;
        readonly HandDecoder l=new HandDecoder(),r=new HandDecoder();
#if UNITY_EDITOR
        [System.NonSerialized] public System.Func<HandDecoder,bool,bool> synthetic;
#endif
        double lastUpdate;
        string runtime;
        bool paused;
        uint epoch,rightEpoch;
        public bool Running => system != null && system.running;

        public override string RuntimeLabel
        {
            get
            {
                if (string.IsNullOrEmpty(runtime)) runtime = OpenXRRuntime.name;
                if (string.IsNullOrEmpty(runtime)) return "OpenXR offline";
                return system != null && system.running ? runtime : runtime + " / no hands";
            }
        }

        public override HandFrame Read(bool isRight) => isRight ? right : left;

        void Update()
        {
#if UNITY_EDITOR
            if(synthetic!=null)
            {
                l.Clear(); r.Clear();
                Receive(synthetic(l,false),synthetic(r,true));
                return;
            }
#endif
            if (system == null || !system.running)
            {
                Disconnect();
                SubsystemManager.GetSubsystems(systems);
                foreach (var candidate in systems)
                {
                    if (!candidate.running) continue;
                    system = candidate;
                    system.updatedHands += OnHands;
                    system.trackingLost += OnLost;
                    break;
                }
            }
            if (Time.realtimeSinceStartupAsDouble - lastUpdate > .12 || !Application.isFocused || paused)
                ResetHands();
        }

        void OnLost(XRHand hand)
        {
            if (hand.handedness == Handedness.Left) { ++epoch; l.Reset(); left = default; }
            else { ++rightEpoch; r.Reset(); right = default; }
        }

        void OnHands(XRHandSubsystem sender, Flags flags, XRHandSubsystem.UpdateType phase)
        {
            if (phase != XRHandSubsystem.UpdateType.Dynamic) return;
            if (!Application.isFocused || paused) { ResetHands(); return; }
            l.Collect(sender.leftHand,(flags & Flags.LeftHandJoints)!=0);
            r.Collect(sender.rightHand,(flags & Flags.RightHandJoints)!=0);
            Receive(sender.leftHand.isTracked,sender.rightHand.isTracked);
        }

        void Receive(bool leftTracked,bool rightTracked)
        {
            double now=Time.realtimeSinceStartupAsDouble;
            lastUpdate=now;
            left=l.Decode(trackingSpace,leftTracked,false,epoch,now,Time.frameCount);
            right=r.Decode(trackingSpace,rightTracked,true,rightEpoch,now,Time.frameCount);
        }

        void OnApplicationFocus(bool focused) { if (!focused) ResetHands(); }
        void OnApplicationPause(bool value) { paused = value; if (paused) ResetHands(); }

        void ResetHands()
        {
            ++epoch; ++rightEpoch;
            l.Reset(); r.Reset();
            left = right = default;
        }

        void OnDisable() => Disconnect();

        void Disconnect()
        {
            if (system != null)
            {
                system.updatedHands -= OnHands;
                system.trackingLost -= OnLost;
                system = null;
                runtime = null;
            }
            ResetHands();
        }
    }
}
