using System;
using System.Collections.Generic;
using BrawlArcano.Art;
using BrawlArcano.Core;
using BrawlArcano.Data;
using BrawlArcano.Destruction;
using BrawlArcano.Player;
using BrawlArcano.VFX;
using BrawlArcano.World;
using UnityEngine;

namespace BrawlArcano.Magic {
    /// <summary>Local authoritative training simulation. Online play will replace this with server events.</summary>
    public sealed class SpellCombat
    {
        sealed class Shot {
            public ArcaneActor caster;public SpellAsset spell;public GameObject visual;public StructureView source;
            public Vector3 pos,vel;public float travelled,age,maxAge;
            public readonly HashSet<string> hits=new HashSet<string>();public HashSet<string> fan;
        }
        sealed class Zone {
            public ArcaneActor caster;public SpellAsset spell;public ZoneSpec spec;public Vector3 pos;
            public GameObject ring;public float remaining,tick;public bool frost;
        }
        sealed class Wall {
            public StructureView view;public ArcaneActor caster;public float expires;
        }
        readonly GameCatalog data;readonly ArtCatalog art;readonly ArenaRuntime arena;readonly ArcaneFx fx;readonly List<ArcaneActor> actors;
        readonly List<Shot> shots=new List<Shot>();
        readonly List<Zone> zones=new List<Zone>();
        readonly List<Wall> walls=new List<Wall>();
        readonly List<TerrainTile> impactTiles=new List<TerrainTile>();
        readonly RaycastHit[] hits=new RaycastHit[128], projectileHits=new RaycastHit[128];
        static readonly IComparer<RaycastHit> HitOrder=Comparer<RaycastHit>.Create((x,y)=>x.distance.CompareTo(y.distance));
        /// <summary>Set by match authority during active optional chaos. The
        /// normal spell entry point refuses player casts before any mutation;
        /// neutral obelisks and separately accepted rituals are unaffected.</summary>
        public bool SuppressPlayerMagic{get;set;}
        public event Action<ArcaneActor,SpellAsset> CastConfirmed;
        public event Action<ArcaneActor,Vector3,string> ImpactConfirmed;
        public SpellCombat(GameCatalog data,ArtCatalog art,ArenaRuntime arena,ArcaneFx fx,List<ArcaneActor> actors)
        {this.data=data;this.art=art;this.arena=arena;this.fx=fx;this.actors=actors;}
        static Vector3 Flat(Vector3 v){v.y=0;return v;}
        static bool Enemy(ArcaneActor owner,ArcaneActor target)=>target&&(!owner||owner.State.IsEnemy(target.State));
        static string ActorId(ArcaneActor owner)=>owner?owner.State.Id:"";
        public bool Covered(Vector3 from,Vector3 to,StructureView ignore=null){
            var delta=to-from;float len=delta.magnitude;if(len<.01f)return false;
            int n=Physics.RaycastNonAlloc(from,delta/len,hits,len,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore);
            for(int i=0;i<n;i++){
                var st=hits[i].collider.GetComponentInParent<StructureView>();
                if(st&&st!=ignore&&st.IsAlive)return true;
            }
            return false;
        }
        public bool TryCast(ArcaneActor a,SpellAsset spell,Vector3 aim,float now)
        {
            if(SuppressPlayerMagic||!a||a.State.CanCast(spell?.spec,now)!=CastRejection.None)return false;
            var s=spell.spec;var pos=a.transform.position;var d=Flat(aim-pos);
            float len=d.magnitude;d=len>.01f?d/len:a.transform.forward;
            if(s.id=="rock_quake"&&!a.Controller.isGrounded)return false;
            if(s.type=="wall"&&!CanPlaceWall(a,s,d,len,now,out var wallPos))return false;
            if(!a.State.TryCast(s,now))return false;
            a.CastPose(spell.Color);fx.Play("cast",a.Center,.58f);fx.Cast(spell,a.Center,d,a.Local);CastConfirmed?.Invoke(a,spell);
            switch(s.type){
                case "self":
                    foreach(var t in actors)if(t.State.Alive&&!a.State.IsEnemy(t.State)&&Vector3.Distance(t.transform.position,pos)<=s.radius){
                        if(s.heal>0)t.State.Heal(s.heal);
                        if(s.shield!=null)t.State.ApplyShield(s.shield);
                    }
                    Impact(a,spell,pos,s.radius,now);AddZone(a,spell,pos);break;
                case "leap":
                    a.State.ClearSlow();a.Impulse(d*(s.leap?.forward??12)+Vector3.up*(s.leap?.up??10),now,false);
                    Impact(a,spell,pos,s.radius,now);break;
                case "nova":
                    Explosion(a,spell,pos+Vector3.up*.12f,Mathf.Max(s.aoe,s.radius),now,null,null,true);break;
                case "wall":
                    CanPlaceWall(a,s,d,len,now,out var point);CreateWall(a,spell,point,d,now);break;
                case "lob":
                case "projectile":
                    var count=s.type=="lob"?1:Mathf.Max(1,s.multi?.count??1);var fan=new HashSet<string>();
                    for(int i=0;i<count;i++){
                        var dir=Quaternion.Euler(0,(i-(count-1)*.5f)*(s.multi?.spread??0)*Mathf.Rad2Deg,0)*d;
                        Launch(a,spell,pos,aim,dir,len,fan);
                    }
                    break;
            }
            return true;
        }
        /// <summary>Single abstract contact of the optional virtual-light
        /// minigame. Uses the same actor/team/shield, cover, neutral damage,
        /// structural stages and terrain ownership as ordinary combat, but
        /// no spell energy, elemental reaction, residue, projectile or zone.</summary>
        internal bool TryChaosContact(ArcaneActor actor,SpellAsset descriptor,Vector3 aim,float now,bool blade,ArcaneCamera presentationCamera=null){
            if(!SuppressPlayerMagic||!actor||actor.State==null||!actor.State.Alive||actor.State.Stun>0||!descriptor
                ||descriptor.spec==null||descriptor.spec.element!=ChaosCombat.NeutralElement
                ||descriptor.spec.id!=(blade?ChaosCombat.BladeId:ChaosCombat.PulseId))return false;
            var s=descriptor.spec;var origin=actor.Center;var delta=aim-origin;
            Vector3 d=delta.sqrMagnitude>.0025f?delta.normalized:actor.transform.forward;
            if(!GameData.Finite(d.x)||!GameData.Finite(d.y)||!GameData.Finite(d.z)||d.sqrMagnitude<.01f)return false;
            Vector3 p=origin+d*s.range;bool touched=false;
            int count=Physics.SphereCastNonAlloc(origin,s.radius,d,projectileHits,s.range,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore);
            Array.Sort(projectileHits,0,count,HitOrder);
            for(int i=0;i<count;i++){
                var hit=projectileHits[i];if(!hit.collider)continue;
                var rival=hit.collider.GetComponentInParent<ArcaneActor>();
                if(rival){
                    if(!rival.State.Alive||!Enemy(actor,rival))continue;
                    // A forgiving crescent still cannot reach through
                    // actual defensive scenery or living cover.
                    if(Covered(origin,rival.Center))continue;
                    p=hit.distance<=.0001f&&hit.point==Vector3.zero?hit.collider.ClosestPoint(origin):hit.point;
                    var push=Flat(d).normalized*s.knock+Vector3.up*s.lift;
                    HitActor(actor,rival,descriptor,s.damage,push,now,1,true,false);
                    touched=true;break;
                }
                var cover=hit.collider.GetComponentInParent<StructureView>();
                if(cover&&!cover.IsAlive)continue;
                var tile=hit.collider.GetComponentInParent<TerrainTile>();
                if(tile&&!tile.Alive)continue;
                p=hit.distance<=.0001f&&hit.point==Vector3.zero?hit.collider.ClosestPoint(origin):hit.point;
                if(cover)DamageStructure(cover,s.structure,descriptor,actor,now,p,hit.normal);
                else if(tile)DamageTerrain(tile,s.structure*.80f,descriptor,actor,now,p);
                // Any actual solid scene contact terminates the projection.
                touched=true;break;
            }
            // Actual visual equipment is sampled only AFTER contact is resolved.
            // No authored pivot, camera pose or cosmetic geometry can change a hit.
            fx.ChaosAttack(origin,d,p,blade,touched,actor.staffRelic,presentationCamera);
            if(touched)ImpactConfirmed?.Invoke(actor,p,s.id);
            return true;
        }
        void Launch(ArcaneActor a,SpellAsset spell,Vector3 feet,Vector3 aim,Vector3 d,float len,HashSet<string> fan,StructureView source=null){
            var s=spell.spec;var origin=feet+Vector3.up*Mathf.Max(1.3f,s.radius+.09f)+d*.8f;float speed=s.speed>0?s.speed:20;
            Vector3 vel;float age=0;
            if(s.type=="lob"){
                float range=Mathf.Min(len,s.range);float flight=Mathf.Clamp(range/speed,.35f,1.4f);
                vel=d*(range/flight)+Vector3.up*((Mathf.Clamp(aim.y,0,6)-origin.y+.5f*s.gravity*flight*flight)/flight);age=flight+.35f;
            }else vel=d*speed+Vector3.up*(len>.5f&&Mathf.Abs(aim.y-feet.y)>.65f?(aim.y-origin.y)/len*speed:0);
            var visual=fx.Projectile(spell);visual.transform.position=origin;
            if(a&&a.Local)visual.transform.localScale=Vector3.one*ElementalArt.ProjectilePresentationScale(s.radius,0);
            shots.Add(new Shot{caster=a,spell=spell,pos=origin,vel=vel,visual=visual,fan=fan,source=source,maxAge=age>0?age:4});
        }
        /// <summary>Team zero: an arena obelisk uses the same projectile, reaction,
        /// zone and cover path as an ordinary confirmed cast, without a player owner.</summary>
        public void CastTrap(StructureView source,SpellAsset spell,Vector3 aim,float now,bool nova){
            if(!source||!source.IsAlive||!spell)return;
            var s=spell.spec;var p=source.transform.position;
            fx.Play("cast",p+Vector3.up*1.9f,.70f);
            if(nova){Explosion(null,spell,p+Vector3.up*.12f,Mathf.Max(s.aoe,s.radius),now,null,source,true);return;}
            var d=Flat(aim-p);float len=d.magnitude;if(len<.08f)return;d/=len;
            fx.Cast(spell,p+Vector3.up*1.55f,d,false);var fan=new HashSet<string>();int count=s.type=="lob"?1:Mathf.Max(1,s.multi?.count??1);
            for(int i=0;i<count;i++){
                var dir=Quaternion.Euler(0,(i-(count-1)*.5f)*(s.multi?.spread??0)*Mathf.Rad2Deg,0)*d;
                Launch(null,spell,p+Vector3.up*.70f,aim,dir,len,fan,source);
            }
        }
        bool CanPlaceWall(ArcaneActor a,SpellSpec s,Vector3 d,float len,float now,out Vector3 pos){
            pos=a.transform.position+d*Mathf.Clamp(len,2.5f,s.range);var w=s.wall;
            if(w==null||w.width<=0)return false;
            if(!arena.TryFloor(pos.x,pos.z,now,out var y)||Mathf.Abs(y-a.transform.position.y)>3)return false;
            pos.y=y;
            var side=Vector3.Cross(Vector3.up,d);
            for(int i=-1;i<=1;i+=2){var edge=pos+side*i*(w.width*.5f+.2f);if(!arena.TryFloor(edge.x,edge.z,now,out _))return false;}
            foreach(var f in arena.Spec.floors)if(f.move!=null&&f.move.period>0&&ArenaMath.Inside(f,pos.x,pos.z,now)>=0)return false;
            var center=pos+Vector3.up*(w.height*.5f+.06f);
            foreach(var c in Physics.OverlapBox(center,new Vector3(w.width*.5f,w.height*.5f-.06f,w.depth*.5f),Quaternion.LookRotation(d),Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore)){
                if(c.GetComponentInParent<StructureView>()||c.GetComponentInParent<ArcaneActor>())return false;
            }
            return true;
        }
        void CreateWall(ArcaneActor a,SpellAsset s,Vector3 point,Vector3 dir,float now){
            var w=s.spec.wall;
            var spec=new StructureSpec{id="wall_"+a.State.Id+"_"+now.ToString("F3"),kind="icewall",shape="box",x=point.x,y=point.y,z=point.z,ry=Mathf.Atan2(dir.x,dir.z),w=w.width,d=w.depth,h=w.height,hp=w.hp};
            var view=ArenaFactory.CreateStructure(spec,art,arena.transform,true);view.Initialize();arena.Cover.Add(view);
            // CreateStructure already TryBinds; re-assert so ice walls always get DestructibleBuilding.
            BrawlArcano.Destruction.StructureDestructibleBootstrap.TryBind(view);
            walls.Add(new Wall{view=view,caster=a,expires=now+w.time});Impact(a,s,point,w.width*.5f,now);
        }
        Vector3? GroundContact(Vector3 p,float now){
            if(arena.TryFloor(p.x,p.z,now,out var y)&&p.y-y<3.4f&&p.y-y>-.5f)return new Vector3(p.x,y,p.z);
            return null;
        }
        void GroundResidue(SpellAsset spell,Vector3 p,float radius,float now){
            var ground=GroundContact(p,now);
            if(!ground.HasValue)return;
            float r=Mathf.Clamp(Mathf.Max(spell.spec.radius,radius*.82f),.55f,5.4f);
            var strength=spell.spec.multi!=null?.68f:1;
            fx.Residue.OnGround(spell,arena,ground.Value,r,strength);
        }
        void Impact(ArcaneActor a,SpellAsset s,Vector3 p,float radius,float now,SpellAsset presentation=null,bool residue=true){
            var ground=GroundContact(p,now);
            var visible=presentation?presentation:s;
            fx.Impact(visible,p,radius,true,ground,arena,now,a?(p-a.Center):Vector3.forward);
            if(residue)GroundResidue(visible,p,radius,now);
            ImpactConfirmed?.Invoke(a,p,s.spec.id);
        }
        void HitActor(ArcaneActor owner,ArcaneActor target,SpellAsset spell,float amount,Vector3 impulse,float now,float scale=1,bool control=true,bool stun=true)
        {
            if(!target.State.Alive||!Enemy(owner,target))return;
            var result=target.State.Hit(spell.spec,amount,ActorId(owner),now,scale,control,stun);
            if(result.Damage>0){if(target.State.Alive)target.pose?.Impact(impulse,result.Damage*.024f);else target.RememberFatalImpulse(impulse);}
            if(control&&impulse.sqrMagnitude>0&&target.State.Alive){target.State.Tag(ActorId(owner),now,spell.spec.id);target.Impulse(impulse,now);}
            if(result.Reaction!=Reaction.None)fx.ReactionAt(result.Reaction,target.Center,target.transform.position);
        }
        public void DamageStructure(StructureView st,float amount,SpellAsset s,ArcaneActor owner,float now,Vector3? origin=null,Vector3? normal=null){
            if(!st||!st.IsAlive||amount<=0)return;
            if(st.spec.@fixed){
                if(origin.HasValue)MarkStructureContact(st,s,origin.Value,normal,amount);
                return;
            }
            if(st.temporary)amount*=s.spec.element=="fire"?1.8f:s.spec.element=="rock"?1.35f:s.spec.element=="ice"?.35f:1;
            int stage=st.DamageStage;
            // Blast direction = spell travel (away from caster), falling back to surface normal.
            Vector3 blast=origin.HasValue?(st.transform.position-origin.Value):(normal??Vector3.forward);
            if(blast.sqrMagnitude<.01f)blast=normal??Vector3.forward;
            Vector3 hitPoint=origin??(st.transform.position+Vector3.up*st.spec.h*.45f);
            if(normal.HasValue&&origin.HasValue)hitPoint=origin.Value;
            // Destruction Engine path: localized chunk holes when a DestructibleBuilding is bound.
            var destructible=st.GetComponent<DestructibleBuilding>()??st.GetComponentInChildren<DestructibleBuilding>(true);
            bool localized=false;
            if(destructible){
                // Wind / blade-like spells prefer a directional cut (OpenFracture optional for single chunks).
                bool windCut=s.spec.element=="wind"||s.spec.id.IndexOf("blade",System.StringComparison.OrdinalIgnoreCase)>=0
                    ||s.spec.id.IndexOf("slash",System.StringComparison.OrdinalIgnoreCase)>=0;
                if(windCut){
                    Vector3 from=origin??(owner?owner.Center:hitPoint-blast);
                    Vector3 dir=(hitPoint-from);if(dir.sqrMagnitude<.0001f)dir=blast;
                    destructible.SetFractureBackend(new OpenFractureBackend());
                    localized=destructible.ApplyDirectionalCut(hitPoint-dir.normalized*.2f,dir.normalized,Mathf.Max(1.2f,s.spec.radius*2.5f),.35f,amount,"wind");
                }
                if(!localized){
                    if(s.spec.element=="ice")
                        destructible.ApplyIceBrittle(hitPoint,Mathf.Max(.6f,s.spec.radius), .4f, 5.5f);
                    if(s.spec.element=="fire")
                        destructible.ApplyFireWeaken(hitPoint,Mathf.Max(.7f,s.spec.radius), .38f, 8f);
                    if(s.spec.element=="water")
                        destructible.ApplyWaterSoak(hitPoint,Mathf.Max(.7f,s.spec.radius), .28f, 7f);
                    if(s.spec.element=="thunder")
                        destructible.ApplyThunderShock(hitPoint,Mathf.Max(.55f,s.spec.radius), .42f, 3.5f);
                    if(s.spec.id=="rock_quake"||(s.spec.element=="rock"&&s.spec.id.IndexOf("quake",System.StringComparison.OrdinalIgnoreCase)>=0)){
                        localized=destructible.ApplyQuakeToFoundations(amount,Mathf.Max(1f,s.spec.radius*1.5f));
                    }
                    if(s.spec.element=="gravity"||s.spec.id.IndexOf("tele",System.StringComparison.OrdinalIgnoreCase)>=0){
                        Vector3 pull=origin.HasValue?(origin.Value-hitPoint):(owner?owner.Center-hitPoint:blast);
                        localized=destructible.TryTelekinesisRip(hitPoint,pull,amount,Mathf.Max(.5f,s.spec.radius));
                    }
                    if(!localized){
                        var impact=DestructionImpact.FromSpell(hitPoint,normal??blast,origin??(owner?owner.Center:hitPoint-blast),amount,s.spec.radius,s.spec.element,owner?owner.gameObject:null);
                        localized=destructible.ApplyImpact(impact);
                    }
                }
            }
            bool collapsed=st.ApplyHp(st.Hp-amount,now,s.Color,blast,s.spec.element,hitPoint);
            if(!collapsed&&origin.HasValue)MarkStructureContact(st,s,origin.Value,normal,amount);
            var center=hitPoint;
            if((center-st.transform.position).sqrMagnitude<.05f)
                center=st.transform.position+Vector3.up*st.spec.h*(collapsed?.24f:stage==0?.78f:.48f);
            var material=st.temporary||st.spec.kind=="icepillar"?"ice":st.spec.kind=="tree"||st.spec.kind=="bigtree"?"wood":st.spec.kind=="basalt"?"basalt":"stone";
            bool bandLost=stage!=st.DamageStage;
            if(amount>0&&!st.spec.@fixed){
                // Localized engine owns physical shards; avoid duplicate cube ChipBurst over the hole.
                if(!bandLost&&!localized){
                    int chips=s.spec.element=="fire"||s.spec.element=="thunder"?8:s.spec.element=="gravity"?10:6;
                    MasonryBreakaway.ChipBurst(center,blast,s.Color,s.spec.element,MasonryBreakaway.LiveMeshes(st),chips);
                }
                // Dust / surface fracture only — not a second cube rain over the masonry shards.
                int dust=collapsed?12:bandLost||localized?8:5;
                fx.Fracture(center,s.Color,dust,material,s.spec.element,blast);
                if(s.spec.element=="fire"||s.spec.element=="thunder")
                    fx.Impact(s,center,Mathf.Max(.8f,s.spec.radius),true,null,arena,now,blast);
            }
            if(collapsed&&st.spec.kind=="crystal")Crystal(st,s,owner,now);
        }
        void MarkStructureContact(StructureView st,SpellAsset spell,Vector3 origin,Vector3? normal,float amount){
            // The event's virtual contacts use normal stage/HP destruction
            // without painting elemental burn/steam marks, including crystal
            // chains propagated through DamageStructure.
            if(spell.spec.element==ChaosCombat.NeutralElement)return;
            Vector3 center=st.collision.bounds.center;
            Vector3 outwards=normal??(origin-center).normalized;
            if(outwards.sqrMagnitude<.01f)outwards=Vector3.up;
            var point=normal.HasValue?origin:st.collision.ClosestPoint(origin);
            // AOE can originate inside a simplified collider. Choose its outer
            // surface so the mark is on surviving art rather than in its middle.
            if(!normal.HasValue&&(point-origin).sqrMagnitude<.0001f){
                point=st.collision.ClosestPoint(center+outwards*(st.collision.bounds.extents.magnitude+1));
            }
            float radius=Mathf.Clamp(.36f+Mathf.Sqrt(Mathf.Max(0,amount))*.13f+spell.spec.radius*.22f,.48f,2.2f);
            fx.Residue.OnStructure(spell,st,point,outwards,radius);
        }
        // Local training authority: masonry sectors absorb structure damage, never player damage.
        // The permanent spawn sectors and core are protected. Holes stop being valid floors.
        public void DamageTerrain(TerrainTile tile,float amount,SpellAsset spell,ArcaneActor owner,float now,Vector3 point){
            if(!tile||!tile.Alive||tile.reinforced)return;
            if(!tile.Damage(amount,now))return;
            // Ground production sheet: chipped → crumbled slab → hole. Burst denser as the sector opens.
            int chunks=tile.DamageStage==1?8:tile.DamageStage==2?12:18;
            if(spell.spec.element=="gravity")chunks+=5;
            else if(spell.spec.element=="fire"||spell.spec.element=="thunder")chunks+=3;
            Vector3 blast=point-owner.transform.position;if(blast.sqrMagnitude<.01f)blast=owner.transform.forward;
            fx.Fracture(point,spell.Color,chunks,arena.Spec.id=="glacier"?"ice":arena.Spec.id=="volcano"?"basalt":"stone",spell.spec.element,blast);
            if(!tile.Alive){
                foreach(var cover in arena.Cover)
                    if(cover&&!cover.spec.@fixed&&tile.Contains(cover.spec.x,cover.spec.z))
                        {DamageStructure(cover,cover.Hp+1,spell,owner,now);cover.visual.gameObject.SetActive(false);}
            }
        }
        void TerrainImpact(ArcaneActor owner,SpellAsset spell,Vector3 p,float radius,float now,TerrainTile direct=null){
            if(spell.spec.structure<=0||arena.terrain.Length==0)return;
            if(direct!=null)DamageTerrain(direct,spell.spec.structure*.8f,spell,owner,now,p);
            float reach=Mathf.Max(1,radius);
            float surface=arena.TryFloor(p.x,p.z,now,out var h)?h:0;
            if(p.y>surface+1.4f+reach*.30f)return;
            arena.CollectTerrain(p.x,p.z,reach,impactTiles);
            foreach(var tile in impactTiles){
                if(tile==direct||!tile.Alive||tile.reinforced)continue;
                float d=tile.Distance(p.x,p.z);if(d>reach)continue;
                DamageTerrain(tile,spell.spec.structure*.55f*(1-d/reach*.65f),spell,owner,now,p);
            }
        }
        void Crystal(StructureView crystal,SpellAsset s,ArcaneActor owner,float now){
            var center=crystal.transform.position;float radius=data.crystalBurst.radius;fx.Play("crystal",center,.95f);fx.RingAt(fx.transform,center,radius,new Color(.3f,.9f,.85f),.65f,.09f);
            foreach(var a in actors){
                if(!a.State.Alive)continue;var d=Flat(a.transform.position-center);var len=d.magnitude;if(len>radius)continue;
                float f=1-len/radius*.5f;if(len<.05f)d=Flat(a.transform.position).normalized;
                a.State.Tag(ActorId(owner),now);a.Impulse(d.normalized*data.crystalBurst.knock*f+Vector3.up*data.crystalBurst.lift*f,now,false);
            }
            // Snapshot count is stable: crystal chains only disable cover, never mutate the list.
            foreach(var other in arena.Cover){
                if(!other||other==crystal||!other.IsAlive)continue;
                float distance=ArenaMath.SurfaceDistance(other.spec,center.x,center.z);if(distance<=radius)
                    DamageStructure(other,40*(1-distance/radius*.5f),s,owner,now,center);
            }
        }
        void Explosion(ArcaneActor owner,SpellAsset spell,Vector3 p,float radius,float now,ArcaneActor direct,StructureView directStructure,bool nova=false,TerrainTile directTile=null){
            var s=spell.spec;Impact(owner,spell,p,radius,now,null,false);TerrainImpact(owner,spell,p,radius,now,directTile);
            if(radius>0){
                foreach(var t in actors){
                    if(!t.State.Alive||t==direct||!Enemy(owner,t))continue;
                    var delta=t.Center-p;float dist=delta.magnitude;if(dist>radius)continue;
                    if(s.id=="rock_quake"&&!t.Controller.isGrounded)continue;
                    if(Covered(p+Vector3.up*.08f,t.Center,directStructure))continue;
                    float f=1-dist/radius*(nova?.4f:.5f);float k=s.knock*f;
                    HitActor(owner,t,spell,(nova?s.damage:s.aoeDamage)*f,Flat(delta).normalized*k+Vector3.up*(k*.35f+s.lift*f),now,nova?1:.5f,true,nova);
                }
                foreach(var st in arena.Cover){
                    if(!st||st==directStructure||!st.IsAlive||p.y>st.spec.y+st.spec.h+radius)continue;
                    var d=ArenaMath.SurfaceDistance(st.spec,p.x,p.z);
                    if(d<=radius)DamageStructure(st,s.structure*(1-d/radius*.5f),spell,owner,now,p);
                }
            }
            if(s.element=="fire"){
                for(int i=zones.Count-1;i>=0;i--)if(zones[i].frost&&Vector3.Distance(zones[i].pos,p)<zones[i].spec.radius){UnityEngine.Object.Destroy(zones[i].ring);zones.RemoveAt(i);}
            }
            GroundResidue(spell,p,radius,now);
            AddZone(owner,spell,p);
        }
        void AddZone(ArcaneActor owner,SpellAsset spell,Vector3 p,ZoneSpec special=null,bool frost=false){
            var spec=special??spell.spec.zone;if(spec==null||spec.time<=0||spec.radius<=0)return;
            if(arena.TryFloor(p.x,p.z,0,out var y)&&p.y<y+2.5f)p.y=y;
            zones.Add(new Zone{caster=owner,spell=spell,spec=spec,pos=p,remaining=spec.time,frost=frost,ring=fx.ZoneAt(spell,p,spec.radius)});
        }
        public void FrostZone(ArcaneActor owner,SpellAsset ice,Vector3 point,float r)=>AddZone(owner,ice,point,new ZoneSpec{radius=r,time=3.1f,slow=.6f},true);
        public void RitualImpact(ArcaneActor owner,SpellAsset spell,Vector3 point,float radius,float now,string id){
            // High-energy visual variant only; damage, terrain coefficient and
            // player status continue to use the unchanged ritual authority.
            var presentation=data.Spell(id=="meteorfall"?"fire_meteor":id=="astral_shift"?"gravity_repulse":"ice_nova");
            Impact(owner,spell,point,radius,now,presentation,false);
            foreach(var a in actors){
                if(!a.State.Alive||!Enemy(owner,a))continue;var delta=a.transform.position-point;float dist=delta.magnitude;
                if(dist>radius||Covered(point+Vector3.up,a.Center))continue;float fall=1-.35f*dist/radius;
                if(id=="meteorfall"){
                    var fake=new SpellSpec{element="fire",id="ult_meteorfall",burn=new BurnSpec{dps=3,time=2}};
                    a.State.Hit(fake,27*fall,owner.State.Id,now);a.Impulse(Flat(delta).normalized*5*fall+Vector3.up*3*fall,now);
                }else if(id=="astral_shift"){
                    a.State.Damage(13*fall,owner.State.Id,now,"ult_astral_shift");a.Impulse(Flat(delta).normalized*3+Vector3.up*6*fall,now);
                }else{
                    a.State.Hit(new SpellSpec{id="ult_frost_age",element="ice",slow=new SlowSpec{mult=.52f,time=2.2f}},15*fall,owner.State.Id,now);
                }
            }
            foreach(var st in arena.Cover)if(st&&st.IsAlive&&ArenaMath.SurfaceDistance(st.spec,point.x,point.z)<=radius)
                DamageStructure(st,id=="meteorfall"?58:id=="astral_shift"?28:14,spell,owner,now,point);
            if(id=="meteorfall"||id=="astral_shift")TerrainImpact(owner,spell,point,radius,now);
            if(id=="frost_age")FrostZone(owner,spell,point,radius);
            GroundResidue(presentation?presentation:spell,point,radius,now);
        }
        public void Tick(float now,float dt){
            for(int i=shots.Count-1;i>=0;i--){
                var shot=shots[i];var s=shot.spell.spec;shot.age+=dt;var prev=shot.pos;var velocity=shot.vel;
                if(s.type=="lob")shot.vel+=Vector3.down*s.gravity*dt;
                var displacement=(velocity+shot.vel)*(.5f*dt);var len=displacement.magnitude;var direction=len>.001f?displacement/len:Vector3.forward;
                var stop=false;
                int n=Physics.SphereCastNonAlloc(prev,Mathf.Max(.03f,s.radius),direction,projectileHits,len,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore);
                Array.Sort(projectileHits,0,n,HitOrder);
                for(int j=0;j<n;j++){
                    var hit=projectileHits[j];
                    var contact=hit.distance<=.0001f&&hit.point==Vector3.zero?hit.collider.ClosestPoint(prev):hit.point;
                    var target=hit.collider.GetComponentInParent<ArcaneActor>();
                    if(target){
                        if(!target.State.Alive||!Enemy(shot.caster,target)||!shot.hits.Add(target.State.Id))continue;
                        bool control=shot.fan.Add(target.State.Id);
                        var k=Flat(shot.vel).normalized*s.knock+Vector3.up*(s.knock*.3f+s.lift);
                        HitActor(shot.caster,target,shot.spell,s.damage,k,now,1,control);
                        if(s.pierce)continue;
                        Explosion(shot.caster,shot.spell,contact,s.aoe,now,target,null);stop=true;break;
                    }
                    var st=hit.collider.GetComponentInParent<StructureView>();
                    if(st&&(!st.IsAlive||st==shot.source))continue;
                    var tile=hit.collider.GetComponentInParent<TerrainTile>();
                    if(st){
                        DamageStructure(st,s.structure,shot.spell,shot.caster,now,contact,hit.normal);
                        if(s.structure<=0&&st.IsAlive)fx.Residue.OnStructure(shot.spell,st,contact,hit.normal,Mathf.Max(.65f,s.radius));
                    }
                    Explosion(shot.caster,shot.spell,contact,s.aoe,now,null,st,false,tile);
                    if(tile&&tile.Alive&&hit.normal.y<.7f)fx.Residue.OnTerrainContact(shot.spell,tile,contact,hit.normal,Mathf.Max(.65f,s.radius));
                    stop=true;break;
                }
                shot.pos+=displacement;shot.travelled+=s.type=="lob"?Flat(displacement).magnitude:len;
                if(!stop&&(shot.travelled>s.range||shot.age>=shot.maxAge||shot.pos.y<arena.Spec.killY)){Explosion(shot.caster,shot.spell,shot.pos,s.aoe,now,null,null);stop=true;}
                if(stop){fx.RetireProjectile(shot.visual);shots.RemoveAt(i);continue;}
                shot.visual.transform.position=shot.pos;
                if(shot.caster&&shot.caster.Local)shot.visual.transform.localScale=Vector3.one*ElementalArt.ProjectilePresentationScale(s.radius,shot.travelled);
                if(shot.vel.sqrMagnitude>.001f)shot.visual.transform.rotation=Quaternion.LookRotation(shot.vel);
            }
            for(int i=zones.Count-1;i>=0;i--){
                var z=zones[i];z.remaining-=dt;z.tick+=dt;
                if(z.remaining<=0){UnityEngine.Object.Destroy(z.ring);zones.RemoveAt(i);continue;}
                bool tick=z.tick>=.5f;if(tick)z.tick-=.5f;
                foreach(var a in actors){
                    if(!a.State.Alive)continue;var d=Flat(z.pos-a.transform.position);float len=d.magnitude;
                    if(len>z.spec.radius||Mathf.Abs(a.transform.position.y-z.pos.y)>3)continue;
                    if(z.spec.wet&&a.transform.position.y-z.pos.y<.7f)a.State.Soak();
                    if(!Enemy(z.caster,a))continue;
                    if(z.spec.pull>0&&len>.3f){a.State.Tag(ActorId(z.caster),now);a.Pull(d/len*z.spec.pull*(1-len/z.spec.radius*.4f)*dt*4);}
                    if(z.spec.slow>0&&a.transform.position.y-z.pos.y<.7f)a.State.ApplySlow(.7f,z.spec.slow,z.frost?"ice":"water");
                    if(tick&&z.spec.dps>0)HitActor(z.caster,a,z.spell,z.spec.dps*.5f,Vector3.zero,now);
                }
                if(tick&&z.spec.structureDps>0)
                    foreach(var st in arena.Cover)if(st&&st.IsAlive&&ArenaMath.SurfaceDistance(st.spec,z.pos.x,z.pos.z)<z.spec.radius)
                        DamageStructure(st,z.spec.structureDps*.5f,z.spell,z.caster,now,z.pos);
            }
            for(int i=walls.Count-1;i>=0;i--){
                var w=walls[i];if(!w.view||!w.view.IsAlive||w.expires<=now){
                    arena.Cover.Remove(w.view);if(w.view) {w.view.collision.enabled=false;UnityEngine.Object.Destroy(w.view.gameObject);}walls.RemoveAt(i);
                }
            }
            foreach(var tile in arena.terrain){
                if(tile.Alive||now-tile.DownAt<30)continue;
                bool occupied=false;foreach(var a in actors)if(a.State.Alive&&tile.Contains(a.transform.position.x,a.transform.position.z)){occupied=true;break;}
                if(!occupied)tile.Restore();
            }
            foreach(var st in arena.structures){
                // The support raycast matters only when a destroyed structure
                // is eligible to return. The linear review switch preserves
                // the former query ordering for a same-player A/B.
                if(arena.UseSpatialQueries&&(st.IsAlive||now-st.DownAt<data.structureRespawn))continue;
                if(arena.terrain.Length>0&&!arena.TryFloor(st.spec.x,st.spec.z,now,out _))continue;
                if(!arena.UseSpatialQueries&&(st.IsAlive||now-st.DownAt<data.structureRespawn))continue;
                bool occupied=false;foreach(var a in actors)if(a.State.Alive&&ArenaMath.SurfaceDistance(st.spec,a.transform.position.x,a.transform.position.z)<.8f){occupied=true;break;}
                if(!occupied)st.ApplyHp(st.spec.hp,now,Color.clear);
            }
        }
        public bool ClearFrostAt(Vector3 p){
            bool removed=false;for(int i=zones.Count-1;i>=0;i--)if(zones[i].frost&&(zones[i].pos-p).magnitude<zones[i].spec.radius){UnityEngine.Object.Destroy(zones[i].ring);zones.RemoveAt(i);removed=true;}return removed;
        }
        // Native review can frame a currently live projectile even when a
        // different pellet of the same fan has already impacted. No shot
        // state is exposed for mutation, and retired visual tails are ignored.
        public Transform ActiveFlightVisual(string id){
            Shot best=null;
            foreach(var shot in shots)if(shot.spell.spec.id==id&&shot.visual&&(best==null||shot.travelled>best.travelled))best=shot;
            return best!=null?best.visual.transform:null;
        }
        public void Reset(){
            SuppressPlayerMagic=false;
            foreach(var s in shots)if(s.visual)UnityEngine.Object.Destroy(s.visual);shots.Clear();
            foreach(var z in zones)if(z.ring)UnityEngine.Object.Destroy(z.ring);zones.Clear();
            foreach(var w in walls){arena.Cover.Remove(w.view);if(w.view){w.view.collision.enabled=false;UnityEngine.Object.Destroy(w.view.gameObject);}}walls.Clear();
        }
    }
}
