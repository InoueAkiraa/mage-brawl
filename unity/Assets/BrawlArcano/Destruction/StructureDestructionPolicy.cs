using System;
using UnityEngine;
using BrawlArcano.World;

namespace BrawlArcano.Destruction {
    /// <summary>
    /// Binding policy for adapting existing StructureView instances into DestructibleBuilding.
    /// Keeps gameplay authority in StructureView while defining which structures get runtime chunks.
    /// </summary>
    [CreateAssetMenu(menuName="Brawl Arcano/Destruction/Structure Binding Policy")]
    public sealed class StructureDestructionPolicy : ScriptableObject {
        [Header("Eligibility")]
        public bool bindTemporary=true;
        public bool bindTrees=true;
        public bool bindCrystals=true;
        [Tooltip("Structure kinds that should never bind (exact match).")]
        public string[] excludeKinds=Array.Empty<string>();

        [Header("Chunking defaults")]
        public float defaultCell=.58f;
        public float towerCell=.48f;
        /// <summary>Fallback when kind is unknown — covers dense kits (≥69). Prefer BudgetFor(kind).</summary>
        public int defaultBudget=96;
        /// <summary>Deprecated scalar; BudgetFor(tower) returns 200 to match server chunkBudgetFor.</summary>
        public int towerBudget=200;

        public bool ShouldBind(StructureView st){
            if(!st||st.spec==null||st.spec.@fixed)return false;
            if(st.temporary&&!bindTemporary)return false;
            var kind=(st.spec.kind??"").Trim();
            if(kind.Length==0)return true;
            if(!bindTrees&&(kind=="tree"||kind=="bigtree"))return false;
            if(!bindCrystals&&kind=="crystal")return false;
            for(int i=0;i<excludeKinds.Length;i++)
                if(string.Equals(kind,excludeKinds[i],StringComparison.OrdinalIgnoreCase))
                    return false;
            return true;
        }

        public float CellFor(StructureView st){
            var kind=st?.spec?.kind??"";
            return kind=="tower"||kind=="column"?towerCell:defaultCell;
        }

        public int BudgetFor(StructureView st)=>BudgetForKind(st?.spec?.kind);

        /// <summary>Parity with server destructionChunks.chunkBudgetFor — full structural ashlar, no 64-clip.</summary>
        public static int BudgetForKind(string kind){
            if(string.IsNullOrEmpty(kind))return 96;
            kind=kind.Trim().ToLowerInvariant();
            var key=RuntimeMeshChunker.PlanKeyFor(kind);
            if(string.IsNullOrEmpty(key))key=kind;
            switch(key){
                case "tower": return 200;
                case "curtain": return 180;
                case "house": return 160;
                case "ruin": return 120;
                case "bridge": return 96;
                case "column":
                case "pillar":
                case "basalt":
                case "icepillar": return 80;
                case "wall":
                case "arcade": return 80;
                case "parapet": return 96;
                case "tree":
                case "bigtree": return 100;
                case "statue": return 80;
                case "obelisk": return 80;
                case "crystal": return 64;
                case "footprint": return 48;
                case "astral_buttress":
                case "glacier_buttress": return 96;
                case "glacier_portal":
                case "sanctuary_portal":
                case "volcano_portal": return 240;
                case "shrine":
                case "reliquary":
                case "sky_winch":
                case "sanctuary_brazier":
                case "boulder": return 96;
                case "gate": return 96;
                case "stairs": return 64;
                case "window": return 64;
                case "door": return 32; // door_05 structural 14
                case "beam": return 48; // beam_17 structural 30
                case "floor": return 96; // floor_27 structural 81
                case "roof": return 48; // roof_19 structural 39
                case "foundation": return 160;
                default: return 96;
            }
        }
    }
}
