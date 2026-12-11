using System.Collections;
using System.IO;
using UnityEngine;
namespace Darklight
{
    // Explicit delivery preview; absent this switch the player's campaign is untouched.
    public sealed partial class DarklightDeliveryCapture : MonoBehaviour
    {
        // Capture the actual world and Canvas without depending on a visible Windows swap chain.
        void Capture(string path)=>DarklightNativeCapture.Screen(path);
        IEnumerator Start()
        {
            string[] args=System.Environment.GetCommandLineArgs();
            int approved=System.Array.IndexOf(args,"--requiem-approved-capture");
            if(approved>=0&&approved+1<args.Length)
            {
                bool interiors = System.Array.IndexOf(args, "--requiem-approved-interiors") >= 0;
                bool firstMapInteriors = System.Array.IndexOf(args, "--requiem-first-map-interiors") >= 0;
                bool weather = System.Array.IndexOf(args, "--requiem-weather-capture") >= 0;
                yield return CaptureApproved(args[approved+1], interiors, firstMapInteriors, weather);
                yield break;
            }
            int crystals=System.Array.IndexOf(args,"--requiem-crystal-capture");
            if(crystals>=0&&crystals+1<args.Length){yield return CaptureCrystalsNative(args[crystals+1]);yield break;}
            int headFix=System.Array.IndexOf(args,"--requiem-head-fix-capture");
            if(headFix>=0&&headFix+1<args.Length){yield return CaptureHeadFix(args[headFix+1]);yield break;}
            int userSheets=System.Array.IndexOf(args,"--requiem-user-sheets-capture");
            if(userSheets>=0&&userSheets+1<args.Length){yield return CaptureUserSheets(args[userSheets+1]);yield break;}
            bool upgrade=System.Array.IndexOf(args,"--requiem-upgrade-capture")>=0;
            bool maps=upgrade||System.Array.IndexOf(args,"--requiem-map-capture")>=0;
            int index=System.Array.IndexOf(args,upgrade?"--requiem-upgrade-capture":maps?"--requiem-map-capture":"--requiem-capture");
            if(index<0||index+1>=args.Length)yield break;string path=args[index+1];Directory.CreateDirectory(path);
            while(!UnityEngine.Rendering.SplashScreen.isFinished)yield return null;
            yield return new WaitForSecondsRealtime(.6f);yield return new WaitForEndOfFrame();
            Capture(Path.Combine(path,"menu.png"));yield return new WaitForSecondsRealtime(.4f);
            // Preview starts a fresh in-memory game without writing to the user's save slot.
            for(int chapter=0;chapter<(maps?6:1);chapter++)
            {
                DarklightCampaign.Instance.PreviewChapter(chapter);
                yield return new WaitForSecondsRealtime(.8f);yield return new WaitForEndOfFrame();
                Capture(Path.Combine(path,maps?"capitulo-"+(chapter+1)+".png":"vespera.png"));yield return new WaitForSecondsRealtime(.4f);
            }
            if(upgrade)
            {
                var game=DarklightCampaign.Instance;var lab=DarklightCombatLab.Instance;
                game.PreviewChapter(0);yield return new WaitForSecondsRealtime(.4f);
                var body=lab.Player.GetComponent<Rigidbody2D>();body.position=game.Map.Arenas[0]+Vector2.left*2.5f;Physics2D.SyncTransforms();
                yield return new WaitForSecondsRealtime(1.2f);
                var enemy=Object.FindAnyObjectByType<DarklightEnemy>();
                if(enemy!=null){body.position=(Vector2)enemy.transform.position-Vector2.right;Physics2D.SyncTransforms();yield return new WaitForSecondsRealtime(.6f);lab.Player.Model.Tick(.01f,new CombatInput{lightPressed=true,aim=Vector2.right});}
                yield return new WaitForSecondsRealtime(.075f);yield return new WaitForEndOfFrame();
                Capture(Path.Combine(path,"combate.png"));yield return new WaitForSecondsRealtime(.4f);
                for(int mode=0;mode<3;mode++)
                {
                    game.PreviewChapter(0);yield return null;game.Progress.mp3Unlocked=true;game.Resonance.Select(mode);lab.Player.GetComponent<HealthSystem>().TakeDamage(25);game.TryActivatePower();
                    yield return new WaitForSecondsRealtime(.45f);yield return new WaitForEndOfFrame();
                    Capture(Path.Combine(path,"poder-"+mode+".png"));yield return new WaitForSecondsRealtime(.35f);
                }
                game.PreviewChapter(0);yield return null;game.Progress.mp3Unlocked=true;game.PreviewPanel("MP3");
                yield return new WaitForSecondsRealtime(.25f);yield return new WaitForEndOfFrame();
                Capture(Path.Combine(path,"mp3.png"));yield return new WaitForSecondsRealtime(.35f);
                game.PreviewPanel("Options");yield return new WaitForSecondsRealtime(.25f);yield return new WaitForEndOfFrame();
                Capture(Path.Combine(path,"opcoes.png"));yield return new WaitForSecondsRealtime(.35f);
                // Export each existing screen for the artist, using only a disposable in-memory campaign.
                game.NewGame();yield return new WaitForSecondsRealtime(.25f);yield return new WaitForEndOfFrame();
                Capture(Path.Combine(path,"menu-Dialogue.png"));
                game.Progress.mp3Unlocked=true;game.Progress.points=3;
                foreach(string screen in new[]{"Main","ConfirmNew","Pause","Skills","Inventory","Journal","MP3","Options","Controls","BindingDevice","Death","Ending","ChapterSelect","Credits"})
                {
                    game.PreviewPanel(screen);yield return new WaitForSecondsRealtime(.25f);yield return new WaitForEndOfFrame();
                    Capture(Path.Combine(path,"menu-"+screen+".png"));
                }
                game.PreviewPanel("Controls",10);yield return new WaitForSecondsRealtime(.25f);yield return new WaitForEndOfFrame();
                Capture(Path.Combine(path,"menu-Controls-rolagem.png"));
                for(int ending=1;ending<=2;ending++)
                {
                    game.Progress.ending=ending;game.PreviewPanel("Victory");yield return new WaitForSecondsRealtime(.25f);yield return new WaitForEndOfFrame();
                    Capture(Path.Combine(path,"menu-Victory-"+ending+".png"));
                }
                game.Progress.mp3Unlocked=false;game.PreviewPanel("MP3");yield return new WaitForSecondsRealtime(.25f);yield return new WaitForEndOfFrame();
                Capture(Path.Combine(path,"menu-MP3-bloqueado.png"));
            }
            File.WriteAllText(Path.Combine(path,"abertura.txt"),"Product="+Application.productName+"\nScene="+gameObject.scene.name+"\nHUD="+(DarklightCombatLab.Instance.PixelHUD!=null));Application.Quit();
        }

