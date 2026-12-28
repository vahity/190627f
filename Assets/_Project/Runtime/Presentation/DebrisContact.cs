using UnityEngine;
namespace Titan.Awakening
{
    public sealed class DebrisContact : MonoBehaviour
    {
        public CombatSound sound;
        bool played;
        void OnEnable()=>played=false;
        void OnCollisionEnter()
        {
            if(played || !sound)return;
            played=true;
            sound.Play(sound.RockBreak,transform.position,.27f,false,0,1.37f);
        }
    }
}
