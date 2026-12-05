using System;
using System.Collections.Generic;
using UnityEngine;
using BrawlArcano.World;

namespace BrawlArcano.Gameplay {
    /// <summary>Ambient emitters and small scenery only. No simulation object,
    /// cover, terrain, warning, collider or ritual authority is disabled.</summary>
    public sealed class ArenaVisualBudget:MonoBehaviour {
        sealed class Emitter {public ParticleSystem system;public int cap;public float rate;}
        sealed class Detail {public Transform root;public Renderer[] renderers;public bool[] original;public bool culled;public float extent;}
        readonly List<Emitter> emitters=new List<Emitter>();
        readonly List<Detail> details=new List<Detail>();
        Camera view;float next;
        public int EligibleDetails=>details.Count;
        public int CulledDetails{get;private set;}
        public int AmbientEmitters=>emitters.Count;
        static bool SmallDecoration(string n){
            // Named library props, never structural pillars, portals or
            // platform mechanisms. Recognized explicitly, not by layer guess.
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
        public void Initialize(Camera camera){
            view=camera;
            foreach(var p in GetComponentsInChildren<ParticleSystem>(true)){
                if(p.GetComponentInParent<TrapObeliskView>(true))continue; // charge warning is authoritative information
                emitters.Add(new Emitter{system=p,cap=p.main.maxParticles,rate=p.emission.rateOverTimeMultiplier});
            }
            foreach(var t in GetComponentsInChildren<Transform>(true)){
                if(!SmallDecoration(t.name)||t.GetComponentInParent<StructureView>(true)||t.GetComponentsInChildren<Collider>(true).Length!=0)continue;
                var rs=t.GetComponentsInChildren<MeshRenderer>(true);if(rs.Length==0)continue;
                var b=rs[0].bounds;foreach(var r in rs)b.Encapsulate(r.bounds);
                if(b.size.magnitude>4.8f)continue; // silhouettes remain at every distance
                var original=new bool[rs.Length];for(int i=0;i<rs.Length;i++)original[i]=rs[i].forceRenderingOff;
                details.Add(new Detail{root=t,renderers=rs,original=original,extent=b.extents.magnitude});
            }
            Apply();
        }
        public void Apply(){
            float density=GraphicsQuality.CosmeticDensity;
            foreach(var x in emitters)if(x.system){
                var main=x.system.main;main.maxParticles=Mathf.Max(1,Mathf.RoundToInt(x.cap*density));
                var emission=x.system.emission;emission.rateOverTimeMultiplier=x.rate*density;
            }
            next=0;UpdateDetails();
        }
        void Update(){if(Time.unscaledTime>=next){next=Time.unscaledTime+.25f;UpdateDetails();}}
        void UpdateDetails(){
            if(!view)return;
            float range=GraphicsQuality.Active==GraphicsTier.Potato?28:GraphicsQuality.Active==GraphicsTier.Medium?44:float.PositiveInfinity;
            var eye=view.transform.position;int hidden=0;
            foreach(var d in details)if(d.root){
                // Hysteresis avoids flicker across the cut distance. Larger
                // props survive longer; on High all originals remain drawn.
                float cutoff=range+d.extent*4+(d.culled?-3:3);
                bool cull=(d.root.position-eye).sqrMagnitude>cutoff*cutoff;
                if(cull!=d.culled){for(int i=0;i<d.renderers.Length;i++)if(d.renderers[i])d.renderers[i].forceRenderingOff=d.original[i]||cull;d.culled=cull;}
                if(cull)hidden++;
            }
            CulledDetails=hidden;
        }
    }
}
