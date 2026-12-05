using System;
using System.Collections.Generic;
using BrawlArcano.Art;
using BrawlArcano.Core;
using BrawlArcano.Gameplay;
using BrawlArcano.World;
using UnityEngine;
using UnityEngine.Rendering;

namespace BrawlArcano.VFX {
    public readonly struct LiveAtmosphereFrame {
        public readonly Color Tint;public readonly float TintAmount,Light;
        public readonly Vector4 Clouds,Gust,Sky;
        public LiveAtmosphereFrame(Color tint,float amount,float light,Vector4 clouds=default,Vector4 gust=default,Vector4 sky=default){
            Tint=tint;TintAmount=amount;Light=light;Clouds=clouds;Gust=gust;Sky=sky;
        }
    }
    public interface ILiveEventVisual:IDisposable {
        int VisibleObjects{get;}
        int MeshTriangles{get;}
        LiveAtmosphereFrame Apply(LiveEventFrame frame);
        void ApplyBudget();
    }

    /// <summary>Three distinct Sky events: genuine volumetric tide, moving
    /// sculpted cloud silhouettes, and world-space wind over real scenery.
    /// The authority owns gravity; none of these objects are physical.</summary>
    public sealed class SkyLiveEventVisual:ILiveEventVisual {
        readonly string id;readonly GameObject root;
        readonly List<Mesh> meshes=new List<Mesh>();
        readonly List<Renderer> renderers=new List<Renderer>();
        readonly MaterialPropertyBlock block=new MaterialPropertyBlock();
        readonly float seedAngle;readonly AudioClip cue;readonly AudioSource source;bool climaxPlayed;
        int triangles;
        static readonly int Intensity=Shader.PropertyToID("_EventIntensity"),Swim=Shader.PropertyToID("_SwimPhase"),
            EventClock=Shader.PropertyToID("_EventClock"),BaseColor=Shader.PropertyToID("_BaseColor");

