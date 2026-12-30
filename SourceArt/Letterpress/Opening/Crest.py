"""Dimensional opening emblem. Run python Crest.py. Coordinates in LogoReference pixels.
The projection is authored as a bas-relief. Sheets grow from the gutter outwards.
Nothing in the generator samples an image. All profiles and materials are editable here.
"""
from math import sin, cos, pi, hypot, exp, isfinite
from struct import pack, unpack_from
from pathlib import Path
from functools import lru_cache

V=[]; F=[]
@lru_cache(None)
def rgb(h):
    return tuple(bytes.fromhex(h))
def tint(c,k=1):
    if isinstance(c,str): c=rgb(c)
    return tuple(min(255,max(0,round(x*k))) for x in c)
def mix(a,b,t): return a+(b-a)*t
def blend(a,b,t):return tuple(mix(x,y,t) for x,y in zip(tint(a),tint(b)))
def ramp(table,t):
    for (a,l),(b,r) in zip(table,table[1:]):
        if t<=b: return blend(l,r,max(0,(t-a)/(b-a)))
    return table[-1][1]
def point(x,y,z,c):
    V.append((x,y,z,*tint(c),255))
    return len(V)-1
def strip(rows):
    prev=None
    for row in rows:
        cur=[point(*p) for p in row]
        if prev:
            for a,b,c,d in zip(prev,prev[1:],cur,cur[1:]):
                for i,j,k in [(a,b,d),(a,d,c)]:
                    x,y=V[i][:2]; X,Y=V[j][:2]; u,v=V[k][:2]
                    cross=(X-x)*(v-y)-(Y-y)*(u-x)
                    if abs(cross)>1e-5: F.extend((i,j,k) if cross>0 else (i,k,j))
        prev=cur
def curve(P,t):
    while len(P)>1:P=[tuple(mix(x,y,t) for x,y in zip(a,b)) for a,b in zip(P,P[1:])]
    return P[0]
def steps(n):return [i/n for i in range(n+1)]
def sq(t):return t*t
def glow(t,c,w):return exp(-sq((t-c)/w))
metal=[(-1,0,'854416'),(-.74,.46,'df8320'),(-.39,.92,'fff5ab'),(-.17,1,'ffdf68'),(.35,.83,'df871b'),(.78,.44,'ac4d06'),(1,0,'512104')]
def rib(P,z,r,tip=None,n=20,profile=metal):
    def row(t):
        x,y=curve(P,t); a,b=curve(P,t-.0001); u,v=curve(P,t+.0001)
        dx=u-a;dy=v-b; m=hypot(dx,dy)
        w=mix(r,tip if tip is not None else r,t)
        return [(x-w*f*dy/m,y+w*f*dx/m,z+w*h,c) for f,h,c in profile]
    strip(row(t) for t in steps(n))
def stroke(P,z,w=1):rib(P,z,w,n=24,profile=[(-1,0,'9c420d'),(-.22,.96,'fff4bc'),(.26,1,'ffe28f'),(1,0,'7b3006')])

