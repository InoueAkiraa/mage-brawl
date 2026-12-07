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
            // Sink masonry into the ground sheet: rubble berm, roots, moss and
            // chips wrap the plinth so pieces feel grown into the sanctuary,
            // never dropped onto a clean flagstone plane.
            var baseRoot=cover.ruin?cover.ruin:root;
            int skirts=s.kind=="tower"?6:4;
            for(int i=0;i<skirts;i++){
                float a=i*Mathf.PI*2f/skirts+Random(-.2f,.2f);
                float rx=Mathf.Sin(a)*(w*.48f+Random(.05f,.22f));
                float rz=Mathf.Cos(a)*(d*.48f+Random(.05f,.22f));
                var berm=Place("rubble_cluster",root,new Vector3(rx,-.12f-Random(0f,.06f),rz),
                    new Vector3(Random(.7f,1.15f),Random(.18f,.34f),Random(.55f,.95f)),a*Mathf.Rad2Deg+Random(-20,20),true,true);
                berm.transform.SetParent(baseRoot,true);
            }
            if(s.kind!="tower"){
                var p=Place(Pick("lib_rock_moss_set_01_",6),root,new Vector3(w*.41f,-.08f,-d*.38f),new Vector3(.95f,.36f,.72f),Random(0,360),true,true);
                p.transform.SetParent(baseRoot,true);
                var q=Place(Pick("lib_root_cluster_02_",8),root,new Vector3(-w*.37f,-.11f,d*.40f),new Vector3(1.55f,.34f,.92f),Random(0,360),true,true);
                q.transform.SetParent(baseRoot,true);
                if(rng.NextDouble()<.78){
                    var climb=Place(Pick("lib_root_cluster_02_",8),root,new Vector3(w*.22f,Random(.15f,.55f),-d*.46f),
                        new Vector3(Random(.55f,.9f),Random(.9f,1.45f),Random(.4f,.7f)),Random(-25,25),true);
                    climb.transform.SetParent(cover.lower?cover.lower:baseRoot,true);
                }
                if(rng.NextDouble()<.7){
                    var fern=Place(Pick("lib_fern_02_",4),root,new Vector3(w*.45f,-.02f,d*.35f),new Vector3(.63f,.55f,.63f),Random(0,360),true);
                    fern.transform.SetParent(baseRoot,true);
                }
            }else{
                // Observatory: heavy rooted berms and sediment at the terrace seam.
                for(int i=0;i<4;i++){
                    float a=Mathf.PI*.25f+i*Mathf.PI*.5f+Random(-.08f,.08f);
                    var rootClump=Place(Pick("lib_root_cluster_02_",8),root,
                        new Vector3(Mathf.Sin(a)*3.1f,-.16f,Mathf.Cos(a)*3.1f),
                        new Vector3(1.8f,.42f,1.1f),a*Mathf.Rad2Deg,true,true);
                    rootClump.transform.SetParent(baseRoot,true);
                }
            }
            if(s.kind=="statue"||s.kind=="column"||s.kind=="astral_buttress"){
                for(int sign=-1;sign<=1;sign+=2){
                    var weed=Place("moss_cluster",root,new Vector3(sign*w*.41f,-.05f,d*.40f),new Vector3(.72f,.32f,.58f),Random(0,360),true);
                    weed.transform.SetParent(baseRoot,true);
                    if(s.kind!="astral_buttress"){
                        var chips=Place("rubble_cluster",root,new Vector3(sign*w*.52f,-.04f,-d*.42f),new Vector3(.88f,.26f,.78f),Random(0,360),true,true);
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
            // Vegetation gathers in flagstone seams and around plinths; ritual
            // court near the observatory stays clearer. Real grass/fern/rock meshes.
            var random=new System.Random(69631);
            float Rand(float a,float b)=>a+(b-a)*(float)random.NextDouble();
            int placed=0;
            foreach(var st in arena.structures){
                var s=st.spec;
                if(s.kind=="tower"||s.kind=="crystal"||s.kind=="astral_buttress")continue;
                float r=s.shape=="cyl"?s.r:Mathf.Max(s.w,s.d)*.5f;
                for(int tries=0;tries<6&&placed<48;tries++){
                    float a=Rand(0,Mathf.PI*2);
                    var dir=new Vector3(Mathf.Sin(a),0,Mathf.Cos(a));
                    var p=st.transform.position+dir*(r+Rand(.18f,.85f));
                    float distance=ArenaMath.SurfaceDistance(s,p.x,p.z);
                    if(distance<.12f||distance>1.45f||new Vector2(p.x,p.z).magnitude<5.8f||
                       arena.structures.Any(other=>other!=st&&ArenaMath.SurfaceDistance(other.spec,p.x,p.z)<.18f))continue;
                    var owner=arena.terrain.FirstOrDefault(t=>t.Contains(p.x,p.z));
                    if(!owner)continue;
                    p.y=Floor(p.x,p.z)-.040f;
                    int v=random.Next(1,18);
                    var key="lib_grass_medium_01_"+v.ToString("00");
                    Place(key,owner.surface.transform,p,new Vector3(Rand(.31f,.52f),Rand(.22f,.4f),Rand(.31f,.5f)),a*Mathf.Rad2Deg);
                    if(placed%2==0){
                        var q=p+Vector3.Cross(Vector3.up,dir)*Rand(.22f,.4f);q.y=Floor(q.x,q.z)-.04f;
                        if(owner.Contains(q.x,q.z))
                            Place("lib_rock_moss_set_01_"+random.Next(1,7).ToString("00"),owner.surface.transform,q,new Vector3(.48f,.16f,.38f),Rand(0,360),shadow:true);
                    }
                    placed++;break;
                }
                if(placed>=48)break;
            }
            // Sparse mid-field tufts so the paving reads settled, not manicured.
            for(int i=0;i<18&&placed<64;i++){
                float a=Rand(0,Mathf.PI*2),rad=Rand(9f,27f);
                var p=new Vector3(Mathf.Sin(a)*rad,0,Mathf.Cos(a)*rad);
                if(arena.structures.Any(st=>ArenaMath.SurfaceDistance(st.spec,p.x,p.z)<1.1f))continue;
                var owner=arena.terrain.FirstOrDefault(t=>t.Contains(p.x,p.z));
                if(!owner||owner.reinforced)continue;
                p.y=Floor(p.x,p.z)-.04f;
                Place("lib_grass_medium_01_"+random.Next(1,18).ToString("00"),owner.surface.transform,p,
                    new Vector3(Rand(.28f,.44f),Rand(.18f,.32f),Rand(.28f,.44f)),a*Mathf.Rad2Deg);
                placed++;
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
            // Ancient broken perimeter: geology around the whole rim, then a
            // fixed set of 12 named galleries (EditMode contract) and vaults /
            // collapsed parapets placed on irregular radii with intentional gaps.
            for(int i=0;i<18;i++){
                float a=(i+.17f+Random(-.06f,.06f))*Mathf.PI*2/18;
                float deg=a*Mathf.Rad2Deg;
                var radial=new Vector3(Mathf.Sin(a),0,Mathf.Cos(a));
                float rim=34.2f+Random(-1.8f,2.6f);
                var p=radial*rim;p.y=Floor(radial.x*32f,radial.z*32f);
                var owner=Sector(radial.x*32.1f,radial.z*32.1f);
                var body=p-radial*Random(.8f,1.6f);body.y=p.y-Random(7.6f,11.0f);
                Place(i%5==1?"citadel_cliff_glyph":"citadel_cliff_strata",owner,body,
                    new Vector3(Random(9.2f,12.0f),Mathf.Max(4.2f,p.y-body.y-1.05f),Random(5.6f,7.5f)),deg+180+Random(-9,9));
                var ledge=p-radial*Random(.3f,.9f);ledge.y=p.y-Random(1.5f,2.5f);
                Place("lib_kay_floor_foundation_front_and_sides",owner,ledge,
                    new Vector3(Random(6.5f,9.2f),Random(.9f,1.35f),Random(2.6f,3.9f)),deg+Random(-7,7));
                if(i%2==0){
                    var tangential=new Vector3(Mathf.Cos(a),0,-Mathf.Sin(a));
                    var rock=p-radial*Random(1.1f,2.0f)+tangential*Random(1.2f,3.2f);rock.y=p.y-Random(1.1f,1.8f);
                    Place(Pick("lib_rock_moss_set_02_",7),owner,rock,new Vector3(Random(1.05f,1.55f),.5f,Random(.75f,1.15f)),deg+Random(-30,30));
                    var vine=rock+radial*.3f;vine.y-=Random(1.0f,1.6f);
                    Place(Pick("lib_root_cluster_02_",8),owner,vine,new Vector3(1.15f,1.45f,.9f),deg+180);
                }
            }

            // 12 Perimeter galleries: 4 sealed lancet, 4 collapsed curtain, 4 arched façade.
            // Angles are jittered and radii vary so they never form a neat arcade circle.
            int[] galleryStyles={1,2,0,1,2,0,1,2,0,1,2,0};
            for(int i=0;i<12;i++){
                float a=(i+.31f)*Mathf.PI*2/12+Random(-.09f,.09f);
                float deg=a*Mathf.Rad2Deg+Random(-5f,5f);
                var radial=new Vector3(Mathf.Sin(a),0,Mathf.Cos(a));
                float rim=34.6f+Random(-1.2f,2.4f);
                var p=radial*rim;p.y=Floor(radial.x*32f,radial.z*32f)-Random(.55f,1.05f);
                var owner=Sector(radial.x*32.2f,radial.z*32.2f);
                int style=galleryStyles[i];
                float wallHeight=style==2?Random(3.0f,4.4f):style==1?Random(5.5f,6.9f):Random(6.6f,9.1f);
                PerimeterGallery(owner,p,deg,style,wallHeight);
                if(i%3==0){
                    var hanging=p-radial*.5f;hanging.y+=wallHeight*.32f;
                    var tangential=new Vector3(Mathf.Cos(a),0,-Mathf.Sin(a));
                    hanging+=tangential*Random(1.6f,3.0f);
                    Place("lib_kay_banner_thin_blue",owner,hanging,new Vector3(.9f,2.7f,.18f),deg+180);
                }
            }

            // Vaults and collapsed parapets fill the irregular gaps between galleries.
            for(int i=0;i<8;i++){
                float a=(i+.72f)*Mathf.PI*2/8+Random(-.08f,.08f);
                float deg=a*Mathf.Rad2Deg;
                var radial=new Vector3(Mathf.Sin(a),0,Mathf.Cos(a));
                float rim=35.0f+Random(-1.5f,2.2f);
                var p=radial*rim;p.y=Floor(radial.x*32f,radial.z*32f)-Random(.6f,1.2f);
                var owner=Sector(radial.x*32.0f,radial.z*32.0f);
                if(i%2==0)Vault(owner,p,deg+Random(-4,4),Random(6.5f,9.0f),Random(6.3f,7.8f));
                else{
                    Place("lib_kay_wall_broken",owner,p,new Vector3(Random(5.0f,7.2f),Random(2.3f,3.8f),Random(.85f,1.2f)),deg);
                    Place("rubble_cluster",owner,p-radial*.35f+Vector3.down*.15f,
                        new Vector3(Random(1.3f,2.1f),Random(.3f,.55f),Random(1.0f,1.7f)),deg+Random(-25,25),shadow:true);
                }
                if(i%2==0){
                    var fern=p-radial*1.6f;fern.y=Floor(fern.x,fern.z)-.05f;
                    Place(Pick("lib_fern_02_",4),Sector(fern.x,fern.z),fern,new Vector3(.75f,.63f,.75f),deg);
                }
            }

            for(int i=0;i<10;i++){
                float a=(i+.18f)*Mathf.PI*2/10+.22f+Random(-.1f,.1f);
                int layer=i%3,kind=(i*2+i/3)%3;
                float r=(layer==0?55:layer==1?82:114)+Random(-3.5f,5.5f);
                float h=(layer==0?22:layer==1?25:30)+Random(-1.5f,2.5f);
                float top=(i%4==0?14.5f:i%4==1?5.5f:i%4==2?-3.5f:19.5f)+Random(-1.8f,2.2f);
                var p=new Vector3(Mathf.Sin(a)*r,top-h*.45f,Mathf.Cos(a)*r);
                float width=h*(kind==1?1.35f:kind==0?1.04f:.91f);
                float depth=h*(kind==1?.64f:kind==0?.75f:.86f);
                var g=Place("citadel_far_monument_"+(1+kind),backdrop,p,new Vector3(width,h,depth),a*Mathf.Rad2Deg+21+Random(-7,7));
                g.name="Distant monumental island • no gameplay collision "+i;
            }
        }
    }
}
