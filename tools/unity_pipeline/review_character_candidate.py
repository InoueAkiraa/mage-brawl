"""Read-only Blender inspection of an explicitly downloaded and licensed character.
Does not install add-ons or execute scripts from candidate .blend files.
This tool does not import unapproved models into the game.
"""
import bpy, sys, json
from pathlib import Path
from mathutils import Vector
def main(source,output,texture=''):
    src=Path(source).resolve();out=Path(output).resolve()
    bpy.ops.wm.read_factory_settings(use_empty=True)
    if src.suffix.lower()=='.blend':
        bpy.ops.wm.open_mainfile(filepath=str(src),use_scripts=False)
    elif src.suffix.lower()=='.fbx':bpy.ops.import_scene.fbx(filepath=str(src))
    elif src.suffix.lower() in ('.glb','.gltf'):bpy.ops.import_scene.gltf(filepath=str(src))
    else:raise ValueError(src)
    scene=bpy.context.scene
    for ob in scene.objects:
        if ob.type=='ARMATURE':
            ob.data.pose_position='REST';ob.hide_render=True
    meshes=[o for o in scene.objects if o.type=='MESH' and not o.hide_render and o.visible_get()]
    assert meshes
    stats=[]
    for o in meshes:
        o.data.calc_loop_triangles()
        stats.append({'name':o.name,'triangles':len(o.data.loop_triangles),'vertices':len(o.data.vertices),'uv':bool(o.data.uv_layers),'materials':[m.name if m else None for m in o.data.materials],
                      'bbox':[list(o.matrix_world@Vector(v)) for v in o.bound_box]})
    result={'name':src.name,'meshes':stats,'rigs':[{'name':o.name,'bones':[b.name for b in o.data.bones]} for o in scene.objects if o.type=='ARMATURE'],
        'animations':[a.name for a in bpy.data.actions]}
    out.with_suffix('.json').write_text(json.dumps(result,indent=2)+'\n')
    if texture:
        for o in meshes:
            if not o.data.materials:o.data.materials.append(bpy.data.materials.new("Source atlas"))
            for mat in o.data.materials:
                if not mat:continue
                mat.use_nodes=True;nodes=mat.node_tree.nodes;links=mat.node_tree.links
                bs=next((n for n in nodes if n.type=='BSDF_PRINCIPLED'),None)
                if bs:
                    tex=Path(texture).resolve()
                    if mat.name=='M_Goblin_Gear' and tex.with_name('T_Goblin_Gear.png').is_file():tex=tex.with_name('T_Goblin_Gear.png')
                    n=nodes.new('ShaderNodeTexImage');n.image=bpy.data.images.load(str(tex),check_existing=True)
                    links.new(n.outputs['Color'],bs.inputs['Base Color'])
    for o in list(scene.objects):
        if o.type in ('LIGHT','CAMERA'):bpy.data.objects.remove(o,do_unlink=True)
        elif o.type=='MESH' and o not in meshes:o.hide_render=True
    points=[o.matrix_world@v.co for o in meshes for v in o.data.vertices]
    lo=Vector(tuple(min(v[i] for v in points) for i in range(3)));hi=Vector(tuple(max(v[i] for v in points) for i in range(3)))
    center=(lo+hi)*.5;size=max(hi-lo)
    print('CANDIDATE',src.name,sum(x['triangles'] for x in stats),'triangles',len(result['rigs']),'rigs',len(result['animations']),'animations',flush=True)
    # Neutral studio shading, not a proprietary game's screenshots.
    bpy.ops.mesh.primitive_plane_add(size=size*20,location=(center.x,center.y,lo.z-size*.005))
    floor=bpy.context.object;mat=bpy.data.materials.new('review backdrop');mat.diffuse_color=(.085,.077,.071,1);floor.data.materials.append(mat)
    def aim(o,p):o.rotation_euler=(p-o.location).to_track_quat('-Z','Y').to_euler()
    bpy.ops.object.camera_add(location=center+Vector((size*1.9,-size*3.8,size*.8)))
    cam=bpy.context.object;aim(cam,center);cam.data.type='ORTHO';cam.data.ortho_scale=size*1.28;scene.camera=cam
    for offset,power,col,r in [((2,-3,4),650,(1,.85,.65),3),((-3,2,3),750,(.55,.75,1),2),((-3,-3,2),200,(.86,.9,1),4)]:
        bpy.ops.object.light_add(type='AREA',location=center+Vector(offset)*size*.6)
        l=bpy.context.object;l.data.energy=power*size*size*.42;l.data.color=col;l.data.size=size*r*.7;aim(l,center)
    scene.world=bpy.data.worlds.new('candidate studio');scene.world.color=(.22,.21,.19)
    scene.render.engine='CYCLES';scene.cycles.device='CPU';scene.cycles.samples=16;scene.cycles.use_denoising=False
    scene.render.resolution_x=480;scene.render.resolution_y=480;scene.render.resolution_percentage=100
    scene.render.image_settings.file_format='PNG';scene.render.filepath=str(out);scene.view_settings.view_transform='AgX'
    bpy.ops.render.render(write_still=True)
if __name__=='__main__':main(*sys.argv[sys.argv.index('--')+1:])
