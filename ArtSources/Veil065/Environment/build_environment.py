"""Original pixel animation authored for Darklight. Pillow is already installed.

24 environmental motifs, eight 16px frames. The bottom 64px preserve the
existing LivingParticles fallback stamps so one shared material serves both.
No reference image pixels are copied. Run from any working directory.
"""
from pathlib import Path
from PIL import Image, ImageDraw, ImageFont, ImageChops
import math, re, json, hashlib

ROOT = Path(__file__).resolve().parents[3]
OUT = Path(__file__).resolve().parent
RUNTIME = ROOT / 'Assets/Darklight/Runtime/Campaign/DarklightLivingParticles.cs'
NAMES = ['leaf_turn','firefly','butterfly','petal','spore_seed',
         'shaft_dust','stone_chip','ash','cloth','web_vine',
         'flame','ember','smoke','ambient_spark','light_shimmer',
         'drop_splash','puddle_ripple','water_stream','wind_rain','moisture',
         'rune_pulse','veil_shard','emerald_mote','spectral_trail']
LABELS = ['Folha girando','Vagalume','Borboleta e inseto','Petala ao vento','Esporo e semente',
          'Poeira no facho','Fragmento de pedra','Cinza suspensa','Bandeira e tecido','Teia e vegetacao',
          'Chama de tocha e vela','Brasa ascendente','Fumaca','Faisca ambiental','Oscilacao luminosa',
          'Gota e respingo','Onda na poca','Corrente de agua','Chuva ao vento','Umidade',
          'Runa pulsante','Fragmento do Veu','Particula esmeralda','Rastro sobrenatural']
COLORS = [(190,208,109),(217,255,112),(174,188,246),(242,149,161),(173,215,167),
          (243,218,164),(168,174,194),(178,169,167),(161,46,70),(145,179,156),
          (255,179,60),(255,130,43),(166,169,191),(255,221,146),(255,213,133),
          (155,206,244),(141,191,222),(124,196,234),(152,189,238),(155,191,207),
          (181,144,242),(173,109,237),(81,239,157),(152,180,248)]

