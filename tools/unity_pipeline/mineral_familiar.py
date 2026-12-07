"""Adapt the user's selected ready-made CC0 Wizard Creation to Brawl Arcano.
Preserves source outfit/boots/hat topology and retargets its real bone weights.
The non-human head is adapted from the CC0 Wizard Lizard, with new eyes,
materials and arcane ornaments. No proprietary model and no Goblin avatar.
"""
from pathlib import Path
from math import sin,cos,pi,tau,atan2,sqrt
import sys,json,math,hashlib
import bpy
from mathutils import Vector
ROOT=Path(__file__).resolve().parents[2]
LIB=ROOT/'tools/unity_pipeline/third_party/character-library'
sys.path.insert(0,str(ROOT/'tools/art_pipeline'))
from models import Mesh,PALETTE,make_materials
sys.path.insert(0,str(ROOT/'tools/unity_pipeline'))
from convert_models import stats

PALETTE.update({
 'MineralTeamWool':('344957',0,.92),'MineralBurgundy':('644039',0,.91),
 'MineralWoolShadow':('252e35',0,.94),'MineralBinding':('b08a58',0,.85),
 'MineralLeather':('6b5040',0,.84),'MineralLeatherDark':('41342e',0,.86),
 'MineralSkin':('506655',0,.76),'MineralSkinLight':('73836a',0,.8),
 'MineralSkinDark':('344b43',0,.81),'MineralSocket':('201e20',0,.82),
 'MineralIris':('d79736',.06,.3),'MineralPupil':('191d1e',0,.22),
 'MineralGlint':('ffe0ab',0,.27),'MineralBronze':('9c7546',.7,.47),
 'MineralIvory':('e8d6a1',0,.5),'MineralAmulet':('61a4a5',.18,.35)
})
SOURCEMAP={'Spine':'Torso','Spine1':'Torso','Spine2':'Torso','Neck':'Torso','Head':'Head',
 'LeftShoulder':'Torso','LeftArm':'ShoulderR','LeftForeArm':'ElbowR','LeftHand':'HandR',
 'RightShoulder':'Torso','RightArm':'ShoulderL','RightForeArm':'ElbowL','RightHand':'HandL',
 'LeftUpLeg':'HipR','LeftLeg':'KneeR','LeftFoot':'FootR',
 'RightUpLeg':'HipL','RightLeg':'KneeL','RightFoot':'FootL'}
body=Mesh('Adapted Wizard Familiar')
weights=[];bones={};retained={}
def normalize(ws):
    ws={k:v for k,v in ws.items() if v>1e-6};total=sum(ws.values())
    return {k:v/total for k,v in ws.items()} if total else {'Torso':1.}
def blend(a,b,t):
    t=max(0,min(1,t));t=t*t*(3-2*t)
    return normalize({a:1-t,b:t})
def emit(m,bone):
    start=len(body.v);body.v.extend(m.v);body.f.extend(tuple(start+i for i in f) for f in m.f)
    body.m.extend(m.m);body.sm.extend(m.sm)
    weights.extend([bone(p) if callable(bone) else {bone:1.} for p in m.v])
def valid_sources():
    rows=json.loads((LIB/'source-lock.json').read_text())
    for row in rows:
        assert row['license']=='CC0-1.0'
        for f in row['files']:
            p=LIB/row['directory']/f['name']
            data=p.read_bytes()
            digest=hashlib.sha256(data).hexdigest()
            if digest!=f['sha256'] and b'\r\n' in data:
                # Windows Git autocrlf can alter locked text sidecars (LICENSE).
                fixed=data.replace(b'\r\n',b'\n')
                if hashlib.sha256(fixed).hexdigest()==f['sha256'] and len(fixed)==f['bytes']:
                    p.write_bytes(fixed);data=fixed;digest=f['sha256']
            assert p.stat().st_size==f['bytes'] and digest==f['sha256'],(p,p.stat().st_size,f['bytes'],digest,f['sha256'])
def vertex_weights(o,v):
    return {o.vertex_groups[g.group].name:g.weight for g in v.groups}
