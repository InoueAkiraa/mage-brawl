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
            foreach(var r in g.GetComponentsInChildren<Renderer>())if(!shadow)r.shadowCastingMode=ShadowCastingMode.Off;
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
                var p=Place(Pick("lib_rock_moss_set_01_",6),root,new Vector3(w*.41f,-.06f,-d*.38f),new Vector3(.75f,.30f,.59f),Random(0,360),true);
                p.transform.SetParent(baseRoot,true);
                if(rng.NextDouble()<.72){
                    var q=Place(Pick("lib_root_cluster_02_",8),root,new Vector3(-w*.37f,-.09f,d*.40f),new Vector3(1.28f,.31f,.78f),Random(0,360),true);
                    q.transform.SetParent(baseRoot,true);
                }
                if(rng.NextDouble()<.62){
                    var q=Place(Pick("lib_fern_02_",4),root,new Vector3(w*.45f,-.02f,d*.35f),new Vector3(.63f,.55f,.63f),Random(0,360),true);
                    q.transform.SetParent(baseRoot,true);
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
                // Tall, narrow fluted / decorated buttresses reinforce the silhouette of the
                // observatory without altering its original collision cylinder.
                for(int i=0;i<4;i++){
                    float a=i*Mathf.PI*.5f+.15f;var p=new Vector3(Mathf.Sin(a)*2.75f,.12f,Mathf.Cos(a)*2.75f);
                    var support=Place("lib_kay_pillar_decorated",root,p,new Vector3(.70f,5.65f,.68f),a*Mathf.Rad2Deg,true,true);
                    support.transform.SetParent(cover.middle?cover.middle:root,true);
                    var banner=Place("lib_kay_banner_thin_blue",root,p+new Vector3(Mathf.Sin(a)*.40f,3.55f,Mathf.Cos(a)*.40f),new Vector3(.64f,2.30f,.12f),a*Mathf.Rad2Deg,true);
                    banner.transform.SetParent(cover.middle?cover.middle:root,true);
                    // Large sconces on the tower are placed on the existing envelope,
                    // not separate invisible cover. Only two use real shadowless lights.
                    var torch=Place("lib_kay_torch_mounted",root,p+new Vector3(Mathf.Sin(a)*.43f,2.14f,Mathf.Cos(a)*.43f),new Vector3(.42f,.96f,.29f),a*Mathf.Rad2Deg,true);
                    Lantern(torch.transform,new Vector3(0,.60f,.09f),i<2);
                    torch.transform.SetParent(cover.lower?cover.lower:root,true);
                }
            }else if(s.kind=="shrine"||s.kind=="reliquary"){
                var c=Place("lib_kay_candle_triple",root,new Vector3(w*.25f,s.h*.40f,-d*.42f),new Vector3(.29f,.39f,.28f),0,true);
                c.transform.SetParent(cover.lower?cover.lower:root,true);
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
            var r=ring.AddComponent<MeshRenderer>();r.sharedMaterials=new[]{art.Material("LibraryMasonry"),art.Material("StoneLight")};r.shadowCastingMode=ShadowCastingMode.Off;
        }
        public void Exterior(Transform backdrop){
            // Outboard arches stand clearly beyond the playable disc. Their bases
            // are set into outcrops, not floating in space or fake walkable bridges.
            for(int i=0;i<20;i++){
                float a=(i+.28f)*Mathf.PI*2/20,deg=a*Mathf.Rad2Deg;
                var radial=new Vector3(Mathf.Sin(a),0,Mathf.Cos(a));
                float r=35.15f;var p=radial*r;p.y=Floor(radial.x*32.0f,radial.z*32.0f);
                var owner=Sector(radial.x*32.3f,radial.z*32.3f);
                float wallHeight=i%5==2?4.0f:Random(7.0f,9.5f);
                // Scan faces are open shells, not solid islands. A closed original
                // rock volume joins every outcrop to the skirt of the existing sector.
                // This eliminates isolated floating "cards" visible from the overview.
                var body=p-radial*1.25f;body.y=p.y-Random(8.0f,10.2f);
                Place("sky_rock",owner,body,new Vector3(Random(9.1f,10.5f),p.y-body.y-.48f,6.25f),deg+Random(-8,8));
                var cliff=p+radial*1.8f;cliff.y=p.y-7.1f;
                Place("lib_rock_face_02",owner,cliff,new Vector3(7.3f,6.55f,1.7f),deg+Random(-7,7));
                var ledge=p-radial*.60f;ledge.y=p.y-2.0f;
                Place("lib_kay_floor_foundation_front_and_sides",owner,ledge,new Vector3(8.7f,1.15f,3.4f),deg);
                var arch=p;arch.y=p.y-.85f;
                if(i%5==2)
                    Place("lib_kay_wall_broken",owner,arch,new Vector3(7.6f,wallHeight,1.05f),deg);
                else Vault(owner,arch,deg,wallHeight,Random(6.8f,7.7f));
                if(i%3==0){
                    var hanging=arch-radial*.56f;hanging.y+=wallHeight*.34f;
                    var tangential=new Vector3(Mathf.Cos(a),0,-Mathf.Sin(a));
                    hanging+=tangential*2.8f;
                    Place("lib_kay_banner_thin_blue",owner,hanging,new Vector3(.90f,2.75f,.18f),deg+180);
                }
                // Hanging weathered roots follow the underside of the stone escarpment.
                if(i%2==0){
                    var root=p+radial*.16f;root.y=p.y-3.8f;
                    Place(Pick("lib_root_cluster_02_",8),owner,root,new Vector3(2.1f,3.7f,.95f),deg+10);
                }
                if(i%4==0){
                    var fern=p-radial*1.7f;fern.y=Floor(fern.x,fern.z)-.05f;
                    Place(Pick("lib_fern_02_",4),Sector(fern.x,fern.z),fern,new Vector3(.75f,.63f,.75f),deg);
                }
            }
            // Secondary islands: distant ruin silhouettes add architectural context,
            // richness without new collision and without relying on one duplicate disc.
            for(int i=0;i<5;i++){
                float a=(i*1.27f+.35f),r=56+i*6;
                var p=new Vector3(Mathf.Sin(a)*r,-8+i%3*3,Mathf.Cos(a)*r);
                Place("sky_rock",backdrop,p-Vector3.up*12,new Vector3(10.5f,12,9),a*Mathf.Rad2Deg);
                var face=p+new Vector3(Mathf.Sin(a)*4, -9.6f,Mathf.Cos(a)*4);
                Place("lib_rock_face_02",backdrop,face,new Vector3(8.1f,9.2f,1.55f),a*Mathf.Rad2Deg);
                if(i%2==0)Vault(backdrop,p,a*Mathf.Rad2Deg+25,7.5f,6.35f);
                else Place("lib_kay_wall_cracked",backdrop,p,new Vector3(6.5f,6.2f,1.6f),a*Mathf.Rad2Deg+25);
                Place("lib_kay_pillar_decorated",backdrop,p+new Vector3(2.1f,0,1.2f),new Vector3(1.5f,7.0f,1.4f),a*Mathf.Rad2Deg);
            }
        }
    }
}
