"""Original gothic ritual sanctuary: carved monumental sealed façade, physical
props, dark cloister silhouettes and eight unique elemental obelisks. Blender
geometry is round-trip checked, not concept art pasted on a mesh."""
from pathlib import Path
import sys,math,random,json,bpy
from math import pi,tau,sin,cos
sys.path.insert(0,str(Path(__file__).parent))
from glacier_production import Mesh,make_materials,groups,radial,panel_prism,arched_panel,facade_arch,ashlar_block,stats
STONE="SanctuaryMasonry";TRIM="SanctuaryTrim";DARK="SanctuaryRecess";ROCK="SanctuaryRock";GOLD="SanctuaryBronze";VOID="TempleRuneVoid";BRAZIER="SanctuaryEmber"

def banner(m,x,y,z,w,h,seed):
    rows=[]
    for j in range(12):
        t=j/11;span=w*(.50-.13*t**5)
        rows.append([(x+a*span,y+.040*sin(a*4+t*4)+.085*t*t,z-h*t+.09*t**5*(1-abs(a))) for a in (-1,-.85,0,.85,1)])
    vs=[p for row in rows for p in row];faces=[]
    for j in range(len(rows)-1):
        for k in range(4):faces.append((j*5+k,j*5+k+1,(j+1)*5+k+1,(j+1)*5+k))
    m.add(vs,faces,"SanctuaryBanner",True)
    for k in (0,4):m.tube([r[k] for r in rows],.014,GOLD,5)
    m.tube(rows[-1],.015,GOLD,5)
    m.tube([(x,y-.12,z-h*.31),(x+w*.20,y-.12,z-h*.49),(x,y-.12,z-h*.70),(x-w*.20,y-.12,z-h*.49),(x,y-.12,z-h*.31)],.024,GOLD,5)
    m.tube([(x-w*.66,y,z+.045),(x+w*.66,y,z+.045)],.046,GOLD,8)

def courses(m,w,d,z0,z1,rng):
    count=max(1,round((z1-z0)/.50))
    for j in range(count):
        h=(z1-z0)/count;z=z0+(j+.5)*h;n=5+j%2
        for sign in (-1,1):
            for k in range(n):
                x=-w*.5+(k+.5)*w/n
                ashlar_block(m,(x,sign*d*.44,z),(w/n-.027,.20,h-.035),rng.choice([STONE,STONE,STONE,TRIM,DARK]),.045,0,rng)
        for sign in (-1,1):ashlar_block(m,(sign*w*.49,0,z),(.23,d*.80,h-.034),STONE,.042,0,rng)

