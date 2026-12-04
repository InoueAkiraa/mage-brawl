using System;
using BrawlArcano.Core;
using UnityEngine;
namespace BrawlArcano.Data {
    [CreateAssetMenu(menuName="Brawl Arcano/Catálogo")]
    public sealed class GameCatalog : ScriptableObject {
        public PlayerSpec player;
        public CombatSpec combat;
        public BurstSpec crystalBurst;
        public float structureRespawn;
        public SpellAsset[] spells;
        public ArenaAsset[] arenas;
        public UltimateSpec[] ultimates;
        public PresetSpec[] presets;
        public SpellAsset Spell(string id)=>Array.Find(spells,x=>x.spec.id==id);
        public ArenaAsset Arena(string id)=>Array.Find(arenas,x=>x.spec.id==id);
        public UltimateSpec Ritual(string id)=>Array.Find(ultimates,x=>x.id==id);
        public SpellBook Book {
            get { var specs=new SpellSpec[spells.Length];for(int i=0;i<specs.Length;i++)specs[i]=spells[i].spec;
            return new SpellBook{player=player,combat=combat,crystalBurst=crystalBurst,structureRespawn=structureRespawn,spells=specs,ultimates=ultimates,presets=presets}; }
        }
    }
}
