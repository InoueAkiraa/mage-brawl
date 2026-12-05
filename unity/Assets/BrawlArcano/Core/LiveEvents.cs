using System;
using System.Collections.Generic;

namespace BrawlArcano.Core {
    // Unity-independent authority: stable IDs and absolute simulation times.
    // Neither graphics quality, wall-clock time nor the global Unity RNG
    // participates in event selection or rule evaluation.
    public enum LiveEventPhase { Idle, Warning, Active, Recovery }

    public sealed class LiveEventSpec {
        public readonly string Id,Arena,Title,WarningText,ActiveText;
        public readonly float Warning,Duration,Recovery,Gravity,Friction;
        public float Total=>Warning+Duration+Recovery;
        public LiveEventSpec(string id,string arena,string title,string warningText,string activeText,
            float warning,float duration,float recovery,float gravity=1,float friction=1){
            Id=id;Arena=arena;Title=title;WarningText=warningText;ActiveText=activeText;
            Warning=warning;Duration=duration;Recovery=recovery;Gravity=gravity;Friction=friction;
        }
    }

    public static class LiveEventCatalog {
        // Only implemented events enter the rotation. Future arenas can extend
        // this data without changing the schedule or the combat protocol.
        static readonly LiveEventSpec[] implemented={
            new LiveEventSpec("sky_tide","sky","MARÉ DE NUVENS","O mar de nuvens está subindo","As bordas continuam navegáveis",3.5f,12f,3.5f),
            new LiveEventSpec("sky_leviathans","sky","CORTEJO DOS LEVIATÃS","Gigantes cruzam o horizonte","Criaturas de nuvem · sem perigo",3.8f,15f,4f),
            new LiveEventSpec("sky_windturn","sky","VIRADA DOS VENTOS","A gravidade vai diminuir","Queda mais lenta · cuidado com os saltos",3.5f,12f,3f,.78f),
            new LiveEventSpec("citadel_alignment","island","ALINHAMENTO DO ARQUIVO CELESTE","O observatório começa a alinhar","Gravidade reduzida · salto mais longo",3.8f,13f,4f,.86f),
            new LiveEventSpec("citadel_parade","island","DESFILE DOS DISTRITOS PERDIDOS","As ilhas distantes retomam sua órbita","Dança da cidade · arena intacta",3.5f,14f,4f),
            new LiveEventSpec("citadel_festival","island","FEIRA DOS RELICÁRIOS IMPOSSÍVEIS","Os cajados vão sofrer uma estranha troca","I · Inspecionar   |   Magia intacta",3.2f,15f,3.4f),
            new LiveEventSpec("glacier_aurora","glacier","AURORA NAS FENDAS","A noite polar vai abrir as cortinas","Aurora glacial · sem perigo",3.8f,14f,4f,1f,1f),
            new LiveEventSpec("glacier_fracture","glacier","A RACHADURA ANTIGA","O gelo responde com uma antiga fissura","Fendas luminosas · piso intacto",3.6f,13f,4f,1f,1f),
            new LiveEventSpec("glacier_giant","glacier","SOPRO DO GIGANTE ADORMECIDO","Algo desperta atrás da geleira","Atrito reduzido · deslizar com cuidado",4f,14f,4f,1f,0.8f),
            new LiveEventSpec("volcano_caldera","volcano","RESPIRAÇÃO DO CALDEIRÃO","A cratera começa a pulsar","Erupção distante · zona jogável intacta",3.8f,14f,4f,1f,1f),
            new LiveEventSpec("volcano_ash","volcano","CINZAS DE OBSIDIANA","Cinzas engolem a luz da cratera","Cinzas e luz vulcânica · perigos visíveis",3.7f,13f,4f,1f,1f),
            new LiveEventSpec("volcano_inversion","volcano","NASCENTE INVERTIDA","Cinzas começam a subir contra o céu","Gravidade reduzida · atenção aos saltos",3.7f,14f,4f,0.84f,1f),
            new LiveEventSpec("forest_bloom","forest","FLORAÇÃO MIRACULOSA","As raízes despertam em ondas","Floração mágica · terreno intacto",3.5f,14f,4f,1f,1f),
            new LiveEventSpec("forest_walking","forest","CAMINHADA DA MATA","Os antigos troncos se levantam","Ancestrais cruzam o horizonte",4f,14f,4f,1f,1f),
            new LiveEventSpec("forest_carnival","forest","CARNAVAL DOS FAMILIARES","Alguma coisa brota nos nossos chapéus","Trajes botânicos · magia intacta",3.3f,15f,3.6f,1f,1f),
            new LiveEventSpec("sanctuary_ghostbells","traps","MARCHA DOS SINOS FANTASMAS","Uma marcha ressoa pelo templo","Sinos espectrais · armadilhas intactas",3.8f,14f,4f,1f,1f),
            new LiveEventSpec("sanctuary_resonance","traps","RESSONÂNCIA DOS OITO ALTARES","O santuário começa a cantar em oito cores","Luzes elementais · regras intactas",3.8f,13f,4f,1f,1f),
            new LiveEventSpec("sanctuary_mirror_moon","traps","LUA ESPELHADA","Do outro lado do céu surge um reflexo","Miragem lunar · nenhuma inversão de controle",4f,14f,4f,1f,1f)
        };
        // Optional map-independent anomalies are a separate pool. The
        // normal rotation keeps its eighteen local events; the opt-in match
        // lottery draws only one wildcard from the entire eligible pool.
        static readonly LiveEventSpec[] globalChaos={
            new LiveEventSpec("chaos_relics","*","CURTO-CIRCUITO DA REALIDADE",
                "Os equipamentos vão mudar; prepare-se","1/2 · Trocar  |  MOUSE · Atacar  |  I · Inspecionar",3.5f,18f,3.5f),
            new LiveEventSpec("chaos_shuffle","*","GRIMÓRIO EMBARALHADO",
                "Os feitiços do grimório vão trocar de ordem","Ordem e seleção trocadas · magias e recargas intactas",3.5f,18f,3.5f),
            new LiveEventSpec("chaos_swap","*","TROCA DE DESTINOS",
                "Posições seguras poderão trocar de dono","Troca de posições seguras · estados preservados",4f,16f,3.5f)
        };
        public static LiveEventSpec Find(string id){
            foreach(var s in implemented)if(s.Id==id)return s;
            foreach(var s in globalChaos)if(s.Id==id)return s;
            return null;
        }
        // Eligibility, not the schedule: all three global anomalies are
        // available to an opt-in review/host on a recognized arena.
        public static LiveEventSpec[] ForArena(string arena,bool chaos=false){
            var result=new List<LiveEventSpec>(chaos?6:3);
            foreach(var s in implemented)if(s.Arena==arena)result.Add(s);
            if(chaos&&result.Count>0)result.AddRange(globalChaos);
            return result.ToArray();
        }
    }