def frame(k, f):
    im = Image.new('RGBA',(16,16)); d = ImageDraw.Draw(im)
    a = f*math.tau/8
    def ink(v=255, alpha=255): return (v,v,v,alpha)
    def line(pts,v=255,w=1,alpha=255): d.line(pts,fill=ink(v,alpha),width=w)
    def poly(pts,v=235,alpha=255): d.polygon(pts,fill=ink(v,alpha))
    def dot(x,y,v=255,alpha=255):
        if 1<=x<=14 and 1<=y<=14: d.point((x,y),fill=ink(v,alpha))
    if k==0:
        # Leaf changes its visible face and vein orientation through a full turn.
        templates=[[(4,9),(5,5),(10,3),(12,5),(11,10),(7,12)],
                   [(5,10),(5,6),(10,3),(11,7),(9,12)],
                   [(7,12),(6,8),(8,3),(9,7),(8,11)],
                   [(5,5),(9,3),(11,6),(10,10),(6,12)],
                   [(4,6),(8,3),(12,6),(11,10),(6,12)],
                   [(4,7),(7,4),(11,5),(10,10),(6,12)],
                   [(7,4),(9,7),(9,11),(7,13),(6,8)],
                   [(5,4),(10,5),(12,8),(8,12),(5,10)]]
        poly(templates[f],175); line([(5,12),(10,5)],245);line([(7,9),(6,7)],110);line([(8,8),(10,9)],110)
    elif k==1:
        x=7+round(math.sin(a)); y=7+round(math.cos(a))
        poly([(x-2,y),(x-1,y-2),(x+2,y-1),(x+2,y+1),(x,y+2)],80,60+f*15)
        line([(x-2,y-2),(x-1,y-1)],170);line([(x+2,y-2),(x+1,y-1)],170)
        line([(x,y-1),(x,y+2)],225);dot(x,y+2,255);dot(x-1,y+1,255,90+int((math.sin(a)+1)*65))
    elif k==2:
        widths=[4,5,3,1,2,4,5,2];w=widths[f]; y=7+round(math.sin(a))
        for s in [-1,1]:
            poly([(8,y),(8+s*w,y-4),(8+s*(w+1),y-2),(8+s*w,y+1),(8+s*2,y+3)],150)
            line([(8+s*2,y-1),(8+s*w,y-2)],240)
        line([(8,y-2),(8,y+3)],255);line([(8,y-2),(6,y-4)],180);line([(8,y-2),(10,y-4)],180)
    elif k==3:
        x=7+round(2*math.sin(a));y=7+round(math.cos(a));w=[3,2,1,2,3,2,1,2][f]
        poly([(x-w,y),(x,y-3),(x+w,y-1),(x+1,y+3),(x-2,y+2)],190)
        line([(x-1,y+1),(x,y-1)],255);dot(x+w,y,125)
    elif k==4:
        x=7+round(math.sin(a));y=8+round(math.cos(a));
        poly([(x,y+1),(x+2,y+2),(x+1,y+4),(x-1,y+3)],205)
        line([(x,y+1),(x+1,y-3)],190)
        for n in range(5):
            angle=(n-2)*.48;end=(x+1+round(math.sin(angle)*4),y-3-round(math.cos(angle)*3))
            line([(x+1,y-3),end],130);dot(*end,255,150+f*10)
    elif k==5:
        # Three asymmetric flakes with their own vertical phase.
        for n,(x,y) in enumerate([(4,5),(9,8),(12,4)]):
            y=3+(y+f+n)%9;dot(x,y,170,90+n*55);dot(x-1,y+1,255,150+n*25)
        line([(7,11),(8,10),(8,9)],125,alpha=100+f*12)
    elif k==6:
        x=7+round(math.sin(a));y=7+round(math.cos(a));
        poly([(x-3,y-1),(x-1,y-3),(x+3,y-2),(x+2,y+2),(x-1,y+3)],120)
        poly([(x-3,y-1),(x-1,y-3),(x+2,y-2),(x,y)],220);line([(x,y),(x+2,y+2),(x-1,y+3)],70)
        dot(x-2+(f%3),y-1,255)
    elif k==7:
        for n in range(3):
            x=4+n*4+round(math.sin(a+n));y=4+(f+n*3)%8
            line([(x-1,y),(x,y+1),(x+1,y)],120+n*30,alpha=210)
    elif k==8:
        line([(3,2),(3,13)],110)
        upper=[(x,3+round(math.sin(a+(x-4)*.55))) for x in range(4,13)]
        lower=[(x,10+round(math.sin(a+(x-4)*.55))) for x in range(12,3,-1)]
        poly(upper+lower,150);line(upper,235);line([(7,y) for y in range(5,10)],90)
        dot(10,6+round(math.sin(a+3)),220,170)
    elif k==9:
        # Left anchor web and right living creeper share one small architectural motif.
        sway=round(math.sin(a));line([(2,2),(7,5),(5+sway,10)],150,alpha=175)
        line([(2,2),(2,10),(5+sway,10),(7,5),(2,2)],130,alpha=165)
        line([(2,6),(5,7),(6,4)],180,alpha=155)
        stem=[(12+round(math.sin(a+y*.35)),y) for y in range(3,14)];line(stem,130)
        for y in [5,8,11]:
            x=12+round(math.sin(a+y*.35));s=-1 if y==8 else 1
            poly([(x,y),(x+s*2,y-2),(x+s*3,y-1),(x+s*2,y+1)],200)
        dot(3+f%4,3+f//4,210,190)
    elif k==10:
        tipx=[7,8,9,8,6,7,8,6][f];tipy=[2,3,1,2,3,2,1,3][f]
        poly([(4,12),(3,10),(4,7),(6,8),(6,4),(tipx,tipy),(10,6),(10,8),(12,6),(12,10),(10,13),(6,13)],100)
        poly([(5,11),(6,7),(8,5+f%2),(10,10),(9,12),(6,12)],210)
        poly([(7,12),(7,9),(8,8),(9,11),(8,13)],255)
    elif k==11:
        x=7+round(math.sin(a));y=10-f
        poly([(x-1,y),(x,y-2),(x+1,y),(x,y+2)],195);dot(x,y,255)
        line([(x-1,y+3),(x-2,y+4)],120,alpha=155)
    elif k==12:
        # Jagged expanding curl, no blurred ellipses.
        dx=round(math.sin(a));top=3+round(math.cos(a));
        poly([(5,13),(3,10),(4,8),(3+dx,6),(5+dx,top),(9+dx,top-1),(12+dx,top+1),(12,7),(10,8),(11,11),(9,13)],105,135)
        line([(6,11),(6,8),(9,6),(10,4),(8,3)],200,alpha=140+f*10)
        line([(8,12),(9,10),(8,8)],150,alpha=160)
    elif k==13:
        x=6+f;y=11-f;line([(x-2,y+3),(x,y),(x+1,y-2)],150,alpha=185)
        dot(x,y,255);dot(x+1,y,230);dot(x,y-1,245)
    elif k==14:
        # Broken rays around a practical light, with no second Light2D.
        r=3+f%3;alpha=70+round((math.sin(a)+1)*60)
        for n in [0,1,3,4,6,7]:
            theta=n*math.pi/4; x=8+round(math.cos(theta)*r);y=8+round(math.sin(theta)*r)
            line([(x,y),(x+round(math.cos(theta)),y+round(math.sin(theta)))],220,alpha=alpha)
        dot(8,8,255,alpha);dot(7,8,180,alpha//2)
    elif k==15:
        if f<3:
            y=3+f*3;poly([(8,y-2),(6,y+1),(7,y+2),(9,y+2),(10,y+1)],230);dot(8,y,255)
        else:
            t=f-3
            line([(7-t,11-t//2),(6-t,9-t),(5-t,10-t)],185,alpha=250-t*30)
            line([(9+t,11-t//2),(10+t,8-t),(11+t,10-t)],230,alpha=250-t*30)
            line([(6-t,13),(10+t,13)],150,alpha=210-t*35)
    elif k==16:
        r=2+f
        for n in range(32):
            theta=n*math.tau/32
            if (n+f)%6==0:continue
            x=8+round(math.cos(theta)*r*.7);y=8+round(math.sin(theta)*r*.3)
            dot(x,y,205,230-f*20)
        dot(8,8,255,180-f*18)
    elif k==17:
        for n in range(3):
            pts=[(3+n*4+round(math.sin(a+y*.7+n)),y) for y in range(2,14)]
            line(pts,145+n*35,alpha=160+n*25)
        dot(6+(f%3),3+f,255,220)
    elif k==18:
        x=5+f%4;y=2+f%3
        line([(x,y),(x+3,y+8)],160,alpha=210);line([(x+1,y+3),(x+3,y+7)],235)
        line([(11-f%2,3),(13-f%2,8)],130,alpha=160)
    elif k==19:
        for n,(x,y) in enumerate([(5,5),(10,8),(6,11)]):
            yy=y-round(math.sin(a+n));poly([(x,yy-1),(x-1,yy+1),(x,yy+2),(x+1,yy+1)],155+n*30,90+((f+n)%4)*30)
    elif k==20:
        alpha=150+round(math.sin(a)*60)
        line([(5,12),(5,3),(9,6),(5,8),(11,11),(11,4)],220,alpha=alpha)
        line([(3,6),(4,5)],150,alpha=150);line([(12,9),(13,10)],150,alpha=150)
        y=3+f;dot(5,y,255);dot(11,14-y,255)
    elif k==21:
        x=7+round(math.sin(a));y=7+round(math.cos(a));
        poly([(x,y-5),(x+3,y-1),(x+1,y+5),(x-3,y+1)],150,220)
        line([(x,y-4),(x-1,y),(x+1,y+3)],255);line([(x-3,y+1),(x-1,y)],100)
        dot(x+2,y-2+f%3,240)
    elif k==22:
        x=7+round(math.cos(a)*2);y=8+round(math.sin(a)*2)
        poly([(x,y-3),(x+2,y),(x,y+3),(x-2,y)],140,170)
        line([(x,y-2),(x,y+1)],255);dot(x+1,y,240)
        for n in range(2):dot(4+n*7,3+(f+n*3)%9,180,170)
    elif k==23:
        pts=[(x,8+round(math.sin(a+x*.65)*2)) for x in range(2,14)]
        line(pts,130,alpha=160);line(pts[4:9],220,alpha=200)
        x=2+f;dot(x,8+round(math.sin(a+x*.65)*2),255)
    return im

def tint(im, color):
    result=Image.new('RGBA',im.size); raw=[]
    for r,g,b,a in im.get_flattened_data():raw.append((r*color[0]//255,g*color[1]//255,b*color[2]//255,a))
    result.putdata(raw);return result

def main():
    OUT.mkdir(parents=True,exist_ok=True)
    atlas=Image.new('RGBA',(128,448))
    all_frames=[];clips=[];qa=[]
    font=ImageFont.load_default()
    contact=Image.new('RGB',(720,24*77+30),(19,23,34));cd=ImageDraw.Draw(contact)
    cd.text((8,7),'DARKLIGHT / 24 efeitos ambientais / 8 quadros de 16x16 / previa 4x',font=font,fill=(239,223,187))
    for k,name in enumerate(NAMES):
        frames=[frame(k,f) for f in range(8)]
        unique=len({i.tobytes() for i in frames})
        assert unique>=6,(name,unique)
        assert all(i.getbbox() for i in frames),name
        assert all(i.getpixel((0,0))[3]==0 for i in frames),name
        qa.append({'effect':name,'frames':8,'uniqueFrames':unique,'nonEmpty':True,'transparentBorder':True})
        for f,im in enumerate(frames):
            atlas.paste(im,(f*16,k*16))
            all_frames.append({'name':f'{name}_{f:02}','rect':[f*16,k*16,16,16],
                'pivot':[.5,.5],'durationMs':125,'effect':name,'frame':f})
            preview=tint(im,COLORS[k]).resize((64,64),Image.Resampling.NEAREST)
            contact.paste(preview,(190+f*65,32+k*77),preview)
        cd.text((8,42+k*77),f'{k:02} {LABELS[k]}',font=font,fill=COLORS[k])
        gifs=[]
        for im in frames:
            bg=Image.new('RGBA',(64,64),(19,23,34,255))
            bg.alpha_composite(tint(im,COLORS[k]).resize((64,64),Image.Resampling.NEAREST))
            gifs.append(bg.convert('RGB'))
        gifs[0].save(OUT/f'{name}.gif',save_all=True,append_images=gifs[1:],duration=125,loop=0,optimize=False)
        clips.append({'name':name,'frames':[f'{name}_{f:02}' for f in range(8)],'loop':True,'durationMs':1000})
    # Reuse the exact original stamps in the legacy UV footprint at bottom-left.
    text=RUNTIME.read_text(encoding='utf-8-sig')
    patterns=re.findall(r'"([.+#/]{71})"',text)
    assert len(patterns)==32,len(patterns)
    for i,stamp in enumerate(patterns):
        for y in range(8):
            for x in range(8):
                c=stamp[y*9+x]
                if c!='.':atlas.putpixel((i%4*8+x,440-i//4*8+y),(255,255,255,255 if c=='#' else 122))
    atlas.save(OUT/'veil-environment.png')
    contact.save(OUT/'contact.png')
    sha=hashlib.sha256((OUT/'veil-environment.png').read_bytes()).hexdigest()
    manifest={'image':'veil-environment.png','nativeSize':[128,448],'logicalCell':[16,16],
      'sha256':sha,'origin':'top-left','environmentRows':24,'environmentFrames':192,
      'legacyFootprint':[0,384,32,64],'pixelsPerUnit':96,'palette':'grayscale masks tinted per region at runtime',
      'authorship':'Original programmatic pixel art. Existing 32 fallback stamps preserved from project.',
      'frames':all_frames,'clips':clips}
    (OUT/'manifest.json').write_text(json.dumps(manifest,ensure_ascii=False,indent=2),encoding='utf-8')
    (OUT/'qa.json').write_text(json.dumps({'effects':qa,'allFrames':192,'sha256':sha},indent=2),encoding='utf-8')
    print(json.dumps({'effects':24,'frames':192,'minUnique':min(q['uniqueFrames'] for q in qa),'sha256':sha}))

if __name__=='__main__':main()
