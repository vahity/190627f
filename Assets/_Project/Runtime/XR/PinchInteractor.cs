using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit.Interactors;
using UnityEngine.XR.Interaction.Toolkit.Interactables;

namespace Titan
{
    [DefaultExecutionOrder(-200)]
    public sealed class PinchInteractor : XRBaseInteractor
    {
        public HandSource source;
        public XRGrabInteractable[] targets;
        public float reach = .055f;
        PinchIntent intent;
        public bool FreePinch => intent.Use == PinchUse.Free && !hasSelection;
        public override bool isSelectActive => intent.Use == PinchUse.Grab && allowSelect;

        void Update() => Apply(source.Read(handedness == InteractorHandedness.Right));

        public void Apply(HandFrame hand)
        {
            if (!hand.valid || !hand.pinching)
            {
                Release(hand.valid);
                if (hand.valid) transform.SetPositionAndRotation(hand.pinchPoint, hand.palm.rotation);
                return;
            }
            transform.SetPositionAndRotation(hand.pinchPoint, hand.palm.rotation);
            if (intent.Use != PinchUse.None) return;

            XRGrabInteractable best = null;
            float limit = reach * reach;
            foreach (var target in targets)
            {
                if (!target || !target.isActiveAndEnabled) continue;
                foreach (var shape in target.colliders)
                {
                    if (!shape || !shape.enabled) continue;
                    float distance = (shape.ClosestPoint(hand.pinchPoint) - hand.pinchPoint).sqrMagnitude;
                    if (distance > limit) continue;
                    best = target;
                    limit = distance;
                }
            }
            intent.Step(hand, best != null);
            if (best && !best.isSelected && interactionManager.CanSelect(this, best))
                interactionManager.SelectEnter((IXRSelectInteractor)this, best);
        }

        void Release(bool normal)
        {
            intent = default;
            if (!hasSelection) return;
            var held = interactablesSelected[0];
            if (normal) interactionManager.SelectExit(this, held);
            else interactionManager.SelectCancel(this, held);
        }

        protected override void OnDisable()
        {
            Release(false);
            base.OnDisable();
        }
    }
}