def gate():
    rng=random.Random(714);g=groups();base,low,mid,top=g.values()
    for z,w,d,h,key in [(.13,9.0,2.32,.26,DARK),(.38,8.82,2.20,.25,STONE),(.62,8.45,2.10,.23,TRIM),(.79,8.30,2.02,.12,GOLD)]:
        base.block((0,0,z),(w,d,h),key,.065)
    for m,z0,z1,w,d in [(low,.85,3.18,7.96,1.69),(mid,3.18,7.24,7.76,1.65),(top,7.24,8.31,7.37,1.58)]:
        m.block((0,0,(z0+z1)*.5),(w,d,z1-z0),DARK,.065)
        courses(m,w,d,z0,z1,rng)
    # Vertical buttresses and ribbed crowns around the sealed relief.
    for x in (-3.66,3.66):
        for m,z0,z1,w in [(low,.85,3.18,.83),(mid,3.18,7.24,.81),(top,7.24,9.64,.76)]:
            m.block((x,0,(z0+z1)*.5),(w,2.10,z1-z0),STONE,.078)
            for sign in (-1,1):
                m.block((x-.21,sign*1.08,(z0+z1)*.5),(.15,.14,z1-z0-.11),TRIM,.025)
                m.block((x+.21,sign*1.08,(z0+z1)*.5),(.15,.14,z1-z0-.11),TRIM,.025)
        for z,m in ((1.06,low),(2.94,low),(5.05,mid),(7.11,mid),(9.34,top)):
            m.block((x,0,z),(1.09,2.23,.26),TRIM,.048)
            m.block((x,0,z+.15),(1.03,2.22,.063),GOLD,.02)
        top.profile((x,0,0),[(9.48,.60),(9.75,.47),(10.31,.27),(10.90,.045)],STONE,6,pi/6,ell=(.87,1.43))
        for sign in (-1,1):
            banner(mid,x,sign*1.17,6.88,.68,2.45,82)
    for a in (-pi/2,pi/2):
        # Sealed inner door and an enormous bronze celestial wheel, with relief
        # above and below it separated at the physical damage bands.
        arched_panel(low,a,.96,.93,1.82,2.13,DARK);arched_panel(mid,a,.93,3.11,2.0,3.76,DARK)
        facade_arch(mid,a,1.10,3.10,2.05,3.84,TRIM,.17)
        facade_arch(mid,a,1.22,3.13,1.89,3.62,GOLD,.066)
        for sign in (-1,1):
            low.block(radial(1.08,a,sign*1.80,2.03),(.24,.25,2.27),TRIM,.041,angle=a+pi/2)
            low.tube([radial(1.20,a,sign*.28,1.15),radial(1.22,a,sign*.12,2.04),radial(1.23,a,0,2.95)],.035,VOID,6)
        cz=5.21
        disk=[(cos(k*tau/48)*1.86,cz+sin(k*tau/48)*1.86) for k in range(48)]
        panel_prism(mid,a,1.08,disk,.11,DARK)
        for r,th,key in ((1.91,.095,GOLD),(1.68,.075,TRIM),(1.22,.055,GOLD)):
            mid.tube([radial(1.22,a,cos(k*tau/48)*r,cz+sin(k*tau/48)*r) for k in range(48)],th,key,8,True)
        for k in range(12):
            q=k*tau/12
            mid.tube([radial(1.27,a,cos(q)*1.68,cz+sin(q)*1.68),radial(1.29,a,cos(q)*1.83,cz+sin(q)*1.83)],.046,GOLD,6)
        diamond=[(0,cz-1.10),(.84,cz),(0,cz+1.10),(-.84,cz)]
        panel_prism(mid,a,1.31,diamond,.15,GOLD)
        inner=[(0,cz-.84),(.64,cz),(0,cz+.84),(-.64,cz)]
        panel_prism(mid,a,1.41,inner,.09,"SanctuaryPortalCrystal")
        mid.tube([radial(1.47,a,t,z) for t,z in inner],.051,VOID,6,True)
        mid.gem(radial(1.49,a,0,cz-.57),.22,1.13,"SanctuaryPortalCrystal",a,n=6)
        # Delicate radial rays and tall downward channel connect the sigil to
        # the stair approach; visual glyphs are decorative, not new damage.
        for k in range(4):
            q=k*pi/2+pi/4
            mid.tube([radial(1.30,a,cos(q)*1.19,cz+sin(q)*1.19),radial(1.33,a,cos(q)*1.40,cz+sin(q)*1.40)],.028,VOID,5)
        mid.tube([radial(1.24,a,0,3.18),radial(1.26,a,0,4.12)],.060,VOID,6)
        # Grounded outer pilasters and carved bronze attachments are
        # supported by each actual damage band. Two miniature tracery arches
        # frame the focal relic rather than leaving blank flat brickwork.
        for side in (-1,1):
            x=side*2.83
            for m,z0,z1 in ((low,1.04,3.18),(mid,3.18,7.24),(top,7.24,8.16)):
                m.block(radial(1.10,a,x,(z0+z1)*.5),(.40,.40,z1-z0-.07),TRIM,.052,angle=a+pi/2)
                m.tube([radial(1.34,a,x,z0+.11),radial(1.34,a,x,z1-.11)],.047,GOLD,6)
                m.block(radial(1.20,a,x,z0+.13),(.60,.37,.24),STONE,.043,angle=a+pi/2)
            for z in (3.48,6.65):
                mid.gem(radial(1.34,a,x,z),.14,.33,VOID,a,n=4)
            mid.tube([radial(1.28,a,side*2.55,3.55),radial(1.30,a,side*2.35,4.12),radial(1.30,a,side*2.58,4.63)],.036,GOLD,5)
        top.tube([radial(1.00,a,0,7.26),radial(1.02,a,.43,7.72),radial(.96,a,0,8.24),radial(1.02,a,-.43,7.72)],.037,GOLD,6,True)
    # Curved monumental crown with a thick ring of real radial voussoirs.
    # A solid relief plate seals the shape, but the outline is gothic/arched
    # rather than a stack of rectangular pyramid courses.
    zc=7.46
    arc=[(cos(pi-k*pi/40)*2.98,zc+sin(pi-k*pi/40)*2.98) for k in range(41)]
    for a in (-pi/2,pi/2):panel_prism(top,a,.72,arc,.18,DARK)
    for j in range(17):
        a=(j+.021)*pi/17;b=(j+.979)*pi/17;r0=2.88;r1=3.51
        def q(r,t,y):return (cos(t)*r,y,zc+sin(t)*r)
        top.rows([[q(r0,a,-.83),q(r0,b,-.83),q(r1,b,-.83),q(r1,a,-.83)],
                  [q(r0,a,.83),q(r0,b,.83),q(r1,b,.83),q(r1,a,.83)]],TRIM if j%4==0 else STONE)
    for side in (-1,1):
        top.tube([(cos(k*pi/48)*3.09,side*.90,zc+sin(k*pi/48)*3.09) for k in range(49)],.063,GOLD,7)
        top.tube([(cos(k*pi/48)*3.42,side*.91,zc+sin(k*pi/48)*3.42) for k in range(49)],.045,GOLD,6)
        top.gem((0,side*.95,10.35),.27,.82,TRIM,pi/4,n=4)
    top.gem((0,0,10.42),.38,1.22,STONE,pi/4,n=4)
    return g

