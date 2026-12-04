using System.Collections.Generic;
using BrawlArcano.Core;
using UnityEngine;
namespace BrawlArcano.World {
    /// <summary>Small, explicit local training additions fitted to the canonical floor footprint.
    /// Network JSON remains unchanged; the new piers and ancient tree are real cover.</summary>
    public static class BiomeLayout {
        public static void Add(ArenaSpec spec){
            var pieces=new List<StructureSpec>(spec.structures);
            void Pier(string id,Vector3 position,float height,float radius)=>pieces.Add(new StructureSpec{
                id=id,kind="column",shape="cyl",x=position.x,z=position.z,h=height,r=radius,hp=155});
            if(spec.id=="forest"){
                pieces.Add(new StructureSpec{id="forest_ancient_tree",kind="bigtree",shape="cyl",x=12.0f,z=2.0f,h=21.5f,r=3.55f,hp=360});
                Pier("forest_gate_l",new Vector3(-3.6f,0,-13.8f),5.4f,1.12f);
                Pier("forest_gate_r",new Vector3(3.6f,0,-13.8f),5.4f,1.12f);
                Pier("forest_side_l",new Vector3(-9.3f,0,-15.2f),3.35f,.90f);
                Pier("forest_side_r",new Vector3(9.3f,0,-15.2f),3.75f,.90f);
            }else if(spec.id=="sky"){
                for(int i=0;i<4;i++){
                    float a=i*Mathf.PI*.5f;
                    var v=new Vector3(Mathf.Cos(a),0,Mathf.Sin(a));var t=Vector3.Cross(Vector3.up,v);
                    Pier("sky_gate_"+i+"_l",v*32.1f+t*3.18f,4.8f,.82f);
                    Pier("sky_gate_"+i+"_r",v*32.1f-t*3.18f,4.8f,.82f);
                }
            }
            spec.structures=pieces.ToArray();
        }
    }
}
