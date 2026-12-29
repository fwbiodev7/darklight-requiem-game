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
        static readonly int[] Walk = {13,1,2,3};
        static readonly Sprite[,] NewPoses = new Sprite[8,2];
        static readonly int[] SwingAxis={221,222,221,220,220,221,218,222};
        static readonly int[] SwingBoot={401,399,400,400,396,394,396,396};
        static readonly int[] PassingCell={0,-1,6,-1,4,5,2,7};
        static readonly int[] StepAxis={225,375,200,260,220,217,240,231};

        // Complete figures including hammer and cape. Coordinates are registered
        // from the planted boots and the stance axis, preserving the normal form's scale.
        static Sprite Intermediate(int d,int index)
        {
            int slot=index-12;
            if(NewPoses[d,slot]!=null)return NewPoses[d,slot];
            bool swing=slot==0, west=!swing&&PassingCell[d]<0;
            var sheet=DarklightDeliveryAssets.Load<Texture2D>("Darklight/Divine/"+(swing?"Swing20":west?"StepWest20":"Step20"));
            if(sheet==null||!DarklightStoriesBank.TryRevealPose(0,d,out var normal))return null;
            int cell=swing?d:PassingCell[d];
            int x=west?(d==1?0:908):(cell%4)*444, y=west?0:cell/4*444;
            int w=west?(d==1?908:866):Mathf.Min(444,sheet.width-x);
            int h=west?sheet.height:Mathf.Min(444,sheet.height-y);
            float unit=normal.rect.height/976f/normal.pixelsPerUnit;
            float offset=normal.pivot.y/normal.pixelsPerUnit-(976-Boots[d])*unit;
            float ppu=(swing?393f:west?816f:382f)/(Heights[d]*unit);
            int boot=swing?SwingBoot[d]:west?(d==1?833:830):411;
            var pivot=new Vector2((swing?SwingAxis[d]:StepAxis[d])/(float)w,(h-boot+offset*ppu)/h);
            var sprite=Sprite.Create(sheet,new Rect(x,sheet.height-y-h,w,h),pivot,ppu,0,SpriteMeshType.FullRect);
            sprite.name="FabiusThunder_"+d+"_"+index;
            return NewPoses[d,slot]=sprite;
        }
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

        internal static Sprite Resolve(int d, CombatModel model, bool moving, float stride, bool braking, out int frame)
        {
            float t=model.StateTime;
            frame=model.State switch {
                CombatState.Dead => 11, CombatState.Hurt => 10, CombatState.Parry => 9,
                CombatState.Dodge => 8,
                CombatState.Attack when model.Attack != null =>
                    model.ActiveThisTick ? 6 : t<model.Attack.startup*.33f ? 4 :
                    t<model.Attack.startup*.74f ? 5 :
                    t<model.Attack.startup ? 12 : t<model.Attack.startup+model.Attack.active ? 6 : 7,
                CombatState.Neutral when moving => Walk[Mathf.Clamp((int)(stride*4),0,3)],
                CombatState.Neutral when braking => 13,
                _ => 0
            };
            return frame>=12?Intermediate(d,frame):Get(d,frame);
        }
    }

    // Sample persistent renderers with the pose clock. Re-presenting the same
    // tick (pause, hit stop or camera refresh) can never enqueue a second strike.
    internal sealed class DarklightThunderEffects
    {
        static readonly string[] Keys={"thunder-trail","thunder-strike","thunder-ground","thunder-dodge","thunder-reflection","thunder-wave","thunder-charge"};
        // Hammer head centres relative to the stance axis in units of idle height.
        static readonly float[] HeadX={.006f,-.184f,-.342f,-.35f,-.025f,.31f,.37f,.33f};
        readonly SpriteRenderer[] layers = new SpriteRenderer[Keys.Length];
        readonly DarklightThunderPresentation polish = new();
        internal static float HeadAxis(int direction) => HeadX[Mathf.Clamp(direction,0,7)];
        Vector3 contact;
        int serial=-1, variant=-1;
        float contactTime;
        public void Clear()
        {
            serial=-1;
            polish.Clear();
            for(int i=0;i<layers.Length;i++) Hide(i);
        }

        void Hide(int i)
        {
            var r=layers[i];
            if(r!=null && r.enabled) { r.enabled=false; r.sprite=null; }
        }

        public void Present(SpriteRenderer actor,CombatModel model,int d,int pose)
        {
            polish.Present(actor,model,d,pose);
            if(pose!=12 && (pose<4 || pose>8)) { serial=-1;for(int i=0;i<layers.Length;i++)Hide(i);return; }
            float t=model.StateTime;
            Vector3 feet=actor.transform.position;
            float height=DarklightThunderBank.Portrait.bounds.size.y*actor.transform.lossyScale.y;
            bool back=d>=3 && d<=5;
            int order=actor.sortingOrder;
            float angle=Mathf.Atan2(model.Facing.y,model.Facing.x)*Mathf.Rad2Deg;
            if(pose==8)
            {
                serial=-1;
                Hide(0); Hide(1); Hide(2); Hide(4); Hide(5); Hide(6);
                Vector2 velocity=model.Motion.sqrMagnitude>.01f?model.Motion.normalized:model.Facing;
                float dashAngle=Mathf.Atan2(velocity.y,velocity.x)*Mathf.Rad2Deg;
                Draw(actor,3,t/CombatModel.DodgeDuration,feet+Vector3.up*height*.23f-(Vector3)velocity*.38f,1.9f,dashAngle,order-1);
                return;
            }
            Hide(3);
            float start=model.Attack.startup;
            float swing=(t-start*.42f)/(start*.58f+model.Attack.active);
            Vector3 head=DarklightThunderPresentation.HammerHead(feet,d,height,t/start);
            Draw(actor,0,swing,head,1.5f,angle,order+(back?-1:1));
            if(pose==6 && serial!=model.AttackSerial)
            {
                serial=model.AttackSerial;
                variant=(model.AttackSerial+d)%3;
                contactTime=t;
                contact=feet+Vector3.right*(HeadX[d]*height);
            }
            if(serial!=model.AttackSerial)
            {
                Hide(1); Hide(2); Hide(4); Hide(5);
                // A small precursor stays on the hammer. No ground flash until the active window.
                Draw(actor,6,t/start,head,.85f,0,order+(back?-1:1),.72f);
                return;
            }
            Hide(6);
            float age=t-contactTime;
            float progress=age/.40f;
            // Re-strike, thinning branches, then separate embers. The brightest painted cel
            // coincides with contact even if the simulation stepped across startup.
            int cel=age<.046f?1:age<.092f?2:age<.14f?0:age<.20f?3:age<.28f?4:5;
            float fade=1-Mathf.SmoothStep(0,1,progress);
            Draw(actor,1,progress,contact,3.0f*height,0,order+(back||d==0?-2:2),fade,cel);
            Draw(actor,2,progress,contact,1.65f,0,order+3,.86f);
            bool reduced=DarklightCampaign.Instance?.ReducedFlashes==true;
            int quality=DarklightThunderPresentation.Detail;
            if(!reduced && quality>=1)
                Draw(actor,5,age/.26f,contact,1.1f+Mathf.Min(age/.26f,1)*2.2f,0,order-1,.58f*fade);
            else Hide(5);
            if(!reduced && quality>=2 && age<.21f)
            {
                float wet=DarklightGothicEclipseProfiles.ForChapter(DarklightCampaign.Instance?.Progress?.chapter??0).Wetness;
                Draw(actor,4,progress,contact,height,0,order-3,wet*.29f*fade,cel);
            }
            else Hide(4);
        }

        void Draw(SpriteRenderer actor,int i,float phase,Vector3 position,float size,float angle,int order,float alpha=1f,int cel=0)
        {
            if(phase<0 || phase>=1 || alpha<=.002f) { Hide(i); return; }
            var r=layers[i];
            if(r==null)
            {
                r=layers[i]=new GameObject(Keys[i]).AddComponent<SpriteRenderer>();
                r.transform.SetParent(actor.transform.parent,false);
            }
            bool reduced=DarklightCampaign.Instance?.ReducedFlashes==true;
            r.sprite=i==1||i==4?DarklightPixelFXBank.ThunderDischarge(variant,cel):
                DarklightPixelFXBank.Frame065(i==5?"thunder-ground":i==6?"thunder-trail":Keys[i],(int)(phase*12));
            r.sortingLayerID=actor.sortingLayerID;
            r.sortingOrder=order;
            r.transform.SetPositionAndRotation(position,Quaternion.Euler(0,0,angle));
            r.transform.localScale=i==4?new Vector3(size*.65f,-size*.31f,1):
                i==1?new Vector3(size*.59f,size,1):
                i==5?new Vector3(size,size*.43f,1):Vector3.one*(size*(reduced?.74f:1f));
            r.color=new Color(1,1,1,alpha*(reduced?.45f:1f));
            r.enabled=r.sprite!=null;
        }
    }
}
