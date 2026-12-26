"""Original deterministic emerald/gold combat FX. 4x3 frames; each 64x64 RGBA.
No character artwork, source textures, or pivots are read or altered.
"""
from pathlib import Path
from PIL import Image, ImageDraw
import math, random, uuid, json, hashlib
ROOT = Path(__file__).resolve().parents[1]
OUT = ROOT / 'Assets/Darklight/Resources/Darklight/PixelFX'
PALETTE = {'dark': (18, 72, 55), 'green': (32, 154, 100),
           'mint': (94, 236, 163), 'gold': (235, 193, 91), 'pale': (255, 239, 181)}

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

def frame(kind, i):
    im=Image.new('RGBA',(64,64));d=ImageDraw.Draw(im);p=i/11
    fade=(1-p*.97)**.7;alpha=255*fade
    rng=random.Random(6500+['hit','break','heavy','focus'].index(kind))
    if kind=='hit':
        # Right-facing forward pressure: compact leading diamond, left trailing ribbons.
        reach=8+round(18*math.sin(p*math.pi/2));cx=34+round(p*5)
        core=max(1,round(6*(1-p)))
        if i<8:
            d.polygon([(cx+core+3,32),(cx,32-core),(cx-core,32),(cx,32+core)],fill=color('gold',alpha))
            d.line([(cx-2,32),(cx+core,32)],fill=color('pale',alpha),width=1)
        for s in [-1,1]:
            d.line([(cx-reach,32+s*round(2+7*p)),(cx-6,32+s*3),(cx+2,32)],fill=color('green',alpha),width=2)
            d.line([(cx-reach+4,32+s*round(2+7*p)),(cx-6,32+s*3)],fill=color('mint',alpha),width=1)
        for n in range(12):
            a=rng.uniform(-math.pi*.65,math.pi*.65)
            r=4+reach*rng.uniform(.5,1)
            x,y=point(29,32,a,r)
            fleck(d,x,y,a,1,'gold' if n%3==0 else 'mint',alpha)
    elif kind=='break':
        radius=7+20*p
        if i<5:ring(d,(32,32),radius,i,alpha*.85,count=16)
        for n in range(10):
            a=n*math.tau/10+rng.uniform(-.12,.12)
            r=(7+19*p)*rng.uniform(.74,1)
            x,y=point(32,32,a,r)
            # Broken angular rune fragments, moving away from a clear center.
            u,v=point(x,y,a+math.pi/2,2)
            d.line([(x,y),(u,v),point(u,v,a,3)],fill=color('green',alpha),width=2)
            fleck(d,x,y,a,1 if i>6 else 2,'gold' if n%2==0 else 'mint',alpha)
    elif kind=='heavy':
        radius=5+23*math.sin(p*math.pi/2)
        ring(d,(32,36),radius,i,alpha,flatten=.53,count=32)
        if i<7:ring(d,(32,36),radius*.68,i+2,alpha*.6,flatten=.53,count=24)
        if i<5:
            size=round(9*(1-p))
            d.polygon([(32,26-size),(35,32),(32+size,34),(35,37),(32,40+size//2),(29,37),(32-size,34),(29,32)],fill=color('gold',alpha))
            d.line([(32,28),(32,37)],fill=color('pale',alpha),width=2)
        for n in range(14):
            a=rng.uniform(0,math.tau);r=(6+21*p)*rng.uniform(.65,1)
            x,y=point(32,33,a,r);fleck(d,x,y,a,1,'gold' if n%3 else 'mint',alpha)
    else:
        # Maximum-charge orbit, with an empty 20px center for hand/body visibility.
        envelope=math.sin(math.pi*(i+.6)/12)**.55
        radius=20+round(2*math.sin(p*math.tau))
        ring(d,(32,32),radius,i,180*envelope,flatten=.66,count=28)
        for n in range(5):
            a=n*math.tau/5+p*math.tau
            x=round(32+math.cos(a)*radius);y=round(32+math.sin(a)*radius*.66)
            d.rectangle((x-1,y-1,x+1,y+1),fill=color('gold',240*envelope))
            d.point((x,y),fill=color('pale',255*envelope))
            for t in range(1,4):
                b=a-t*.10
                d.point((round(32+math.cos(b)*radius),round(32+math.sin(b)*radius*.66)),fill=color('mint',160*envelope*(1-t/4)))
    return im

def main():
    OUT.mkdir(parents=True,exist_ok=True)
    files=[]
    template='''fileFormatVersion: 2\nguid: GUID\nTextureImporter:\n  serializedVersion: 13\n  mipmaps:\n    enableMipMap: 0\n    sRGBTexture: 1\n  textureSettings:\n    serializedVersion: 2\n    filterMode: 0\n    wrapU: 1\n    wrapV: 1\n  alphaIsTransparency: 1\n  nPOTScale: 0\n  textureType: 0\n  platformSettings:\n  - serializedVersion: 4\n    buildTarget: DefaultTexturePlatform\n    maxTextureSize: 2048\n    textureFormat: -1\n    textureCompression: 0\n    overridden: 0\n'''
    contact=Image.new('RGB',(768,608),(20,25,27));labels=ImageDraw.Draw(contact)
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
            zoom=cell
            contact.paste(zoom,(i*64,row*152+24),zoom)
            labels.text((i*64+3,row*152+90),str(i),fill=(161,177,166))
        path=OUT/f'arc065-{kind}.png';atlas.save(path)
        meta=Path(str(path)+'.meta')
        if not meta.exists():meta.write_text(template.replace('GUID',uuid.uuid4().hex))
        files.append({'file':path.name,'sha256':hashlib.sha256(path.read_bytes()).hexdigest(),'bytes':path.stat().st_size})
        labels.text((4,row*152+4),kind+' | 12 frames | 64x64 | left-to-right then top-to-bottom',fill=(235,215,164))
    qa=ROOT.parent/'qa-veil065';qa.mkdir(exist_ok=True);contact.save(qa/'arcana-lot.png')
    (qa/'arcana-lot.json').write_text(json.dumps({'frame_size':[64,64],'atlas_size':[256,192],'grid':[4,3],'files':files,'seed':6500,'method':'Original procedural pixel clusters; no resampling or character source art','validation':'48 nonempty frames, transparent top/bottom gutters, unique existing GUID preservation; runtime not tested'},indent=2))
    print('Created 4 atlases, 48 frames; total bytes',sum(f['bytes'] for f in files))
if __name__=='__main__':main()
