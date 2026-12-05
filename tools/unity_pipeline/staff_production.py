"""Original keeper's sceptre and fitted mineral grip, authored in Blender.
Same project concept, pivots and gameplay socket as the approved familiar.
No external meshes, copied prop or raster concept used as actual geometry.
"""
from pathlib import Path
import sys,math,json,bpy
from math import pi,tau,sin,cos
from mathutils import Vector
ROOT=Path(__file__).resolve().parents[2]
sys.path[:0]=[str(ROOT/'tools/art_pipeline'),str(Path(__file__).parent)]
from models import Mesh,make_materials
from convert_models import stats
MAT={'StaffWood':'Wood','StaffBronze':'Bronze','StaffGoldEdge':'Bronze','StaffPatina':'Patina','StaffLeather':'Leather',
     'StaffDarkLeather':'Leather','StaffCloth':'Cloth','AstralCrystal':'Crystal','MineralSkin':'Patina',
     'MineralSkinLight':'Patina','MineralSkinDark':'Patina','MineralIvory':'StoneLight',
     'MineralTeamWool':'TeamCloth','MineralWoolShadow':'Cloth','MineralBinding':'TeamTrim'}
# Named pivots are loaded by the native runtime. Geometry is authored in staff
# coordinates and recentered on the pivot at export.
CORE_Z=.747
HAND_PIVOTS={'StaffFinger0':(-.087,-.010,-.052),'StaffFinger1':(-.091,-.007,-.003),'StaffFinger2':(-.084,-.006,.046),
             'StaffThumb':(-.090,.026,-.033),'StaffSleeve':(-.104,.029,-.071),
             'StaffGripPalm':(-.073,.020,.005),'StaffPendant':(.070,-.033,.474)}
def ring_loft(m,points,profiles,mat,n=12,smooth=True,fold=0):
    """Tapered, elliptical, optionally folded closed ring loft along a limb.
    Explicit cross-section profile avoids a stack of identical cylinders.
    """
    points=[Vector(p) for p in points];rings=[]
    for i,p in enumerate(points):
        t=(points[min(i+1,len(points)-1)]-points[max(i-1,0)]).normalized()
        ref=Vector((0,0,1)) if abs(t.z)<.9 else Vector((0,1,0))
        u=t.cross(ref).normalized();v=t.cross(u).normalized()
        rn,rt=profiles[i]
        rings.append([tuple(p+rn*cos(a:=tau*k/n)*(1+fold*sin(k*2.1+i*.9))*u+rt*sin(a)*(1+fold*cos(k*2.7+i*.61))*v) for k in range(n)])
    m.rows(rings,mat,smooth=smooth)
    return rings
def blade(m,points,widths,depths,axis,base='StaffBronze',edge='StaffGoldEdge'):
    """Beveled forged blade: wide flat faces, narrow lit bevels, sharp tip."""
    pts=[Vector(p) for p in points];v=Vector(axis).normalized();rings=[]
    for i,p in enumerate(pts):
        t=(pts[min(i+1,len(pts)-1)]-pts[max(0,i-1)]).normalized()
        u=t.cross(v).normalized();vv=u.cross(t).normalized()
        w,d=widths[i],depths[i];e=min(w*.39,d*.50)
        shape=[(-w+e,-d),(w-e,-d),(w,-d+e),(w,d-e),(w-e,d),(-w+e,d),(-w,d-e),(-w,-d+e)]
        rings.append([tuple(p+u*x+vv*y) for x,y in shape])
    n=8;verts=[p for row in rings for p in row];faces=[];mats=[]
    for j in range(len(rings)-1):
        for i in range(n):
            faces.append((j*n+i,j*n+(i+1)%n,(j+1)*n+(i+1)%n,(j+1)*n+i))
            mats.append(base if i in (0,4) else edge if i%2==1 else 'StaffPatina')
    faces.extend([tuple(reversed(range(n))),tuple((len(rings)-1)*n+i for i in range(n))]);mats.extend([base,edge])
    m.add(verts,faces,base);m.m[-len(mats):]=mats
