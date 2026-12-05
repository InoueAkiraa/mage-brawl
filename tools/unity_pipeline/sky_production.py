"""Original suspended limestone ruins, carved arches, ivy and bronze mechanisms.
All geometry is Blender-authored and verified by FBX roundtrip."""
from pathlib import Path
import sys,math,random,json,bpy
from math import pi,tau,sin,cos
sys.path.insert(0,str(Path(__file__).parent))
sys.path.insert(0,str(Path(__file__).parent.parent/"art_pipeline"))
from models import Mesh,make_materials,radial
from convert_models import stats

def groups():return {name:Mesh(name) for name in ("RuinBase","DamageLower","DamageMiddle","DamageTop")}
STONE="SkyMasonry";TRIM="SkyCarvedStone";DARK="SkyCliffDeep";ROCK="SkyCliff";GOLD="SkyBronze";MOSS="SkyMoss";ROOT="SkyRoot";RUNE="SkyRune"

def vine(m,pts,seed,thickness=.045):
    rng=random.Random(seed);m.tube(pts,thickness,ROOT,6)
    for j,p in enumerate(pts[:-1]):
        # Small succulent ivy leaves as real folded triangles. No billboard texture.
        x,y,z=p;sign=-1 if j%2 else 1;s=rng.uniform(.075,.13)
        vs=[(x,y,z),(x+sign*s*1.6,y-.025,z+s*.75),(x+sign*s*2.2,y-.04,z),(x+sign*s*1.3,y-.022,z-s*.75),(x+sign*s,y-.04,z)]
        m.add(vs,[(0,1,4),(1,2,4),(2,3,4),(3,0,4)],MOSS,True)

def ivy_cluster(variant):
    rng=random.Random(1400+variant);m=Mesh("Hanging ivy with actual stems and folded leaves")
    for k in range(7):
        x=(k-3)*.31+rng.uniform(-.11,.11);depth=rng.uniform(2.0,3.85)
        points=[(x+.14*sin(j*.46+k),-.05+.115*cos(j*.52+k),-j*depth/14) for j in range(15)]
        m.tube(points,.027,ROOT,5)
        for j in range(2,14):
            px,py,pz=points[j];side=-1 if (j+k)%2 else 1
            size=rng.uniform(.10,.19);c=(px+side*.13,py-.055,pz+.03)
            # Broad pointed heart-shaped leaves on a branch, folded central rib.
            vs=[(px,py,pz),(c[0]+side*size*.38,c[1],c[2]+size*.61),
                (c[0]+side*size*1.48,c[1]-.05,c[2]+size*.04),
                (c[0]+side*size*.46,c[1],c[2]-size*.68),
                (c[0],c[1]-.09,c[2])]
            m.add(vs,[(0,1,4),(1,2,4),(2,3,4),(3,0,4)],"SkyIvySun" if j%3==0 else "SkyIvyShade",True)
    return {m.name:m}

def winch():
    # The axle and moving wheel are separate nodes with a real pivot. The
    # damage top owns the wheel; the scene binds rotation to carrier offset.
    g=groups();base,low,mid,top=g.values()
    for z,r,h,mat in [(.10,.79,.20,DARK),(.27,.75,.15,STONE),(.39,.64,.12,TRIM)]:
        base.profile((0,0,0),[(z-h/2,r*.97),(z+h/2,r)],mat,8,pi/8)
    low.block((0,0,.57),(1.18,.94,.28),STONE,.055)
    for side in (-1,1):
        low.block((side*.56,0,.83),(.21,.63,.66),GOLD,.034)
        mid.block((side*.54,0,1.24),(.19,.38,.62),ROOT,.045)
        mid.tube([(side*.53,-.30,.64),(side*.43,-.24,1.03),(side*.28,-.10,1.40)],.055,GOLD,7)
        mid.tube([(side*.53,.30,.64),(side*.43,.24,1.03),(side*.28,.10,1.40)],.055,GOLD,7)
    top.profile((0,0,0),[(1.14,.17),(1.35,.20),(1.48,.17)],GOLD,10,pi/10)
    top.gem((0,-.37,1.36),.10,.22,RUNE,n=5)
    wheel=Mesh("WinchWheelPivot")
    for face in (-1,1):
        wheel.circle((0,face*.27,0),.60,.061,GOLD,normal=(0,1,0),n=32)
        wheel.circle((0,face*.30,0),.43,.035,GOLD,normal=(0,1,0),n=28)
        wheel.circle((0,face*.31,0),.19,.054,TRIM,normal=(0,1,0),n=18)
        for i in range(8):
            a=i*tau/8
            wheel.tube([(.15*cos(a),face*.30,.15*sin(a)),(.56*cos(a),face*.27,.56*sin(a))],.044,GOLD,6)
        for i in range(16):
            a=i*tau/16
            wheel.gem((.62*cos(a),face*.27,.62*sin(a)),.046,.13,GOLD,a,n=5)
    for i in range(8):
        a=i*tau/8
        wheel.tube([(.43*cos(a),-.26,.43*sin(a)),(.43*cos(a),.26,.43*sin(a))],.038,ROOT,5)
    wheel.tube([(0,-.42,0),(0,.42,0)],.14,GOLD,12)
    return g,wheel

