"""Original suspended limestone ruins, carved open arches and actual billowing
cloud volumes. All geometry is Blender-authored and verified by FBX roundtrip."""
from pathlib import Path
import sys,math,random,json,bpy
from math import pi,tau,sin,cos
sys.path.insert(0,str(Path(__file__).parent))
from glacier_production import Mesh,make_materials,groups,radial,ashlar_block,stats
from adapt_environment_library import simplify,clean,uv_world
STONE="SkyMasonry";TRIM="SkyCarvedStone";DARK="SkyCliffDeep";ROCK="SkyCliff";GOLD="SkyBronze";MOSS="SkyMoss";ROOT="SkyRoot";RUNE="SkyRune"

def vine(m,pts,seed,thickness=.045):
    rng=random.Random(seed);m.tube(pts,thickness,ROOT,6)
    for j,p in enumerate(pts[:-1]):
        # Small succulent ivy leaves as real folded triangles. No billboard texture.
        x,y,z=p;sign=-1 if j%2 else 1;s=rng.uniform(.075,.13)
        vs=[(x,y,z),(x+sign*s*1.6,y-.025,z+s*.75),(x+sign*s*2.2,y-.04,z),(x+sign*s*1.3,y-.022,z-s*.75),(x+sign*s,y-.04,z)]
        m.add(vs,[(0,1,4),(1,2,4),(2,3,4),(3,0,4)],MOSS,True)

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
    rng=random.Random(912+variant*273);m=Mesh("Limestone strata and hanging roots")
    n=21;profiles=[rng.uniform(.84,1.17) for i in range(n)]
    layers=[(-8.7,.93 if variant==0 else .43,.55),(-7.1,1.61 if variant==0 else 1.07,.76),(-5.5,1.93 if variant==0 else 1.63,.94),(-3.7,2.16,1.16),(-2.04,2.43,1.25),(-1.04,2.62,1.31),(-.42,2.67,1.28),(0,2.60,1.22)]
    rings=[]
    for j,(z,rx,ry) in enumerate(layers):
        rings.append([(cos(k*tau/n)*rx*profiles[k]*(1+.04*sin(j+k)),sin(k*tau/n)*ry*profiles[k],z+rng.uniform(-.15,.14)*(j!=len(layers)-1)) for k in range(n)])
    st=len(m.f);m.rows(rings,ROCK)
    for j in range(st,len(m.f)-2):
        layer=(j-st)//n
        if layer==0 or layer==2 and j%3==0:m.m[j]=DARK
        elif layer==5 and j%4!=0:m.m[j]=STONE
        elif (j-st)%n%9==3:m.m[j]=TRIM
    m.m[-1]=STONE
    # Plate-like geological protrusions; each closes in an irregular cap.
    for k in range(6):
        x=(k-2.5)*.75+rng.uniform(-.12,.10);y=-.97+rng.uniform(-.12,.08);h=rng.uniform(3.1,6)
        data=[(-h,.11),(-h*.68,.30),(-h*.36,.42),(-.52,.50),(-.21,.34)]
        m.profile((x,y,0),data,ROCK if k%3 else DARK,6,pi/6+k*.35,ridge=.13,ell=(1,.83))
    # Fine weathered seams and moss ledges below actual walking lip.
    for j in range(3):
        z=-.62-j*1.35
        m.tube([(x,-1.27+.10*cos(x*2.3),z+.10*sin(x*2+j)) for x in (-2.08,-1.5,-.78,0,.72,1.48,2.06)],.025,DARK,5)
    for k in range(4):
        x=(k-1.5)*1.15;y=-1.26;h=rng.uniform(1.7,4.3)
        pts=[(x+.11*sin(j*.91+k),y+.04*j,-.18-j*h/8) for j in range(9)]
        vine(m,pts,variant*71+k,.044)
    for k in range(4):
        x=(k-1.5)*1.03+rng.uniform(-.18,.18);r=rng.uniform(.22,.42);z=rng.uniform(-.18,-.045)
        m.profile((x,-1.15,z),[(-.42,r*.43),(-.22,r),(-.08,r*.90),(.004,r*.63)],MOSS,9,pi/9,ridge=.16,ell=(1,.48),smooth=True)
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

