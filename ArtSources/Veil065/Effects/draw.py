from pathlib import Path
from PIL import Image,ImageDraw
from math import sin,cos,pi
import json
root=Path(__file__).parent
gold='#f5bb57';light='#fff2b4';bronze='#ad6437';white='#f2ffe7'
jade=['#0c514c','#178364','#31db96','#9affcb']
palettes=[['#994c26','#d58930','#fbd960','#fff5a0'],['#881738','#bb1e45','#fc4659','#ffac81'],['#542288','#9351d8','#d590ff','#f9c8ff'],jade]
def gem(d,x,y,r,c,fill=None):
    d.polygon([(x,y-r),(x+r*.72,y),(x,y+r),(x-r*.72,y)],fill,c)
def star(d,x,y,r,c):
    d.line((x-r,y,x+r,y),c)
    d.line((x,y-r-1,x,y+r+1),c)
    d.point((x,y),white)
def glyph(d,x,y,i,c):
    paths=[[(0,2),(0,-2),(2,0),(0,1)],[(-2,-1),(0,1),(2,-1),(2,1)],[(1,-2),(-1,0),(1,2)],[(0,2),(0,-2),(-2,0),(2,0)]]
    d.line([(x+a,y+b) for a,b in paths[i%4]],c)
def flame(d,x,y,h,t):
    for j,c in enumerate(jade+[white]):
        w=(.32-.048*j)*h
        length=(1-.15*j)*h
        for k in range(int(length)):
            u=k/length
            m=x+sin(t*6+u*8)*u*4+u**4*4
            a=w*(1-u)**.85*(.76+.32*sin(u*8))
            d.line((m-a,y-k,m+a,y-k),c)
    for i in range(5):
        a=(t*1.7+i*.33)%1
        d.line((x+sin(i*7+a)*9,y-a*31,x+sin(i*7+a)*9+1,y-a*31-1),jade[i%4])
def level(d,t,p):
    fade=min(1,(1-t)*4); surge=sin(pi*t)**.6
    w=8+min(1,t*3)*22
    for i in range(12):
        a=i*30+t*42
        d.arc((32-w,49-w*.28,32+w,49+w*.28),a,a+21,bronze,2)
        d.arc((32-w,48-w*.28,32+w,48+w*.28),a,a+21,light if i%3==0 else gold)
    for i in range(8):
        a=pi*i/4+t*1.5
        x=32+cos(a)*w*.76
        y=48+sin(a)*w*.26
        h=int(surge*(22+11*sin(i*5+t*3)))
        for k in range(h):
            d.point((x,y-k),p[min(3,int(4*(1-k/h)))])
        if t>.12:glyph(d,x,y-h,i,p[3])
    for i in range(16):
        a=(i*.618+t)%1
        x=32+sin(i*3.4+t)*24
        y=45-a*33
        d.line((x,y,x+1,y-2),p[i%4])
    if t>.14:
        y=36-29*t
        gem(d,32,y,7,gold)
        gem(d,32,y,4,p[2],p[0])
        star(d,32,y,2,light)
    return fade
def shrine(d,t):
    f=sin(pi*t)
    flame(d,32,35,10+16*f,t)
    for i in range(3):
        x=21+i*11;y=45+(i%2)*4
        if t>.1*i:
            gem(d,x,y,7,jade[1])
            glyph(d,x,y,i,jade[3])
            d.line((x,y+4,x,y+8),jade[2])
    for i in range(2):
        d.arc((11,30,53,54),i*180+t*180,i*180+t*180+76,gold)
    return min(1,t*8+.3,(1-t)*6)
def badge(d,t):
    for i in range(4):
        a=i*pi/2
        b=a+pi/2
        def v(a):return (32+cos(a)*25,32+sin(a)*25)
        x,y=v(a);xx,yy=v(b)
        d.line((x,y,x+(xx-x)*.82,y+(yy-y)*.82),gold if i<=t*6 else bronze,3)
        gem(d,x,y,4,light,gold)
    if t<.4:
        flame(d,32,41,15+sin(t*8)*4,t)
        star(d,32+cos(t*14)*17,32+sin(t*14)*17,2,white)
    elif t<.8:
        d.line([(21,32),(29,40),(44,23)],jade[1],7)
        d.line([(21,31),(29,39),(44,22)],jade[3],4)
        star(d,44,22,max(1,int(4-abs(t-.6)*16)),light)
        gem(d,16+int(t*12),19,2,white)
    else:
        gem(d,32,12 if t<.9 else 10,2,white)
        d.line((24,24,40,40),'#ff5666',5);d.line((24,40,40,24),'#ff5666',5)
def rune(d,t,hit=False):
    r=7+21*(1-(1-t)**3 if hit else sin(pi*t)**.55)
    for i in range(8):
        a=i*pi/4+t*.7
        b=a+pi/4
        x,y=32+r*cos(a),32+r*sin(a)
        if hit:
            d.polygon([(x,y),(32+(r-9)*cos(a-.09),32+(r-9)*sin(a-.09)),(32+(r-4)*cos(a+.08),32+(r-4)*sin(a+.08))],jade[i%3+1])
        else:
            d.line((x,y,32+r*cos(b),32+r*sin(b)),jade[2],2)
            d.line((x,y,32+r*cos(a+pi/2),32+r*sin(a+pi/2)),jade[1])
        glyph(d,x,y,i,light if i%2==0 else jade[3])
    gem(d,32,32,r*.5,jade[3])
    star(d,32,32,max(1,int(6*(1-t))),white)
    return (1-t)**.55 if hit else min(1,(1-t)*4)
frames={}
for name in ['amber','rupture','seraph','stories','shrine','save','ward','impact']:
    seq=[]
    for i in range(12):
        t=(i+.25)/12
        im=Image.new('RGBA',(64,64))
        d=ImageDraw.Draw(im)
        if name=='save':alpha=badge(d,t)
        elif name=='shrine':alpha=shrine(d,t)
        elif name in ('ward','impact'):alpha=rune(d,t,name=='impact')
        else:alpha=level(d,t,palettes[len(frames)])
        if alpha is not None:im.putalpha(im.getchannel('A').point(lambda a:round(a*alpha)))
        assert im.getbbox()
        seq.append(im)
    frames[name]=seq
    sheet=Image.new('RGBA',(256,192))
    for i,im in enumerate(seq):sheet.paste(im,(64*(i%4),64*(i//4)))
    sheet.save(root/('veil-'+name+'.png'))
def animate(name,keys,steps):
    out=[]
    for i in steps:
        im=Image.new('RGB',(64*len(keys),64),'#151322')
        for j,k in enumerate(keys):
            f=frames[k][i]
            im.paste(f,(64*j,0),f)
        out.append(im.resize((im.width*4,256),Image.Resampling.NEAREST))
    out[0].save(root/(name+'.gif'),save_all=True,append_images=out[1:],duration=85,loop=0,disposal=2)
animate('ascensao',list(frames)[:4],range(12))
animate('santuario',['shrine','save'],range(10))
animate('runas',['ward','impact'],range(12))
grid=Image.new('RGB',(768,512),'#151322')
for j,seq in enumerate(frames.values()):
    for i,f in enumerate(seq):grid.paste(f,(i*64,j*64),f)
grid.save(root/'review.png')
(root/'sheet.json').write_text(json.dumps(dict(size=64,columns=4,rows=3,frames=12,pivot=[.5,.5],names=list(frames),save=dict(writing=[0,4],success=[5,9],failure=[10,11])),indent=2))

