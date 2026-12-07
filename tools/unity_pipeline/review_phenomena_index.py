#!/usr/bin/env python3
"""Assemble an auditable index from the native event and ritual reports.

No image generation or performance extrapolation: metrics come from each
report's paired before/active native samples. Older checkpoints keep their
own resolution/sample count, instead of being mixed into a single benchmark.
"""
import argparse,json,re
from pathlib import Path
from review_citadel_districts import ROOT,read
from review_live_events import EVENTS,TIERS,tests
from review_rituals import RITUALS

NAMES={"island":"Cidadela","sky":"Ruínas Celestes","glacier":"Geleira","volcano":"Vulcão","forest":"Floresta","traps":"Santuário"}
MAPS=("sky","island","glacier","volcano","forest","traps")

def counter(row,phase,name):
    matches=[v for v in row[phase]["counters"] if v["name"]==name and v["samples"]>0]
    if len(matches)!=1:raise ValueError(f'Missing native counter: {row["mode"]}/{row["quality"]} {phase}/{name}')
    return matches[0]["median"]

def fmt_metric(row):
    return (f'{row["baselineMs"]:.1f} → {row["medianMs"]:.1f} ms<br>'
            f'{int(counter(row,"beforePerformance","Draw Calls Count"))} → {int(counter(row,"performance","Draw Calls Count"))} draws<br>'
            f'{counter(row,"beforePerformance","Total Used Memory")/1048576:.1f} → {counter(row,"performance","Total Used Memory")/1048576:.1f} MiB')

def capture_count(row):
    files={p["screenshot"] for p in row["phases"] if p["screenshot"]}
    files.update(p["screenshot"] for p in row.get("artifactScreenshots",[]) if p["screenshot"])
    if row.get("inspectionScreenshot"):files.add(row["inspectionScreenshot"])
    return len(files)

def validate_row(row):
    if not row["restored"] or row["renderer"]=="Null" or row["collidersBefore"]!=row["collidersAfter"]:
        raise ValueError("Invalid native lifecycle: "+row["mode"])
    for phase in ("beforePerformance","performance"):
        for name in ("Draw Calls Count","Triangles Count","Total Used Memory"):
            counter(row,phase,name)

def find(rows,kind,id,tier,mode=None):
    items=[r for r in rows if r[kind]==id and r["quality"]==tier and (mode is None or r["mode"]==mode)]
    if len(items)!=1:raise ValueError(f"Expected one native result for {id}/{tier}/{mode}, found {len(items)}")
    validate_row(items[0]);return items[0]