def scenic(variant):
    rng=random.Random(881+variant);m=Mesh("Entire layered floating island")
    n=24;shape=[rng.uniform(.86,1.18) for _ in range(n)]
    rings=[]
    for j,(z,rx,ry) in enumerate([(-11,.44,.34),(-8.8,1.65,1.37),(-6.3,3.0,2.2),(-4.1,4.4,3.2),(-2,5.65,3.77),(-.45,6.0,4.0),(0,5.8,3.8)]):
        rings.append([(cos(k*tau/n)*rx*shape[k],sin(k*tau/n)*ry*shape[k],z+.18*sin(k*2.1+j)*(j!=6)) for k in range(n)])
    m.rows(rings,ROCK)
    for j in range((len(rings)-1)*n):
        if j//n==0 or j%7==0:m.m[j]=DARK
    m.m[-1]=MOSS
    # Irregular breakwater pillars and horizontal strata.
    for k in range(8):
        a=k*tau/8;rr=5.1+rng.uniform(-.17,.19);h=rng.uniform(3.9,7.4)
        m.profile((cos(a)*rr,sin(a)*rr*.70,0),[(-h,.19),(-h*.64,.42),(-h*.31,.63),(-.35,.75),(-.12,.54)],ROCK,6,a,ridge=.12)
    for k in range(7):
        a=k*tau/7;pt=(cos(a)*5.5,sin(a)*3.5,0)
        vine(m,[(pt[0]+.10*sin(j),pt[1]+.04*cos(j),-.10-j*.39) for j in range(6)],441+k,.064)
    # Actual raised terraces and stairway in the distant ruin silhouette.
    m.block((0,.40,.25),(8.5,4.3,.50),STONE,.10)
    for j in range(5):
        m.block((0,-3.32+j*.52,.09+j*.14),(3.15,.62,.18),TRIM,.038)
    m.block((0,.58,.80),(6.2,3.1,.62),TRIM,.08)
    for side in (-1,1):
        x=side*2.40
        for z,r,h,mat in [(1.18,.72,.31,DARK),(1.45,.61,.24,TRIM),(2.69,.47,2.25,STONE),(3.92,.68,.26,TRIM)]:
            m.profile((x,.64,0),[(z-h*.5,r*.97),(z+h*.5,r)],mat,8,pi/8)
    if variant==0:
        for j in range(11):
            a=(j+.05)*pi/11;b=(j+.95)*pi/11
            def q(r,t,y):return (cos(t)*r,y+.64,4.04+sin(t)*r)
            m.rows([[q(2.01,a,-.38),q(2.01,b,-.38),q(2.64,b,-.38),q(2.64,a,-.38)],
                    [q(2.01,a,.38),q(2.01,b,.38),q(2.64,b,.38),q(2.64,a,.38)]],STONE if j%4 else TRIM)
        banner(m,(-.99,.14,5.25),.65,1.28,391)
        m.gem((0,.64,4.52),.23,.81,RUNE,n=5)
        m.circle((0,.64,4.96),.72,.045,GOLD,normal=(0,1,0),n=24)
    else:
        for x in (-2.4,2.4):
            m.block((x,.64,4.31),(1.15,1.25,.53),TRIM,.055)
        for j in range(4):
            x=-2.4+j*1.38;z=1.38;jitter=rng.uniform(.25,1.1)
            m.block((x,1.65,z+jitter*.5),(1.25,.72,jitter),STONE,.085)
        m.block((-.97,.62,1.47),(1.17,1.14,.36),TRIM,.055)
        m.gem((-.97,.62,1.67),.21,.69,RUNE,n=5)
    return {m.name:m}

def cloud(seed):
    rng=random.Random(seed)
    data=bpy.data.metaballs.new("Cumulus volume");data.resolution=.15;data.render_resolution=.13;data.threshold=.82
    ob=bpy.data.objects.new("Cumulus bank",data);bpy.context.collection.objects.link(ob)
    # Interpenetrating ellipsoid fields produce genuine seamless billows.
    for j in range(19):
        el=data.elements.new(type="ELLIPSOID")
        x=(j%6-2.5)*1.62+rng.uniform(-.51,.44);y=(j//6-1.1)*1.53+rng.uniform(-.51,.44)
        el.co=(x,y,rng.uniform(-.23,.57));el.radius=rng.uniform(1.52,2.05)
        el.size_x=rng.uniform(.82,1.22);el.size_y=rng.uniform(.80,1.12);el.size_z=rng.uniform(.64,1.0);el.stiffness=2.0
    # Taller puffs on the sunlit side, low rolled edges.
    for j in range(6):
        el=data.elements.new(type="ELLIPSOID");el.co=((j-2.5)*1.4+rng.uniform(-.3,.30),rng.uniform(-1.2,1.0),rng.uniform(.65,1.38))
        el.radius=rng.uniform(1.23,1.68);el.size_x=1;el.size_y=.91;el.size_z=rng.uniform(.91,1.17);el.stiffness=2
    # Smaller attached lobes break the homogeneous silhouette and give
    # billows at several radii. They are volumetric unions, not flat sprites.
    for j in range(17):
        el=data.elements.new(type="ELLIPSOID");el.co=((j%6-2.5)*1.50+rng.uniform(-.47,.47),rng.uniform(-1.85,1.85),rng.uniform(.58,1.65))
        el.radius=rng.uniform(.72,1.08);el.size_x=rng.uniform(.78,1.08);el.size_y=rng.uniform(.80,1.13);el.size_z=rng.uniform(.86,1.19);el.stiffness=1.8
    bpy.ops.object.select_all(action="DESELECT");ob.select_set(True);bpy.context.view_layer.objects.active=ob;bpy.ops.object.convert(target="MESH")
    ob=bpy.context.object;simplify(ob,3000);clean(ob)
    for p in ob.data.polygons:p.use_smooth=True
    uv_world(ob)
    mats=make_materials();m=mats["IceLight"].copy();m.name="SkyCloudNear";ob.data.materials.append(m)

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
    jobs=[("hero_sky_pier",pier,8500,True),("hero_sky_relic",relic,3500,True),("sky_carved_vault",vault,6000,False)]
    jobs += [(f"sky_limestone_cliff_{i+1}",lambda i=i:cliff(i),3500,False) for i in range(2)]
    jobs += [(f"sky_scenic_island_{i+1}",lambda i=i:scenic(i),9000,False) for i in range(2)]
    for name,fn,budget,staged in jobs:
        fresh();mats=make_materials()
        for key,src in [(STONE,"Sandstone"),(TRIM,"StoneLight"),(DARK,"Slate"),(ROCK,"Sandstone"),(GOLD,"Bronze"),(MOSS,"Moss"),(ROOT,"Wood"),(RUNE,"Rune"),("SkyBanner","Cloth"),("AstralCrystal","Crystal")]:
            mats[key]=mats[src].copy();mats[key].name=key
        for m in fn().values():m.obj(mats)
        finish(name,budget,staged)
    for i in range(4):
        fresh();cloud(2001+i*72);finish(f"sky_cloud_bank_{i+1}",3400)
    Path(report).write_text(json.dumps(rows,indent=2)+"\n")
if __name__=="__main__":export(*sys.argv[sys.argv.index("--")+1:])
