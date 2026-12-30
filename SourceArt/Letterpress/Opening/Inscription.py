"""Before You Publish, carved Roman title and cut ruby.
Run with Python 3.13, numpy, fonttools and Shapely 2.1.
Coordinates grow downwards from the cap line. Each contour is an editable master.
LogoReference.png SHA256 e0c80cdb6a0db828b528d7b49a18060f407a64f17127a134802457092348a49f.
"""
import math,struct
from pathlib import Path
import numpy as np
from fontTools.svgLib.path import parse_path
from fontTools.pens.basePen import BasePen
from shapely import Polygon,constrained_delaunay_triangles, get_parts, distance, points
from shapely.affinity import translate,scale
out=Path(__file__).resolve().parent
class Cutter(BasePen):
 def __init__(self):
  super().__init__(None);self.rings=[]
 def _moveTo(self,p):self.rings.append([p])
 def _lineTo(self,p):self.rings[-1].append(p)
 def _curveToOne(self,a,b,end):
  p=self.rings[-1][-1]
  for i in range(1,11):
   t=i/10;s=1-t
   self._lineTo(tuple(s*s*s*p[k]+3*s*s*t*a[k]+3*s*t*t*b[k]+t*t*t*end[k] for k in (0,1)))
 def _closePath(self):pass
def shape(path):
 pen=Cutter();parse_path(path,pen);res=Polygon()
 for r in pen.rings:res=res.symmetric_difference(Polygon(r).buffer(0))
 return res.simplify(.19)
def oval(x,y,w,h):
 k=.552285
 return shape(f'M{x} {y-h} C{x+w*k} {y-h} {x+w} {y-h*k} {x+w} {y} C{x+w} {y+h*k} {x+w*k} {y+h} {x} {y+h} C{x-w*k} {y+h} {x-w} {y+h*k} {x-w} {y} C{x-w} {y-h*k} {x-w*k} {y-h} {x} {y-h} Z')
B=shape('M0 0 H91 C144 0 168 18 168 46 C168 72 150 86 120 92 C162 97 182 114 182 144 C182 185 146 202 90 202 H0 V196 C29 192 31 189 31 168 V34 C31 12 25 11 0 6 Z M71 13 V87 H87 C114 87 127 75 127 49 C127 25 114 12 87 12 Z M71 100 V165 C71 185 75 190 95 190 C126 190 139 173 139 146 C139 116 119 100 89 100 Z')
e=shape('M125 112 L40 122 C42 163 62 183 86 183 C103 183 115 175 124 161 L130 165 C119 190 100 206 69 206 C26 206 1 175 1 133 C1 90 29 60 69 60 C107 60 125 82 125 112 Z M40 111 L90 103 C90 86 83 71 68 71 C51 71 42 87 40 111 Z')
f=shape('M0 64 H23 V54 C23 12 44 -16 84 -16 C103 -16 117 -10 124 -4 L107 20 H101 C96 4 89 -6 77 -6 C58 -6 58 18 58 41 V64 H93 L88 76 H58 V174 C58 191 64 192 85 196 V202 H1 V196 C18 193 23 191 23 175 V76 H0 Z')
o=shape('M68 60 C111 60 136 93 136 133 C136 176 108 206 67 206 C26 206 0 176 0 135 C0 91 27 60 68 60 Z M64 71 C45 71 38 94 38 121 C38 160 48 195 73 195 C91 195 98 169 98 143 C98 104 89 71 64 71 Z')
r=shape('M0 72 L53 59 L57 61 V91 C71 69 84 59 102 59 C112 59 119 63 124 71 L109 100 H103 C99 91 94 84 84 84 C74 84 65 92 57 105 V174 C57 190 62 192 83 196 V202 H0 V196 C18 193 21 190 21 174 V99 C21 84 18 82 0 78 Z')
Y=shape('M0 0 H97 V6 C76 9 74 13 82 27 L123 94 L161 27 C168 14 166 9 144 6 V0 H212 V6 C194 9 187 13 173 36 L128 111 V168 C128 190 131 192 158 196 V202 H57 V196 C84 192 87 189 87 168 V114 L36 32 C24 14 17 10 0 6 Z')
u=shape('M0 70 L53 59 L56 61 V152 C56 173 62 184 79 184 C92 184 102 177 110 167 V95 C110 82 106 80 90 76 V70 L144 59 L147 61 V169 C147 186 150 187 167 189 V195 L114 206 L110 203 V181 C94 197 77 206 58 206 C30 206 19 188 19 162 V95 C19 82 15 79 0 76 Z')
P=shape('M0 0 H87 C146 0 172 24 172 57 C172 98 137 121 88 116 L70 114 V169 C70 190 75 193 101 196 V202 H0 V196 C24 193 30 191 30 169 V34 C30 13 25 9 0 6 Z M70 12 V101 C109 111 129 93 129 57 C129 25 112 10 70 12 Z')
b=shape('M0 -1 L55 -17 L58 -15 V81 C70 69 85 60 103 60 C139 60 159 87 159 127 C159 174 129 206 81 206 C63 206 52 202 39 195 L25 206 H21 V28 C21 12 17 9 0 5 Z M58 93 V162 C58 183 68 195 85 195 C107 195 120 175 120 140 C120 100 107 82 85 82 C74 82 65 86 58 93 Z')
l=shape('M0 -1 L54 -17 L57 -14 V174 C57 191 62 193 78 196 V202 H0 V196 C16 193 20 191 20 174 V28 C20 12 18 10 0 5 Z')
i=shape('M0 73 L54 59 L57 61 V174 C57 191 63 193 77 196 V202 H0 V196 C17 193 20 191 20 174 V99 C20 84 16 81 0 79 Z').union(oval(38,22,20,19))
s=shape('M98 61 L104 104 H97 C89 82 76 71 58 71 C44 71 34 79 34 91 C34 115 111 113 111 159 C111 186 90 206 54 206 C34 206 21 200 14 200 L7 205 L1 154 H8 C18 179 35 195 56 195 C73 195 82 187 82 175 C82 149 6 154 6 104 C6 78 29 60 59 60 C79 60 88 68 98 61 Z')
h=shape('M0 -1 L54 -17 L57 -15 V84 C72 68 90 60 109 60 C137 60 149 78 149 105 V174 C149 191 153 193 168 196 V202 H95 V196 C110 193 112 189 112 175 V114 C112 92 105 82 88 82 C76 82 65 89 57 97 V174 C57 191 61 193 75 196 V202 H0 V196 C17 193 20 191 20 174 V28 C20 12 16 10 0 5 Z')
verts=[];indices=[];cache={}
def col(v):return tuple(bytes.fromhex(v)) if isinstance(v,str) else v
def mix(a,b,t):
 a=col(a);b=col(b);t=max(0,min(1,t))
 return tuple(round(x+(y-x)*t) for x,y in zip(a,b))
