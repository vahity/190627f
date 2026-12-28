using UnityEngine;
namespace Titan.Awakening
{
    [System.Serializable]
    public sealed class Duel
    {
        public int ataMaximum=1500,playerMaximum=100;
        public int quick=12,mid=30,full=50;
        public int punch=17,slam=22,stomp=12,charge=14,sweep=10,boulder=15;
        public int Boss {get;private set;}
        public int Player {get;private set;}
        public bool Ended=>Boss==0 || Player==0;
        public int Falls {get;private set;}
        public void Reset(){Boss=ataMaximum;Player=playerMaximum;Falls=0;}
        public void HurtBoss(float amount)
        {
            if(Ended)return;
            int before=Boss;
            int points=Mathf.RoundToInt(amount<.5f?Mathf.Lerp(quick,mid,amount*2):Mathf.Lerp(mid,full,amount*2-1));
            Boss=Mathf.Max(0,Boss-points);
            if(before>ataMaximum*.7f && Boss<=ataMaximum*.7f)Falls++;
            if(before>ataMaximum*.35f && Boss<=ataMaximum*.35f)Falls++;
        }
        public bool ConsumeFall()
        {
            if(Falls==0)return false;
            Falls--;return true;
        }
        public void HurtPlayer(StoneKing.Move move,bool rushing)
        {
            if(Ended)return;
            int amount=rushing?charge:move switch {StoneKing.Move.Hammer=>punch,StoneKing.Move.Slam=>slam,
                StoneKing.Move.Quake=>stomp,StoneKing.Move.Scythe=>sweep,_=>boulder};
            Player=Mathf.Max(0,Player-amount);
        }
    }
}
