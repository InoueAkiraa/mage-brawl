"""Original ancient oak/ruins, plus faithful lower-cost derivatives of the
audited Poly Haven forest trees. All output is FBX, round-trip validated."""
from pathlib import Path
import sys,math,random,json,bpy,bmesh
from math import pi,tau,sin,cos,sqrt
from mathutils import Vector,Matrix
sys.path.insert(0,str(Path(__file__).parent))
from glacier_production import Mesh,make_materials,groups,radial,ashlar_block,stats
from adapt_environment_library import simplify,clean
BARK="ForestBark";DARK="ForestBarkDark";MOSS="ForestBarkMoss"
STONE="ForestMasonry";TRIM="ForestCarvedStone";RECESS="ForestRuinRecess";GOLD="ForestBronze"
LEAVES=("ForestLeafDeep","ForestLeafGold","ForestLeafSun")

def sweep(m,points,radii,mat,seed,sides=14,samples=3):
    """Tapered, curved organic branches with continuous parallel-transport
    frames, twisting radial flutes and actual smooth wood surface."""
    rng=random.Random(seed);ps=[Vector(p) for p in points];curve=[]
    for j in range(len(ps)-1):
        a=ps[max(0,j-1)];b=ps[j];c=ps[j+1];d=ps[min(len(ps)-1,j+2)]
        for k in range(samples):
            t=k/samples
            p=.5*((2*b)+(-a+c)*t+(2*a-5*b+4*c-d)*t*t+(-a+3*b-3*c+d)*t*t*t)
            curve.append((p,radii[j]*(1-t)+radii[j+1]*t))
    curve.append((ps[-1],radii[-1]))
    phase=rng.uniform(0,tau);last=None;rings=[]
    for j,(p,r) in enumerate(curve):
        t=(curve[min(j+1,len(curve)-1)][0]-curve[max(j-1,0)][0]).normalized()
        u=(Vector((1,0,0)) if abs(t.x)<.86 else Vector((0,1,0))) if last is None else last
        u=(u-t*t.dot(u)).normalized()
        if u.length<.1:u=t.cross(Vector((0,0,1))).normalized()
        v=t.cross(u).normalized();last=u
        ring=[]
        for k in range(sides):
            a=tau*k/sides
            ridge=1+.11*sin(a*6+j*.18+phase)+.06*sin(a*3-j*.18)+.035*cos(a*9+j*.51)
            ring.append(tuple(p+r*ridge*(u*cos(a)+v*sin(a))))
        rings.append(ring)
    if m is None:return rings
    start=len(m.f);m.rows(rings,mat,smooth=True)
    if mat==BARK and seed%3==0:
        for f in range(start,len(m.f)-2):
            j=(f-start)//sides;k=(f-start)%sides
            if (k+j//4)%sides in (1,2) and j<6:m.m[f]=MOSS
            elif (k*3+j//4)%11==0:m.m[f]=DARK

class BarkMesh(Mesh):
    """Cylindrical UVs follow the actual curved sweep, so bark grain flows
    around roots and elbows instead of projecting as disconnected squares."""
    def __init__(self,name):
        super().__init__(name);self.bark_uv={}
    def rows(self,rings,mat,caps=True,smooth=False,repeats=None,offset=None):
        first_v=len(self.v);first_f=len(self.f);n=len(rings[0])
        super().rows(rings,mat,caps,smooth)
        if mat not in (BARK,DARK,MOSS):return
        centers=[sum((Vector(p) for p in ring),Vector())/n for ring in rings]
        radius=sum((Vector(p)-centers[0]).length for p in rings[0])/n
        repeat=max(1,round(tau*radius*.62)) if repeats is None else repeats
        distance=[centers[0].z*.65 if offset is None else offset]
        for j in range(1,len(rings)):distance.append(distance[-1]+(centers[j]-centers[j-1]).length*.65)
        for j in range(len(rings)-1):
            for k in range(n):
                face=first_f+j*n+k
                for row,col,u in ((j,k,k),(j,(k+1)%n,k+1),(j+1,(k+1)%n,k+1),(j+1,k,k)):
                    self.bark_uv[(face,first_v+row*n+col)]=(u/n*repeat,distance[row])
    def obj(self,materials):
        ob=super().obj(materials);uv=ob.data.uv_layers.active
        for face in ob.data.polygons:
            for li in face.loop_indices:
                q=self.bark_uv.get((face.index,ob.data.loops[li].vertex_index))
                if q is not None:uv.data[li].uv=q
        return ob

class LeafMesh(Mesh):
    def __init__(self,name):super().__init__(name);self.leaf_uv={}
    def leaf(self,center,axis,width,length,mat,rng):
        c=Vector(center);a=Vector(axis).normalized()
        b=a.cross(Vector((.15,.21,1))).normalized()
        if b.length<.05:b=a.cross(Vector((1,0,0))).normalized()
        n=a.cross(b).normalized()
        # Folded broadleaf: six-point silhouette around a raised central rib.
        ps=[c-a*length*.50,c-a*length*.20+b*width*.46,c+a*length*.18+b*width*.50,c+a*length*.50,c+a*length*.18-b*width*.50,c-a*length*.20-b*width*.46,c+n*width*.15]
        uv=[(.5,0),(.96,.30),(1,.68),(.5,1),(0,.68),(.04,.30),(.5,.49)]
        start=len(self.v)
        self.add([tuple(p) for p in ps],[(k,(k+1)%6,6) for k in range(6)],mat,True)
        self.leaf_uv.update({start+k:q for k,q in enumerate(uv)})
    def obj(self,materials):
        ob=super().obj(materials)
        uv=ob.data.uv_layers.active
        for face in ob.data.polygons:
            for li in face.loop_indices:uv.data[li].uv=self.leaf_uv[ob.data.loops[li].vertex_index]
        return ob

def tree():
    rng=random.Random(8181);g={n:BarkMesh(n) for n in groups()};base,low,mid,top=g.values()
    # Basal roots emerge at ground, then settle to low, navigable tips. The
    # canonical local physical trunk remains the gameplay cover.
    # One sweep, shared cross sections at the cuts. All four damage
    # pieces meet without discontinuous rings or horizontal exterior gaps.
    trunk=[(0,0,0),(0,.06,.36),(.04,.09,.76),(-.21,.20,2.2),(-.83,.30,4.4),(-1.38,.38,6.8),(-2.16,.17,9.6),(-2.78,.37,12.5),(-3.11,.76,15.0),(-3.63,1.0,18),(-3.25,1.4,20.6),(-3.0,1.9,22.6)]
    rings=sweep(None,trunk,[3.12,2.85,2.57,2.24,1.87,1.47,1.28,1.00,.74,.47,.28,.045],BARK,81,24,4)
    ring_centers=[sum((Vector(p) for p in ring),Vector())/len(ring) for ring in rings]
    distance=[0]
    for j in range(1,len(rings)):distance.append(distance[-1]+(ring_centers[j]-ring_centers[j-1]).length*.65)
    for group,a,b in ((base,0,8),(low,8,20),(mid,20,32),(top,32,len(rings)-1)):
        group.rows(rings[a:b+1],BARK,smooth=True,repeats=10,offset=distance[a])
    # Additional bark buttress lends the centuries-old trunk a twisting,
    # knotted silhouette. It tapers into the main lower trunk.
    sweep(low,[(1.62,-.75,.56),(1.04,-.88,2.6),(-.12,-.70,4.8),(-1.22,-.40,6.0)],[.68,.61,.37,.035],DARK,665,12,4)
    for k in range(10):
        a=k*tau/10+rng.uniform(-.18,.18);d=Vector((cos(a),sin(a),0));s=Vector((-sin(a),cos(a),0));ext=rng.uniform(4.2,5.85)
        pts=[d*1.40+Vector((0,0,2.25)),d*2.45+s*.28+Vector((0,0,1.08)),d*3.45+s*.42+Vector((0,0,.30)),d*ext+Vector((0,0,.08))]
        sweep(low,pts,[.76,.64,.35,.045],BARK,300+k,12,3)
        # Fine secondary root fingers and moss-covered basal seams.
        if k%2==0:
            sweep(base,[d*2.40+s*.28+Vector((0,0,.23)),d*3.35-s*.24+Vector((0,0,.14)),d*(ext-.35)-s*.85+Vector((0,0,.06))],[.29,.20,.025],MOSS,440+k,8,3)
    # Braided woody ridges and branch knots form the sculptural basal trunk.
    for k in range(4):
        angle=k*tau/4+.31;d=Vector((cos(angle),sin(angle),0));side=Vector((-sin(angle),cos(angle),0))
        pts=[d*3.09+Vector((0,0,.12)),d*2.2+side*.42+Vector((-.20,0,1.9)),
             d*1.72+side*.68+Vector((-.72,.1,3.75)),d*1.30+side*.45+Vector((-1.10,.16,5.25))]
        sweep(low,pts,[.53,.65,.39,.035],BARK,609+k,12,4)
        sweep(base,[d*3.04+Vector((0,0,.3)),d*3.75+side*.48+Vector((0,0,.16)),d*5.12+side*.88+Vector((0,0,.055))],[.39,.27,.025],MOSS,640+k,10,3)
    # Crooked elbows continue into real, branching overhead arms. Their
    # horizontal sweep is deliberately asymmetrical, toward the ritual court.
    clusters=[]
    for k in range(9):
        a=k*tau/9+.22+rng.uniform(-.13,.13)
        direction=Vector((cos(a),sin(a),0));side=Vector((-sin(a),cos(a),0))
        length=rng.uniform(7.4,10.2)*(1.12 if direction.x<-.4 else .90)
        h=8.0+rng.uniform(0,5.8);start=Vector((-1.38-(h-6.8)*.30,.36,h))
        p1=start+direction*2.8+Vector((0,0,1.75));p2=start+direction*(length*.61)+side*.7+Vector((0,0,3.4))
        end=start+direction*length+Vector((0,0,rng.uniform(4.0,6.6)))
        sweep(top,[start,p1,p2,end],[rng.uniform(.65,.96),.65,.36,.075],BARK,611+k,14,4)
        for j in range(3):
            turn=a+(-.61+j*.59)+rng.uniform(-.21,.21);out=Vector((cos(turn),sin(turn),0))
            begin=p2.lerp(end,.23+j*.22)
            tip=begin+out*rng.uniform(2.0,4.3)+Vector((0,0,rng.uniform(1.0,3.2)))
            sweep(top,[begin,begin.lerp(tip,.55)+Vector((0,0,.55)),tip],[.29,.18,.027],BARK,871+k*13+j,10,4)
            clusters.append((tip,rng.uniform(1.7,2.7)))
            if j==1:
                twig=tip+side*.68+Vector((0,0,1.1))
                sweep(top,[begin.lerp(tip,.7),tip+side*.36,twig],[.092,.055,.013],DARK,770+k,7,2)
                clusters.append((twig,1.45))
        clusters.append((end,2.5))
    # A monumental low arm extends towards the court and forks overhead.
    # Its silhouette crosses the player view rather than pointing straight up.
    sweep(top,[(-1.05,.28,5.7),(-4.1,.35,7.4),(-7.5,.3,9.9),(-10.9,1.5,12.1),(-12.3,2.6,14.0)],[1.11,.88,.62,.30,.045],BARK,381,18,4)
    for j,(p,q) in enumerate([((-6.2,.2,8.9),(-9.2,-3.5,12.8)),((-8.6,.7,10.8),(-12.7,-.6,14.6)),((-10.0,1.2,11.5),(-12.9,4.2,15.0))]):
        sweep(top,[p,tuple(Vector(p).lerp(Vector(q),.64)+Vector((0,0,.40))),q],[.30,.17,.035],BARK,401+j,11,3)
        clusters.append((Vector(q),2.4))
    clusters.extend([(Vector((-12.3,2.6,14.0)),2.75),(Vector((-3.2,1.7,22.3)),2.75),(Vector((-1.4,1.1,20.6)),2.45)])
    # Low canopy arches frame the courtyard, not just high twigs at the
    # extremities. The branch stays above the real combat route.
    for k,(start,knee,end) in enumerate([
        ((-3.3,.15,7.3),(-6.5,-1.6,9.0),(-10.8,-2.8,10.8)),
        ((-4.9,.31,8.2),(-7.8,2.0,10.1),(-10.1,4.5,11.9)),
        ((-3.0,.9,9.1),(-5.1,3.7,10.5),(-7.6,6.3,12.1))
    ]):
        sweep(top,[start,knee,end],[.54,.34,.062],BARK,501+k,12,4)
        end=Vector(end);knee=Vector(knee)
        for j in range(3):
            pt=knee.lerp(end,.30+j*.30);tip=pt+Vector((-.3,(-1 if j%2 else 1)*1.25,.65+rng.random()*.6))
            sweep(top,[pt,pt.lerp(tip,.55),tip],[.13,.073,.018],DARK,530+k*5+j,8,3)
            clusters.append((tip,rng.uniform(1.55,2.05)))
    # Broad, sculpted leaves with real silhouettes. Dense volumes, not a
    # naked distribution of a few oversized quads.
    leaves=LeafMesh("Ancient oak crown leaves")
    for idx,(c,r) in enumerate(clusters):
        for j in range(96):
            z=rng.uniform(-1,1);a=rng.uniform(0,tau);d=rng.random()**(1/3);h=sqrt(max(0,1-z*z))
            p=c+Vector((cos(a)*h,sin(a)*h,z*.65))*r*d
            tilt=rng.uniform(-.45,.55);axis=Vector((cos(a),sin(a),tilt))
            size=rng.uniform(.38,.68)
            mat=LEAVES[0] if p.z<c.z-.3 else LEAVES[1] if rng.random()<.43 else LEAVES[2]
            leaves.leaf(p,axis,size*.73,size*1.25,mat,rng)
    # Dangling woody lianas ending above the character capsule, part of
    # the same damage stage as the canopy that supports them.
    for k,(x,y,z) in enumerate([(-8.4,-2.2,10.3),(-9.5,2.6,11.5),(-5.8,3.5,10.1),(-11.0,1.0,12.4),(-6.7,-1.9,9.6)]):
        depth=1.4+.23*k;points=[(x+.15*sin(j*1.3+k),y+.16*cos(j*.9+k),z-j*depth/7) for j in range(8)]
        sweep(top,points,[.072-.006*j for j in range(8)],MOSS,712+k,7,2)
        for j in range(1,7):
            c=Vector(points[j]);direction=Vector(((-1)**j,.3*cos(j),-.30))
            leaves.leaf(c+direction*.20,direction,.21,.44,LEAVES[j%3],rng)
    # Export crown as a proper nested object under the DamageTop group.
    return g,leaves

def pier():
    rng=random.Random(932);g=groups();base,low,mid,top=g.values()
    for z,r,h,mat in [(.12,.96,.24,RECESS),(.33,.94,.18,STONE),(.53,.78,.25,TRIM),(.70,.68,.14,STONE)]:
        base.profile((0,0,0),[(z-h*.5,r*.96),(z+h*.5,r)],mat,8,pi/8)
    for m,z0,z1,r0,r1 in [(low,.77,2.2,.66,.60),(mid,2.2,4.6,.60,.58),(top,4.6,5.55,.58,.76)]:
        m.profile((0,0,0),[(z0,r0),(z0+.10,r0+.03),(z1-.10,r1),(z1,r1+.03)],RECESS,8,pi/8)
        n=max(1,round((z1-z0)/.58))
        for i in range(n):
            z=z0+(i+.5)*(z1-z0)/n;rr=r0+(r1-r0)*(i+.5)/n
            for k in range(8):
                a=k*tau/8
                ashlar_block(m,radial(rr*.98,a,0,z),(.32,.13,(z1-z0)/n-.033),rng.choice([STONE,STONE,TRIM,RECESS]),.029,a+pi/2,rng)
        for k in range(4):
            a=k*pi/2
            m.block(radial((r0+r1)*.54,a,0,(z0+z1)/2),(.13,.11,z1-z0-.15),TRIM,.022,angle=a+pi/2)
            if m is mid:
                m.tube([radial(.65,a,.13,2.43),radial(.69,a,0,2.72),radial(.65,a,-.13,2.43)],.025,GOLD,5)
                m.gem(radial(.72,a,0,2.81),.10,.39,"ForestRune",a,n=5)
    top.profile((0,0,0),[(5.39,.71),(5.57,.90),(5.72,.95),(5.91,.87),(6.02,.85)],TRIM,8,pi/8)
    # Ledges with actual moss pockets and roots in broken stonework.
    for k in range(6):
        a=k*tau/6+.18;r=rng.uniform(.67,.84)
        top.profile(radial(r,a,0,0),[(5.55,.10),(5.69,.20),(5.90,.16),(6.02,.06)],"ForestMasonryMoss",6,pi/6)
    return g

def altar_crystal():
    rng=random.Random(483);g=groups();base,low,mid,top=g.values()
    for z,r,h,mat in [(.13,.80,.24,RECESS),(.30,.76,.14,STONE),(.43,.63,.13,TRIM)]:
        base.profile((0,0,0),[(z-h/2,r*.96),(z+h/2,r)],mat,8,pi/8)
    low.profile((0,0,0),[(.49,.57),(.56,.54),(.89,.50),(1.04,.59)],STONE,8,pi/8)
    for k in range(4):
        a=k*pi*.5
        low.block(radial(.51,a,0,.76),(.25,.14,.43),TRIM,.035,a+pi/2)
        low.gem(radial(.59,a,0,.78),.075,.20,"ForestRune",a,n=5)
    mid.profile((0,0,0),[(1.02,.66),(1.14,.72),(1.24,.69),(1.29,.54)],TRIM,8,pi/8)
    mid.circle((0,0,1.25),.43,.035,GOLD,n=24)
    top.gem((0,0,1.89),.37,1.28,"ForestRelicCrystal",pi/6,6)
    for k in range(3):
        a=k*tau/3+.21
        top.gem(radial(.35,a,0,1.50),.18,.57,"ForestRelicCrystal",a,n=5)
        base.profile(radial(.68,a,0,0),[(.21,.14),(.34,.19),(.40,.08)],"ForestMasonryMoss",6,a)
    return g

def split_vault():
    m=Mesh("Fractured arch voussoirs")
    # One half: a real opening, from outer spring to broken upper tip.
    for j in range(7):
        a0=pi-(j+.05)*pi/16;a1=pi-(j+.94)*pi/16
        r0=2.52;r1=3.08+.08*sin(j*2)
        def p(r,a,y):return (r*cos(a)+2.82,y,r*sin(a))
        ring0=[p(r0,a0,-.50),p(r0,a1,-.50),p(r1,a1,-.50),p(r1,a0,-.50)]
        ring1=[p(r0,a0,.50),p(r0,a1,.50),p(r1,a1,.50),p(r1,a0,.50)]
        m.rows([ring0,ring1],TRIM if j%3==0 else STONE)
        for side in (-1,1):
            # Carved concentric bronze trim follows each solid voussoir.
            m.tube([p(2.78,a0,side*.515),p(2.81,(a0+a1)*.5,side*.535),p(2.78,a1,side*.515)],.031,GOLD,5)
        if j%2==0:
            m.tube([p(r1+.018,a0,-.52),p(r1+.05,(a0+a1)*.5,-.52),p(r1+.018,a1,-.52)],.07,"ForestMasonryMoss",6)
    return {m.name:m}

def relic():
    m=Mesh("Floating verdant reliquary")
    m.gem((0,0,.53),.50,1.65,"ForestRelicCrystal",pi/4,6)
    m.gem((0,0,.86),.25,.76,"Crystal",pi/6,6)
    for sign in (-1,1):
        # Separated curved metallic/stone cradle around a floating crystal.
        pts=[(sign*(.42+.54*sin(i*pi/14)),.04*cos(i*.5),.15+i*.055) for i in range(8)]
        m.tube(pts,.10,STONE,8)
        m.tube([(p[0],-.075,p[2]+.025) for p in pts],.031,GOLD,6)
        m.gem((sign*.93,0,.40),.11,.31,"ForestRune",n=5)
    m.circle((0,0,.43),.80,.046,GOLD,n=32)
    return {m.name:m}

def lod_leaves(obj,keep,seed):
    bm=bmesh.new();bm.from_mesh(obj.data);bmesh.ops.remove_doubles(bm,verts=list(bm.verts),dist=.000001)
    bm.verts.ensure_lookup_table();unseen=set(bm.verts);islands=[]
    while unseen:
        v=min(unseen,key=lambda p:p.index);stack=[v];unseen.remove(v);component=[]
        while stack:
            p=stack.pop();component.append(p)
            for e in p.link_edges:
                q=e.other_vert(p)
                if q in unseen:unseen.remove(q);stack.append(q)
        islands.append(component)
    rng=random.Random(seed);rng.shuffle(islands);keep=min(keep,len(islands))
    selected=islands[:keep];removed=[v for group in islands[keep:] for v in group]
    if removed:bmesh.ops.delete(bm,geom=removed,context="VERTS")
    enlargement=min(2.05,sqrt(len(islands)/max(1,keep))*.92)
    for group in selected:
        center=sum((v.co for v in group),Vector())/len(group)
        for v in group:v.co=center+(v.co-center)*enlargement
    bm.to_mesh(obj.data);bm.free();clean(obj)

def lod(source,level):
    bpy.ops.import_scene.fbx(filepath=str(source))
    for obj in list(bpy.data.objects):
        if obj.type!="MESH":continue
        if obj.name=="Canopy":lod_leaves(obj,650 if level=="medium" else 160,889+len(source.name))
        else:
            budget=800 if obj.name.startswith("Damage") else 620
            if level=="low":budget=220 if obj.name.startswith("Damage") else 210
            simplify(obj,budget);clean(obj)

def grove(source,seed):
    bpy.ops.import_scene.fbx(filepath=str(source));originals=list(bpy.data.objects);meshes=[p for p in originals if p.type=="MESH"]
    rng=random.Random(seed);copies=[]
    for i in range(7):
        x=(i%4-1.5)*7.0+rng.uniform(-1.7,1.7);y=(i//4-.4)*8.0+rng.uniform(-1.4,1.4)
        # Normalize library trees to a consistent background forest scale.
        coords=[o.matrix_world@v.co for o in meshes for v in o.data.vertices]
        lo=min(v.z for v in coords);hi=max(v.z for v in coords);scale=rng.uniform(10.5,15.5)/(hi-lo)
        mat=Matrix.Translation(Vector((x,y,-lo*scale)))@Matrix.Rotation(rng.uniform(0,tau),4,'Z')@Matrix.Scale(scale,4)
        for ob in meshes:
            new=ob.copy();new.data=ob.data.copy();new.parent=None;bpy.context.collection.objects.link(new)
            new.matrix_world=mat@ob.matrix_world;copies.append(new)
    for ob in originals:bpy.data.objects.remove(ob,do_unlink=True)
    bpy.ops.object.select_all(action="DESELECT")
    for ob in copies:ob.select_set(True)
    bpy.context.view_layer.objects.active=copies[0];bpy.ops.object.join();copies[0].name="Seven tree woodland grove"

def export(out,report,library):
    out=Path(out);report=Path(report);library=Path(library);out.mkdir(parents=True,exist_ok=True);rows=[]
    def fresh():bpy.ops.wm.read_factory_settings(use_empty=True)
    def finish(name,budget,dependency=None,staged=False):
        # Freeze imported scan triangulation before FBX (some source
        # n-gon caps otherwise triangulate differently upon reimport).
        if dependency:
            for ob in [o for o in bpy.data.objects if o.type=="MESH"]:
                bm=bmesh.new();bm.from_mesh(ob.data)
                bmesh.ops.triangulate(bm,faces=list(bm.faces))
                bmesh.ops.dissolve_degenerate(bm,edges=list(bm.edges),dist=.000001)
                bm.to_mesh(ob.data);bm.free();ob.data.update()
        before=stats();path=out/(name+".fbx")
        bpy.ops.export_scene.fbx(filepath=str(path),object_types={"MESH","EMPTY"},axis_forward="-Z",axis_up="Y",apply_unit_scale=True,add_leaf_bones=False,bake_anim=False)
        fresh();bpy.ops.import_scene.fbx(filepath=str(path));after=stats()
        if after["degenerate_triangles"] or not after["uv"] or not after["normals_finite"] or after["triangles"]>budget:raise ValueError((name,after,budget))
        if staged and not all(bpy.data.objects.get(n) for n in ("DamageLower","DamageMiddle","DamageTop")):raise ValueError("Lost stage groups "+name)
        if before["triangles"]!=after["triangles"]:
            # A single degenerate cap in the already-reduced scan may be
            # removed by the FBX importer. Record both counts; never mask
            # loss of significant geometry or any degenerate imported face.
            if not dependency or abs(before["triangles"]-after["triangles"])>2:raise ValueError((name,before["triangles"],after["triangles"]))

        row={"output":path.name,"triangles":after["triangles"],"pre_export_triangles":before["triangles"],"uv":True,"normals_finite":True,"degenerate_triangles":0,"materials":after["materials"],"roundtrip":"pass"}
        if dependency:row["library_input"]=dependency
        rows.append(row);print("FOREST PRODUCTION PASS",name,after["triangles"],flush=True)
    for name,fn,budget in [("hero_forest_oak",tree,57000),("hero_forest_pier",pier,7000),("hero_forest_crystal",altar_crystal,2200),("forest_split_vault",split_vault,1500),("forest_reliquary",relic,2000)]:
        fresh();mats=make_materials()
        for key,src in [(BARK,"Bark"),(DARK,"Wood"),(MOSS,"Moss"),(STONE,"Sandstone"),(TRIM,"StoneLight"),(RECESS,"Slate"),(GOLD,"Bronze"),("ForestMasonryMoss","Moss"),("ForestRune","Crystal"),("ForestRelicCrystal","Crystal"),(LEAVES[0],"LeafDark"),(LEAVES[1],"Leaf"),(LEAVES[2],"Moss")]:
            mats[key]=mats[src].copy();mats[key].name=key
        result=fn()
        if name=="hero_forest_oak":
            group,leaves=result
            # The procedural wood and leaf crown share its top damage owner.
            for m in group.values():m.obj(mats)
            leaves.obj(mats).parent=bpy.data.objects["DamageTop"]
        else:
            for m in result.values():m.obj(mats)
        finish(name,budget,staged=name.startswith("hero"))
    for i in (1,2):
        src=library/f"lib_forest_tree_{i}.fbx"
        for level,budget in (("medium",6000),("low",2400)):
            fresh();lod(src,level);finish(f"forest_tree_{level}_{i}",budget,src.name,True)
        fresh();grove(out/f"forest_tree_low_{i}.fbx",915+i);finish(f"forest_grove_{i}",17000,src.name)
    report.write_text(json.dumps(rows,indent=2)+"\n")
if __name__=="__main__":export(*sys.argv[sys.argv.index("--")+1:])
