"""Generate the original H Suite outline clock digits; no external typeface data."""
from fontTools.fontBuilder import FontBuilder
from fontTools.pens.ttGlyphPen import TTGlyphPen
from pathlib import Path

ROOT=Path(__file__).resolve().parents[1]
OUT=ROOT/"app/src/main/res/font/hsuite_outline.ttf"
# Chamfered, hollow monospaced strokes. Each inner contour has opposite winding.
segments={
 "a": [(86,790),(444,790),(485,744),(444,698),(86,698),(45,744)],
 "g": [(86,443),(444,443),(485,397),(444,351),(86,351),(45,397)],
 "d": [(86,96),(444,96),(485,50),(444,4),(86,4),(45,50)],
 "b": [(454,692),(501,738),(548,692),(548,451),(501,405),(454,451)],
 "c": [(454,345),(501,391),(548,345),(548,104),(501,58),(454,104)],
 "f": [(14,692),(61,738),(108,692),(108,451),(61,405),(14,451)],
 "e": [(14,345),(61,391),(108,345),(108,104),(61,58),(14,104)],
}
patterns=["abcdef","bc","abdeg","abcdg","bcfg","acdfg","acdefg","abc","abcdefg","abcdfg"]
def contour(pen, points):
    pen.moveTo(points[0])
    for point in points[1:]: pen.lineTo(point)
    pen.closePath()
def ring(pen, points):
    contour(pen, points)
    x=sum(p[0] for p in points)/len(points);y=sum(p[1] for p in points)/len(points)
    # Explicit inset in short and long dimensions; keep the stroke bold at small sizes.
    xs=[p[0] for p in points];ys=[p[1] for p in points]
    sx=max(.15,1-62/(max(xs)-min(xs)));sy=max(.15,1-62/(max(ys)-min(ys)))
    inner=[(round(x+(a-x)*sx),round(y+(b-y)*sy)) for a,b in points]
    contour(pen,list(reversed(inner)))
glyphs={}; metrics={}; cmap={}
def add(name,advance,parts):
    pen=TTGlyphPen(None)
    for poly in parts:ring(pen,poly)
    glyphs[name]=pen.glyph();metrics[name]=(advance,0 if not parts else min(x for poly in parts for x,y in poly))
add(".notdef",580,[]);add("space",220,[]);cmap[32]="space"
for digit,pattern in enumerate(patterns):
    name=f"digit{digit}"
    # Separate the narrow numeral 1 from the next glyph; its centered
    # stem and characteristic foot avoid the visual illusion of "13" = "8".
    if digit==1:
        stem=[(240,115),(240,691),(160,620),(120,668),(260,790),(340,790),(340,115),(443,115),(443,13),(137,13),(137,115)]
        add(name,570,[stem])
    else:add(name,570,[segments[key] for key in pattern])
    for base in (0x30,0x660,0x6F0):cmap[base+digit]=name
add("colon",196,[[(45,530),(142,530),(142,435),(45,435)],[(45,270),(142,270),(142,175),(45,175)]])
cmap[58]="colon"
fb=FontBuilder(1000,isTTF=True);fb.setupGlyphOrder(list(glyphs));fb.setupCharacterMap(cmap)
fb.setupGlyf(glyphs);fb.setupHorizontalMetrics(metrics);fb.setupHorizontalHeader(ascent=850,descent=-100)
fb.setupNameTable({"familyName":"H Suite Outline","styleName":"Regular","uniqueFontIdentifier":"H Suite Outline 1.0","fullName":"H Suite Outline","psName":"HSuiteOutline-Regular","version":"Version 1.0","copyright":"Original H Suite clock glyphs, 2026; see repository license."})
fb.setupOS2(sTypoAscender=850,sTypoDescender=-100,usWinAscent=850,usWinDescent=100);fb.setupPost()
fb.save(OUT)
print(OUT,OUT.stat().st_size)