def banner(m,c,w,h,seed):
    rng=random.Random(seed);x,y,z=c;rows=[]
    for j in range(13):
        t=j/12;span=w*(.50-.12*t**5)
        rows.append([(x+a*span,y+.065*sin(a*4+t*4)+.13*t*t,z-h*t+.10*t**5*(1-abs(a))) for a in (-1,-.85,0,.85,1)])
    vs=[p for row in rows for p in row];fs=[]
    for j in range(12):
        for k in range(4):fs.append((j*5+k,j*5+k+1,(j+1)*5+k+1,(j+1)*5+k))
    m.add(vs,fs,"SkyBanner",True)
    for k in (0,4):m.tube([row[k] for row in rows],.015,GOLD,5)
    m.tube(rows[-1],.016,GOLD,5)
    m.tube([(x-w*.64,y,z+.05),(x+w*.64,y,z+.05)],.047,GOLD,8)
    m.tube([(x,y-.12,z-h*.28),(x+w*.21,y-.11,z-h*.49),(x,y-.07,z-h*.68),(x-w*.21,y-.11,z-h*.49),(x,y-.12,z-h*.28)],.024,GOLD,5)
    m.tube([(x,y-.12,z-h*.37),(x,y-.12,z-h*.59)],.022,RUNE,5)

