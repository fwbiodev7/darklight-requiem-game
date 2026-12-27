using System;
using UnityEngine;

namespace Darklight
{
    internal static class DarklightThunderBank
    {
        [Serializable] sealed class Layout { public int[] cells = null; }
        static readonly string[] Names = {"S","SW","W","NW","N","NE","E","SE","Legacy"};
        static readonly int[] Boots = {843,842,842,844,843,842,841,842};
        static readonly int[] Heights = {568,568,567,568,568,567,566,567};
        static readonly Sprite[][] Poses = new Sprite[9][];
        static readonly int[] Walk = {1,2,3,0};
        static int[] cells;
        internal static Sprite Portrait => Get(0,0);
        internal static bool Ready => Portrait != null;
        internal static Sprite Legacy(int i) => Get(8,i);

        static Sprite Get(int d,int i)
        {
            if (Poses[d] != null && Poses[d][i] != null) return Poses[d][i];
            if (cells == null)
            {
                var data = DarklightDeliveryAssets.Load<TextAsset>("Darklight/Divine/layout");
                if (data == null) return null;
                cells = JsonUtility.FromJson<Layout>(data.text).cells;
            }
            if (cells?.Length != 104*7) return null;
            var texture = DarklightDeliveryAssets.Load<Texture2D>("Darklight/Divine/"+Names[d]);
            if (texture == null) return null;
            float height = 1, offset = 0;
            if (d < 8)
            {
                if (!DarklightStoriesBank.TryRevealPose(0,d,out var normal)) return null;
                float unit = normal.rect.height/976f/normal.pixelsPerUnit;
                height = Heights[d]*unit;
                offset = normal.pivot.y/normal.pixelsPerUnit - (976-Boots[d])*unit;
            }
            var poses = new Sprite[d==8 ? 8 : 12];
            for(int n=0;n<poses.Length;n++)
            {
                int k=(12*d+n)*7;
                int x=cells[k], bottom=cells[k+3], w=cells[k+2]-x, h=bottom-cells[k+1];
                float ppu=cells[k+6]/height;
                var pivot=new Vector2((cells[k+4]-x)/(float)w,(bottom-cells[k+5]+offset*ppu)/h);
                poses[n]=Sprite.Create(texture,new Rect(x,texture.height-bottom,w,h),pivot,ppu,0,SpriteMeshType.FullRect);
                poses[n].name=d==8 ? "DivineLegacy_"+n : "FabiusThunder_"+d+"_"+n;
            }
            Poses[d]=poses;
            return poses[i];
        }

        internal static Sprite Resolve(int d, CombatModel model, bool moving, float stride, out int frame)
        {
            float t=model.StateTime;
            frame=model.State switch {
                CombatState.Dead => 11, CombatState.Hurt => 10, CombatState.Parry => 9,
                CombatState.Dodge => 8,
                CombatState.Attack when model.Attack != null =>
                    model.ActiveThisTick ? 6 : t<model.Attack.startup*.5f ? 4 :
                    t<model.Attack.startup ? 5 : t<model.Attack.startup+model.Attack.active ? 6 : 7,
                CombatState.Neutral when moving => Walk[Mathf.Clamp((int)(stride*4),0,3)],
                _ => 0
            };
            return Get(d,frame);
        }
    }

    // Sample four persistent renderers with the pose clock. Re-presenting the same
    // tick (pause, hit stop or camera refresh) can never enqueue a second strike.
    internal sealed class DarklightThunderEffects
    {
        static readonly string[] Keys={"thunder-trail","thunder-strike","thunder-ground","thunder-dodge"};
        // Hammer head centres relative to the stance axis in units of idle height.
        static readonly float[] HeadX={.006f,-.184f,-.342f,-.35f,-.025f,.31f,.37f,.33f};
        readonly SpriteRenderer[] layers = new SpriteRenderer[4];
        Vector3 contact;
        int serial=-1;
        float contactTime;
        public void Clear()
        {
            serial=-1;
            for(int i=0;i<4;i++) Hide(i);
        }

        void Hide(int i)
        {
            var r=layers[i];
            if(r!=null && r.enabled) { r.enabled=false; r.sprite=null; }
        }

        public void Present(SpriteRenderer actor,CombatModel model,int d,int pose)
        {
            if(pose<4 || pose>8) { Clear(); return; }
            float t=model.StateTime;
            Vector3 feet=actor.transform.position;
            float height=DarklightThunderBank.Portrait.bounds.size.y*actor.transform.lossyScale.y;
            bool back=d>=3 && d<=5;
            int order=actor.sortingOrder;
            float angle=Mathf.Atan2(model.Facing.y,model.Facing.x)*Mathf.Rad2Deg;
            if(pose==8)
            {
                serial=-1;
                Hide(0); Hide(1); Hide(2);
                Draw(actor,3,t/CombatModel.DodgeDuration,feet+Vector3.up*height*.23f,1.35f,angle,order+1);
                return;
            }
            Hide(3);
            float start=model.Attack.startup;
            float swing=(t-start*.42f)/(start*.58f+model.Attack.active);
            Draw(actor,0,swing,feet+new Vector3(HeadX[d]*.65f,.38f)*height,1.9f,angle,order+(back?-1:1));
            if(pose==6 && serial!=model.AttackSerial)
            {
                serial=model.AttackSerial;
                contactTime=t;
                contact=feet+Vector3.right*(HeadX[d]*height);
            }
            if(serial!=model.AttackSerial) { Hide(1); Hide(2); return; }
            float progress=(t-contactTime)/.4f;
            Draw(actor,1,progress,contact,3f,0,order+(back?-2:2));
            Draw(actor,2,progress,contact,1.9f,0,order+3);
        }

        void Draw(SpriteRenderer actor,int i,float phase,Vector3 position,float size,float angle,int order)
        {
            if(phase<0 || phase>=1) { Hide(i); return; }
            var r=layers[i];
            if(r==null)
            {
                r=layers[i]=new GameObject(Keys[i]).AddComponent<SpriteRenderer>();
                r.transform.SetParent(actor.transform.parent,false);
            }
            bool reduced=DarklightCampaign.Instance?.ReducedFlashes==true;
            r.sprite=DarklightPixelFXBank.Frame065(Keys[i],(int)(phase*12));
            r.sortingLayerID=actor.sortingLayerID;
            r.sortingOrder=order;
            r.transform.SetPositionAndRotation(position,Quaternion.Euler(0,0,angle));
            r.transform.localScale=Vector3.one*(size*(reduced?.74f:1f));
            r.color=new Color(1,1,1,reduced?.45f:1f);
            r.enabled=r.sprite!=null;
        }
    }
}