def shaft_xy(z):
    # Hand-cut hardwood has a quiet bend, grip stays concentric with fingers.
    if -.15<=z<=.15:return (0,0)
    return (-.017*sin((z-.15)*8) if z>.15 else -.016*sin((-z-.15)*8),.006*sin(z*12))
def shaft_radius(z):return .036+(.004 if -.14<z<.15 else .002*sin(z*17))
def collar(m,z,r,s=1):
    x,y=shaft_xy(z)
    m.profile((x,y,0),[(z-.021*s,r*.71),(z-.013*s,r*.94),(z-.005*s,r),(z+.019*s,r),(z+.030*s,r*.86),(z+.035*s,r*.72)],'StaffBronze',10,angle=.23)
    for q in (-.008,.022):m.profile((x,y,0),[(z+q*s,r*.98),(z+(q+.006)*s,r*1.023)],'StaffGoldEdge',10,angle=.23)
    m.profile((x,y,0),[(z+.002*s,r*1.008),(z+.014*s,r*1.008)],'StaffPatina',10,angle=.23)
    for k in range(5):
        a=.23+k*tau/5
        m.block((x+(r+.003)*cos(a),y+(r+.003)*sin(a),z+.008*s),(.011*s,.012*s,.019*s),'StaffGoldEdge',.003*s,angle=a)