def cliff(variant):
    """Faulted edge stone, horizontal bedding and hanging vegetation.
    Top stays at zero so the sector's actual walking lip is untouched."""
    rng=random.Random(912+variant*273);m=Mesh("Faulted limestone beds and hanging roots")
    n=18;angles=[tau*i/n for i in range(n)];outline=[rng.uniform(.85,1.16) for _ in angles]
    layers=[(-8.7,.61 if variant else .96,.48,-.37),
            (-7.26,1.22, .70,-.28),(-5.82,1.65,.90,.22),
            (-4.55,2.05,1.02,.15),(-3.08,2.18,1.06,-.12),
            (-2.19,2.48,1.26,.12),(-1.77,2.39,1.17,.08),
            (-.75,2.66,1.33,.04),(-.34,2.59,1.26,.03),(0,2.55,1.24,0)]
    rings=[]
    for j,(z,rx,ry,cx) in enumerate(layers):
        rings.append([(cx+cos(a)*rx*outline[k]*(1+.04*sin(j+k+variant)),
                       sin(a)*ry*outline[k],z+.13*sin(a*3+j)*(j!=len(layers)-1)) for k,a in enumerate(angles)])
    start=len(m.f);m.rows(rings,ROCK)
    for j in range((len(rings)-1)*n):
        band,k=divmod(j,n)
        m.m[start+j]=DARK if band in (0,2) or (band==5 and k%3==0) else "SkyStratum" if band in (4,6,7) else ROCK
    m.m[-1]="SkyStratum"
    # A few fault-displaced slabs, not a row of equally spaced columns.
    for k,(x,y) in enumerate(((-1.92,-.84),(-.77,-1.00),(.5,-.92),(1.76,-.88),(1.05,.92))):
        h=rng.uniform(3.5,7.1);wx=rng.uniform(.42,.74);dy=rng.uniform(.27,.49);xc=x+rng.uniform(-.25,.22)
        rr=[]
        for j,(z,r,shift) in enumerate([(-h,.17,.31),(-h*.73,.66,.24),(-h*.38,.92,.10),(-1.16,1,.0),(-.25,.73,-.17)]):
            rr.append([(xc+shift+cos(tau*i/7+.37*k)*wx*r*(1+.13*sin(i*2+j)),
                        y+sin(tau*i/7+.37*k)*dy*r,z+.10*sin(i*2.3+j)) for i in range(7)])
        m.rows(rr,ROCK if k%2 else "SkyStratum")
    # Three irregular lateral layers are embedded in the strata. Their
    # broken edges read at the same scale as the stones above the fall.
    for k,(x,y,z,w,h) in enumerate(((-.90,-1.22,-1.18,1.24,.44),(.82,-1.13,-2.28,1.42,.49),(-.46,-1.02,-3.78,1.67,.54))):
        rr=[]
        for j,(zz,r) in enumerate([(z-h,.66),(z-h*.35,.96),(z+h*.20,.90),(z+h*.46,.67)]):
            rr.append([(x+w*cos(tau*i/8)*r,y+.42*sin(tau*i/8)*r,zz+.10*sin(i*2+j+variant)) for i in range(8)])
        m.rows(rr,"SkyStratum" if k!=1 else DARK)
    # Root and moss cover follow the outer weathered face, never the walking
    # surface. Long asymmetrically hanging stems remain attached to the rock.
    for k in range(4):
        x=(k-1.5)*1.28;y=-1.43+.04*cos(k);h=rng.uniform(1.98,4.42)
        pts=[(x+.16*sin(j*.69+k),y+.024*j,-.15-j*h/8) for j in range(9)]
        vine(m,pts,variant*71+k,.045)
        r=rng.uniform(.24,.43)
        m.profile((x,y,-.05),[(-.32,r*.43),(-.17,r),(-.035,r*.94),(.032,r*.63)],"SkyMasonryMoss",7,pi/7,ell=(1,.45),ridge=.15)
    return {m.name:m}

def pier():
    rng=random.Random(2671);g=groups();base,low,mid,top=g.values()
    for z,r,h,mat in [(.12,.94,.24,DARK),(.35,.96,.24,TRIM),(.57,.80,.20,STONE),(.73,.71,.15,GOLD)]:
        base.profile((0,0,0),[(z-h*.5,r*.97),(z+h*.5,r)],mat,10,pi/10)
    for m,z0,z1,r0,r1 in [(low,.80,2.13,.67,.60),(mid,2.13,4.05,.60,.59),(top,4.05,4.83,.59,.77)]:
        m.profile((0,0,0),[(z0,r0),(z0+.11,r0+.04),(z1-.10,r1),(z1,r1+.04)],STONE,10,pi/10)
        for k in range(5):
            a=k*tau/5
            m.block(radial((r0+r1)*.49,a,0,(z0+z1)/2),(.16,.18,z1-z0-.10),TRIM,.032,angle=a+pi/2)
            m.tube([radial((r0+r1)*.51+.035,a,.02,z0+.13),radial((r0+r1)*.52+.035,a,.02,z1-.13)],.022,GOLD,5)
            if m is mid:m.gem(radial(.64,a,0,z0+.20),.078,.28,RUNE,a,n=5)
        for z in (z0+.1,z1-.08):
            m.profile((0,0,0),[(z-.06,r0+.04),(z+.065,r0+.075)],TRIM,10,pi/10)
    for z,r,h,key in [(4.71,.82,.19,TRIM),(4.90,.96,.18,STONE),(5.08,.93,.18,TRIM),(5.26,.78,.18,GOLD)]:
        top.profile((0,0,0),[(z-h*.5,r*.97),(z+h*.5,r)],key,10,pi/10)
    for k in range(3):
        a=k*tau/3+.50
        pts=[radial(.68+.06*sin(j*.5),a,.12*sin(j*.8+k),4.78-j*.30) for j in range(7)]
        vine(top,pts,111+k,.038)
    return g

