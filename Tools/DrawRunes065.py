from math import pi,sin,cos
from PIL import Image,ImageDraw
from pathlib import Path
# Four strips of twelve original pixel animation cels. Coordinates in local pixels.
sheet=Image.new("RGBA",(768,256))
mint="#87ffd2";jade="#13d594";gold="#ffc45d";hot="#ffffdc"
for i in range(12):
 t=i/11
 for k in range(4):
  cel=Image.new("RGBA",(64,64))
  d=ImageDraw.Draw(cel)
  def pt(a,r):return round(32+r*cos(a)),round(32+r*sin(a))
  def oval(r,c):d.ellipse((32-r,32-r,32+r,32+r),outline=c)
  def rune(x,y,n):
   path=[[(0,3),(0,-3),(3,0),(0,1)], [(-2,-3),(0,0),(2,-3),(0,0),(0,3)],[(0,-3),(-2,0),(0,3),(2,0),(0,-3)]][n%3]
   d.line([(x+a,y+b) for a,b in path],gold)
   d.point((x,y),hot)
  if k==0:
   for n in range(3):
    a=n*pi*2/3+4*t
    d.line([pt(a-j*.065,28-16*t-j*.28) for j in range(21)],jade)
    rune(*pt(a,28-16*t),n)
   r=round(2+6*t)
   for z,c in [(r+4,(21,255,103,60)),(r,mint),(r-2,hot)]:
    d.ellipse((32-z,32-z,32+z,32+z),fill=c)
   d.line((32,21,32,43),hot)
  elif k==1:
   for sign in (-1,1):
    for offset,c in [(2,jade),(0,mint)]:
     d.line([(x,round(32+sign*(sin(x*.125-7*t)*9+offset)*(59-x)/49)) for x in range(5,59)],c)
    for n in range(6):
     x=int((n*13-32*t)%47)+4
     d.line((x,32+sign*(10+n*2),x+3,32+sign*(9+n*2)),gold if n%3==0 else jade)
   for r,c in [(11,(20,239,145,135)),(7,mint),(4,hot)]:
    d.polygon([(2,32),(44,32-r),(62,32),(44,32+r)],c)
  else:
   r=round(7+19*min(1,i/4)+max(0,i-8)*.9) if k==2 else round(9+18*sin(pi*t))
   a=t*pi/3
   for n in range(6):
    b=a+n*pi/3
    d.line([pt(b+j*.035,r) for j in range(1,29)],mint)
    if i<9:d.line([pt(b,r-1),pt(b+2*pi/3,r-1)],(36,222,149,150))
    if i>=2:rune(*pt(b,r-5),n)
    d.line([pt(b,r-1),pt(b,r+2)],hot)
   oval(r-2,jade)
   if i<4:rune(32,32,1)
   if i>8:cel.putalpha(cel.getchannel('A').point(lambda v:round(v*(12-i)/4)))
  sheet.paste(cel,(64*i,64*k))
sheet.save(Path('Assets/Darklight/Resources/Darklight/StoriesMagic/StoriesRunes065.png'))
