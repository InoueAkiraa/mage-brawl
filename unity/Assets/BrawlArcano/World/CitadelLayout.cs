using System.Collections.Generic;
using BrawlArcano.Core;
using UnityEngine;
namespace BrawlArcano.World {
    /// <summary>Local Unity expansion of the existing map. Keep the canon JSON as the parity baseline.
    /// The monumental rim is out of the spawn lanes; all 12 new pieces are real breakable cover.</summary>
    public static class CitadelLayout {
        public static void AddObservatoryWings(ArenaSpec spec){
            if(spec.id!="island")return;
            var pieces=new List<StructureSpec>(spec.structures);
            for(int direction=0;direction<4;direction++){
                for(int wing=-1;wing<=1;wing++){
                    float a=direction*Mathf.PI*.5f+wing*.255f;
                    float r=29.4f;
                    bool gate=wing==0;
                    pieces.Add(new StructureSpec{
                        id=$"observatory_{direction}_{wing+1}",kind=gate?"observatory_gate":"wing_wall",shape="box",
                        x=Mathf.Sin(a)*r,z=Mathf.Cos(a)*r,ry=a,
                        w=gate?6.6f:6.45f,d=gate?2.0f:1.45f,h=gate?5.5f:2.75f,hp=gate?220:125
                    });
                }
            }
            // Local Unity-only centre: four engaged, destructible buttresses
            // enlarge the observatory silhouette. These stay on the already
            // reinforced pedestal, preserve every canonical cover/spawn and
            // leave a continuous outer circuit and four radial approaches.
            for(int direction=0;direction<4;direction++){
                float a=direction*Mathf.PI*.5f,r=4.29f;
                pieces.Add(new StructureSpec{
                    id=$"citadel_buttress_{direction}",kind="astral_buttress",shape="box",
                    x=Mathf.Sin(a)*r,z=Mathf.Cos(a)*r,ry=a,w=2.62f,d=2.04f,h=7.05f,hp=185
                });
            }
            spec.structures=pieces.ToArray();
        }
    }
}
