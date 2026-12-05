"""Original Glacier production kit, designed against the approved map concept.
Procedural mountain massifs and closed ice escarpments, plus four-stage playable
masonry. No concept image is baked on mesh; existing audited CC0 textures supply
surface detail inside Unity. All mesh assets are real, round-trip validated FBX."""
from pathlib import Path
import sys,math,random,json,bpy
from math import pi,tau,cos,sin,sqrt,exp
sys.path.insert(0,str(Path(__file__).parent))
sys.path.insert(0,str(Path(__file__).parent.parent/"art_pipeline"))
from models import Mesh,make_materials,radial,panel_prism,arched_panel,facade_arch,stone_arch,rosette
from hero_observatory import ashlar_block
from convert_models import stats
GROUPS=("RuinBase","DamageLower","DamageMiddle","DamageTop")
STONE=["GlacierMasonry"]*5+["GlacierTrim","GlacierRecess"]
def groups():return {n:Mesh(n) for n in GROUPS}

def hsh(x,y,seed):
    n=(x*374761393+y*668265263+seed*1442695041)&0xffffffff
    n=((n^(n>>13))*1274126177)&0xffffffff
    return ((n^(n>>16))&0xffff)/65535
def noise(x,y,seed):
    i=math.floor(x);j=math.floor(y);a=x-i;b=y-j;a=a*a*(3-2*a);b=b*b*(3-2*b)
    return (hsh(i,j,seed)*(1-a)+hsh(i+1,j,seed)*a)*(1-b)+(hsh(i,j+1,seed)*(1-a)+hsh(i+1,j+1,seed)*a)*b
def massif(variant,detail=65):
    rng=random.Random(22781+variant*193);m=Mesh("Eroded alpine massif")
    # Multi-peak ridge topology. Distinct saddles and radiating ridges, not
    # one stretched cone: an actual continuous topographic mesh.
    peaks=[(-.66,-.06,.71,.54,.67),(-.19,.17,.96,.57,.75),(.34,-.10,.83,.52,.70),(.68,.14,.56,.47,.63)]
    if variant==1:peaks=[(-.68,.10,.48,.52,.75),(-.30,-.06,.84,.56,.66),(.10,.15,1.13,.61,.70),(.60,-.06,.72,.51,.67)]
    if variant==2:peaks=[(-.74,.10,.68,.52,.65),(-.32,.03,1.04,.58,.65),(.21,-.10,.77,.48,.68),(.55,.15,.93,.53,.73)]
    seed=191+variant*83
    def height(x,y):
        base=0
        for cx,cy,h,rx,ry in peaks:
            px=(x-cx)/rx;py=(y-cy)/ry;d=sqrt(px*px+py*py);a=math.atan2(py,px)
            shaped=d*(1+.14*sin(a*5+cx*3)+.08*cos(a*8+cy*3)+.035*sin(a*13))
            peak=h*max(0,1-shaped*.83)**1.22
            base=max(base,peak)
        # Long rock gutters/headwall ribs and high frequency granular erosion.
        ridge=(1-abs(2*noise(x*9+y*2,y*7-x*1.5,seed)-1))**2
        fine=noise(x*21,y*22,seed+1)*.60+noise(x*43,y*42,seed+2)*.40
        fault=.035*sin(x*24+y*13+noise(x*3,y*3,seed+4)*5)
        envelope=max(0,min(1,(1-abs(x))/.13,(1-abs(y))/.16))
        return max(0,(base*(.84+.16*ridge)+base*.08*(fine-.45)+base*fault)*envelope)
    n=detail;v=[]
    for j in range(n):
        for i in range(n):
            x=i/(n-1)*2-1;y=j/(n-1)*2-1;v.append((x,y,height(x,y)))
    fs=[];mats=[]
    for j in range(n-1):
        for i in range(n-1):
            a=j*n+i;b=a+1;c=a+n;d=c+1
            faces=[(a,b,d),(a,d,c)] if (i+j)%2 else [(a,b,c),(b,d,c)]
            for q in faces:
                p=[v[k] for k in q]
                x=sum(z[0] for z in p)/3;y=sum(z[1] for z in p)/3;h=sum(z[2] for z in p)/3
                dz=max(z[2] for z in p)-min(z[2] for z in p)
                slope=dz/(2/(n-1))
                cutoff=.078+.115*noise(x*4,y*4,seed+7)+.06*min(slope,1.7)
                # Snow nests in sheltered gullies; exposed rock spines break
                # the white sheet naturally and keep a readable ridge.
                snow=h>cutoff or h>.56
                exposed=noise(x*13+y*4,y*7,seed+9)>.84 and slope>.76 and h<.70
                mats.append("GlacierSnow" if snow and not exposed else "GlacierMountainBlue" if h>.16 else "GlacierMountainDark")
                fs.append(q)
    m.add(v,fs,"GlacierMountainBlue",True);m.m[:]=mats
    return {"Alpine ridge":m}

