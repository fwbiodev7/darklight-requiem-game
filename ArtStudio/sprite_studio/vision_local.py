"""Optional CPU llama.cpp multimodal adapter; advisory only, no automatic approvals."""
import os,base64,io,json
from urllib.request import Request,build_opener,ProxyHandler,HTTPRedirectHandler
from PIL import Image

class NoRedirect(HTTPRedirectHandler):
    def redirect_request(self,*args,**kwargs):return None

def inspect(candidate,reference,action="",direction="",request_fn=None):
    port=os.environ.get("FORGE_VISION_PORT","")
    if not port and request_fn is None:return {"available":False,"status":"LOCAL_VLM_NOT_CONFIGURED"}
    def uri(p):
        with Image.open(p) as im:
            im=im.convert("RGBA");bg=Image.new("RGBA",im.size,"white");bg.alpha_composite(im)
            bg.thumbnail((512,512),Image.Resampling.NEAREST)
            b=io.BytesIO();bg.convert("RGB").save(b,format="PNG")
            return "data:image/png;base64,"+base64.b64encode(b.getvalue()).decode("ascii")
    try:
        prompt=("Compare image 1 (approved character reference) and image 2 (candidate game sprite). "
          "Describe differences in face/hair, skin color, outfit, silhouette, hands, weapon and direction. "
          "Distinguish a legitimate action pose from identity changes. Say uncertain when unclear. "
          "Do not give a numerical score, do not approve. Requested action: "+action+"; direction: "+direction)
        body={"model":os.environ.get("FORGE_VISION_MODEL","local"),"messages":[{"role":"user","content":[{"type":"text","text":prompt},
            {"type":"image_url","image_url":{"url":uri(reference)}},{"type":"image_url","image_url":{"url":uri(candidate)}}]}],
            "max_tokens":300,"temperature":0.1}
        if request_fn:response=request_fn(body)
        else:
            n=int(port)
            if not 1024<=n<=65535:raise ValueError("INVALID_VISION_PORT")
            req=Request(f"http://127.0.0.1:{n}/v1/chat/completions",data=json.dumps(body).encode(),headers={"Content-Type":"application/json"})
            with build_opener(ProxyHandler({}),NoRedirect()).open(req,timeout=90) as r:response=json.load(r)
        reply=response["choices"][0]["message"]["content"]
        if not isinstance(reply,str) or not reply.strip():raise ValueError("EMPTY_VISION_REPLY")
        return {"available":True,"status":"ADVISORY_ONLY","observations":reply[:4000],"human_approval_required":True}
    except (OSError,ValueError,KeyError,TypeError,IndexError) as exc:
        return {"available":False,"status":"VLM_REQUEST_FAILED","error":str(exc),"human_approval_required":True}
