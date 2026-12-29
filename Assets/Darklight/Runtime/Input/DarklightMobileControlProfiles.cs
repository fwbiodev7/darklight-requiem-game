using System;
using System.Collections.Generic;
using UnityEngine;

namespace Darklight
{
    [Serializable] public sealed class DarklightMobileControl
    {
        public string id;
        public Vector2 center;
        public float size=1,opacity=.82f,deadzone=.16f;
        public bool hidden,floating,positioned;
    }
    [Serializable] public sealed class DarklightMobileControlProfile
    {
        public bool leftHanded,hideAim=true;
        public List<DarklightMobileControl> controls=new();
        public DarklightMobileControl Find(string id)=>controls.Find(x=>x!=null&&x.id==id);
    }
    /// <summary>UI preferences only: never reads or writes campaign progress.</summary>
    [Serializable] public sealed class DarklightMobileControlProfiles
    {
        public const string PreferenceKey="Darklight.Touch.Controls.v2";
        public const int Version=2;
        public int version=Version,selected;
        public DarklightMobileControlProfile[] profiles={new(),new(),new()};
        public DarklightMobileControlProfile Current=>profiles[Mathf.Clamp(selected,0,2)];
        public static DarklightMobileControlProfiles Load()
        {
            try
            {
                var result=JsonUtility.FromJson<DarklightMobileControlProfiles>(PlayerPrefs.GetString(PreferenceKey,""));
                if(result!=null&&result.version==Version&&result.profiles?.Length==3)
                {result.Sanitize();return result;}
            }
            catch(ArgumentException) { }
            return new DarklightMobileControlProfiles();
        }
        public void Save(){Sanitize();PlayerPrefs.SetString(PreferenceKey,JsonUtility.ToJson(this));PlayerPrefs.Save();}
        public void ResetCurrent(){profiles[Mathf.Clamp(selected,0,2)]=new DarklightMobileControlProfile();}
        public void Sanitize()
        {
            selected=Mathf.Clamp(selected,0,2);
            for(int i=0;i<3;i++)
            {
                profiles[i]??=new DarklightMobileControlProfile();profiles[i].controls??=new();
                var seen=new HashSet<string>();
                profiles[i].controls.RemoveAll(x=>x==null||string.IsNullOrEmpty(x.id)||!seen.Add(x.id));
                foreach(var c in profiles[i].controls)
                {
                    c.center=new Vector2(Finite(c.center.x,0,1),Finite(c.center.y,0,1));
                    c.size=Finite(c.size,.7f,1.8f);c.opacity=Finite(c.opacity,.2f,1);c.deadzone=Finite(c.deadzone,.05f,.6f);
                }
            }
        }
        static float Finite(float value,float min,float max)=>float.IsNaN(value)||float.IsInfinity(value)?min:Mathf.Clamp(value,min,max);
        public static Rect Bounds(DarklightMobileControl c,Vector2 safeSize,Vector2 baseSize,bool mirrored)
        {
            Vector2 size=Vector2.Max(Vector2.one*48,baseSize*Mathf.Clamp(c.size,.7f,1.8f));
            size=Vector2.Min(size,Vector2.Max(Vector2.zero,safeSize-Vector2.one*.02f));
            Vector2 center=Vector2.Scale(c.center,safeSize);if(mirrored)center.x=safeSize.x-center.x;
            center=new Vector2(Mathf.Clamp(center.x,size.x*.5f+.01f,safeSize.x-size.x*.5f-.01f),Mathf.Clamp(center.y,size.y*.5f+.01f,safeSize.y-size.y*.5f-.01f));
            return new Rect(center-size*.5f,size);
        }
        public static bool Overlap(Rect a,Rect b)=>a.Overlaps(b)&&Mathf.Min(a.xMax,b.xMax)-Mathf.Max(a.xMin,b.xMin)>4&&Mathf.Min(a.yMax,b.yMax)-Mathf.Max(a.yMin,b.yMin)>4;
    }
}
