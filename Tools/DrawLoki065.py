"""Original 64 px glyph cycles. Draw whole effect cels directly on the pixel grid."""
from math import pi,cos,sin
from pathlib import Path
import uuid
from PIL import Image,ImageDraw
root=Path('Assets/Darklight/Resources/Darklight/PixelFX')
jade='#1aa779';mint='#6cf4b3';gold='#f8bd55';ivory='#fff5c0'
for key in ['mantle','diadem','ward','wake']:
    sheet=Image.new('RGBA',(256,192))
    for f in range(12):
        im=Image.new('RGBA',(64,64));d=ImageDraw.Draw(im)
        a=f*pi/6
        def star(x,y,c,r=2):
            d.line((x-r,y,x+r,y),c)
            d.line((x,y-r-1,x,y+r+1),c)
            d.point((x,y),ivory)
        def pt(t,r):return (round(32+r*cos(t)),round(32+r*sin(t)))
        def arc(t,b,r,c):
            d.line([pt(t+b*j/32,r) for j in range(33)],c)
        if key=='ward':
            # Amber stave tips with a dark keyline outside the existing emerald hexagon.
            for k in range(6):
                t=k*pi/3+a/6
                r=round(13+15*min(1,f/4))
                arc(t-.29,.58,r,'#0f554b')
                arc(t-.23,.46,r-1,mint)
                x,y=pt(t,r)
                d.line([(x-2,y),(x,y-3),(x+2,y),(x,y+3),(x-2,y)],gold)
                d.point((x,y),ivory)
                if f>6:d.point(pt(t+.36,30),gold)
        elif key=='mantle':
            for sign in (-1,1):
                for k in range(3):
                    u=((f+k*4)%12)/12
                    x=round(32+sign*(17+6*sin(pi*u)))
                    y=round(53-u*45)
                    for j in range(7):
                        d.point((x+sign*round(2*sin(j*.45+a)),y+j), (32,224,149,175-23*j))
                    if k==1: star(x,y,gold,1)
                    else:d.line((x,y,x+sign,y-2),mint)
                for k in range(2):
                    pts=[(round(32+sign*(11+12*sin(j*pi/32)+k*3)),round(54-j+sin(a+.3*j)*2)) for j in range(31)]
                    d.line(pts,(21,180,123,88+25*k))
                    d.line(pts[f*2:f*2+5],mint)
        elif key=='diadem':
            for sign in (-1,1):
                dx=round(8*(1-f/11))
                def mirror(points):return [(32+sign*(x+dx),y) for x,y in points]
                d.line(mirror([(0,21),(9,25),(18,18),(15,28),(6,32),(0,30)]),gold)
                d.line(mirror([(5,27),(12,25),(14,23)]),mint)
                d.line(mirror([(10,34),(16,31),(20,25)]),jade)
                star(*mirror([(18,18)])[0],ivory,1)
            y=round(11+9*f/11)
            d.polygon([(32,y-5),(35,y),(32,y+5),(29,y)],jade,outline=mint)
            d.line((32,y-2,32,y+2),ivory)
        else:
            for k in range(5):
                t=a/5+k*2*pi/5
                arc(t,.74,24,jade);arc(t+.14,.37,26,mint)
                x,y=pt(t,21)
                d.line([(x-2,y-2),(x,y+2),(x+2,y-2)],gold)
                d.point(pt(t+.52,28),ivory)
                d.line([pt(t,17),pt(t+.33,14)],(81,216,147,130))
        sheet.paste(im,((f%4)*64,(f//4)*64))
    p=root/f'loki065-{key}.png'
    sheet.save(p)
    meta=(root/'veil-ward.png.meta').read_text()
    Path(str(p)+'.meta').write_text(meta.replace(meta.splitlines()[1],'guid: '+uuid.uuid5(uuid.NAMESPACE_URL,'darklight/art065/'+key).hex))