def ice_cliff(variant):
    rng=random.Random(626+variant*123);m=Mesh("Deep glacial ice stratum")
    n=17;shape=[rng.uniform(.86,1.15) for _ in range(n)]
    rings=[]
    for j,(z,rx,ry) in enumerate([(-7.1,.62,.45),(-5.9,1.26,.71),(-4.2,1.77,.91),(-2.75,2.11,1.03),(-1.03,2.23,1.17),(-.36,2.34,1.18),(0,2.25,1.15)]):
        row=[]
        for k in range(n):
            a=k*tau/n;r=shape[k]*(1+.05*sin(k*1.7+j*.6))
            row.append((cos(a)*rx*r,sin(a)*ry*r,z+rng.uniform(-.17,.15)*(j!=6)))
        rings.append(row)
    start=len(m.f);m.rows(rings,"GlacierStratifiedIce")
    for i in range(start,len(m.f)-2):
        layer=(i-start)//n
        if layer==0:m.m[i]="GlacierDeepIce"
        elif layer==5:m.m[i]="GlacierSnow"
    m.m[-1]="GlacierSnow"
    # Columnar fractures and overhanging frozen icicles remain part of the
    # closed model. Strong horizontal strata read at middle distance.
    for k in range(5):
        x=(k-2)*.78+rng.uniform(-.15,.15);y=-.52+rng.uniform(-.17,.17);r=rng.uniform(.27,.48);h=rng.uniform(3.3,5.7)
        m.profile((x,y,0),[(-h,.05),(-h*.82,r*.52),(-h*.59,r*.88),(-1.4,r),(-.35,r*.8)],"GlacierStratifiedIce" if k%3 else "GlacierDeepIce",6,rng.uniform(0,pi),ridge=.13)
    for j in range(2):
        z=-.71-j*.87
        pts=[(x,-.97-.05*sin(x*2+j),z+.08*sin(x*2.3+j)) for x in [-1.84,-1.34,-.71,0,.68,1.31,1.82]]
        m.tube(pts,.025,"GlacierFrostEdge",5)
    for k in range(7):
        x=(k-3)*.55+rng.uniform(-.17,.17);y=-1.10+rng.uniform(-.075,.12);h=rng.uniform(.65,2.35)
        m.profile((x,y,0),[(-.3-h,.014),(-.3-h*.72,.075),(-.6,.13),(-.24,.17)],"GlacierFrostEdge" if k%2 else "GlacierStratifiedIce",5,rng.uniform(0,pi),ell=(1,.86))
    # Heavy compacted snow piles along the top—not white triangular cards.
    for k in range(5):
        x=(k-2)*.73;y=-.83+.092*cos(k*2.1)
        m.profile((x,y,0),[(-.27,.33),(-.18,.43),(-.045,.46),(.02,.32)],"GlacierSnow",9,pi/9,ell=(1,.62),ridge=.10,smooth=True)
    if variant==1:
        # Frozen mineral fracture exposed on the other side of the floe.
        for k in range(3):
            x=(k-1)*.93
            m.profile((x,.67,0),[(-4.8+k*.2,.10),(-3.5,.27),(-1.6,.31),(-.4,.43)],"GlacierFrostEdge",6,pi/6+k*.4,ridge=.10)
    return {"Ice wall and snow":m}

