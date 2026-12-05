using System;
using System.Collections.Generic;
using BrawlArcano.Art;
using BrawlArcano.Core;
using UnityEngine;

namespace BrawlArcano.World {
    /// <summary>One physically independent sector of the original Citadel. Render stages
    /// expose the masonry foundation before the entire sector loses its collision.</summary>
    public sealed class TerrainTile : MonoBehaviour {
        public MeshFilter surface;
        public MeshCollider collision;
        public Mesh[] stages;
        public TerrainShadowBatch shadowBatch;
        [NonSerialized] public bool UseShadowBatch=true;
        [NonSerialized] public bool ReleaseVisualCpuCopy;
        public Vector2 min,max;
        public Vector2[] boundary;
        public float radius;
        public bool reinforced,localCoordinates;
        public int visualSlabCount; // visual paving cells (forest can be soil), never authoritative sector count
        public Vector2 WorldCenter{get {var c=(min+max)*.5f;if(!localCoordinates)return c;var p=transform.TransformPoint(new Vector3(c.x,0,c.y));return new Vector2(p.x,p.z);}}
        public float Hp{get;private set;}=160;
        public float DownAt{get;private set;}
        public int DamageStage{get;private set;}
        public int SurfaceRevision{get;private set;}
        public bool Alive=>Hp>0;
        public const float MaxHp=160;
        static float EdgeDistance(Vector2 p,Vector2 a,Vector2 b){
            var d=b-a;return Vector2.Distance(p,a+d*Mathf.Clamp01(Vector2.Dot(p-a,d)/Mathf.Max(.00001f,d.sqrMagnitude)));
        }
        Vector2 Local(float x,float z){if(!localCoordinates)return new Vector2(x,z);var p=transform.InverseTransformPoint(new Vector3(x,transform.position.y,z));return new Vector2(p.x,p.z);}
        public bool Contains(float x,float z){var p=Local(x,z);return ContainsLocal(p.x,p.y);}
        bool ContainsLocal(float x,float z){
            if(x<min.x-.002f||x>max.x+.002f||z<min.y-.002f||z>max.y+.002f)return false;
            bool inside=false;var p=new Vector2(x,z);
            for(int i=0,j=boundary.Length-1;i<boundary.Length;j=i++){
                var a=boundary[j];var b=boundary[i];
                if(EdgeDistance(p,a,b)<.002f)return true;
                if((a.y>z)!=(b.y>z)&&x<(b.x-a.x)*(z-a.y)/(b.y-a.y)+a.x)inside=!inside;
            }
            return inside;
        }
        public float Distance(float x,float z){
            var p=Local(x,z);if(ContainsLocal(p.x,p.y))return 0;
            float best=float.MaxValue;
            for(int i=0;i<boundary.Length;i++)best=Mathf.Min(best,EdgeDistance(p,boundary[i],boundary[(i+1)%boundary.Length]));
            return best;
        }
        public bool TryHeight(float x,float z,out float y){
            y=0;
            if(!Alive||!Contains(x,z))return false;
            if(!collision.Raycast(new Ray(new Vector3(x,20,z),Vector3.down),out var hit,40))return false;
            y=hit.point.y;return true;
        }
        public bool Damage(float amount,float now){
            if(reinforced||!Alive||amount<=0)return false;
            int previous=DamageStage;Hp=Mathf.Max(0,Hp-amount);
            DamageStage=Hp<=0?3:Hp<MaxHp*.34f?2:Hp<MaxHp*.72f?1:0;
            if(DamageStage==3){DownAt=now;collision.enabled=false;surface.gameObject.SetActive(false);if(shadowBatch)shadowBatch.Present(3,UseShadowBatch,ReleaseVisualCpuCopy);}
            else PresentVisualStage(DamageStage);
            if(previous!=DamageStage)SurfaceRevision++;
            return previous!=DamageStage;
        }
        void PresentVisualStage(int stage){
            var mesh=stages[stage];surface.sharedMesh=mesh;
            // Render-only generated stage meshes, never collision meshes.
            // Residue rendering uses mesh metadata, not CPU vertex arrays.
            if(ReleaseVisualCpuCopy&&mesh!=collision.sharedMesh&&mesh.isReadable)mesh.UploadMeshData(true);
            if(shadowBatch)shadowBatch.Present(stage,UseShadowBatch,ReleaseVisualCpuCopy);
        }
        public void Restore(){SurfaceRevision++;Hp=MaxHp;DamageStage=0;PresentVisualStage(0);surface.gameObject.SetActive(true);collision.enabled=true;}
    }

}
