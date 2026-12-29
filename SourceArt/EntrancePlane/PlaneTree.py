"""Detached London plane. Metres, Unity Y up. Generate seven editable mesh parts beside this script. Requires NumPy."""
import json, math, random
from pathlib import Path
import numpy as np

rng = random.Random(177103)
U = rng.uniform
pi = math.pi
vec = lambda *v: np.array(v, dtype=float)
up = vec(0,1,0)
def ray(a):
    return vec(math.cos(a),0,math.sin(a))
def unit(p):
    return p/np.linalg.norm(p)
materials = [
    ("Plane wood | chestnut", "#583928"),
    ("Plane wood | lifted bark", "#7d5136"),
    ("Inner boughs | deep emerald", "#293d24"),
    ("Underleaf | moss", "#3e5923"),
    ("Leaf fans | olive", "#536f2a"),
    ("Summer canopy | fresh green", "#79953b"),
    ("New growth | sunlit lime", "#b3bf48"),
]
parts = [dict(name=n,hex=h,metal=0.,smooth=.23 if i<2 else .14,v=[],t=[]) for i,(n,h) in enumerate(materials)]
vertices = [[] for _ in parts]
indexes = [{} for _ in parts]
def tri(m,a,b,c,group=0):
    for p in (a,b,c):
        key = (group,*p)
        j = indexes[m].get(key)
        if j is None:
            j = len(vertices[m])
            indexes[m][key] = j
            vertices[m].append(p)
        parts[m]['t'].append(j)
