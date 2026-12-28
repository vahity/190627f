using UnityEngine;

namespace Titan.Awakening
{
    // Stable scene identifier shared by all LODs of the same solid.
    [DisallowMultipleComponent]
    public sealed class PracticeTarget : MonoBehaviour
    {
        public string stableId;
        public Collider surface;
        public Substance kind;
        public BreakBay bay;
        public Collider trunk;
        public bool walkOver;
        public KiaModule module;
        Quaternion start,finish;
        float fall;
        public bool Broken { get; private set; }
        void Awake()
        {
            start=transform.localRotation;
            enabled=false;
        }
        public void Break(EmberHit hit)
        {
            if(module){module.Fracture(hit.point);return;}
            if(bay)
            {
                bay.Breach(hit);
                if(kind!=Substance.Cypress || Broken)return;
            }
            if(Broken) return;
            Broken=true;
            if(trunk)trunk.enabled=false;
            surface.enabled=false;
            if(kind==Substance.Cypress || kind==Substance.Column)
            {
                var d=Vector3.ProjectOnPlane(hit.direction,Vector3.up);
                if(d.sqrMagnitude<.01f) d=Vector3.forward;
                finish=Quaternion.AngleAxis(88,Vector3.Cross(Vector3.up,d.normalized))*start;
                fall=.001f; enabled=true;
            }
            else gameObject.SetActive(false);
        }
        void Update()
        {
            if(fall<=0) return;
            fall=Mathf.Min(1,fall+Time.deltaTime*.74f);
            transform.localRotation=Quaternion.Slerp(start,finish,fall*fall);
            if(fall>=1) { fall=0; surface.enabled=true; enabled=false; }
        }
        public void Restore()
        {
            if(trunk)trunk.enabled=true;
            if(bay) bay.Restore();
            if(!Broken) return;
            gameObject.SetActive(true); fall=0; Broken=false; enabled=false;
            transform.localRotation=start; surface.enabled=true;
        }
    }
}
