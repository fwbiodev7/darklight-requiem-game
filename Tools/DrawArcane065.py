"""Original deterministic emerald/gold combat FX. 4x3 frames; each 64x64 RGBA.
No character artwork, source textures, or pivots are read or altered.
"""
from pathlib import Path
from PIL import Image, ImageDraw
import math, random, json, hashlib, argparse
OUT = Path(__file__).resolve().parent
PALETTE = {'dark': (18, 72, 55), 'green': (32, 154, 100),
           'mint': (94, 236, 163), 'gold': (235, 193, 91), 'pale': (255, 252, 226), 'white': (255, 255, 247), 'deep': (9, 43, 40), 'jade': (28, 103, 74)}

def color(key, alpha=255):
    return PALETTE[key] + (max(0, min(255, round(alpha))),)

def point(cx, cy, angle, radius):
    return (round(cx + math.cos(angle)*radius), round(cy + math.sin(angle)*radius))

def fleck(d, x, y, a, size=1, key='gold', alpha=255):
    # Square clustered shards with dark emerald edge and a bright tip.
    dx,dy=math.cos(a),math.sin(a)
    tip=(round(x+dx*size*2), round(y+dy*size*2))
    d.line([(round(x),round(y)),tip], fill=color('dark',alpha), width=3 if size>1 else 2)
    d.line([(round(x),round(y)),tip], fill=color(key,alpha), width=1)
    d.point(tip, fill=color('pale',alpha))

def ring(d, center, radius, phase, alpha, flatten=1, count=24):
    # Deliberate separated segments; no blurred glow or opaque filled disc.
    cx,cy=center
    for k in range(count):
        if (k+phase)%5==0: continue
        a=k*math.tau/count
        b=a+math.tau/count*.66
        pts=[(round(cx+math.cos(t)*radius), round(cy+math.sin(t)*radius*flatten)) for t in [a,(a+b)/2,b]]
        d.line(pts,fill=color('mint' if k%3 else 'gold',alpha),width=1)

def curve(d, pts, key, alpha=255, width=1):
    # Catmull-like quadratic ribbon: square pixels, no smooth resampling.
    a,b,c=pts
    pixels=[]
    for n in range(25):
        t=n/24
        pixels.append((round((1-t)**2*a[0]+2*(1-t)*t*b[0]+t*t*c[0]),
                       round((1-t)**2*a[1]+2*(1-t)*t*b[1]+t*t*c[1])))
    d.line(pixels, fill=color(key,alpha), width=width)

def diamond(d,x,y,r,key,alpha):
    d.polygon([(x-r,y),(x,y-r),(x+r,y),(x,y+r)],fill=color(key,alpha))

def blade(d,cx,cy,a,r,length,alpha):
    # Solid prismatic shard: dark back plane, green face, gold lit bevel.
    ux,uy=math.cos(a),math.sin(a);vx,vy=-uy,ux
    def pt(along,side):return (round(cx+ux*along+vx*side),round(cy+uy*along+vy*side))
    outer=[pt(-length*.6,-2),pt(length,0),pt(-length*.25,3),pt(-length*.8,1)]
    d.polygon(outer,fill=color('deep',alpha))
    d.polygon([pt(-length*.5,-1),pt(length,0),pt(-length*.25,2)],fill=color('green',alpha))
    d.line([pt(-length*.5,-1),pt(length,0)],fill=color('gold',alpha),width=1)
    d.line([pt(length,0),pt(-length*.25,2)],fill=color('mint',alpha),width=1)
    d.point(pt(length,0),fill=color('white',alpha))

def debris(d,p,count,seed,cx=32,cy=32,spread=24):
    rng=random.Random(seed)
    alpha=255*(1-.96*p)**.85
    for n in range(count):
        a=rng.random()*math.tau;r=(5+spread*p)*rng.uniform(.62,1)
        x,y=point(cx,cy,a,r)
        if not (3<=x<=60 and 3<=y<=60):continue
        if n%3==0 and p<.8:
            d.rectangle((x-1,y-1,x+1,y+1),fill=color('jade',alpha))
            d.point((x,y-1),fill=color('mint',alpha))
            d.point((x+1,y),fill=color('gold',alpha))
        else:
            d.point((x,y),fill=color('mint' if n%2 else 'gold',alpha))
            d.point((x-1,y+1),fill=color('dark',alpha))

