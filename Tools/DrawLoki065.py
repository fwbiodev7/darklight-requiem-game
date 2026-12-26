"""Four original pixel-only layers. The looped ones are periodic over twelve samples."""
import math as m
from pathlib import Path
from PIL import Image,ImageDraw
import sys
out=Path(sys.argv[1]) if len(sys.argv)>1 else Path(__file__).resolve().parents[1]/"Assets/Darklight/Resources/Darklight/PixelFX"
T=m.tau
dark='#094037';mid='#108261';jade='#29dd93';mint='#abffd4';brass='#985423';gold='#ffc465';ice='#ffffd6'
def polar(a,r):return round(31.5+m.cos(a)*r),round(31.5+m.sin(a)*r)
def gem(x,y,r):
 d.polygon([(x-r,y),(x,y-r-2),(x+r,y),(x,y+r+2)],dark,outline=gold)
 d.line([(x-r+1,y),(x,y-r-1),(x,y+r)],jade)
 d.point((x,y-1),ice)
def glint(x,y,r):
 d.line((x-r-1,y,x+r+1,y),(241,189,94,85))
 d.line((x,y-r-2,x,y+r+2),(255,215,112,92))
 d.line((x-r,y,x+r,y),gold)
 d.line((x,y-r-1,x,y+r+1),gold)
 d.point((x,y),ice)
def ellipse_arc(a,b,r,col):
 d.line([polar(a+(b-a)*s/36,r) for s in range(37)],col)
def ward(f):
 # Six gilt clasps catch the light in sequence around the existing ward.
 r=round(10+16*(1-(1-min(f/5,1))**2))
 for n in range(6):
  a=T*(n+f/12)/6
  for rr,c,span in [(r-1,dark,.44),(r,mid,.44),(r+1,mint,.26),(r+3,brass,.20),(r+4,gold,.14)]:
   ellipse_arc(a-span,a+span,rr,c)
  for side in [-1,1]:
   d.line([polar(a+side*.16,r+4),polar(a+side*.28,r+1),polar(a+side*.38,r+2)],gold)
  x,y=polar(a,r+1)
  gem(x,y,2)
  if (f-n*2)%12<2:glint(x,y,2)
  if f>6:d.point(polar(a+.5,r+4),mint)
def diadem(f):
 # Two antlers unfurl from the eye of the crown; its hollow center is above the brow.
 p=1-(1-min(1,f/8))**2
 for side in [-1,1]:
  def pts(coords):return [(round(32+side*x*(.55+.45*p)),round(30+(y-30)*(.32+.68*p))) for x,y in coords]
  horn=pts([(2,29),(10,25),(17,18),(18,13),(17,7),(22,12),(23,19),(20,26),(13,31),(4,34)])
  d.polygon(horn,dark,outline=brass)
  d.line(horn[:5],ice)
  d.line(horn[4:9],gold)
  d.line(pts([(8,30),(15,25),(20,17),(19,11)]),jade,2)
  d.line(pts([(4,32),(14,27),(19,21)]),mint)
  for j in range(3):
   x=10+4*j
   d.line(pts([(x,33-j*3),(x+6,31-j*3),(x+9,26-j*4)]),gold if j==0 else mid)
  if f>4:glint(*pts([(18,9)])[0],1)
  if f>6:
   glint(32+side*(5+2*(f-7)),23-3*(f-7),1 if f<10 else 0)
  if f>5:d.line(pts([(0,35),(7,37),(14,34)]),gold)
 gem(32,round(12+p*15),4)
 if 6<=f<=9:glint(32,24,2)
def mantle(f):
 # Woven flame strands rise alongside the body, leaving the face and weapon clear.
 a=T*f/12
 for s in [-1,1]:
  for k in range(3):
   path=[]
   for j in range(39):
    u=j/38
    radius=10+12*m.sin(u*2.35)+k*2+2*m.sin(j*.22-a+k)
    path.append((round(31.5+s*radius),55-j-k*3))
   d.line(path,(24,140,96,95),2)
   for j in range(38):
    h=(j-3*f+11*k)%36
    if h<19:d.line(path[j:j+2],(mint,jade,mid)[min(h//6,2)])
   for j in range(0,35,9):
    x,y=path[j];d.line([(x,y),(x+s*2,y-2),(x+s*3,y-6)],jade if k==0 else mid)
  for i in range(5):
   q=(f+5*i)%12
   x=round(31.5+s*(17+8*m.sin(q*.24+i)))
   y=51-q*4
   if 3<=q<=7 and i==2:glint(x,y,1)
   else:d.point((x,y),gold if i%2 else mint)
def wake(f):
 # Counter-rotating braided seal. The renderer supplies the floor perspective.
 a=T*f/12
 for n in range(6):
  t=n*T/6+a/6
  ellipse_arc(t-.44,t+.44,27,mid)
  ellipse_arc(t-.31,t+.23,28,mint)
  ellipse_arc(t-.37,t+.37,16,brass)
  for side,col in [(1,jade),(-1,gold)]:
   path=[polar(t+.52*j/12,21+side*3*m.cos(j*m.pi/12)) for j in range(-12,13)]
   d.line(path,dark,3);d.line(path,col)
  x,y=polar(n*T/6-a/6,27)
  gem(x,y,2)
  if (f+n*2)%12==0:glint(x,y,1)
for fn in [ward,diadem,mantle,wake]:
 sheet=Image.new('RGBA',(256,192))
 for f in range(12):
  im=Image.new('RGBA',(64,64));d=ImageDraw.Draw(im)
  fn(f)
  sheet.paste(im,(f%4*64,f//4*64))
 sheet.save(out/('loki065-'+fn.__name__+'.png'))
