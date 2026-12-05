"""Concept-led hero observatory. Original Blender geometry, Unity-only.
Four physically distinct damage groups + a separate animated celestial crown.
The base dimensions are explicitly fitted to the existing gameplay envelope.
"""
from pathlib import Path
import sys,random,math,json,bpy
sys.path.insert(0,str(Path(__file__).parent))
sys.path.insert(0,str(Path(__file__).parent.parent/"art_pipeline"))
from models import Mesh,make_materials,radial,panel_prism,arched_panel,facade_arch,stone_arch,lantern,rosette
from convert_models import stats
from math import pi,cos,sin,tau,sqrt
NAMES=("RuinBase","DamageLower","DamageMiddle","DamageTop")
ASH=["CitadelAshlar"]*5+["CitadelTrim","CitadelRecess"]
ROT=pi/4
def rotate(x,y):return x*cos(ROT)-y*sin(ROT),x*sin(ROT)+y*cos(ROT)
def polygon(r,t,z):
    return [(*rotate(x,y),z) for x,y in [(r,-t),(r,t),(t,r),(-t,r),(-r,t),(-r,-t),(-t,-r),(t,-r)]]
def band(m,levels,mat):
    m.rows([polygon(r,t,z) for z,r,t in levels],mat)
def star(m,a,r,z,s):
    # Eight-pointed compass with fine smaller intermediate rays, a raised
    # design engraved in bronze instead of an arbitrary decal.
    m.circle(radial(r,a,0,z),s,.031,"Bronze",(cos(a),sin(a),0),28)
    m.circle(radial(r+.006,a,0,z),s*.81,.018,"Patina",(cos(a),sin(a),0),24)
    pts=[radial(r+.02,a,cos(i*pi/8)*s*(1.0 if i%2==0 else .35),z+sin(i*pi/8)*s*(1.0 if i%2==0 else .35)) for i in range(16)]
    m.tube(pts,.026,"Bronze",5,True)
    # Solid gold triangular facets on the cardinal compass needles.
    for j in range(4):
        b=j*pi*.5
        pts=[(cos(b)*s*.85,z+sin(b)*s*.85),(cos(b+pi/2)*s*.10,z+sin(b+pi/2)*s*.10),(cos(b)*s*.22,z+sin(b)*s*.22),(cos(b-pi/2)*s*.10,z+sin(b-pi/2)*s*.10)]
        panel_prism(m,a,r+.052,pts,.035,"Bronze")
    m.circle(radial(r+.04,a,0,z),s*.19,.021,"Bronze",(cos(a),sin(a),0),16)
    m.gem(radial(r+.065,a,0,z-.12),.10,.24,"Rune",pi/4,4)
def arch(m,a,r,z,w,h,thick):
    top=z+h-w
    for i in range(13):
        lo=i*pi/13+.010;hi=(i+1)*pi/13-.010
        rw=w+thick+(.07 if i==6 else 0)
        pts=[(cos(lo)*w,top+sin(lo)*w),(cos(lo)*rw,top+sin(lo)*rw),(cos(hi)*rw,top+sin(hi)*rw),(cos(hi)*w,top+sin(hi)*w)]
        panel_prism(m,a,r,pts,.18,"CitadelTrim" if i%4==0 or i==6 else "CitadelAshlar")
    for side in (-1,1):
        for j in range(5):
            rise=(top-z)/5
            m.block(radial(r-.09,a,side*(w+thick*.5),z+rise*(j+.5)),(thick,.25,rise-.019),"CitadelTrim" if j in (0,4) else "CitadelAshlar",.045,angle=a+pi/2)
def ashlar_block(m,c,size,material,bevel,angle,rng):
    # Two chamfered rings with a softly irregular top: 28 triangles per
    # stone instead of the 60+ of a fully bevelled moulding. Use the more
    # costly four-ring moulding only for the hero trim.
    x,y,z=c;w,d,h=(v*.5 for v in size);e=min(bevel,w*.32,d*.35)
    pts=[(-w+e,-d),(w-e,-d),(w,-d+e),(w,d-e),(w-e,d),(-w+e,d),(-w,d-e),(-w,-d+e)]
    rings=[]
    for k in (-1,1):
        rings.append([(x+u*cos(angle)-v*sin(angle),y+u*sin(angle)+v*cos(angle),z+h*k+rng.uniform(-.011,.011)) for u,v in pts])
    m.rows(rings,material)
