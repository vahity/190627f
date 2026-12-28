using UnityEngine;

namespace Titan
{
    public sealed class PalmLight : MonoBehaviour
    {
        public PinchInteractor right;
        public Awakening.FlightMotor motor;
        public Transform orb;
        public float height = .13f;

        void LateUpdate()
        {
            var frame = right.source.Read(true);
            bool show = motor.Diagnostic && frame.valid && frame.pinching && right.FreePinch;
            if (show) orb.position = frame.palm.position + Vector3.up * height;
            if (orb.gameObject.activeSelf != show) orb.gameObject.SetActive(show);
        }

        void OnDisable() { if (orb) orb.gameObject.SetActive(false); }
    }
}
