"""Portal065 polish B, evolved from DrawPortal065.py.
Original deterministic pixel art. Writes only beside this generator by default.
Usage: python DrawPortal065.py [--out DIRECTORY]
Same 4x3, 64px cells, top-left row-major sequence; no Assets/Git/Unity writes.
"""
from pathlib import Path
from PIL import Image,ImageDraw
import argparse,math,json,hashlib
ap=argparse.ArgumentParser();ap.add_argument('--out',type=Path,default=Path(__file__).resolve().parent)
OUT=ap.parse_args().out.resolve();OUT.mkdir(parents=True,exist_ok=True)
# Pale warm light stays responsive to the runtime regional multiplicative tint.
SHADOW=(125,120,105);MID=(224,203,145);LIGHT=(255,247,219)
PAL=(SHADOW,MID,LIGHT)
def rgba(tone,a=255):return (*PAL[tone],max(0,min(255,round(a))))
def ellipse_point(a,r,ry,cx=32,cy=45):return (round(cx+math.cos(a)*r),round(cy+math.sin(a)*ry))
def star(d,x,y,a=245):
 d.line((x-2,y,x+2,y),fill=rgba(1,a*.65));d.line((x,y-2,x,y+2),fill=rgba(1,a*.65));d.point((x,y),fill=rgba(2,a))
def threshold(f):
 im=Image.new('RGBA',(64,64));d=ImageDraw.Draw(im);t=f/11;r=21+5*t;ry=6+2*t
 # Individually faceted ceramic tesserae form a perspective rim; floor remains clear.
 for k in range(24):
  a=k*math.tau/24;b=(k+.88)*math.tau/24
  q=[ellipse_point(a,r,ry),ellipse_point(b,r,ry),ellipse_point(b,r-3,ry-2),ellipse_point(a,r-3,ry-2)]
  d.polygon(q,fill=rgba(0,175 if k%2 else 215))
  d.line((q[0],q[1]),fill=rgba(1,220))
  if (k-f//2)%6==0:d.line((q[0],q[3]),fill=rgba(2,255))
  # Chamfered front edge creates material depth without a luminous filled disk.
  if math.sin(a)>.1:d.line((q[0][0],q[0][1]+1,q[1][0],q[1][1]+1),fill=rgba(0,195))
 # Ten tiny distinct runic glyphs; upright strokes follow the perspective ellipse.
 for k in range(10):
  a=k*math.tau/10;x,y=ellipse_point(a,r+3,ry+3)
  if x<3 or x>60:continue
  a1=235 if (k+f//3)%3 else 255
  d.line((x,y-2,x,y+2),fill=rgba(1,a1))
  if k%3==0:d.line((x-1,y-1,x+1,y+1),fill=rgba(2,a1))
  elif k%3==1:d.line((x,y-2,x+2,y-1,x,y),fill=rgba(2,a1))
  else:d.line((x-2,y,x+1,y-2),fill=rgba(2,a1))
 for k in range(4):
  a=(k/4+t*.15)*math.tau;x,y=ellipse_point(a,r+1,ry+1);star(d,x,y,230)
 return im
def footsteps(f):
 im=Image.new('RGBA',(64,64));d=ImageDraw.Draw(im);t=f/11
 for n in range(5):
  age=t*4.4-n+.24
  if not 0<age<1.65:continue
  strength=min(1,age*5)*min(1,(1.65-age)*1.5);alpha=245*strength
  side=-1 if n%2==0 else 1;x=32+side*5;y=54-n*6
  # Organic sole: tapered heel, arched waist, asymmetric ball/toe.
  shape=[(x,y+3),(x-1,y+2),(x-2,y-1),(x-2,y-4),(x-side,y-6),(x+1,y-5),(x+2,y-2),(x+1,y),(x+1,y+2)]
  d.polygon(shape,fill=rgba(0,alpha*.7));d.line(shape[:5],fill=rgba(1,alpha),width=1)
  d.line((x,y+1,x,y-1,x-1,y-3),fill=rgba(2,alpha))
  d.point((x+side,y-6),fill=rgba(2,alpha));d.point((x+side*2,y-5),fill=rgba(1,alpha*.8))
  # A curved dust wake breaks into discrete pixel sparks above the completed step.
  for k in range(6):
   u=k/5;px=x+side*round(2+u*6+math.sin(u*math.pi)*2);py=y-round(age*4+u*8)
   d.point((px,py),fill=rgba(1,alpha*(1-u)*.85))
   if k<3:d.point((px-side,py+1),fill=rgba(0,alpha*.5))
  if age>.4:star(d,x+side*6,y-round(age*6),alpha*.85)
 return im
def convergence(f):
 im=Image.new('RGBA',(64,64));d=ImageDraw.Draw(im);t=f/11
 # Eight flowing filaments contract only around the border, never through the figure.
 for k in range(8):
  a=k*math.tau/8+.13*t;pts=[]
  for j in range(15):
   u=j/14;angle=a-.48*(1-u)+.12*math.sin(u*math.pi)
   r=30-6*t-3*u;ry=26-3*t-2*u
   x=round(32+math.cos(angle)*r);y=round(30+math.sin(angle)*ry)
   pts.append((x,y))
  d.line(pts,fill=rgba(0,175))
  d.line([(x+(-1 if x<32 else 1),y) for x,y in pts[2:]],fill=rgba(1,210))
  d.line(pts[7:],fill=rgba(2,250))
  x,y=pts[-1];star(d,x,y,255)
  for j in [2,5]:
   x,y=pts[j];d.point((x+(-2 if x<32 else 2),y+2),fill=rgba(1,145))
 # Maintain a generous untouched oval for head/torso even at final convergence.
 for y in range(10,53):
  for x in range(20,45):
   if ((x-32)/12)**2+((y-31)/21)**2<1:im.putpixel((x,y),(0,0,0,0))
 return im
keys={'threshold':threshold,'footsteps':footsteps,'convergence':convergence};sheets=[];evidence=[]
for key,draw in keys.items():
 sheet=Image.new('RGBA',(256,192))
 for f in range(12):sheet.alpha_composite(draw(f),((f%4)*64,(f//4)*64))
 path=OUT/f'portal065-{key}.png';sheet.save(path);sheets.append(sheet)
 evidence.append(dict(key=path.stem,size=sheet.size,frames=12,columns=4,rows=3,cell=64,sha256=hashlib.sha256(path.read_bytes()).hexdigest(),palette=PAL))
grid=Image.new('RGB',(768,218),(19,22,32));gd=ImageDraw.Draw(grid)
for n,(key,sheet) in enumerate(zip(keys,sheets)):
 gd.text((n*256+5,5),key+' / polish B',fill=(244,230,194));grid.paste(sheet,(n*256,23),sheet)
grid.resize((1536,436),Image.Resampling.NEAREST).save(OUT/'lot.png')
(OUT/'manifest.json').write_text(json.dumps(dict(version='B',sheets=evidence,review='Pending human/runtime review. Original pixel art; no antialiasing, filtering or blur. Existing runtime tint preserved through pale three-tone light palette.'),indent=2))
print(f'Wrote three sheets, generator-local preview and manifest in {OUT}')
