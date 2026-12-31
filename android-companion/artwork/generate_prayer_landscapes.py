#!/usr/bin/env python3
"""Original H Suite Persian garden plates, rendered to PNG, then encoded to WebP.

Requires Pillow with libwebp. Source geometry, palette and seeded detail below are
self-contained; no network, fonts, copied reference pixels or other image inputs.
Run: python artwork/generate_prayer_landscapes.py --masters /tmp/hsuite-prayer-png
"""
import argparse
import hashlib
import math
import random
from pathlib import Path
from PIL import Image, ImageColor, ImageDraw, ImageFilter, ImageStat

BASE_W, BASE_H = 720, 312
SCALE = 4  # render 2x supersampled relative to the delivered 1440x624 bitmap
FINAL_SIZE = (1440, 624)


def rgb(value):
    return ImageColor.getrgb(value)


def blend(a, b, t):
    return tuple(round(x + (y-x)*t) for x, y in zip(a, b))


def render(night: bool) -> Image.Image:
    rng = random.Random(208 if night else 207)
    w, h = BASE_W*SCALE, BASE_H*SCALE
    im = Image.new("RGB", (w,h))
    d = ImageDraw.Draw(im)

    def xy(v): return tuple(round(a*SCALE) for a in v)
    def rect(box, c, outline=None, width=1):
        d.rectangle(xy(box), fill=c, outline=outline, width=max(1,round(width*SCALE)))
    def rounded(box, r, c, outline=None, width=1):
        d.rounded_rectangle(xy(box), radius=round(r*SCALE), fill=c, outline=outline,
                            width=max(1,round(width*SCALE)))
    def ellipse(box, c, outline=None, width=1):
        d.ellipse(xy(box), fill=c, outline=outline, width=max(1,round(width*SCALE)))
    def poly(points, c, outline=None):
        d.polygon([xy(p) for p in points], fill=c, outline=outline)
    def line(points, c, width=1):
        d.line([xy(p) for p in points], fill=c, width=max(1,round(width*SCALE)), joint="curve")
    def curve(p0,p1,p2,p3, n=24):
        return [tuple((1-t)**3*p0[k]+3*(1-t)**2*t*p1[k]+3*(1-t)*t*t*p2[k]+t**3*p3[k]
                      for k in range(2)) for t in (i/n for i in range(n+1))]
    def arch(cx, top, half, foot, fill, outline=None):
        # Pointed iwan profile; bottom extends to courtyard threshold.
        points=[(cx-half,foot),(cx-half,top+half)]
        points+=curve((cx-half,top+half),(cx-half,top+half*.49),(cx-8,top+5),(cx,top))
        points+=curve((cx,top),(cx+8,top+5),(cx+half,top+half*.49),(cx+half,top+half))
        points.append((cx+half,foot))
        poly(points, fill, outline)
    def diamond(x,y,r,c):
        poly([(x,y-r),(x+r,y),(x,y+r),(x-r,y)],c)

    # Soft layered sky and a separately composited celestial glow.
    top=rgb("#142b50" if night else "#7cc0d1")
    horizon=rgb("#e8a6a1" if night else "#fff0be")
    for y in range(h):
        t=min(1,y/(SCALE*192))
        d.line([(0,y),(w,y)],fill=blend(top,horizon,t))
    glow_center=(507 if night else 170,72)
    glow=Image.new("RGBA", im.size)
    gd=ImageDraw.Draw(glow)
    r=57 if night else 90
    for rad in range(r,0,-1):
        a=round((1-rad/r)* (48 if night else 100))
        gx, gy=glow_center
        gd.ellipse(xy((gx-rad,gy-rad,gx+rad,gy+rad)),fill=(255,228,167,a))
    im=Image.alpha_composite(im.convert("RGBA"),glow).convert("RGB"); d=ImageDraw.Draw(im)
    sx,sy=glow_center
    ellipse((sx-24,sy-24,sx+24,sy+24),"#ffe6a7" if night else "#ffdb8b")
    if night:
        ellipse((sx-14,sy-30,sx+31,sy+13),"#263b61")
        for _ in range(43):
            x,y=rng.randrange(12,710),rng.randrange(10,138)
            if ((x-sx)**2+(y-sy)**2)<39**2: continue
            r=rng.choice([.55,.7,1,1.2])
            ellipse((x-r,y-r,x+r,y+r),rng.choice(["#dfe8f1","#ffe8ba","#b0c0db"]))
        for x,y in [(82,47),(570,36),(640,89),(250,25)]:
            line([(x-3,y),(x+3,y)],"#c5d7e4",.7)
            line([(x,y-3),(x,y+3)],"#c5d7e4",.7)
    else:
        for x,y in [(70,84),(245,33),(555,62),(645,95)]:
            c="#e6f1e2"
            rounded((x-38,y,x+38,y+5),2.5,c)
            ellipse((x-25,y-6,x+16,y+5),c)
        for x,y in [(235,83),(257,75),(275,82)]:
            line([(x-6,y-1),(x,y+2),(x+6,y-1)],"#557f83",1.1)

    # Layered Alborz-inspired imaginary terrain; not a depiction of a specific real shrine.
    ridge=[(0,175),(55,125),(103,149),(160,94),(220,147),(270,112),(310,163),
           (383,122),(429,151),(493,94),(555,134),(610,117),(670,154),(720,130),
           (720,312),(0,312)]
    poly(ridge,"#57768e" if night else "#a1c6b9")
    poly([(101,149),(160,94),(220,147),(177,131),(160,113),(143,132)],"#b3c4cc" if night else "#edf4de")
    poly([(429,151),(493,94),(555,134),(505,120),(492,110),(477,131)],"#a4b5c7" if night else "#e5efda")
    poly([(0,186),(45,158),(110,175),(181,139),(250,181),(340,149),(425,177),
          (515,145),(611,176),(720,155),(720,312),(0,312)],"#435d73" if night else "#7eaca0")
    poly([(0,197),(87,170),(185,199),(270,180),(350,195),(430,175),(515,196),
          (620,176),(720,196),(720,312),(0,312)],"#315761" if night else "#589585")

    # A calm Persian garden and stone courtyard. The water rill centres the composition.
    rect((0,190,720,312),"#234f50" if night else "#468877")
    poly([(291,205),(427,205),(624,312),(96,312)],"#8b8184" if night else "#d1b591")
    poly([(310,205),(410,205),(489,312),(231,312)],"#b2a5a0" if night else "#e8d1ae")
    for y in [225,242,262,286,311]:
        t=(y-205)/107
        line([(310-152*t,y),(410+152*t,y)],"#7a777d" if night else "#b69f86",.8)
    for xend in [160,214,506,560]:
        line([(360+(xend-360)*.19,207),(xend,312)],"#78777e" if night else "#b8a084",.7)
    # Water and rounded reflecting pool with geometric border.
    poly([(337,213),(383,213),(414,312),(306,312)],"#45595f" if night else "#ac9f87")
    poly([(342,216),(378,216),(406,312),(314,312)],"#356477" if night else "#6eb4aa")
    for y in range(229,312,9):
        t=(y-216)/96
        a=343-29*t; b=377+29*t
        x=rng.uniform(a+2,b-2)
        length=min(b-x-1,rng.uniform(6,18))
        if length>0: line([(x,y),(x+length,y)],"#9ab4c0" if night else "#e6f2d4",.8)

    # Pavilion wings, terracotta brick, turquoise glazed tile and a tiled onion dome.
    brick="#6e788c" if night else "#c8ad86"
    cream="#c8bac0" if night else "#f5deb1"
    stone="#8f9aa6" if night else "#d7bd91"
    tile_dark="#27596b" if night else "#226865"
    tile="#3b9a98" if night else "#3caaa1"
    gold="#aab0b1" if night else "#e5bf82"
    door="#be9875" if night else "#385e55"
    rect((232,161,488,207),brick)
    rect((240,158,480,163),stone)
    for cx in [257,282,438,463]:
        arch(cx,171,8,203,cream)
        arch(cx,174,5,203,door)
        line([(cx-2,188),(cx-2,202)],gold,.6)
    rect((285,146,435,207),cream)
    rect((295,141,425,207),tile_dark)
    rect((303,147,417,207),tile)
    for yy in range(150,205,10):
        for xx in range(306,418,10):
            if not 321<xx<399:
                diamond(xx,yy,3,gold)
                diamond(xx,yy,1.5,cream)
    arch(360,150,32,207,gold)
    arch(360,155,26,207,tile_dark)
    arch(360,160,20,207,door)
    rect((356,178,364,207),"#b89275" if night else "#4b8476")
    if night:
        rect((358,184,362,205),"#f3cda1")
        ellipse((346,170,352,176),"#f6d6a4")
        ellipse((368,170,374,176),"#f6d6a4")
    line([(285,145),(435,145)],gold,3)
    line([(275,207),(445,207)],stone,4)
    rounded((315,130,405,145),1,cream)
    rect((323,121,397,131),tile_dark)
    for xx in range(328,397,9): diamond(xx,126,2,gold)
    dome=curve((322,122),(309,106),(341,89),(360,72),32)+curve((360,72),(379,89),(411,106),(398,122),32)
    poly(dome+[(322,122)],tile)
    left=curve((322,122),(309,106),(341,89),(360,72))
    right=curve((360,72),(379,89),(411,106),(398,122))
    line(left,"#96cfbe" if night else "#c4e5c3",1.5)
    line(right,"#1d5565" if night else "#26857e",1.5)
    for a in [-1,-.65,-.3,.3,.65,1]:
        ribs=curve((360+38*a,120),(360+44*a,105),(360+16*a,87),(360,73))
        line(ribs,"#277682" if night else "#2a8983",1)
    for y,rx in [(100,23),(109,32),(118,39)]:
        for xx in range(int(360-rx+5),int(360+rx-5),7):
            diamond(xx,y,1.3,gold)
    line([(360,64),(360,73)],gold,2)
    ellipse((357,61,363,67),gold)

    # Slender ornamental minarets, cypresses and spring trees on the flanks.
    for x in (282,438):
        rect((x-4,128,x+4,205),stone)
        rect((x-7,124,x+7,130),cream)
        rect((x-4,113,x+4,124),tile_dark)
        poly([(x-7,114),(x,101),(x+7,114)],tile)
        line([(x,97),(x,103)],gold,1.3)
        for y in range(137,203,12): line([(x-4,y),(x+4,y)],tile_dark,.7)
    for x,y,k in [(118,198,1.0),(161,205,.85),(208,206,.8),(512,206,.8),(560,205,.85),(603,198,1.0)]:
        rect((x-1.6*k,y-19*k,x+1.6*k,y+4*k),"#694e4b" if night else "#865b3f")
        tree=curve((x,y-84*k),(x-18*k,y-65*k),(x-23*k,y-17*k),(x,y),18)
        tree+=curve((x,y),(x+23*k,y-17*k),(x+18*k,y-65*k),(x,y-84*k),18)
        poly(tree,"#163d43" if night else "#256c5e")
        highlight=curve((x,y-79*k),(x-11*k,y-53*k),(x-14*k,y-18*k),(x,y-6*k))
        line(highlight,"#4c7878" if night else "#75b599",1.6)
    for x,y,k in [(25,286,1.05),(80,257,.81),(640,257,.81),(695,286,1.05)]:
        trunk="#59494d" if night else "#815843"
        line([(x,y),(x-4*k,y-60*k),(x+6*k,y-98*k)],trunk,5*k)
        branches=[(-31,-80),(-15,-103),(18,-88),(33,-69),(0,-119)]
        for dx,dy in branches:
            line([(x-4*k,y-63*k),(x+dx*k,y+dy*k)],trunk,2.3*k)
        for dx,dy in branches:
            for _ in range(23):
                bx=x+(dx+rng.uniform(-13,13))*k
                by=y+(dy+rng.uniform(-11,11))*k
                rad=rng.uniform(2.5,6.5)*k
                c=rng.choice(["#b4788c","#c997a3","#e1b4b7"] if night else ["#dba6a5","#e9b9ac","#f5d4bd"])
                ellipse((bx-rad,by-rad,bx+rad,by+rad),c)
                if rng.random()<.28: ellipse((bx-1,by-1,bx+1,by+1),"#eed3a8")
    for x,y in [(126,270),(182,244),(209,238),(511,238),(538,244),(594,270)]:
        ellipse((x-22,y-5,x+22,y+6),"#153d42" if night else "#266957")
        for _ in range(13):
            dx=rng.uniform(-19,19); dy=rng.uniform(-5,1)
            ellipse((x+dx-1.2,y+dy-1.2,x+dx+1.2,y+dy+1.2),
                    rng.choice(["#caaac3","#f0cfa6"] if night else ["#e9a2a8","#f4d99b","#f9d8d6"]))
    # Foreground ornamental leaf elements frame the scene without obscuring the building.
    for x,sign in [(0,1),(720,-1)]:
        poly([(x,312),(x,273),(x+sign*28,288),(x+sign*76,312)],"#163840" if night else "#216758")
        for j in range(8):
            px=x+sign*(j*7+5); py=306-j*.8
            poly([(px,py),(px+sign*6,py-13),(px+sign*17,py-15),(px+sign*9,py-3)],
                 "#356a69" if night else "#67a890")
    return im.resize(FINAL_SIZE,Image.Resampling.LANCZOS)