def observatory():
    rng=random.Random(3804)
    gs={n:Mesh(n) for n in NAMES};base,low,mid,top=(gs[n] for n in NAMES)
    # Substantial layered foundation. The core behind the stone blocks keeps
    # all of the closed portal's surfaces solid in the existing collider.
    band(base,[(0,2.40,1.75),(.13,2.65,1.82),(.31,2.65,1.82),(.42,2.49,1.77),(.63,2.49,1.77),(.77,2.38,1.69)],"CitadelRecess")
    band(base,[(.35,2.62,1.80),(.42,2.62,1.80),(.45,2.49,1.77)],"CitadelTrim")
    for n,m,z0,z1 in [(0,low,.72,2.85),(1,mid,2.85,5.85),(2,top,5.85,6.75)]:
        band(m,[(z0,2.20,1.68),(z1,2.20,1.68)],"CitadelRecess")
    # Ashlar courses on the four broad faces and short chamfered corners.
    for j in range(11):
        z=.78+j*.54;g=low if z<2.85 else mid if z<5.85 else top
        for side in range(4):
            a=ROT+side*pi/2
            count=4 if j%2==0 else 5
            widths=[rng.uniform(.88,1.12) for i in range(count)]
            total=sum(widths);widths=[w/total*3.42 for w in widths];t=-1.71
            for k,w in enumerate(widths):
                # A large, deliberate architectural stone course.
                ashlar_block(g,radial(2.26+rng.uniform(-.014,.025),a,t+w*.5,z+.255),(w-.025,.31,.505-rng.uniform(0,.045)),rng.choice(ASH),rng.uniform(.037,.064),a+pi/2,rng)
                t+=w
            # Corner facets are masonry, not empty space or a thin fake facade.
            ca=a+pi/4
            for k in range(2):
                ashlar_block(g,radial(2.73,ca,(k-.5)*.38,z+.25),(.35,.27,.49),rng.choice(ASH),.047,ca+pi/2,rng)
    # Full-height engaged pilasters at the corners, with separate damage stages.
    for i in range(4):
        a=ROT+pi/4+i*pi/2
        x,y,_=radial(2.70,a,0,0)
        base.profile((x,y,0),[(.13,.32),(.25,.43),(.43,.43),(.62,.35),(.82,.29)],"CitadelTrim",8,a)
        low.profile((x,y,0),[(.75,.30),(1.02,.37),(1.14,.31),(2.75,.28),(2.88,.31)],"CitadelAshlar",8,a)
        mid.profile((x,y,0),[(2.82,.31),(3.0,.27),(5.32,.27),(5.49,.40),(5.66,.40),(5.82,.32)],"CitadelTrim",8,a)
        top.profile((x,y,0),[(5.78,.33),(6.05,.47),(6.18,.47),(6.31,.39),(6.51,.38)],"CitadelTrim",8,a)
        # Thin inlaid bronze bands and sculpted long runic plaques.
        for z,r in [(1.05,.36),(2.73,.31),(5.41,.38),(6.12,.47)]:
            group=low if z<2.85 else mid if z<5.85 else top
            group.profile((x,y,0),[(z,r+.01),(z+.045,r+.013)],"Bronze",8,a)
        mid.block(radial(2.89,a,0,4.18),(.28,.09,1.43),"DarkTeal",.025,angle=a+pi/2)
        mid.tube([radial(2.945,a,0,3.47),radial(2.945,a,.11,4.0),radial(2.945,a,0,4.79),radial(2.945,a,-.11,4.0),radial(2.945,a,0,3.47)],.022,"Bronze",5)
    # Four true sealed ritual doors. Their tall relief dominates the broad faces.
    # Large working field of bronze and dark patina reproduces the concept's
    # central compass panel, not merely a small generic circle.
    z=.89;w=1.36;h=4.65
    for side in range(4):
        a=ROT+side*pi/2;r=2.43
        arched_panel(mid,a,r+.06,z,w,h,"ObservatoryPanel")
        arch(mid,a,r+.24,z,w,h,.245)
        facade_arch(mid,a,r+.287,z+.10,w-.10,h-.20,"Bronze",.040)
        facade_arch(mid,a,r+.295,z+.24,w-.26,h-.45,"Patina",.025)
        mid.block(radial(r+.19,a,0,2.45),(.055,.05,3.0),"Bronze",.012,angle=a+pi/2)
        star(mid,a,r+.30,3.23,.99)
        # Lower crescent medallions + subtle gold leaf scrolls.
        for sign in (-1,1):
            mid.circle(radial(r+.285,a,sign*.53,1.63),.24,.023,"Bronze",(cos(a),sin(a),0),20)
            pts=[radial(r+.29,a,sign*(.41+.25*sin(j*pi/14)),1.05+j*.047) for j in range(15)]
            mid.tube(pts,.022,"Patina",5)
            mid.gem(radial(r+.32,a,sign*.92,4.34),.067,.16,"Rune",n=4)
            # Lancet sconces, visible emissive amber but real bronze cages.
            lantern(mid,a+sign*.51,2.88,3.43)
        # Crescent and branching celestial engraving in the aged copper panel.
        for sign in (-1,1):
            points=[radial(r+.305,a,sign*(.35+.26*cos(k*pi/16)),1.64+.27*sin(k*pi/16)) for k in range(17)]
            mid.tube(points,.025,"Bronze",6)
        mid.gem(radial(r+.35,a,0,5.69),.16,.37,"AstralCrystal",n=4)
        low.block(radial(2.48,a,0,.85),(2.85,.23,.23),"CitadelTrim",.055,angle=a+pi/2)
    # Detailed entablature: broad overhang, carved corbels and metal bands.
    band(top,[(6.35,2.37,1.72),(6.47,2.57,1.78),(6.62,2.62,1.82),(6.75,2.62,1.82),(6.89,2.49,1.75),(7.04,2.39,1.72)],"CitadelTrim")
    band(top,[(6.71,2.61,1.81),(6.76,2.62,1.82),(6.81,2.55,1.78)],"Bronze")
    for side in range(4):
        a=ROT+side*pi/2
        for j in range(4):
            t=(j-1.5)*.83
            top.block(radial(2.43,a,t,6.22),(.39,.51,.34),"CitadelAshlar",.045,angle=a+pi/2)
        # Low roof crenels and central sculpted console.
        for j in (-1,0,1):
            top.block(radial(2.28,a,j*1.08,7.18),(.54,.42,.35),"CitadelAshlar",.048,angle=a+pi/2)
            top.block(radial(2.28,a,j*1.08,7.39),(.59,.47,.14),"CitadelTrim",.031,angle=a+pi/2)
        top.gem(radial(2.47,a,0,6.55),.12,.30,"Patina",n=4)
    for i in range(4):
        a=ROT+pi/4+i*pi/2;x,y,_=radial(2.38,a,0,0)
        top.profile((x,y,0),[(6.90,.30),(7.05,.39),(7.34,.32),(7.50,.38),(7.65,.25),(7.84,.18)],"CitadelTrim",8,a)
        top.profile((x,y,0),[(7.82,.20),(7.96,.22),(8.15,.05)],"Bronze",8,a)
    top.profile((0,0,0),[(7.01,1.10),(7.19,1.50),(7.38,1.36),(7.58,1.09)],"Patina",24)
    top.profile((0,0,0),[(7.54,1.09),(7.62,.97),(7.75,.86)],"Bronze",24)
    return gs
