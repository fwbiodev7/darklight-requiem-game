using UnityEngine;
namespace Darklight
{
    public sealed class DarklightNPCView : MonoBehaviour
    {
        public Sprite[] frames;
        SpriteRenderer art;int direction;
        DarklightIdleMotion idle;
        void Awake(){art=GetComponent<SpriteRenderer>();}
        void LateUpdate()
        {
            var lab=DarklightCombatLab.Instance;if(lab==null||frames==null||frames.Length<8)return;
            Vector3 foot=transform.position;
            Vector2 delta=lab.Player.transform.position-foot;
            if(delta.sqrMagnitude<36&&delta.sqrMagnitude>.1f)direction=DarklightCharacterView.DirectionIndex(delta);
            art.sprite=frames[direction];
            idle.Present(art,true,lab.CombatDelta,DarklightIdleMotion.Profile.Quiet);
            art.sortingOrder=DarklightSorting.OrderForY(foot.y);
        }
    }
}