def staff(with_hand):
    m=Mesh('KeeperSceptre')
    zs=[-.450,-.39,-.31,-.235,-.16,-.10,-.045,.035,.10,.16,.235,.31,.38,.445,.51,.548]
    rings=[]
    for j,z in enumerate(zs):
        x,y=shaft_xy(z);r=shaft_radius(z)*(1.34 if z>.50 else .90 if z<-.36 else 1)
        rings.append([(x+cos(a:=tau*i/12+.11*sin(z*6))*r*(1+.071*sin(i*2.9+j*.4)),y+sin(a)*r*(1+.047*cos(i*3.1+j*.5)),z) for i in range(12)])
    m.rows(rings,'StaffWood',smooth=False)
    m.profile((.004,-.003,0),[(-.471,.017),(-.461,.036),(-.441,.051),(-.416,.045),(-.391,.033)],'StaffBronze',10,angle=.23)
    m.profile((.004,-.003,0),[(-.460,.036),(-.448,.048),(-.442,.052),(-.437,.049)],'StaffGoldEdge',10,angle=.23)
    collar(m,-.302,.046,.82);collar(m,.181,.047,.85);collar(m,.425,.048,.95)
    # Leather handle is laced with a real spiral seam and worn metal end rings.
    m.profile((0,0,0),[(-.159,.036),(-.143,.045),(-.096,.044),(.095,.045),(.143,.043),(.161,.032)],'StaffLeather',16,ridge=.044,smooth=True)
    m.profile((0,0,0),[(-.151,.044),(-.143,.052),(-.130,.048)],'StaffGoldEdge',12)
    m.profile((0,0,0),[(.126,.048),(.141,.051),(.148,.044)],'StaffGoldEdge',12)
    for j in range(5):
        pts=[(.046*cos(a:=tau*i/28),.046*sin(a),-.133+j*.052+.051*i/28) for i in range(29)]
        m.tube(pts,.0048,'StaffDarkLeather',7)
        m.tube([(x*1.037,y*1.037,z+.009) for x,y,z in pts],.0019,'MineralBinding',5)
    # Two thin contoured ribbons of bronze chased into the wood.
    for q in range(2):
        path=[]
        for j in range(41):
            t=j/40;z=.206+.182*t;a=q*pi+t*tau*.68+.31
            x,y=shaft_xy(z);r=shaft_radius(z)+.003
            path.append((x+r*cos(a),y+r*sin(a),z))
        m.tube(path,[.0048+.001*sin(j*pi/40) for j in range(41)],'StaffGoldEdge',7,smooth=False)
        m.tube([(x*.99,y*.99,z+.011) for x,y,z in path],.0025,'StaffPatina',5)
    # Collar, three petal sockets and the prongs: copper/bronze, not wood.
    m.profile((0,0,0),[(.495,.046),(.515,.068),(.535,.083),(.569,.084),(.589,.061),(.611,.042)],'StaffBronze',12,angle=.17)
    m.profile((0,0,0),[(.538,.083),(.549,.088),(.558,.088),(.566,.084)],'StaffGoldEdge',12,angle=.17)
    m.profile((0,0,0),[(.572,.075),(.582,.079),(.589,.061)],'StaffPatina',12,angle=.17)
    for k,a in enumerate([-.19,pi+.15,pi*.53]):
        depth=[1.0,.94,.77][k]
        rad=[.032,.063,.111,.171,.198,.181,.119,.042];zs=[.508,.553,.596,.659,.754,.842,.923,1.012]
        angles=[a+.13*sin(i*.56+k) for i in range(len(zs))]
        pts=[(cos(b)*r*depth,sin(b)*r*depth,z-(.050 if k==2 else .017 if k==1 else 0)) for b,r,z in zip(angles,rad,zs)]
        widths=[.026,.041,.045,.041,.033,.024,.014,.0028];th=[.013,.020,.025,.023,.020,.017,.011,.002]
        tang=(-sin(a),cos(a),0)
        blade(m,pts,widths,th,tang)
        # Inlaid narrow engraved border and two lesser leaflike hooks on the base.
        for sign in (-1,1):
            offset=Vector(tang)*sign*.020
            ridge=[tuple(Vector(p)+offset*(1-i/8)+Vector((cos(a),sin(a),0))*.004) for i,p in enumerate(pts[:7])]
            m.tube(ridge,[.0064,.007,.0064,.0057,.0047,.0034,.0018],'StaffGoldEdge',6,smooth=False)
        q=[(cos(a)*r,sin(a)*r,z) for r,z in [(.049,.52),(.093,.56),(.132,.606),(.151,.638),(.104,.658)]]
        blade(m,q,[.018,.026,.029,.016,.0025],[.010,.015,.013,.009,.002],tang,'StaffPatina','StaffGoldEdge')
    # Engraved celestial sigil on the flat sides of the socket, plus discrete gemstones.
    for side in (-1,1):
        y=side*.087
        m.circle((0,y,.549),.036,.0042,'StaffGoldEdge',(0,1,0),22)
        star=[(cos(a:=pi*.5+tau*i/8)*(.028 if i%2==0 else .012),y+side*.004,.549+sin(a)*(.028 if i%2==0 else .012)) for i in range(8)]
        m.tube(star,.0027,'StaffGoldEdge',5,True,smooth=False)
        m.gem((0,y+side*.006,.540),.009,.018,'AstralCrystal',pi/4,4)
    # Floating jewel: asymmetric long six-level cut, not a flat glowing sphere.
    core=Mesh('StaffCore');rings=[];n=8
    for j,(z,r) in enumerate([(-.146,.006),(-.106,.066),(-.045,.101),(.053,.091),(.131,.054),(.226,.004)]):
        rings.append([(cos(tau*i/n+.12*(j%2))*r*(1+.045*sin(i*2.7+j)),sin(tau*i/n+.12*(j%2))*r*.83,z+.007*sin(i*2.1+j)) for i in range(n)])
    v=[x for row in rings for x in row];fs=[]
    for j in range(len(rings)-1):
        for i in range(n):
            a=j*n+i;b=j*n+(i+1)%n;c=a+n;d=b+n
            fs.extend([(a,b,c),(b,d,c)] if (j+i)%2 else [(a,b,d),(a,d,c)])
    fs.extend([tuple(reversed(range(n))),tuple((len(rings)-1)*n+i for i in range(n))]);core.add(v,fs,'AstralCrystal')
    oa=Mesh('StaffOrbitA');ob=Mesh('StaffOrbitB')
    oa.circle((0,0,0),.125,.0064,'StaffBronze',(.06,1,.10),48)
    oa.circle((0,0,0),.138,.0018,'StaffGoldEdge',(.06,1,.10),48)
    ob.circle((0,0,0),.157,.0045,'StaffPatina',(.44,.49,.79),40)
    for k in range(6):
        a=k*tau/6;x=.135*cos(a);z=.135*sin(a)
        oa.gem((x,-.013,z-.012),.013,.025,'AstralCrystal',pi/4,4)
        oa.tube([(x,-.004,z),(.111*cos(a),-.004,.111*sin(a))],.0051,'StaffGoldEdge',5)
    for k in range(3):
        a=k*tau/3
        ob.sphere((.145*cos(a),.045*sin(a),.112*sin(a)),(.010,.009,.013),'StaffGoldEdge',8,5)
    pendant=Mesh('StaffPendant')
    for j in range(4):
        pendant.circle((.070,-.033,.474-j*.025),.016,.0032,'StaffBronze',(0,1,0) if j%2==0 else (1,0,0),14)
    pendant.profile((.070,-.033,0),[(.341,.010),(.349,.025),(.370,.025),(.378,.010)],'StaffGoldEdge',9,angle=.31)
    pendant.gem((.070,-.033,.282),.022,.063,'AstralCrystal',.24,5)
    pendant.profile((.070,-.033,0),[(.272,.005),(.279,.019),(.291,.019)],'StaffBronze',8)
    groups={x.name:x for x in [m,core,oa,ob,pendant]}
    if with_hand:
        # The palm volume is anatomically wider toward the metacarpals.
        palm=Mesh('StaffGripPalm')
        points=[(-.124,.040,-.085),(-.103,.029,-.052),(-.079,.018,-.013),(-.067,.011,.021),(-.060,.008,.044)]
        ring_loft(palm,points,[(.031,.037),(.041,.047),(.048,.065),(.043,.063),(.028,.043)],'MineralSkin',16,True,.035)
        # Raised mineral facets interlock into the palm, in the same style as
        # the approved nonhuman head; no separate floating glove patches.
        for i,z in enumerate([-.042,.005,.047]):
            palm.sphere((-.094,.027,z),(.026,.019,.023),'MineralSkinDark' if i==0 else 'MineralSkin',12,7)
        groups[palm.name]=palm
        for k in range(3):
            name='StaffFinger'+str(k);f=Mesh(name);z=HAND_PIVOTS[name][2];w=[.020,.024,.022][k]
            # Knuckle, proximal pad, middle crease, distal pad, tucked tip.
            pts=[HAND_PIVOTS[name],(-.073,-.031,z+.003),(-.052,-.046,z+.003),(-.031,-.052,z+.001),
                 (-.013,-.052,z),(.009,-.041,z-.002),(.027,-.019,z-.006),(.030,.001,z-.009)]
            prof=[(w*.86,w*.76),(w*1.06,w*.94),(w*.96,w*.91),(w*.81,w*.85),
                  (w*.94,w*.90),(w*.82,w*.79),(w*.74,w*.74),(w*.42,w*.53)]
            ring_loft(f,pts,prof,'MineralSkin',14,True,.025)
            # Mineral knuckle plate and nail are close-fitting overlapping solids.
            ring_loft(f,[(-.081,-.025,z+.003),(-.067,-.038,z+.003),(-.048,-.051,z+.003)],
                      [(w*.66,w*.72),(w*.81,w*.84),(w*.55,w*.57)],'MineralSkinLight',8,False)
            f.block((.026,-.028,z-.004),(.014,.012,.017),'MineralIvory',.003,angle=-.3)
            groups[f.name]=f
        thumb=Mesh('StaffThumb')
        ring_loft(thumb,[HAND_PIVOTS['StaffThumb'],(-.069,.052,-.013),(-.044,.061,.005),(-.019,.052,.021),(.004,.031,.037),(.014,.015,.041)],
                  [(.026,.024),(.029,.026),(.026,.024),(.023,.022),(.018,.017),(.011,.011)],'MineralSkin',16,True,.032)
        thumb.block((.005,.036,.036),(.022,.015,.022),'MineralIvory',.004,angle=.21);groups[thumb.name]=thumb
        sleeve=Mesh('StaffSleeve')
        pts=[(-.103,.030,-.068),(-.125,.044,-.108),(-.165,.063,-.158),(-.207,.093,-.217),(-.238,.112,-.261)]
        rings=ring_loft(sleeve,pts,[(.060,.051),(.070,.065),(.076,.072),(.094,.086),(.108,.104)],'MineralTeamWool',22,True,.086)
        cuff=ring_loft(sleeve,[(-.100,.028,-.061),(-.110,.034,-.078),(-.122,.043,-.096)],
                       [(.064,.057),(.071,.064),(.073,.068)],'MineralWoolShadow',22,True,.039)
        for row in (cuff[0],cuff[-1]):
            sleeve.tube([tuple(x) for x in row],.0035,'MineralBinding',6,True)
        for k in range(0,len(cuff[0]),2):
            p=Vector(cuff[0][k]);q=Vector(cuff[-1][(k+1)%len(cuff[-1])]);d=q-p
            for t in (.12,.36,.60,.82):
                a=tuple(p+d*t+Vector((-.002,.001,-.001)));b=tuple(p+d*(t+.12)+Vector((-.002,.001,-.001)))
                sleeve.tube([a,b],.0016,'MineralBinding',5)
        # Narrow embroidered three-strand seams along cloth folds.
        for k in (3,10,17):
            seam=[tuple(Vector(row[k])+Vector((-.002,.001,-.002))) for row in rings]
            sleeve.tube(seam,.0024,'MineralBinding',6)
        groups[sleeve.name]=sleeve
    return groups
