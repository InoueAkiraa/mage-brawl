"""Original parametric arcane spawn seal (no paid generation).
Blender: -b --factory-startup --python procedural_marker.py -- output_dir [radius]
The .blend remains editable; this generator is the versioned canonical source.
"""
import bpy,sys,math,json
from pathlib import Path
def main(folder,radius="1.1"):
    r=float(radius);assert .35<=r<=4,"radius outside game-ready envelope"
    output=Path(folder);output.mkdir(parents=True,exist_ok=True)
    bpy.ops.wm.read_factory_settings(use_empty=True)
    scene=bpy.context.scene;scene.unit_settings.system="METRIC";scene.unit_settings.scale_length=1
    def material(name,rgb,metal,rough):
        m=bpy.data.materials.new(name);m.use_nodes=True;m.diffuse_color=(*rgb,1)
        p=m.node_tree.nodes["Principled BSDF"];p.inputs["Base Color"].default_value=(*rgb,1);p.inputs["Metallic"].default_value=metal;p.inputs["Roughness"].default_value=rough
        return m
    bronze=material("Bronze",(.58,.31,.13),.65,.43)
    rune=material("Rune",(.12,.67,.61),.1,.46)
    # Each ring is a closed low-poly shallow inlay. XY horizontal; Z up; pivot at base.
    def ring(name,outer,inner,depth,mat,n=48):
        verts=[(math.cos(i*2*math.pi/n)*rad,math.sin(i*2*math.pi/n)*rad,z)
               for z in (0,depth) for rad in (outer,inner) for i in range(n)]
        faces=[]
        for i in range(n):
            j=(i+1)%n
            faces.extend([(2*n+i,2*n+j,3*n+j,3*n+i),(i,n+i,n+j,j),(i,j,2*n+j,2*n+i),(n+i,3*n+i,3*n+j,n+j)])
        mesh=bpy.data.meshes.new(name);mesh.from_pydata(verts,[],faces);mesh.update()
        obj=bpy.data.objects.new(name,mesh);scene.collection.objects.link(obj);mesh.materials.append(mat)
        uv=mesh.uv_layers.new(name="UVMap")
        for poly in mesh.polygons:
            for index in poly.loop_indices:
                co=mesh.vertices[mesh.loops[index].vertex_index].co;uv.data[index].uv=(co.x/(2*r)+.5,co.y/(2*r)+.5)
        return obj
    ring("Outer bronze border",r,r*.91,.016,bronze);ring("Inner arcane inscription",r*.81,r*.77,.018,rune)
    for i in range(8):
        a=i*math.pi/4
        # Tapered glyph facets. The glyphs form an original repeating compass, not imported logos.
        d=math.cos(a),math.sin(a);side=-d[1],d[0]
        pts=[(d[0]*rr*r+side[0]*width*r,d[1]*rr*r+side[1]*width*r,.019) for rr,width in [(.70,0),(.57,.035),(.62,0),(.57,-.035)]]
        m=bpy.data.meshes.new("Glyph");m.from_pydata(pts,[],[(0,1,2,3)]);m.update();o=bpy.data.objects.new("Directional glyph "+str(i),m);scene.collection.objects.link(o);m.materials.append(rune)
        uv=m.uv_layers.new();p=m.polygons[0]
        for j in p.loop_indices:
            co=m.vertices[m.loops[j].vertex_index].co;uv.data[j].uv=(co.x/(2*r)+.5,co.y/(2*r)+.5)
    for obj in scene.objects:obj.select_set(True)
    bpy.context.view_layer.objects.active=next(iter(scene.objects))
    bpy.ops.object.join();o=bpy.context.object;o.name="TrainingSeal"
    # Recalculate face normals for closed rings after merging; glyphs remain single-sided.
    bpy.ops.object.mode_set(mode="EDIT");bpy.ops.mesh.select_all(action="SELECT");bpy.ops.mesh.normals_make_consistent(inside=False);bpy.ops.object.mode_set(mode="OBJECT")
    o.data.calc_loop_triangles()
    assert len(o.data.loop_triangles)<=850 and o.data.uv_layers
    bpy.ops.wm.save_as_mainfile(filepath=str((output/"spawn_marker.blend").resolve()))
    bpy.ops.export_scene.fbx(filepath=str((output/"spawn_marker.fbx").resolve()),axis_forward="-Z",axis_up="Y",apply_unit_scale=True,
                            use_selection=True,object_types={"MESH"},add_leaf_bones=False,bake_anim=False)
    report={"triangles":len(o.data.loop_triangles),"radius_m":r,"pivot":"base center","materials":["Bronze","Rune"],"uv":True,"license":"LicenseRef-Original-Project"}
    (output/"spawn_marker.json").write_text(json.dumps(report,indent=2)+"\n");print("PROCEDURAL MARKER",report,flush=True)
if __name__=="__main__":main(*sys.argv[sys.argv.index("--")+1:])
