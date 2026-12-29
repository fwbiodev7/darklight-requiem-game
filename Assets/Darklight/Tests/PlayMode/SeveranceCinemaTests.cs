#if UNITY_EDITOR
using System;
using System.Collections;
using System.IO;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.Video;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.UI;

namespace Darklight.Tests
{
    public class SeveranceCinemaTests
    {
        [UnityTest]
        public IEnumerator DecodeAllAndRestore()
        {
            string output=Path.GetFullPath(Path.Combine(Application.dataPath,"../../qa0665/Films"));
            Directory.CreateDirectory(output);
            using var storage=DarklightProgress.IsolateStorageForTests(Path.Combine(Application.dataPath,"../work/film-tests",Guid.NewGuid().ToString(),"save.json"));
            var background=InputSystem.settings.backgroundBehavior;
            var editor=InputSystem.settings.editorInputBehaviorInPlayMode;
            InputSystem.settings.backgroundBehavior=InputSettings.BackgroundBehavior.IgnoreFocus;
            InputSystem.settings.editorInputBehaviorInPlayMode=InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
            bool silent=DarklightAutomation.Silent;
            DarklightAutomation.Silent=true;
            try
            {
                yield return SceneManager.LoadSceneAsync("Assets/Darklight/Scenes/DarklightCampaign.unity");
                yield return null;
                var game=DarklightCampaign.Instance;
                var lab=DarklightCombatLab.Instance;
                float scale=Time.timeScale;
                bool pause=lab.Paused;
                var skipFailures=new System.Collections.Generic.List<int>();
                for(int id=1;id<=8;id++)
                {
                    int done=0;
                    game.PlayStoryFilm(id,()=>done++,true);
                    var film=game.GetComponentInChildren<VideoPlayer>();
                    Assert.NotNull(film,"CS"+id);
                    float limit=Time.realtimeSinceStartup+38;
                    bool captured=false;
                    InputDevice device=null;
                    try
                    {
                    while(game.CinemaPlaying && Time.realtimeSinceStartup<limit)
                    {
                        Assert.IsTrue(lab.Paused);
                        if(!captured && film.time>.75 && film.texture!=null)
                        {
                            captured=true;
                            var text=film.transform.Find("Safe/Legenda/Pixelify").GetComponent<Text>();
                            if(id<=3||id==5||id==6)Assert.IsNotEmpty(text.text);
                            var rt=RenderTexture.GetTemporary(film.texture.width,film.texture.height,0);
                            var old=RenderTexture.active;
                            Graphics.Blit(film.texture,rt);
                            RenderTexture.active=rt;
                            var image=new Texture2D(rt.width,rt.height,TextureFormat.RGB24,false);
                            image.ReadPixels(new Rect(0,0,rt.width,rt.height),0,0);
                            image.Apply();
                            File.WriteAllBytes(Path.Combine(output,$"CS{id:00}.png"),image.EncodeToPNG());
                            UnityEngine.Object.Destroy(image);
                            if(id==1)
                            {
                                var keyboard=InputSystem.AddDevice<Keyboard>();
                                device=keyboard;
                                InputState.Change(keyboard,new KeyboardState(Key.Escape));
                            }
                            if(id==2)
                            {
                                var pad=InputSystem.AddDevice<Gamepad>();
                                device=pad;
                                InputState.Change(pad,new GamepadState().WithButton(GamepadButton.South));
                            }
                            if(id==3)
                            {
                                var touch=InputSystem.AddDevice<Touchscreen>();
                                device=touch;
                                InputSystem.QueueStateEvent(touch,new TouchState{touchId=1,phase=UnityEngine.InputSystem.TouchPhase.Began,
                                    position=new Vector2(Screen.width*.86f,Screen.height*.91f)});
                            }
                            RenderTexture.active=old;
                            RenderTexture.ReleaseTemporary(rt);
                        }
                        yield return null;
                    }
                    }
                    finally{if(device!=null)InputSystem.RemoveDevice(device);}
                    if(id<=3 && limit-Time.realtimeSinceStartup<=30f)skipFailures.Add(id);
                    Assert.IsTrue(captured,"No decoded frame CS"+id);
                    Assert.IsTrue(SeveranceCinema.Seen(id),"Film failed CS"+id);
                    Assert.AreEqual(1,done);
                    Assert.AreEqual(scale,Time.timeScale);
                    Assert.AreEqual(pause,lab.Paused);
                    game.PlayStoryFilm(id,()=>done++,true);
                    Assert.AreEqual(2,done);
                    Assert.IsFalse(game.CinemaPlaying);
                    yield return null;
                }
                Assert.IsEmpty(skipFailures,"Skip failed for CS "+string.Join(",",skipFailures));
            }
            finally
            {
                InputSystem.settings.backgroundBehavior=background;
                InputSystem.settings.editorInputBehaviorInPlayMode=editor;
                DarklightAutomation.Silent=silent;
            }
        }
    }
}
#endif
