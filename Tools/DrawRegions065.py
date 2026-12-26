"""Handcrafted B: original localized pixels, three-tone clusters, periodic 12-frame loops.
Run here to regenerate review candidates only; no project assets are modified.
"""
from pathlib import Path
from PIL import Image,ImageDraw
import math,json,hashlib
OUT=Path(__file__).resolve().parent
NAMES=['cinzas e brasas','ressonancia do vinil','incenso da nave','arcos de conducao','folhas e polen','meridiano estelar','sopro da cripta','fagulhas da corona','fragmentos do veu','orbita ritual']
PALETTES=[[(60,81,106),(145,173,199),(224,221,196)],[(29,75,104),(70,164,185),(169,236,233)],[(91,62,70),(162,118,111),(232,190,150)],[(22,81,78),(55,184,157),(185,255,211)],[(60,88,56),(143,174,98),(236,226,143)],[(59,62,114),(142,151,209),(224,226,255)],[(46,75,70),(110,154,139),(190,211,184)],[(102,40,49),(206,98,65),(255,200,116)],[(60,44,112),(131,102,196),(215,197,255)],[(92,32,64),(193,73,121),(255,180,183)]]
def frame(region,f):
 im=Image.new('RGBA',(64,64));d=ImageDraw.Draw(im);t=(f%12)/12*math.tau;pal=PALETTES[region]
 def col(i,a=205):return (*pal[i],a)
 def line(pts,core=True):
  pts=[(round(x),round(y)) for x,y in pts]
  d.line(pts,fill=col(0,135),width=3);d.line(pts,fill=col(1,205),width=1)
  if core:
   for i in range(1,len(pts),4):d.point(pts[i],fill=col(2,240))
 def star(x,y,r=2):
  x=round(x);y=round(y);d.ellipse((x-3,y-3,x+3,y+3),fill=col(0,60));d.line((x-r,y,x+r,y),fill=col(1,210));d.line((x,y-r,x,y+r),fill=col(1,210));d.point((x,y),fill=col(2,245))
 if region==0:
  for k in range(4):
   ph=t+k*1.8;cx=13+k*12+2*math.cos(ph);cy=23+(k%2)*19+4*math.sin(ph)
   pts=[(cx-j*1.4,cy+j*.8+math.sin(ph+j*.6)*1.8) for j in range(8)];line(pts,False)
   d.polygon([(cx,cy-2),(cx+2,cy),(cx,cy+3),(cx-2,cy+1)],fill=col(1,210));d.point((round(cx),round(cy)),fill=col(2,240))
 elif region==1:
  # Paired vinyl arcs, traveling signal heads and small equalizer teeth.
  for k in range(2):
   cy=24+k*18
   pts=[(10+j*2,cy+4*math.sin(j*.27+t+k)) for j in range(23)];line(pts)
   for j in (4,10,16):
    x=10+j*2;y=cy+4*math.sin(j*.27+t+k);d.line((x,y+2,x,y+5),fill=col(0,170))
   a=t+k*math.pi;x=32+18*math.cos(a);y=cy+4*math.sin(a);star(x,y,1)
 elif region==2:
  for k in range(3):
   pts=[(24+k*7+4*math.sin(t+j*.33+k),51-j*1.8) for j in range(23)];line(pts,False)
   pts2=[(25+k*7+3*math.sin(t+j*.33+k),49-j*1.8) for j in range(4,14)];d.line([(round(x),round(y)) for x,y in pts2],fill=col(2,150),width=1)
  d.ellipse((24,48,44,52),outline=col(0,110));d.line((27,49,41,49),fill=col(1,150))
 elif region==3:
  # Closed phase shifts keep forks charged without an on/off flash.
  for k in range(2):
   cy=23+19*k;v=2*math.sin(t+k);pts=[(9,cy),(18,cy+v),(24,cy-5),(29,cy+5),(35,cy-3),(43,cy-v),(54,cy)]
   line(pts);line([(24,cy-5),(25,cy-11+v),(31,cy-14+v)],False)
   line([(35,cy-3),(38,cy+7-v),(43,cy+10-v)],False)
   star(9,cy,1);star(54,cy,1);d.point((29,cy+4),fill=col(2,245))
 elif region==4:
  for k in range(3):
   ph=t+k*2.1;x=16+k*16+3*math.cos(ph);y=23+(k%2)*19+5*math.sin(ph)
   pts=[(x-j*1.2,y+math.sin(ph+j*.5)*1.5+j*.4) for j in range(7)];line(pts,False)
   d.polygon([(x-5,y),(x,y-4),(x+6,y-1),(x+1,y+4)],fill=col(0,155));d.polygon([(x-3,y),(x,y-3),(x+5,y-1),(x+1,y+2)],fill=col(1,220));d.line((x-3,y,x+4,y-1),fill=col(2,230))
   star(x+5*math.sin(ph),y-9,1)
 elif region==5:
  for k in range(2):
   pts=[(32+23*math.cos(a),32+12*math.sin(a)) for a in [t+k*math.pi-j*.085 for j in range(18)]];line(pts)
   x,y=pts[0];star(x,y,3-k)
  d.line((30,29,34,35),fill=col(0,110));d.line((29,34,35,30),fill=col(1,125));star(32,32,1)
 elif region==6:
  for k in range(2):
   ph=t+k*math.pi;pts=[(13+j*1.6,32+k*8+7*math.sin(j*.20+ph)) for j in range(24)];line(pts,False)
   # Inset secondary strand gives volume to the low breath without a humanoid shape.
   pts=[(15+j*1.6,34+k*8+5*math.sin(j*.20+ph)) for j in range(18)];d.line([(round(x),round(y)) for x,y in pts],fill=col(2,145))
  for k in range(3):d.rectangle((17+k*13,20+round(2*math.sin(t+k)),18+k*13,21+round(2*math.sin(t+k))),fill=col(1,165))
 elif region==7:
  for k in range(4):
   ph=t+k*1.6;x=16+k*11+3*math.cos(ph);y=27+(k%2)*17+3*math.sin(ph)
   line([(x-5,y+8),(x-3,y+4),(x,y)],False)
   d.polygon([(x,y-6),(x+3,y-1),(x+2,y+4),(x-2,y+3),(x-3,y)],fill=col(0,175));d.polygon([(x,y-4),(x+2,y),(x,y+3),(x-1,y)],fill=col(1,225));d.line((x,y-2,x,y+1),fill=col(2,245))
 elif region==8:
  for k in range(3):
   ph=t+k*2.1;x=17+k*15+2*math.cos(ph);y=27+(k%2)*16+4*math.sin(ph)
   line([(x-5,y+8),(x-2,y+5),(x,y+3)],False)
   d.polygon([(x,y-7),(x+4,y-2),(x+2,y+6),(x-3,y+4),(x-4,y-2)],fill=col(0,195));d.polygon([(x,y-6),(x+3,y-2),(x+1,y+5),(x,y)],fill=col(1,225));d.line((x,y-6,x-2,y-1,x,y+3),fill=col(2,245));d.point((round(x+2),round(y-2)),fill=col(2,245))
 else:
  for k in range(3):
   a=t+k*math.tau/3;pts=[(32+22*math.cos(a-j*.07),32+12*math.sin(a-j*.07)) for j in range(12+k*2)];line(pts)
   x,y=pts[0];d.polygon([(x,y-4),(x+3,y),(x,y+4),(x-3,y)],fill=col(1,220));d.line((x,y-2,x,y+2),fill=col(2,245))
  # Small broken central eclipse seal, not a full opaque magic circle.
  for start in (0,math.pi):line([(32+6*math.cos(start+j*.16),32+6*math.sin(start+j*.16)) for j in range(12)],False)
 return im