def export(out,report):
    out=Path(out);out.mkdir(parents=True,exist_ok=True);rows=[]
    for name,hand,budget in [('hero_staff_fp',True,20000),('hero_staff_world',False,14500)]:
        bpy.ops.wm.read_factory_settings(use_empty=True);mats=make_materials()
        for key,src in MAT.items():mats[key]=mats[src].copy();mats[key].name=key
        gs=staff(hand)
        centers={**HAND_PIVOTS,'StaffCore':(0,0,CORE_Z),'StaffOrbitA':(0,0,CORE_Z),'StaffOrbitB':(0,0,CORE_Z)}
        for m in gs.values():
            ob=m.obj(mats)
            for p in ob.data.polygons:
                key=ob.data.materials[p.material_index].name;n=p.normal
                for li in p.loop_indices:
                    v=ob.data.vertices[ob.data.loops[li].vertex_index].co;uv=ob.data.uv_layers.active.data[li].uv
                    if key=='StaffWood':
                        # Scan grain is along U; shaft metres run along local Z.
                        uv[:]=(v.z*1.75,(v.y if abs(n.x)>abs(n.y) else v.x)*8.5)
                    elif key in ('StaffBronze','StaffGoldEdge','StaffPatina'):
                        uv*=8.0
                    elif key.startswith('Mineral') or key in ('StaffLeather','StaffDarkLeather'):
                        uv*=4.0
            center=centers.get(m.name)
            if center:
                # Orb and orbit coordinates are already pivot-local. Grip and
                # pendant were authored in absolute staff coordinates.
                if m.name not in ('StaffCore','StaffOrbitA','StaffOrbitB'):
                    for v in ob.data.vertices:v.co-=Vector(center)
                ob.location=center
        before=stats();dest=out/(name+'.fbx')
        bpy.ops.export_scene.fbx(filepath=str(dest),object_types={'MESH'},axis_forward='-Z',axis_up='Y',apply_unit_scale=True,add_leaf_bones=False,bake_anim=False)
        bpy.ops.wm.read_factory_settings(use_empty=True);bpy.ops.import_scene.fbx(filepath=str(dest));after=stats()
        assert before['triangles']==after['triangles'] and after['triangles']<=budget and after['uv'] and after['uv_finite'] and after['normals_finite'] and not after['degenerate_triangles'],(name,after)
        imported={o.name for o in bpy.context.scene.objects if o.type=='MESH'};assert set(gs)==imported,(name,imported)
        rows.append({'output':dest.name,'triangles':after['triangles'],'mesh_parts':len(gs),'groups':list(gs),'materials':after['materials'],
                     'uv':True,'normals_finite':True,'degenerate_triangles':0,'roundtrip':'pass','pivot_names':sorted(set(centers)&imported)})
        print('PRODUCTION STAFF PASS',name,after['triangles'],len(gs),'parts',flush=True)
    Path(report).write_text(json.dumps(rows,indent=2)+'\n')
if __name__=='__main__':export(*sys.argv[sys.argv.index('--')+1:])