def stone_courses(dest,z0,z1,w,d,rng):
    rows=max(1,round((z1-z0)/.48))
    for j in range(rows):
        step=(z1-z0)/rows;z=z0+step*(j+.5);count=5 if j%2==0 else 6
        for sy in (-1,1):
            for k in range(count):
                x=-w*.5+(k+.5)*w/count
                ashlar_block(dest,(x,sy*d*.42,z),(w/count-.024,.29,step-.035),rng.choice(STONE),.042,0,rng)
        for sx in (-1,1):ashlar_block(dest,(sx*w*.49,0,z),(.27,d*.80,step-.025),rng.choice(STONE),.045,0,rng)

def gateway():
    rng=random.Random(772);g=groups();base,low,mid,top=g.values()
    for z,w,d,h,key in [(.13,5.45,1.67,.26,"GlacierRecess"),(.39,5.30,1.60,.26,"GlacierTrim"),(.68,5.02,1.47,.32,"GlacierMasonry"),(.88,5.13,1.53,.13,"GlacierSnow")]:
        base.block((0,0,z),(w,d,h),key,.055)
    # Solid sealed façade with layered courses and true round celestial door.
    for m,z0,z1,w in [(low,.92,2.74,4.79),(mid,2.74,5.65,4.72),(top,5.65,6.60,4.78)]:
        m.block((0,0,(z0+z1)/2),(w,1.24,z1-z0),"GlacierRecess",.06)
        stone_courses(m,z0,z1,w,1.43,rng)
    for sign in (-1,1):
        x=sign*2.17
        for m,z0,z1 in ((low,.92,2.74),(mid,2.74,5.65),(top,5.65,6.62)):
            m.block((x,0,(z0+z1)*.5),(.64,1.47,z1-z0),"GlacierMasonry",.07)
            for sy in (-1,1):
                m.block((x,sy*.755,(z0+z1)*.5),(.27,.16,z1-z0-.12),"GlacierTrim",.024)
        for z,m in [(1.05,low),(2.58,low),(4.58,mid),(5.57,mid),(6.42,top)]:
            m.block((x,0,z),(.88,1.60,.23),"GlacierTrim",.055)
            m.block((x,0,z+.13),(.91,1.62,.065),"GlacierSnow",.022)
        top.profile((x,0,0),[(6.42,.47),(6.56,.54),(6.75,.47),(6.96,.31),(7.18,.10)],"GlacierMasonry",8,pi/8)
    for a in (pi/2,-pi/2):
        r=.79;cz=3.82
        # Circular disk with bronze rim, compass rays and icy crystal relief.
        disk=[(cos(k*tau/40)*1.43,cz+sin(k*tau/40)*1.43) for k in range(40)]
        panel_prism(mid,a,r+.09,disk,.10,"GlacierRecess")
        for k in range(18):
            p=k*tau/18+.014;q=(k+1)*tau/18-.014
            o=1.75+(.11 if k%6==0 else 0)
            pts=[(cos(p)*1.44,cz+sin(p)*1.44),(cos(p)*o,cz+sin(p)*o),(cos(q)*o,cz+sin(q)*o),(cos(q)*1.44,cz+sin(q)*1.44)]
            panel_prism(mid,a,r+.17,pts,.25,"GlacierTrim" if k%3==0 else "GlacierMasonry")
        mid.circle(radial(r+.22,a,0,cz),1.21,.031,"Bronze",(cos(a),sin(a),0),36)
        mid.circle(radial(r+.24,a,0,cz),1.05,.040,"TempleRuneIce",(cos(a),sin(a),0),36)
        for k in range(8):
            angle=k*pi/4;w=.10 if k%2==0 else .07;length=1.05 if k%2==0 else .72
            pts=[(-cos(angle)*.12,cz-sin(angle)*.12),(cos(angle+pi/2)*w,cz+sin(angle+pi/2)*w),(cos(angle)*length,cz+sin(angle)*length),(cos(angle-pi/2)*w,cz+sin(angle-pi/2)*w)]
            panel_prism(mid,a,r+.28,pts,.032,"GlacierFrostEdge" if k%2==0 else "Bronze")
        mid.gem(radial(r+.28,a,0,cz-.26),.15,.51,"GlacierFrostEdge",pi/4,5)
        # Frozen side lancets and ice vein ridges.
        for s in (-1,1):
            low.gem(radial(r+.10,a,s*1.48,1.12),.18,1.08,"GlacierStratifiedIce",pi/6,6)
            mid.tube([radial(r+.21,a,s*1.85,2.45),radial(r+.19,a,s*1.96,3.57),radial(r+.17,a,s*1.86,4.45)],.031,"TempleRuneIce",5)
            top.gem(radial(r+.07,a,s*.92,5.99),.11,.36,"GlacierFrostEdge",n=5)
        for k in range(7):
            x=-1.92+k*.64;h=rng.uniform(.25,.76)
            top.profile(radial(r+.08,a,x,0),[(5.76-h,.017),(5.76-h*.70,.047),(5.76,.099)],"GlacierFrostEdge",5,pi/5)
    for z,w,d,h,key in [(6.43,5.18,1.54,.24,"GlacierTrim"),(6.62,5.36,1.65,.20,"GlacierMasonry"),(6.81,5.31,1.62,.11,"GlacierSnow")]:
        top.block((0,0,z),(w,d,h),key,.04)
    top.profile((0,0,0),[(6.82,.45),(6.95,.54),(7.08,.38),(7.33,.11)],"GlacierTrim",8)
    top.gem((0,0,7.23),.14,.35,"GlacierFrostEdge",n=5)
    return g