def vault():
    rng=random.Random(941);m=Mesh("Carved limestone vault")
    # Thick layered arch, genuine opening with individual ashlars and bevels.
    for j in range(15):
        a=(j+.025)*pi/15;b=(j+.975)*pi/15
        r0=2.5;r1=3.14+(.16 if j==7 else .05*sin(j*2.1))
        def q(r,t,y):return (r*cos(t),y,r*sin(t))
        for face in (-1,1):
            # Separate raised carved bands on both sides.
            m.rows([[q(r0+.08,a,face*.49),q(r0+.08,b,face*.49),q(r1-.11,b,face*.49),q(r1-.11,a,face*.49)],
                    [q(r0+.12,a,face*.60),q(r0+.12,b,face*.60),q(r1-.15,b,face*.60),q(r1-.15,a,face*.60)]],TRIM if j%4==0 else STONE)
        m.rows([[q(r0,a,-.46),q(r0,b,-.46),q(r1,b,-.46),q(r1,a,-.46)],
                [q(r0,a,.46),q(r0,b,.46),q(r1,b,.46),q(r1,a,.46)]],STONE)
        if j%3==1:
            for face in (-1,1):m.tube([q(r1-.23,a,face*.64),q(r1-.18,(a+b)*.5,face*.64),q(r1-.23,b,face*.64)],.043,GOLD,5)
    for face in (-1,1):
        m.tube([(cos(j*pi/40)*2.61,face*.64,sin(j*pi/40)*2.61) for j in range(41)],.039,GOLD,6)
    # Crown and flanking greenery add a specific silhouette.
    m.block((0,0,3.21),(.78,1.26,.38),TRIM,.055)
    m.gem((0,-.68,2.91),.17,.55,RUNE,n=5)
    for side in (-1,1):
        px=side*2.03;z=2.42
        m.block((px,0,z+.40),(.58,.88,.58),STONE,.045,angle=0)
        pts=[(px+side*j*.115,-.65+.027*sin(j),z-j*.18) for j in range(9)]
        vine(m,pts,134+side,.040)
    banner(m,(-1.21,-.25,2.0),.83,1.68,73)
    return {m.name:m}

def relic():
    g=groups();base,low,mid,top=g.values()
    for z,r,h,mat in [(.09,.86,.18,DARK),(.27,.84,.18,STONE),(.45,.69,.18,TRIM),(.58,.62,.12,GOLD)]:
        base.profile((0,0,0),[(z-h*.5,r*.98),(z+h*.5,r)],mat,12,pi/12)
    low.profile((0,0,0),[(.59,.59),(.73,.53),(.90,.43)],STONE,10,pi/10)
    for k in range(3):
        a=k*tau/3
        low.gem(radial(.43,a,0,.63),.14,.56,"AstralCrystal",a,n=5)
    mid.circle((0,0,.96),.53,.046,GOLD,n=32)
    mid.gem((0,0,.83),.28,.79,"AstralCrystal",pi/6,n=6)
    top.gem((0,0,1.43),.33,1.12,"AstralCrystal",pi/6,n=6)
    for k in range(3):
        a=k*tau/3
        top.tube([radial(.47,a,0,1.05),radial(.49,a,0,1.29),radial(.37,a,0,1.46)],.034,GOLD,6)
    return g

