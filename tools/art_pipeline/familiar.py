#!/usr/bin/env python3
"""Original Brawl Arcano rune familiar. Blender 4.3+, deterministic geometry and deform rig.
The mesh is sculpted from ring profiles; the named armature is exported with the skin.
No reference-game assets or external models are used. Blender -Y is the familiar's face.
"""
from pathlib import Path
from math import sin, cos, tau, pi
import sys, json
import bpy
from mathutils import Vector
sys.path.insert(0, str(Path(__file__).resolve().parent))
from models import Mesh, PALETTE, make_materials, OUT, SRC, refined_staff

# Colour is overridden by shared Godot materials at load time. Fabric uses existing PBR maps.
PALETTE.update({
    'FamiliarSkin': ('507972', 0, .73),
    'FamiliarSkinLight': ('76968b', 0, .77),
    'FamiliarSkinDark': ('385d5e', 0, .82),
    'FamiliarLip': ('283b40', 0, .85),
    'FamiliarIris': ('dc9c3e', .10, .32),
    'FamiliarPupil': ('182930', 0, .28),
    'FamiliarGlint': ('ffe9bd', 0, .25),
    'FamiliarIvory': ('c5c5a0', 0, .8),
})

# All bones share a consistent rest axis (+Z in Blender, +Y in Godot).
# The pivot positions below are in actual metres, not scaled from a human reference.
BONES = {
    'Root': ((0, 0, 0), None),
    'Torso': ((0, 0, .48), 'Root'),
    'Head': ((0, 0, 1.10), 'Torso'),
    'HoodFold': ((.04, .16, 1.66), 'Head'),
    'EyeL': ((-.132, -.229, 1.48), 'Head'),
    'EyeR': ((.132, -.229, 1.48), 'Head'),
    'Mantle': ((0, .13, 1.03), 'Torso'),
    'ShoulderL': ((-.302, 0, 1.02), 'Torso'),
    'ShoulderR': ((.302, 0, 1.02), 'Torso'),
    'ElbowL': ((-.322, -.010, .745), 'ShoulderL'),
    'ElbowR': ((.322, -.010, .745), 'ShoulderR'),
    'HandL': ((-.327, -.026, .515), 'ElbowL'),
    'HandR': ((.327, -.026, .515), 'ElbowR'),
    'HipL': ((-.153, .007, .50), 'Root'),
    'HipR': ((.153, .007, .50), 'Root'),
    'KneeL': ((-.166, .007, .255), 'HipL'),
    'KneeR': ((.166, .007, .255), 'HipR'),
}
rig_mesh = Mesh('FamiliarMesh')
weights = []

def add(part, bone):
    """Combine material surfaces into one skinned mesh, keeping reusable per-bone pieces."""
    start = len(rig_mesh.v)
    rig_mesh.v.extend(part.v)
    rig_mesh.f.extend(tuple(i + start for i in f) for f in part.f)
    rig_mesh.m.extend(part.m)
    rig_mesh.sm.extend(part.sm)
    weights.extend([bone] * len(part.v))

