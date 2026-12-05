using System;
using System.Collections.Generic;
using BrawlArcano.Player;
using BrawlArcano.Core;
using BrawlArcano.Art;
using BrawlArcano.VFX;
using BrawlArcano.World;

namespace BrawlArcano.Gameplay {
    /// <summary>Match-local bridge from event authority to presentation.
    /// No network/wire change: a future host can transport ID, seed and
    /// simulation timestamp, not a transform or a particle each tick.</summary>
    public sealed class LiveEventDirector:IDisposable {
        readonly LiveEventSchedule schedule;
        readonly ArenaRuntime arena;readonly ArtCatalog art;readonly MapAtmosphere atmosphere;readonly IReadOnlyList<ArcaneActor> actors;readonly ArcaneCamera camera;
        ILiveEventVisual visual;int lease;
        public LiveEventFrame Frame{get;private set;}
        public float Gravity=>Frame.Gravity;
        public float Friction=>Frame.Friction;
        public int VisibleObjects=>visual?.VisibleObjects??0;
        public int MeshTriangles=>visual?.MeshTriangles??0;
        public int EventsStarted=>schedule.EventsStarted;
        public LiveEventDirector(ArenaRuntime arena,ArtCatalog art,MapAtmosphere atmosphere,int seed,IReadOnlyList<ArcaneActor> actors,ArcaneCamera camera,bool chaos=false){
            this.arena=arena;this.art=art;this.atmosphere=atmosphere;this.actors=actors;this.camera=camera;
            schedule=new LiveEventSchedule(arena.Spec.id,seed,chaos:chaos);
        }
        public void Tick(float now,float remaining,bool ritualPending,bool automatic){
            var frame=schedule.Tick(now,remaining,ritualPending||atmosphere.ActiveWeather!="",automatic);
            Apply(frame,now);
        }
        public bool TryStartReview(string id,float now,float remaining,bool ritualPending){
            if(!schedule.TryStart(id,now,remaining,ritualPending||atmosphere.ActiveWeather!=""))return false;
            Apply(schedule.Current(now),now);return Frame.IsActive;
        }
        void Apply(LiveEventFrame frame,float now){
            if(!frame.IsActive){ClearVisual();return;}
            if(!Frame.IsActive||Frame.Spec.Id!=frame.Spec.Id){
                ClearVisual();
                if(!atmosphere.TryBeginLiveEvent(frame.Spec.Id,out lease)){schedule.Interrupt(now);return;}
                try{
                    // Future arenas append specialized factories here;
                    // registering a design alone cannot enter the schedule.
                    if(frame.Spec.Id=="chaos_relics")visual=new CitadelLiveEventVisual(frame,arena,art,actors,camera);
                    else if(frame.Spec.Id=="chaos_shuffle"||frame.Spec.Id=="chaos_swap")visual=new ChaosWorldVisual(frame,arena,art,actors,camera);
                    else if(frame.Spec.Arena=="sky")visual=new SkyLiveEventVisual(frame,arena,art);
                    else if(frame.Spec.Arena=="island")visual=new CitadelLiveEventVisual(frame,arena,art,actors,camera);
                    else if(frame.Spec.Arena=="glacier")visual=new GlacierLiveEventVisual(frame,arena,art);
                    else if(frame.Spec.Arena=="volcano")visual=new VolcanoLiveEventVisual(frame,arena,art);
                    else if(frame.Spec.Arena=="forest")visual=new ForestLiveEventVisual(frame,arena,art,actors,camera);
                    else if(frame.Spec.Arena=="traps")visual=new SanctuaryLiveEventVisual(frame,arena,art);
                    else throw new InvalidOperationException("Unimplemented event "+frame.Spec.Id);
                }catch{ClearVisual();schedule.Interrupt(now);throw;}
            }
            if(!atmosphere.OwnsLiveEvent(lease)){Interrupt(now);return;}
            Frame=frame;
            try{
                var look=visual.Apply(frame);
                atmosphere.ApplyLiveEvent(lease,look.Tint,look.TintAmount,look.Light,look.Clouds,look.Gust,look.Sky);
            }catch{Interrupt(now);throw;}
        }
        public void SetSwapOutcome(uint movedMask){
            if(visual is ChaosWorldVisual world&&Frame.Spec?.Id=="chaos_swap"&&Frame.Phase==LiveEventPhase.Active)
                world.SetSwapOutcome(movedMask,Frame.Elapsed);
        }
        public void SetChaosEquipment(ArcaneActor actor,bool blade){
            if(visual is CitadelLiveEventVisual equipment&&Frame.Spec?.Id=="chaos_relics"&&Frame.Phase==LiveEventPhase.Active)
                equipment.SetChaosEquipment(actor,blade);
        }
        public void ApplyBudget()=>visual?.ApplyBudget();
        public void Interrupt(float now){schedule.Interrupt(now);ClearVisual();}
        void ClearVisual(){
            visual?.Dispose();visual=null;
            if(lease!=0){if(atmosphere)atmosphere.ReleaseLiveEvent(lease);lease=0;}
            Frame=default;
        }
        public void Dispose()=>ClearVisual();
    }
}
