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
        /// <summary>Match server layoutChunksWithSize default (64) so walls keep RuinBase anchors.</summary>
        public int defaultBudget=64;
        public int towerBudget=96;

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

        public int BudgetFor(StructureView st){
            var kind=st?.spec?.kind??"";
            return kind=="tower"?towerBudget:defaultBudget;
        }
    }
}