def main():
    p=argparse.ArgumentParser(description=__doc__)
    p.add_argument("--metadata",type=Path,default=ROOT/"art-review/art-next/phenomena-v3")
    p.add_argument("--out",type=Path,default=ROOT/"docs/unity")
    a=p.parse_args()
    w=a.metadata;out=a.out
    reports={k:read(out/f"live-{k}-report.json") for k in MAPS}
    festival=read(out/"festival-v2-report.json");ritual=read(out/"ritual-island-report.json")
    build=read(w/"build.json");before=read(ROOT/"art-review/art-next/live-citadel/build.json")
    final_tests={k:tests(w/(k+".xml")) for k in ("editmode","playmode")}
    core=int(re.search(r'CORE TEST PASS: (\d+) assertions',(w/"coretest.log").read_text()).group(1))
    syntax_path=w/"syntax-polished.log"
    if not syntax_path.is_file():syntax_path=w/"syntax.log"
    syntax_text=syntax_path.read_text()
    syntax=int(re.search(r'ROS(LYN)?[^\n]*?([0-9]+) files',syntax_text,re.I).group(2)) if re.search(r'ROS(LYN)?[^\n]*?([0-9]+) files',syntax_text,re.I) else None
    current_geom={x["id"]:x for x in read(w/"inspection.json")["byArena"]}
    for key,r in {**reports,"ritual":ritual}.items():
        if not r["native"] or not r["sameArenaGeometry"]:raise ValueError("Missing native geometry proof "+key)
        if {x["id"]:x["terrainFingerprint"] for x in r["geometry"]}!={x:xr["terrainFingerprint"] for x,xr in current_geom.items()}:
            raise ValueError("Physical fingerprint mismatch "+key)
        if key not in ("island","sky"):
            if r["buildAfter"]["bytes"]!=build["bytes"] or r["tests"]!=final_tests:
                raise ValueError("Stale report "+key)
    if festival["tests"]!=final_tests:raise ValueError("Stale festival tests")
    current_rows=[r for arena in MAPS[2:] for r in reports[arena]["reviews"]]+festival["reviews"]+ritual["reviews"]
    if len(current_rows)!=49:raise ValueError(f"Expected 49 final cases, got {len(current_rows)}")
    for r in current_rows:
        validate_row(r)
        if (r["width"],r["height"],r["frames"])!=(960,540,8):raise ValueError("Unexpected final sample format")
    matrix=read(w/"matrix-high-medium-potato.json")
    actual={(r["arena"],r["mode"],r["quality"]) for r in current_rows}
    if len(actual)!=49 or set(map(tuple,matrix["passed"]))!=actual or matrix["failed"]:raise ValueError("Incomplete final native matrix")
    fingerprint=(w/"native-fingerprint.txt").read_text().strip()
    if fingerprint!=matrix["nativeFingerprint"]:raise ValueError("Invalid final native fingerprint")
    legacy_path=out/"previous-events-current-report.json"
    legacy=read(legacy_path) if legacy_path.is_file() else None
    legacy_extra=0
    if legacy:
        if legacy["nativeFingerprint"]!=fingerprint or legacy["buildBytes"]!=build["bytes"] or legacy["tests"]!=final_tests or len(legacy["reviews"])!=15:
            raise ValueError("Stale previous-events report")
        for r in legacy["reviews"]:
            validate_row(r)
            if (r["width"],r["height"],r["frames"])!=(960,540,8):raise ValueError("Unexpected previous-events sample")
        legacy_extra=15
    rows=[]
    for arena in MAPS:
        for mode,event,label in EVENTS[arena]:
            if event=="citadel_festival":
                source="festival-v2-report.json";data=festival["reviews"]
                mode="citadel-event-festival"
            elif legacy and arena in ("sky","island"):
                source="previous-events-current-report.json";data=legacy["reviews"]
            else:
                source=f"live-{arena}-report.json";data=reports[arena]["reviews"]
            selected=[find(data,"eventId",event,t,mode) for t in TIERS]
            rows.append((arena,label,source,selected))
    if len(rows)!=18:raise ValueError("Expected 18 event signatures")
    historical=[r for _,_,source,rr in rows if source in ("live-sky-report.json","live-island-report.json") for r in rr]
    if len(historical)!=(0 if legacy else 15) or any((r["width"],r["height"],r["frames"])!=(1280,720,30) for r in historical):
        raise ValueError("Expected 15 historical event/profile cases")
    device_names=sorted({r["device"] for r in current_rows+historical+(legacy["reviews"] if legacy else [])})
    lines=["# Validação nativa — fenômenos, artefatos e ults","",
           "Índice gerado dos relatórios JSON nativos, não de imagens de conceito. O catálogo Unity contém **18 eventos ao vivo, três por arena**. A matriz principal contém **49 revisões**: 36 das quatro novas arenas, três da família moderna da Feira, uma da clássica e nove das ults na Cidadela. "+("Os cinco eventos de checkpoints anteriores foram recapturados nos três perfis, no mesmo build, acrescentando 15 casos. " if legacy else "Outros 15 pares evento/perfil foram comprovados nos checkpoints anteriores de Ruínas Celestes/Cidadela. ")+"São **54 pares evento/perfil distintos**, sem contar a família clássica adicional, e nove revisões de ritual.","",
           f"- Executável Linux release LZ4HC: **{build['bytes']:,} bytes** (+{build['bytes']-before['bytes']:,} desde a Cidadela).",
           f"- Testes Unity: **{sum(x['passed'] for x in final_tests.values())} aprovados** ({final_tests['editmode']['passed']} EditMode + {final_tests['playmode']['passed']} PlayMode); {core} asserções Core"+(f"; {syntax} scripts verificados." if syntax is not None else "."),
           f"- Matriz principal: {sum(capture_count(r) for r in current_rows)} PNGs únicos de fases/inspeções, capturados do player; 49/49 casos, SHA-256 do executável/dados/assemblies: `{fingerprint}`.",
           "- Seis fingerprints de terreno iguais aos checkpoints anteriores. Estado físico e dano real não são restaurados indevidamente; variações temporárias são descartadas.",
           "- Dispositivo: "+", ".join(device_names)+". **llvmpipe é renderização por software, não o desempenho de uma placa de vídeo física.**",
           "- 960×540, oito frames antes/oito durante o clímax na matriz atual. "+("Todos os pares abaixo foram medidos no mesmo build; os relatórios históricos de 1280×720/30 frames permanecem separados. " if legacy else "Ruínas Celestes e dois eventos da Cidadela foram medidos antes, em 1280×720, 30 frames por janela. ")+"Comparações são pareadas dentro do mesmo caso; amostras curtas não são benchmark de FPS sustentado.",
           "",
           "Cada célula indica **mediana do tempo de frame** (antes → ativo), **mediana de draw calls** e **memória Unity usada** (MiB; não VRAM física). Os relatórios guardam também contadores de triângulos, SetPass, memória reservada e render textures.","",
           "## Eventos — orçamento e medições reais","",
           "| Arena / evento | Alto | Médio | Batata |",
           "|---|---:|---:|---:|"]
    result=[]
    for arena,label,source,selected in rows:
        label=f"{NAMES[arena]} · {label}"
        prefix="† " if source in ("live-sky-report.json","live-island-report.json") else ""
        lines.append("| "+prefix+f"[{label}]({source}) | "+" | ".join(map(fmt_metric,selected))+" |")
        result.append({"arena":arena,"label":label,"source":source,"reviews":[
            {"quality":r["quality"],"mode":r["mode"],"frames":r["frames"],"resolution":[r["width"],r["height"]],"beforeMs":r["baselineMs"],"activeMs":r["medianMs"],
             "beforeDrawCalls":counter(r,"beforePerformance","Draw Calls Count"),"activeDrawCalls":counter(r,"performance","Draw Calls Count"),
             "beforeUsedBytes":counter(r,"beforePerformance","Total Used Memory"),"activeUsedBytes":counter(r,"performance","Total Used Memory")} for r in selected]})
    lines += ["",("[Recapturas das Ruínas Celestes e Cidadela](media/previous-events-current-profiles.webp), no mesmo player desta matriz." if legacy else "† checkpoint anterior, resolução/amostra diferentes; não comparar diretamente o tempo entre esses pares e a matriz atual."),"","## Ults — Cidadela","",
              "| Ritual | Alto | Médio | Batata |","|---|---:|---:|---:|"]
    for id,label in RITUALS:
        selected=[find(ritual["reviews"],"ritualId",id,t) for t in TIERS]
        if not all(r["confirmedImpacts"]==r["initialMarks"] and r["sourcePreserved"] and r["damagePreserved"] for r in selected):
            raise ValueError("Ritual authority review mismatch")
        lines.append("| "+f"[{label}](ritual-island-report.json) | "+" | ".join(map(fmt_metric,selected))+" |")
    classic=find(festival["reviews"],"eventId","citadel_festival","high","citadel-event-festival-classic")
    world_path=out/"ritual-world-report.json"
    world_extra=0
    if world_path.is_file():
        world=read(world_path)
        if world["nativeFingerprint"]!=fingerprint or world["buildBytes"]!=build["bytes"] or world["tests"]!=final_tests:
            raise ValueError("Stale cross-arena ultimate report")
        if len(world["reviews"])!=18 or {(r["arena"],r["ritualId"]) for r in world["reviews"]}!={(a,i) for a in MAPS for i,_ in RITUALS}:
            raise ValueError("Incomplete cross-arena ultimate report")
        for r in world["reviews"]:
            validate_row(r)
            if r["quality"]!="high" or not all(r[k] for k in ("sourcePreserved","damagePreserved")) or r["confirmedImpacts"]!=r["initialMarks"]:
                raise ValueError("Invalid high ultimate report")
        world_extra=sum(1 for r in world["reviews"] if r["arena"]!="island")
        lines += ["","**Extensão nativa:** as três ults também foram revisadas em Alto nas outras cinco arenas, "+str(world_extra)+" casos adicionais, no mesmo build. [Clímax por arena](media/ritual-world-active.webp) · [Céu e horizonte](media/ritual-world-wide.webp) · [Impactos autoritativos](media/ritual-world-impact.webp) · [Relatório completo](ritual-world-report.json). A Cidadela mantém os três perfis.",""]
    lines += ["",f"**Total de revisões no mesmo build:** {49+legacy_extra+world_extra} casos, incluindo as famílias da Feira e ults.","","A família clássica também foi recapturada em Alto na seed 400: "+fmt_metric(classic).replace("<br>","; ")+".","",
        "## Evidência visual e relatórios","",
        "- [Ruínas Celestes](LIVE_SKY_EVENTS.md) · [Cidadela](LIVE_CITADEL_EVENTS.md) · [Quatro arenas](WORLD_PHENOMENA.md)",
        "- [Ults](ULTIMATES_V2.md) · [Feira e inspeção](FESTIVAL_V2.md) · [Auditoria de luz](CELESTIAL_LIGHTING.md)",
        "- [Geleira](media/live-glacier-comparison.webp) · [Vulcão](media/live-volcano-comparison.webp) · [Floresta](media/live-forest-comparison.webp) · [Santuário](media/live-traps-comparison.webp)",
        "- [Rituais](media/ritual-island-phases.webp) · [Famílias da Feira](media/festival-v2-comparison.webp)","",
        "Os modos de captura usam o mesmo diretor/estado de combate, com relógio amostrado para repetir as fases e contrajogo verificável. A integração online Unity com o servidor Unity ainda não está implementada; as interfaces por ID/seed/tempo são preparação para autoridade de host. O teste artístico não significa identidade pixel a pixel com as concepts nem prova de FPS em GPU física.",""]
    (out/"PHENOMENA_VALIDATION.md").write_text("\n".join(lines),encoding="utf8")
    (out/"phenomena-index.json").write_text(json.dumps({"nativeFingerprint":fingerprint,"buildBytes":build["bytes"],"tests":final_tests,
          "coreAssertions":core,"newCases":49,"additionalWorldRitualCases":world_extra,"additionalPreviousEventCases":legacy_extra,"sameBuildNativeCases":49+legacy_extra+world_extra,"uniqueEventProfilePairs":54,"historicalCases":len(historical),"events":result},ensure_ascii=False,indent=2)+"\n",encoding="utf8")
    print("INDEX PASS: 18 events, 54 unique event/profile pairs, 49 final native cases")
if __name__=="__main__":main()