def pier():
    g=groups();base,low,mid,top=g.values()
    for z,r,h,mat in [(.13,.96,.26,DARK),(.36,.93,.20,TRIM),(.59,.76,.24,STONE),(.75,.69,.12,GOLD)]:base.profile((0,0,0),[(z-h*.5,r*.97),(z+h*.5,r)],mat,8,pi/8)
    for m,z0,z1,r0,r1 in [(low,.82,2.21,.65,.59),(mid,2.21,4.62,.59,.55),(top,4.62,5.52,.55,.76)]:
        m.profile((0,0,0),[(z0,r0),(z0+.12,r0+.055),(z1-.10,r1),(z1,r1+.035)],STONE,8,pi/8)
        for k in range(4):
            a=k*pi/2
            m.block(radial((r0+r1)*.50,a,0,(z0+z1)*.5),(.17,.20,z1-z0-.10),TRIM,.025,angle=a+pi/2)
            m.tube([radial((r0+r1)*.53,a,.05,z0+.13),radial((r0+r1)*.53,a,.05,z1-.13)],.026,GOLD,5)
            if m is mid:
                m.gem(radial(.67,a,0,2.82),.12,.56,VOID,a,n=5)
    top.profile((0,0,0),[(5.39,.70),(5.53,.85),(5.68,.95),(5.89,.90),(6.04,.78)],TRIM,8,pi/8)
    top.profile((0,0,0),[(5.88,.90),(6.02,.87),(6.10,.78)],GOLD,8,pi/8)
    return g

