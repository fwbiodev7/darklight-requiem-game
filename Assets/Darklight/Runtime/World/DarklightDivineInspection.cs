#if UNITY_STANDALONE_WIN
using System;
using System.Collections;
using System.IO;
using UnityEngine;

namespace Darklight
{
    // Opt-in Windows inspection only. Never launch a preview on the active profile.
    public sealed class DarklightDivineInspection : MonoBehaviour
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Launch()
        {
            var args=Environment.GetCommandLineArgs();
            if(Array.IndexOf(args,"--divine-smoke")<0 || !DarklightProgress.HasIsolatedTestStorage ||
                Array.IndexOf(args,"-darklightSilent")<0)return;
            var runner=new GameObject("Divine inspection");
            DontDestroyOnLoad(runner);
            runner.AddComponent<DarklightDivineInspection>();
        }

        static void Require(bool value,string check)
        {
            if(!value)throw new InvalidOperationException("Inspection failed: "+check);
            Debug.Log("DIVINE_CHECK "+check);
        }

        // Only called by the opt-in standalone inspection with an isolated, silent profile.
        IEnumerator InspectRelease(DarklightCampaign game,DarklightCombatLab lab,string output)
        {
            deadline=Time.realtimeSinceStartup+180;
            for(int i=0;i<8;i++)yield return null;
            Require(Application.version=="0.6.6.5-pre","version "+Application.version);
            Require(!game.Active && UnityEngine.Object.FindFirstObjectByType<DarklightTouchOverlay>()==null,"desktop startup without touch");
            DarklightNativeCapture.Screen(Path.Combine(output,"menu.png"));
            game.NewGame();
            yield return null;
            float until=Time.realtimeSinceStartup+45;
            while((!game.Active||game.PhaseLoading)&&Time.realtimeSinceStartup<until)
            {
                game.AdvanceDialogue();
                yield return null;
            }
            Require(game.Active&&game.Progress.chapter==0,"chapter loaded");
            game.Progress.Save();
            var loaded=DarklightProgress.Load();
            Require(loaded!=null && loaded.chapter==game.Progress.chapter && loaded.level==game.Progress.level,"isolated save reload");
            Require(game.TryEquipCosmetic(2) && DarklightProgress.ReadCosmetic()==2,"Thunder loadout persisted");
            var player=lab.Player;
            var body=player.GetComponent<Rigidbody2D>();
            var origin=body.position;
            for(int i=0;i<12;i++)
            {
                DarklightNavigation.SafeStep(body,Vector2.down*.045f);
                yield return null;
            }
            Require(Vector2.Distance(origin,body.position)>.08f,"movement");
            var face=Array.Find(lab.PixelHUD.GetComponentsInChildren<UnityEngine.UI.Image>(),i=>i.name=="Fábio");
            Require(face!=null && face.sprite==DarklightCampaign.SkinFace(2,0),"desktop Thunder portrait");
            player.Model.TriggerAttack(player.loadout.heavy,Vector2.right);
            bool lightning=false;
            until=Time.realtimeSinceStartup+3;
            while(Time.realtimeSinceStartup<until)
            {
                yield return null;
                var strike=player.transform.Find("thunder-strike");
                var visible=strike!=null?strike.GetComponent<SpriteRenderer>():null;
                if(!lightning && visible!=null && visible.enabled && visible.gameObject.activeInHierarchy && visible.sprite!=null && visible.sprite.name.StartsWith("thunder-bolt-"))
                {
                    lightning=true;
                    DarklightNativeCapture.Screen(Path.Combine(output,"thunder.png"));
                }
                if(lightning && player.Model.State==CombatState.Neutral)break;
            }
            Require(lightning&&player.Model.State==CombatState.Neutral,"hammer discharge and recovery");
            foreach(int variant in new[]{1,2,3})
            {
                int skin=variant==3?1:0;
                int form=variant==1?1:2;
                game.PreviewChapter(0);
                Require(game.TryEquipCosmetic(skin),"skin "+skin);
                yield return null;yield return null;
                player.ResetModel();
                game.Progress.preferredForm=form;
                game.Blood.Set(100);
                Require(game.TryTransformPlayer(),"transform "+skin);
                until=Time.realtimeSinceStartup+8;
                while(game.Transforming&&Time.realtimeSinceStartup<until)yield return null;
                yield return null;yield return null;
                Require(!game.Transforming&&game.PresentedForm==form && face.sprite==DarklightCampaign.SkinFace(skin,form),"transformed portrait "+skin);
                DarklightNativeCapture.Screen(Path.Combine(output,"form-"+variant+".png"));
            }
        }

