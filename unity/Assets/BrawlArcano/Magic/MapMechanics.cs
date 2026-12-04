using System.Collections.Generic;
using System.Linq;
using BrawlArcano.Core;
using BrawlArcano.Data;
using BrawlArcano.Player;
using BrawlArcano.VFX;
using BrawlArcano.World;
using UnityEngine;

namespace BrawlArcano.Magic {
    /// <summary>Offline authority for canonical lava and arena obelisks.
    /// Telegraphs never own a hit; the same SpellCombat path resolves every trap projectile.</summary>
    public sealed class MapMechanics {
        sealed class Run {
            public TrapSpec def;
            public StructureView source;
            public TrapObeliskView view;
            public SpellAsset spell;
            public float next,armedAt=-1;
        }
        public const float ArmTime=.9f;
        readonly ArenaRuntime arena;readonly SpellCombat magic;readonly IReadOnlyList<ArcaneActor> actors;readonly ArcaneFx fx;
        readonly List<Run> runs=new List<Run>();
        public int ArmedCount=>runs.Count(x=>x.armedAt>=0);
        public int Fired{get;private set;}
        public MapMechanics(ArenaRuntime arena,GameCatalog catalog,SpellCombat magic,ArcaneFx fx,IReadOnlyList<ArcaneActor> actors){
            this.arena=arena;this.magic=magic;this.actors=actors;this.fx=fx;
            var random=new System.Random(9941);
            foreach(var def in arena.Spec.traps??System.Array.Empty<TrapSpec>()){
                var source=arena.structures.FirstOrDefault(x=>x.spec.id==def.id);var original=catalog.Spell(def.spell);
                if(!source||!original)continue;
                var copy=ScriptableObject.CreateInstance<SpellAsset>();copy.spec=JsonUtility.FromJson<SpellSpec>(JsonUtility.ToJson(original.spec));
                copy.spec.damage*=def.power;copy.spec.aoeDamage*=def.power;copy.illustration=original.illustration;
                var view=source.GetComponent<TrapObeliskView>();if(view){
                    view.SetWarningRadius(def.mode=="nova"?Mathf.Max(original.spec.aoe,original.spec.radius):1.85f,arena);
                    view.SetWarning(original.Color,false,0,Vector3.zero);
                }
                runs.Add(new Run{def=def,source=source,spell=copy,view=view,next=2f+(float)random.NextDouble()*def.every});
            }
        }
        ArcaneActor Target(Run run){
            float reach=run.def.mode=="nova"?Mathf.Max(run.spell.spec.aoe,run.spell.spec.radius)*.90f:run.def.range;
            ArcaneActor best=null;var p=run.source.transform.position;
            foreach(var a in actors){
                if(!a||!a.State.Alive)continue;float d=Vector2.Distance(new Vector2(p.x,p.z),new Vector2(a.transform.position.x,a.transform.position.z));
                if(d<=reach){reach=d;best=a;}
            }
            return best;
        }
        public void Tick(float now){
            // Canonical server condition: alive, feet at a real floor, at most 0.35 m
            // above it. Removed floor and jumping over the hazard do not apply burn.
            if(arena.Spec.hazards!=null)foreach(var a in actors){
                if(!a||!a.State.Alive)continue;var p=a.transform.position;
                if(!arena.TryFloor(p.x,p.z,now,out var floor)||p.y>floor+.35f)continue;
                foreach(var h in arena.Spec.hazards)if(Vector2.Distance(new Vector2(p.x,p.z),new Vector2(h.x,h.z))<=h.r)
                    a.State.ApplyEnvironmentalBurn(h.dps,h.burn);
            }
            foreach(var run in runs){
                if(!run.source||!run.source.IsAlive)continue;
                if(run.armedAt<0){
                    if(now<run.next)continue;
                    var target=Target(run);
                    if(!target){run.next=now+.5f;continue;}
                    run.armedAt=now;
                    if(run.view)run.view.SetWarning(run.spell.Color,true,0,run.def.mode=="nova"?run.source.transform.position:target.Center);
                    fx.Play("cast",run.source.transform.position+Vector3.up,.42f);continue;
                }
                var t=Target(run);float charge=(now-run.armedAt)/ArmTime;
                if(charge<1f){
                    if(run.view)run.view.SetWarning(run.spell.Color,true,charge,run.def.mode=="nova"||!t?run.source.transform.position:t.Center);
                    continue;
                }
                run.armedAt=-1;run.next=now+run.def.every;
                if(run.view)run.view.SetWarning(run.spell.Color,false,0,Vector3.zero);
                if(!t)continue;
                magic.CastTrap(run.source,run.spell,t.Center,now,run.def.mode=="nova");Fired++;
            }
        }
        public void Clear(){
            foreach(var run in runs){
                if(run.view)run.view.SetWarning(run.spell.Color,false,0,Vector3.zero);
                if(run.spell)Object.Destroy(run.spell);
            }
            runs.Clear();
        }
    }
}
