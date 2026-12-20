using UnityEngine;

namespace Darklight
{
    public sealed class DarklightMenuBackdrop : MonoBehaviour
    {
        UnityEngine.UI.Image scenery;
        readonly UnityEngine.UI.Image[] embers=new UnityEngine.UI.Image[8];
        bool animatedScenery;
        bool revealPending;
        float revealStart = -1f;
        DarklightTitleFracture fracture, shards;
        int crackStage;

        public static int CrackStage(DarklightProgress save)
        {
            if (save == null || save.completed) return 0;
            return Mathf.Clamp(save.chapter + (save.checkpoint >= 3 ? 1 : 0), 0, 10);
        }

        public void QueueLegacyReveal() => revealPending = true;

        void PrepareFracture()
        {
            if (fracture != null) return;
            shards = CreateFractureLayer("Fragmentos do Eclipse");
            fracture = CreateFractureLayer("Rachaduras do Eclipse");
        }

        DarklightTitleFracture CreateFractureLayer(string name)
        {
            var layer = new GameObject(name, typeof(RectTransform), typeof(DarklightTitleFracture));
            var rect = layer.GetComponent<RectTransform>();
            rect.SetParent(transform, false);
            rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0, 1);
            rect.anchoredPosition = Vector2.zero;
            rect.sizeDelta = new Vector2(640, 360);
            var graphic = layer.GetComponent<DarklightTitleFracture>();
            graphic.raycastTarget = false;
            graphic.enabled = false;
            return graphic;
        }

        void PresentFracture(string panel, bool unlocked)
        {
            if (panel != "Main")
            {
                // A quick visit to options must not consume the reveal before the first fracture.
                if(revealStart>=0f && Time.unscaledTime-revealStart<.48f)revealPending=true;
                revealStart = -1f;
                crackStage = 0;
                SetFractureVisible(false);
                return;
            }

            if (unlocked && revealPending)
            {
                revealPending = false;
                PrepareFracture();
                shards.UseScene(DarklightCrimsonMenu.Artwork("SceneMain") ?? DarklightCrimsonMenu.Artwork("MoonLake"));
                // The shards and rifts must cover the unlocked scenery during the reveal.
                shards.transform.SetAsLastSibling();
                fracture.transform.SetAsLastSibling();
                revealStart = Time.unscaledTime;
                UpdateFracture();
                return;
            }

            if (revealStart >= 0f) return;
            crackStage = unlocked ? 0 : CrackStage(DarklightProgress.Load());
            if (crackStage == 0)
            {
                SetFractureVisible(false);
                return;
            }
            PrepareFracture();
            UpdateFracture();
        }

        void SetFractureVisible(bool visible)
        {
            if (shards != null) shards.enabled = visible;
            if (fracture != null) fracture.enabled = visible;
        }

        void UpdateFracture()
        {
            if (fracture == null) return;
            bool reduced = DarklightCampaign.Instance?.ReducedFlashes == true;
            if (revealStart < 0f)
            {
                fracture.enabled = crackStage > 0;
                shards.enabled = false;
                if (fracture.enabled) fracture.Draw(crackStage, -1, reduced);
                return;
            }

            float elapsed = Time.unscaledTime - revealStart;
            if (elapsed >= 1.65f)
            {
                revealStart = -1f;
                crackStage = 0;
                SetFractureVisible(false);
                return;
            }
            if (elapsed >= .48f && shards.elapsed < .48f)
                DarklightCampaign.Instance?.AudioDirector?.Play("impact-impactMetal_heavy",
                    DarklightAudioCategory.Interface, .23f, pitch: .76f);
            SetFractureVisible(true);
            shards.Draw(0, elapsed, reduced);
            fracture.Draw(10, elapsed, reduced);
        }
        UnityEngine.UI.Image legacy, guardian;
        readonly UnityEngine.UI.Image[] motes=new UnityEngine.UI.Image[18];

        static Sprite Illustration(Texture2D texture)
        {
            return Sprite.Create(texture,new Rect(0,0,texture.width,texture.height),
                new Vector2(.5f,.5f),100,0,SpriteMeshType.FullRect);
        }

        bool PrepareLegacy()
        {
            if(legacy!=null)return true;
            var tree=DarklightDeliveryAssets.Load<Texture2D>("Darklight/Menu/Crimson/LegacyScene");
            var pose=DarklightDeliveryAssets.Load<Texture2D>("Darklight/FabiusStories/FabiusStoriesV3_Idle_NE");
            if(tree==null||pose==null)return false;
            legacy=Layer("ArvoreDoLegado",0,0,640,360,Illustration(tree));
            guardian=Layer("Deus das Histórias",6,72,245,245,Illustration(pose));
            guardian.transform.SetParent(legacy.transform,false);
            for(int i=0;i<motes.Length;i++)
            {
                int size=i%4==0?2:1;
                motes[i]=Layer("Lume "+i,0,0,size,size,null);
                motes[i].transform.SetParent(legacy.transform,false);
            }
            return true;
        }