def scenic_strata(m,variant,rng):
    """Layered reef with distinct asymmetric plan & fracture direction for each district."""
    n=28
    widths=(6.5,7.3,5.65);depths=(3.65,3.10,4.25)
    width,depth=widths[variant],depths[variant]
    angles=[tau*i/n for i in range(n)]
    outline=[1+.12*sin(a*3+variant*.7)+.08*cos(a*5+variant)+rng.uniform(-.07,.07) for a in angles]
    # Broad shoulders, jutting strata, a faulted lower edge. Each ridge
    # has width and offset, not simply a series of concentric cones.
    rings=[]
    layers=[(-9.1,.26,.32,(-1.1,1.45,-.8)[variant],.28),(-7.85,.43,.48,-.85,.13),
            (-6.65,.59,.62,-.40,.28),(-4.85,.68,.79,.12,.10),
            (-3.42,.86,.82,.24,.21),(-2.65,.84,.88,-.17,.13),
            (-1.95,.97,.91,.12,.26),(-1.34,.93,.96,.05,.11),
            (-.62,1.04,1.02,0,.13),(-.16,1,1,0,.06),(0,.98,.99,0,.0)]
    for j,(z,sx,sy,cx,amp) in enumerate(layers):
        rings.append([(cx+width*sx*cos(a)*outline[i]*(1+.035*sin(a*6+j*.6)),
                       depth*sy*sin(a)*outline[i],
                       z+amp*(sin(a*3+j*.48)+.37*cos(a*7+j*.7))) for i,a in enumerate(angles)])
    start=len(m.f);m.rows(rings,ROCK)
    for j in range((len(rings)-1)*n):
        band,k=divmod(j,n)
        m.m[start+j]=DARK if band in (0,2) or (band in (4,6) and k%3!=1) else "SkyStratum" if band in (5,7,8) else ROCK
    m.m[-1]=MOSS
    # Faulted limestone blades with different taper/depth create an
    # underslung, almost terraced silhouette. The stratum is actual volume.
    for k in range(10):
        a=tau*(k+.16)/10;rr=rng.uniform(.72,.94)
        x=width*cos(a)*rr;y=depth*sin(a)*rr
        h=rng.uniform(4.6,8.8);w=rng.uniform(.63,.98)
        # The hanging shards slope into the reef rather than stand as pillars.
        pts=[]
        for j,(z,r,off) in enumerate([(-h,.13,.52),(-h*.82,.48,.28),(-h*.53,.72,.12),(-h*.36,.88,.0),(-1.25,.82,-.07),(-.46,.66,-.15)]):
            pts.append([(x+off*cos(a)+cos(tau*i/7+a)*w*r*(1+.16*sin(i*2+j)),
                         y+off*sin(a)+sin(tau*i/7+a)*w*r*.72,z+.11*sin(i*2.3+j)) for i in range(7)])
        m.rows(pts,ROCK if k%3 else "SkyStratum")
    # Grass grows from actual rock crevices. No green billboards pasted over stone.
    for k in range(8):
        a=k*tau/8+.21;x=width*.88*cos(a);y=depth*.85*sin(a)
        rr=rng.uniform(.38,.68)
        m.profile((x,y,-.02),[(-.36,rr*.67),(-.19,rr),(-.04,rr*.94),(.075,rr*.41)],"SkyMasonryMoss",7,a,ell=(1,.67),ridge=.15)
        if k%2==0 or (variant==2 and k!=3):
            h=rng.uniform(2.1,3.8)
            pts=[(x+.17*sin(j*.61+k)+.05*cos(a)*j,
                  y+.08*sin(j*.9)+.05*sin(a)*j,-.10-j*h/9) for j in range(10)]
            vine(m,pts,8800+variant*20+k,.049)

def scenic_course(m,x,y,z,w,d,h,mat=STONE):
    m.block((x,y,z+h*.5),(w,d,h),mat,.044)

def scenic_pier(m,x,y,z,h,r=.45):
    m.profile((x,y,z),[(0,r*1.3),(.15,r*1.27),(.24,r),(.32,r)],TRIM,8,pi/8)
    m.profile((x,y,z),[(.28,r*.93),(.44,r),(h-.30,r*.80),(h-.20,r*.95)],STONE,8,pi/8)
    m.profile((x,y,z),[(h-.24,r*1.03),(h-.11,r*1.37),(h,r*1.31)],TRIM,8,pi/8)

def scenic_arch(m,x,y,z,inner,thickness=.49,depth=.70,portion=1.0):
    count=13;outer=inner+thickness
    for j in range(count):
        a=(j+.018)*pi/count;b=(j+.982)*pi/count
        if b>pi*portion:break
        def q(r,t,v):return (x+r*cos(t),y+v,z+r*sin(t))
        # Beveled voussoir, real open arch with sculpted silhouette.
        rings=[[q(inner,a,-depth*.42),q(inner,b,-depth*.42),q(outer,b,-depth*.42),q(outer,a,-depth*.42)],
               [q(inner-.042,a,-depth*.50),q(inner-.042,b,-depth*.50),q(outer+.042,b,-depth*.50),q(outer+.042,a,-depth*.50)],
               [q(inner-.042,a,depth*.50),q(inner-.042,b,depth*.50),q(outer+.042,b,depth*.50),q(outer+.042,a,depth*.50)],
               [q(inner,a,depth*.42),q(inner,b,depth*.42),q(outer,b,depth*.42),q(outer,a,depth*.42)]]
        m.rows(rings,TRIM if j%4==0 or j==6 else STONE)