def count():
    return sum(len(p['t'])//3 for p in parts)
def timber(path,rad,n,root=False,limb=False):
    ref=ray(U(0,6.28))
    rings=[]
    ridges=[U(.94,1.06) if limb else U(.88,1.12) for _ in range(n)]
    for i,(p,r) in enumerate(zip(path,rad)):
        axis=unit(path[min(i+1,len(path)-1)]-path[max(0,i-1)])
        X=unit(ref-axis*ref.dot(axis))
        Z=np.cross(X,axis)
        ref=unit(X+(.042 if limb else .085)*Z)
        ring=[]
        for j in range(n):
            a=2*pi*j/n
            q=p+r*ridges[j]*(U(.992,1.008) if limb else U(.96,1.04))*(X*math.cos(a)+Z*math.sin(a))
            if root: q[1]=max(0.,q[1])
            ring.append(q)
        rings.append(ring)
    for i,(low,high) in enumerate(zip(rings,rings[1:])):
        for j in range(n):
            a,b,c,d=low[j-1],high[j-1],high[j],low[j]
            bright=(j%4==1 and i%5!=0 or (j+2*i)%11==2)
            if limb:
                # Keep continuous, long lighter ridges along the flow of the wood.
                bright=(j==1 or (j==5 and n>7) or (j==4 and 3<=i<7))
            tri(int(bright),a,b,c)
            tri(int(bright and (limb or i%4!=1)),a,c,d)
    for k in range(1,n-1):
        tri(0,rings[0][0],rings[0][k],rings[0][k+1],1)
        tri(0,rings[-1][0],rings[-1][k+1],rings[-1][k],2)

# Bent leader and heavy buttress flares.
leader=[vec(*p) for p in [(0,0,0),(-.02,.21,.01),(-.04,.62,.05),(.02,1.12,.06),
     (.10,1.62,.02),(.11,2.02,-.06),(-.04,2.50,-.1),(-.2,3.15,-.06),
     (-.18,3.81,.02),(.07,4.36,.05),(.16,4.94,-.03),(.1,5.63,-.16),(-.12,6.02,-.1),(-.18,6.8,.03)]]
leader=[p*vec(1,.865,1) for p in leader]
timber(leader,[.42,.336,.254,.228,.24,.216,.18,.161,.142,.122,.096,.08,.063,.022],11)
for j in range(7):
    a=j*2*pi/7+U(-.16,.14)
    d=ray(a)
    e=ray(a+U(-.38,.38))
    timber([leader[2]+.112*d,.307*d+.237*up,.52*e+.085*up,e*U(.74,1.05)+.021*up],
           [.123,.146,.099,.027],5,True)


# Two low scaffold limbs with distinct bends, each splitting into oblique
# secondary wood. The same tree is planted at both entrances. Local -X
# faces the walkway, +Z and -Z branches alternate in the two title views.
west=[leader[4],(-.44,1.61,-.06),(-.93,1.67,-.23),(-1.50,1.79,-.35),
      (-1.96,1.93,-.23),(-2.50,2.07,.18),(-2.98,2.39,.44),
      (-3.40,2.50,.83),(-3.73,2.80,.99)]
east=[leader[5],(-.45,1.85,-.34),(-.96,1.91,-.67),(-1.48,1.86,-.90),
      (-1.98,2.09,-1.47),(-2.34,2.24,-2.07),(-2.45,2.44,-2.48),
      (-2.71,2.50,-2.84),(-2.71,2.81,-3.02)]
crowns=[]
def arc(path,rad,old_n,n,steps,launch=None):
    # Preserve the placement random stream so all outer whorls stay fixed.
    state=rng.getstate()
    points=[]
    radii=[]
    slopes=[path[1]-path[0]]+[(c-a)*.5 for a,c in zip(path,path[2:])]+[path[-1]-path[-2]]
    if launch is not None:
        slopes[0]=unit(unit(slopes[0])*.59+launch*.82)*np.linalg.norm(slopes[0])
    for k,(a,b) in enumerate(zip(path,path[1:])):
        for s in range(steps):
            t=s/steps
            a0=(1+2*t)*(1-t)**2
            b0=t*t*(3-2*t)
            p=a0*a+b0*b+t*(1-t)*((1-t)*slopes[k]-t*slopes[k+1])
            points.append(p)
            radii.append(rad[k]*(1-t)+rad[k+1]*t)
    timber(points+[path[-1]],radii+[rad[-1]],n,limb=True)
    rng.setstate(state)
    for _ in range(1+old_n*(len(path)+1)):
        rng.random()
def fork(path, shoots):
    path=[np.array(p) for p in path]
    arc(path,np.array([.146,.132,.113,.095,.077,.060,.044,.029,.019])*.58,8,10,4)
    def tuft(o,p,size):
        v=p-o
        crowns.append((p,math.atan2(v[2],v[0]),size,True))
    tuft(path[-2],path[-1],.87)
    for index,elbow,tip,size in shoots:
        origin=path[index]
        k=vec(*elbow)
        tip=vec(*tip)
        p=k*.40+tip*.60+ray(U(0,6.28))*.07+up*U(-.05,.09)
        flow=unit(path[index+1]-path[index-1])
        # Let the branch leave the leader obliquely before turning up.
        bend=k+.094*flow+up*.043
        arc([origin,bend,p,tip],np.array([.032,.022,.013,.009])*size,5,7,3,flow)
        tuft(k,tip,size)
fork(west,[
    (2,(-1.06,2.08,.09),(-1.36,2.37,.41),.93),
    (3,(-1.66,2.25,.19),(-1.67,2.43,.67),.92),
    (3,(-1.51,2.14,.32),(-2.04,2.54,.86),1.12),
    (4,(-1.98,2.15,.39),(-2.44,2.73,1.10),.98),
    (4,(-2.30,2.24,-.51),(-2.85,2.36,-.35),.87),
    (5,(-2.64,2.49,.13),(-2.95,2.56,.52),1.1),
    (5,(-2.53,2.28,.85),(-2.84,2.83,1.45),1.12),
    (6,(-3.29,2.38,.14),(-3.68,2.56,.22),.90),
    (6,(-3.18,2.73,1.21),(-3.32,3.04,1.74),.94),
    (7,(-3.56,2.73,.97),(-3.69,3.09,1.53),.66)])
fork(east,[
    (1,(-.52,2.16,-.91),(-.70,2.48,-1.18),.91),
    (2,(-.94,2.17,-1.13),(-.76,2.52,-1.53),.96),
    (2,(-.96,2.29,-1.35),(-1.13,2.67,-2.13),1.08),
    (3,(-1.48,2.28,-1.51),(-1.77,2.61,-2.03),1.12),
    (4,(-2.53,2.22,-1.41),(-2.97,2.44,-1.68),.88),
    (4,(-1.96,2.43,-2.08),(-1.69,2.76,-2.68),1.08),
    (5,(-2.33,2.60,-2.10),(-2.40,2.72,-2.73),.97),
    (5,(-2.71,2.35,-2.16),(-3.12,2.56,-2.45),.96),
    (6,(-2.37,2.78,-2.98),(-2.18,3.08,-3.45),1.04),
    (7,(-2.72,2.81,-3.26),(-2.52,3.12,-3.47),.69)])

# Distribute the rest of the crown along the radial forks, with arcing
# limbs, varying leaders and offset pairs of smaller branches.
layout=[(5,4,2.66,3.17),(66,5,2.46,3.69),(119,6,2.72,3.77),
        (279,6,2.91,3.99),(320,5,2.36,3.35),
        (35,7,2.22,4.69),(96,8,2.48,4.93),(159,7,2.55,4.28),
        (216,8,2.19,4.73),(264,7,2.23,4.83),(332,8,2.21,4.59),
        (74,9,1.50,5.95),(186,10,1.68,6.12),(300,10,1.46,6.03)]
for j,(degree,h,r,y) in enumerate(layout):
    a=math.radians(degree)
    size=1 if j<5 else (.94 if j<11 else .79)
    side=ray(a+pi/2)*(-1 if j%2 else 1)
    base=leader[h]
    end=ray(a)*r+up*y
    p=base*.78+end*.22+side*U(-.14,.17)+up*.125
    q=base*.47+end*.53+side*U(-.14,.14)+up*U(.06,.25)
    w=base*.18+end*.82+side*U(-.13,.18)
    timber([base,p,q,w,end],np.array([.14,.114,.078,.047,.015])*size,6)
    b=a+(-1 if j%2 else 1)*U(.49,.82)
    second=ray(b)*r*U(.58,.86)+up*(y+U(-.28,.45))
    elbow=.45*p+.55*second+side*.07-up*.12
    timber([p,elbow,.26*elbow+.74*second-.08*side,second],
           np.array([.081,.062,.039,.012])*size,5)
    crowns.extend([(end,a,size,False),(second,b,size*.85,False)])
crowns.append((leader[-1],.51,.9,False))
structure=count()
stems=[]
# Offset laterals climb out of the terminal forks. Each short shoot sits
# on the wood and carries a succession of whorls along the actual stem.
for i,(origin,angle,size,near) in enumerate(crowns):
    n=5 if near else 4
    phase=angle+U(-.29,.29)
    for j in range(n):
        az=phase+j*2.399963+U(-.34,.34)
        side=ray(az+pi/2)
        length=size*U(.33,.58)
        d=unit(ray(az)+ray(angle)*.35)
        p=origin+length*(d*.48+side*U(-.21,.17)+up*U(-.09,.31))
        q=origin+length*(d+up*U(-.20,.66))
        timber([origin,p,q],[.015,.010,.005],4)
        for k in range(4 if near else 3):
            a=az+[.16,1.01,-1.22,2.43][k]+U(-.34,.25)
            t=[1.,.66,.43,.22][k]
            root=p*(1-t)+q*t if k!=3 else origin*t+p*(1-t)
            v=ray(a)+up*U(-.53,.91)
            l=U(.25,.436)*size
            joint=root+l*(v*.51+side*U(-.09,.12)+up*.11)
            tip=root+l*v
            timber([root,joint,tip],[.006,.004,.0022],3)
            shade=U(-.69,.54)+.35*(math.cos(az-.16))+.45*v[1]
            stems.append((root,joint,tip,a,shade,near))
# Preserve all original terminal stems and their random draws before adding
# foreground growth beneath the exposed forks.
baseStems=len(stems)
baseState=rng.getstate()
rng.seed(37282)
# Origin knot, outward offset to the forked side shoot and spread of its sprays.
laterals=[
    (west,2,(-.32,.07,-.10),.86),
    (west,3,(-.22,.11,.26),.87),
    (west,4,(-.17,.065,-.32),.96),
    (west,5,(-.28,.10,-.17),1.04),
    (west,6,(-.22,.14,-.35),.84),
    (west,7,(-.13,.06,-.43),.74),
    (east,2,(-.20,.09,-.28),.88),
    (east,3,(-.15,.035,.32),.83),
    (east,4,(-.14,.07,-.30),.96),
    (east,5,(-.12,.03,.29),.90)]
for branch,k,offset,size in laterals:
    o=np.array(branch[k])
    growth=vec(*offset)
    q=o+growth
    heading=math.atan2(growth[2],growth[0])
    p=o+.48*growth+ray(heading+.94)*.055+up*.065
    timber([o,p,q],[.012,.008,.0045],4)
    for j in range(6):
        az=heading+[0,.99,-1.14,1.95,-2.09,.41][j]+U(-.18,.18)
        r=[1,.84,.78,.49,.42,.22][j]
        root=p+(q-p)*r if j<4 else o+(p-o)*(2*r)
        d=unit(ray(az)+up*U(-.51,.44))*size*U(.19,.32)
        joint=root+.48*d+up*.039+ray(az+1.57)*U(-.025,.025)
        tip=root+d
        tip[1]=max(1.68,tip[1])
        timber([root,joint,tip],[.005,.003,.0017],3)
        stems.append((root,joint,tip,az,U(.32,1.31),True))
rng.setstate(baseState)
wood=count()
# The lower branches have broad asymmetric blades with a raised vein
# and rolled edges. Upper blades share a simpler folded midrib.
counts=[0,0]
lengths=[]
available=80000-wood
nearN=sum(1 for s in stems[:baseStems] if s[-1])
highN=baseStems-nearN
nearLeaves=22
upperLeaves=21
lateralLeaves=(available-4*nearN*nearLeaves-2*highN*upperLeaves)//(4*(len(stems)-baseStems))
assert lateralLeaves>=14
assert upperLeaves>=16
for index,(root,joint,tip,a,shade,near) in enumerate(stems):
    n=lateralLeaves if index>=baseStems else (nearLeaves if near else upperLeaves)
    start=U(0,6.28)
    for j in range(n):
        t=.035+.965*j/(n-1)
        f=2*t
        O=root+(joint-root)*f if f<=1 else joint+(tip-joint)*(f-1)
        az=a+start+2.399963*j+U(-.25,.25)
        direction=unit(ray(az)+.49*ray(a)+up*(U(-.77,.44)+.25*(t-.5)))
        side=unit(np.cross(direction,up))
        roll=U(-.86,.86)
        W=side*math.cos(roll)+np.cross(side,direction)*math.sin(roll)
        N=np.cross(W,direction)
        length=U(.087,.129)*(1-.105*t**3)
        halfwidth=U(.35,.48)
        tilt=U(-.116,.116)
        bend=U(.08,.245)
        def blade(x,z,h):
            return O+length*(x*direction+(z*halfwidth+tilt*x*x)*W+h*N)
        T=blade(1.,0,-bend)
        lengths.append(float(np.linalg.norm(O-T)))
        # Blend in pocket colours and lighter exterior tips. Material slot
        # order and the original vertex layout are the wind binding.
        value=3.49+shade+.16*(O[1]-3)+1.30*t+U(-.66,.70)
        m=max(2,min(6,round(value)))
        g=sum(counts)+20
        if near:
            L=blade(.32,.86,-.123)
            A=blade(.65,.793,-.159)
            B=blade(.63,-.74,-.175)
            R=blade(.29,-.88,-.091)
            for u,v,w in [(O,L,A),(O,A,T),(O,T,B),(O,B,R)]:
                tri(m,u,v,w,g)
        else:
            L=blade(.40,.99,-.159)
            R=blade(.36,-.92,-.174)
            tri(m,O,L,T,g)
            tri(m,O,T,R,g)
        counts[int(near)]+=1
leaves=np.vstack(vertices[2:])
for i,p in enumerate(parts):
    xyz=np.array(vertices[i])
    if i<2:
        # A continuous radial shoulder confines both buttresses and trunk.
        r=np.linalg.norm(xyz[:,[0,2]],axis=1)
        blend=np.clip((xyz[:,1]-.50)/.18,0,1)
        blend=blend*blend*(3-2*blend)
        excess=np.maximum(0.,r-.23)
        compressed=r-excess+.129*excess/(.129+excess)
        amount=blend+(1-blend)*compressed/np.maximum(1.e-9,r)
        xyz[:,[0,2]]*=amount[:,None]
    xyz=xyz.round(5)
    if i<2:
        low=xyz[xyz[:,1]<=.5]
        assert np.linalg.norm(low[:,[0,2]],axis=1).max()<=.36
    t=np.array(p['t']).reshape(-1,3)
    assert t.min()==0 and t.max()==len(xyz)-1 and np.isfinite(xyz).all()
    A,B,C=xyz[t].transpose(1,0,2)
    areas=np.linalg.norm(np.cross(B-A,C-A),axis=1)
    assert areas.min()>1e-8,(i,areas.min(),A[areas.argmin()])
    p['v']=xyz.ravel().tolist()
assert count()<=80000 and min(lengths)>=.07 and max(lengths)<=.135
out=Path(__file__).with_name('mesh.json')
out.write_text(json.dumps(dict(parts=parts),separators=(',',':'),allow_nan=False))
data=json.loads(out.read_text())['parts']
assert data==parts
print(dict(lateralLeaves=lateralLeaves,materials=len(parts),structure=structure,wood=wood,stems=len(stems),
           upperAndLower=counts,bladeMetres=[min(lengths),max(lengths)],triangles=count(),
           verts=[len(x) for x in vertices],minima=leaves.min(0),maxima=leaves.max(0),
           radius=np.max(np.linalg.norm(leaves[:,[0,2]],axis=1)),bytes=out.stat().st_size))