        void Illuminate(float time)
        {
            float wave=.5f+.5f*Mathf.Sin(time*.91f);
            guardian.color=new Color(.88f+.1f*wave,1,.94f+.06f*wave);
            legacy.color=new Color(.96f,.93f+.07f*wave,.97f);
            for(int i=0;i<motes.Length;i++)
            {
                float phase=Mathf.Repeat(time*(.043f+.009f*(i%5))+i*.618f,1);
                float x=(i<7?63+i*21:435+(i*53)%178)+Mathf.Sin(phase*6+i)*9;
                float y=(i<7?279:235)-phase*(105+i%6*18);
                motes[i].rectTransform.anchoredPosition=new Vector2(Mathf.Round(x),-Mathf.Round(y));
                motes[i].color=new Color(1,.84f,.4f,.76f*Mathf.Sin(phase*Mathf.PI));
            }
        }

        void OnDisable()
        {
            revealStart = -1f;
            crackStage = 0;
            SetFractureVisible(false);
        }

        void OnDestroy()
        {
            if(legacy!=null)Destroy(legacy.sprite);
            if(guardian!=null)Destroy(guardian.sprite);
        }
        UnityEngine.UI.Image Layer(string name,float x,float y,float w,float h,Sprite sprite)
        {
            var r=new GameObject(name,typeof(RectTransform),typeof(UnityEngine.UI.Image)).GetComponent<RectTransform>();
            r.SetParent(transform,false);r.anchorMin=r.anchorMax=r.pivot=new Vector2(0,1);r.anchoredPosition=new Vector2(x,-y);r.sizeDelta=new Vector2(w,h);
            var image=r.GetComponent<UnityEngine.UI.Image>();image.raycastTarget=false;image.sprite=sprite;return image;
        }
        public void Initialize()
        {
            scenery=Layer("Paisagem da interface",0,0,640,360,null);
            for(int i=0;i<embers.Length;i++)
                embers[i]=Layer("Brasa "+i,0,0,1,1,null);
        }
        public void ShowPanel(string panel)
        {
            bool unlocked=panel=="Main"&&DarklightProgress.LegacyTitleUnlocked&&PrepareLegacy();
            PresentFracture(panel, unlocked);
            if(legacy!=null)legacy.gameObject.SetActive(unlocked);
            scenery.enabled=!unlocked;
            if(unlocked)
            {
                animatedScenery=false;
                foreach(var ember in embers)ember.enabled=false;
                Illuminate(0);
                return;
            }
            string key=panel switch
            {
                "Main"=>"SceneMain", "Pause"=>"ScenePause", "LoadGames"=>"SceneLoad",
                "Credits"=>"SceneCredits", "Weapons"=>"SceneArsenal",
                "Transformations"=>"SceneForms", "Training"=>"SceneArena", "Options"=>"SceneOptions",
                _=>"MoonLake"
            };
            scenery.sprite=DarklightCrimsonMenu.Artwork(key)??DarklightCrimsonMenu.Artwork("MoonLake");
            scenery.color=scenery.sprite!=null?Color.white:new Color(.023f,.014f,.033f);
            animatedScenery=panel=="Main"||panel=="Weapons"||panel=="Transformations"||panel=="Credits";
            foreach(var ember in embers)ember.enabled=animatedScenery;
        }
        void Update()
        {
            if (revealStart >= 0 || crackStage > 0) UpdateFracture();
            if(legacy!=null&&legacy.gameObject.activeSelf)
            {
                if(DarklightCampaign.Instance?.ReducedFlashes!=true)Illuminate(Time.unscaledTime);
                return;
            }
            if(!animatedScenery)return;
            bool reduced=DarklightCampaign.Instance?.ReducedFlashes==true;
            float time=Time.unscaledTime;
            for(int i=0;i<embers.Length;i++)
            {
                var ember=embers[i];
                float phase=Mathf.Repeat((reduced?0:time)*.06f+i*.146f,1);
                float x=(i<4?34:523)+i%4*24+Mathf.Round(Mathf.Sin(phase*6+i)*6);
                ember.rectTransform.anchoredPosition=new Vector2(x,-Mathf.Round(322-phase*91));
                ember.color=new Color(.94f,.23f,.31f,Mathf.Sin(phase*Mathf.PI)*.47f);
            }
        }
    }
}