def wing():
    rng=random.Random(911);g=groups();base,low,mid,top=g.values()
    for z,w,d,h,key in [(.15,1.78,1.83,.30,"GlacierRecess"),(.39,1.66,1.72,.18,"GlacierTrim"),(.62,1.51,1.63,.24,"GlacierMasonry")]:
        base.block((0,0,z),(w,d,h),key,.055)
    for m,z0,z1 in [(low,.73,2.14),(mid,2.14,4.15),(top,4.15,4.72)]:
        m.block((0,0,(z0+z1)/2),(1.31,1.44,z1-z0),"GlacierRecess",.055)
        for j in range(3):
            z=z0+(z1-z0)*(j+.5)/3
            for sy in (-1,1):
                m.block((0,sy*.70,z),(1.28,.25,(z1-z0)/3-.035),rng.choice(STONE),.045)
        for sx in (-1,1):
            m.block((sx*.57,0,(z0+z1)/2),(.2,1.49,z1-z0-.08),"GlacierTrim",.03)
    for a in (-pi/2,pi/2):
        arched_panel(mid,a,.86,2.23,.37,1.61,"GlacierRecess")
        facade_arch(mid,a,.91,2.29,.31,1.48,"GlacierFrostEdge",.029)
        mid.gem(radial(.96,a,0,2.47),.12,.63,"TempleRuneIce",n=5)
    for z,w,d,h,key in [(4.53,1.52,1.55,.22,"GlacierTrim"),(4.74,1.73,1.75,.19,"GlacierMasonry"),(4.87,1.80,1.79,.07,"GlacierSnow")]:
        top.block((0,0,z),(w,d,h),key,.04)
    top.gem((0,0,4.90),.24,.63,"GlacierStratifiedIce",n=6)
    return g

