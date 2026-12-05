using System;
using System.Collections.Generic;
using System.Linq;
using Unity.Profiling;
using Unity.Profiling.LowLevel.Unsafe;
using UnityEngine;
using UnityEngine.Profiling;
using UnityEngine.Rendering.Universal;
using UnityEngine.Rendering;

namespace BrawlArcano.Gameplay {
    /// <summary>Opt-in native-player measurements. Counters absent on a
    /// platform/release build are explicitly listed, never fabricated as zero.</summary>
    public sealed class NativeProfile:IDisposable {
        [Serializable] public sealed class Counter {
            public string name,unit;
            public int samples;
            public double median,p90,peak;
        }
        [Serializable] public sealed class Report {
            public string quality;
            public float renderScale;
            public int msaa,shadowResolution,shadowCascades,additionalLights,mipLimit,eligibleDetails,culledDetails,ambientEmitters,lodCandidates,activeLods;
            public float shadowDistance;
            public bool spatialQueries,shadowBatchesEnabled,releaseVisualCpu;
            public int spatialCells,movingSectors,shadowBatches,shadowSlotsAvoided,readableActiveVisualMeshes,releasedVisualStageMeshes;
            public long floorQueries,floorCandidateChecks,rangeQueries,rangeCandidates;
            public double lobbyReadyMs,arenaSetupMs,matchSetupMs,visualBudgetSetupMs;
            public long totalAllocatedBytes,totalReservedBytes,monoUsedBytes,monoHeapBytes;
            public Counter[] counters;
            public string[] unavailable;
        }
        sealed class Metric {
            public string name,unit;public ProfilerRecorder recorder;
            public readonly List<double> values=new List<double>();
        }
        readonly List<Metric> metrics=new List<Metric>();
        readonly List<string> unavailable=new List<string>();
        readonly List<double> cpu=new List<double>(),gpu=new List<double>();
        readonly FrameTiming[] timings=new FrameTiming[1];
        readonly long floorBefore,floorChecksBefore,rangeBefore,rangeCandidatesBefore;
        public NativeProfile(TrainingSession session=null){
            if(session&&session.Arena){
                floorBefore=session.Arena.FloorQueries;floorChecksBefore=session.Arena.FloorCandidateChecks;
                rangeBefore=session.Arena.RangeQueries;rangeCandidatesBefore=session.Arena.RangeCandidates;
            }
            var handles=new List<ProfilerRecorderHandle>();ProfilerRecorderHandle.GetAvailable(handles);
            var wanted=new[]{"Main Thread","Render Thread","Draw Calls Count","SetPass Calls Count","Batches Count","Triangles Count","Vertices Count","Shadow Casters Count","GC Allocated In Frame","Total Used Memory","Total Reserved Memory","Gfx Used Memory","Texture Memory","Mesh Memory","Render Textures Bytes"};
            foreach(var name in wanted){
                bool found=false;
                foreach(var handle in handles){
                    var desc=ProfilerRecorderHandle.GetDescription(handle);
                    if(desc.Name!=name)continue;
                    try{
                        var recorder=ProfilerRecorder.StartNew(desc.Category,desc.Name,1);
                        if(!recorder.Valid){recorder.Dispose();continue;}
                        metrics.Add(new Metric{name=name,unit=desc.UnitType.ToString(),recorder=recorder});found=true;break;
                    }catch(ArgumentException){}
                }
                if(!found)unavailable.Add(name);
            }
        }
        public void Sample(){
            foreach(var m in metrics)if(m.recorder.Valid&&m.recorder.Count>0)m.values.Add(m.recorder.LastValue);
            FrameTimingManager.CaptureFrameTimings();
            if(FrameTimingManager.GetLatestTimings(1,timings)>0){
                if(timings[0].cpuFrameTime>0)cpu.Add(timings[0].cpuFrameTime);
                if(timings[0].gpuFrameTime>0)gpu.Add(timings[0].gpuFrameTime);
            }
        }
        static Counter Summarize(string name,string unit,List<double> values){
            values.Sort();int n=values.Count;
            double At(double p)=>values[Math.Clamp((int)Math.Ceiling(n*p)-1,0,n-1)];
            return new Counter{name=name,unit=unit,samples=n,median=At(.5),p90=At(.9),peak=values[n-1]};
        }
        public Report Finish(TrainingSession session,string quality){
            var result=new List<Counter>();
            foreach(var m in metrics)if(m.values.Count>0)result.Add(Summarize(m.name,m.unit,m.values));else unavailable.Add(m.name);
            if(cpu.Count>0)result.Add(Summarize("FrameTiming CPU","Milliseconds",cpu));else unavailable.Add("FrameTiming CPU");
            if(gpu.Count>0)result.Add(Summarize("FrameTiming GPU","Milliseconds",gpu));else unavailable.Add("FrameTiming GPU");
            var urp=GraphicsSettings.currentRenderPipeline as UniversalRenderPipelineAsset;
            var arena=session.Arena;
            return new Report{quality=quality,spatialQueries=arena.UseSpatialQueries,shadowBatchesEnabled=arena.UseShadowBatches,releaseVisualCpu=arena.ReleaseVisualCpuCopies,
                spatialCells=arena.SpatialCells,movingSectors=arena.MovingSectors,
                floorQueries=arena.FloorQueries-floorBefore,floorCandidateChecks=arena.FloorCandidateChecks-floorChecksBefore,
                rangeQueries=arena.RangeQueries-rangeBefore,rangeCandidates=arena.RangeCandidates-rangeCandidatesBefore,
                shadowBatches=arena.terrain.Count(t=>t.shadowBatch&&t.shadowBatch.Active),
                shadowSlotsAvoided=arena.terrain.Where(t=>t.shadowBatch&&t.shadowBatch.Active).Sum(t=>t.shadowBatch.mergedSlots-1),
                readableActiveVisualMeshes=arena.terrain.Count(t=>t.Alive&&t.surface.sharedMesh.isReadable),
                releasedVisualStageMeshes=arena.terrain.Sum(t=>t.stages.Count(m=>!m.isReadable)),
                renderScale=urp?urp.renderScale:1,msaa=urp?urp.msaaSampleCount:0,shadowResolution=urp?urp.mainLightShadowmapResolution:0,
                shadowCascades=urp?urp.shadowCascadeCount:0,additionalLights=urp?urp.maxAdditionalLightsCount:0,shadowDistance=urp?urp.shadowDistance:0,
                mipLimit=QualitySettings.globalTextureMipmapLimit,eligibleDetails=session.VisualBudget?session.VisualBudget.EligibleDetails:0,culledDetails=session.VisualBudget?session.VisualBudget.CulledDetails:0,ambientEmitters=session.VisualBudget?session.VisualBudget.AmbientEmitters:0,lodCandidates=session.VisualBudget?session.VisualBudget.LodCandidates:0,activeLods=session.VisualBudget?session.VisualBudget.ActiveLods:0,visualBudgetSetupMs=session.LastVisualBudgetSetupMs,lobbyReadyMs=session.LobbyReadyMs,arenaSetupMs=session.LastArenaSetupMs,matchSetupMs=session.LastMatchSetupMs,
                totalAllocatedBytes=Profiler.GetTotalAllocatedMemoryLong(),totalReservedBytes=Profiler.GetTotalReservedMemoryLong(),monoUsedBytes=Profiler.GetMonoUsedSizeLong(),monoHeapBytes=Profiler.GetMonoHeapSizeLong(),
                counters=result.ToArray(),unavailable=unavailable.ToArray()};
        }
        public void Dispose(){foreach(var m in metrics)m.recorder.Dispose();}
    }
}
