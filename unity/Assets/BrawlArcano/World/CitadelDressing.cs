using System;
using System.Collections.Generic;
using System.Linq;
using BrawlArcano.Art;
using BrawlArcano.Core;
using UnityEngine;
using UnityEngine.Rendering;
namespace BrawlArcano.World {
    /// <summary>Reference-led kitbash; external sources are CC0 and already reduced,
    /// retextured and normalized in Blender. No extra collision hidden in decoration.
    /// Stage attachments and sector attachments disappear with their actual supports.</summary>
    public sealed class CitadelDressing {
        readonly ArtCatalog art;readonly ArenaRuntime arena;readonly Mesh crown;readonly System.Random rng=new System.Random(73541);
        public CitadelDressing(ArtCatalog art,ArenaRuntime arena,Func<string,Mesh,Mesh> save){this.art=art;this.arena=arena;this.crown=CitadelArch.Crown(save);}
        float Random(float a,float b)=>a+(b-a)*(float)rng.NextDouble();
        string Pick(string prefix,int count)=>prefix+(rng.Next(1,count+1)).ToString("00");
        GameObject Place(string key,Transform parent,Vector3 world,Vector3 size,float yaw=0,bool local=false,bool shadow=false){
            if(!art.Model(key))throw new InvalidOperationException("Required environment library model missing: "+key);
            var library=key.StartsWith("lib_");var mount=new GameObject((library?"Library · ":"Geology · ")+key);mount.transform.SetParent(parent,false);
            if(local){mount.transform.localPosition=world;mount.transform.localRotation=Quaternion.Euler(0,yaw,0);}
            else {mount.transform.position=world;mount.transform.rotation=Quaternion.Euler(0,yaw,0);}
            var g=ArenaFactory.Fit(art,key,mount.transform,size);
            foreach(var r in g.GetComponentsInChildren<Renderer>()){
                if(!shadow)r.shadowCastingMode=ShadowCastingMode.Off;
                if(key.StartsWith("citadel_cliff")||key.StartsWith("citadel_far_monument")){
                    var mats=r.sharedMaterials;
                    for(int i=0;i<mats.Length;i++)if(mats[i]){
                        if(mats[i].name=="LibraryRockSurface")
                            mats[i]=art.Material(key.StartsWith("citadel_far_monument")?"ObservatoryRockStrata":"CitadelCliff");
                        else if(key.StartsWith("citadel_far_monument")&&mats[i].name=="Slate")
                            mats[i]=art.Material("ObservatorySlate");
                    }
                    r.sharedMaterials=mats;
                }
                if(key.StartsWith("lib_kay_pillar")||key.StartsWith("lib_kay_wall_")||key.StartsWith("lib_kay_floor_foundation")){
                    var mats=r.sharedMaterials;
                    for(int i=0;i<mats.Length;i++)if(mats[i]&&(mats[i].name=="LibraryMasonry"||mats[i].name=="LibraryMossWall"))
                        mats[i]=art.Material(key.StartsWith("lib_kay_floor_foundation")?"CitadelCliff":"CitadelAshlar");
                    r.sharedMaterials=mats;
                }
            }
            if(library)arena.libraryPlacements++;
            return mount;
        }
        void Lantern(Transform parent,Vector3 position,bool light=false){
            // Original emissive amber wick fitted to the imported metal torch.
            var g=GameObject.CreatePrimitive(PrimitiveType.Cube);g.name="Amber lantern wick";
            g.transform.SetParent(parent,false);g.transform.localPosition=position;g.transform.localScale=new Vector3(.105f,.22f,.10f);
            var c=g.GetComponent<Collider>();c.enabled=false;if(Application.isPlaying)UnityEngine.Object.Destroy(c);else UnityEngine.Object.DestroyImmediate(c);
            g.GetComponent<Renderer>().sharedMaterial=art.Material("Amber");g.GetComponent<Renderer>().shadowCastingMode=ShadowCastingMode.Off;
            if(light){var l=g.AddComponent<Light>();l.type=LightType.Point;l.color=new Color(1,.49f,.19f);l.range=3.3f;l.intensity=1.6f;l.shadows=LightShadows.None;}
        }
        float Floor(float x,float z)=>CitadelTerrain.Height(x,z)+.05f;
        TerrainTile Owner(float x,float z)=>arena.terrain.OrderBy(t=>t.Distance(x,z)).First();
        Transform Sector(float x,float z)=>Owner(x,z).surface.transform;
        public void Structure(StructureView cover){
            var s=cover.spec;if(s.kind=="crystal")return;
            float w=s.shape=="cyl"?s.r*2:s.w,d=s.shape=="cyl"?s.r*2:s.d;
            var root=cover.visual;
            // Foundation layers are fitted close to the real cover. The roots and rubble
            // are small ground dressing, never another solid-looking player obstacle.
            var baseRoot=cover.ruin?cover.ruin:root;
            if(s.kind!="tower"){
                var p=Place(Pick("lib_rock_moss_set_01_",6),root,new Vector3(w*.41f,-.06f,-d*.38f),new Vector3(.83f,.32f,.64f),Random(0,360),true,true);
                p.transform.SetParent(baseRoot,true);
                if(rng.NextDouble()<.72){
                    var q=Place(Pick("lib_root_cluster_02_",8),root,new Vector3(-w*.37f,-.09f,d*.40f),new Vector3(1.38f,.30f,.82f),Random(0,360),true,true);
                    q.transform.SetParent(baseRoot,true);
                }
                if(rng.NextDouble()<.62){
                    var q=Place(Pick("lib_fern_02_",4),root,new Vector3(w*.45f,-.02f,d*.35f),new Vector3(.63f,.55f,.63f),Random(0,360),true);
                    q.transform.SetParent(baseRoot,true);
                }
            }
            if(s.kind=="statue"||s.kind=="column"||s.kind=="astral_buttress"){
                for(int sign=-1;sign<=1;sign+=2){
                    var weed=Place("moss_cluster",root,new Vector3(sign*w*.41f,-.035f,d*.40f),new Vector3(.65f,.28f,.52f),Random(0,360),true);
                    weed.transform.SetParent(baseRoot,true);
                    if(s.kind!="astral_buttress"){
                        var chips=Place("rubble_cluster",root,new Vector3(sign*w*.48f,-.015f,-d*.42f),new Vector3(.76f,.20f,.68f),Random(0,360),true,true);
                        chips.transform.SetParent(baseRoot,true);
                    }
                }
            }
            if(s.kind=="observatory_gate"){
                for(int sign=-1;sign<=1;sign+=2){
                    var banner=Place(sign<0?"lib_kay_banner_patternA_blue":"lib_kay_banner_patternC_blue",root,new Vector3(sign*1.92f,2.28f,-d*.5f-.04f),new Vector3(.92f,1.75f,.18f),0,true);
                    banner.transform.SetParent(cover.middle?cover.middle:root,true);
                    var sentinel=Place("lib_gothic_statue",root,new Vector3(sign*2.55f,.20f,-d*.5f-.08f),new Vector3(.66f,2.05f,.60f),180,true);
                    sentinel.transform.SetParent(cover.lower?cover.lower:root,true);
                    var torch=Place("lib_kay_torch_mounted",root,new Vector3(sign*1.28f,1.58f,-d*.5f-.12f),new Vector3(.30f,.68f,.22f),180,true);
                    Lantern(torch.transform,new Vector3(0,.43f,-.10f));
                    torch.transform.SetParent(cover.middle?cover.middle:root,true);
                }
            }else if(s.kind=="tower"){
                // The hero mesh includes carved pilasters and real bronze lantern
                // cages. No duplicate imported ornaments covering its silhouette.
                // Two shadowless warm accents illuminate the nearest portal faces.
                for(int i=0;i<4;i++){
                    float a=Mathf.PI*.25f+i*Mathf.PI*.5f;
                    var g=new GameObject("Observatory lantern bounce");g.transform.SetParent(root,false);
                    g.transform.localPosition=new Vector3(Mathf.Sin(a)*3.45f,3.65f,Mathf.Cos(a)*3.45f);
                    var l=g.AddComponent<Light>();l.type=LightType.Point;l.color=new Color(1f,.59f,.23f);l.range=5.0f;l.intensity=2.35f;l.shadows=LightShadows.None;
                    g.transform.SetParent(cover.middle?cover.middle:root,true);
                }
            }else if(s.kind=="shrine"||s.kind=="reliquary"){
                var c=Place("lib_kay_candle_triple",root,new Vector3(w*.25f,s.h*.40f,-d*.42f),new Vector3(.29f,.39f,.28f),0,true);
                c.transform.SetParent(cover.lower?cover.lower:root,true);
            }
        }
        public void FieldEcology(){
            // Moss accumulates in pockets at bases; the principal lanes and
            // ritual sigils stay clear. Reuse actual CC0 grass/fern/rock meshes
            // instead of a flat green texture or generic grass carpet.
            var random=new System.Random(69631);
            float Rand(float a,float b)=>a+(b-a)*(float)random.NextDouble();
            int placed=0;
            foreach(var st in arena.structures){
                var s=st.spec;
                if(s.kind=="tower"||s.kind=="crystal"||s.kind=="astral_buttress")continue;
                float r=s.shape=="cyl"?s.r:Mathf.Max(s.w,s.d)*.5f;
                for(int tries=0;tries<4&&placed<30;tries++){
                    float a=Rand(0,Mathf.PI*2);
                    var dir=new Vector3(Mathf.Sin(a),0,Mathf.Cos(a));
                    var p=st.transform.position+dir*(r+Rand(.25f,.65f));
                    float distance=ArenaMath.SurfaceDistance(s,p.x,p.z);
                    if(distance<.16f||distance>1.25f||new Vector2(p.x,p.z).magnitude<6.5f||
                       arena.structures.Any(other=>other!=st&&ArenaMath.SurfaceDistance(other.spec,p.x,p.z)<.20f))continue;
                    var owner=arena.terrain.FirstOrDefault(t=>t.Contains(p.x,p.z));
                    if(!owner)continue;
                    p.y=Floor(p.x,p.z)-.040f;
                    int v=random.Next(1,18);
                    var key="lib_grass_medium_01_"+v.ToString("00");
                    Place(key,owner.surface.transform,p,new Vector3(Rand(.31f,.49f),Rand(.23f,.38f),Rand(.31f,.48f)),a*Mathf.Rad2Deg);
                    if(placed%3==0){
                        var q=p+Vector3.Cross(Vector3.up,dir)*.28f;q.y=Floor(q.x,q.z)-.04f;
                        if(owner.Contains(q.x,q.z))
                            Place("lib_rock_moss_set_01_"+random.Next(1,7).ToString("00"),owner.surface.transform,q,new Vector3(.42f,.14f,.33f),Rand(0,360),shadow:true);
                    }
                    placed++;break;
                }
                if(placed>=30)break;
            }
        }
        void Vault(Transform owner,Vector3 position,float degrees,float height,float span=6.8f){
            var g=new GameObject("Arcade · carved imported piers and original vault");g.transform.SetParent(owner,false);
            g.transform.position=position;g.transform.rotation=Quaternion.Euler(0,degrees,0);
            float widthScale=span/6.04f;
            float pierHeight=height-3.02f*widthScale;
            for(int side=-1;side<=1;side+=2)
                Place("lib_kay_pillar_decorated",g.transform,new Vector3(side*2.77f*widthScale,0,0),new Vector3(1.30f*widthScale,pierHeight,1.2f),0,true);
            var ring=new GameObject("Open masonry arch");ring.transform.SetParent(g.transform,false);ring.transform.localPosition=Vector3.up*pierHeight;
            ring.transform.localScale=new Vector3(widthScale,widthScale,1);
            ring.AddComponent<MeshFilter>().sharedMesh=crown;
            var r=ring.AddComponent<MeshRenderer>();r.sharedMaterials=new[]{art.Material("CitadelAshlar"),art.Material("CitadelTrim"),art.Material("Bronze"),art.Material("CitadelRecess")};r.shadowCastingMode=ShadowCastingMode.Off;
        }
        void PerimeterGallery(Transform owner,Vector3 position,float degrees,int style,float height){
            // A district of interrupted galleries, not the same arch 20
            // times. Every piece is attached to the edge's physical sector;
            // these outboard silhouettes are never additional cover.
            var group=new GameObject("Perimeter gallery • "+(style==1?"sealed lancet":style==2?"collapsed curtain":"arched façade"));
            group.transform.SetParent(owner,false);group.transform.position=position;
            group.transform.rotation=Quaternion.Euler(0,degrees,0);
            if(style==1){
                Place("lib_kay_wall_archedwindow_gated",group.transform,Vector3.zero,new Vector3(7.65f,height,1.15f),0,true);
                for(int sign=-1;sign<=1;sign+=2)
                    Place("lib_kay_pillar",group.transform,new Vector3(sign*3.2f,0,0),new Vector3(.82f,height*.91f,1.23f),0,true);
            }else if(style==2){
                Place("lib_kay_wall_broken",group.transform,Vector3.zero,new Vector3(7.6f,height,1.05f),0,true);
                Place("lib_kay_wall_pillar",group.transform,new Vector3(-2.85f,0,-.05f),new Vector3(1.1f,height*1.10f,1.32f),0,true);
            }else{
                Place("lib_kay_wall_arched",group.transform,Vector3.zero,new Vector3(7.72f,height,1.36f),0,true);
                Place("lib_kay_pillar_decorated",group.transform,new Vector3(3.25f,0,0),new Vector3(1.06f,height*1.03f,1.30f),0,true);
            }
        }
        public void Exterior(Transform backdrop){
            // Outboard arches stand clearly beyond the playable disc. Their bases
            // are set into outcrops, not floating in space or fake walkable bridges.
            for(int i=0;i<20;i++){
                float a=(i+.28f)*Mathf.PI*2/20,deg=a*Mathf.Rad2Deg;
                var radial=new Vector3(Mathf.Sin(a),0,Mathf.Cos(a));
                float r=35.15f;var p=radial*r;p.y=Floor(radial.x*32.0f,radial.z*32.0f);
                var owner=Sector(radial.x*32.3f,radial.z*32.3f);
                int style=i%5;
                float wallHeight=style==2?Random(3.1f,4.35f):style==1?Random(5.7f,6.9f):
                    style==4?Random(6.15f,7.6f):Random(7.0f,9.5f);
                // Closed geological volumes with sediment courses, attached
                // roots and occasional luminous cliff inscriptions. Replace
                // the previous open scan shells and disconnected cones.
                var body=p-radial*1.10f;body.y=p.y-Random(8.6f,10.2f);
                Place(i%4==1?"citadel_cliff_glyph":"citadel_cliff_strata",owner,body,
                    new Vector3(Random(10.2f,11.65f),p.y-body.y-1.22f,6.8f),deg+180+Random(-4,4));
                var ledge=p-radial*.60f;ledge.y=p.y-2.0f;
                Place("lib_kay_floor_foundation_front_and_sides",owner,ledge,new Vector3(8.7f,1.15f,3.4f),deg);
                var arch=p;arch.y=p.y-.85f;
                if(style==0||style==3)Vault(owner,arch,deg,wallHeight,Random(6.8f,7.7f));
                else PerimeterGallery(owner,arch,deg,style,wallHeight);
                if(i%3==0){
                    var hanging=arch-radial*.56f;hanging.y+=wallHeight*.34f;
                    var tangential=new Vector3(Mathf.Cos(a),0,-Mathf.Sin(a));
                    hanging+=tangential*2.8f;
                    Place("lib_kay_banner_thin_blue",owner,hanging,new Vector3(.90f,2.75f,.18f),deg+180);
                }
                if(i%2==0){
                    var tangential=new Vector3(Mathf.Cos(a),0,-Mathf.Sin(a));
                    var rock=p-radial*1.62f+tangential*2.95f;rock.y=p.y-1.54f;
                    Place(Pick("lib_rock_moss_set_02_",7),owner,rock,new Vector3(1.25f,.52f,.90f),deg+Random(-25,25));
                    var vine=rock+radial*.35f;vine.y-=1.35f;
                    Place(Pick("lib_root_cluster_02_",8),owner,vine,new Vector3(1.18f,1.52f,.92f),deg+180);
                }
                if(i%4==0){
                    var fern=p-radial*1.7f;fern.y=Floor(fern.x,fern.z)-.05f;
                    Place(Pick("lib_fern_02_",4),Sector(fern.x,fern.z),fern,new Vector3(.75f,.63f,.75f),deg);
                }
            }
            // Distant monumental silhouettes at deliberate levels above and
            // below the horizon, not the previous repetition of empty cones.
            // Their nearest extent is well beyond the playable arena.
            for(int i=0;i<10;i++){
                float a=(i+.18f)*Mathf.PI*2/10+.22f;
                // Near/mid/far levels of a ruined astral city. Keep the
                // nearest foundation outside the playable radius while
                // making the existing architectural silhouettes legible.
                int layer=i%3,kind=(i*2+i/3)%3;
                float r=layer==0?57:layer==1?84:116;
                float h=layer==0?23:layer==1?26:31;
                float top=i%4==0?14.5f:i%4==1?5.5f:i%4==2?-3.5f:19.5f;
                var p=new Vector3(Mathf.Sin(a)*r,top-h*.45f,Mathf.Cos(a)*r);
                // Preserve the geological aspect ratio of the aqueduct,
                // observatory district and bastion rather than fitting all
                // three to identical silhouettes.
                float width=h*(kind==1?1.35f:kind==0?1.04f:.91f);
                float depth=h*(kind==1?.64f:kind==0?.75f:.86f);
                var g=Place("citadel_far_monument_"+(1+kind),backdrop,p,new Vector3(width,h,depth),a*Mathf.Rad2Deg+21);
                g.name="Distant monumental island • no gameplay collision "+i;
            }
        }
    }
}