        public int VisibleObjects{get{
            int n=0;foreach(var r in renderers)if(r&&r.enabled&&r.gameObject.activeInHierarchy)n++;return n;
        }}
        public int MeshTriangles=>triangles;
        public SkyLiveEventVisual(LiveEventFrame frame,ArenaRuntime arena,ArtCatalog art){
            id=frame.Spec.Id;seedAngle=(frame.Seed%1009)/1009f*.24f-.12f;
            root=new GameObject("Live event presentation • "+id);root.transform.SetParent(arena.transform,false);
            if(id=="sky_leviathans"){
                var mesh=LiveEventMesh.Leviathan();meshes.Add(mesh);triangles+=(int)mesh.GetIndexCount(0)/3;
                for(int i=0;i<3;i++)Add("Cloud leviathan "+i,mesh,art.Material("LiveCloudLeviathan"));
            }else if(id=="sky_windturn"){
                var mesh=LiveEventMesh.WindRibbon();meshes.Add(mesh);triangles+=(int)mesh.GetIndexCount(0)/3;
                for(int i=0;i<12;i++)Add("Upward wind silk "+i,mesh,art.Material("LiveSkyWind"));
            }
            cue=LiveEventAudio.Create(id,frame.Seed);
            source=root.AddComponent<AudioSource>();source.clip=cue;source.playOnAwake=false;source.spatialBlend=0;
            source.volume=.35f;source.Play();
            ApplyBudget();
        }
        void Add(string name,Mesh mesh,Material material){
            if(!material)throw new InvalidOperationException("Live event material not baked: "+name);
            var o=new GameObject(name);o.transform.SetParent(root.transform,false);
            o.AddComponent<MeshFilter>().sharedMesh=mesh;
            var r=o.AddComponent<MeshRenderer>();r.sharedMaterial=material;
            r.shadowCastingMode=ShadowCastingMode.Off;r.receiveShadows=false;
            r.lightProbeUsage=LightProbeUsage.Off;r.reflectionProbeUsage=ReflectionProbeUsage.Off;
            renderers.Add(r);
        }
        public void ApplyBudget(){
            int cap=id=="sky_windturn"?GraphicsQuality.CosmeticCount(renderers.Count,6):renderers.Count;
            for(int i=0;i<renderers.Count;i++)if(renderers[i])renderers[i].enabled=i<cap;
        }
        public LiveAtmosphereFrame Apply(LiveEventFrame f){
            float s=f.Intensity,t=f.Elapsed;
            if(f.Phase==LiveEventPhase.Active&&!climaxPlayed){
                climaxPlayed=true;source.Stop();source.pitch=id=="sky_leviathans"?.72f:id=="sky_windturn"?1.14f:.84f;
                source.volume=.29f;source.Play();
            }
            if(id=="sky_tide"){
                // Actual optical field rises behind the playable safety
                // cylinder, from the same HDR/3D volume as the normal map.
                float surge=46*s*(.92f+.08f*Mathf.Sin(t*.6f));
                return new LiveAtmosphereFrame(new Color(.79f,.91f,1),s*.38f,1-s*.29f,
                    new Vector4(surge,1.36f*s,12*s*Mathf.Sin(t*.2f),22*s*Mathf.Cos(t*.17f)));
            }
            if(id=="sky_leviathans"){
                // Three giants follow different altitudes and radii. One
                // silhouette always crosses each third of the horizon.
                for(int i=0;i<renderers.Count;i++){
                    var r=renderers[i];
                    float a=Mathf.PI+.31f+seedAngle+(f.WholeProgress-.50f)*1.36f+i*Mathf.PI*2/3;
                    float radius=106+i*23;
                    var position=new Vector3(Mathf.Cos(a)*radius,62+i*10+3.5f*Mathf.Sin(t*.62f+i),Mathf.Sin(a)*radius);
                    var tangent=new Vector3(-Mathf.Sin(a),0,Mathf.Cos(a));
                    r.transform.localPosition=position;
                    r.transform.localRotation=Quaternion.LookRotation(tangent,Vector3.up)*Quaternion.Euler(0,-90,Mathf.Sin(t*.43f+i)*3.5f);
                    r.transform.localScale=Vector3.one*(1.12f-i*.12f);
                    block.Clear();block.SetFloat(Intensity,s);block.SetFloat(Swim,t*.95f+i*1.9f);r.SetPropertyBlock(block);
                }
                // As they pass the sun the actual key attenuates; direction
                // stays tied to the source rather than inventing a new sun.
                float shade=s*(.23f+.12f*Mathf.Sin(f.WholeProgress*Mathf.PI));
                return new LiveAtmosphereFrame(new Color(.73f,.85f,1),s*.25f,1-shade,
                    new Vector4(3.6f*s,.12f*s,0,0));
            }
            if(id=="sky_windturn"){
                float angle=.28f+seedAngle;
                var direction=new Vector2(Mathf.Cos(angle),Mathf.Sin(angle));
                float gust=s*(.78f+.22f*Mathf.Sin(t*1.2f));
                for(int i=0;i<renderers.Count;i++){
                    var r=renderers[i];
                    // Draw a corkscrew of rising streamers around the gaps,
                    // well outside the canonical traversal envelope.
                    float a=Mathf.PI+.22f+i*Mathf.PI*2/12+seedAngle+.16f*Mathf.Sin(t*.28f+i);
                    float radius=48+(i%3)*12;
                    r.transform.localPosition=new Vector3(Mathf.Cos(a)*radius,19+(i%4)*7+1.3f*Mathf.Sin(t*.8f+i),Mathf.Sin(a)*radius);
                    var tangent=new Vector3(-Mathf.Sin(a),0,Mathf.Cos(a));
                    r.transform.localRotation=Quaternion.LookRotation(tangent)*Quaternion.Euler(0,-90,Mathf.Sin(i)*7);
                    r.transform.localScale=Vector3.one*(1.0f+(i%3)*.20f);
                    block.Clear();block.SetFloat(Intensity,s);block.SetFloat(EventClock,t+i*.32f);
                    block.SetColor(BaseColor,i%3==0?new Color(.98f,.76f,.38f,.98f):new Color(.41f,.76f,.98f,.92f));
                    r.SetPropertyBlock(block);
                }
                return new LiveAtmosphereFrame(new Color(.82f,.94f,1),s*.14f,1-s*.09f,
                    new Vector4(7*s,.30f*s,direction.x*t*4.5f*s,direction.y*t*4.5f*s),
                    new Vector4(direction.x,direction.y,gust,t));
            }
            return new LiveAtmosphereFrame(Color.white,0,1);
        }
        public void Dispose(){
            if(root){root.SetActive(false);UnityEngine.Object.Destroy(root);}
            renderers.Clear();
            foreach(var m in meshes)if(m)UnityEngine.Object.Destroy(m);
            meshes.Clear();triangles=0;if(cue)UnityEngine.Object.Destroy(cue);
        }
    }
}
