"""Raise editable Source Serif lettering on the existing A4 study materials.
Run from the repository root. Dependencies: numpy, fonttools, mapbox-earcut.
The camera is on local -Z. Dimensions below are in millimetres.
"""
from pathlib import Path
import json
import numpy as np
from fontTools.pens.basePen import BasePen
from fontTools.ttLib import TTFont
import mapbox_earcut as ear

font = TTFont('Assets/Demo02/Art/UI/Fonts/SourceSerif4-Semibold.ttf')
glyphs = font.getGlyphSet()
units = font['head'].unitsPerEm
names = font.getBestCmap()
class Outline(BasePen):
    def __init__(self):
        super().__init__(glyphs)
        self.rings = []
    def _moveTo(self,p):
        self.rings.append([np.array(p)])
    def _lineTo(self,p):
        self.rings[-1].append(np.array(p))
    def _qCurveToOne(self,q,p):
        a=self.rings[-1][-1]
        q,p=np.array(q),np.array(p)
        if np.linalg.norm(2*q-a-p)>15:
            self._lineTo(.25*(a+2*q+p))
        self._lineTo(p)
    def _closePath(self):
        if np.array_equal(self.rings[-1][-1],self.rings[-1][0]):
            self.rings[-1].pop()
def area(v):
    return np.sum(v[:,0]*np.roll(v[:,1],-1)-v[:,1]*np.roll(v[:,0],-1))*.5
def inside(p,poly):
    x,y=poly.T
    xx,yy=np.roll(poly,-1,axis=0).T
    return np.sum(((y>p[1])!=(yy>p[1])) & (p[0]<x+(xx-x)*(p[1]-y)/(yy-y+1e-10)))%2
def relief(rings):
    solids=[r for r in rings if area(r)<0]
    holes=[r for r in rings if area(r)>0]
    assert solids
    for shell in solids:
        paths=[shell]+[h for h in holes if inside(h[0],shell)]
        poly=np.concatenate(paths)
        ends=np.cumsum([len(p) for p in paths],dtype='uint32')
        tt=ear.triangulate_float32(poly.astype('float32'),ends).reshape(-1,3)
        i=len(V)
        size=len(poly)
        for h in (.10,0.):
            V.extend((x,h,z) for x,z in poly)
        for a,b,c in tt.tolist():
            T.extend((i+c,i+b,i+a,i+size+a,i+size+b,i+size+c))
        for r in paths:
            for a in range(len(r)):
                b=(a+1)%len(r)
                T.extend((i+a,i+b+size,i+b,i+a,i+a+size,i+b+size))
            i+=len(r)
def row(label,y,height,margin=82):
    letters=[glyphs[names[ord(c)]] for c in label]
    width=sum(g.width for g in letters)
    s=min(height/units,margin*2/width)
    x=-s*width/2
    for g in letters:
        pen=Outline()
        g.draw(pen)
        if pen.rings:
            relief([np.array(r)*s+[x,y] for r in pen.rings])
        x+=s*g.width
def line(y,w=84,h=.8):
    relief([np.array([[-w,y],[-w,y+h],[w,y+h],[w,y]])])
def section(title,subtitle,y):
    row(title,y,13)
    row(subtitle,y-18,9.5)
    for offset in [34,46,58]:
        line(y-offset,80,.42)
documents=[
    ('Task','Assessment task','Learning outcomes','Question 1','First response','Question 2','Second response'),
    ('Rubric','Marking rubric','Assessment criteria','Question 1','Criterion and marks','Question 2','Criterion and marks'),
    ('Work','Student work','Response sheet','Question 1','Selected passage','Question 2','Selected passage'),
    ('Notes','Review notes','Assessment studio','Evidence','Selected passage','Observations','Reason for the mark')]
output=[]
for key,heading,kicker,t1,s1,t2,s2 in documents:
    V,T=[],[]
    row(kicker,116,9)
    line(107,80,.55)
    row(heading,80,21)
    line(67,81,1.5)
    line(64,81,.5)
    section(t1,s1,40)
    section(t2,s2,-52)
    line(-123,82,1.2)
    coords=(np.asarray(V)*.001).round(7)
    tris=np.asarray(T).reshape(-1,3)
    a,b,c=coords[tris].transpose(1,0,2)
    T=tris[np.linalg.norm(np.cross(b-a,c-a),axis=1)>1e-14].reshape(-1).tolist()
    assert len(T)%3==0 and min(T)==0 and max(T)<len(coords)<65535
    assert abs(coords[:,0]).max()<.09 and abs(coords[:,2]).max()<.14
    a,b,c=coords[np.asarray(T).reshape(-1,3)].transpose(1,0,2)
    assert np.linalg.norm(np.cross(b-a,c-a),axis=1).min()>1e-14
    print(key,len(V),len(T)//3)
    output.append(dict(name=key,v=coords.round(7).reshape(-1).tolist(),t=T))
Path(__file__).with_name('Lettering.json').write_text(json.dumps(dict(parts=output),separators=(',',':')))

