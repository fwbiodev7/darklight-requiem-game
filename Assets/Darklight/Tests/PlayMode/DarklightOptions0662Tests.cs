#if UNITY_EDITOR
using System;
using System.Collections;
using System.IO;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace Darklight.Tests
{
    public sealed class DarklightOptions0662Tests
    {
        DarklightCampaign game;
        string output;
        int frame;
        T Get<T>(string name)=>(T)typeof(DarklightCampaign).GetField(name,BindingFlags.NonPublic|BindingFlags.Instance).GetValue(game);
        void Call(string method,params object[] args)=>typeof(DarklightCampaign).GetMethod(method,BindingFlags.NonPublic|BindingFlags.Instance).Invoke(game,args);
        void Select(int i)=>Call("Activate",i);
        void Shot(string name=null)
        {
            if(output==null)return;
            DarklightNativeCapture.Screen(Path.Combine(output,(name??("step-"+(frame++).ToString("D3")))+".png"));
        }
        static Vector2 ScreenPoint(RectTransform r,float x,float y)=>RectTransformUtility.WorldToScreenPoint(null,r.TransformPoint(new Vector3(x,y)));
        [UnityTest]
        public IEnumerator SettingsNavigateScrollAndPersist()
        {
            var root=Environment.GetEnvironmentVariable("DARKLIGHT_QA0662");
            if(!string.IsNullOrEmpty(root)){output=Path.Combine(root,"Options");Directory.CreateDirectory(output);}
            using var storage=DarklightProgress.IsolateStorageForTests(Path.Combine(Application.dataPath,"../work/options-tests",Guid.NewGuid().ToString(),"isolated.json"));
            bool silent=DarklightAutomation.Silent;
            var bg=InputSystem.settings.backgroundBehavior;
            var edit=InputSystem.settings.editorInputBehaviorInPlayMode;
            InputSystem.settings.backgroundBehavior=InputSettings.BackgroundBehavior.IgnoreFocus;
            InputSystem.settings.editorInputBehaviorInPlayMode=InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
            var mouse=InputSystem.AddDevice<Mouse>();var pad=InputSystem.AddDevice<Gamepad>();
            var keys=InputSystem.AddDevice<Keyboard>();var screen=InputSystem.AddDevice<Touchscreen>();
            try{
                DarklightAutomation.Silent=true;
                yield return SceneManager.LoadSceneAsync("Assets/Darklight/Scenes/DarklightCampaign.unity");yield return null;yield return null;
                game=DarklightCampaign.Instance;
                game.PreviewPanel("Main");yield return null;yield return null;Shot("main");yield return null;
                game.PreviewPanel("Options");yield return null;
                Assert.IsTrue(game.SettingsOpen0662);Assert.IsTrue(DarklightCombatLab.Instance.Paused);
                for(int i=0;i<6;i++){
                    Select(i);yield return null;
                    var rows=Get<RectTransform>("rowsArea");
                    Assert.That(rows.childCount,Is.GreaterThan(0));
                    Assert.That(rows.gameObject.activeInHierarchy,Is.True);
                    Assert.That(Get<float>("offset"),Is.Zero);
                    Shot();yield return null;
                }
                Select(2);yield return null;
                int last=Get<int>("footer")-1;
                float max=Get<float>("range");Assert.Greater(max,200);
                var viewport=Get<RectTransform>("clipArea");
                Vector2 pos=ScreenPoint(viewport,152,-100);
                for(int i=0;i<16;i++){
                    InputSystem.QueueStateEvent(mouse,new MouseState{position=pos,scroll=new Vector2(0,-120)});
                    yield return null;yield return null;Shot();
                }
                Assert.That(Get<float>("offset"),Is.EqualTo(max),"mouse wheel");
                InputSystem.QueueStateEvent(mouse,new MouseState{position=pos});yield return null;
                InputSystem.QueueStateEvent(keys,new KeyboardState(Key.Home));yield return null;yield return null;
                Assert.Zero(Get<float>("offset"),"keyboard Home");
                InputSystem.QueueStateEvent(keys,new KeyboardState(Key.End));yield return null;yield return null;
                Assert.AreEqual(last,Get<int>("selection"));Assert.AreEqual(max,Get<float>("offset"));
                InputSystem.QueueStateEvent(keys,new KeyboardState());yield return null;
                InputSystem.QueueStateEvent(pad,new GamepadState{leftStick=Vector2.up});yield return null;yield return null;
                Assert.AreEqual(last-1,Get<int>("selection"),"gamepad");
                InputSystem.QueueStateEvent(pad,new GamepadState());yield return null;yield return null;
                InputSystem.QueueStateEvent(pad,new GamepadState{leftStick=Vector2.down});yield return null;yield return null;
                Assert.AreEqual(last,Get<int>("selection"));InputSystem.QueueStateEvent(pad,new GamepadState());yield return null;
                for(int i=0;i<6;i++){
                    void Touch(UnityEngine.InputSystem.TouchPhase phase,float y)=>InputSystem.QueueStateEvent(screen,new TouchState{touchId=i+1,position=ScreenPoint(viewport,200,y),phase=phase});
                    Touch(UnityEngine.InputSystem.TouchPhase.Began,-10);yield return null;yield return null;
                    Touch(UnityEngine.InputSystem.TouchPhase.Moved,-210);yield return null;yield return null;
                    Touch(UnityEngine.InputSystem.TouchPhase.Ended,-210);yield return null;yield return null;Shot();
                }
                Assert.Zero(Get<float>("offset"),"touch drag");
                var rail=Get<RectTransform>("scrollRail");
                InputSystem.QueueStateEvent(mouse,new MouseState{position=ScreenPoint(rail,4,-235),buttons=1});yield return null;yield return null;
                InputSystem.QueueStateEvent(mouse,new MouseState{position=ScreenPoint(rail,4,-235)});yield return null;yield return null;
                Assert.AreEqual(max,Get<float>("offset"),"scrollbar");
                Select(6);yield return null;Call("ApplySettings");
                Assert.Greater(Get<float>("deadline"),0);
                typeof(DarklightCampaign).GetField("deadline",BindingFlags.Instance|BindingFlags.NonPublic).SetValue(game,.0001f);
                yield return null;yield return null;Assert.Zero(Get<float>("deadline"));
                Select(4);yield return null;bool before=DarklightSettings0662.Current.combo;
                Select(8);yield return null;Shot();
                Assert.AreEqual(before,DarklightSettings0662.Current.combo);
                Select(Get<int>("footer")+2);yield return null;Shot();
                Assert.AreEqual(!before,DarklightSettings0662.Current.combo);
                DarklightSettings0662.Current.combo=before;
                DarklightSettings0662.Boot();Assert.AreEqual(!before,DarklightSettings0662.Current.combo);
                Select(8);yield return null;Select(Get<int>("footer")+3);yield return null;
                Assert.AreEqual(!before,DarklightSettings0662.Current.combo,"cancel");
                game.PreviewCampaign();yield return null;
                Assert.IsTrue(game.TryEquipCosmetic(2));yield return null;yield return null;
                var hammer=DarklightCampaign.HammerIcon;Assert.NotNull(hammer);
                Assert.AreEqual(hammer,Get<Image>("weaponIcon").sprite);
                game.PreviewPanel("Weapons");yield return null;yield return null;Shot("hammer");
                Assert.AreEqual(hammer,Get<Image>("gothicWeaponArt").sprite);
                game.PreviewCampaign();game.TryEquipCosmetic(0);yield return null;yield return null;
                Assert.AreNotEqual(hammer,Get<Image>("weaponIcon").sprite);
            }
            finally{
                foreach(var d in new InputDevice[]{mouse,keys,screen,pad})InputSystem.RemoveDevice(d);
                InputSystem.settings.backgroundBehavior=bg;InputSystem.settings.editorInputBehaviorInPlayMode=edit;
                DarklightAutomation.Silent=silent;
            }
        }
    }
}
#endif