def robe():
    m = Mesh('Torso')
    # Three masses: short scalloped coat, fitted breast, generous high collar.
    # The hem, main coat and shoulder yoke use a single continuous surface, with
    # material transitions at ring boundaries. This prevents overlap/z-fighting.
    levels=[(.335,.325),(.365,.346),(.398,.350),(.416,.337),(.49,.311),(.62,.273),(.76,.266),(.88,.30),(.925,.349),(.993,.380),(1.06,.365),(1.145,.255),(1.195,.157)]
    rings=[];n=24
    for j,(z,r) in enumerate(levels):
        rings.append([(r*cos(tau*i/n)*(1+.033*sin(tau*i/n*7+j*.48)),r*.80*sin(tau*i/n)*(1+.033*sin(tau*i/n*7+j*.48)),z) for i in range(n)])
    m.rows(rings,'TeamCloth',smooth=True)
    for j in range(len(levels)-1):
        for i in range(n):
            if j in (0,1,2,8,9,10,11):m.m[j*n+i]='TeamTrim'
    m.profile((0,0,0),[(.645,.270),(.675,.28),(.735,.27)],'Leather',16,ell=(1,.84),smooth=True)
    # Pointed tabard with split lower hem, thickened edges and woven details.
    p=[(-.125,-.250,.71),(.125,-.250,.71),(.142,-.299,.415),(.015,-.319,.31),(-.144,-.300,.395)]
    m.add(p+[(x,y+.016,z) for x,y,z in p],[(0,1,2,3,4),(9,8,7,6,5),(0,5,6,1),(1,6,7,2),(2,7,8,3),(3,8,9,4),(4,9,5,0)],'DarkTeal')
    m.tube([p[0],p[4],p[3],p[2],p[1]],.010,'Bronze',6)
    # Overlapping shoulder yoke and clasp; large legible fabric panels.
    m.profile((0,-.006,0),[(1.106,.172),(1.155,.171),(1.197,.157)],'Cloth',16,ell=(1,.91),smooth=True)
    m.tube([(-.30,-.155,1.006),(-.21,-.241,.966),(-.08,-.277,.928),(0,-.284,.918),(.08,-.277,.928),(.21,-.241,.966),(.30,-.155,1.006)],.012,'Bronze',6)
    # A split diamond clasp with the same arcane motif as the citadel architecture.
    m.block((0,-.285,.941),(.135,.045,.132),'Bronze',.018,angle=0)
    m.gem((0,-.318,.897),.042,.087,'Rune',rot=pi/4,n=4)
    for s in (-1,1):
        # Vertical seams, embroidery at hem and leather pouch.
        m.tube([(s*.18,-.222,.421),(s*.173,-.198,.58),(s*.16,-.213,.79),(s*.205,-.222,.91)],.010,'TeamTrim',6)
        m.block((s*.245,-.068,.655),(.137,.155,.154),'Leather',.027,angle=s*.18)
        m.block((s*.25,-.144,.674),(.082,.023,.028),'Bronze',.009)
        for i in range(2):
            x=s*(.107+.047*i)
            m.tube([(x-.016,-.282,.432),(x,-.287,.456),(x+.016,-.282,.432)],.0065,'Bronze',5)
    add(m,'Torso')