    public readonly struct LiveEventFrame {
        public readonly LiveEventSpec Spec;
        public readonly LiveEventPhase Phase;
        public readonly float Start,Elapsed,Progress,SecondsLeft,Intensity,RuleWeight;
        public readonly uint Seed;
        public bool IsActive=>Spec!=null;
        public float Gravity=>Spec==null?1:1+(Spec.Gravity-1)*RuleWeight;
        public float Friction=>Spec==null?1:1+(Spec.Friction-1)*RuleWeight;
        internal LiveEventFrame(LiveEventSpec spec,float start,float now,uint seed){
            Spec=spec;Start=start;Seed=seed;Elapsed=Math.Max(0,now-start);
            if(Elapsed<spec.Warning){
                Phase=LiveEventPhase.Warning;Progress=Clamp(Elapsed/spec.Warning);
                SecondsLeft=spec.Warning-Elapsed;Intensity=.25f*Smooth(Progress);RuleWeight=0;
            }else if(Elapsed<spec.Warning+spec.Duration){
                Phase=LiveEventPhase.Active;float t=Elapsed-spec.Warning;
                Progress=Clamp(t/spec.Duration);SecondsLeft=spec.Duration-t;
                Intensity=.25f+.75f*Smooth(t/.9f);RuleWeight=Smooth(t/.65f);
            }else{
                Phase=LiveEventPhase.Recovery;
                Progress=Clamp((Elapsed-spec.Warning-spec.Duration)/spec.Recovery);
                SecondsLeft=Math.Max(0,spec.Total-Elapsed);
                Intensity=RuleWeight=1-Smooth(Progress);
            }
        }
        public float WholeProgress=>Spec==null?0:Clamp(Elapsed/Spec.Total);
        static float Clamp(float v)=>Math.Max(0,Math.Min(1,v));
        static float Smooth(float v){v=Clamp(v);return v*v*(3-2*v);}
    }

