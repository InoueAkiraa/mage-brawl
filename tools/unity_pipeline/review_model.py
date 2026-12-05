"""Actual Blender render of exported FBX; not a Unity/game screenshot.
Usage: blender -b -t 4 --python ... -- model.fbx output.png [texture-dir]
"""
import bpy,sys,math
from mathutils import Vector
from pathlib import Path
def main(model,output,texture_dir=None):
    bpy.ops.wm.read_factory_settings(use_empty=True)
    bpy.ops.import_scene.fbx(filepath=str(Path(model).resolve()))
    scene=bpy.context.scene
    meshes=[o for o in scene.objects if o.type=="MESH"]
    points=[o.matrix_world @ v.co for o in meshes for v in o.data.vertices]
    low=Vector(tuple(min(v[i] for v in points) for i in range(3)))
    hi=Vector(tuple(max(v[i] for v in points) for i in range(3)))
    center=(hi+low)*.5;size=max(hi-low)
    # Reconnect named, shared source PBR maps for review in Blender.
    mapping={"Sandstone":"sandstone","StoneLight":"sandstone","StoneDark":"sandstone","Slate":"slate",
             "Bronze":"bronze","Patina":"bronze","Wood":"wood","Leather":"wood","TeamCloth":"robe","TeamTrim":"robe",
             "CitadelAshlar":"hero_ashlar","CitadelTrim":"hero_ashlar","CitadelRecess":"hero_ashlar","ObservatoryPanel":"bronze","LibraryRockSurface":"library_rocksurface","GlacierMasonry":"glacier_strata","GlacierTrim":"glacier_strata","GlacierRecess":"glacier_strata","GlacierSnow":"glacier_snow","GlacierMountainBlue":"glacier_strata","GlacierMountainDark":"glacier_strata","Cloth":"cloth","Basalt":"slate","Bark":"wood","Moss":"moss","Leaf":"moss","LeafDark":"moss"}
    if texture_dir and (Path(texture_dir)/"citadel_relief_ashlar_albedo.png").is_file():
        mapping.update({"CitadelAshlar":"citadel_relief_ashlar","CitadelTrim":"citadel_relief_ashlar","CitadelRecess":"citadel_relief_ashlar"})
    for name in ("VolcanicRock","VolcanicMasonry","VolcanicTrim","VolcanicRecess","VolcanicAsh"):
        mapping[name]="volcanic_weathered"
    mapping.update({"VolcanicBronze":"bronze","VolcanicBanner":"robe","VolcanicCliffScan":"volcanic_cliffscan"})
    mapping.update({"ForestBark":"forest_ancient_bark","ForestBarkDark":"forest_ancient_bark","ForestBarkMoss":"forest_ancient_bark",
                    "ForestMasonry":"library_mosswall","ForestCarvedStone":"forest_weathered_paving","ForestRuinRecess":"library_mosswall",
                    "ForestMasonryMoss":"forest_moss_carpet","ForestBronze":"bronze","ForestLeafDeep":"forest_leaf_vein","ForestLeafGold":"forest_leaf_vein","ForestLeafSun":"forest_leaf_vein"})
    mapping["SkyMasonry"]="sky_limestone"
    for key in ("SkyCarvedStone","SkyCliff","SkyCliffDeep"):mapping[key]="sky_sandstone_weathered"
    mapping["SkyStratum"]="library_rocksurface"
    mapping.update({"GlacierSnow":"glacier_powder","GlacierStratifiedIce":"glacier_clear_ice","GlacierDeepIce":"glacier_clear_ice","GlacierFrostEdge":"glacier_glazed_ice"})
    mapping.update({"SkyMasonryMoss":"sky_masonry_moss","SkyIvySun":"forest_leaf_vein","SkyIvyShade":"forest_leaf_vein"})
    mapping.update({"SkyMoss":"moss","SkyRoot":"wood","SkyBronze":"bronze","SkyBanner":"robe"})
    for key in ("SanctuaryMasonry","SanctuaryTrim","SanctuaryRock"):mapping[key]="sanctuary_flagstone"
    mapping["SanctuaryRecess"]="sanctuary_lichen"
    mapping.update({"SanctuaryBronze":"bronze","SanctuaryBanner":"robe"})
    for key in ("MineralTeamWool","MineralBurgundy","MineralWoolShadow","MineralBinding"):mapping[key]="familiar_wool"
    for key in ("MineralLeather","MineralLeatherDark"):mapping[key]="familiar_leather"
    for key in ("MineralSkin","MineralSkinLight","MineralSkinDark"):mapping[key]="familiar_mineral"
    mapping.update({"StaffWood":"staff_heartwood","StaffBronze":"staff_bronze","StaffGoldEdge":"staff_goldedge","StaffPatina":"staff_patina",
                    "StaffLeather":"familiar_leather","StaffDarkLeather":"familiar_leather","StaffCloth":"familiar_wool"})
    for mat in bpy.data.materials:
        folder=Path(texture_dir) if texture_dir else None
        if mat.name in ("TempleRuneVoid","SanctuaryPortalCrystal","TrapRune","TrapCore","SanctuaryEmber"):
            # Blender preview receives the same element family as runtime;
            # runtime warning still uses the actual property block/charge.
            palette=[(1,.18,.018,1),(.09,.55,1,1),(1,.74,.12,1),(.85,.42,.09,1),(.08,.74,1,1),(.56,.13,1,1),(.18,1,.58,1),(1,.86,.35,1)]
            color=(.53,.10,1,1)
            if mat.name=="SanctuaryEmber":color=(1,.24,.02,1)
            if mat.name in ("TrapRune","TrapCore") and Path(model).stem.startswith("hero_sanctuary_obelisk_"):
                color=palette[int(Path(model).stem.rsplit("_",1)[1])]
            mat.use_nodes=True;bs=next((n for n in mat.node_tree.nodes if n.type=="BSDF_PRINCIPLED"),None)
            if bs:
                bs.inputs["Base Color"].default_value=color;bs.inputs["Emission Color"].default_value=color;bs.inputs["Emission Strength"].default_value=1.15
        if mat.name in ("TempleRuneFire","MoltenLava"):
            # Match the runtime's warm emissive material rather than FBX's
            # fallback turquoise rune color. This is Blender preview only.
            mat.use_nodes=True
            bs=next((n for n in mat.node_tree.nodes if n.type=="BSDF_PRINCIPLED"),None)
            if bs:
                orange=(1.,.14,.013,1)
                bs.inputs["Base Color"].default_value=orange
                bs.inputs["Emission Color"].default_value=orange
                bs.inputs["Emission Strength"].default_value=1.20
        if mat.name=="GlacierAlpineRock" and folder:
            # Use the actual exported vertex coverage (not a hand-colored concept).
            mat.use_nodes=True;nodes=mat.node_tree.nodes;links=mat.node_tree.links
            bs=next((n for n in nodes if n.type=="BSDF_PRINCIPLED"),None)
            rock=nodes.new("ShaderNodeTexImage");rock.image=bpy.data.images.load(str((folder/"glacier_alpine_rock_albedo.png").resolve()),check_existing=True)
            snow=nodes.new("ShaderNodeTexImage");snow.image=bpy.data.images.load(str((folder/"glacier_powder_albedo.png").resolve()),check_existing=True)
            attr=nodes.new("ShaderNodeVertexColor");attr.layer_name=next(iter(meshes[0].data.color_attributes)).name
            sep=nodes.new("ShaderNodeSeparateColor");links.new(attr.outputs["Color"],sep.inputs["Color"])
            mix=nodes.new("ShaderNodeMixRGB");links.new(sep.outputs["Red"],mix.inputs[0])
            links.new(rock.outputs["Color"],mix.inputs[1]);links.new(snow.outputs["Color"],mix.inputs[2]);links.new(mix.outputs[0],bs.inputs["Base Color"])
            bs.inputs["Roughness"].default_value=.89
            continue
        key=mapping.get(mat.name)
        if not key or not folder:continue
        mat.use_nodes=True;nodes=mat.node_tree.nodes;links=mat.node_tree.links
        bs=next((n for n in nodes if n.type=="BSDF_PRINCIPLED"),None)
        if not bs:continue
        for suffix in ("albedo","roughness","normal"):
            p=folder/f"{key}_{suffix}.png"
            if not p.exists():continue
            n=nodes.new("ShaderNodeTexImage");n.image=bpy.data.images.load(str(p.resolve()),check_existing=True)
            if suffix=="albedo":
                mix=nodes.new("ShaderNodeMixRGB");mix.blend_type="MULTIPLY";mix.inputs[0].default_value=1
                tint={"StaffLeather":(.32,.15,.12,1),"StaffDarkLeather":(.16,.10,.08,1),"MineralTeamWool":(.13,.22,.31,1),"MineralBurgundy":(.33,.13,.12,1),"MineralWoolShadow":(.22,.24,.27,1),"MineralBinding":(.66,.44,.22,1),"MineralLeather":(.44,.29,.17,1),"MineralLeatherDark":(.25,.16,.10,1),"MineralSkin":(.87,.94,.85,1),"MineralSkinLight":(1.07,1.08,.98,1),"MineralSkinDark":(.59,.73,.64,1),"TeamCloth":(.34,.23,.36,1),"TeamTrim":(.63,.49,.33,1),"StoneDark":(.67,.68,.72,1),
                      "SanctuaryRecess":(.49,.46,.57,1),"SanctuaryBronze":(.90,.62,.33,1),"SanctuaryBanner":(.48,.15,.27,1),
                      "SkyCliffDeep":(.59,.60,.72,1),"SkyBronze":(.88,.69,.39,1),"SkyBanner":(.78,.23,.13,1),
                      "ForestBarkDark":(.55,.43,.26,1),"ForestBarkMoss":(.58,.76,.30,1),"ForestLeafDeep":(.65,.81,.50,1),"ForestLeafGold":(.90,.74,.29,1),
                      "VolcanicBronze":(.90,.57,.32,1),"VolcanicBanner":(.65,.18,.10,1),"VolcanicRock":(.68,.67,.76,1),"VolcanicRecess":(.44,.43,.49,1),"Slate":(.77,.78,.84,1),"Sandstone":(.86,.83,.83,1),"Patina":(.52,.80,.72,1),"CitadelAshlar":(.90,.85,.78,1),"CitadelTrim":(1,.96,.86,1),"CitadelRecess":(.67,.66,.74,1)}.get(mat.name,(1,1,1,1))
                mix.inputs[2].default_value=tint;links.new(n.outputs["Color"],mix.inputs[1]);links.new(mix.outputs[0],bs.inputs["Base Color"])
            elif suffix=="roughness":
                n.image.colorspace_settings.name="Non-Color";links.new(n.outputs["Color"],bs.inputs["Roughness"])
            else:
                n.image.colorspace_settings.name="Non-Color";nn=nodes.new("ShaderNodeNormalMap");nn.inputs["Strength"].default_value=.35
                links.new(n.outputs["Color"],nn.inputs["Color"]);links.new(nn.outputs["Normal"],bs.inputs["Normal"])
        if mat.name.startswith("Staff") and (folder/f"{key}_metallicsmooth.png").exists():
            packed=nodes.new("ShaderNodeTexImage");packed.image=bpy.data.images.load(str((folder/f"{key}_metallicsmooth.png").resolve()),check_existing=True)
            packed.image.colorspace_settings.name="Non-Color"
            split=nodes.new("ShaderNodeSeparateColor");links.new(packed.outputs["Color"],split.inputs[0]);links.new(split.outputs["Red"],bs.inputs["Metallic"])
            invert=nodes.new("ShaderNodeMath");invert.operation="SUBTRACT";invert.inputs[0].default_value=1
            links.new(packed.outputs["Alpha"],invert.inputs[1]);links.new(invert.outputs[0],bs.inputs["Roughness"])
    bpy.ops.mesh.primitive_plane_add(size=size*200,location=(center.x,center.y,low.z-.008))
    floor=bpy.context.object;floor.name="Review background"
    material=bpy.data.materials.new("Studio slate");material.diffuse_color=(.085,.075,.105,1);material.use_nodes=True
    material.node_tree.nodes.get("Principled BSDF").inputs["Base Color"].default_value=(.085,.075,.105,1);floor.data.materials.append(material)
    def aim(obj,pt):obj.rotation_euler=(pt-obj.location).to_track_quat("-Z","Y").to_euler()
    bpy.ops.object.camera_add(location=center+Vector((size*2.3,-size*3.3,size*(3.8 if (hi.z-low.z)<size*.1 else 1.15))))
    camera=bpy.context.object;aim(camera,center+Vector((0,0,-size*.03)));camera.data.type="ORTHO";camera.data.ortho_scale=size*1.40;scene.camera=camera
    for name,offset,power,col,r in [("Warm sun",(2,-3,5),650,(1,.75,.48),3),("Cool rim",(-3,2,3),900,(.48,.72,1),2),("Soft fill",(-3,-3,2),200,(.86,.9,1),4)]:
        bpy.ops.object.light_add(type="AREA",location=center+Vector(offset)*size*.6)
        l=bpy.context.object;l.name=name;l.data.energy=power*size*size*.40;l.data.color=col;l.data.shape="DISK";l.data.size=size*r*.7;aim(l,center)
    scene.world=bpy.data.worlds.new("Review world");scene.world.color=(.17,.13,.20)
    scene.render.engine="CYCLES";scene.cycles.device="CPU";scene.cycles.samples=32
    scene.cycles.use_denoising=False;scene.render.resolution_x=620;scene.render.resolution_y=620;scene.render.resolution_percentage=100
    scene.view_settings.view_transform="AgX"
    scene.view_settings.exposure=-.45
    scene.render.image_settings.file_format="PNG";scene.render.filepath=str(Path(output).resolve())
    Path(output).parent.mkdir(parents=True,exist_ok=True)
    bpy.ops.render.render(write_still=True)
    print("BLENDER ASSET REVIEW",model,output,"bounds",list(low),list(hi),flush=True)
if __name__=="__main__":main(*sys.argv[sys.argv.index("--")+1:])
