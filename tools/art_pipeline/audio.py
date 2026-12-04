#!/usr/bin/env python3
"""Synthesize original, deterministic game sounds using only NumPy and the standard library."""
from pathlib import Path
import numpy as np
import wave

OUT=Path(__file__).resolve().parents[2]/'client/assets/art/citadel/audio'
RATE=44100

def noise(n,seed,low,high):
    rng=np.random.default_rng(seed);freq=np.fft.rfftfreq(n,1/RATE)
    spectrum=np.fft.rfft(rng.standard_normal(n));mask=np.exp(-((freq-high*.45)/(high*.40))**2)*(1-np.exp(-(freq/max(low,1))**2))
    v=np.fft.irfft(spectrum*mask,n);return v/max(np.max(abs(v)),1e-5)

def env(t,attack,decay):return np.minimum(1,t/attack)*np.exp(-t/decay)

def write(name,a,peak=.7):
    OUT.mkdir(parents=True,exist_ok=True); a=a/(max(np.max(abs(a)),1e-5))*peak
    with wave.open(str(OUT/(name+'.wav')),'wb') as f:
        f.setnchannels(1);f.setsampwidth(2);f.setframerate(RATE);f.writeframes((np.clip(a,-1,1)*32767).astype('<i2').tobytes())

def main():
    n=RATE*12;t=np.arange(n)/RATE
    # Tileable wind with slowly varying harmonic resonance; FFT noise is periodic.
    wind=noise(n,11,40,700)*(.75+.16*np.sin(2*np.pi*t/6)+.08*np.sin(2*np.pi*t/4))
    wind+=.25*noise(n,13,150,1200)*(.8+.2*np.sin(2*np.pi*t/3))+.08*np.sin(2*np.pi*55*t)+.04*np.sin(2*np.pi*82.5*t)
    write('wind',wind,.28)
    t=np.arange(int(RATE*.57))/RATE;n=len(t)
    cast=(np.sin(2*np.pi*(180*t+860*t*t))*.65+np.sin(2*np.pi*(355*t+730*t*t))*.27+noise(n,4,300,2400)*.45)*env(t,.026,.18)
    write('cast',cast,.57)
    t=np.arange(int(RATE*.65))/RATE;n=len(t)
    impact=(.64*np.sin(2*np.pi*(95*t-42*t*t))+.32*noise(n,23,40,850)+.20*noise(n,24,500,2200))*env(t,.003,.115)
    write('impact',impact,.72)
    t=np.arange(int(RATE*1.1))/RATE;n=len(t)
    rubble=noise(n,21,65,1200)*env(t,.007,.29)*(.7+.2*np.sin(2*np.pi*12*t)+.1*np.sin(2*np.pi*23*t))
    rubble+=.34*np.sin(2*np.pi*(92*t-19*t*t))*env(t,.01,.15)
    write('fracture',rubble,.65)
    t=np.arange(int(RATE*1.4))/RATE;n=len(t)
    gem=(np.sin(2*np.pi*392*t)+.53*np.sin(2*np.pi*658*t)+.3*np.sin(2*np.pi*988*t))*.32*env(t,.006,.27)+noise(n,91,500,4800)*env(t,.005,.08)*.42
    write('crystal',gem,.66)
    # Heel / cloth / little stone grains; short, quiet and much drier than a spell impact.
    for i in range(2):
        t=np.arange(int(RATE*.22))/RATE;n=len(t)
        heel=np.sin(2*np.pi*((112+9*i)*t-95*t*t))*env(t,.004,.032)
        sole=noise(n,102+i,80,950)*env(t,.005,.055)
        grit=noise(n,122+i,900,4000)*env(t,.008,.025)
        write(f'footstep_{i+1}',.52*heel+.48*sole+.21*grit,.52)
    t=np.arange(int(RATE*.36))/RATE;n=len(t)
    land=.56*np.sin(2*np.pi*(102*t-65*t*t))*env(t,.004,.07)+.52*noise(n,141,70,1200)*env(t,.004,.085)+.12*noise(n,142,900,3500)*env(t,.007,.035)
    write('landing',land,.65)
    # Original elemental impact signatures: distinguish attack family by timbre, not loudness.
    t=np.arange(int(RATE*.62))/RATE;n=len(t)
    impact_env=env(t,.006,.12)
    write('hit_fire',(.63*np.sin(2*np.pi*(86*t-24*t*t))+.43*noise(n,201,90,1500)+.28*noise(n,202,1000,4100))*impact_env,.65)
    write('hit_water',(.66*noise(n,203,160,4000)*env(t,.009,.17)+.25*np.sin(2*np.pi*(520*t-330*t*t))*env(t,.004,.065)+.3*np.sin(2*np.pi*(160*t+260*t*t))*env(t,.014,.09)),.58)
    write('hit_thunder',(.45*noise(n,204,1700,11000)+.33*np.sin(2*np.pi*(1600*t-750*t*t))+.36*np.sin(2*np.pi*105*t))*env(t,.002,.06),.60)
    write('hit_rock',(.60*np.sin(2*np.pi*(74*t-18*t*t))+.44*noise(n,205,55,1100))*env(t,.004,.14)+.22*noise(n,206,700,3500)*env(t,.006,.043),.68)
    write('hit_ice',(.37*noise(n,207,950,7800)*env(t,.002,.09)+.23*(np.sin(2*np.pi*930*t)+.56*np.sin(2*np.pi*1480*t)+.3*np.sin(2*np.pi*2030*t))*env(t,.008,.13)),.58)
    write('hit_gravity',(.73*np.sin(2*np.pi*(135*t-87*t*t))+.24*np.sin(2*np.pi*(288*t-150*t*t))+.24*noise(n,208,30,480))*env(t,.012,.17),.66)
    write('hit_wind',noise(n,209,230,2900)*env(t,.014,.12)+.18*np.sin(2*np.pi*(360*t-180*t*t))*env(t,.014,.09),.55)
    write('hit_light',(.42*np.sin(2*np.pi*523.25*t)+.27*np.sin(2*np.pi*783.99*t)+.14*np.sin(2*np.pi*1046.5*t))*env(t,.006,.20)+.12*noise(n,210,500,3000)*env(t,.004,.07),.57)
    # Three arena-scale entrance stingers. Their attacks are broad, but no clipping or harsh peak.
    t=np.arange(int(RATE*2.8))/RATE;n=len(t)
    rumble=env(t,.12,.72)*(.58*np.sin(2*np.pi*(57*t-4*t*t))+.46*noise(n,211,45,780))
    write('ritual_meteorfall',rumble+.20*noise(n,212,900,3600)*env(t,.20,.48),.72)
    chord=sum(np.sin(2*np.pi*(f*t+4.0*t*t))*(.8/(i+1)) for i,f in enumerate([65.4,98,131,196,261.6]))
    write('ritual_astral_shift',chord*env(t,.24,1.0)+.25*noise(n,213,50,700)*env(t,.15,.72),.70)
    bright=sum(np.sin(2*np.pi*f*t)*(.48/(i+1)) for i,f in enumerate([392,587.3,659.3,880,1174.6]))
    write('ritual_frost_age',bright*env(t,.3,1.0)+.35*noise(n,214,260,3800)*env(t,.32,.85),.65)
    print('Generated 19 original WAV files in',OUT)
if __name__=='__main__':main()
