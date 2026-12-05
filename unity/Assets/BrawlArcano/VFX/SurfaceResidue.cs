using System.Collections.Generic;
using BrawlArcano.Data;
using BrawlArcano.World;
using UnityEngine;
using UnityEngine.Rendering;

namespace BrawlArcano.VFX {
    /// <summary>Presentation-only projected marks on the actual visible mesh of
    /// an authoritative contact. No texture atlas, decal renderer feature, new
    /// geometry or colliders; even non-readable imported meshes are supported.
    /// Marks follow the owner transform and never bridge holes or damaged stages.</summary>
    public sealed class SurfaceResidue {
        public const int MaxMarks=44,MaxVertices=180000,MaxDraws=80;
        sealed class Mark {
            public GameObject visual; public MeshFilter source; public Mesh mesh; public MeshRenderer renderer;
            public TerrainTile tile; public StructureView structure; public int revision,style;
            public Vector3 localPoint; public float age,life; public int vertices,draws;
            public bool Valid=>visual&&source&&source.sharedMesh==mesh&&source.gameObject.activeInHierarchy&&
                (!tile||tile.Alive&&tile.SurfaceRevision==revision)&&(!structure||structure.IsAlive&&structure.SurfaceRevision==revision);
        }
        readonly List<Mark> active=new List<Mark>();
        readonly List<MeshFilter> candidates=new List<MeshFilter>();
        readonly List<TerrainTile> terrainCandidates=new List<TerrainTile>();
        public event System.Action<Vector3> ThermalReaction;
        bool thermal;
        readonly Material material; readonly MaterialPropertyBlock block=new MaterialPropertyBlock();
        int vertices,draws;
        public int Count=>active.Count;
        public int VertexBudget=>vertices;
        public int DrawBudget=>draws;
        public SurfaceResidue(Material material){this.material=material;}
        void Remove(int i){
            var m=active[i];if(m.visual){m.visual.SetActive(false);Object.Destroy(m.visual);}vertices-=m.vertices;draws-=m.draws;active.RemoveAt(i);
        }
        public void Clear(){for(int i=active.Count-1;i>=0;i--)Remove(i);}
        public void Tick(float dt){
            for(int i=active.Count-1;i>=0;i--){
                var m=active[i];m.age+=dt;
                if(!m.Valid||m.age>=m.life){Remove(i);continue;}
                m.renderer.GetPropertyBlock(block);block.SetFloat("_Age",m.age/m.life);m.renderer.SetPropertyBlock(block);
            }
        }
        public int OnGround(SpellAsset spell,ArenaRuntime arena,Vector3 center,float radius,float strength=1){
            if(!arena||!material||!spell)return 0;
            // Actual surfaces only, including real stairs. The projection shader
            // clips each owner's visible triangles independently. No flat disk
            // passes across edges; an empty gap has nothing to draw onto.
            float r=Mathf.Clamp(radius,.46f,5.4f);int count=0;thermal=false;
            candidates.Clear();
            arena.CollectTerrain(center.x,center.z,r,terrainCandidates);
            foreach(var tile in terrainCandidates){
                if(!tile||!tile.Alive||!tile.surface||tile.Distance(center.x,center.z)>r)continue;
                AddCandidate(tile.surface,center,r);
            }
            foreach(var terrace in arena.terraces){
                if(!terrace||!terrace.enabled||!terrace.gameObject.activeInHierarchy)continue;
                var tile=terrace.GetComponentInParent<TerrainTile>();if(tile&&!tile.Alive)continue;
                var mesh=terrace.GetComponent<MeshFilter>();if(mesh)AddCandidate(mesh,center,r);
            }
            SortCandidates(center);
            for(int i=0;i<candidates.Count&&count<8;i++){
                var f=candidates[i];var tile=f.GetComponentInParent<TerrainTile>();
                if(Paint(spell,f,tile,null,center,Vector3.up,r,1.3f,strength))count++;
            }
            candidates.Clear();if(thermal)ThermalReaction?.Invoke(center);return count;
        }
        public int OnStructure(SpellAsset spell,StructureView owner,Vector3 point,Vector3 normal,float radius,float strength=1){
            if(!owner||!owner.IsAlive||!material||!spell||!owner.visual)return 0;
            float r=Mathf.Clamp(radius,.42f,2.35f);thermal=false;
            if(normal.sqrMagnitude<.001f)normal=point-owner.collision.bounds.center;
            if(normal.sqrMagnitude<.001f)normal=Vector3.up;
            candidates.Clear();
            // A gameplay box/cylinder is intentionally simpler than carved art.
            // Project onto the real active mesh, not onto that proxy envelope.
            foreach(var f in owner.visual.GetComponentsInChildren<MeshFilter>())AddCandidate(f,point,r+1.0f);
            SortCandidates(point);int count=0;
            for(int i=0;i<candidates.Count&&count<4;i++)
                if(Paint(spell,candidates[i],null,owner,point,normal,r,Mathf.Clamp(r*1.8f,.8f,2.30f),strength))count++;
            candidates.Clear();if(thermal)ThermalReaction?.Invoke(point);return count;
        }
        public void OnTerrainContact(SpellAsset spell,TerrainTile tile,Vector3 point,Vector3 normal,float radius){
            thermal=false;if(tile&&tile.Alive&&tile.surface)Paint(spell,tile.surface,tile,null,point,normal,Mathf.Clamp(radius,.42f,2.35f),.9f,1);
            if(thermal)ThermalReaction?.Invoke(point);
        }
        void AddCandidate(MeshFilter f,Vector3 center,float radius){
            if(!f||!f.sharedMesh||f.sharedMesh.vertexCount>MaxVertices/3||!f.gameObject.activeInHierarchy||f.name.StartsWith("Elemental residue •"))return;
            var renderer=f.GetComponent<MeshRenderer>();
            if(!renderer||!renderer.enabled||renderer.bounds.SqrDistance(center)>radius*radius)return;
            if(!candidates.Contains(f))candidates.Add(f);
        }
        void SortCandidates(Vector3 p)=>candidates.Sort((a,b)=>a.GetComponent<MeshRenderer>().bounds.SqrDistance(p).CompareTo(b.GetComponent<MeshRenderer>().bounds.SqrDistance(p)));
        bool Paint(SpellAsset spell,MeshFilter source,TerrainTile tile,StructureView structure,Vector3 point,Vector3 normal,float radius,float depth,float strength){
            if(!material||!source||!source.sharedMesh||!source.gameObject.activeInHierarchy)return false;
            var mesh=source.sharedMesh;int style=ElementalArt.Style(spell.spec.element);
            for(int i=active.Count-1;i>=0;i--){
                var old=active[i];if(!old.Valid){Remove(i);continue;}
                if(old.source!=source||Vector3.Distance(old.source.transform.TransformPoint(old.localPoint),point)>=radius*.65f)continue;
                if(old.style==style&&old.age<old.life*.47f)return false;
                if((style==1&&(old.style==2||old.style==5))||(old.style==1&&(style==2||style==5))){
                    thermal=true;Remove(i);
                }
            }
            while(active.Count>=MaxMarks||vertices+mesh.vertexCount>MaxVertices||draws+mesh.subMeshCount>MaxDraws){if(active.Count==0)return false;Remove(0);}
            normal=normal.normalized;if(normal.sqrMagnitude<.01f)normal=Vector3.up;
            Vector3 axis=Vector3.Cross(Mathf.Abs(normal.y)>.88f?Vector3.forward:Vector3.up,normal).normalized;
            Quaternion orientation=Quaternion.LookRotation(normal,Vector3.Cross(normal,axis).normalized);
            var frame=Matrix4x4.TRS(point,orientation,new Vector3(radius,radius,1)).inverse;
            var visual=new GameObject("Elemental residue • "+spell.spec.element);
            visual.transform.SetParent(source.transform,false);visual.layer=source.gameObject.layer;
            visual.AddComponent<MeshFilter>().sharedMesh=mesh;
            var renderer=visual.AddComponent<MeshRenderer>();renderer.shadowCastingMode=ShadowCastingMode.Off;renderer.receiveShadows=false;
            renderer.lightProbeUsage=LightProbeUsage.Off;renderer.reflectionProbeUsage=ReflectionProbeUsage.Off;
            // Assign each submesh so multi-material imported stone is covered too.
            var materials=new Material[mesh.subMeshCount];for(int k=0;k<materials.Length;k++)materials[k]=material;renderer.sharedMaterials=materials;
            block.Clear();block.SetMatrix("_Projection",frame*source.transform.localToWorldMatrix);
            block.SetVector("_Facing",source.transform.worldToLocalMatrix.MultiplyVector(normal).normalized);
            block.SetFloat("_Depth",depth);block.SetFloat("_Age",0);block.SetFloat("_Style",style);
            block.SetFloat("_Opacity",Mathf.Clamp01(strength));block.SetColor("_BaseColor",spell.Color);renderer.SetPropertyBlock(block);
            active.Add(new Mark{visual=visual,source=source,mesh=mesh,renderer=renderer,tile=tile,structure=structure,
                revision=tile?tile.SurfaceRevision:structure?structure.SurfaceRevision:0,style=style,localPoint=source.transform.InverseTransformPoint(point),
                life=style==1?10:style==2?8:style==5?9:style==4?8:style==8?3.8f:style==7?4.5f:6.5f,vertices=mesh.vertexCount,draws=mesh.subMeshCount});
            vertices+=mesh.vertexCount;draws+=mesh.subMeshCount;return true;
        }
    }
}
