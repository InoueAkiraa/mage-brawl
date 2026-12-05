using System;
using System.Collections.Generic;
using UnityEngine;
using BrawlArcano.Art;
using BrawlArcano.World;

namespace BrawlArcano.Gameplay {
    /// <summary>Prebaked, non-authoritative rendering budget. All references are
    /// collected once in Foundation, not during every arena instantiation.</summary>
    public sealed class ArenaVisualBudget:MonoBehaviour {
        [Serializable] sealed class Emitter {public ParticleSystem system;public int cap;public float rate;}
        [Serializable] sealed class Detail {
            public Transform root;public Renderer[] renderers;public bool[] original;public float extent;
            [NonSerialized] public bool culled;
        }
        [Serializable] sealed class MeshLod {
            public Transform root;public MeshFilter filter;public Mesh original,proxy;
            [NonSerialized] public bool low;
        }
        [SerializeField,HideInInspector] List<Emitter> emitters=new List<Emitter>();
        [SerializeField,HideInInspector] List<Detail> details=new List<Detail>();
        [SerializeField,HideInInspector] List<MeshLod> lods=new List<MeshLod>();
        [SerializeField,HideInInspector] bool baked;
        Camera view;float next;
        GraphicsTier applied=GraphicsTier.High;
        public bool Baked=>baked;
        public int EligibleDetails=>details.Count;
        public int CulledDetails{get;private set;}
        public int AmbientEmitters=>emitters.Count;
        public int LodCandidates=>lods.Count;
        public int ActiveLods{get;private set;}
        static bool SmallDecoration(string n){
            return n.StartsWith("Library · lib_grass",StringComparison.Ordinal)||
                n.StartsWith("Library · lib_rock",StringComparison.Ordinal)||
                n.StartsWith("Library · lib_fern",StringComparison.Ordinal)||
                n.StartsWith("Library · lib_mushroom",StringComparison.Ordinal)||
                n.StartsWith("Biome · lib_grass",StringComparison.Ordinal)||n.StartsWith("Biome · lib_fern",StringComparison.Ordinal)||
                n.StartsWith("Biome · lib_mushroom",StringComparison.Ordinal)||n.StartsWith("Biome · lib_rock_moss",StringComparison.Ordinal)||
                n.StartsWith("Biome · lib_kay_rubble",StringComparison.Ordinal)||
                n.StartsWith("Biome · lib_kay_floor_tile_small_broken",StringComparison.Ordinal)||
                n.StartsWith("Biome · lib_extreme_moon_rock",StringComparison.Ordinal)||
                n.StartsWith("Biome · lib_extreme_rock_09",StringComparison.Ordinal);
        }
        /// <summary>Build-time discovery only. LOD pair comes from the same
        /// authored height field and reuses existing assets; no new collider.</summary>
        public void Bake(ArtCatalog art){
            emitters.Clear();details.Clear();lods.Clear();
            foreach(var p in GetComponentsInChildren<ParticleSystem>(true)){
                if(p.GetComponentInParent<TrapObeliskView>(true))continue;
                emitters.Add(new Emitter{system=p,cap=p.main.maxParticles,rate=p.emission.rateOverTimeMultiplier});
            }
            foreach(var t in GetComponentsInChildren<Transform>(true)){
                const string prefix="Biome · glacier_massif_";
                if(art&&t.name.StartsWith(prefix,StringComparison.Ordinal)&&!t.name.StartsWith(prefix+"low_",StringComparison.Ordinal)){
                    string id=t.name.Substring(prefix.Length);
                    var variant=art.Model("glacier_massif_low_"+id);
                    var filters=t.GetComponentsInChildren<MeshFilter>(true);
                    var proxy=variant?variant.GetComponentInChildren<MeshFilter>(true):null;
                    if(filters.Length==1&&proxy&&t.GetComponentsInChildren<Collider>(true).Length==0){
                        var source=filters[0];var full=source.sharedMesh;var reduced=proxy.sharedMesh;
                        if(full&&reduced&&full.subMeshCount==reduced.subMeshCount&&reduced.vertexCount<full.vertexCount)
                            lods.Add(new MeshLod{root=t,filter=source,original=full,proxy=reduced});
                    }
                }
                if(!SmallDecoration(t.name)||t.GetComponentInParent<StructureView>(true)||t.GetComponentsInChildren<Collider>(true).Length!=0)continue;
                var rs=t.GetComponentsInChildren<MeshRenderer>(true);if(rs.Length==0)continue;
                var b=rs[0].bounds;foreach(var r in rs)b.Encapsulate(r.bounds);
                if(b.size.magnitude>4.8f)continue;
                var original=new bool[rs.Length];for(int i=0;i<rs.Length;i++)original[i]=rs[i].forceRenderingOff;
                details.Add(new Detail{root=t,renderers=rs,original=original,extent=b.extents.magnitude});
            }
            baked=true;
        }
        public void Initialize(Camera camera){
            view=camera;if(!baked)Bake(null);
            applied=GraphicsTier.High;
            if(GraphicsQuality.Active!=GraphicsTier.High)Apply();
        }
        public void Apply(){
            var current=GraphicsQuality.Active;
            if(applied!=current){
                float density=GraphicsQuality.CosmeticDensity;
                foreach(var x in emitters)if(x.system){
                    var main=x.system.main;main.maxParticles=Mathf.Max(1,Mathf.RoundToInt(x.cap*density));
                    var emission=x.system.emission;emission.rateOverTimeMultiplier=x.rate*density;
                }
                applied=current;
            }
            next=0;UpdateDetails();
        }
        void Update(){
            if(applied==GraphicsTier.High)return; // no per-frame scan at the production profile
            if(Time.unscaledTime>=next){next=Time.unscaledTime+.25f;UpdateDetails();}
        }
        void UpdateDetails(){
            if(!view)return;
            var eye=view.transform.position;
            bool high=applied==GraphicsTier.High;
            float range=applied==GraphicsTier.Potato?28:applied==GraphicsTier.Medium?44:float.PositiveInfinity;
            int hidden=0;
            if(!high||CulledDetails>0)foreach(var d in details)if(d.root){
                float cutoff=range+d.extent*4+(d.culled?-3:3);
                bool cull=!high&&(d.root.position-eye).sqrMagnitude>cutoff*cutoff;
                if(cull!=d.culled){for(int i=0;i<d.renderers.Length;i++)if(d.renderers[i])d.renderers[i].forceRenderingOff=d.original[i]||cull;d.culled=cull;}
                if(cull)hidden++;
            }
            CulledDetails=hidden;
            int lowCount=0;
            if(!high||ActiveLods>0)foreach(var lod in lods)if(lod.root&&lod.filter){
                float cutoff=(applied==GraphicsTier.Potato?45:75)+(lod.low?-5:5);
                bool low=!high&&(lod.root.position-eye).sqrMagnitude>cutoff*cutoff;
                if(low!=lod.low){lod.filter.sharedMesh=low?lod.proxy:lod.original;lod.low=low;}
                if(low)lowCount++;
            }
            ActiveLods=lowCount;
        }
    }
}
