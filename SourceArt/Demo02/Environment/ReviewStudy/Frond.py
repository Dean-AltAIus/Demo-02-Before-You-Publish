"""VerbenaPlant / Frond. Run python -B Frond.py. Author in mm, pack in metres.
The leaf schedule is viewed from -Z. Azimuth starts at right, positive goes
towards the rear. Each leaf is a curled sheet swept on a cubic midrib.
"""
from pathlib import Path
from math import sin,cos,pi,radians
import numpy as np
import struct

Y=np.array([0.,1.,0.])
rng=np.random.default_rng(218)
P=[]; UV=[]; C=[]; F=[]
def unit(v):
    return v/np.linalg.norm(v,axis=-1,keepdims=True)
def frame(a):
    return np.array([cos(a),0.,sin(a)]),np.array([-sin(a),0.,cos(a)])
def point(p,uv,c,m):
    P.append(p); UV.append(uv); C.append((*c,m))
    return len(P)-1
def band(lo,hi,closed=True,reverse=False):
    for i in range(len(lo) if closed else len(lo)-1):
        j=(i+1)%len(lo)
        a,b,c,d=lo[i],hi[i],hi[j],lo[j]
        F.extend([(a,c,b),(a,d,c)] if reverse else [(a,b,c),(a,c,d)])
def disk(ring,pole,up):
    for i,a in enumerate(ring):
        b=ring[i-1]
        F.append((a,b,pole) if up else (b,a,pole))
def clay():
    # Radius, height, occlusion. Rolled lip, recessed line and throwing ridge.
    turns=[(34,1,.6),(37,0,.64),(39,0,.72),(40,0.65,.86),(41,2,.90),
           (41.5,5,.95),(43,12,.99),(46.8,30,1),(52,55,1.01),(57.5,81,.99),
           (58.6,86,.94),(58.5,86.8,.78),(58.1,87.2,.62),(58.2,87.6,.76),
           (59.2,88.2,1.04),(59.6,89,.95),(60,91,.79),(60,91.8,.67),
           (62.6,92,.78),(64.1,93.1,.93),(65,95,.99),(66.65,108,1),
           (67,111.9,1.01),(66.6,114.5,1.04),(65.3,116.6,1.07),
           (63,117.8,1.10),(61,118,1.13),(58.8,117.3,1.03),(57,115.6,.92),
           (56.3,113,.8),(56,108,.60),(55,97,.5),(39,8,.45)]
    last=[]
    for r,h,k in turns:
        ring=[]
        for a in np.arange(80)*(2*pi/80):
            R,_=frame(a)
            d=.09*sin(5*a+h*.07)+.11*sin(2*a-h*.045)
            p=R*(r+(d if r<66.7 else 0))+Y*h
            blush=sin(3*a+h*.1)*2+sin(8*a-h*.23)*2+rng.normal(0,3.5)
            c=np.array([192,105,66])*k+blush+max(0,1-h/15)*np.array([2,6,9])
            ring.append(point(p,(p[0]/100,h/100),c,0))
        if last:band(last,ring)
        else:disk(ring,point(Y,(0,0),(90,46,25),0),False)
        last=ring
    disk(last,point(8*Y,(0,0),(90,46,25),0),True)

