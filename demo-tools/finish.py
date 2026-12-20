"""Portrait edit of the transparent native pet and wardrobe window recordings."""
import math, subprocess, sys, functools, random
from pathlib import Path
from PIL import Image, ImageFont, ImageDraw, ImageFilter
import imageio_ffmpeg as ff
from math import sin,cos,exp,pi
W,H,F=1080,1920,30
def ease(t):
    t=max(0,min(1,t))
    return t*t*(3-2*t)
@functools.lru_cache(None)
def font(px,b=True):
    return ImageFont.truetype(("Bold" if b else "Regular")+".otf",px)
def label(d,x,y,caption,px,c,b=True,anchor="mm"):
    d.text((round(x),round(y)),caption,font=font(px,b),fill=c,anchor=anchor)
def wallpaper():
    # Layered twilight backdrop. Native window pixels are only composited on top.
    bg=Image.new("RGB",(W,H))
    d=ImageDraw.Draw(bg)
    stops=[(0,(16,17,50)),(420,(45,42,103)),(910,(104,95,172)),(1260,(236,164,156)),(1400,(119,98,165)),(1650,(37,33,77)),(1920,(17,18,46))]
    for (y0,a),(y1,b) in zip(stops,stops[1:]):
        for y in range(y0,y1):
            k=(y-y0)/(y1-y0)
            d.line((0,y,W,y),tuple(round(u*(1-k)+v*k) for u,v in zip(a,b)))
    for i,c in enumerate(['#ab85b1','#8f71a6','#685888','#463e77']):
        pts=[(x,int(1150+42*i+38*sin(.009*x+i*2)+23*sin(.022*x+.3*i)+9*sin(.05*x)+60*sin(.003*x))) for x in range(-10,W+16,4)]
        d.polygon(pts+[(W,1360),(0,1360)],fill=c)
    rng=random.Random(91)
    d=ImageDraw.Draw(bg,"RGBA")
    for _ in range(750):
        x,y=rng.randint(0,W),rng.randint(1360,1710)
        d.line((x,y,x+rng.randint(3,80),y),(253,207,234,rng.randint(12,45)),rng.randint(1,3))
    for _ in range(270):
        x,y=rng.randrange(W),rng.randrange(1050)
        if y<340 and 85<x<990:continue
        r=rng.choice([1,1,1,2,2,3])
        d.ellipse((x-r,y-r,x+r,y+r),(255,245,222,rng.randint(38,206)))
    return bg
bg=wallpaper()
chapters=[
 (0,'摸一下，她会说什么？','单击头部','摸摸龙角'),
 (62,'再点两下试试','双击','切换形态'),
 (119,'今天穿哪一套？','W','打开衣橱'),
 (226,'选这件，上班了','穿上这套','代码连帽衫'),
 (283,'我写代码，她也写','T','一起敲键盘'),
 (372,'才敲了几秒……','睡觉','自动换上睡裙'),
 (462,'睡着了还能摸吗？','单击头部','听听她的梦话')]
def pointer(i):
    points=[(0,748,941),(7,557,796),(16,568,795),(36,910,1020),(61,679,902),(68,568,798),(73,568,797),(101,921,910),(125,884,896),(140,334,881),(156,735,988),(166,735,988),(193,924,772),(210,922,772),(230,931,1166),(234,931,1166),(252,1020,1300),(449,1060,1250),(475,274,1112),(488,274,1112),(510,861,1174),(540,1022,1192)]
    for (a,x,y),(b,u,v) in zip(points,points[1:]):
        if a<=i<b:
            s=ease((i-a)/(b-a))
            return round(x+(u-x)*s),round(y+(v-y)*s)