def orrery_band(m,c,r,w,h,normal,material):
    from mathutils import Vector
    p=Vector(c);n=Vector(normal).normalized()
    ref=Vector((0,0,1)) if abs(n.z)<.90 else Vector((0,1,0))
    u=n.cross(ref).normalized();v=n.cross(u).normalized();N=48
    verts=[]
    for i in range(N):
        a=tau*i/N;d=u*cos(a)+v*sin(a)
        for rw,dz in ((r-w*.5,-h*.5),(r+w*.5,-h*.5),(r+w*.5,h*.5),(r-w*.5,h*.5)):
            verts.append(tuple(p+d*rw+n*dz))
    faces=[]
    for i in range(N):
        for k in range(4):faces.append((i*4+k,((i+1)%N)*4+k,((i+1)%N)*4+(k+1)%4,i*4+(k+1)%4))
    m.add(verts,faces,material)
    # Double gold rim and discrete rivets add real thickness and mechanical craft.
    for rr in (r-w*.48,r+w*.48):
        m.circle(c,rr,.023,"Bronze",normal,N)
    for i in range(12):
        a=i*tau/12;d=u*cos(a)+v*sin(a);q=p+d*r+n*h*.56
        m.sphere(tuple(q),(.043,.043,.043),"Bronze",7,4)