def head():
    m=Mesh('Head')
    # Rounded mineral-imp face, sculpted cheek masses and blunt chin; no human nose/beard.
    m.sphere((0,-.009,1.385),(.115,.114,.12),'FamiliarSkinDark',14,7)
    rings=[]; n=24
    for z,rx,ry,cy in [(1.165,.115,.105,-.017),(1.20,.205,.158,-.024),(1.285,.275,.194,-.009),(1.385,.286,.222,-.006),(1.485,.275,.229,.000),(1.575,.236,.194,.005),(1.65,.153,.136,.028),(1.681,.047,.047,.037)]:
        rings.append([(rx*cos(tau*i/n)*(1+.018*cos(tau*i/n*3)),cy+ry*sin(tau*i/n)*(0.74 if sin(tau*i/n)>0 else 1.0),z) for i in range(n)])
    m.rows(rings,'FamiliarSkin',smooth=True)
    # Paired curved horn/ear fins: define a different silhouette from a human or a cone-hatted gnome.
    for s in (-1,1):
        m.tube([(s*.241,-.086,1.438),(s*.305,-.071,1.462),(s*.349,-.018,1.518),(s*.389,.041,1.583),(s*.397,.075,1.628)],
               [.068,.070,.049,.026,.006],'FamiliarSkin',10)
        m.tube([(s*.276,-.129,1.445),(s*.332,-.052,1.492),(s*.377,.013,1.57)],
               [.037,.030,.008],'FamiliarSkinLight',8)
        # Eye recess is a dark, narrow asymmetric socket (distinct almond eyes with golden irises).
        m.sphere((s*.13,-.194,1.485),(.121,.053,.107),'FamiliarSkinDark',16,8)
        m.tube([(s*.036,-.209,1.548),(s*.098,-.227,1.580),(s*.17,-.224,1.582),(s*.232,-.185,1.548)],.021,'FamiliarSkin',9)
        # cheek ridge & small pigment spots
        for dx,dy,dz in [(0,0,0),(.034,.015,.006),(.070,.040,.020)]:
            m.sphere((s*(.112+dx),-.206+dy,1.34+dz),(.012,.007,.010),'FamiliarSkinDark',7,4)
    # Small muzzle, asymmetrical grin, tiny ivory fang; mouth reads as a creature, not a human.
    # Flattened, amphibian-like nasal ridge instead of a human button nose.
    m.sphere((0,-.212,1.394),(.051,.026,.033),'FamiliarSkin',12,7)
    for dx in (-.021,.021):
        m.sphere((dx,-.237,1.388),(.009,.006,.009),'FamiliarSkinDark',8,5)
    m.tube([(-.093,-.183,1.285),(-.050,-.213,1.277),(.009,-.224,1.273),(.071,-.200,1.282),(.100,-.177,1.294)],.010,'FamiliarLip',7)
    m.tube([(.065,-.208,1.290),(.065,-.213,1.310)], [.016,.003], 'FamiliarIvory',7)
    # Hood is an open, fitted back cowl with an elliptical aperture and a rounded off-centre crown.
    # Sections run from the opening (forward) to the back. The opening has a real inner lining/lip.
    rings=[]; n=24
    for y,rx,rz,cz,cx in [(-.142,.267,.258,1.442,0),(-.11,.319,.330,1.475,0),(-.012,.333,.349,1.49,.004),(.105,.310,.342,1.50,.017),(.204,.228,.273,1.49,.025),(.253,.098,.126,1.48,.035),(.263,.025,.035,1.47,.036)]:
        rings.append([(cx+rx*cos(tau*i/n),y+.012*sin(tau*i/n*2),cz+rz*sin(tau*i/n)+.013*cos(tau*i/n*3)) for i in range(n)])
    # Do not cap the aperture: outer shell starts with a thin bevel/inner lip.
    opening=rings[0]
    # Thick, curved opening and back cap.
    first=[(x*.965,y+.012,1.442+(z-1.442)*.965) for x,y,z in opening]
    m.rows([first]+rings,'TeamCloth',caps=False,smooth=True)
    m.add(rings[-1],[tuple(range(n))],'TeamCloth')
    # Continuous contrasting lip as a tailored seam, not a conical pointed hat.
    m.tube(opening,.016,'TeamTrim',7,True)
    # Forged circlet/crest mounted on the hood, offset on one side.
    m.tube([(-.24,-.135,1.635),(-.13,-.159,1.699),(0,-.163,1.713),(.13,-.148,1.694),(.244,-.12,1.644)],.016,'Bronze',7)
    m.gem((.023,-.16,1.684),.038,.073,'Rune',n=5)
    m.tube([(-.14,-.145,1.695),(-.13,-.146,1.726)],.010,'Patina',5)
    add(m,'Head')
    # Crescent-shaped soft fold at the crown: bound separately for secondary animation.
    m=Mesh('HoodFold')
    m.tube([(.035,.060,1.739),(.045,.101,1.813),(.082,.159,1.890),(.138,.225,1.931),(.203,.274,1.909),(.247,.301,1.865)],
           [.139,.128,.100,.066,.034,.007],'TeamCloth',12)
    m.tube([(.035,-.069,1.738),(.045,-.014,1.822),(.082,.071,1.900),(.138,.171,1.937),(.203,.240,1.910),(.247,.294,1.865)],.011,'TeamTrim',6)
    add(m,'HoodFold')
    # Eyes include polished iris, pupil and an off-centre reflection. Individual eye bones blink.
    for s,side in [(-1,'L'),(1,'R')]:
        m=Mesh('Eye'+side)
        x=s*.132; z=1.48
        m.sphere((x,-.236,z),(.103,.033,.083),'Sclera',16,8)
        # Elliptical iris; slit-like pupil and bronze amber colour, not giant black spheres.
        m.sphere((x+s*.006,-.267,z-.002),(.065,.018,.068),'FamiliarIris',16,8)
        m.sphere((x+s*.006,-.284,z-.002),(.043,.010,.056),'FamiliarPupil',12,7)
        m.sphere((x-.019,-.294,z+.029),(.014,.006,.013),'FamiliarGlint',8,5)
        m.sphere((x+.019,-.29,z-.027),(.006,.004,.007),'FamiliarGlint',7,4)
        add(m,'Eye'+side)

