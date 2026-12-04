using System;
using System.Collections.Generic;
using BrawlArcano.Art;
using BrawlArcano.Core;
using UnityEngine;
using UnityEngine.Rendering;

namespace BrawlArcano.World {
    // Used by the Editor to bake native prefabs, and by the local session for ice cover.
    // Art is fitted to the existing envelope; decorative objects never create collision.
    public static class ArenaFactory {
        public static Color Parse(string html,Color fallback) {
            if(string.IsNullOrEmpty(html))return fallback;
            return ColorUtility.TryParseHtmlString(html[0]=='#'?html:"#"+html,out var c)?c:fallback;
        }
        static GameObject Child(string name,Transform parent){var g=new GameObject(name);g.transform.SetParent(parent,false);return g;}
        static GameObject Primitive(PrimitiveType type,Transform parent,string name,Vector3 pos,Vector3 size,Material mat)
        {
            var g=GameObject.CreatePrimitive(type);g.name=name;g.transform.SetParent(parent,false);g.transform.localPosition=pos;g.transform.localScale=size;
            // Visual only. In editor remove immediately; at runtime disable before deferred destruction.
            var c=g.GetComponent<Collider>();if(c){c.enabled=false;if(Application.isPlaying)UnityEngine.Object.Destroy(c);else UnityEngine.Object.DestroyImmediate(c);}
            if(mat)g.GetComponent<Renderer>().sharedMaterial=mat;
            return g;
        }
        static Bounds BoundsInRoot(GameObject model,Transform root) {
            var rs=model.GetComponentsInChildren<Renderer>();bool first=true;Bounds bounds=new Bounds();
            foreach(var r in rs) {
                var b=r.localBounds;
                for(int i=0;i<8;i++){
                    var p=new Vector3((i&1)==0?b.min.x:b.max.x,(i&2)==0?b.min.y:b.max.y,(i&4)==0?b.min.z:b.max.z);
                    var v=root.InverseTransformPoint(r.transform.TransformPoint(p));
                    if(first){bounds=new Bounds(v,Vector3.zero);first=false;}else bounds.Encapsulate(v);
                }
            }
            if(first)throw new InvalidOperationException("Model has no renderer: "+model.name);
            return bounds;
        }
        public static GameObject Fit(ArtCatalog art,string modelKey,Transform parent,Vector3 size,bool fitY=true){
            var model=art.InstantiateModel(modelKey,parent);
            var bounds=BoundsInRoot(model,parent);
            var baseSize=bounds.size;
            model.transform.localScale=new Vector3(size.x/Mathf.Max(.001f,baseSize.x),fitY?size.y/Mathf.Max(.001f,baseSize.y):1,size.z/Mathf.Max(.001f,baseSize.z));
            var after=BoundsInRoot(model,parent);model.transform.localPosition-=new Vector3(after.center.x,after.min.y,after.center.z);
            return model;
        }
        public static StructureView CreateStructure(StructureSpec spec,ArtCatalog art,Transform parent,bool temporary=false)
        {
            var root=Child(spec.id+" · "+spec.kind,parent);root.transform.localPosition=new Vector3(spec.x,spec.y,spec.z);
            root.transform.localRotation=Quaternion.Euler(0,spec.ry*Mathf.Rad2Deg,0);
            bool cylinder=spec.shape=="cyl";var size=cylinder?new Vector3(spec.r*2,spec.h,spec.r*2):new Vector3(spec.w,spec.h,spec.d);
            var visual=Child("Visual",root.transform);
            if(temporary){
                var mat=art.Material("Ice");Primitive(PrimitiveType.Cube,visual.transform,"Facet core",new Vector3(0,size.y*.5f,0),size,mat);
                for(int i=0;i<5;i++){
                    var shard=Primitive(PrimitiveType.Cube,visual.transform,"Ice facets",new Vector3((i-2)*size.x/5,size.y*.82f,0),new Vector3(size.x*.14f,size.y*.3f,size.z*.72f),art.Material("IceLight"));
                    shard.transform.localRotation=Quaternion.Euler(0,15*(i%2),8*(i-2));
                }
            }else{
                Fit(art,spec.kind,visual.transform,size);
                if(spec.kind=="tower"){
                    var instrument=Child("Celestial instrument",visual.transform);instrument.transform.localPosition=Vector3.up*spec.h;
                    Fit(art,"tower_orrery",instrument.transform,new Vector3(4.9f,2.7f,4.9f));instrument.AddComponent<IdleOrbit>().degreesPerSecond=7;
                }
            }
            Collider collider;
            if(cylinder){
                var holder=Child("Collision",root.transform);holder.transform.localPosition=Vector3.up*spec.h;
                holder.transform.localScale=new Vector3(spec.r,spec.h,spec.r);
                var mesh=holder.AddComponent<MeshCollider>();mesh.sharedMesh=art.diskMesh;mesh.convex=true;collider=mesh;
            }else{
                var box=root.AddComponent<BoxCollider>();box.center=Vector3.up*spec.h*.5f;box.size=size;collider=box;
            }
            var st=root.AddComponent<StructureView>();st.spec=spec;st.visual=visual.transform;st.collision=collider;st.temporary=temporary;return st;
        }
        public static ArenaRuntime Create(ArenaSpec spec,ArtCatalog art)
        {
            var root=new GameObject("Arena · "+spec.name);var arena=root.AddComponent<ArenaRuntime>();
            var floorRoot=Child("Walkable floor",root.transform);var structuresRoot=Child("Destructible cover",root.transform);var deco=Child("Scenery (no colliders)",root.transform);
            var movers=new List<FloorMover>();var covers=new List<StructureView>();
            for(int i=0;i<spec.floors.Length;i++){
                var f=spec.floors[i];var floor=Child("Floor "+i,floorRoot.transform);floor.transform.localPosition=new Vector3(f.x,f.y,f.z);floor.transform.localRotation=Quaternion.Euler(0,f.ry*Mathf.Rad2Deg,0);
                Material mat=art.Material(spec.id=="island"?"Flagstone":spec.id=="glacier"?"Ice":spec.id=="volcano"?"Basalt":spec.id=="forest"?"Moss":"Slate");
                if(f.shape=="cyl"){
                    var mesh=Child("Surface",floor.transform);mesh.transform.localScale=new Vector3(f.r,1,f.r);
                    mesh.AddComponent<MeshFilter>().sharedMesh=art.diskMesh;mesh.AddComponent<MeshRenderer>().sharedMaterial=mat;
                    var c=mesh.AddComponent<MeshCollider>();c.sharedMesh=art.diskMesh;c.convex=f.move!=null&&f.move.period>0;
                }else{
                    Primitive(PrimitiveType.Cube,floor.transform,"Surface",Vector3.down*.5f,new Vector3(f.w,1,f.d),mat);
                    var box=floor.AddComponent<BoxCollider>();box.center=Vector3.down*.5f;box.size=new Vector3(f.w,1,f.d);
                }
                if(f.move!=null&&f.move.period>0)movers.Add(floor.AddComponent<FloorMover>());if(movers.Count>0&&movers[movers.Count-1].gameObject==floor)movers[movers.Count-1].floor=f;
            }
            foreach(var s in spec.structures)covers.Add(CreateStructure(s,art,structuresRoot.transform));
            arena.structures=covers.ToArray();arena.platforms=movers.ToArray();
            if(spec.id=="island")DressCitadel(spec,art,deco.transform);
            // Other themes use their own palette & geometry; additional set dressing is a parity gate.
            return arena;
        }
        static void DressCitadel(ArenaSpec spec,ArtCatalog art,Transform parent)
        {
            var cliff=Child("Island geology",parent);cliff.transform.localPosition=Vector3.down*11.5f;
            Fit(art,"island_cliff",cliff.transform,new Vector3(70,11.0f,70));
            foreach(var spawn in spec.spawns){
                var seal=Child("Arcane spawn seal",parent);seal.transform.localPosition=new Vector3(spawn.x,.009f,spawn.z);
                art.InstantiateModel("spawn_marker",seal.transform);
            }
            var rng=new System.Random(867);
            for(int i=0;i<24;i++){
                float a=i*Mathf.PI*2/24;
                var p=Child("Rim marker "+i,parent);p.transform.localPosition=new Vector3(Mathf.Sin(a)*33.4f,-.15f,Mathf.Cos(a)*33.4f);p.transform.localRotation=Quaternion.Euler(0,a*Mathf.Rad2Deg,0);
                Fit(art,i%3==0?"rim_crystal":"rim_post",p.transform,new Vector3(.6f,i%3==0?1.35f:.85f,.6f));
                if(i%2==0){var vine=Child("Hanging ivy "+i,parent);vine.transform.localPosition=p.transform.localPosition+Vector3.down*4.5f;Fit(art,"hanging_vine",vine.transform,new Vector3(1.5f,4.5f,.6f));}
            }
            for(int i=0;i<12;i++){
                float a=i*Mathf.PI*2/12+.16f;float rad=55+(float)rng.NextDouble()*38;
                var p=Child("Far island "+i,parent);p.transform.localPosition=new Vector3(Mathf.Cos(a)*rad,-15+(float)rng.NextDouble()*18,Mathf.Sin(a)*rad);
                float s=6+(float)rng.NextDouble()*7;
                var g=Fit(art,i%3==0?"sky_ruin":"sky_rock",p.transform,new Vector3(s,s*.85f,s));
                foreach(var r in g.GetComponentsInChildren<Renderer>())r.shadowCastingMode=ShadowCastingMode.Off;
            }
        }
    }
}