def main():
    here=Path(__file__).resolve().parent
    parser=argparse.ArgumentParser()
    parser.add_argument("--masters",required=True,type=Path,help="Output directory for the uncompressed PNG masters.")
    parser.add_argument("--resources",type=Path,default=here.parent/"app/src/main/res/drawable-nodpi")
    args=parser.parse_args()
    args.masters.mkdir(parents=True,exist_ok=True)
    args.resources.mkdir(parents=True,exist_ok=True)
    for night in [False,True]:
        name="prayer_landscape_night" if night else "prayer_landscape_day"
        png=args.masters/(name+".png")
        webp=args.resources/(name+".webp")
        render(night).save(png,"PNG",optimize=True)
        # Encode by explicitly decoding the PNG master. Runtime contains WebP only.
        with Image.open(png) as source:
            source.save(webp,"WEBP",quality=90,method=6)
        with Image.open(png) as master, Image.open(webp) as decoded:
            assert decoded.format=="WEBP" and decoded.size==master.size==FINAL_SIZE
            assert decoded.mode=="RGB" and master.mode=="RGB"
            # Verify fidelity independently of byte compression.
            from PIL import ImageChops
            error=max(ImageStat.Stat(ImageChops.difference(master,decoded)).mean)
            assert error<3, error
        print(f"{name}: {png.stat().st_size:,} PNG bytes -> {webp.stat().st_size:,} WebP bytes")
        print(f"  PNG SHA-256 {hashlib.sha256(png.read_bytes()).hexdigest()}\n  WebP SHA-256 {hashlib.sha256(webp.read_bytes()).hexdigest()}; max mean channel error {error:.3f}")


if __name__=="__main__":
    main()