def frame(kind, i):
    im=Image.new('RGBA',(64,64));d=ImageDraw.Draw(im);p=i/11
    alpha=255*(1-.97*p)**.7
    if kind=='hit':
        cx=37+round(p*5);cy=32
        envelope=math.sin(math.pi*min(1,.12+p*.94))
        # Braided crescent fins contain the directional core without filling the silhouette.
        reach=12+round(11*p)
        for side in [-1,1]:
            pts=[(cx-reach,cy+side*round(10*envelope)),(cx+2,cy+side*round(13*envelope)),(cx+10,cy)]
            curve(d,pts,'deep',alpha,5);curve(d,pts,'green',alpha,3)
            curve(d,[(x,y-side) for x,y in pts],'mint',alpha,1)
            curve(d,[(pts[0][0]+3,pts[0][1]),(pts[1][0]-2,pts[1][1]-side),(pts[2][0]-2,pts[2][1])],'gold',alpha*.92,1)
        curve(d,[(cx-25,cy+2),(cx-8,cy-3),(cx+10,cy)],'dark',alpha,4)
        curve(d,[(cx-23,cy+2),(cx-5,cy-2),(cx+9,cy)],'mint',alpha,1)
        if i<9:
            r=max(1,round(5*(1-p)))
            d.polygon([(cx-5,cy-r),(cx+11,cy),(cx-5,cy+r),(cx-2,cy)],fill=color('gold',alpha))
            d.line([(cx-3,cy),(cx+9,cy)],fill=color('white',alpha),width=2 if i<4 else 1)
            d.point((cx+5,cy-1),fill=color('pale',alpha))
        debris(d,p,15,6501,cx=30,cy=32,spread=20)
    elif kind=='break':
        radius=8+18*math.sin(p*math.pi/2)
        for n in range(8):
            a=n*math.tau/8+.12
            x,y=point(32,32,a,radius*.86)
            blade(d,x,y,a+p*.8,radius,max(2,6*(1-p)),alpha)
            if i<7:
                bx,by=point(32,32,a-.14,radius*.67)
                d.line([(bx,by),(x,y)],fill=color('green',alpha*.7),width=1)
        if i<6:
            # Cracked ward segments, discontinuous even on the first frame.
            for n in range(4):
                a=n*math.pi/2+.26
                pts=[point(32,32,a+t,radius*.62) for t in [0,.19,.38,.58]]
                d.line(pts,fill=color('gold',alpha),width=2)
                d.point(pts[-1],fill=color('white',alpha))
        debris(d,p,16,6514,spread=23)
    elif kind=='heavy':
        radius=7+20*math.sin(p*math.pi/2)
        # Two jagged elliptical scythes create a ground plane, with bright front facets.
        for side in [-1,1]:
            pts=[(32-side*radius,36),(32,36+side*radius*.85),(32+side*radius,36)]
            curve(d,pts,'deep',alpha,4);curve(d,pts,'green',alpha,3)
            curve(d,[(x,y-1) for x,y in pts],'gold' if side==1 else 'mint',alpha,1)
        if i<7:
            r=max(2,round(10*(1-p)))
            star=[(32,25-r),(35,30),(40+r,34),(35,36),(32,41+r//2),(29,36),(23-r,34),(29,31)]
            d.polygon(star,fill=color('jade',alpha))
            d.line([(32,25-r),(32,40)],fill=color('gold',alpha),width=3)
            d.line([(26,34),(39,34)],fill=color('gold',alpha),width=3)
            d.line([(32,27-r),(32,38)],fill=color('white',alpha),width=1)
            d.line([(28,34),(37,34)],fill=color('white',alpha),width=1)
        for n in range(7):
            a=n*math.tau/7+.15
            x,y=point(32,34,a,6+17*p)
            blade(d,x,y,a,0,max(2,4*(1-p)),alpha*.8)
        debris(d,p,13,6561,cy=34,spread=20)
    else:
        # Quiet center; intermittent emerald filaments, gilded orbital blades and glints.
        envelope=.82+.18*math.sin(i/12*math.tau)
        radius=22+round(math.sin(i/12*math.tau))
        for n in range(4):
            a=n*math.tau/4+i/12*math.pi/2
            pts=[]
            for j in range(13):
                b=a+j*.07
                pts.append((round(32+math.cos(b)*radius),round(32+math.sin(b)*radius*.65)))
            d.line(pts,fill=color('deep',200*envelope),width=3)
            d.line(pts,fill=color('green',220*envelope),width=2)
            d.line(pts[5:],fill=color('gold',235*envelope),width=1)
            x,y=pts[-1];diamond(d,x,y,2,'gold',255*envelope)
            d.point((x,y),fill=color('white',255*envelope))
            # Tiny detached mirrored runic strokes enrich the outer band only.
            if n%2==0:
                tx,ty=point(32,32,a+.3,radius+4)
                ty=round(32+(ty-32)*.65)
                d.line([(tx-1,ty+1),(tx,ty-1),(tx+1,ty)],fill=color('mint',180*envelope),width=1)
            b=a-.17
            x,y=round(32+math.cos(b)*radius),round(32+math.sin(b)*radius*.65)
            d.point((x,y),fill=color('mint',180*envelope))
    return im

def main():
    global OUT
    parser=argparse.ArgumentParser(description=__doc__)
    parser.add_argument('--out',type=Path,default=OUT,help='Destination outside the Unity worktree')
    OUT=parser.parse_args().out.resolve()
    OUT.mkdir(parents=True,exist_ok=True)
    files=[]
    contact=Image.new('RGB',(1536,688),(20,25,27));labels=ImageDraw.Draw(contact)
    for row,kind in enumerate(['hit','break','heavy','focus']):
        atlas=Image.new('RGBA',(256,192))
        for i in range(12):
            cell=frame(kind,i)
            assert cell.getchannel('A').getbbox(),(kind,i,'empty')
            assert cell.getchannel('A').crop((0,0,64,2)).getbbox() is None
            assert cell.getchannel('A').crop((0,62,64,64)).getbbox() is None
            assert cell.getchannel('A').crop((0,0,2,64)).getbbox() is None
            assert cell.getchannel('A').crop((62,0,64,64)).getbbox() is None
            atlas.paste(cell,(i%4*64,i//4*64))
            zoom=cell.resize((128,128),Image.Resampling.NEAREST)
            contact.paste(zoom,(i*128,row*172+24),zoom)
            labels.text((i*128+3,row*172+154),str(i),fill=(161,177,166))
        states=[hashlib.sha256(atlas.crop((i%4*64,i//4*64,i%4*64+64,i//4*64+64)).tobytes()).hexdigest() for i in range(12)]
        assert len(set(states))==12,(kind,'duplicate frames')
        if kind=='focus':
            for i in range(12):
                a=atlas.crop((i%4*64+23,i//4*64+23,i%4*64+41,i//4*64+41)).getchannel('A')
                assert a.getbbox() is None,'Focus must leave the center unobstructed'
        path=OUT/f'arc065-{kind}.png';atlas.save(path)

        files.append({'file':path.name,'sha256':hashlib.sha256(path.read_bytes()).hexdigest(),'bytes':path.stat().st_size})
        labels.text((4,row*172+4),kind+' | 12 frames | 64x64 | left-to-right then top-to-bottom',fill=(235,215,164))
    qa=OUT;contact.save(qa/'arcana-lot-B.png')
    (qa/'arcana-lot-B.json').write_text(json.dumps({'frame_size':[64,64],'atlas_size':[256,192],'grid':[4,3],'files':files,'seed':6500,'method':'Version B: quadratic crescent blades, white cores, emerald prism faces, gold bevels, clustered debris; no source character art. Contact shown at 2x nearest.','validation':'48 unique nonempty frames; 2px transparent gutters on all sides; focus 18x18 center clear; no Unity metadata; runtime untested'},indent=2))
    print('Created 4 atlases, 48 frames; total bytes',sum(f['bytes'] for f in files))
if __name__=='__main__':main()
