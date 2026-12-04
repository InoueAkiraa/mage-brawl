using System;
using System.Collections.Generic;

namespace BrawlArcano.Core
{
    // Serialized field names deliberately mirror the canonical shared JSON.
    // This assembly owns no Unity references and can be verified without the editor.
    [Serializable] public sealed class PlayerSpec {
        public float maxHp, maxMana, manaRegen, moveSpeed, jumpVelocity, dashSpeed,
            dashTime, dashCooldown, respawnTime, hitRadius, hitHeight;
    }
    [Serializable] public sealed class CombatSpec {
        public float castRecovery, controlImmunity, knockWindow, knockRepeatMultiplier, wetTime,
            wetThunderBonus, wetFreezeTime, wetBurnMultiplier, ultWarning;
        public int ultimateKills;
    }
    [Serializable] public sealed class BurstSpec { public float radius, knock, lift; }
    [Serializable] public sealed class BurnSpec { public float dps, time; }
    [Serializable] public sealed class SlowSpec { public float mult, time; }
    [Serializable] public sealed class ShieldSpec { public float mult, time; }
    [Serializable] public sealed class MultiSpec { public int count; public float spread; }
    [Serializable] public sealed class WallSpec { public float width, depth, height, hp, time; }
    [Serializable] public sealed class LeapSpec { public float forward, up; }
    [Serializable] public sealed class ZoneSpec {
        public float radius, time, pull, dps, structureDps, slow;
        public bool wet;
    }
    [Serializable] public sealed class SpellSpec {
        public string id, element, name, color, type, desc, role, counter;
        public float cost, cooldown, speed, gravity, radius, range, damage, knock, lift, aoe, aoeDamage,
            stun, heal, structure, vfxScale;
        public bool pierce;
        public BurnSpec burn;
        public SlowSpec slow;
        public ShieldSpec shield;
        public MultiSpec multi;
        public WallSpec wall;
        public LeapSpec leap;
        public ZoneSpec zone;
    }
    [Serializable] public sealed class UltimateSpec {
        public string id, name, subtitle, color, element, desc, counter;
        public float duration, gravityMult, frictionMult;
    }
    [Serializable] public sealed class PresetSpec {
        public string id, name, tip, ultimate;
        public string[] spells;
    }
    [Serializable] public sealed class SpellBook {
        public PlayerSpec player;
        public SpellSpec[] spells;
        public BurstSpec crystalBurst;
        public float structureRespawn;
        public CombatSpec combat;
        public UltimateSpec[] ultimates;
        public PresetSpec[] presets;
    }
    [Serializable] public sealed class PointSpec { public float x, y, z; }
    [Serializable] public sealed class MoveSpec { public float x, z, period, phase; }
    [Serializable] public class FloorSpec {
        public string shape;
        public float x, y, z, r, w, d, ry;
        public MoveSpec move;
    }
    [Serializable] public sealed class StructureSpec {
        public string id, kind, shape, spell;
        public float x, y, z, r, w, d, ry, h, hp;
        public bool @fixed;
    }
    [Serializable] public sealed class HazardSpec { public string kind; public float x, z, r, dps, burn; }
    [Serializable] public sealed class TrapSpec { public string id, spell, mode; public float every, range, power; }
    [Serializable] public sealed class ThemeSpec {
        public string skyTop, skyHorizon, groundHorizon, groundBottom, fog, sun, rim, stoneA, stoneB,
            rune, rock, skyRock, skyRockTop, below, fx;
        public float fogDensity, sunEnergy, ambient, belowY;
    }
    [Serializable] public sealed class ArenaSpec {
        public string id, name, desc;
        public int order;
        public float radius, killY, friction;
        public FloorSpec[] floors;
        public StructureSpec[] structures;
        public PointSpec[] spawns;
        public HazardSpec[] hazards;
        public TrapSpec[] traps;
        public ThemeSpec theme;
    }
    public static class GameData
    {
        public static readonly string[] Elements = { "fire","water","thunder","rock","ice","gravity","wind","light" };
        public static bool Finite(float v) => !float.IsNaN(v) && !float.IsInfinity(v);
        public static SpellSpec Spell(SpellBook book, string id)
        {
            foreach (var s in book.spells) if (s.id == id) return s;
            throw new ArgumentException("Unknown spell: " + id);
        }
        public static string[] ResolveLoadout(SpellBook book, IEnumerable<string> requested)
        {
            var picks = new Dictionary<string, string>(StringComparer.Ordinal);
            if (requested != null)
                foreach (var id in requested)
                    foreach (var s in book.spells)
                        if (s.id == id && !picks.ContainsKey(s.element)) picks.Add(s.element, s.id);
            var result = new string[Elements.Length];
            for (int i = 0; i < Elements.Length; i++)
                result[i] = picks.TryGetValue(Elements[i], out var p) ? p : Elements[i];
            return result;
        }
        public static void Validate(SpellBook book)
        {
            if (book?.player == null || book.combat == null || book.crystalBurst == null || book.spells == null || book.player.maxHp <= 0 || book.player.maxMana <= 0)
                throw new ArgumentException("Incomplete spell book");
            if (book.spells.Length != 24 || book.ultimates?.Length != 3 || book.presets?.Length != 3)
                throw new ArgumentException("Expected 24 spells, 3 rituals and 3 presets");
            var ids = new HashSet<string>(StringComparer.Ordinal);
            var counts = new Dictionary<string,int>();
            foreach (var s in book.spells) {
                if (s == null || string.IsNullOrEmpty(s.id) || !ids.Add(s.id)
                    || Array.IndexOf(Elements,s.element)<0 || !Finite(s.cost) || s.cost < 0 || s.cooldown <= 0)
                    throw new ArgumentException("Malformed spell: " + s?.id);
                if (Array.IndexOf(new[]{"projectile","lob","nova","wall","leap","self"},s.type)<0)
                    throw new ArgumentException("Unknown type: "+s.type);
                counts.TryGetValue(s.element, out var n); counts[s.element]=n+1;
                if (s.type=="wall" && (s.wall==null || s.wall.hp<=0 || s.wall.width<=0)) throw new ArgumentException("Invalid wall");
            }
            foreach (var e in Elements) if (!counts.TryGetValue(e,out var n) || n!=3 || !ids.Contains(e)) throw new ArgumentException("Invalid family: "+e);
            foreach (var p in book.presets) {
                if (p.spells?.Length != Elements.Length) throw new ArgumentException("Invalid preset: "+p.id);
                var canonical = ResolveLoadout(book,p.spells);
                for(int i=0;i<canonical.Length;i++) if (canonical[i]!=p.spells[i]) throw new ArgumentException("Invalid preset order/family: "+p.id);
                if (!Array.Exists(book.ultimates,u=>u.id==p.ultimate)) throw new ArgumentException("Invalid ritual");
            }
        }
        public static void Validate(ArenaSpec arena)
        {
            if (arena?.floors == null || arena.floors.Length == 0 || arena.spawns == null || arena.spawns.Length < 4 || arena.structures == null || arena.killY>=0)
                throw new ArgumentException("Invalid arena: "+arena?.id);
            var ids=new HashSet<string>();
            foreach (var s in arena.structures) {
                if (!ids.Add(s.id) || s.h<=0 || s.hp<=0 || (s.shape=="cyl"?s.r<=0:s.shape!="box"||s.w<=0||s.d<=0))
                    throw new ArgumentException("Invalid structure: "+s.id);
            }
            foreach (var p in arena.spawns)
                if (!ArenaMath.TryFloor(arena,p.x,p.z,0,out _)) throw new ArgumentException("Spawn off floor: "+arena.id);
        }
    }
}