def mantle():
    m=Mesh('Mantle')
    # A draped short split back shawl, folded like textile and weighted separately.
    rows=[]; n=12
    for j,(z,w,y) in enumerate([(1.065,.235,.298),(.925,.286,.310),(.72,.333,.315),(.49,.325,.345),(.326,.310,.374)]):
        rows.append([(w*(2*i/(n-1)-1),y+.025*cos(i*pi*.82+j*.48),z+.022*sin(i*1.4+j*.5)+(.055 if j==4 and i>7 else 0)) for i in range(n)])
    front=[p for r in rows for p in r]; N=len(front)
    fs=[]
    for j in range(len(rows)-1):
        for i in range(n-1):
            f=(j*n+i,j*n+i+1,(j+1)*n+i+1,(j+1)*n+i)
            fs.extend([f,tuple(N+k for k in reversed(f))])
    rim=list(range(n))+[j*n+n-1 for j in range(1,len(rows))]+list(range(N-2,N-n-1,-1))+[j*n for j in range(len(rows)-2,0,-1)]
    for i,k in enumerate(rim):
        l=rim[(i+1)%len(rim)];fs.append((k,l,l+N,k+N))
    m.add(front+[(x,y+.018,z) for x,y,z in front],fs,'TeamCloth',True)
    for i in [0,n-1]: m.tube([r[i] for r in rows],.012,'TeamTrim',6)
    m.tube(rows[-1],.012,'Bronze',6)
    # Small embroidered sign visible from behind; do not add another texture or particle.
    m.tube([(0,.355,.80),(.079,.352,.70),(0,.375,.60),(-.079,.352,.70),(0,.355,.80)],.008,'TeamTrim',6)
    m.tube([(0,.366,.746),(0,.378,.647)],.008,'Bronze',6)
    add(m,'Mantle')