def scenic_steps(m,x,y,z,w,rise,run,count):
    # Nested structural steps with shorter upstage tops; top faces really climb.
    for j in range(count):
        d=run*(count-j);h=rise*(j+1)
        m.block((x,y+j*run+d*.5,z+h*.5),(w-.055*j,d,h),TRIM if j%2 else STONE,.048)

def scenic_parapet(m,x,y,z,w,angle=0,broken=False):
    # Fractured slab coping and staggered pier rhythm.
    m.block((x,y,z+.24),(w,.44,.48),STONE,.046,angle)
    for j in range(max(2,round(w/.86))):
        s=-w*.5+(j+.5)*w/max(2,round(w/.86))
        if broken and j%3==1:continue
        h=.61 if j%3==0 else .40
        m.block((x+s*cos(angle),y+s*sin(angle),z+.47+h*.5),(.48,.54,h),TRIM,.04,angle)

def scenic_ivy(m,points,seed):
    """Broader waxy ivy on exposed masonry, folded leaves with real stems."""
    rng=random.Random(seed)
    m.tube(points,.047,ROOT,5)
    for j,(x,y,z) in enumerate(points):
        for k in range(2):
            side=1 if (j+k)%2 else -1
            size=rng.uniform(.15,.26);cx=x+side*size*.8;cz=z-.06+rng.uniform(-.07,.07)
            tip=(cx+side*size*.83,y-.075,cz-size*.66)
            center=(cx,y-.13,cz)
            a=(cx+side*size*.39,y-.047,cz+size*.72)
            b=(cx-side*size*.36,y-.05,cz-size*.37)
            m.add([(x,y,z),a,tip,b,center],[(0,1,4),(1,2,4),(2,3,4),(3,0,4)],
                  "SkyIvySun" if (j+k)%3==0 else "SkyIvyShade",True)