def add_faces(o,face_info,position,weight_func):
    start=len(body.v);ids={};polys=0
    for p,material,kind in face_info:
        face=[]
        for i in p.vertices:
            k=(i,kind)
            if k not in ids:
                coord=position(o.matrix_world@o.data.vertices[i].co,kind)
                ids[k]=len(body.v);body.v.append(tuple(coord))
                weights.append(normalize(weight_func(o,o.data.vertices[i],coord,kind)))
            face.append(ids[k])
        body.f.append(tuple(face));body.m.append(material);body.sm.append(p.use_smooth)
        polys+=len(face)-2
    return polys,len(body.v)-start
def wizard():
    bpy.ops.wm.read_factory_settings(use_empty=True)
    bpy.ops.import_scene.fbx(filepath=str(LIB/'wizard/wizzard_1.fbx'))
    o=bpy.data.objects['wizzard_man_1'];arm=next(x for x in bpy.context.scene.objects if x.type=='ARMATURE')
    def t(p,kind='body'):
        x,y,z=p
        x*=1.57;y*=1.61;z*=1.91
        if kind=='hat':
            # Narrow the original broad brim, tilt the silhouette and
            # drag the point to one side. Keep the original tailored mesh.
            x*=.89;y*=.90;z+=.082+.032*x
            x-=max(0,z-1.53)*.22
        return Vector((x,y,z))
    source={b.name:t(arm.matrix_world@b.head_local) for b in arm.data.bones}
    bones.update({
        'Root':((0,0,0),None),
        'Torso':(tuple(source['Spine1']),'Root'),
        'Head':(tuple(source['Head']),'Torso'),
        'HoodFold':((-.035,.012,1.62),'Head'),
        'EyeL':((-.175,-.236,1.345),'Head'),'EyeR':((.175,-.236,1.345),'Head'),
        'BrowL':((-.175,-.22,1.414),'Head'),'BrowR':((.175,-.22,1.414),'Head'),
        'Mantle':((0,.13,1.03),'Torso'),'CapeTip':((0,.27,.54),'Mantle'),
    })
    for side,old in [('L','Right'),('R','Left')]:
        for key,name,parent in [('Shoulder','Arm','Torso'),('Elbow','ForeArm','Shoulder'+side),
            ('Hand','Hand','Elbow'+side),('Hip','UpLeg','Root'),('Knee','Leg','Hip'+side),('Foot','Foot','Knee'+side)]:
            bones[key+side]=(tuple(source[old+name]),parent)
    # Detect source hat as its actual disconnected component, not a manually guessed texture color.
    adj=[[] for v in o.data.vertices]
    for e in o.data.edges:
        a,b=e.vertices;adj[a].append(b);adj[b].append(a)
    seen=set();hat=set()
    for v in o.data.vertices:
        if v.index in seen:continue
        q=[v.index];seen.add(v.index)
        for a in q:
            for b in adj[a]:
                if b not in seen:seen.add(b);q.append(b)
        zs=[(o.matrix_world@o.data.vertices[a].co).z for a in q]
        if min(zs)>.60 and max(zs)>.95:hat.update(q)
    assert len(hat)>200,len(hat)
    uv=o.data.uv_layers.active
    faces=[]
    for p in o.data.polygons:
        coords=[o.matrix_world@o.data.vertices[i].co for i in p.vertices]
        z=sum(v.z for v in coords)/len(coords)
        q=[uv.data[i].uv for i in p.loop_indices]
        cell=(int(sum(v.x for v in q)/len(q)*36),int(sum(v.y for v in q)/len(q)*6))
        is_hat=all(i in hat for i in p.vertices)
        if is_hat:
            mat='MineralWoolShadow' if cell==(19,2) and .69<z<.79 else 'MineralTeamWool'
            faces.append((p,mat,'hat'));continue
        # Remove beard, human face and eye geometry; hands/boots/robe remain.
        if cell in ((0,0),(1,1)) or (cell==(11,2) and z>.49):continue
        if cell==(11,2):mat='MineralSkin'
        elif cell==(20,2):mat='MineralWoolShadow'
        elif cell in ((24,0),(26,0),(27,0),(28,0)):mat='MineralLeather' if z<.20 else 'MineralLeatherDark'
        elif cell==(22,3):mat='MineralTeamWool'
        elif cell in ((26,3),(11,1)):mat='MineralTeamWool'
        else:mat='MineralBurgundy' if abs(sum(v.x for v in coords)/len(coords))>.15 and .26<z<.61 else 'MineralWoolShadow'
        faces.append((p,mat,'body'))
    def w(o,v,p,kind):
        if kind=='hat':return blend('Head','HoodFold',(p.z-1.57)/.21)
        raw={}
        for name,val in vertex_weights(o,v).items():
            mapped=SOURCEMAP.get(name,'Torso')
            raw[mapped]=raw.get(mapped,0)+val
        # Separate back drape flexes at the hem; don't disturb the original arm or hand weights.
        if p.y>.18 and abs(p.x)<.28 and .34<p.z<1.08 and raw.get('Torso',0)>.55:
            cape=blend('Mantle','CapeTip',(.72-p.z)/.39);strength=min(.85,(p.y-.18)*7)
            raw={k:v*(1-strength) for k,v in normalize(raw).items()}
            for k,val in cape.items():raw[k]=raw.get(k,0)+val*strength
        return raw
    n,verts=add_faces(o,faces,t,w);retained['wizardSourceTriangles']=n;retained['wizardSourceVertices']=verts
    # Sample the source brim: trim follows real vertices, no floating primitive.
    points=[t(o.matrix_world@o.data.vertices[i].co,'hat') for i in hat]
    points=[p for p in points if p.z<1.57]
    rim=[]
    for j in range(32):
        a=tau*j/32
        def score(p):
            rad=sqrt(p.x*p.x+p.y*p.y)
            angle=abs(atan2(sin(atan2(p.y,p.x)-a),cos(atan2(p.y,p.x)-a)))
            return rad-angle*.9-.07*max(0,p.z-1.55)
        p=max(points,key=score)
        if not rim or (p-rim[-1]).length>.014:rim.append(p+Vector((cos(a)*.008,sin(a)*.008,.006)))
    if len(rim)>10 and (rim[0]-rim[-1]).length>.006:
        m=Mesh('Stitched brim');m.tube(rim+[rim[0]],.009,'MineralBinding',6);emit(m,'Head')
    # The old beard also masked the front neckline. Replace that opening
    # with a sculpted layered shoulder scarf, fitted to the ready garment.
    m=Mesh('Layered spellmantle');rings=[];n=32
    for j,(rx,ry,z) in enumerate([(.128,.140,1.155),(.187,.184,1.105),(.265,.238,1.017),(.288,.267,.957)]):
        ring=[]
        for i in range(n):
            a=tau*i/n;f=max(0,-sin(a));r=.008*sin(a*6+j)
            ring.append(((rx+r)*cos(a),(.006+(ry+r)*sin(a)),z-.093*f*(j/3)**1.5+.016*cos(a*5)*(j/3)))
        rings.append(ring)
    m.rows(rings,'MineralTeamWool',caps=False,smooth=True)
    m.tube(rings[-1]+[rings[-1][0]],.009,'MineralBinding',6)
    m.tube(rings[0]+[rings[0][0]],.012,'MineralWoolShadow',6)
    # Deep, antique gold closure with an independent faceted stone.
    z=.990;yy=-.265
    def dia(y,rx,rz):return [(-rx,y,z),(0,y,z+rz),(rx,y,z),(0,y,z-rz)]
    m.rows([dia(yy,.052,.068),dia(yy-.023,.071,.085),dia(yy-.045,.057,.069)],'MineralBronze')
    m.rows([dia(yy-.049,.043,.052),dia(yy-.071,.026,.034)],'MineralAmulet')
    emit(m,'Torso')
    m=Mesh('Original belt insignia')
    def front(x,z):
        candidates=[Vector(v) for v in body.v[:verts] if (v[0]-x)**2+(v[2]-z)**2<.065**2]
        return min((p.y for p in candidates),default=-.24)-.014
    yy=front(0,.62)
    m.block((0,yy,.62),(.114,.034,.082),'MineralBronze',.011)
    m.block((0,yy-.022,.62),(.069,.014,.047),'MineralLeatherDark',.006)
    m.tube([(-.026,yy-.036,.622),(.03,yy-.036,.622)],.006,'MineralBronze',6)
    # A small repeated geometric sign near the hem, no floating full-body line.
    for i in range(3):
        z=.37+i*.068;x=.035-.026*i
        pts=[(x-.039,front(x-.039,z),z),(x,front(x,z+.028),z+.028),(x+.043,front(x+.043,z),z)]
        m.tube(pts,.005,'MineralBinding',5)
    emit(m,'Torso')
    print('READY WIZARD RETAINED',n,'triangles',verts,'vertices',flush=True)

