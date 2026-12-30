"""Original H Suite glyph family. Run with Pillow; outputs are versioned assets."""
from pathlib import Path
from PIL import Image, ImageDraw

OUT=Path(__file__).parent / "Center" / "icons"
OUT.mkdir(exist_ok=True)
COLORS={"center":"#177C83","traffic":"#157A78","player":"#6E63BA","downloads":"#3576BE","tasks":"#267B67","calendar":"#176F87","focus":"#BA644A","notes":"#A17935","storage":"#496E9F","drop":"#335FA6","clipboard":"#586DA4","gallery":"#8A629D","remote":"#237F85","phone":"#177C83","server":"#386D95","link":"#247D83","help":"#5276A0","update":"#267B67","theme":"#8F64B1","play":"#3D7C85","pause":"#6774A2","save":"#267B67","stop":"#9A5362"}
S=4
ink="#FFFFFF"
def generate(name):
    canvas=Image.new("RGBA",(128*S,128*S))
    d=ImageDraw.Draw(canvas)
    def bb(*pts): return tuple(int(v*S) for v in pts)
    def line(points,w=6): d.line([bb(*p) for p in points],fill=ink,width=w*S,joint="curve")
    def box(a,b,c,e,r=6,w=5):d.rounded_rectangle(bb(a,b,c,e),radius=r*S,outline=ink,width=w*S)
    def ellipse(a,b,c,e,fill=False,w=5): d.ellipse(bb(a,b,c,e),fill=ink if fill else None,outline=ink,width=w*S)
    def polygon(points):d.polygon([bb(*p) for p in points],fill=ink)
    d.rounded_rectangle(bb(4,4,124,124),radius=29*S,fill=COLORS[name])
    # Small, restrained highlight gives whole family a consistent glass finish.
    d.rounded_rectangle(bb(11,11,117,117),radius=24*S,outline="#FFFFFF70",width=2*S)
    if name=="center":
        for x in (38,78):
            for y in (38,78): box(x-12,y-12,x+12,y+12,4,5)
        line([(50,38),(66,38)]);line([(50,78),(66,78)])
    elif name=="traffic":line([(25,80),(50,80),(50,65),(66,65),(66,45),(98,45)]);polygon([(98,32),(111,45),(98,58)])
    elif name=="player":ellipse(27,27,101,101);polygon([(53,43),(83,64),(53,85)])
    elif name=="downloads":
        line([(64,29),(64,78)]);line([(45,61),(64,80),(83,61)])
        line([(30,83),(30,99),(98,99),(98,83)])
    elif name=="tasks":
        box(31,27,97,101,7);line([(43,54),(50,61),(61,48)],5);line([(69,56),(84,56)],4)
        line([(43,79),(50,86),(61,73)],5);line([(69,81),(84,81)],4)
    elif name=="calendar":
        box(27,33,101,101,8);line([(27,51),(101,51)],5);line([(46,23),(46,42)],5);line([(82,23),(82,42)],5)
        for x in (43,64,85):
            for y in (66,85): ellipse(x-3,y-3,x+3,y+3,True,1)
    elif name=="focus":
        ellipse(31,38,97,104);line([(64,26),(64,36)]);line([(52,25),(76,25)]);line([(64,54),(64,73),(75,81)])
    elif name=="notes":
        box(31,26,97,102,7);line([(43,48),(85,48)],5);line([(43,64),(85,64)],5);line([(43,80),(71,80)],5)
    elif name=="storage":
        box(27,35,101,94,10);line([(29,70),(99,70)],5);ellipse(38,79,47,88,True,1);line([(61,83),(88,83)],4)
    elif name=="drop":
        line([(24,48),(91,48),(77,34)]);line([(91,48),(77,62)])
        line([(104,80),(37,80),(51,66)]);line([(37,80),(51,94)])
    elif name=="clipboard":
        box(34,33,94,101,7);box(48,27,80,40,4);line([(46,58),(82,58)]);line([(46,75),(75,75)])
    elif name=="gallery":
        box(24,30,104,97,7);ellipse(73,40,88,55,True,1);line([(30,85),(52,59),(66,77),(78,66),(99,87)],5)
    elif name=="remote":
        box(44,23,84,105,9);ellipse(58,36,70,48,True,1);line([(54,61),(74,61)],5);line([(64,51),(64,71)],5);ellipse(58,82,70,94,True,1)
    elif name=="phone":
        box(42,23,86,105,9);line([(55,33),(73,33)],4);line([(56,94),(72,94)],4)
    elif name=="server":
        box(29,31,99,61,6);box(29,67,99,97,6);ellipse(39,42,49,52,True,1);ellipse(39,78,49,88,True,1)
        line([(62,46),(87,46)],4);line([(62,82),(87,82)],4)
    elif name=="link":
        d.arc(bb(27,46,74,92),start=45,end=315,fill=ink,width=6*S)
        d.arc(bb(54,36,101,82),start=225,end=135,fill=ink,width=6*S)
        line([(52,70),(76,58)],6)
    elif name=="help":
        d.arc(bb(47,30,81,66),start=180,end=80,fill=ink,width=6*S)
        line([(68,64),(64,76)]);ellipse(60,86,68,94,True,1)
    elif name=="update":
        d.arc(bb(32,32,96,96),start=35,end=320,fill=ink,width=6*S);polygon([(89,24),(101,50),(74,45)])
    elif name=="theme":
        ellipse(32,32,96,96);d.pieslice(bb(32,32,96,96),start=90,end=270,fill=ink)
    elif name=="play":polygon([(42,30),(95,64),(42,98)])
    elif name=="pause":box(42,32,54,96,3);box(74,32,86,96,3)
    elif name=="save":
        box(29,29,99,99,7);box(45,29,83,56,3,4);box(44,74,84,99,4,5)
    elif name=="stop": d.rounded_rectangle(bb(38,38,90,90),radius=8*S,fill=ink)
    im=canvas.resize((128,128),Image.Resampling.LANCZOS)
    im.save(OUT/(name+".png"),optimize=True)
    im.save(OUT/(name+".ico"),sizes=[(16,16),(24,24),(32,32),(48,48),(64,64),(128,128)])
for name in COLORS: generate(name)
print(len(COLORS),"icons generated")
