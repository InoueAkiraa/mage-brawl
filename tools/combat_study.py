#!/usr/bin/env python3
"""Deterministic sensitivity study for fictional in-game magic (not measured match win rates).
Reads the production JSON; all assumed contact probabilities are visible and adjustable.
"""
import argparse
import csv
import json
import math
import random
from pathlib import Path

ROOT = Path(__file__).resolve().parents[1]
DATA = json.loads((ROOT / "client/data/spells.json").read_text())
SPELLS = {s["id"]: s for s in DATA["spells"]}
WINDOW = 12.0
TRIALS = 320
SCENARIOS = {"perto (4m)": 4, "duelo (12m)": 12, "longe (27m)": 27}

def access(sp, distance):
    """Assumptions only, representing lateral movement and nearby cover; not aim telemetry."""
    kind = sp["type"]
    if kind in ("wall", "leap", "self"):
        return 0.0
    reach = sp.get("aoe", 4) if kind == "nova" else sp.get("range", 30)
    if distance > reach:
        return 0.0
    if kind == "nova":
        return 0.83
    if kind == "lob":
        return 0.55 if distance < 8 else 0.39
    speed = sp.get("speed", 20)
    radius = sp.get("radius", 0.4)
    return min(0.86, max(0.12, 0.82 - distance/speed*0.31 + 0.07*radius))

def full_damage(sp):
    direct = sp.get("damage", 0) * sp.get("multi", {}).get("count", 1)
    burn = sp.get("burn", {})
    zone = sp.get("zone", {})
    return direct + burn.get("dps", 0)*burn.get("time", 0) + zone.get("dps", 0)*zone.get("time", 0)

def expected_contact(sp, distance):
    prob = access(sp, distance)
    pellets = sp.get("multi", {}).get("count", 1)
    if pellets > 1:
        prob *= 0.90 if distance <= 5 else 0.55 if distance <= 14 else 0.25
    return prob, min(sp.get("zone", {}).get("time", 0), 1.25 if distance < 8 else 0.85)

def expected_cast(sp,distance):
    prob, dwell = expected_contact(sp,distance)
    pellets = sp.get("multi", {}).get("count", 1)
    burn=sp.get("burn", {})
    hit = sp.get("damage", 0)*pellets*prob
    burn_term=burn.get("dps",0)*burn.get("time",0)*(1-(1-prob)**pellets)
    zone=sp.get("zone", {})
    return hit+burn_term+zone.get("dps",0)*dwell*prob

def trial(ids, distance, rng):
    t=0.0
    mana=100.0
    cds={}
    cast_at=0.0
    burn_until=0.0
    burn_dps=0.0
    hurt=0.0
    used=0
    dt=.05
    choices=[SPELLS[x] for x in ids]
    while t < WINDOW-1e-8:
        if t<burn_until:
            hurt+=burn_dps*min(dt,burn_until-t)
        else:
            burn_dps=0.0
        mana=min(100.0,mana+DATA["player"]["manaRegen"]*dt)
        if t+1e-8>=cast_at:
            viable=[s for s in choices if s["cost"]<=mana and t+1e-8>=cds.get(s["id"],0) and expected_cast(s,distance)>0]
            if viable:
                sp=max(viable,key=lambda s:expected_cast(s,distance)/math.sqrt(s["cost"]))
                mana-=sp["cost"];used+=1
                cds[sp["id"]]=t+sp["cooldown"]
                cast_at=t+DATA["combat"]["castRecovery"]
                prob,dwell=expected_contact(sp,distance)
                hits=sum(rng.random()<prob for _ in range(sp.get("multi",{}).get("count",1)))
                if hits:
                    hurt+=sp.get("damage",0)*hits
                    burn=sp.get("burn",{})
                    if burn.get("dps",0)>=burn_dps:
                        burn_until=max(burn_until,t+burn.get("time",0))
                        burn_dps=burn.get("dps",0)
                    hurt+=sp.get("zone",{}).get("dps",0)*min(dwell,WINDOW-t)
        t+=dt
    return hurt, used, mana

def mean(ids,distance):
    rng=random.Random(7731)
    results=[trial(ids,distance,rng) for _ in range(TRIALS)]
    return tuple(round(sum(x[i] for x in results)/TRIALS,1) for i in range(3))

def main():
    parser=argparse.ArgumentParser()
    parser.add_argument("--output", type=Path, default=ROOT/"art-review/combat-rituals")
    out=parser.parse_args().output
    out.mkdir(parents=True,exist_ok=True)
    with (out/"estudo_magias.csv").open("w",encoding="utf-8",newline="") as f:
        writer=csv.writer(f,lineterminator="\n")
        writer.writerow(["id","nome","função","mana","recarga_s","dano_contato","máximo_teórico_por_cast","dano_médio_12s_perto","dano_médio_12s_duelo","dano_médio_12s_longe","contrajogo"])
        for s in SPELLS.values():
            writer.writerow([s["id"],s["name"],s["role"],s["cost"],s["cooldown"],s.get("damage",0),round(full_damage(s),1),*[mean([s["id"]],d)[0] for d in SCENARIOS.values()],s["counter"]])
    lines=["# Sensibilidade do balanceamento — 12 segundos", "", f"{TRIALS} amostras determinísticas por cenário. Dano bruto potencial, sem limite de PV, resistências, reações elementais, reação do oponente, efeitos de utilidade, cura ou ring-out. Não é taxa de vitória. Zona considera permanência de 0,85–1,25 s. As probabilidades são hipóteses declaradas em access() e expected_contact().", "",
           "| Grimório | 4 m | 12 m | 27 m |","|---|---:|---:|---:|"]
    for preset in DATA["presets"]:
        row=[mean(preset["spells"],d) for d in SCENARIOS.values()]
        lines.append(f"| {preset['name']} | {' | '.join(str(x[0]) for x in row)} |")
    lines+=["","Cada célula estima dano bruto ao gastar mana conforme oportunidade, com recuperação compartilhada; o modelo escolhe ataques pelo retorno esperado por mana, logo não valoriza cobertura, controle, empurrão e sobrevivência. Compare contextos, não use o maior número como vencedor. O CSV inclui as 24 variantes."]
    (out/"sensibilidade.md").write_text("\n".join(lines)+"\n")
    print("\n".join(lines))

if __name__=="__main__":main()