def main():
 grid=Image.new('RGB',(1024,960),(18,19,28));gd=ImageDraw.Draw(grid);manifest=[]
 strip=Image.new('RGB',(832,720),(18,19,28));sd=ImageDraw.Draw(strip)
 for r in range(10):
  sheet=Image.new('RGBA',(256,192));frames=[]
  for f in range(12):
   cell=frame(r,f);frames.append(cell);sheet.paste(cell,((f%4)*64,(f//4)*64))
  assert frame(r,0).tobytes()==frame(r,12).tobytes(),'Loop closure'
  assert all(c.getbbox() for c in frames)
  assert len({c.tobytes() for c in frames})==12, (r, len({c.tobytes() for c in frames}))
  key=f'region065-{r+1:02d}';p=OUT/(key+'.png');sheet.save(p)
  x=(r%4)*256;y=(r//4)*320;grid.paste(sheet,(x,y+24),sheet);gd.text((x+5,y+5),key+' B',fill=(230,222,194));gd.text((x+5,y+220),NAMES[r],fill=(180,184,201))
  hero=frames[3].resize((96,96),Image.Resampling.NEAREST);grid.paste(hero,(x+80,y+238),hero)
  sy=r*72;sd.text((4,sy+24),key,fill=(226,220,197))
  for f,c in enumerate(frames):strip.paste(c,(64+f*64,sy),c)
  alphas=[sum(c.getchannel('A').get_flattened_data())/(64*64*255) for c in frames]
  manifest.append({'key':key,'size':[256,192],'frames':12,'uniqueFrames':12,'periodic':True,'averageAlphaCoverage':round(sum(alphas)/12,4),'sha256':hashlib.sha256(p.read_bytes()).hexdigest()})
 grid.save(OUT/'lot-B.png');strip.save(OUT/'frames-B.png');(OUT/'manifest-B.json').write_text(json.dumps(manifest,indent=2))
 print('10 B sheets / 120 distinct frames; loop 0=12; review lot-B.png and frames-B.png')
if __name__=='__main__':main()