def glyph_paths(index):
    # Eight original graphic symbols in normalized local coordinates.
    if index==0:return [[(-.47,-.56),(-.67,-.19),(-.28,.33),(-.08,.75),(.17,.30),(.45,.57),(.62,.02),(.40,-.52),(0,-.76),(-.47,-.56)]]
    if index==1:return [[(-.69,.24),(-.33,.46),(0,.24),(.33,.02),(.69,.24)],[(-.69,-.22),(-.33,.0),(0,-.22),(.33,-.44),(.69,-.22)]]
    if index==2:return [[(-.32,.72),(.23,.72),(-.06,.08),(.53,.08),(-.43,-.75),(-.10,-.12),(-.57,-.12),(-.32,.72)]]
    if index==3:return [[(0,.75),(.61,0),(0,-.75),(-.61,0),(0,.75)],[(0,.37),(.31,0),(0,-.37),(-.31,0),(0,.37)]]
    if index==4:return [[(cos(k*tau/6)*.69,sin(k*tau/6)*.69),(0,0)] for k in range(6)]
    if index==5:return [[(cos(k*.42)*(.72-k*.032),sin(k*.42)*(.72-k*.032)) for k in range(20)]]
    if index==6:return [[(-.66,.32),(-.33,.49),(.12,.49),(.52,.28),(.33,.06),(.08,.07)],[(-.66,-.19),(-.35,-.04),(.18,-.04),(.54,-.28),(.32,-.49),(.02,-.48)]]
    return [[(cos(k*tau/24)*.30,sin(k*tau/24)*.30) for k in range(25)]]+[[(cos(k*tau/8)*.45,sin(k*tau/8)*.45),(cos(k*tau/8)*.76,sin(k*tau/8)*.76)] for k in range(8)]

def obelisk(index):
    m=Mesh("Elemental obelisk")
    # Slender pyramid silhouette, always inside the original fixed cylinder.
    for z,r,h,key in [(.10,.86,.20,DARK),(.29,.84,.18,TRIM),(.47,.68,.18,STONE),(.61,.58,.12,GOLD)]:
        m.profile((0,0,0),[(z-h*.5,r*.97),(z+h*.5,r)],key,8,pi/8)
    m.profile((0,0,0),[(.65,.54),(.83,.58),(1.05,.54),(1.67,.40),(2.28,.23),(2.72,.022)],DARK,4,pi/4)
    # Carved bronze fragments and inset corner lozenges on the actual foot.
    for k in range(4):
        a=k*pi/2
        plate=[(0,.22),(.24,.36),(0,.52),(-.24,.36)]
        panel_prism(m,a,.69,plate,.045,GOLD)
        insert=[(0,.28),(.14,.36),(0,.44),(-.14,.36)]
        panel_prism(m,a,.73,insert,.022,DARK)
    # Four faces have continuous gilded metal edge rails.
    for k in range(4):
        a=k*pi/2+pi/4
        pts=[radial(.55,a,0,.80),radial(.52,a,0,1.05),radial(.38,a,0,1.66),radial(.215,a,0,2.28),radial(.04,a,0,2.69)]
        m.tube(pts,.041,GOLD,6)
    cz=1.46
    for k in range(4):
        a=k*pi/2
        # Diamond inlaid into every pyramidal face; the core and glyph use
        # the runtime's element-specific material property block.
        points=[(0,cz-.47),(.31,cz),(0,cz+.47),(-.31,cz)]
        panel_prism(m,a,.35,points,.065,GOLD)
        inner=[(0,cz-.36),(.235,cz),(0,cz+.36),(-.235,cz)]
        panel_prism(m,a,.407,inner,.045,DARK)
        m.tube([radial(.447,a,u,z) for u,z in inner],.019,"TrapRune",5,True)
        for path in glyph_paths(index):
            m.tube([radial(.465,a,u*.22,cz+v*.38) for u,v in path],.018,"TrapRune",5)
        # Small isolated glass channel under the symbol provides charge glow.
        m.gem(radial(.426,a,0,.92),.065,.29,"TrapCore",a,n=5)
    m.gem((0,0,2.11),.10,.62,"TrapCore",pi/4,n=4)
    return {m.name:m}