        IEnumerator CaptureWeather(string output)
        {
            if (!DarklightProgress.HasIsolatedTestStorage)
                throw new System.InvalidOperationException("Weather QA requires --darklight-isolated-session.");
            var game = DarklightCampaign.Instance;
            var lab = DarklightCombatLab.Instance;
            string folder = Path.Combine(output, "climatizacao");
            Directory.CreateDirectory(folder);
            var format = System.Globalization.CultureInfo.InvariantCulture;
            var timing = new System.Text.StringBuilder("phase,enabled,frames,mean_ms,p95_ms,particles,fog_layers,rain_planes\n");
            int[] phases = { 0, 4, 8 };
            foreach (int chapter in phases)
            {
                game.PreviewChapter(chapter);
                yield return new WaitForSecondsRealtime(.6f);
                lab.SetPaused(true);
                var atmosphere = DarklightAtmosphereController.Current;
                if (atmosphere == null) throw new System.InvalidOperationException($"Weather missing on {chapter + 1:00}");
                atmosphere.SetIntensity(DarklightAtmosphereController.DefaultIntensity, false);
                foreach (bool enabled in new[] { false, true })
                {
                    atmosphere.SetEffectsEnabled(enabled);
                    yield return new WaitForSecondsRealtime(.4f);
                    DarklightNativeCapture.Screen(Path.Combine(folder, $"fase-{chapter + 1:00}-{(enabled ? "com" : "sem")}-clima.png"), true);
                    for (int i = 0; i < 25; i++) yield return null;
                    var samples = new float[120];
                    double total = 0;
                    for (int i = 0; i < samples.Length; i++)
                    {
                        yield return null;
                        samples[i] = Time.unscaledDeltaTime * 1000;
                        total += samples[i];
                    }
                    System.Array.Sort(samples);
                    string mean = (total / samples.Length).ToString("F3", format);
                    string p95 = samples[Mathf.CeilToInt(samples.Length * .95f) - 1].ToString("F3", format);
                    timing.AppendLine($"{chapter + 1},{enabled},{samples.Length},{mean},{p95},{atmosphere.ActiveParticleCount},{atmosphere.ActiveFogLayerCount},{atmosphere.ActiveRainPlaneCount}");
                }
                lab.SetPaused(false);
            }
            File.WriteAllText(Path.Combine(folder, "quadros.csv"), timing.ToString());
            File.WriteAllText(Path.Combine(folder, "condicoes.txt"),
                $"{Screen.width}x{Screen.height}; {SystemInfo.processorType}; {SystemInfo.graphicsDeviceName}; " +
                $"{SystemInfo.graphicsDeviceType}; vSync={QualitySettings.vSyncCount}; cap={Application.targetFrameRate}; " +
                $"qualidade={DarklightRemaster.QualityLevel}; camara e atores parados; sem garantia de desempenho durante combate.");
        }