def laurel(right):
    # Independent rhythms on each side of the open volume.
    if right:
        stems=[[(1409,341),(1497,308),(1523,195),(1425,80)]]
        leaves=[
         (1429,83,1350,27,14,-6),(1479,144,1449,48,17,6),
         (1465,133,1374,93,13,-5),(1499,201,1516,108,17,5),
         (1494,205,1420,144,13,-4),(1492,267,1552,181,16,4),
         (1485,271,1445,195,13,4),(1461,317,1559,263,16,4),
         (1450,313,1448,250,9,5),(1432,336,1507,338,8,3),
         (1427,333,1439,313,3,1)]
    else:
        stems=[[(778,356),(676,328),(617,191),(750,80)]]
        leaves=[
         (746,84,831,27,15,-6),(694,145,724,49,18,-7),
         (708,135,800,94,14,-6),(671,203,653,111,17,-6),
         (682,206,752,147,13,-4),(672,269,619,184,17,-4),
         (689,278,727,198,14,-6),(704,323,612,267,17,-3),
         (727,323,723,254,10,-8),(741,348,665,343,9,-1),
         (753,343,735,314,3,-1)]
    # Leaves meet their branch on small curved petioles.
    P=stems[0]
    for x,y,u,v,w,bow in leaves:
        p=min((curve(P,t) for t in steps(110)),key=lambda q:sq(x-q[0])+sq(y-q[1]))
        if hypot(x-p[0],y-p[1])>.2:
            rib([p,(x-.08*(u-x),y-.08*(v-y)),(mix(x,u,.11),mix(y,v,.11))],3,2.3,1.5,8)
    rib(P,4,5.0,3.2,50,profile=[(-1,0,"985219"),(-.55,.5,"e6a13e"),(-.18,1,"ffeb9c"),(.38,.74,"efac41"),(1,0,"91430c")])
    for j,(x,y,u,v,w,bow) in enumerate(leaves):
        l=hypot(u-x,v-y); nx=(y-v)/l;ny=(u-x)/l
        def leaf(t,f,h=0):
            a=sin(pi*t)
            breadth=max(0,a)**1.24*(1.15-.39*t)*w
            offset=bow*a+f*breadth
            return (mix(x,u,t)+nx*offset,mix(y,v,t)+ny*offset,
                    6+2*t+(2.5+w*.38*(1-abs(f)**1.6))*a+h)
        def row(t):
            k=.89+.09*t+.055*sin(2*pi*t+j*.86)+.11*glow(t,.69,.19)
            # Fold, raised midrib, shadow on the lower facet, rolled metallic margin.
            result=[]
            for sign in (-1,1):
                bright=(ny*sign<0) if abs(ny)>.34 else nx*sign<0
                # Broad light-catching facets and a single polished central keel.
                # The secondary serrations sit below a pixel in the player.
                C=['c27a23','fcd57e','ffdf87','ffce60','ffbc42'] if bright else ['904712','b56117','d98b24','e7a033','d58422']
                for f,h,c in zip([1,.82,.64,.45,.275],[-1.5,0,.35,.3,-.25],C):
                    result.append((f*sign,(*leaf(t,sign*f,h*sin(pi*t)),tint(c,k))))
            for f,h,c in [(-.19,.2,'f6b337'),(-.08,1.6,'ffe798'),(.022,2.3,'fffbc6'),(.11,1.5,'ffe292'),(.19,.2,'eb9d29')]:
                result.append((f,(*leaf(t,f,h*sin(pi*t)),tint(c,.95+.06*sin(pi*t)))))
            return [a for _,a in sorted(result)]
        strip(row(t) for t in steps(20))
laurel(False);laurel(True)

# The casings and the foreshortened hinge. Each trim section has its own profile.
def binding():
    # Recessed oxblood leather between the raised boards and the rounded headband.
    def spine(t):
        x=1085+52*t
        return [(x,201,0,'411005'),(x,258+10*t*t,1,'2b0903'),
                (x,280+7*t*t,2,'370600'),(x,299-11*t*t,2,'791103')]
    strip(spine(2*t-1) for t in steps(20))
    for sign in (-1,1):
        def pos(t,v,d):
            return 1085+sign*mix(25,264+78*v,t),mix(108+16*t,281-13*sin(pi*t)+11*t,v)+d
        def board(t):
            return [(*pos(t,v,d),z,c) for v,d,z,c in [
              (0,0,1,'521506'),(.02,0,3,'faaa4b'),(.04,0,5,'bd2510'),
              (.68,0,5,'631008'),(.93,0,6,'360704'),(.966,0,7,'a7140b'),
              (.99,0,8,'dc3921'),(1,0,7,'600b02'),(1,3,6,'391004'),
              (1,10,3,'630e03'),(1,14,0,'290602'),(1,15,-1,'87320a')]]
        strip(board(t) for t in steps(36))
        for a,b,r in [(0.0,1,1.65),(0,.055,5.6),(.89,1,5.7)]:
            def edge(t):
                return [(*pos(t,1,f*r+1),10+h*r,tint(c,.9+.18*cos(26*t))) for f,h,c in metal]
            strip(edge(mix(a,b,t)) for t in steps(32 if r<2 else 8))
        for a,b,r in [(0,1,2.2),(0,.12,5.5),(.86,1,5.9)]:
            strip([(*pos(1-(1+f)*r/286,mix(a,b,t),0),9+h*r,c) for f,h,c in metal] for t in steps(10))
        for edgeT in [.055,.89]:
            x,y=pos(edgeT,1,0)
            rib([(x,y-2),(x-sign*3,y+13)],9,2,n=3)
    strip([(1085+55*cos(t),281+20*sin(t)+d,z,c) for d,z,c in [(-13,1,'360602'),(-4,4,'840d05'),(0,7,'b72c10'),(6,6,'610701'),(13,1,'390700'),(14,0,'80320a')]] for t in [pi*s for s in steps(30)])
    rib([(1043,286),(1055,305),(1115,307),(1127,286)],9,4.1)
    rib([(1047,278),(1086,240),(1124,278)],11,4.5)