def vault():
    m=Mesh("Open gothic cloister arch")
    # Pointed arch: two rising curves meet at a distinct pointed crown.
    def p(t,offset=0,y=0):
        x=(t*2-1)*2.65;z=3.12*(1-abs(2*t-1))**.52
        return (x+offset*(t*2-1),y,z+offset*.68)
    for j in range(16):
        a=(j+.02)/16;b=(j+.98)/16
        for face in (-1,1):
            m.rows([[p(a,.06,face*.46),p(b,.06,face*.46),p(b,.61,face*.46),p(a,.61,face*.46)],
                    [p(a,.12,face*.57),p(b,.12,face*.57),p(b,.54,face*.57),p(a,.54,face*.57)]],TRIM if j%4==0 else STONE)
        m.rows([[p(a,0,-.43),p(b,0,-.43),p(b,.68,-.43),p(a,.68,-.43)],
                [p(a,0,.43),p(b,0,.43),p(b,.68,.43),p(a,.68,.43)]],STONE)
    for face in (-1,1):m.tube([p(k/40,.36,face*.61) for k in range(41)],.040,GOLD,6)
    m.gem((0,-.62,3.27),.19,.61,VOID,n=5)
    m.block((0,0,3.61),(.50,1.21,.40),TRIM,.042)
    banner(m,-1.26,-.30,1.81,.61,1.39,11)
    return {m.name:m}

def brazier():
    g=groups();base,low,mid,top=g.values()
    base.profile((0,0,0),[(0,.68),(.11,.73),(.23,.66),(.34,.55)],DARK,8,pi/8)
    low.profile((0,0,0),[(.34,.54),(.52,.47),(.78,.54)],STONE,8,pi/8)
    for a in (0,pi/2,pi,pi*1.5):
        paths=[(0,.42),(.16,.60),(0,.78),(-.16,.60)]
        low.tube([radial(.50,a,t,z) for t,z in paths],.026,GOLD,5,True)
    mid.profile((0,0,0),[(.78,.57),(.86,.62),(.99,.52)],TRIM,8,pi/8)
    # Open metal bowl: outer shell, rounded rim and inner shell share
    # continuous rings, with the only cap at the ember bed below the rim.
    levels=[(.99,.43),(1.08,.61),(1.20,.68),(1.24,.64),(1.24,.56),(1.16,.49),(1.10,.34)]
    rings=[[(cos(pi/12+k*tau/12)*r,sin(pi/12+k*tau/12)*r,z) for k in range(12)] for z,r in levels]
    start=len(top.f);top.rows(rings,GOLD)
    for j in range(start,len(top.f)-2):
        if (j-start)//12>=4:top.m[j]=DARK
    top.m[-1]=BRAZIER
    return g

def distant(variant):
    rng=random.Random(818+variant);m=Mesh("Distant gothic cloister ruin")
    for z,w,d,h,key in [(.20,6.8,3.1,.40,DARK),(.55,6.5,2.9,.28,STONE),(.81,6.2,2.76,.25,TRIM)]:
        m.block((0,0,z),(w,d,h),key,.065)
    # A paired tower silhouette and broad wall/niches with broken crenels.
    for side in (-1,1):
        x=side*2.31;h=8.1 if side==1 else 6.9+variant*.6
        m.block((x,0,(h+.88)*.5),(1.54,2.55,h-.88),STONE,.10)
        for z in (1.1,3.4,5.3,h-.27):m.block((x,0,z),(1.71,2.65,.26),TRIM,.055)
        for z in (2.14,4.18):
            for a in (-pi/2,pi/2):
                window=Mesh("Recessed tower window");arched_panel(window,a,1.30,z,.39,1.24,DARK)
                start=len(m.f);m.add([(v[0]+x,v[1],v[2]) for v in window.v],window.f,DARK)
                m.m[start:]=window.m
        for j in range(3):
            if (j+side+variant)%4!=1:
                m.block((x+(j-1)*.54,0,h+.25),(.40,2.49,.52),STONE,.060)
    for m0,z in ((1,1.5),(1,2.7),(1,3.9)):
        m.block((0,0,z),(3.18,2.28,.98),STONE,.08)
    for a in (-pi/2,pi/2):
        arched_panel(m,a,1.18,1.05,.93,3.55,DARK);facade_arch(m,a,1.24,1.1,.96,3.47,TRIM,.068)
    for x in (-1.1,0,1.1):
        if rng.random()>.38:m.block((x,0,4.77),(.67,2.34,.54),STONE,.055)
    return {m.name:m}