        IEnumerator CaptureApproved(string output, bool interiors, bool firstMapInteriors, bool weather)
        {
            Directory.CreateDirectory(output);
            void CaptureFrame(string path)=>DarklightNativeCapture.Screen(path,true);
            string receipt=Path.Combine(output,"execucao.txt");
            while(!UnityEngine.Rendering.SplashScreen.isFinished)yield return null;
            var game=DarklightCampaign.Instance;
            if(DarklightProgress.HasIsolatedTestStorage)
            {
                new DarklightProgress{chapter=2,level=4}.Save();
                new DarklightProgress{chapter=2,level=5}.Save();
                game.PreviewPanel("Main");
            }
            yield return new WaitForSecondsRealtime(.65f);
            CaptureFrame(Path.Combine(output,"menu-Main.png"));
            for(int chapter=0;chapter<10;chapter++)
            {
                game.PreviewChapter(chapter);
                yield return new WaitForSecondsRealtime(.40f);
                var scenery=GameObject.Find(DarklightApprovedMaps.Scenery);
                if(!game.Map.Approved||scenery==null)
                    throw new System.InvalidOperationException($"Mapa antigo ativo na fase {chapter+1}.");
                CaptureFrame(Path.Combine(output,$"fase-{chapter+1:00}.png"));
                if(chapter==0)
                {
                    var world=DarklightCombatLab.Instance.WorldCamera.targetTexture;
                    File.AppendAllText(receipt,$"Render interno {world.width} × {world.height}; "+
                        $"camadas do piso {game.Map.Art.floorDetails?.Length??0}\n");
                }
                var floors = game.Map.Art.floorDetails ?? System.Array.Empty<DarklightFloorDetail>();
                if ((interiors && System.Array.Exists(floors, detail => detail.baseLayer)) ||
                    (firstMapInteriors && chapter == 0))
                {
                    var player = DarklightCombatLab.Instance.Player;
                    var body = player.GetComponent<Rigidbody2D>();
                    for (int area = 0; area < game.Map.Arenas.Length; area++)
                    {
                        Vector2 point = game.Map.SafeSpawn(game.Map.Arenas[area]);
                        body.position = point;
                        body.linearVelocity = Vector2.zero;
                        player.transform.position = point;
                        Physics2D.SyncTransforms();
                        yield return new WaitForSecondsRealtime(1.2f);
                        CaptureFrame(Path.Combine(output, $"fase-{chapter + 1:00}-arena-{area + 1:00}.png"));
                    }
                    File.AppendAllText(receipt, $"Fase {chapter + 1:00}: {game.Map.Arenas.Length} arenas capturadas.\n");
                }
                File.AppendAllText(receipt,$"{chapter+1:00}: {game.Map.Art.title}; fundo aprovado em jogo\n");
            }
            if (weather) yield return CaptureWeather(output);
            game.PreviewChapter(0);
            foreach(var panel in new[]{"Pause","Weapons","Transformations","Options","LoadGames","Credits","Death","Training"})
            {
                game.PreviewPanel(panel,panel=="Transformations"?1:0);
                yield return new WaitForSecondsRealtime(.48f);
                CaptureFrame(Path.Combine(output,$"menu-{panel}.png"));
            }
            game.PreviewChapter(2);
            game.Atlas.TryOpen();
            yield return new WaitForSecondsRealtime(.4f);
            CaptureFrame(Path.Combine(output,"menu-Atlas.png"));
            game.Atlas.SetSchematic(true);
            yield return null;
            CaptureFrame(Path.Combine(output,"menu-Atlas-tracado.png"));
            game.Atlas.CloseMap();
            foreach(bool fromTitle in new[]{true,false})
            {
                game.PreviewApprovedLoading(fromTitle);
                yield return new WaitForSecondsRealtime(.45f);
                CaptureFrame(Path.Combine(output,fromTitle?"menu-Loading.png":"menu-Loading-capitulo.png"));
                game.EndApprovedLoadingPreview();
            }
            File.AppendAllText(receipt,"Capturas concluídas.\n");
            Application.Quit();
        }
    }
}

