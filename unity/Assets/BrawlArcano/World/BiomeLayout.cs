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
                // A second old tree frames the court from the opposite side.
                // Its real cover footprint stays clear of the canonical trees.
                pieces.Add(new StructureSpec{id="forest_ancient_tree_r",kind="bigtree",shape="cyl",x=-15.0f,z=2.0f,h=18.6f,r=2.75f,ry=Mathf.PI,hp=300});
                Pier("forest_gate_l",new Vector3(-3.6f,0,-13.8f),7.2f,1.18f);
                Pier("forest_gate_r",new Vector3(3.6f,0,-13.8f),7.2f,1.18f);
                Pier("forest_side_l",new Vector3(-9.3f,0,-15.2f),5.4f,1.04f);
                Pier("forest_side_r",new Vector3(8.7f,0,-12.0f),5.4f,1.04f);
                Pier("forest_outer_l",new Vector3(-14.4f,0,-13.8f),5.5f,1.04f);
                Pier("forest_outer_r",new Vector3(14.5f,0,-11.9f),5.5f,1.04f);
                // Two real, fragile crystal pedestals frame the ritual circle.
                // They use the existing crystal hit/burst/respawn behavior.
                for(int side=-1;side<=1;side+=2)pieces.Add(new StructureSpec{
                    id=side<0?"forest_ward_l":"forest_ward_r",kind="crystal",shape="cyl",x=side*6.9f,z=-4.0f,h=2.6f,r=.8f,hp=40
                });
            }else if(spec.id=="sky"){
                for(int i=0;i<4;i++){
                    float a=i*Mathf.PI*.5f;
                    var v=new Vector3(Mathf.Cos(a),0,Mathf.Sin(a));var t=Vector3.Cross(Vector3.up,v);
                    Pier("sky_gate_"+i+"_l",v*32.1f+t*3.18f,6.2f,.92f);
                    Pier("sky_gate_"+i+"_r",v*32.1f-t*3.18f,6.2f,.92f);
                    var w=v*26.6f+t*3.64f;
                    pieces.Add(new StructureSpec{id="sky_winch_"+i,kind="sky_winch",shape="cyl",
                        x=w.x,z=w.z,r=.82f,h=1.95f,hp=95,ry=-a+Mathf.PI*.5f});
                }
            }
            void Portal(string id,string kind,float x,float z,float w,float d,float height,float yaw)=>pieces.Add(new StructureSpec{
                id=id,kind=kind,shape="box",x=x,z=z,w=w,d=d,h=height,ry=yaw,hp=360});
            if(spec.id=="glacier"){
                Portal("glacier_sanctuary","glacier_portal",-7.1f,0,5.3f,1.65f,7.25f,Mathf.PI*.5f);
                // Two local buttresses widen the sealed temple without
                // modifying the ten canonical floes or three narrow bridges.
                for(int side=-1;side<=1;side+=2)pieces.Add(new StructureSpec{
                    id=side<0?"glacier_buttress_n":"glacier_buttress_s",kind="glacier_buttress",shape="box",
                    x=-7.13f,z=side*3.52f,w=1.66f,d=1.82f,h=5.2f,ry=Mathf.PI*.5f,hp=165
                });
            }else if(spec.id=="volcano"){
                Portal("volcano_sanctuary","volcano_portal",0,-20.8f,9.9f,2.55f,12.3f,0);
                Pier("volcano_wing_l",new Vector3(-6.2f,0,-20.2f),6.4f,1.16f);
                Pier("volcano_wing_r",new Vector3(6.2f,0,-20.2f),6.4f,1.16f);
                // Two outer local piers anchor the open temple colonnade.
                // Same canonical floor, spawn and nine lava pools.
                Pier("volcano_arch_l",new Vector3(-13.0f,0,-17.8f),6.5f,1.15f);
                Pier("volcano_arch_r",new Vector3(13.0f,0,-17.8f),6.5f,1.15f);
            }else if(spec.id=="traps"){
                Portal("traps_sanctuary","sanctuary_portal",0,-25.2f,10.5f,2.35f,12.8f,0);
                Pier("traps_wing_l",new Vector3(-6.6f,0,-24.1f),7.65f,1.24f);
                Pier("traps_wing_r",new Vector3(6.6f,0,-24.1f),7.65f,1.24f);
                Pier("traps_outer_l",new Vector3(-13.0f,0,-22.0f),7.15f,1.13f);
                Pier("traps_outer_r",new Vector3(13.0f,0,-22.0f),7.15f,1.13f);
                for(int i=0;i<4;i++){
                    float x=i%2==0?-4.8f:4.8f,z=i<2?-10.8f:10.8f;
                    pieces.Add(new StructureSpec{id="traps_brazier_"+i,kind="sanctuary_brazier",shape="cyl",x=x,z=z,r=.72f,h=1.38f,hp=90});
                }
            }
            spec.structures=pieces.ToArray();
        }
    }
}