def escarpment(variant):
    rng=random.Random(177+variant);m=Mesh("Fractured slate foundation")
    n=21;shape=[rng.uniform(.82,1.15) for _ in range(n)];rings=[]
    for j,(z,rx,ry) in enumerate([(-8.9,1.0,.78),(-6.9,1.65,1.02),(-4.4,2.08,1.18),(-2.2,2.42,1.36),(-.58,2.58,1.38),(0,2.50,1.34)]):
        rings.append([(cos(k*tau/n)*rx*shape[k],sin(k*tau/n)*ry*shape[k],z+rng.uniform(-.18,.16)*(j!=5)) for k in range(n)])
    m.rows(rings,ROCK)
    for j in range((len(rings)-1)*n):
        if j//n==0 or j%8==2:m.m[j]=DARK
    for k in range(4):
        x=(k-1.5)*.98;y=-1.13+rng.uniform(-.12,.12);h=rng.uniform(4.4,6.5)
        m.profile((x,y,0),[(-h,.20),(-h*.66,.39),(-h*.31,.52),(-.29,.57),(-.09,.39)],ROCK,7,pi/7+k*.32,ridge=.11)
    return {m.name:m}

def export(out,report):
    out=Path(out);out.mkdir(parents=True,exist_ok=True);rows=[]
    jobs=[("hero_sanctuary_gateway",gate,28000,True),("hero_sanctuary_pier",pier,6000,True),("hero_sanctuary_brazier",brazier,3500,True),("sanctuary_gothic_vault",vault,6500,False)]
    jobs += [(f"hero_sanctuary_obelisk_{i}",lambda i=i:obelisk(i),5500,False) for i in range(8)]
    jobs += [(f"sanctuary_cloister_{i+1}",lambda i=i:distant(i),7500,False) for i in range(2)]
    jobs += [(f"sanctuary_escarpment_{i+1}",lambda i=i:escarpment(i),3500,False) for i in range(2)]
    for name,fn,budget,staged in jobs:
        bpy.ops.wm.read_factory_settings(use_empty=True);mats=make_materials()
        for key,src in [(STONE,"Slate"),(TRIM,"StoneLight"),(DARK,"Basalt"),(ROCK,"Slate"),(GOLD,"Bronze"),(VOID,"Rune"),(BRAZIER,"LavaRune"),("SanctuaryPortalCrystal","Crystal"),("SanctuaryBanner","Cloth"),("TrapRune","Rune"),("TrapCore","Crystal")]:
            mats[key]=mats[src].copy();mats[key].name=key
        for m in fn().values():m.obj(mats)
        before=stats();p=out/(name+".fbx")
        bpy.ops.export_scene.fbx(filepath=str(p),object_types={"MESH","EMPTY"},axis_forward="-Z",axis_up="Y",apply_unit_scale=True,add_leaf_bones=False,bake_anim=False)
        bpy.ops.wm.read_factory_settings(use_empty=True);bpy.ops.import_scene.fbx(filepath=str(p));after=stats()
        if after["degenerate_triangles"] or not after["uv"] or not after["normals_finite"] or after["triangles"]>budget:raise ValueError((name,after,budget))
        if staged and not all(bpy.data.objects.get(k) for k in ("RuinBase","DamageLower","DamageMiddle","DamageTop")):raise ValueError("Missing stages "+name)
        assert before["triangles"]==after["triangles"],(name,before["triangles"],after["triangles"])
        rows.append({"output":p.name,"triangles":after["triangles"],"uv":True,"normals_finite":True,"degenerate_triangles":0,"materials":after["materials"],"roundtrip":"pass"})
        print("SANCTUARY PRODUCTION PASS",name,after["triangles"],flush=True)
    Path(report).write_text(json.dumps(rows,indent=2)+"\n")
if __name__=="__main__":export(*sys.argv[sys.argv.index("--")+1:])
