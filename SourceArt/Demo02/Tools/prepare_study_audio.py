"""Non-destructive edits of authorised Sound masters. Python 3 + numpy.
Supply the input and empty output directories. Durations are in seconds.
"""
import wave, sys
from pathlib import Path
import numpy as np
masters,out=map(Path,sys.argv[1:3])
out.mkdir(exist_ok=True,parents=True)
hz=48000
def take(name):
    with wave.open(str(masters/(name+'.wav'))) as f:
        assert (f.getnchannels(),f.getframerate(),f.getsampwidth())==(2,hz,2)
        return np.frombuffer(f.readframes(f.getnframes()),'<i2').reshape(-1,2).astype(float)/32768
def export(name,a,peak,fadein=.004,fadeout=.06):
    a=a.copy()
    a-=a.mean(axis=0)
    if fadein:
        n=round(hz*fadein)
        a[:n]*=np.linspace(0,1,n)[:,None]
    if fadeout:
        n=round(hz*fadeout)
        a[-n:]*=np.linspace(1,0,n)[:,None]
    a*=10**(peak/20)/np.abs(a).max()
    assert np.max(abs(a))<1
    path=out/(name+'.wav')
    if path.exists():raise FileExistsError(path)
    with wave.open(str(path),'wb') as f:
        f.setparams((a.shape[1],2,hz,0,'NONE','NONE'))
        f.writeframes(np.rint(a*32767).astype('<i2').tobytes())
    print(name,round(len(a)/hz,3),round(10*np.log10(np.mean(a*a)),1),round(20*np.log10(max(1e-10,np.max(abs(a[0]-a[-1])))),1))
def cut(a,t,seconds):
    return a[round(t*hz):round((t+seconds)*hz)]
def mono(a):
    return a.mean(axis=1,keepdims=True)
theme=take('Opening')
export('FirstLight',cut(theme,0,60.8),-4,.012,2.3)
export('Afterword',cut(theme,48.55,10.25),-8,.52,1.4)
# Overlap the last 4 seconds with the first 4, continuing exactly at sample n.
room=take('Study')
n=hz*4
env=np.linspace(0,np.pi/2,n)[:,None]
joined=room[-n:]*np.cos(env)+room[:n]*np.sin(env)
export('ReadingRoom',np.concatenate([room[n:-n],joined]),-15,0,0)
floor=mono(take('Parquet'))
for j,at in enumerate([.17,1.61,2.99,4.11,5.35,6.58,7.83,9.0]):
    export('Parquet'+str(j+1),cut(floor,at-.022,.39),-8,.004,.065)
keys=mono(take('Register'))
for j,at in enumerate([3.67,4.84,5.28,6.46,6.96]):
    export('Key'+str(j+1),cut(keys,at-.022,.17),-12,.003,.038)
export('PenClick',cut(keys,1.222,.30),-12)
export('Record',cut(mono(take('Seal')),.104,.49),-7)
export('CoachChime',cut(take('Coach'),0,1.54),-12,.005,.15)

# The studio's loose pages have three separate performances.
leaves=mono(take('Leaves'))
for j,(at,duration) in enumerate([(2.011,.52),(5.114,.57),(8.038,.57)]):
    export('LeafTurn'+str(j+1),cut(leaves,at,duration),-8,.012,.085)