def lizard():
    # Never execute a downloaded .blend's embedded scripts.
    bpy.ops.wm.open_mainfile(filepath=str(LIB/'lizard/wizard-lizard.blend'),use_scripts=False)
    o=bpy.data.objects['lizard'];uv=o.data.uv_layers.active
    headnames=('head','jaw','nose','neck','cheek','eye')
    def influence(v,names):
        return sum(x.weight for x in v.groups if o.vertex_groups[x.group].name.split('.')[0] in names)
    faces=[]
    for p in o.data.polygons:
        vs=[o.data.vertices[i] for i in p.vertices]
        if any(influence(v,('tongue',))>.28 for v in vs):continue
        if min(influence(v,headnames) for v in vs)<.38:continue
        center=sum((o.matrix_world@v.co for v in vs),Vector())/len(vs)
        if center.z<1.49:continue
        eye=sum(influence(v,('eye',)) for v in vs)/len(vs)
        mat='MineralSkinDark' if eye>.60 else 'MineralSkin'
        if center.z<1.73 and center.y<-.24:mat='MineralSkinDark'
        if eye>.60:
            # The source eyeballs are kept as sockets, new expressive eyes lie inside.
            mat='MineralSocket'
        faces.append((p,mat,'head'))
    def t(p,kind):
        x,y,z=p
        return Vector((x*.84,y*.58-.045,(z-1.535)*.795+1.075))
    n,verts=add_faces(o,faces,t,lambda *args:{'Head':1.})
    retained['lizardSourceTriangles']=n;retained['lizardSourceVertices']=verts
    # Source-derived nonhuman head now has two exaggerated, forward-facing eyes.
    for s,label in [(-1,'L'),(1,'R')]:
        x=s*.175;y=-.237;z=1.345
        m=Mesh('Wide expressive eye '+label)
        m.sphere((x,y,z),(.106,.073,.102),'MineralIvory',24,10)
        m.sphere((x-s*.015,y-.064,z+.004),(.049,.020,.054),'MineralIris',22,9)
        m.sphere((x-s*.016,y-.080,z+.005),(.031,.010,.040),'MineralPupil',18,8)
        m.sphere((x-s*.031,y-.089,z+.028),(.014,.005,.014),'MineralGlint',10,6)
        emit(m,'Eye'+label)
        m=Mesh('Mineral upper eyelid '+label)
        m.tube([(x-s*.095,y+.012,z+.032),(x-s*.065,y-.032,z+.088),(x+s*.004,y-.051,z+.104),(x+s*.076,y-.012,z+.082),(x+s*.106,y+.007,z+.015)],
                 [.018,.022,.023,.022,.015],'MineralSkinDark',8)
        emit(m,'Brow'+label)
    # Non-human stone throat, trims the neck cut with an original sculpt.
    m=Mesh('Mineral collar');m.profile((0,-.006,0),[(.995,.084),(1.065,.10),(1.135,.111)],'MineralSkinDark',18,ell=(1,.92),smooth=True);emit(m,'Head')
    print('READY LIZARD HEAD RETAINED',n,'triangles',verts,'vertices',flush=True)

