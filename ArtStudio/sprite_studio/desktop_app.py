"""Forge desktop host: local embedded WebView2, no external browser or fixed port."""
import argparse, os, sys, logging, threading, traceback, json
from pathlib import Path
from urllib.request import build_opener, ProxyHandler
from http.server import ThreadingHTTPServer

STUDIO=Path(__file__).resolve().parent
ROOT=STUDIO.parent.parent
LOG=ROOT/"Forge-desktop.log"

def configure():
    os.chdir(STUDIO)
    # pythonw.exe has no console streams; HTTP logging still needs writable streams.
    if sys.stdout is None:sys.stdout=open(LOG,"a",encoding="utf-8",buffering=1)
    if sys.stderr is None:sys.stderr=sys.stdout
    local=ROOT/"models_engine"
    existing=Path.home()/".gemini"/"antigravity"/"scratch"/"darklight_art_studio"/"local_sd"
    os.environ.setdefault("DARKLIGHT_LOCAL_SD_ROOT",str(local if (local/"models").is_dir() else existing))
    original=Path.home()/"Documents"/"Codex"/"2026-10-10"/"f"/"darklight-requiem-main"/"Assets"/"Darklight"/"Resources"/"Darklight"
    os.environ.setdefault("DARKLIGHT_RESOURCES_ROOT",str(original))
    for p in ("web/workshop.html","web/workshop.js","web/pixel_editor.html","web/pixel_editor.js","server.py"):
        if not (STUDIO/p).is_file():raise RuntimeError("Arquivo ausente: "+p+". Extraia todo o pacote.")

def start_backend():
    import server
    # OS chooses free port atomically. No conflict with previous installations.
    srv=ThreadingHTTPServer(("127.0.0.1",0),server.SpriteStudioHandler)
    srv.daemon_threads=True
    thread=threading.Thread(target=srv.serve_forever,daemon=True)
    thread.start()
    url="http://127.0.0.1:"+str(srv.server_address[1])
    opener=build_opener(ProxyHandler({}))
    try:
        for path,marker in (("/workshop","FORGE WORKSHOP"),("/pixel-editor","PIXEL EDITOR"),("/workshop.js","refreshJobs"),("/pixel-editor.js","fromJob")):
            with opener.open(url+path,timeout=15) as r:
                if r.status!=200 or marker not in r.read().decode("utf-8"):raise RuntimeError("Rota incorreta: "+path)
        logging.info("Backend local pronto em %s",url)
    except Exception:
        srv.shutdown();srv.server_close();raise
    return srv,url

def main():
    args=argparse.ArgumentParser();args.add_argument("--self-test",action="store_true");args.add_argument("--window-test",action="store_true");a=args.parse_args()
    logging.basicConfig(filename=str(LOG),level=logging.INFO,format="%(asctime)s %(levelname)s %(message)s",encoding="utf-8")
    configure()
    srv,url=start_backend()
    try:
        if a.self_test:
            import webview
            import PIL,numpy
            print(json.dumps({"ok":True,"url":url,"routes_checked":4,"gui_imported":True}))
            return
        import webview
        webview.settings["ALLOW_DOWNLOADS"]=True
        webview.settings["OPEN_EXTERNAL_LINKS_IN_BROWSER"]=False
        window=webview.create_window("DARKLIGHT FORGE // JARVIS WORKSHOP",url+"/workshop",width=1440,height=900,min_size=(900,640),background_color="#040a13",confirm_close=True)
        if a.window_test:
            def verify():
                try:
                    title=window.evaluate_js("document.title")
                    if "Workshop" not in title:raise RuntimeError("Unexpected desktop title: "+str(title))
                    (ROOT/"desktop-window-test.ok").write_text(title,encoding="utf-8")
                except Exception:logging.exception("Desktop window smoke test")
                finally:window.destroy()
            window.events.loaded += verify
        # All pages, editor and exports stay in a real desktop window.
        webview.start(gui="edgechromium",debug=False,private_mode=False,storage_path=str(ROOT/"desktop_profile"))
    finally:
        try:
            import server
            server.JARVIS_CORE.persistent.stop()
        except Exception:logging.exception("Shutdown")
        srv.shutdown();srv.server_close()
    if a.window_test and not (ROOT/"desktop-window-test.ok").is_file():raise RuntimeError("Desktop window not verified")

if __name__=="__main__":
    try:main()
    except Exception as exc:
        logging.exception("Falha de inicializacao")
        if "--self-test" in sys.argv or "--window-test" in sys.argv:raise
        if os.name=="nt":
            import ctypes
            ctypes.windll.user32.MessageBoxW(None,str(exc)+"\n\nConsulte Forge-desktop.log na pasta do aplicativo. WebView2 Runtime deve estar instalado.","DARKLIGHT FORGE",0x10)
        sys.exit(1)