    public sealed class LiveEventSchedule {
        readonly LiveEventSpec[] order;
        readonly string arena;
        readonly bool chaos;
        uint rng;
        int index;
        float start,next;
        uint eventSeed;
        bool hadBlock;
        LiveEventSpec active;
        public float NextTime=>next;
        public int EventsStarted{get;private set;}
        public LiveEventSchedule(string arena,int seed,float now=0,bool chaos=false){
            this.arena=arena;
            var eligible=LiveEventCatalog.ForArena(arena,chaos);
            int firstGlobal=Array.FindIndex(eligible,s=>s.Arena=="*");
            this.chaos=firstGlobal>=0;
            rng=unchecked((uint)seed)^0x9e3779b9u;if(rng==0)rng=1;
            // Exactly one global selection before shuffling with the local
            // events. Normal mode consumes no extra RNG value.
            if(this.chaos){
                order=new LiveEventSpec[firstGlobal+1];
                Array.Copy(eligible,order,firstGlobal);
                order[firstGlobal]=eligible[firstGlobal+(int)(Next()%(uint)(eligible.Length-firstGlobal))];
            }else order=eligible;
            for(int i=order.Length-1;i>0;i--){int j=(int)(Next()%(uint)(i+1));var t=order[i];order[i]=order[j];order[j]=t;}
            next=now+30+(Next()%11);
        }
        uint Next(){unchecked{rng^=rng<<13;rng^=rng>>17;rng^=rng<<5;return rng;}}
        public LiveEventFrame Current(float now)=>active==null||now>=start+active.Total?default:new LiveEventFrame(active,start,now,eventSeed);
        void Begin(LiveEventSpec spec,float now){
            active=spec;start=now;eventSeed=Next();EventsStarted++;
        }
        // Explicit review/host trigger uses identical validation and phases;
        // it never changes the automatic queue. Runtime only exposes this to
        // review mode, not a player input binding.
        public bool TryStart(string id,float now,float remaining,bool blocked){
            var spec=LiveEventCatalog.Find(id);
            if(active!=null||blocked||spec==null||
                (spec.Arena=="*"? !chaos : spec.Arena!=arena)||remaining<spec.Total+2)return false;
            Begin(spec,now);return true;
        }
        public LiveEventFrame Tick(float now,float remaining,bool blocked,bool automatic){
            if(blocked){
                if(active!=null)Interrupt(now);
                hadBlock=true;return default;
            }
            if(hadBlock){next=Math.Max(next,now+8);hadBlock=false;}
            if(active!=null&&now>=start+active.Total){
                active=null;next=Math.Max(next,now+27+Next()%7);
            }
            if(active==null&&automatic&&index<order.Length&&now>=next){
                var spec=order[index];
                if(remaining>=spec.Total+2){index++;Begin(spec,now);}
            }
            return Current(now);
        }
        // Consumes the interrupted automatic selection, so a ritual cannot
        // keep forcing the same event. No event overlaps a ritual warning.
        public void Interrupt(float now){
            if(active!=null){active=null;next=Math.Max(next,now+27+Next()%7);}
        }
    }
}