def scenic(variant):
    """Three districts of a weathered sky metropolis; stacked landings, civic
    arcades, aqueducts and a bronze wind instrument. None is gameplay floor."""
    rng=random.Random(881+variant);m=Mesh("Sky district geology and architecture")
    scenic_strata(m,variant,rng)
    # The terraces begin on the actual moss-covered top of the rock.
    if variant==0:
        # Upper pilgrim court: a pair of full arches, rear spire, broad
        # stair descending to a lower portico. Distinct silhouetted roofline.
        scenic_course(m,0,.15,0,10.5,4.1,.42)
        scenic_course(m,-.6,.58,.42,8.3,3.0,.38,TRIM)
        scenic_steps(m,-.60,-3.35,.03,3.35,.19,.43,4)
        for x in (-4.1,-.6,2.9):
            scenic_pier(m,x,.72,.80,2.80,.48)
        for x in (-2.35,1.15):
            scenic_arch(m,x,.72,3.60,1.31,.43,.66)
        for x in (-4.1,2.9):
            scenic_course(m,x,.72,3.59,1.1,1.0,.24,TRIM)
            m.block((x,.72,3.97),(.72,.65,.48),STONE,.06)
        scenic_course(m,3.48,1.62,.38,2.43,2.12,1.02,"SkyMasonryMoss")
        scenic_pier(m,3.5,1.62,1.40,3.9,.65)
        m.profile((3.5,1.62,0),[(5.30,.84),(5.53,.85),(5.87,.61),(6.31,.09)],"SkyBronze",8,pi/8)
        scenic_parapet(m,-4.75,-1.2,.4,2.8,pi/2,True)
        scenic_parapet(m,4.45,-.95,.4,2.2,pi/2,False)
        banner(m,(-2.35,.27,3.62),.68,1.45,391)
    elif variant==1:
        # Interrupted aqueduct: horizontal rhythm, two intact openings and
        # a cantilevered bridge arm broken before the next island.
        scenic_course(m,-.2,.15,0,12.0,3.75,.50)
        for x in (-5.1,-1.65,1.8,5.25):
            scenic_pier(m,x,.82,.50,2.5,.46)
        for x in (-3.375,.075):
            scenic_arch(m,x,.82,3.0,1.30,.42,.74)
        scenic_arch(m,3.525,.82,3.0,1.30,.42,.74,portion=.55)
        scenic_course(m,-1.58,.82,4.71,7.8,1.48,.40,TRIM)
        scenic_parapet(m,-1.68,1.40,5.11,7.5,0,True)
        scenic_course(m,5.08,-1.17,.5,3.20,1.69,.32,TRIM)
        scenic_course(m,6.18,-1.17,.06,1.29,1.12,.43,STONE)
        m.block((6.83,-1.16,.48),(.82,1.17,.42),TRIM,.085,angle=.18)
        scenic_parapet(m,4.7,-1.93,.82,2.5,0,True)
        scenic_steps(m,-4.0,-2.92,.03,2.45,.14,.36,4)
    else:
        # Terraced wind temple. The broken round arch and large bronze
        # instrument explain the moving islands without a fake path to them.
        scenic_course(m,0,.03,0,8.8,5.24,.43)
        scenic_course(m,0,1.10,.43,6.1,3.50,.66,TRIM)
        scenic_steps(m,0,-3.81,.02,3.3,.218,.48,5)
        for x in (-2.34,2.34):
            scenic_pier(m,x,1.02,1.09,2.85,.50)
        scenic_arch(m,0,1.02,3.94,1.84,.50,.83,portion=.77)
        scenic_course(m,-3.20,-1.12,.43,2.05,1.62,1.02)
        scenic_course(m,3.24,-.98,.43,2.22,1.85,.41,TRIM)
        # An original large wheel rather than a repeated crystal gate.
        m.circle((0,.44,3.16),1.23,.11,GOLD,normal=(0,1,0),n=28)
        m.circle((0,.42,3.16),.94,.054,GOLD,normal=(0,1,0),n=24)
        m.circle((0,.37,3.16),.26,.12,TRIM,normal=(0,1,0),n=14)
        for k in range(8):
            a=k*tau/8
            m.tube([(.28*cos(a),.40,3.16+.28*sin(a)),(1.17*cos(a),.40,3.16+1.17*sin(a))],.061,GOLD,6)
        m.tube([(0,.44,1.17),(0,.44,2.10)],.14,GOLD,8)
        scenic_parapet(m,-3.92,.2,.43,2.70,pi/2,True)
        scenic_parapet(m,3.92,.8,.43,2.10,pi/2,True)
    # Overgrown capitals and broken cornices connect the vegetation to
    # the architecture; stems originate from stone joints and trail down.
    vines=(
        ((-4.1,.30,3.68),(1.09,.25,5.02)),
        ((-4.9,.08,5.22),(-1.66,.35,3.06)),
        ((-2.34,.49,3.99),(1.19,.53,5.2))
    )[variant]
    for k,(x,y,z) in enumerate(vines):
        points=[(x+.15*sin(j*.77+k),y-.055-.018*j,z-j*(.22 if k else .27)) for j in range(8)]
        scenic_ivy(m,points,4180+variant*20+k)
        m.profile((x,y,z-.06),[(-.19,.22),(-.07,.41),(.07,.38),(.14,.21)],MOSS,7,pi/7,ell=(1,.60),ridge=.17)
    # Small carved drain projecting from the lower stone course.
    # Separate named mesh lets Unity attach the waterfall to the REAL lip.
    # Its face is outside the front of the actual rock, not a guessed altitude.
    y=-(3.7,3.25,4.2)[variant]
    spill=Mesh("SkySpillwayMouth")
    spill.block((-.1,y,-.03),(1.24,1.08,.29),TRIM,.07)
    for x in (-.73,.53):
        spill.block((x,y,.17),(.22,.92,.35),STONE,.038)
    # Stone apron leads into the ruined drain.
    scenic_course(m,-.1,y+.80,-.12,1.72,1.60,.25,"SkyMasonryMoss")
    # Low vegetation along cracks and parapets, with folded leaves on
    # genuinely draped stems. Do not hide architecture with a uniform green tint.
    for k in range(5):
        x=(-3.5,-2.3,1.45,3.5,4.4)[k];yy=-1.45 if k%2 else 2.4
        m.profile((x,yy,.43),[(-.05,.39),(.07,.45),(.17,.24)],MOSS,7,k*.5,ell=(1,.65),ridge=.17)
    return {m.name:m,spill.name:spill}

