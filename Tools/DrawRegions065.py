"""Original localized environmental pixels; deterministic, 4x3 frames, top-first."""
from pathlib import Path
from PIL import Image, ImageDraw
import math, uuid, json, hashlib
ROOT=Path(__file__).resolve().parents[1]
OUT=ROOT/'Assets/Darklight/Resources/Darklight/PixelFX'
QA=ROOT.parent/'qa-veil065/regions'
COLORS=[(177,194,218),(91,192,205),(205,158,114),(99,217,184),(177,200,114),(177,179,229),(153,184,167),(204,132,93),(159,140,224),(220,105,144)]
NAMES=['ash currents','signal traces','incense curls','conduit charge','pollen leaves','stellar meridian','crypt breath','corona cinders','mineral drift','ritual orbit']
def frame(region,f):
 im=Image.new('RGBA',(64,64));d=ImageDraw.Draw(im);r,g,b=COLORS[region];t=f/12*math.tau
 def ink(a=180):return(r,g,b,a)
 for k in range(7):
  phase=t+k*1.71
  x=int(12+(k*11)%42+3*math.sin(phase));y=int(11+(k*7-f*2)%42)
  a=105+int(45*(.5+.5*math.sin(phase)))
  if region in (0,6):
   d.line([(x,y+3),(x+1,y+1),(x+3,y)],fill=ink(a),width=1);d.point((x+2,y+1),fill=ink(a+25))
  elif region==1:
   x=9+k*7;y=int(22+9*math.sin(phase*.65));d.line([(x,y+7),(x,y),(x+2,y)],fill=ink(a),width=1);d.point((x,y),fill=ink(195))
  elif region==2:
   pts=[(int(22+k*3+3*math.sin(phase+j*.7)),48-j*3-k) for j in range(8)]
   d.line(pts,fill=ink(70+k*9),width=1)
  elif region==3:
   if k<3:
    y=20+k*12;pts=[(10,y),(18,y+int(2*math.sin(phase))),(23,y-3),(28,y+3),(33,y-2),(39,y),(49,y)]
    d.line(pts,fill=ink(120+k*15),width=1);d.point((23,y-3),fill=ink(205))
    x=10+((f+4*k)%12)*3;d.line([(x,y-1),(x+1,y),(x,y+1)],fill=ink(234))
  elif region==4:
   d.point((x,y),fill=ink(a+30))
   if k<3:d.polygon([(x,y),(x+3,y-2),(x+5,y-1),(x+2,y+1)],fill=ink(a));d.point((x+2,y),fill=(217,214,154,165))
  elif region==5:
   x=int(32+20*math.cos(phase));y=int(32+11*math.sin(phase));d.point((x,y),fill=ink(195));d.point((x-1,y),fill=ink(110))
   if k<2:d.line([(x,y-2),(x,y+2)],fill=ink(135));d.line([(x-2,y),(x+2,y)],fill=ink(135))
  elif region==7:
   d.line([(x,y+3),(x+1,y)],fill=ink(a),width=1);d.point((x+1,y),fill=(226,179,120,175))
  elif region==8:
   d.polygon([(x,y-3),(x+2,y),(x,y+3),(x-1,y)],fill=ink(a));d.line([(x,y-2),(x,y)],fill=(197,192,241,185))
  else:
   x=int(32+21*math.cos(phase));y=int(32+9*math.sin(phase));d.line([(x-2,y+1),(x,y),(x+1,y-2)],fill=ink(a+25),width=1)
 return im

def main():
 OUT.mkdir(parents=True,exist_ok=True);QA.mkdir(parents=True,exist_ok=True)
 review=Image.new('RGB',(1280,520),(17,20,29));rd=ImageDraw.Draw(review);manifest=[]
 for region in range(10):
  sheet=Image.new('RGBA',(256,192));key=f'region065-{region+1:02d}'
  for f in range(12):sheet.paste(frame(region,f),((f%4)*64,(f//4)*64))
  path=OUT/(key+'.png');sheet.save(path)
  meta=path.with_suffix('.png.meta')
  if not meta.exists():meta.write_text('fileFormatVersion: 2\nguid: '+uuid.uuid4().hex+'\nTextureImporter:\n  mipmaps:\n    enableMipMap: 0\n  isReadable: 0\n  textureSettings:\n    filterMode: 0\n    aniso: 1\n    wrapU: 1\n    wrapV: 1\n  maxTextureSize: 512\n  textureCompression: 0\n  alphaIsTransparency: 1\n  textureType: 0\n  sRGBTexture: 1\n',encoding='utf8')
  # All twelve complete cells shown against charcoal; no protected sprite edits.
  cx=(region%5)*256;cy=(region//5)*260
  review.paste(sheet,(cx,cy+30),sheet);rd.text((cx+7,cy+8),key+' '+NAMES[region],fill=(216,219,228))
  alphas=[frame(region,f).getchannel('A') for f in range(12)]
  assert all(a.getbbox() and a.getextrema()[1]<=205 for a in alphas)
  manifest.append({'key':key,'frames':12,'size':[256,192],'sha256':hashlib.sha256(path.read_bytes()).hexdigest(),'theme':NAMES[region]})
 review.save(QA/'lot.png');(QA/'animated-manifest.json').write_text(json.dumps(manifest,indent=2))
 print('10 sheets, 120 frames, alpha <=205, point/clamp metas; review:',QA/'lot.png')
if __name__=='__main__':main()