def dirt(r):return 111.3-3.35*(r/56)**2
def soil():
    last=[]
    for i in range(1,19):
        ring=[]
        for a in np.arange(72)*(2*pi/72):
            r=56.4*i/18
            R,_=frame(a+.029*(i%2))
            noise=rng.uniform(-1,1)*min(1,r/15)
            p=r*R+Y*(dirt(r)+noise)
            c=np.array([78,49,29])*(.62+.38*sin(pi*r/56)+.18*noise+rng.uniform(-.18,.18))
            ring.append(point(p,(p[0]/100,p[2]/100),c,80))
        if last:band(last,ring,reverse=True)
        else:disk(ring,point(111*Y,(0,0),(42,24,15),80),True)
        last=ring
    centres=[]
    for _ in range(125):
        a=rng.uniform(0,2*pi); r=rng.uniform(27,52)
        R,S=frame(a); size=rng.uniform(1.4,3.8)
        if any(np.linalg.norm(r*R-q)<size+s for q,s in centres):continue
        centres.append((r*R,size))
        q=r*R+dirt(r)*Y
        color=np.array([[112,67,35],[74,44,25],[155,105,56],[86,54,31],[90,51,27]][rng.integers(5)])
        last=[]
        for h in (-.6,.19,.79):
            ring=[]
            for j in range(7):
                b=j*2*pi/7+.3*h
                p=q+size*(h*Y*.79+(.78*R*cos(b)+S*sin(b))*np.sqrt(1-h*h)*rng.uniform(.77,1.1))
                ring.append(point(p,(j/7,h),color*(.81+.27*h+rng.uniform(-.1,.1)),80))
            if last:band(last,ring)
            else:disk(ring,point(q-size*Y,(0,0),color*.6,80),False)
            last=ring
        disk(last,point(q+.76*size*Y,(0,1),color*1.09,80),True)

# Tip schedule in mm. The three tiers are lower sweep, flanking leaves
# and leaders. Columns are angle, root, reach, tip Y, upper control Y,
# half-width, petiole insertion, roll, sideways hook and spring colour.
shoots=[
 (  -5,21,154,177,251,33,.177, .23,  2,(103,140,45)),
 (  54,21,133,182,241,33,.169,-.16,-11,( 78,112,41)),
 ( 115,21,128,194,263,32,.168, .28, -7,( 74,107,43)),
 ( 173,21,154,173,252,35,.161,-.21, -3,( 79,117,46)),
 ( 227,21,144,146,239,36,.163, .26, -8,( 84,123,44)),
 ( 289,21,129,185,267,36,.161,-.25, 13,(119,149,49)),
 ( 323,21,110,161,215,21,.181, .13,  8,(111,136,44)),
 (  16,14,143,279,291,36,.108, .37,-11,(120,151,46)),
 (  88,14,111,261,284,24,.114, .16, 14,( 79,117,39)),
 ( 149,14,145,254,307,36,.109,-.41, 14,( 76,109,44)),
 ( 215,14,115,250,289,33,.113, .17,  3,(116,148,56)),
 ( 313,14,109,240,261,29,.103,-.27,  8,( 94,131,40)),
 (  51, 8, 99,323,291,31,.082, .13,-48,( 96,130,37)),
 ( 122, 8, 88,342,304,33,.090,-.21, 41,(111,143,44)),
 ( 193, 8,109,305,319,26,.098, .49, -8,( 94,128,43)),
 ( 277, 8, 61,276,280,19,.099,-.21, 31,(133,165,44)),
 ( 349, 3, 38,252,247,15,.119, .34,  6,(152,181,39)),
 (  84, 2, 23,290,269,13,.120,-.19,  2,(128,161,36))]
