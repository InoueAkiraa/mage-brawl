using System.Collections.Generic;
using BrawlArcano.Core;
using BrawlArcano.Data;
using BrawlArcano.Player;
using BrawlArcano.VFX;
using BrawlArcano.World;
using UnityEngine;

namespace BrawlArcano.Magic {
    public sealed class RitualController {
        sealed class Mark {public Vector3 point;public float radius,at;public GameObject ring,falling;}
        readonly List<Mark> marks=new List<Mark>();
        readonly ArenaRuntime arena;readonly ArcaneFx fx;readonly SpellCombat spells;readonly GameCatalog data;readonly MapAtmosphere atmosphere;
        readonly List<ArcaneActor> actors;
        UltimateSpec active;ArcaneActor caster;float announced,start,end;
        public float AnnouncedAt=>active!=null?announced:0;
        public float ImpactStartsAt=>active!=null?start:0;
        public float EndsAt=>active!=null?end:0;
        public int PendingMarks=>marks.Count;
        public Vector3 FirstMark=>marks.Count>0?marks[0].point:Vector3.zero;
        public string ActiveId=>active?.id??"";
        public int IncomingMeteors{get{int n=0;foreach(var m in marks)if(m.falling)n++;return n;}}
        // Presentation duration only; the canonical mark time, radius and
        // combat coefficients remain unchanged.
        const float MeteorApproach=1.52f;
        static readonly Vector3 MeteorOrigin=new Vector3(16,67,9);
        public float Gravity=>active!=null&&active.gravityMult>0&&running?active.gravityMult:1;
        public float Friction=>active!=null&&active.frictionMult>0&&running?active.frictionMult:1;
        public bool running{get;private set;}
        public event System.Action<float> Accepted;
        public RitualController(ArenaRuntime a,ArcaneFx fx,SpellCombat spells,GameCatalog data,MapAtmosphere atmosphere,List<ArcaneActor> actors){
            arena=a;this.fx=fx;this.spells=spells;this.data=data;this.atmosphere=atmosphere;this.actors=actors;
        }
        public bool TryStart(ArcaneActor a,float now,float matchRemaining){
            if(active!=null||matchRemaining<6)return false;
            var def=data.Ritual(a.RitualId);if(def==null||!a.State.TryRitual())return false;
            Accepted?.Invoke(now); // only after charge and eligibility were accepted
            caster=a;active=def;announced=now;start=now+data.combat.ultWarning;end=start+def.duration;
            float rad=def.id=="meteorfall"?4:def.id=="astral_shift"?4.8f:4.4f;
            int count=def.id=="meteorfall"?8:def.id=="astral_shift"?6:7;
            var positions=new List<Vector3>();
            foreach(var rival in actors)if(rival.State.Alive&&a.State.IsEnemy(rival.State))positions.Add(rival.transform.position);
            foreach(var spawn in arena.Spec.spawns)positions.Add(new Vector3(spawn.x,spawn.y,spawn.z));
            foreach(var st in arena.Spec.structures)if(!st.@fixed)positions.Add(new Vector3(st.x+2.4f,0,st.z+.8f));
            var color=ArenaFactory.Parse(def.color,Color.magenta);
            foreach(var p in positions){
                if(marks.Count>=count)break;
                if(!arena.TryFloor(p.x,p.z,now,out var y))continue;
                var pt=new Vector3(p.x,y,p.z);
                if(marks.Exists(m=>Vector3.Distance(m.point,pt)<5))continue;
                var m=new Mark{point=pt,radius=rad,at=start+marks.Count*(def.id=="meteorfall"?.8f:1.04f)};
                m.ring=fx.WarningAt(fx.transform,pt+Vector3.up*.03f,rad,color,arena,now);marks.Add(m);
            }
            atmosphere.BeginWeather(def.id,color,arena);
            fx.Play("ritual_"+def.id,a.Center,.9f);return true;
        }
        public Vector3 Avoid(Vector3 pos,ArcaneActor a){
            if(active==null||!caster.State.IsEnemy(a.State))return Vector3.zero;
            Vector3 force=Vector3.zero;foreach(var m in marks){
                var d=pos-m.point;d.y=0;float n=d.magnitude;if(n<m.radius+2&&n>.03f)force+=d/n*(1-n/(m.radius+2))*4;
            }return force;
        }
        public void Tick(float now){
            if(active==null)return;
            var color=ArenaFactory.Parse(active.color,Color.magenta);
            if(now>=end){Clear();return;}
            running=now>=start;
            float elapsed=Mathf.Max(0,now-announced);
            float warning=Mathf.SmoothStep(0,.56f,Mathf.Clamp01((now-announced)/Mathf.Max(.01f,start-announced)));
            float climax=Mathf.SmoothStep(.56f,1,Mathf.Clamp01((now-start)/.42f));
            float recovery=Mathf.SmoothStep(0,1,Mathf.Clamp01((end-now)/1.65f));
            atmosphere.SampleWeather(color,running?climax*recovery:warning,elapsed,running);
            for(int i=marks.Count-1;i>=0;i--){
                var m=marks[i];
                // Start during the real announcement, not on the first
                // damaging tick. Time skips past a mark never instantiate
                // a comet just to immediately destroy it.
                if(active.id=="meteorfall"&&now<m.at&&now>=m.at-MeteorApproach){
                    if(!m.falling)m.falling=fx.RitualMeteor(data.Spell("fire_meteor"));
                    float p=Mathf.Clamp01(1-(m.at-now)/MeteorApproach);
                    float altitude=1-(p*.22f+p*p*.78f);
                    m.falling.transform.position=m.point+MeteorOrigin*altitude;
                    m.falling.transform.rotation=Quaternion.LookRotation(-MeteorOrigin);
                }
                if(!running||now<m.at)continue;
                var spell=data.Spell(active.element);
                spells.RitualImpact(caster,spell,m.point,m.radius,now,active.id);
                // The warning is authoritative; particles/sky do not define hitboxes.
                UnityEngine.Object.Destroy(m.ring);if(m.falling)UnityEngine.Object.Destroy(m.falling);marks.RemoveAt(i);
            }
        }
        public void Clear(){bool had=active!=null||running||marks.Count>0;foreach(var m in marks){if(m.ring)UnityEngine.Object.Destroy(m.ring);if(m.falling)UnityEngine.Object.Destroy(m.falling);}marks.Clear();active=null;caster=null;running=false;if(had)atmosphere.Restore();}
    }
}