def limbs():
    for s,label in [(-1,'L'),(1,'R')]:
        m=Mesh('Sleeve'+label)
        sx=s*.302
        m.tube([(sx,0,1.063),(sx+s*.015,.002,.982),(s*.322,-.008,.839),(s*.322,-.01,.717)],[.13,.139,.116,.111],'TeamCloth',12)
        m.tube([(sx+s*.012,0,1.011),(sx+s*.012,0,.976)],[.144,.145],'TeamTrim',12)
        add(m,'Shoulder'+label)
        m=Mesh('Forearm'+label)
        m.tube([(s*.322,-.010,.776),(s*.326,-.015,.70),(s*.326,-.023,.595),(s*.327,-.026,.534)],[.104,.119,.135,.128],'TeamCloth',12)
        m.profile((s*.327,-.026,0),[(.525,.119),(.537,.136),(.56,.139),(.579,.13)],'TeamTrim',12,smooth=True)
        m.profile((s*.327,-.026,0),[(.541,.140),(.551,.140)],'Bronze',12)
        add(m,'Elbow'+label)
        m=Mesh('Hand'+label)
        # Three broad fingers plus a thumb: tapered living-stone digits.
        # Right hand lives at the staff grip; its pose keeps the shaft inside the palm.
        x=s*.327;y=-.026;z=.515
        if s==1:
            m.sphere((x-.034,y+.013,z),(.080,.074,.086),'FamiliarSkin',12,8)
            for dz in [-.052,0,.052]:
                m.tube([(x-.066,y-.010,z+dz),(x-.023,y-.061,z+dz),(x+.039,y-.045,z+dz),(x+.050,y+.002,z+dz)],
                       [.024,.026,.023,.019],'FamiliarSkinLight',7)
            m.tube([(x-.06,y+.054,z+.05),(x+.015,y+.063,z+.072),(x+.045,y+.021,z+.05)],[.031,.028,.023],'FamiliarSkin',8)
        else:
            m.sphere((x,y-.004,z-.044),(.098,.062,.084),'FamiliarSkin',14,8)
            for j in range(3):
                dx=(j-1)*.051
                end=z-.179+abs(j-1)*.014
                m.tube([(x+dx,y-.009,z-.079),(x+dx*1.25,y-.029,z-.132),(x+dx*1.3,y-.044,end)], [.031,.027,.018], 'FamiliarSkinLight',7)
                m.sphere((x+dx*1.3,y-.045,end),(.017,.020,.019),'FamiliarIvory',7,4)
            m.tube([(x+.061,y,z-.029),(x+.109,y-.036,z-.063),(x+.113,y-.047,z-.097)],[.035,.028,.019],'FamiliarSkin',8)
        add(m,'Hand'+label)

        m=Mesh('Thigh'+label)
        m.tube([(s*.15,.005,.525),(s*.161,.008,.422),(s*.166,.007,.233)],[.106,.102,.082],'Cloth',12)
        add(m,'Hip'+label)
        m=Mesh('Boot'+label)
        m.tube([(s*.166,.007,.279),(s*.169,.007,.205),(s*.17,.000,.122)],[.087,.096,.105],'Leather',12)
        # Bent, large-footed silhouette with three small toe ridges and bronze ankle buckle.
        m.sphere((s*.17,-.056,.092),(.124,.160,.092),'Leather',14,8)
        m.profile((s*.169,.007,0),[(.178,.10),(.19,.106),(.216,.102)],'TeamTrim',12)
        m.block((s*.17,-.09,.173),(.10,.038,.06),'Bronze',.010)
        for dx in [-.064,0,.064]:
            m.tube([(s*.17+dx,-.165,.072),(s*.17+dx,-.190,.082),(s*.17+dx,-.174,.095)],.012,'TeamTrim',6)
        add(m,'Knee'+label)

def build_rig(materials):
    global rig_mesh,weights
    rig_mesh=Mesh('FamiliarMesh');weights=[]
    robe();head();mantle();limbs()
    ob=rig_mesh.obj(materials)
    arm_data=bpy.data.armatures.new('FamiliarSkeleton')
    arm=bpy.data.objects.new('FamiliarSkeleton',arm_data)
    bpy.context.collection.objects.link(arm)
    arm.show_in_front=True
    bpy.ops.object.select_all(action='DESELECT'); arm.select_set(True);bpy.context.view_layer.objects.active=arm
    bpy.ops.object.mode_set(mode='EDIT')
    for name,(pos,parent) in BONES.items():
        b=arm_data.edit_bones.new(name)
        b.head=pos;b.tail=Vector(pos)+Vector((0,0,.12))
        if parent:b.parent=arm_data.edit_bones[parent]
    bpy.ops.object.mode_set(mode='OBJECT')
    groups={name:ob.vertex_groups.new(name=name) for name in BONES}
    # Skin both overlapping sleeve/boot sections to the same gradient near each joint.
    # Hard details remain bone-bound; soft elbows and knees interpolate between the two bones.
    for i,name in enumerate(weights):
        z=rig_mesh.v[i][2]
        pair=None
        for side in ('L','R'):
            if name in ('Shoulder'+side,'Elbow'+side) and .70<=z<=.80:
                pair=('Shoulder'+side,'Elbow'+side,(z-.70)/.10)
            elif name in ('Hip'+side,'Knee'+side) and .22<=z<=.30:
                pair=('Hip'+side,'Knee'+side,(z-.22)/.08)
        if pair:
            a,b,t=pair;t=t*t*(3-2*t)
            if t>0:groups[a].add([i],t,'REPLACE')
            if t<1:groups[b].add([i],1-t,'REPLACE')
        else:groups[name].add([i],1.0,'REPLACE')
    # Budget for the whole playable character including its separate live staff is 8.5k tris.
    bpy.ops.object.select_all(action='DESELECT');ob.select_set(True);bpy.context.view_layer.objects.active=ob
    decim=ob.modifiers.new('Game topology budget','DECIMATE');decim.ratio=.77;decim.use_collapse_triangulate=True
    bpy.ops.object.modifier_apply(modifier=decim.name)
    ob.parent=arm
    mod=ob.modifiers.new('Familiar deformation rig','ARMATURE');mod.object=arm
    bpy.ops.object.select_all(action='DESELECT');ob.select_set(True);arm.select_set(True);bpy.context.view_layer.objects.active=arm
    bpy.ops.export_scene.gltf(filepath=str(OUT/'arcane_familiar.glb'),export_format='GLB',use_selection=True,export_yup=True,export_animations=False,export_apply=False)
    ob.data.calc_loop_triangles()
    stats={'name':'arcane_familiar','vertices':len(ob.data.vertices),'triangles':len(ob.data.loop_triangles),'bones':len(BONES),'materials':len(ob.data.materials)}
    return ob,arm,stats

