using UnityEngine;

namespace Darklight
{
    // Authored strip. Each registration mark is the painted point on the ground,
    // not the centre of the branching silhouette. No runtime texture generation.
    internal static class DarklightThunderBoltAtlas
    {
        static readonly Sprite[] Frames = new Sprite[18];
        static readonly int[] Contacts = {
            125,374,640,889,1150,1412,
            124,377,643,890,1149,1406,
            124,374,639,891,1149,1409
        };
        static readonly int[] Bottom = {328,671,1016};
        static readonly int[] Top = {6,346,688};

        internal static Sprite Frame(int variant,int frame)
        {
            int row = Mathf.Clamp(variant,0,2);
            int col = Mathf.Clamp(frame,0,5);
            int n = row*6 + col;
            if (Frames[n] != null) return Frames[n];
            var sheet = DarklightDeliveryAssets.Load<Texture2D>("Darklight/Divine/Bolt20");
            if (sheet == null || sheet.width != 1536 || sheet.height != 1024) return null;
            int x=col*256, height=Bottom[row]-Top[row]+3;
            var rect=new Rect(x,sheet.height-Bottom[row]-3,256,height);
            var pivot=new Vector2((Contacts[n]-x)/256f,3f/height);
            var sprite=Sprite.Create(sheet,rect,pivot,height,0,SpriteMeshType.FullRect);
            sprite.name="thunder-bolt-"+row+"-"+col;
            return Frames[n]=sprite;
        }
    }
}
