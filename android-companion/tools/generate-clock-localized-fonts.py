"""Renamed OFL clock fonts for explicit English/Persian/Arabic numeral styles."""
from pathlib import Path
from copy import deepcopy
from math import hypot, cos, sin, pi
from fontTools.ttLib import TTFont
from fontTools.varLib.instancer import instantiateVariableFont
from fontTools import subset
from fontTools.fontBuilder import FontBuilder
from fontTools.pens.ttGlyphPen import TTGlyphPen
from fontTools.pens.basePen import BasePen
ROOT=Path(__file__).resolve().parents[1]/"app/src/main/res/font"
SCRIPTS={"en":0x30,"fa":0x6f0,"ar":0x660}
FACES=[
 ("standard","vazirmatn.ttf",600),
 ("bold","vazirmatn.ttf",800),
 ("thin","vazirmatn.ttf",230),
 ("geometry","estedad.ttf",700),
 ("ring","vazirmatn.ttf",500),
]
chars=set(range(32,127))|set(range(0x0600,0x0700))|{0x200c,0x200d,0x200e,0x200f,0x202f}
def rename(f,family):
    table=f["name"]
    for record in list(table.names):
        if record.nameID in (1,2,3,4,6,16,17,18,20,21,22,25):table.names.remove(record)
    for platform,encoding,lang in ((3,1,0x409),(1,0,0)):
        for nameid,value in ((1,family),(2,"Regular"),(3,family+" 1.0"),(4,family),(6,family.replace(" ","")+"-Regular"),(16,family),(17,"Regular")):
            table.setName(value,nameid,platform,encoding,lang)
    f["OS/2"].fsSelection=(f["OS/2"].fsSelection&~0x20)|0x40
    f["head"].macStyle&=~1
def remap(f,base):
    cmap=f.getBestCmap()
    for table in f["cmap"].tables:
        if table.isUnicode():
            for i in range(10):
                glyph=cmap[base+i]
                for target in SCRIPTS.values():table.cmap[target+i]=glyph
def check(path):
    cmap=TTFont(path).getBestCmap()
    assert all(cmap[48+n]==cmap[0x660+n]==cmap[0x6f0+n] for n in range(10))
for face,source,weight in FACES:
    basefont=instantiateVariableFont(TTFont(ROOT/source),{"wght":weight},inplace=False)
    for script,base in SCRIPTS.items():
        f=deepcopy(basefont);remap(f,base)
        opts=subset.Subsetter(options=subset.Options());opts.populate(unicodes=chars);opts.subset(f)
        rename(f,"H Suite Clock "+face.title()+" "+script.upper())
        path=ROOT/f"hsuite_clock_{face}_{script}.ttf";f.save(path);check(path);print(path.name,path.stat().st_size)

# For Persian and Arabic outline faces, stroke the actual OFL source numeral
# contours into hollow outlines. Original English seven-segment digits remain.
class Flatten(BasePen):
    def __init__(self,glyphset):super().__init__(glyphset);self.paths=[];self.points=[]
    def _moveTo(self,p):self.points=[p]
    def _lineTo(self,p):self.points.append(p)
    def _qCurveToOne(self,p1,p2):
        p0=self.points[-1]
        for j in range(1,13):
            t=j/12;u=1-t;self.points.append((u*u*p0[0]+2*u*t*p1[0]+t*t*p2[0],u*u*p0[1]+2*u*t*p1[1]+t*t*p2[1]))
    def _curveToOne(self,p1,p2,p3):
        p0=self.points[-1]
        for j in range(1,17):
            t=j/16;u=1-t;self.points.append(tuple(u**3*p0[k]+3*u*u*t*p1[k]+3*u*t*t*p2[k]+t**3*p3[k] for k in range(2)))
    def _closePath(self):
        if self.points:self.paths.append(self.points+[self.points[0]])
        self.points=[]
    def _endPath(self):
        if self.points:self.paths.append(self.points)
        self.points=[]
def poly(pen,points):
    points=[(round(x),round(y)) for x,y in points]
    if len(set(points))<3:return
    pen.moveTo(points[0])
    for x in points[1:]:pen.lineTo(x)
    pen.closePath()
def outline(glyphset,name,radius):
    flattened=Flatten(glyphset);glyphset[name].draw(flattened);pen=TTGlyphPen(None)
    for path in flattened.paths:
        for (x1,y1),(x2,y2) in zip(path,path[1:]):
            dx=x2-x1;dy=y2-y1;length=hypot(dx,dy)
            if length<.01:continue
            nx=-dy/length*radius;ny=dx/length*radius
            poly(pen,[(x1+nx,y1+ny),(x2+nx,y2+ny),(x2-nx,y2-ny),(x1-nx,y1-ny)])
        for x,y in path[:-1]:
            poly(pen,[(x+radius*cos(-2*pi*i/10),y+radius*sin(-2*pi*i/10)) for i in range(10)])
    return pen.glyph()
source=instantiateVariableFont(TTFont(ROOT/"vazirmatn.ttf"),{"wght":800},inplace=False)
gs=source.getGlyphSet();cmap=source.getBestCmap();upm=source["head"].unitsPerEm
for script in ("fa","ar"):
    base=SCRIPTS[script];glyphs={};metrics={};mapping={}
    for name in (".notdef","space"):
        glyphs[name]=TTGlyphPen(None).glyph();metrics[name]=(upm//3,0)
    mapping[32]="space"
    for i in range(11):
        old=cmap[base+i] if i<10 else cmap[58];name=f"digit{i}" if i<10 else "colon"
        g=outline(gs,old,upm*.022);g.recalcBounds(None)
        if len(g.flags):g.flags[0]|=0x40
        glyphs[name]=g;metrics[name]=(source["hmtx"].metrics[old][0],getattr(g,"xMin",0))
        for target in SCRIPTS.values():mapping[target+i if i<10 else 58]=name
    fb=FontBuilder(upm,isTTF=True);fb.setupGlyphOrder(list(glyphs));fb.setupCharacterMap(mapping);fb.setupGlyf(glyphs);fb.setupHorizontalMetrics(metrics)
    fb.setupHorizontalHeader(ascent=source["hhea"].ascent,descent=source["hhea"].descent)
    family="H Suite Clock Outline "+script.upper()
    fb.setupNameTable({"familyName":family,"styleName":"Regular","uniqueFontIdentifier":family+" 1.0","fullName":family,"psName":family.replace(" ","")+"-Regular","version":"Version 1.0","copyright":"Copyright 2015 The Vazirmatn Project Authors; modified H Suite clock outline; SIL OFL 1.1.","licenseDescription":"SIL Open Font License 1.1","licenseInfoURL":"https://openfontlicense.org"})
    fb.setupOS2(sTypoAscender=source["hhea"].ascent,sTypoDescender=source["hhea"].descent,usWinAscent=source["OS/2"].usWinAscent,usWinDescent=source["OS/2"].usWinDescent);fb.setupPost()
    path=ROOT/f"hsuite_clock_outline_{script}.ttf";fb.save(path);check(path);print(path.name,path.stat().st_size)