        float deadline;
        void Update(){if(deadline>0 && Time.realtimeSinceStartup>deadline)Application.Quit(4);}

        IEnumerator Start()
        {
            deadline=Time.realtimeSinceStartup+100;
            var args=Environment.GetCommandLineArgs();
            string root=Path.GetFullPath(args[Array.IndexOf(args,"--darklight-isolated-session")+1]);
            string output=File.ReadAllText(Path.Combine(root,"active-session.txt")).Trim();
            yield return null;
            var lab=DarklightCombatLab.Instance;
            var game=DarklightCampaign.Instance;
            if(lab==null || game==null || !DarklightThunderBank.Ready){Application.Quit(2);yield break;}
            if(Array.IndexOf(args,"--divine-consolidated")>=0)
                yield return InspectRelease(game,lab,output);
            for(int d=0;d<8;d++)if(DarklightThunderBank.Legacy(d)==null){Application.Quit(5);yield break;}
            foreach(var key in new[]{"thunder-trail","thunder-strike","thunder-ground","thunder-dodge"})
                for(int n=0;n<12;n++)if(DarklightPixelFXBank.Frame065(key,n)==null){Application.Quit(6);yield break;}
            foreach(int chapter in new[]{4,6})
            {
                game.PreviewChapter(chapter);
                yield return null;
                if(!game.TryEquipCosmetic(2)||game.DivineSanctuary!=(chapter==4?0:1)){Application.Quit(3);yield break;}
                var player=lab.Player;
                Vector2 p=game.DivineSanctuaryPoint+Vector2.down;
                player.GetComponent<Rigidbody2D>().position=p;
                player.transform.position=p;
                var follow=lab.WorldCamera.GetComponent<DarklightLabCamera>();
                if(follow!=null)follow.enabled=false;
                lab.WorldCamera.transform.position=(Vector3)p+new Vector3(0,1,-10);
                yield return null;
                lab.SetPaused(true);
                for(int f=0;f<6;f++)yield return null;
                var body=player.transform.Find("FabioVisual").GetComponent<SpriteRenderer>();
                if(body.sprite==null||!body.sprite.name.StartsWith("FabiusThunder_")){Application.Quit(7);yield break;}
                DarklightNativeCapture.Screen(Path.Combine(output,"map-"+(chapter+1)+".png"));
                lab.SetPaused(false);
            }
            var overlay=DarklightTouchOverlay.Install(lab.PixelHUD,true);
            if(overlay==null){Application.Quit(8);yield break;}
            for(int f=0;f<12;f++)yield return null;
            string touch=Path.Combine(output,"touch-simulation.png");
            var canvas=overlay.GetComponent<Canvas>();
            using(var session=new DarklightNativeCapture.FrameSession(1280,720))
            {
                canvas.renderMode=RenderMode.ScreenSpaceCamera;
                canvas.worldCamera=GameObject.Find("CameraDeCaptura").GetComponent<Camera>();
                canvas.planeDistance=1;
                overlay.SimulateLayoutForTests(new Vector2(1280,720),new Rect(0,0,1280,720));
                Canvas.ForceUpdateCanvases();
                session.RenderFrame();
                var previous=RenderTexture.active;
                RenderTexture.active=session.Target;
                var pixels=new Texture2D(1280,720,TextureFormat.RGB24,false);
                pixels.ReadPixels(new Rect(0,0,1280,720),0,0);
                pixels.Apply();
                File.WriteAllBytes(touch,pixels.EncodeToPNG());
                RenderTexture.active=previous;
                Destroy(pixels);
                canvas.renderMode=RenderMode.ScreenSpaceOverlay;
            }
            Debug.Log("DIVINE_INSPECTION 48 FX, 8 relics, chapters 05/07, Thunder, Windows overlay: "+File.Exists(touch));
            Application.Quit(File.Exists(touch)?0:9);
        }
    }
}
#endif