def main(target,report):
    valid_sources();target,report=Path(target),Path(report);target.mkdir(parents=True,exist_ok=True)
    wizard();lizard();bpy.ops.wm.read_factory_settings(use_empty=True)
    materials=make_materials();ob=body.obj(materials);uv=ob.data.uv_layers.active
    # Replace the source's solid-color palette UV with proper repeated PBR surface UVs.
    for p in ob.data.polygons:
        n=p.normal;axis=max(range(3),key=lambda i:abs(n[i]));name=ob.data.materials[p.material_index].name
        for li in p.loop_indices:
            v=ob.data.vertices[ob.data.loops[li].vertex_index].co
            q=(v.x,v.y) if axis==2 else ((v.y,v.z) if axis==0 else (v.x,v.z))
            uv.data[li].uv=(q[0]*2.4,q[1]*2.4)
    arm_data=bpy.data.armatures.new('MineralFamiliarRig');arm=bpy.data.objects.new('MineralFamiliarRig',arm_data);bpy.context.collection.objects.link(arm)
    bpy.context.view_layer.objects.active=arm;arm.select_set(True);bpy.ops.object.mode_set(mode='EDIT')
    for name,(pos,parent) in bones.items():
        b=arm_data.edit_bones.new(name);b.head=pos;b.tail=Vector(pos)+Vector((0,0,.12))
        if parent:b.parent=arm_data.edit_bones[parent]
    bpy.ops.object.mode_set(mode='OBJECT')
    groups={name:ob.vertex_groups.new(name=name) for name in bones}
    for i,ws in enumerate(weights):
        assert abs(sum(ws.values())-1)<1e-5,(i,ws)
        for name,val in ws.items():groups[name].add([i],val,'REPLACE')
    bpy.ops.object.select_all(action='DESELECT');ob.select_set(True);bpy.context.view_layer.objects.active=ob
    tri=ob.modifiers.new('Stable game triangles','TRIANGULATE');bpy.ops.object.modifier_apply(modifier=tri.name)
    # Source faces can have tiny zero-area triangles; remove them before validating/exporting.
    import bmesh
    bm=bmesh.new();bm.from_mesh(ob.data)
    bad=[f for f in bm.faces if f.calc_area()<1e-10]
    if bad:bmesh.ops.delete(bm,geom=bad,context='FACES_ONLY')
    bm.to_mesh(ob.data);bm.free();ob.data.update()
    ob.data.calc_loop_triangles()
    if len(ob.data.loop_triangles)>14500:
        dec=ob.modifiers.new('Game topology budget','DECIMATE');dec.ratio=14500/len(ob.data.loop_triangles);dec.use_collapse_triangulate=True;bpy.ops.object.modifier_apply(modifier=dec.name)
    ob.parent=arm;mod=ob.modifiers.new('Adapted original skin','ARMATURE');mod.object=arm
    bpy.context.scene.unit_settings.system='METRIC';before=stats()
    out=target/'hero_mineral_familiar.fbx'
    bpy.ops.export_scene.fbx(filepath=str(out),use_selection=False,object_types={'MESH','ARMATURE'},axis_forward='-Z',axis_up='Y',apply_unit_scale=True,add_leaf_bones=False,bake_anim=False,use_mesh_modifiers=True,path_mode='AUTO')
    bpy.ops.wm.read_factory_settings(use_empty=True);bpy.ops.import_scene.fbx(filepath=str(out));after=stats()
    assert before['triangles']==after['triangles'],(before['triangles'],after['triangles'])
    assert before['bones']==after['bones']==sorted(bones),(before['bones'],after['bones'])
    assert after['degenerate_triangles']==0 and after['unweighted_vertices']==0 and after['triangles']<=14500,after
    assert retained['wizardSourceTriangles']>2700 and retained['lizardSourceTriangles']>1500,retained
    report.write_text(json.dumps([{'output':out.name,**after,**retained,'roundtrip':'pass'}],indent=2)+'\n')
    print('ADAPTED FAMILIAR PASS',out,after['triangles'],len(after['bones']),flush=True)
if __name__=='__main__':
    try:
        main(*sys.argv[sys.argv.index('--')+1:])
    except Exception:
        import traceback
        traceback.print_exc()
        raise