def compose(i):
    im=bg.copy()
    d=ImageDraw.Draw(im,"RGBA")
    for j in range(18):
        x=60+int((j*347+23*sin(i/62+j))%956);y=382+int(710*((.07*j-i/2900)%1))
        r=3+5*(.5+.5*sin(i/18+j*14))
        d.polygon([(x-r,y),(x-1,y-2),(x,y-1.55*r),(x+1,y-2),(x+r,y),(x+1,y+2),(x,y+r*1.55),(x-1,y+2)],fill=(255,243,196,170))
    idx=max(j for j,q in enumerate(chapters) if q[0]<=i)
    start,title,key,hint=chapters[idx]
    label(d,86,125,'小傻龙  /  4.0',35,'#f7d99c',True,'lm')
    label(d,992,125,'Windows  实机演示',32,'#d0cfee',False,'rm')
    label(d,540,256+12*(1-ease((i-start)/6)),title,81,'#fffafd')
    with Image.open('frames/%04d.png'%i) as img:
        img=img.convert("RGBA")
        if 126<=i<232:
            width=1004; height=round(width*img.height/img.width)
            rect=(38,585,1042,585+height)
            d.rounded_rectangle((33,531,1047,594+height),radius=20,fill='#f8f7ff')
            label(d,58,560,"小傻龙 · 换装",23,"#393054",False,"lm")
            label(d,1007,558,"×",29,"#393054",False)
            im.paste(img.resize((width,height),Image.Resampling.LANCZOS),(38,585))
        else:
            d.ellipse((264,1327,816,1361),fill=(20,17,60,100))
            box=img.getchannel('A').getbbox()
            if not box and i%30==10: raise ValueError('Empty WPF capture '+str(i))
            im.paste(img,((W-img.width)//2,1359-img.height),img)
    if i<251 or i>=456:
        x,y=pointer(i)
        for k in [7,65,69,157,194,232,475]:
            t=(i-k)/14
            if 0<=t<1:
                r=17+51*t
                d.ellipse((x-r,y-r,x+r,y+r),outline=(255,244,177,int(250*(1-t))),width=5)
        pts=[(x+u,y+v) for u,v in [(0,0),(3,53),(16,41),(26,63),(36,58),(26,37),(44,36)]]
        d.polygon(pts,fill="#fffefa")
        d.line(pts+[pts[0]],fill="#24213e",width=4,joint="curve")
    kw=d.textlength(key,font=font(40))+62
    hw=d.textlength(hint,font=font(43))
    left=(W-kw-33-hw)/2
    d.rounded_rectangle((left,1480,left+kw,1565),radius=20,fill='#ffdfa5')
    label(d,left+kw/2,1519,key,40,'#352249')
    label(d,left+kw+33,1520,hint,43,'#ffffff',True,'lm')
    for j in range(len(chapters)):
        x=166+j*109; y=1679
        d.rounded_rectangle((x,y,x+92,y+8),4,fill=(204,201,245,66))
        percent=min(1,max(0,(i-chapters[j][0]+1)/((chapters[j+1][0] if j+1<len(chapters) else 540)-chapters[j][0])))
        if percent>0:d.rounded_rectangle((x,y,x+max(8,92*percent),y+8),4,fill='#ffdea3')
    if i>531: im=Image.blend(im,Image.new("RGB",im.size,'#11122e'),ease((i-531)/9))
    return im
out="XiaoShaLong-4.0-Windows-Demo.mp4"
if len(list(Path("frames").glob("*.png")))!=540: raise ValueError("Incomplete window footage")
p=subprocess.Popen([ff.get_ffmpeg_exe(),"-hide_banner","-loglevel","error","-y","-f","rawvideo","-pix_fmt","rgb24","-s","1080x1920","-r","30","-i","-","-i","bg.wav","-map","0:v","-map","1:a","-c:v","libx264","-crf","16","-preset","veryfast","-threads","3","-pix_fmt","yuv420p","-c:a","aac","-b:a","192k","-movflags","+faststart",out],stdin=subprocess.PIPE)
try:
    for n in range(540):
        p.stdin.write(compose(n).tobytes())
finally:
    p.stdin.close()
    if p.wait(): raise SystemExit("H.264 encode failed")
subprocess.run([sys.executable,'demo-tools/check.py'],check=True)
