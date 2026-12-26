"""Original deterministic portal pixel effects; no external art or character edits."""
from pathlib import Path
from PIL import Image, ImageDraw
import math,uuid
ROOT=Path(__file__).resolve().parents[1]
OUT=ROOT/'Assets/Darklight/Resources/Darklight/PixelFX'
QA=ROOT.parent/'qa-veil065/stride'
KEYS=['threshold','footsteps','convergence']
OUT.mkdir(parents=True,exist_ok=True);QA.mkdir(parents=True,exist_ok=True)
previews=[]
for kind in KEYS:
 sheet=Image.new('RGBA',(256,192))
 for f in range(12):
  im=Image.new('RGBA',(64,64));d=ImageDraw.Draw(im);t=f/11
  pale=(215,237,255,175);bright=(255,251,230,218);dim=(131,185,228,95)
  if kind=='threshold':
   r=13+round(t*9)
   for k in range(36):
    a=k*math.tau/36
    x=32+round(math.cos(a)*r);y=43+round(math.sin(a)*r*.29)
    d.point((x,y),fill=pale if k%3 else bright)
    if k%6==0:d.line((x,y-1,x,y+1),fill=dim)
   for side in [-1,1]:
    x=32+side*round(17+t*6)
    d.line((x,38,x,40),fill=bright)
  elif kind=='footsteps':
   for n in range(4):
    age=t*4-n
    if 0<=age<=1.4:
     y=51-n*7-round(age*2);x=29 if n%2==0 else 35
     alpha=round(185*min(1,age*5)*max(0,1-age/1.4))
     d.rectangle((x-1,y-2,x+1,y),fill=(223,239,255,alpha))
     d.point((x,y+2),fill=(255,246,209,alpha))
     if age>.35:d.point((x+(-2 if n%2==0 else 2),y-4),fill=(163,203,240,alpha//2))
  else:
   for k in range(16):
    a=k*math.tau/16;radius=28-7*t
    x=32+round(math.cos(a)*radius);y=30+round(math.sin(a)*radius*.8)
    ex=32+round(math.cos(a)*(radius-2));ey=30+round(math.sin(a)*(radius-2)*.8)
    d.line((x,y,ex,ey),fill=pale if k%2 else dim)
    if k%4==0:d.point((x,y),fill=bright)
  sheet.alpha_composite(im,((f%4)*64,(f//4)*64))
 path=OUT/f'portal065-{kind}.png';sheet.save(path)
 meta=path.with_suffix('.png.meta')
 if not meta.exists():
  meta.write_text('fileFormatVersion: 2\nguid: '+uuid.uuid4().hex+'\nTextureImporter:\n  serializedVersion: 13\n  mipmaps:\n    enableMipMap: 0\n    sRGBTexture: 1\n  textureSettings:\n    serializedVersion: 2\n    filterMode: 0\n    wrapU: 1\n    wrapV: 1\n  alphaIsTransparency: 1\n  nPOTScale: 0\n  textureType: 0\n  platformSettings:\n  - serializedVersion: 4\n    buildTarget: DefaultTexturePlatform\n    maxTextureSize: 2048\n    textureFormat: -1\n    textureCompression: 0\n    overridden: 0\n')
 previews.append(sheet)
grid=Image.new('RGB',(768,220),(17,19,31));gd=ImageDraw.Draw(grid)
for i,sheet in enumerate(previews):
 grid.paste(sheet,(i*256,22),sheet);gd.text((i*256+4,5),KEYS[i],fill=(220,230,245))
grid.resize((1536,440),Image.Resampling.NEAREST).save(QA/'lot.png')
print('3 sheets, 36 frames, 256x192 RGBA; preview '+str(QA/'lot.png'))