binding()

def bookmark():
    def tab(v):
        k=glow(v,.29,.15)
        colour=ramp([(0,'370305'),(.15,'a5080b'),(.29,'e8221a'),(.52,'9b0007'),(.76,'820206'),(1,'500004')],v)
        def pt(f,z,c):
            return (1151+12*(1-(1-v)**6)+f*(23+1.8*v),
                240+v*(91+30*abs(f)-2*f),
                14+21*(1-(1-v)**4)+z+3*(1-f*f),c)
        row=[]
        for f in [-1,-.96,-.89,-.82,-.76,-.58,-.33,0,.24,.46,.66,.76,.82,.89,.96,1]:
            g=abs(f)
            if g==1:c='42140a';z=0
            elif g==.96:c='ffbe47';z=1
            elif g==.89:c='fff08b';z=2
            elif g==.82:c='661403';z=.4
            else:c=tint(colour,1+.18*cos(6*f+v)+.13*k-.09*f);z=1
            row.append(pt(f,z,c))
        return row
    strip(tab(t) for t in steps(25))
    for x,y in [(1138,363),(1188,359)]:rib([(x,y-3),(1163,330)],39,2.55,n=6)
bookmark()

# The fore-edge fans out in layers. Each includes a bevel, a gilt lip and a shadowed return.
def book(sign):
    tiers=[(314,275,232,232,110,18),(307,267,219,222,102,22),
           (302,260,213,215,97,26),(293,249,204,209,94,30),
           (284,238,194,201,85,35),(275,225,181,195,79,40),
           (255,204,146,184,62,46)]
    for layer,(reach,corner,cy,dy,head,base) in enumerate(tiers):
        top=layer==len(tiers)-1
        def pos(t,v,lift=0):
            # Projected head and tail splines, including a peaked valley at the spine.
            g=1089.5-v
            x1,y1=curve([(0,111),(29,39),(114,48),(201+.78*(reach-255),head)],t)
            x2,y2=curve([(0,259+max(0,layer-4)*.1),(25+(reach-255)*.41,cy),(172,dy),(reach+(3 if sign<0 else -2),corner)],t)
            d=sin(t*pi)
            return (g+sign*mix(x1,x2,v),mix(y1,y2,v)-(1 if sign>0 else 0)*2*t,
                    base+17*v+13*d+8*(1-exp(-8*t))+lift)
        def val(t,v):
            if top:
                c=ramp([(0,'a8611e'),(.065,'db9d4d'),(.15,'f4c881'),(.25,'ffde9c'),
                     (.49,'fff0bc'),(.66,'ffe8ad'),(.9,'f8ce85'),(1,'e39837')],t)
                return tint(c,.96+.04*sin(5.2*v+t)+.06*glow(t,.59+.05*v,.095)+.04*v)
            k=.67+.3*layer/6
            return tint(ramp([(0,'7a3405'),(.11,'c9660d'),(.44,'ffc354'),(.78,'cc6b0e'),(.92,'ac500a'),(1,'fff2a6')],t),k*(.79+v*.23))
        # Raised head and outer edges bound the parchment.
        ts=steps(36 if top else 25)[:-1]+[.978,.991,.997,1]
        vs=[0,.013,.027]+[mix(.045,.93,t) for t in steps(15 if top else 3)]+[.97,.988,1]
        def across(v):
            row=[]
            for t in ts:
                c=val(t,v); dz=0
                f=min((1-t)*247,v*148)
                if not top and t>.915:
                    # Satin side planes retain a warm broad reflection at the turning edge.
                    c=blend(c,tint('e8a744',.84+.14*v),min(1,(t-.915)*18))
                elif f<.4:c='bf6716';dz=-1
                elif f<2.4:c='fffac7';dz=1.1
                elif f<4.3:c='ffde87';dz=.35
                row.append((*pos(t,v,dz),c))
            return row
        strip(across(v) for v in vs)
        # Heel of the spine pinches into a small recessed arch.
        def fore(t):
            x,y,z=pos(t,1)
            h=.12+.88*(1-exp(-24*t))
            k=.75+.24*glow(t,.47,.18)+.1*glow(t,.98,.04)+.05*cos(15*t)
            if top:k+=.08
            return [(x,y+h*o,z-d,tint(c if top else blend(c,"e49a38",.33),k)) for o,d,c in
                    [(-1.65,-.4,'ffdc89'),(-.3,-1.2,'fff7c3' if top else 'ffe390'),(1,0,'ffe489'),
                     (2.4,1,'e29635'),(4.2,3,'99490b'),(6.1,4,'632405')]]
        strip(fore(t) for t in steps(44))
        def side(v):
            x,y,z=pos(1,v)
            return [(x+sign*dx,y+e,z-d,c) for dx,e,d,c in
            [(-2,-.1,0,'ffe89b'),(-.75,0,-.8,'fffacb'),(.8,.7,.5,'efb347'),
             (1.35,2,2,'b86518'),(0,5.98,4,'551b05')]]
        if top:
            strip(side(v) for v in vs)
        else:
            def edge_plane(v):
                x,y,z=pos(1,v)
                return [(x+sign*dx,y+offset,z-loss,tint(c,.88+v*.11)) for dx,offset,loss,c in
                        [(-4,-.1,0,'e7a044'),(-2,0,-.4,'fad07a'),(.5,.9,.2,'e7ac51'),(1.3,3,2,'ca8024'),(0,6,4,'b36820')]]
            strip(edge_plane(v) for v in vs)
    # Five uninterrupted intaglio arcs. Feather into the actual paper
    # at the edge of each recess and round its two ends in projected space.
    # A 13 px optical footprint leaves about 2.5 px at the smallest size.
    for no,centre in enumerate((.154,.316,.478,.64,.802)):
        start=.144
        stop=(.873,.88,.885,.883,.875)[no]
        def engraving(t):
            cap=min(1,(t-start)/.021,(stop-t)/.021)
            arc=[]
            for f,dz,material,amount in [
                    (-.053,0,'f2c271',0),(-.037,-.3,'cf8d34',.42),
                    (-.021,-1.3,'af6b20',.91),(-.01,-2,'9d591c',.99),
                    (.009,-2,'ac661c',.99),(.02,-1.35,'bc7924',.84),
                    (.034,-.3,'dba74d',.27),(.044,.42,'fff8c6',.49),
                    (.059,0,'fff4c2',0)]:
                v=centre+f*(.66+.34*cap)
                ground=val(t,v)
                c=blend(ground,material,amount*(.17+.83*cap)*(.97-.075*glow(t,.5,.12)))
                arc.append((*pos(t,v,dz*cap),c))
            return arc
        strip(engraving(mix(start,stop,t)) for t in steps(48))
book(-1);book(1)

def emit():
    assert 0<len(V)<48000 and len(F)%3==0 and min(F)>=0 and max(F)<len(V)
    assert all(isfinite(k) for p in V for k in p)
    bounds=[(min(p[i] for p in V),max(p[i] for p in V)) for i in range(3)]
    assert bounds[0][0]>600 and bounds[0][1]<1570 and bounds[1][0]>=25 and bounds[1][1]<370
    data=pack('<i',len(V))+b''.join(pack('<fff4B',*v) for v in V)+pack('<i',len(F))+pack('<%di'%len(F),*F)
    path=Path(__file__).with_suffix('.bin')
    path.write_bytes(data)
    out=path.read_bytes()
    n,=unpack_from('<i',out)
    m,=unpack_from('<i',out,4+16*n)
    assert out==data and len(out)==8+n*16+m*4 and list(unpack_from('<%di'%m,out,8+n*16))==F
    print(n,'vertices',m//3,'triangles',len(data),'bytes',bounds)
if __name__=='__main__':emit()
