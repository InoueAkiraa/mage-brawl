using System;
using System.Collections.Generic;
using System.Linq;
using BrawlArcano.Art;
using BrawlArcano.Core;
using UnityEngine;
using UnityEngine.Rendering;

namespace BrawlArcano.World {
    /// <summary>Concept-specific production layouts using real CC0 kit meshes, terrain
    /// ownership and destructible physical supports. No prop introduces an invisible collider.</summary>
    public sealed class BiomeDressing {
        readonly ArenaSpec spec;readonly ArtCatalog art;readonly ArenaRuntime arena;readonly Func<string,Mesh,Mesh> save;
        readonly System.Random rng;readonly Mesh arch;
        bool Forest=>spec.id=="forest";
        public BiomeDressing(ArenaSpec spec,ArtCatalog art,ArenaRuntime arena,Func<string,Mesh,Mesh> save){
            this.spec=spec;this.art=art;this.arena=arena;this.save=save;rng=new System.Random(Forest?65121:79425);arch=CitadelArch.Crown(save);
        }
        float Rand(float lo,float hi)=>Mathf.Lerp(lo,hi,(float)rng.NextDouble());
        string Pick(string prefix,int count)=>prefix+(rng.Next(1,count+1)).ToString("00");
        GameObject Group(string name,Transform parent,Vector3 position,float yaw=0){
            var o=new GameObject(name);o.transform.SetParent(parent,false);o.transform.position=position;o.transform.rotation=Quaternion.Euler(0,yaw,0);
            var ps=parent.lossyScale;o.transform.localScale=new Vector3(1/Mathf.Max(.001f,Mathf.Abs(ps.x)),1/Mathf.Max(.001f,Mathf.Abs(ps.y)),1/Mathf.Max(.001f,Mathf.Abs(ps.z)));return o;
        }
        GameObject Place(string key,Transform owner,Vector3 position,Vector3 size,float yaw=0,bool shadow=false,string replacement=null){
            var piece=Group("Biome · "+key,owner,position,yaw);
            var model=ArenaFactory.Fit(art,key,piece.transform,size);
            foreach(var r in model.GetComponentsInChildren<Renderer>(true)){
                if(!shadow)r.shadowCastingMode=ShadowCastingMode.Off;
                if(replacement!=null){
                    var mats=r.sharedMaterials;
                    for(int i=0;i<mats.Length;i++)if(mats[i]&&(mats[i].name.StartsWith("Library")||mats[i].name=="Sandstone"||mats[i].name=="Slate"))mats[i]=art.Material(replacement);
                    r.sharedMaterials=mats;
                }
            }
            if(key.StartsWith("lib_"))arena.libraryPlacements++;return piece;
        }
        TerrainTile Owner(float x,float z,IEnumerable<TerrainTile> set=null)=>(set??arena.terrain).OrderBy(t=>t.Distance(x,z)).First();
        Vector3 Ground(float x,float z,float offset=0)=>new Vector3(x,CitadelTerrain.HeightFor("forest",x,z)+offset,z);
        bool NearCover(Vector3 p,float extra=.55f)=>arena.structures.Any(s=>Vector2.Distance(new Vector2(p.x,p.z),new Vector2(s.spec.x,s.spec.z))<(s.spec.shape=="cyl"?s.spec.r:Mathf.Max(s.spec.w,s.spec.d)*.5f)+extra);
        bool NearSpawn(Vector3 p,float r)=>spec.spawns.Any(s=>Vector2.Distance(new Vector2(p.x,p.z),new Vector2(s.x,s.z))<r);
        StructureView Cover(string id)=>arena.structures.First(s=>s.spec.id==id);
        void Link(Transform parent,StructureView a,StructureView b,Color crystalColor) {
            // Both top stages must be present. The arch overhead is open geometry;
            // the two actual cover cylinders provide the collision in the play lane.
            var u=a.transform.position;var v=b.transform.position;
            var dir=v-u;dir.y=0;float span=dir.magnitude;
            var center=(u+v)*.5f;center.y=Mathf.Min(u.y+a.spec.h,v.y+b.spec.h)-.1f;
            float yaw=-Mathf.Atan2(dir.z,dir.x)*Mathf.Rad2Deg;
            var holder=Group("Architectural link • "+a.spec.id,parent,center,yaw);
            var crown=Group("Open voussoir vault",holder.transform,center,yaw);
            float scale=span/5.54f;
            crown.transform.localScale=new Vector3(scale,scale,1.15f);
            crown.AddComponent<MeshFilter>().sharedMesh=arch;
            var r=crown.AddComponent<MeshRenderer>();
            r.sharedMaterials=new[]{art.Material(Forest?"ForestMasonry":"SkyMasonry"),
                art.Material(Forest?"ForestCarvedStone":"SkyCarvedStone"),art.Material(Forest?"ForestBronze":"SkyBronze"),
                art.Material(Forest?"ForestRuinRecess":"SkyCliffDeep")};
            var linked=holder.AddComponent<LinkedArch>();linked.first=a;linked.second=b;linked.crown=crown;
            var keystone=center+Vector3.up*(scale*2.42f);
            var k=Place("rim_crystal",crown.transform,keystone,new Vector3(.52f,.96f,.52f),yaw);
            // A real keystone crystal marks the arch without filling its entrance.
            var spin=k.AddComponent<IdleOrbit>();spin.degreesPerSecond=8;
            if(Forest){
                Place("lib_root_cluster_01",crown.transform,center+new Vector3(0,scale*1.02f,0),new Vector3(1.15f,2.1f,.7f),yaw+25);
                var relic=Place("rim_crystal",crown.transform,center+Vector3.up*.65f,new Vector3(.85f,1.63f,.78f),yaw);
                relic.AddComponent<IdleOrbit>().degreesPerSecond=9;
                foreach(var st in new[]{a,b}){
                    var foot=st.transform.position+Vector3.forward*1.05f;
                    Place("lib_kay_rubble_half",st.ruin?st.ruin:st.visual,foot,new Vector3(2.0f,.42f,1.55f),yaw,false,"ForestMasonry");
                    Place("rim_crystal",st.lower?st.lower:st.visual,foot+Vector3.right*.5f+Vector3.up*.28f,new Vector3(.38f,.71f,.38f),yaw);
                }
            }else{
                for(int sign=-1;sign<=1;sign+=2){
                    var pt=center+dir.normalized*(span*.5f-.32f)*sign-Vector3.up*1.92f;
                    Place("lib_kay_banner_thin_blue",crown.transform,pt,new Vector3(.71f,2.25f,.155f),yaw);
                }
            }
        }
        void ForestRelic(Transform backdrop){
            var left=Cover("forest_gate_l");var right=Cover("forest_gate_r");
            // The two broken arch arms retain their own real structural parent.
            // The suspended relic requires BOTH supports to remain intact.
            foreach(var st in new[]{left,right}){
                float sign=st==left?1:-1;
                var point=st.transform.position+Vector3.right*(sign*1.13f)+Vector3.up*(st.spec.h-.13f);
                Place("forest_split_vault",st.top,point,new Vector3(3.18f,3.25f,1.45f),sign>0?0:180,true);
                var foot=st.transform.position+Vector3.forward*1.14f;
                Place("lib_kay_rubble_half",st.ruin,foot,new Vector3(1.7f,.34f,1.2f),sign*22,false,"ForestMasonry");
                Place("lib_root_cluster_02_01",st.lower,foot+Vector3.right*.30f,new Vector3(1.9f,.42f,1.4f),sign*35);
            }
            var center=(left.transform.position+right.transform.position)*.5f+Vector3.up*7.2f;
            var link=Group("The broken arcane reliquary",backdrop,center);
            var crown=Place("forest_reliquary",link.transform,center,new Vector3(2.42f,3.05f,2.12f));
            crown.AddComponent<IdleOrbit>().degreesPerSecond=10;
            var support=link.AddComponent<LinkedArch>();support.first=left;support.second=right;support.crown=crown;
            var light=Group("Verdant relic glimmer",crown.transform,center+Vector3.up*1.38f).AddComponent<Light>();
            light.type=LightType.Point;light.color=new Color(.25f,1f,.86f);light.intensity=1.1f;light.range=7f;light.shadows=LightShadows.None;
        }
        void ForestBuild(Transform backdrop){
            foreach(var st in arena.structures){
                var physicalOwner=Owner(st.spec.x,st.spec.z);
                st.transform.SetParent(physicalOwner.surface.transform,true);
                if(st.spec.kind=="bigtree"||st.spec.kind=="tree"){
                    var center=st.transform.position;float radius=st.spec.r;bool ancient=st.spec.id.StartsWith("forest_ancient_tree");
                    // The hero oak already has continuous sculpted roots.
                    if(ancient)continue;
                    int amount=st.spec.kind=="bigtree"&&!st.spec.@fixed?2:1;
                    for(int i=0;i<amount;i++){
                        float a=(i+.4f)*Mathf.PI*2/amount+Rand(-.3f,.3f);
                        var pt=center+new Vector3(Mathf.Cos(a),0,Mathf.Sin(a))*radius*.68f;
                        pt.y=CitadelTerrain.HeightFor("forest",pt.x,pt.z)-.13f;
                        float width=radius*1.25f;
                        Place(Pick("lib_root_cluster_02_",8),st.lower?st.lower:st.visual,pt,new Vector3(width,.42f+radius*.22f,width*.8f),a*Mathf.Rad2Deg);
                    }
                }else if(st.spec.id.StartsWith("forest_")||st.spec.kind=="boulder"){
                    var pos=st.transform.position;
                    var root=st.ruin?st.ruin:st.visual;
                    float radius=st.spec.r;
                    Place(Pick("lib_rock_moss_set_02_",7),root,pos+new Vector3(radius*.48f,-.12f,radius*.70f),new Vector3(1.1f,.39f,1.1f),Rand(0,360));
                    Place(Pick("lib_fern_02_",4),root,pos+new Vector3(-radius*.57f,-.05f,radius*.51f),new Vector3(.85f,.74f,.86f),Rand(0,360));
                }
            }
            ForestRelic(backdrop);
            Link(backdrop,Cover("forest_outer_l"),Cover("forest_side_l"),new Color(.4f,1,.8f));
            Link(backdrop,Cover("forest_side_r"),Cover("forest_outer_r"),new Color(.4f,1,.8f));
            var mushroomMesh=Fungi(save);
            // Glints of filtered sunlight on the open ceremonial court, not a screen overlay.
            var beam=CanopyBeam(save);
            for(int i=0;i<6;i++){
                var basePt=new Vector3(-6.6f+i*2.4f,.22f,-8.2f+i*.70f);
                var skyPt=basePt+new Vector3(-8.5f,18.5f,8.0f);
                var ray=Group("Filtered sunlight through canopy",backdrop,skyPt);
                var dv=basePt-skyPt;ray.transform.rotation=Quaternion.FromToRotation(Vector3.down,dv.normalized);
                ray.transform.localScale=new Vector3(1.12f+i*.18f,dv.magnitude,1.30f+i*.16f);
                ray.AddComponent<MeshFilter>().sharedMesh=beam;
                var ren=ray.AddComponent<MeshRenderer>();ren.sharedMaterial=art.Material("CanopyShaft");ren.shadowCastingMode=ShadowCastingMode.Off;ren.receiveShadows=false;
            }
            for(int i=0;i<48;i++){
                float a=i*Mathf.PI*2/48+Rand(-.08f,.08f);float r=Rand(7.0f,12.5f);
                var p=Ground(Mathf.Cos(a)*r,Mathf.Sin(a)*r,.025f);
                if(NearCover(p,.3f)||ForestGroundLayout.PathDistance(new Vector2(p.x,p.z))<1.35f)continue;
                float w=Rand(.33f,.65f);
                Place(i%8==0?Pick("lib_fern_02_",4):Pick("lib_grass_medium_02_",5),Owner(p.x,p.z).surface.transform,p,new Vector3(w,w*.66f,w),Rand(0,360));
            }
            // Art-directed pilgrim-path edges: mossy ledges, low root fingers,
            // ferns and amber fungi create foreground depth but no fake walls.
            for(int i=0;i<16;i++){
                float angle=(i+.4f)*Mathf.PI*2/16;float radius=Rand(5.9f,9.9f);
                var p=Ground(Mathf.Cos(angle)*radius,Mathf.Sin(angle)*radius,-.055f);
                if(NearCover(p,.55f)||NearSpawn(p,2.0f)||ForestGroundLayout.PathDistance(new Vector2(p.x,p.z))<1.35f)continue;
                var owner=Owner(p.x,p.z).surface.transform;
                Place(Pick("lib_rock_moss_set_02_",7),owner,p,new Vector3(Rand(.68f,1.55f),.26f,Rand(.62f,.95f)),Rand(0,360));
                Place(Pick("lib_fern_02_",4),owner,p+new Vector3(.35f,.10f,.22f),new Vector3(.84f,.68f,.73f),Rand(0,360));
                if(i%3==0)Place(Pick("lib_root_cluster_02_",8),owner,p+new Vector3(.22f,-.02f,-.18f),new Vector3(2.10f,.28f,.84f),angle*Mathf.Rad2Deg);
                var fungi=Group("Amber fungi at stone joints",owner,p+new Vector3(-.23f,.14f,.50f),Rand(0,360));
                fungi.transform.localScale=Vector3.one*Rand(.70f,1.14f);
                fungi.AddComponent<MeshFilter>().sharedMesh=mushroomMesh;
                fungi.AddComponent<MeshRenderer>().sharedMaterials=new[]{art.Material("MushroomStem"),art.Material("MushroomCap"),art.Material("MushroomGills")};
            }
            // Foreground planting groups follow the curved approach instead
            // of evenly scattering a ring of identical props. Keep low rocks
            // and flowers below the capsule step height.
            for(int sign=-1;sign<=1;sign+=2)for(int i=0;i<5;i++){
                float z=5.8f+i*1.43f;
                float center=ForestGroundLayout.NorthCenter(z);
                var p=Ground(center+sign*(2.25f+Rand(.1f,.85f)),z,-.04f);
                if(NearCover(p,.35f)||NearSpawn(p,2.0f))continue;
                var owner=Owner(p.x,p.z).surface.transform;
                Place(Pick("lib_rock_moss_set_02_",7),owner,p,new Vector3(Rand(.72f,1.32f),Rand(.16f,.23f),Rand(.58f,1.01f)),Rand(0,360));
                Place(Pick("lib_fern_02_",4),owner,p+new Vector3(sign*.45f,.06f,.27f),new Vector3(.86f,.64f,.90f),Rand(0,360));
                var fungi=Group("Golden caps by the woodland path",owner,p+new Vector3(-sign*.24f,.09f,-.38f),Rand(0,360));
                fungi.transform.localScale=Vector3.one*Rand(.50f,.82f);
                fungi.AddComponent<MeshFilter>().sharedMesh=mushroomMesh;fungi.AddComponent<MeshRenderer>().sharedMaterials=new[]{art.Material("MushroomStem"),art.Material("MushroomCap"),art.Material("MushroomGills")};
            }
            // Ground cover follows the same terrain owners and collapses with its soil.
            for(int i=0;i<175;i++){
                float a=Rand(0,Mathf.PI*2);float r=Rand(11,39);
                var p=Ground(Mathf.Cos(a)*r,Mathf.Sin(a)*r,-.032f);
                if(NearSpawn(p,2.9f)||NearCover(p,.22f)||ForestGroundLayout.PathDistance(new Vector2(p.x,p.z))<.85f)continue;
                var owner=Owner(p.x,p.z).surface.transform;float scale=Rand(.66f,1.45f);
                string key=i%5==0?Pick("lib_fern_02_",4):i%3==0?Pick("lib_grass_medium_02_",5):Pick("lib_grass_medium_01_",17);
                Place(key,owner,p,new Vector3(scale,scale*Rand(.45f,.76f),scale),Rand(0,360));
                if(i%7==0){
                    var rock=p+new Vector3(.42f,0,-.36f);
                    Place(Pick("lib_rock_moss_set_02_",7),owner,rock,new Vector3(scale*.84f,.25f,scale*.72f),Rand(0,360));
                }
                if(i%8==0){
                    var g=Group("Amber woodland fungi",owner,p+new Vector3(.46f,.07f,.55f),Rand(0,360));g.transform.localScale=Vector3.one*Rand(.72f,1.25f);
                    g.AddComponent<MeshFilter>().sharedMesh=mushroomMesh;g.AddComponent<MeshRenderer>().sharedMaterials=new[]{art.Material("MushroomStem"),art.Material("MushroomCap"),art.Material("MushroomGills")};
                }
            }
            // Broken ruin blocks around the ritual court, flush with the physical floor.
            for(int i=0;i<32;i++){
                float a=i*Mathf.PI/16+Rand(-.07f,.07f),r=Rand(13.5f,15.6f);
                var p=Ground(Mathf.Cos(a)*r,Mathf.Sin(a)*r,-.05f);
                if(NearCover(p,1.25f)||NearSpawn(p,3)||Mathf.Min(Mathf.Abs(p.x),Mathf.Abs(p.z))<3.0f)continue;
                Place(i%3==0?"lib_kay_floor_tile_small_broken_A":"lib_kay_rubble_half",Owner(p.x,p.z).surface.transform,p,new Vector3(Rand(1.1f,2.0f),Rand(.19f,.42f),Rand(.55f,1.12f)),a*Mathf.Rad2Deg, false,"ForestMasonry");
            }
            // The clearing belongs to a continuous forested canyon, not a floating disc.
            // Outside the canonical arena this is scenic land below the kill plane at
            // the near gorge, with distant hills unreachable from the arena.
            var land=Group("Continuous woodland gorge and distant hills",backdrop,Vector3.zero);
            land.AddComponent<MeshFilter>().sharedMesh=ForestLandscape(save);
            var lr=land.AddComponent<MeshRenderer>();lr.sharedMaterials=new[]{art.Material("ForestEarth"),art.Material("ForestSoil"),art.Material("ForestMoss")};
            lr.shadowCastingMode=ShadowCastingMode.Off;
            // A seven-tree CC0-derived grove is one imported mesh rather
            // than seven isolated objects. Two depth rings preserve the
            // silhouette while reducing distant geometry and renderer count.
            for(int i=0;i<12;i++){
                float a=(i+.22f)*Mathf.PI*2/12+Rand(-.08f,.08f);float radius=i%2==0?Rand(60,76):Rand(83,108);
                var pos=new Vector3(Mathf.Cos(a)*radius,LandscapeHeight(radius,a),Mathf.Sin(a)*radius);
                Place("forest_grove_"+(i%2+1),backdrop,pos,new Vector3(Rand(30,42),Rand(20,29),Rand(17,24)),90-a*Mathf.Rad2Deg);
            }
            for(int i=0;i<6;i++){
                float a=(i+.53f)*Mathf.PI*2/6;float r=Rand(132,170);
                var pos=new Vector3(Mathf.Cos(a)*r,LandscapeHeight(r,a),Mathf.Sin(a)*r);
                Place("forest_grove_"+(i%2+1),backdrop,pos,new Vector3(Rand(39,52),Rand(22,32),Rand(22,31)),90-a*Mathf.Rad2Deg);
            }
            for(int i=0;i<10;i++){
                float a=i*Mathf.PI*2/10+Rand(-.13f,.13f);
                var p=new Vector3(Mathf.Cos(a)*46,LandscapeHeight(46,a)-.4f,Mathf.Sin(a)*46);
                Place("lib_rock_face_02",backdrop,p,new Vector3(11.0f,7.0f,3.2f),90-a*Mathf.Rad2Deg,false,"ForestEarth");
            }
        }
        void SkyLink(StructureView a,StructureView b,Transform backdrop){
            var p=a.transform.position;var q=b.transform.position;var dir=q-p;dir.y=0;
            float span=dir.magnitude,yaw=-Mathf.Atan2(dir.z,dir.x)*Mathf.Rad2Deg;
            var center=(p+q)*.5f;center.y=Mathf.Min(p.y+a.spec.h,q.y+b.spec.h)-.065f;
            var holder=Group("Carved suspended vault • "+a.spec.id,backdrop,center,yaw);
            var crown=Place("sky_carved_vault",holder.transform,center,new Vector3(span+.95f,span*.56f,1.50f),yaw,true);
            var link=holder.AddComponent<LinkedArch>();link.first=a;link.second=b;link.crown=crown;
        }
        void SkyBuild(Transform backdrop){
            var floors=arena.transform.Find("Walkable floor");var cascadeMesh=SkyCascade(save);
            for(int i=0;i<spec.floors.Length;i++){
                var f=spec.floors[i];var root=floors.Find("Floor "+i);
                var sectors=root.GetComponentsInChildren<TerrainTile>();bool moving=f.move!=null&&f.move.period>0;
                float radius=f.r;int count=moving?5:10;
                for(int j=0;j<count;j++){
                    float angle=j*Mathf.PI*2/count+.12f;var dir=new Vector3(Mathf.Cos(angle),0,Mathf.Sin(angle));
                    var rim=root.TransformPoint(dir*(radius-.46f));var tile=Owner(rim.x,rim.z,sectors);var owner=tile.surface.transform;
                    float depth=moving?Rand(3.6f,4.55f):Rand(6.5f,9.3f);var height=CitadelTerrain.HeightFor("sky",dir.x*(radius-.38f),dir.z*(radius-.38f));
                    // New closed, layered limestone geology with ivy leaves and
                    // roots hangs BELOW the active walking mesh.
                    var cliff=root.TransformPoint(dir*(radius-.16f)+Vector3.down*(depth-height+.14f));
                    float width=radius*(moving?Rand(1.08f,1.33f):Rand(.61f,.86f));
                    Place("sky_limestone_cliff_"+(1+j%2),owner,cliff,new Vector3(width,depth,1.95f),270-angle*Mathf.Rad2Deg);
                    if(j%2==0){
                        float length=moving?Rand(1.24f,2.10f):Rand(2.2f,3.6f);
                        var ivy=root.TransformPoint(dir*(radius+.11f)+Vector3.down*(length+.11f-height));
                        // All vegetation hangs under the walking lip and follows
                        // the exact physical sector on both moving and static islands.
                        Place("sky_hanging_ivy_"+(1+(j/2)%2),owner,ivy,new Vector3(moving?1.15f:1.65f,length,.47f),90-angle*Mathf.Rad2Deg,false);
                    }
                    if(!moving&&j%3==0){
                        var p=root.TransformPoint(dir*(radius-.73f)-Vector3.up*.77f);
                        Place("lib_kay_floor_foundation_front",owner,p,new Vector3(radius*.68f,.56f,1.12f),90-angle*Mathf.Rad2Deg,false,"SkyMasonry");
                    }
                    var ground=root.TransformPoint(dir*(radius-.97f)+Vector3.up*(CitadelTerrain.HeightFor("sky",dir.x*(radius-.97f),dir.z*(radius-.97f))+.015f));
                    if(!NearSpawn(ground,2.1f)&&!NearCover(ground,.49f)){
                        Place(Pick("lib_grass_medium_02_",5),owner,ground,new Vector3(.60f,.44f,.59f),Rand(0,360));
                        if(j%2==0)Place(Pick("lib_rock_moss_set_02_",7),owner,ground+Vector3.down*.055f+dir*.15f,new Vector3(.72f,.23f,.61f),Rand(0,360));
                        if(!moving&&j%2==0){
                            var tangent=new Vector3(-dir.z,0,dir.x);
                            var foot=ground+tangent*.47f+dir*.16f;
                            if(!NearCover(foot,.55f)&&!NearSpawn(foot,2.15f))
                                Place("lib_fern_02_"+(1+(i+j)%4).ToString("00"),owner,foot,new Vector3(.63f,.29f,.60f),90-angle*Mathf.Rad2Deg);
                        }
                    }
                }
                if(moving){
                    // Bearing mechanisms follow the same moving sector.
                    for(int sign=-1;sign<=1;sign+=2){
                        var side=new Vector3(-f.z,0,f.x).normalized*sign;
                        var p=root.position+side*(radius-.24f)-Vector3.up*2.05f;
                        var own=Owner(p.x,p.z,sectors).surface.transform;
                        var ring=Place("tower_orrery",own,p,new Vector3(2.1f,2.0f,2.1f),0);
                        ring.AddComponent<IdleOrbit>().degreesPerSecond=sign*9;
                    }
                }else{
                    // These streams drain from the sides, below the real floor;
                    // scenic water does not fabricate gameplay hazards.
                    float angle=Mathf.Atan2(f.z,f.x)+.70f;var dir=new Vector3(Mathf.Cos(angle),0,Mathf.Sin(angle));
                    var p=root.TransformPoint(dir*(radius+.36f)+Vector3.down*.26f);
                    var tile=Owner(p.x,p.z,sectors);var stream=Group("Falling spring • physical sector owner",tile.surface.transform,p,90-angle*Mathf.Rad2Deg);
                    stream.transform.localScale=new Vector3(Rand(.70f,1.08f),Rand(12.5f,16.5f),1);
                    stream.AddComponent<MeshFilter>().sharedMesh=cascadeMesh;var renderer=stream.AddComponent<MeshRenderer>();renderer.sharedMaterial=art.Material("SkyCascade");renderer.shadowCastingMode=ShadowCastingMode.Off;
                }
            }
            var staticSectors=arena.terrain.Where(t=>!t.GetComponentInParent<FloorMover>()).ToArray();
            foreach(var st in arena.structures){
                var p=st.transform.position;var owner=Owner(p.x,p.z,staticSectors);
                st.transform.SetParent(owner.surface.transform,true);
                float w=st.spec.shape=="cyl"?st.spec.r*2:st.spec.w;
                if(!owner.Contains(p.x,p.z)){
                    // Canonical overhanging columns keep their original physical
                    // covers, on narrow geological bosses BELOW the walking lip.
                    Place("sky_limestone_cliff_1",owner.surface.transform,p-Vector3.up*3.2f,new Vector3(w+1.0f,3.15f,w+1.05f),Rand(0,360));
                    Place("lib_kay_floor_foundation_corner",owner.surface.transform,p-Vector3.up*.54f,new Vector3(w+.38f,.51f,w+.38f),0,false,"SkyMasonry");
                }
            }
            // Real destructible windlass covers. A cable ends at the actual
            // moving tile; neither the line nor its gear creates traversable floor.
            foreach(var st in arena.structures.Where(s=>s.spec.id.StartsWith("sky_winch_"))){
                var carrier=arena.platforms.OrderBy(m=>Vector2.Distance(new Vector2(m.floor.x,m.floor.z),new Vector2(st.spec.x,st.spec.z))).First();
                var anchor=carrier.GetComponentsInChildren<TerrainTile>().OrderBy(t=>t.reinforced?1:0).ThenBy(t=>t.Distance(st.spec.x,st.spec.z)).First();
                var wheel=st.visual.GetComponentsInChildren<Transform>(true).FirstOrDefault(t=>t.name=="WinchWheelPivot");
                if(!wheel)throw new InvalidOperationException("Missing windlass wheel pivot");
                var cable=Group("Cable of the moving carrier",st.top,wheel.position).AddComponent<LineRenderer>();
                cable.useWorldSpace=true;cable.loop=false;cable.positionCount=17;cable.widthMultiplier=.065f;cable.sharedMaterial=art.Material("SkyRoot");
                cable.textureMode=LineTextureMode.Tile;cable.generateLightingData=true;cable.shadowCastingMode=ShadowCastingMode.Off;
                var motion=st.gameObject.AddComponent<SkyWinchMotion>();motion.owner=st;motion.carrier=carrier;motion.anchor=anchor;motion.wheel=wheel;
                motion.cable=cable;motion.rest=wheel.localRotation;
            }
            SkyLink(Cover("s13"),Cover("s14"),backdrop);
            for(int i=0;i<4;i++)SkyLink(Cover("sky_gate_"+i+"_l"),Cover("sky_gate_"+i+"_r"),backdrop);
            // Six districts, each composed in three depths and at a distinct
            // elevation. The near parts and aqueducts stay well beyond the
            // real crossing network; they never imply a route from a carrier.
            var azimuths=new[]{-12f,49f,108f,169f,232f,292f};
            var shoreLevels=new[]{7f,12f,3f,12f,6f,11f};
            for(int i=0;i<azimuths.Length;i++){
                for(int layer=0;layer<3;layer++){
                    float a=(azimuths[i]+(layer==1?(i%2==0?15:-15):layer==2?(i%2==0?-14:14):0)+Rand(-3,3))*Mathf.Deg2Rad;
                    int variant=(i+layer)%3;
                    float radius=layer==0?Rand(65,73):layer==1?Rand(93,110):Rand(133,164);
                    float width=layer==0?Rand(27,34):layer==1?Rand(34,44):Rand(39,53);
                    float depth=width*(variant==1?.53f:variant==2?.76f:.64f);
                    float h=layer==0?Rand(28,34):layer==1?Rand(30,39):Rand(36,48);
                    float shoreY=shoreLevels[i]+(layer==0?0:layer==1?Rand(14,19):Rand(29,36));
                    var direction=new Vector3(Mathf.Cos(a),0,Mathf.Sin(a));
                    var pos=direction*radius;
                    var island=Place("sky_scenic_island_"+(1+variant),backdrop,pos,new Vector3(width,h,depth),90-a*Mathf.Rad2Deg+Rand(-7,7));
                    var mouth=island.GetComponentsInChildren<Renderer>(true).Single(r=>r.name=="SkySpillwayMouth");
                    // Derive the landing altitude and fall origin from a real
                    // exported stone drain. Never approximate from whole-island height.
                    island.transform.position+=Vector3.up*(shoreY-mouth.bounds.center.y);
                    if((layer==0&&i%2==0)||(layer==1&&i%2==1)){
                        var outDir=mouth.bounds.center-island.transform.position;outDir.y=0;outDir.Normalize();
                        if(outDir.sqrMagnitude<.01f)outDir=-direction;
                        var opening=mouth.bounds.center+outDir*.38f+Vector3.up*.14f;
                        var stream=Group("Scenic waterfall • carved drain",island.transform,opening,90-Mathf.Atan2(outDir.z,outDir.x)*Mathf.Rad2Deg);
                        stream.transform.localScale=new Vector3(Mathf.Clamp(width*.062f,1.45f,2.75f),layer==0?Rand(20,28):Rand(27,37),1);
                        stream.AddComponent<MeshFilter>().sharedMesh=cascadeMesh;
                        var r=stream.AddComponent<MeshRenderer>();r.sharedMaterial=art.Material("SkyCascade");r.shadowCastingMode=ShadowCastingMode.Off;
                    }
                }
            }
            // One depth-clipped real density field replaces all 42 solid
            // cloud meshes. Only sky's presentation enables it.
            var sea=Group("Three-dimensional cloud sea • nonphysical",backdrop,Vector3.zero);
            sea.AddComponent<SkyCloudSea>().density=art.skyCloudVolume;
        }
        static Mesh SkyCascade(Func<string,Mesh,Mesh> save){
            var verts=new List<Vector3>();var uv=new List<Vector2>();var ids=new List<int>();
            for(int face=0;face<2;face++){
                var axis=face==0?Vector3.right:Vector3.forward;int start=verts.Count;
                for(int j=0;j<=12;j++){
                    float t=j/12f;float w=Mathf.Lerp(.44f,.67f,t)*(1-.36f*t*t);
                    var p=Vector3.down*t+Vector3.forward*(.06f*Mathf.Sin(t*8)+.08f*t);
                    verts.Add(p-axis*w);verts.Add(p+axis*w);uv.Add(new Vector2(0,t));uv.Add(new Vector2(1,t));
                    if(j>0){int i=start+2*j;ids.AddRange(new[]{i-2,i-1,i,i-1,i+1,i});}
                }
            }
            var m=new Mesh{name="Crossed tapered falling spring"};m.SetVertices(verts);m.SetUVs(0,uv);m.SetTriangles(ids,0);m.RecalculateNormals();m.RecalculateBounds();
            var bounds=m.bounds;bounds.Expand(new Vector3(10,1.6f,10));m.bounds=bounds; // vertex gust, still cosmetic
            return save("sky_falling_spring",m);
        }
        public void Build(Transform backdrop){if(Forest)ForestBuild(backdrop);else SkyBuild(backdrop);}
        static readonly float[] LandRadii={41.6f,44.5f,51,62,76,100,155,220,300};
        static readonly float[] LandHeights={-2.8f,-9.4f,-16.5f,-13.0f,-8,0,10,18,12};
        static float LandscapeHeight(float radius,float angle){
            int i=0;while(i<LandRadii.Length-2&&radius>LandRadii[i+1])i++;
            float height=Mathf.Lerp(LandHeights[i],LandHeights[i+1],Mathf.InverseLerp(LandRadii[i],LandRadii[i+1],radius));
            float rough=(Mathf.Sin(angle*9+radius*.091f)*1.25f+Mathf.Cos(angle*5-radius*.16f)*1.7f+Mathf.Sin(angle*3+radius*.047f)*2.2f);
            return height+rough*Mathf.SmoothStep(.25f,1.25f,(radius-41)/48)*(1+Mathf.Clamp01((radius-65)/90)*1.8f);
        }
        static Mesh ForestLandscape(Func<string,Mesh,Mesh> save){
            const int n=96;var v=new List<Vector3>();var uv=new List<Vector2>();var ids=new[]{new List<int>(),new List<int>(),new List<int>()};
            for(int ring=0;ring<LandRadii.Length;ring++)for(int j=0;j<n;j++){
                float a=j*Mathf.PI*2/n;float r=LandRadii[ring]+(ring==0?0:Mathf.Sin(a*7+ring*.73f)*1.1f+Mathf.Cos(a*13-ring*.31f)*.62f);
                var p=new Vector3(Mathf.Cos(a)*r,LandscapeHeight(LandRadii[ring],a),Mathf.Sin(a)*r);
                v.Add(p);uv.Add(new Vector2(p.x*.23f,p.z*.23f));
            }
            for(int ring=0;ring<LandRadii.Length-1;ring++)for(int j=0;j<n;j++){
                int a=ring*n+j,b=ring*n+(j+1)%n,c=a+n,d=b+n;
                int mat=ring<2?0:1; // coherent soil beyond the rocky ravine, no random wedge/checkerboard seams
                ids[mat].AddRange(new[]{a,b,c,b,d,c});
            }
            var m=new Mesh{name="Forest landscape · sculpted continuous gorge"};m.SetVertices(v);m.SetUVs(0,uv);m.subMeshCount=3;
            for(int i=0;i<3;i++)m.SetTriangles(ids[i],i);m.RecalculateNormals();m.RecalculateTangents();m.RecalculateBounds();
            return save("forest_landscape_context",m);
        }
        static Mesh CanopyBeam(Func<string,Mesh,Mesh> save){
            var v=new List<Vector3>();var uv=new List<Vector2>();var indices=new List<int>();
            for(int i=0;i<3;i++){
                float a=i*Mathf.PI/3;var x=new Vector3(Mathf.Cos(a),0,Mathf.Sin(a));
                int n=v.Count;v.AddRange(new[]{-x*.15f,x*.15f,-Vector3.up+x*.85f,-Vector3.up-x*.85f});
                uv.AddRange(new[]{new Vector2(0,0),new Vector2(1,0),new Vector2(1,1),new Vector2(0,1)});
                indices.AddRange(new[]{n,n+1,n+2,n,n+2,n+3});
            }
            var m=new Mesh{name="Crossed soft canopy sunbeam"};m.SetVertices(v);m.SetUVs(0,uv);m.SetTriangles(indices,0);m.RecalculateNormals();m.RecalculateBounds();
            return save("forest_canopy_lightshaft",m);
        }
        static Mesh Fungi(Func<string,Mesh,Mesh> save){
            var vertices=new List<Vector3>();var uv=new List<Vector2>();var ids=new[]{new List<int>(),new List<int>(),new List<int>()};
            void RingShape(Vector3 pos,float scale,(float r,float y)[] profile,int mat,float phase){
                const int sides=11;int start=vertices.Count;
                for(int i=0;i<profile.Length;i++)for(int j=0;j<sides;j++){
                    float a=(float)j/sides*Mathf.PI*2,rad=profile[i].r*scale*(1+.06f*Mathf.Sin(a*3+phase));
                    vertices.Add(pos+new Vector3(Mathf.Cos(a)*rad+profile[i].y*scale*.12f,profile[i].y*scale,Mathf.Sin(a)*rad));
                    uv.Add(new Vector2(j/(float)sides,i/(float)(profile.Length-1)));
                }
                for(int i=0;i<profile.Length-1;i++)for(int j=0;j<sides;j++){
                    int a=start+i*sides+j,b=start+i*sides+(j+1)%sides,c=a+sides,d=b+sides;
                    ids[mat].AddRange(new[]{a,c,b,b,c,d});
                }
            }
            for(int i=0;i<5;i++){
                float a=i*2.39996f,sc=1-i*.11f;var p=new Vector3(Mathf.Cos(a)*i*.12f,0,Mathf.Sin(a)*i*.12f);
                RingShape(p,sc,new[]{(.055f,0f),(.085f,.19f),(.059f,.40f),(.048f,.58f)},0,a);
                RingShape(p,sc,new[]{(.051f,.53f),(.24f,.57f),(.31f,.61f)},2,a);
                RingShape(p,sc,new[]{(.31f,.61f),(.27f,.695f),(.18f,.76f),(.014f,.805f)},1,a);
            }
            var m=new Mesh{name="Woodland foxfire mushrooms"};m.SetVertices(vertices);m.SetUVs(0,uv);m.subMeshCount=3;
            for(int i=0;i<3;i++)m.SetTriangles(ids[i],i);m.RecalculateNormals();m.RecalculateTangents();m.RecalculateBounds();
            return save("forest_fungi",m);
        }
    }
}