grid=np.array([-1,-.91,-.75,-.58,-.4,-.23,-.10,-.035,0,.035,.10,.23,.4,.58,.75,.91,1])
def grow(i):
    deg,root,reach,tip,crest,width,start,twist,hook,green=shoots[i]
    R,S=frame(radians(deg))
    leader=i>=12
    radial=.78 if leader else .68 if i>=7 else .78
    v=np.array([root*R+107*Y,(root+5)*R+Y*(107+.49*(crest-107)),
                (radial*reach)*R+crest*Y+S*twist*8,reach*R+tip*Y])
    def basis(t):
        s=1-t
        # Fourth-order lateral offset keeps the basal growth upright, then
        # carries the apex sideways across the silhouette. Differentiate
        # the whole curve for the moving frame, including the hooked apex.
        bend=13 if i in (12,13) else 0
        p=np.array([s**3,3*t*s*s,3*t*t*s,t**3])@v + S*(hook*t**4)-Y*bend*t**13
        tangent=unit(3*np.array([s*s,2*s*t,t*t])@np.diff(v,axis=0)+S*(4*hook*t**3)-Y*bend*13*t**12)
        N=unit(np.cross(S,tangent)); lateral=np.cross(tangent,N)
        a=twist*(.12+1.35*t)+.079*sin(7*t+i)
        return p,lateral*cos(a)+N*sin(a),N*cos(a)-lateral*sin(a)
    last=[]
    base=[3.75,3.07,2.44,1.91][int(root<20)+int(root<13)+int(root<6)]
    for t in np.linspace(0,start+.046,7):
        p,B,N=basis(t)
        ring=[]
        k=t/(start+.046)
        thickness=base*(1-.16*k-.7*k**5)
        for j in range(9):
            a=2*pi*j/9
            pos=p+thickness*(B*cos(a)+.83*N*sin(a))
            color=np.array([112,140,49])*(.65+.25*k+.108*cos(a))
            ring.append(point(pos,(j/9,t),color,160))
        if last:band(last,ring)
        else:disk(ring,point(p,(0,0),(50,65,18),160),False)
        last=ring
    disk(last,point(p,(0,1),(103,130,44),160),True)
    last=[]
    for j in range(29):
        u=.5-.5*cos(pi*j/28)
        t=start+(1-start)*u
        p,B,N=basis(t)
        # Unequal shoulders and a long taper. Tighten the basal sheath
        # where the petioles meet, then unfold into a wide leaf blade.
        power=(1.68 if i in (12,13) else 1.51 if i>=7 else 1.08)+.12*sin(5*i)
        span=sin(pi*u)**(1.14+(power-1.14)*u)
        w=.82*base*(1-u)+.06*u+width*span*(1-.68*max(0,(u-.57)/.43)**1.15)*(.59+.92*u+.045*sin(i+5*u))
        ring=[]
        for x in grid:
            e=abs(x)
            lateral=w*x*(1+.066*x*sin(i+4*u)+.035*sin(13*u+i+2*x))
            fold=(.41-.60*u)*e**1.25-.13*e**4+.04*sin(10*u+2*i+x)*e*e
            rib=.027*np.exp(-80*x*x)
            pos=p+lateral*B+w*(fold+rib)*N
            light=.64+.44*u**.65+.07*e+.028*sin(9*x+i+3*u)
            color=np.array(green)*light+np.array([27,23,4])*(np.exp(-330*x*x)*(1-u*.65)+.58*e**12)
            ring.append(point(pos,(x,u),color,255))
        if last:band(last,ring,False,True)
        last=ring

def packed():
    p=np.asarray(P)*.001
    p[p[:,1]>.118,1]=.118+(p[p[:,1]>.118,1]-.118)*(.212/(p[:,1].max()-.118))
    f=np.asarray(F,dtype='<i4')
    tri=p[f]; q=np.cross(tri[:,1]-tri[:,0],tri[:,2]-tri[:,0])
    n=np.zeros_like(p)
    for col in f.T:np.add.at(n,col,unit(q))
    n=unit(n)
    assert len(p)<18000 and np.isfinite(n).all()
    assert np.allclose(p[:,1].min(),0) and abs(p[:,1].max()-.33)<.005
    c=np.clip(np.rint(C),0,255).astype('u1')
    buf=np.empty(len(p),dtype=[('pos','<f4',3),('normal','<f4',3),('uv','<f4',2),('rgba','u1',4)])
    buf['pos']=p;buf['normal']=n;buf['uv']=UV;buf['rgba']=c
    print(len(p),'vertices',len(f),'triangles',p.min(axis=0),p.max(axis=0))
    print('material counts',np.unique(c[:,3],return_counts=True))
    print('inverted normals',np.sum((unit(q)*n[f].mean(axis=1)).sum(axis=1)<0))
    return struct.pack('<i',len(p))+buf.tobytes()+struct.pack('<i',f.size)+f.tobytes()

if __name__=='__main__':
    clay();soil()
    for i in range(len(shoots)):grow(i)
    Path(__file__).with_suffix('.bin').write_bytes(packed())