def export(out,report):
    out=Path(out);out.mkdir(parents=True,exist_ok=True);rows=[]
    def fresh():bpy.ops.wm.read_factory_settings(use_empty=True)
    def finish(name,budget,staged=False):
        before=stats();p=out/(name+".fbx")
        bpy.ops.export_scene.fbx(filepath=str(p),object_types={"MESH","EMPTY"},axis_forward="-Z",axis_up="Y",apply_unit_scale=True,add_leaf_bones=False,bake_anim=False)
        fresh();bpy.ops.import_scene.fbx(filepath=str(p));after=stats()
        if after["degenerate_triangles"] or not after["uv"] or not after["normals_finite"] or after["triangles"]>budget:raise ValueError((name,after,budget))
        if staged and not all(bpy.data.objects.get(k) for k in ("RuinBase","DamageLower","DamageMiddle","DamageTop")):raise ValueError("Lost stage "+name)
        if abs(before["triangles"]-after["triangles"])>2:raise ValueError((name,before["triangles"],after["triangles"]))
        rows.append({"output":p.name,"triangles":after["triangles"],"pre_export_triangles":before["triangles"],"uv":True,"normals_finite":True,"degenerate_triangles":0,"materials":after["materials"],"roundtrip":"pass"})
        print("SKY PRODUCTION PASS",name,after["triangles"],flush=True)
    jobs=[("hero_sky_pier",pier,8500,True),("hero_sky_relic",relic,3500,True),("hero_sky_winch",winch,5500,True),("sky_carved_vault",vault,6000,False)]
    jobs += [(f"sky_limestone_cliff_{i+1}",lambda i=i:cliff(i),3500,False) for i in range(2)]
    jobs += [(f"sky_scenic_island_{i+1}",lambda i=i:scenic(i),9000,False) for i in range(3)]
    jobs += [(f"sky_hanging_ivy_{i+1}",lambda i=i:ivy_cluster(i),2500,False) for i in range(2)]
    for name,fn,budget,staged in jobs:
        fresh();mats=make_materials()
        for key,src in [(STONE,"Sandstone"),(TRIM,"StoneLight"),(DARK,"Slate"),(ROCK,"Sandstone"),("SkyStratum","StoneDark"),(GOLD,"Bronze"),(MOSS,"Moss"),(ROOT,"Wood"),(RUNE,"Rune"),("SkyBanner","Cloth"),("AstralCrystal","Crystal"),("SkyMasonryMoss","Moss"),("SkyIvySun","Leaf"),("SkyIvyShade","LeafDark")]:
            mats[key]=mats[src].copy();mats[key].name=key
        result=fn()
        if name=="hero_sky_winch":
            group,wheel=result
            for m in group.values():m.obj(mats)
            ob=wheel.obj(mats);ob.parent=bpy.data.objects["DamageTop"];ob.location.z=1.38
        else:
            for m in result.values():m.obj(mats)
        if name.startswith(("sky_limestone_cliff_","sky_scenic_island_")):
            # Highly faulted stone rings contain non-planar quads and top
            # polygons. Export explicit Blender triangles; the engine must
            # never choose a different diagonal or discard a twisted face.
            for ob in list(bpy.context.scene.objects):
                if ob.type!="MESH":continue
                bpy.context.view_layer.objects.active=ob
                modifier=ob.modifiers.new("Fixed export triangulation","TRIANGULATE")
                modifier.quad_method="BEAUTY";modifier.ngon_method="BEAUTY"
                bpy.ops.object.modifier_apply(modifier=modifier.name)
        finish(name,budget,staged)
    Path(report).write_text(json.dumps(rows,indent=2)+"\n")
if __name__=="__main__":export(*sys.argv[sys.argv.index("--")+1:])