def crown():
    m=Mesh("Astral crown")
    m.profile((0,0,0),[(0,.70),(.16,.98),(.31,.91),(.39,.61),(.53,.54)],"Patina",16)
    c=(0,0,1.91)
    # Three rings at intentional angles: an astronomical instrument, not
    # intersecting flat decorations. Crystal has its own material and remains visible.
    for r,w,normal,material in [(1.83,.205,(0,1,.13),"Bronze"),(1.69,.185,(.65,.24,.65),"Patina"),(1.57,.16,(.94,0,.34),"Bronze")]:
        orrery_band(m,c,r,w,.095,normal,material)
    for i in range(12):
        a=i*tau/12
        m.gem((cos(a)*1.82,0,1.86+sin(a)*1.82),.068,.14,"Bronze",n=4)
    m.gem((0,0,.80),.53,2.17,"AstralCrystal",pi/6,6)
    m.circle((0,0,1.87),.56,.027,"Bronze",(0,0,1),28)
    m.tube([(0,0,3.76),(0,0,4.05)],.032,"Bronze",6)
    # Pointed star cap, aligned with the crystal axis.
    m.gem((0,0,4.02),.14,.37,"Bronze",n=4)
    return {"AstralCrown":m}
def export(out,report):
    out=Path(out);out.mkdir(parents=True,exist_ok=True);rows=[]
    for name,fn,budget in [("hero_observatory",observatory,34000),("hero_orrery",crown,12000)]:
        bpy.ops.wm.read_factory_settings(use_empty=True)
        mats=make_materials()
        for key,src in [("CitadelAshlar","Sandstone"),("CitadelTrim","StoneLight"),("CitadelRecess","StoneDark"),("ObservatoryPanel","Bronze"),("AstralCrystal","Crystal")]:
            mats[key]=mats[src].copy();mats[key].name=key
        groups=fn()
        for mesh in groups.values():mesh.obj(mats)
        before=stats();dest=out/(name+".fbx")
        bpy.ops.export_scene.fbx(filepath=str(dest),object_types={"MESH"},axis_forward="-Z",axis_up="Y",apply_unit_scale=True,add_leaf_bones=False,bake_anim=False)
        bpy.ops.wm.read_factory_settings(use_empty=True);bpy.ops.import_scene.fbx(filepath=str(dest))
        after=stats()
        if after["degenerate_triangles"] or not after["uv"] or not after["normals_finite"]:raise ValueError((name,after))
        if after["triangles"]>budget:raise ValueError(("budget",name,after["triangles"],budget))
        assert before["triangles"]==after["triangles"]
        rows.append({"output":dest.name,"groups":list(groups),"triangles":after["triangles"],"uv":after["uv"],"normals_finite":after["normals_finite"],"degenerate_triangles":0,"materials":after["materials"],"roundtrip":"pass"})
        print("HERO PASS",name,after["triangles"],flush=True)
    Path(report).write_text(json.dumps(rows,indent=2)+"\n")
if __name__=="__main__":export(*sys.argv[sys.argv.index("--")+1:])
