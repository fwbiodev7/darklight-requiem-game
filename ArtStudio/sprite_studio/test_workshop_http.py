import json,tempfile,threading,unittest
from http.server import ThreadingHTTPServer
from urllib.request import urlopen,Request
from pathlib import Path
from unittest.mock import patch
import server

class TestWorkshopHTTP(unittest.TestCase):
    @classmethod
    def setUpClass(cls):
        cls.srv=ThreadingHTTPServer(("127.0.0.1",0),server.SpriteStudioHandler)
        cls.base="http://127.0.0.1:"+str(cls.srv.server_address[1])
        cls.thread=threading.Thread(target=cls.srv.serve_forever,daemon=True);cls.thread.start()
    @classmethod
    def tearDownClass(cls):
        cls.srv.shutdown();cls.srv.server_close();cls.thread.join(timeout=2)
    def test_pages(self):
        for path,marker in (("/workshop","FORGE WORKSHOP"),("/workshop.js","refreshJobs"),("/forge-hud.css","liveboard")):
            with urlopen(self.base+path,timeout=10) as r:
                self.assertEqual(r.status,200);self.assertIn(marker,r.read().decode())
    def test_command(self):
        with urlopen(self.base+"/api/jarvis/jobs",timeout=10) as r:
            self.assertIn("jobs",json.load(r))
    def test_combat(self):
        with tempfile.TemporaryDirectory(dir=server.BASE_DIR) as d,patch.object(server,"DATA_DIR",d):
            req=Request(self.base+"/api/workshop/combat",data=json.dumps({"action":"LightAttack"}).encode(),headers={"Content-Type":"application/json"})
            with urlopen(req,timeout=10) as r:report=json.load(r)
            self.assertTrue(report["ok"])
            self.assertTrue((Path(server.BASE_DIR)/report["zip"]).is_file())
            self.assertFalse(report["plan"]["runtime_verified"])
if __name__=="__main__":unittest.main()
