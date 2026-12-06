"""Browser smoke test against actual local HTTP server; no GPU or remote AI."""
import tempfile
import threading
from pathlib import Path
from http.server import ThreadingHTTPServer
from PIL import Image
from playwright.sync_api import sync_playwright
from server import SpriteStudioHandler

def main():
    srv=ThreadingHTTPServer(("127.0.0.1",0),SpriteStudioHandler)
    threading.Thread(target=srv.serve_forever,daemon=True).start()
    url=f"http://127.0.0.1:{srv.server_address[1]}"
    try:
        with tempfile.TemporaryDirectory() as d, sync_playwright() as p:
            fixture=Path(d)/"jarvis_fixture.png"
            im=Image.new("RGBA",(32,32))
            im.putpixel((8,12),(24,195,82,255));im.save(fixture)
            browser=p.chromium.launch(headless=True)
            page=browser.new_page(viewport={"width":1440,"height":900})
            errors=[]
            page.on("pageerror",lambda exc: errors.append(str(exc)))
            page.goto(url+"/forge")
            page.locator("#roster .unit").first.wait_for()
            page.locator("#action").select_option("Caminhada")
            page.locator("#plan").click()
            page.wait_for_function("document.querySelectorAll('#phases > div').length === 8")
            assert page.locator("#rules").inner_text()
            page.goto(url+"/jarvis")
            page.locator("#source option").first.wait_for(state="attached")
            page.locator("#upload").set_input_files(str(fixture))
            page.wait_for_function("document.querySelector('#status').textContent.includes('importada')")
            page.locator("#run").click()
            page.wait_for_function("document.querySelector('#status').textContent.includes('Diagnóstico concluído')",timeout=20000)
            assert page.locator("#metrics").inner_text().find("Pixels visíveis")>=0
            assert page.locator("#reportLink").is_visible()
            page.goto(url+"/asset-lab")
            page.locator("#character option").first.wait_for(state="attached")
            page.locator("#mode").select_option("fx")
            page.locator("#kind").select_option("arcane")
            page.locator("#run").click()
            page.wait_for_function("document.querySelector('#status').textContent.includes('Candidato produzido')",timeout=20000)
            assert page.locator("#download").is_visible()
            sheet=Path(d)/"sheet.png"
            im=Image.new("RGBA",(128,64))
            for i in range(8):im.putpixel((i%4*32+8,i//4*32+12),(24,195,82,255))
            im.save(sheet)
            page.goto(url+"/pixel-engine")
            page.locator("#upload").set_input_files(str(sheet))
            page.wait_for_function("document.querySelector('#sourceStatus').textContent.includes('importada')")
            page.locator("#run").click()
            page.wait_for_function("document.querySelector('#status').textContent.includes('Processamento concluído')",timeout=20000)
            assert page.locator("#zip").is_visible()
            assert page.locator("#clips .clip").count()==2
            assert "64×64" in page.locator("#spec").inner_text()
            assert not errors,errors
            browser.close()
        print("Browser smoke OK: Forge plan, Jarvis real pixel inspection, offline VFX and ZIP")
    finally:
        srv.shutdown();srv.server_close()
if __name__=="__main__": main()