def tri(*vs):
 for v in vs:
  x,y,z,c=v;k=struct.pack('<fff4B',x,y,z,*col(c))
  if k not in cache:cache[k]=len(verts);verts.append(k)
  indices.append(cache[k])
def write(name):
 print(name,len(verts),len(indices)//3)
 assert len(verts)<57000
 (out/(name+'.bin')).write_bytes(struct.pack('<i',len(verts))+b''.join(verts)+struct.pack('<i',len(indices))+np.array(indices,dtype='<i4').tobytes())
 verts.clear();indices.clear();cache.clear()
def faces(g):
 for face in get_parts(constrained_delaunay_triangles(g)):
  yield list(face.exterior.coords)[:3]
def plate(g,z,c,dx=0,dy=0):
 for ts in faces(g):
  tri(*[(x+dx,y+dy,z,c(x,y) if callable(c) else c) for x,y in ts])
def rim(g,h,z,Z,base,high,shine):
 # Directional reflection on each bevel facet.
 outline=g.difference(h);ts=list(faces(outline))
 if not ts:return
 verts0=np.array(ts)
 d=distance(points(verts0),g.boundary);mask=d<.001
 for pts,outer in zip(verts0,mask):
  if outer.all() or not outer.any():light=.44
  else:
   ab,ac=pts[1:]-pts[0];n=ac if outer[0]==outer[2] else ab if outer[0]==outer[1] else ac-ab
   x,y=n[1],-n[0];u=pts[outer].mean(0)-pts[~outer].mean(0)
   if u[0]*x+u[1]*y<0:x,y=-x,-y
   light=.5-.5*(x*.59+y*.81)/max(.00001,math.hypot(x,y))
  c=mix(base,high,light);v=mix(c,shine,.48)
  tri(*[(x,y,z if edge else Z,c if edge else v) for (x,y),edge in zip(pts,outer)])
def feather(g,z,col0,width=4.2):
 # Separate projected rims soften high contrast edges at a one pixel sampling pitch.
 outer=g.buffer(width,quad_segs=2)
 outlines=list(faces(outer.difference(g)))
 d=distance(points(np.array(outlines)),g.boundary)
 for ts,ds in zip(outlines,d):
  tri(*[(x,y,z,(*col0[:3],round(col0[3]*(1-min(1,b/width))))) for (x,y),b in zip(ts,ds)])
def carve(g):
 # A rear shadow, dark copper side, fine rim and champagne front.
 back=g.buffer(2.8,quad_segs=2); lip=g.buffer(1.05,quad_segs=2)
 facet=g.buffer(-2.2,quad_segs=2);top=g.buffer(-7.5,quad_segs=2)
 feather(translate(back,4,12),-15,(23,6,1,150),6)
 plate(back,-15,(18,5,1,145),4,12)
 plate(back,-12,(27,9,2,235),3,10)
 plate(lip,-9,(123,53,11,255),2,8)
 for ring in [g.exterior,*g.interiors] if g.geom_type=='Polygon' else [r for pp in g.geoms for r in [pp.exterior,*pp.interiors]]:
  p0=list(ring.coords)
  for (x,y),(X,Y) in zip(p0,p0[1:]):
   c=mix('512407ff','cc7925ff',.45+.45*math.sin(x*.028))
   a,b,d,e=(x+2,y+8,-9,c),(X+2,Y+8,-9,c),(x,y,0,'d89031ff'),(X,Y,0,'d89031ff')
   tri(a,b,d);tri(b,e,d)
 feather(lip,-.5,(245,175,80,185),4)
 rim(lip,facet,0,2,'915122ff','fff8d1ff','ffdd84ff')
 rim(facet,top,2,7,'b26920ff','fffde3ff','ffdc91ff')
 def face(x,y):
  t=(y+14)/225
  c=mix('fff7d8ff','ffc366ff',t)
  return mix(c,'fffde6ff',.42*math.exp(-((t-.68)/.135)**2)+.09*(1+math.cos(x*.042)))
 plate(top,7,face)
letters=[B,e,f,o,r,e,Y,o,u,P,u,b,l,i,s,h]
# Optical side bearings. Keep the overhang of the f and Y over the following letter.
gaps=[12,1,-38,-1,-9,47,-56,0,82,12,-7,0,13,9,3,0]
x=0;orig=[]
for item,gap in zip(letters,gaps):
 orig.append(x);x+=item.bounds[2]+gap
for k,(item,origin) in enumerate(zip(letters,orig)):
 a=translate(item,origin-x/2,0)
 a=scale(a,2060/x,1,origin=(0,0))
 if k:print(k,round(a.distance(last),1),round(a.intersection(last).area,1))
 carve(a);last=a
write('Lettering')
# Hand cut ruby, double gold bezel and two tapering quillons.
for sign in [-1,1]:
 stations=[(28,19),(50,13),(66,21),(84,14),(135,9),(390,5),(770,.2)]
 for (u,w),(v,W) in zip(stations,stations[1:]):
  def section(x,y):
   return [(sign*x,k*y,z,c) for k,z,c in [(-1.13,0,'582505ff'),(-.9,2,'ffca6bff'),(-.48,6,'fff8cfff'),(-.15,8,'fff1a6ff'),(.2,6,'d18b35ff'),(.78,3,'905118ff'),(.92,2,'ffdb7fff'),(1.15,0,'3f1d08ff')]]
  A=section(u,w);D=section(v,W)
  for a,b,c,d in zip(A,A[1:],D,D[1:]):tri(a,b,c);tri(b,c,d)
def diamond(radius,z):
 return [(0,-radius*1.11,z),(radius,0,z),(0,radius*1.11,z),(-radius,0,z)]
for rad,nextRad,z,Z,cols in [
 (55,48,0,6,['b97622','62310f','af691b','fbd582']),
 (48,40,6,12,['ffdf91','c47624','ffd16c','fff6d4']),
 (40,35,12,7,['703108','ffdc75','a4651c','76370c']),
 (35,21,7,16,['f54234','80000c','c40c13','ff8671']),
 (21,0,16,18,['be0510','740510','9d000b','f12022'])]:
 a=diamond(rad,z);b=diamond(nextRad,Z)
 for j,c in enumerate(cols):
  d=mix(c+'ff','fff1a2ff',.21 if rad!=21 else .04)
  v,w,r,t=(*a[j-1],c+'ff'),(*a[j],c+'ff'),(*b[j-1],d),(*b[j],d)
  tri(v,w,r)
  if nextRad:tri(w,r,t)
write('Ruby')