def pier():
    rng=random.Random(3141);g=groups();base,low,mid,top=g.values()
    base.profile((0,0,0),[(0,.88),(.11,1.0),(.29,.96),(.44,.82),(.62,.69)],"GlacierRecess",10,pi/10)
    base.profile((0,0,0),[(.45,.81),(.56,.85),(.63,.68)],"GlacierSnow",12,pi/12,ridge=.075)
    for m,z0,z1,r0,r1 in [(low,.62,1.92,.66,.59),(mid,1.92,3.72,.58,.54),(top,3.72,4.58,.54,.72)]:
        m.profile((0,0,0),[(z0,r0),(z0+.14,r0+.04),(z1-.12,r1),(z1,r1+.04)],"GlacierMasonry",10,pi/10,ridge=.07)
        for k in range(6):
            a=k*tau/6;z=(z0+z1)/2
            m.block(radial(min(r0,r1)*.92,a,0,z),(.19,.13,z1-z0-.15),"GlacierTrim",.025,angle=a+pi/2)
            if k%2==0:
                m.tube([radial(r0+.02,a,0,z0+.08),radial((r0+r1)*.50+.03,a,.035,z),radial(r1+.035,a,-.025,z1-.05)],.028,"TempleRuneIce",6)
    for i in range(5):
        a=i*tau/5;h=rng.uniform(.9,2.05)
        low.gem(radial(.69,a,0,.33),.16,h,"GlacierStratifiedIce",a,n=5)
    top.profile((0,0,0),[(4.38,.65),(4.56,.81),(4.78,.85),(4.91,.77),(5.0,.76)],"GlacierMasonry",10,pi/10)
    top.profile((0,0,0),[(4.89,.77),(4.99,.82),(5.08,.72)],"GlacierSnow",12,pi/12,ridge=.05)
    for i in range(4):
        a=i*pi/2+.36;h=rng.uniform(.4,.75)
        top.profile(radial(.73,a,0,0),[(4.73-h,.018),(4.73-h*.65,.061),(4.73,.11)],"GlacierFrostEdge",5,a)
    return g

def export(out,report):
    out=Path(out);out.mkdir(parents=True,exist_ok=True);rows=[]
    jobs=[("hero_glacier_gateway",gateway,22000),("hero_glacier_wing",wing,11000),("hero_glacier_pier",pier,12500)]
    jobs += [(f"glacier_ice_cliff_{i+1}",lambda i=i:ice_cliff(i),4500) for i in range(2)]
    jobs += [(f"glacier_massif_{i+1}",lambda i=i:massif(i,65),9000) for i in range(3)]
    jobs += [(f"glacier_massif_low_{i+1}",lambda i=i:massif(i,41),3500) for i in range(3)]
    for name,fn,budget in jobs:
        bpy.ops.wm.read_factory_settings(use_empty=True);mats=make_materials()
        for key,source in [("GlacierMasonry","Sandstone"),("GlacierTrim","StoneLight"),("GlacierRecess","Slate"),("GlacierSnow","IceLight"),("GlacierStratifiedIce","Ice"),("GlacierFrostEdge","Crystal"),("GlacierDeepIce","Slate"),("GlacierMountainBlue","Slate"),("GlacierMountainDark","StoneDark"),("TempleRuneIce","Rune")]:
            mats[key]=mats[source].copy();mats[key].name=key
        gs=fn()
        for mesh in gs.values():mesh.obj(mats)
        before=stats();dest=out/(name+".fbx")
        bpy.ops.export_scene.fbx(filepath=str(dest),object_types={"MESH"},axis_forward="-Z",axis_up="Y",apply_unit_scale=True,add_leaf_bones=False,bake_anim=False)
        bpy.ops.wm.read_factory_settings(use_empty=True);bpy.ops.import_scene.fbx(filepath=str(dest));after=stats()
        if after["degenerate_triangles"] or not after["uv"] or not after["normals_finite"] or after["triangles"]>budget:raise ValueError((name,after,budget))
        assert before["triangles"]==after["triangles"]
        rows.append({"output":dest.name,"groups":list(gs),"triangles":after["triangles"],"uv":after["uv"],"normals_finite":after["normals_finite"],"degenerate_triangles":0,"materials":after["materials"],"roundtrip":"pass"})
        print("GLACIER PRODUCTION PASS",name,after["triangles"],flush=True)
    Path(report).write_text(json.dumps(rows,indent=2)+"\n")
if __name__=="__main__":export(*sys.argv[sys.argv.index("--")+1:])