def first_person_staff(materials):
    # Keep the staff head and grip exactly aligned with CameraRig's live orb.
    # Replace the old four finger human hand, not the staff or viewmodel movement.
    old=refined_staff()
    m=Mesh('familiar_staff_fp')
    # All anatomy from the original builder is marked Skin/Cloth. Remove only those surfaces.
    # Copy geometry by reconstructing original face references in a compact vertex set.
    faces=[(f,mat,sm) for f,mat,sm in zip(old.f,old.m,old.sm) if mat not in ('Skin','Cloth')]
    used=sorted({i for f,_,_ in faces for i in f}); remap={v:i for i,v in enumerate(used)}
    m.v=[old.v[i] for i in used]
    m.f=[tuple(remap[i] for i in f) for f,_,_ in faces];m.m=[mat for _,mat,_ in faces];m.sm=[sm for _,_,sm in faces]
    m.sphere((-.050,.006,.015),(.066,.046,.070),'FamiliarSkin',14,8)
    for i in range(3):
        z=-.051+i*.051
        m.tube([(-.068,.002,z),(-.042,-.043,z),(.024,-.039,z),(.042,.006,z)],[.022,.024,.021,.017],'FamiliarSkinLight',8)
    m.tube([(-.074,.034,-.012),(-.035,.066,.007),(.024,.05,.039)],[.025,.024,.019],'FamiliarSkin',8)
    m.tube([(-.070,.008,-.025),(-.112,.041,-.091),(-.178,.094,-.171)],[.052,.071,.093],'TeamCloth',12)
    m.tube([(-.103,.04,-.081),(-.113,.046,-.098)],[.074,.078],'TeamTrim',12)
    ob=m.obj(materials)
    bpy.ops.object.select_all(action='DESELECT');ob.select_set(True);bpy.context.view_layer.objects.active=ob
    bpy.ops.export_scene.gltf(filepath=str(OUT/'familiar_staff_fp.glb'),export_format='GLB',use_selection=True,export_yup=True,export_animations=False,export_apply=True)
    ob.data.calc_loop_triangles()
    return ob,{'name':m.name,'vertices':len(ob.data.vertices),'triangles':len(ob.data.loop_triangles),'materials':len(ob.data.materials)}

def main():
    bpy.ops.object.select_all(action='SELECT');bpy.ops.object.delete(use_global=False)
    materials=make_materials()
    ob,arm,stats=build_rig(materials)
    staff,stats2=first_person_staff(materials)
    staff.location.x=2.1
    bpy.ops.object.select_all(action='DESELECT');arm.select_set(True);bpy.context.view_layer.objects.active=arm
    bpy.context.scene.render.engine='BLENDER_EEVEE_NEXT'
    bpy.ops.wm.save_as_mainfile(filepath=str(SRC/'familiar.blend'),compress=True)
    (SRC/'familiar_stats.json').write_text(json.dumps([stats,stats2],indent=2)+'\n')
    print(json.dumps([stats,stats2],indent=2))

if __name__=='__main__':main()
