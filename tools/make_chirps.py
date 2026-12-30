"""Synthesises the feeder chirps (needs numpy and soundfile). Only run this to change the sounds."""
from pathlib import Path
import numpy as np, soundfile as sf
rate=44100
out=Path(__file__).resolve().parent.parent/'assets/owlwood/sounds'
out.mkdir(parents=True,exist_ok=True)
def note(f0,f1,length,wobble=0,depth=0):
    t=np.linspace(0,1,int(rate*length))
    f=f0+(f1-f0)*t**.7+depth*np.sin(2*np.pi*wobble*t*length)
    phase=2*np.pi*np.cumsum(f)/rate
    env=np.sin(np.pi*t**.6)**1.5
    return env*(np.sin(phase)+.18*np.sin(2*phase))
def rest(s):return np.zeros(int(rate*s))
songs={
 'chirp1':[note(3600,5200,.09),rest(.05),note(5200,3900,.11),rest(.09),note(3600,5200,.09),rest(.05),note(5200,3900,.11)],
 'chirp2':[*sum([[note(4700,4300,.055),rest(.04)] for _ in range(6)],[]),rest(.05),note(3900,5600,.16)],
 'chirp3':[note(4800,4700,.24,28,350),rest(.08),note(3800,3500,.2),rest(.04),note(3400,3700,.16,34,250)],
}
for name,parts in songs.items():
    a=np.concatenate([rest(.02),*parts,rest(.05)])
    sf.write(out/(name+'.ogg'),(a/abs(a).max()*.6).astype('float32'),rate,format='OGG',subtype='VORBIS')
