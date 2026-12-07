import numpy as np, wave, pathlib, json
out=pathlib.Path(__file__).parent
rate=22050; beat=.6; bars=32; length=bars*4*beat; n=round(length*rate)
audio=np.zeros((n,2),np.float64); rng=np.random.default_rng(7638)
def add(sound,t,pan=0):
    start=round(t*rate); ids=(start+np.arange(len(sound)))%n
    audio[ids,0]+=sound*np.sqrt((1-pan)/2)
    audio[ids,1]+=sound*np.sqrt((1+pan)/2)
def note(midi,t,dur,amp=.1,pan=0,kind='bell'):
    x=np.arange(round((dur+.18)*rate))/rate; hz=440*2**((midi-69)/12); ph=2*np.pi*hz*x
    if kind=='bass': w=np.sin(ph)+.18*np.sin(2*ph); attack=.015; decay=1.8
    elif kind=='pad': w=np.sin(ph)+.12*np.sin(2*ph)+.05*np.sin(3*ph); attack=.18;decay=.15
    else: w=np.sin(ph)-.111*np.sin(3*ph)+.04*np.sin(5*ph);attack=.012;decay=2.1
    env=np.minimum(1,x/attack)*np.exp(-x*decay)*np.clip((dur+.18-x)/.18,0,1)
    s=w*env*amp;add(s,t,pan)
    if kind=='bell':add(s*.15,t+beat*.75,-pan);add(s*.055,t+beat*1.5,pan)
chords=[(45,[57,60,64]),(41,[57,60,65]),(48,[55,60,64]),(43,[55,59,62]),(38,[57,62,65]),(45,[57,60,64]),(41,[57,60,65]),(40,[55,59,64])]
melodies=[[76,0,72,74,76,0,79,76],[77,0,76,72,69,0,72,0],[76,0,79,0,76,74,72,0],[74,0,71,0,67,0,71,74],[77,0,74,76,77,0,81,0],[76,0,72,0,69,72,76,0],[77,0,76,72,69,0,72,0],[71,0,74,0,76,0,0,0]]
for b in range(bars):
    root,notes=chords[b%8];base=b*4*beat;section=b//8
    for pitch in notes:note(pitch,base,beat*3.7,.027,(-.3 if pitch%2 else .3),'pad')
    for k in [0,1.5,2,3.5]:note(root+(12 if k==3.5 else 0),base+k*beat,beat*.65,.13,0,'bass')
    if section!=2:
        for k,p in enumerate(melodies[b%8]):
            if p:note(p+(0 if section<3 else -12),base+k*.5*beat,beat*(.7 if k%2==0 else .35),.09,-.18)
    else:
        for k in [0,1,2.5]:note(notes[(int(k)+b)%3]+12,base+k*beat,beat*.8,.075,.18)
    for k in range(8):
        x=np.arange(int(rate*.065))/rate; noise=rng.normal(size=len(x));noise=np.convolve(noise,np.ones(10)/10,'same');s=noise*np.exp(-x*72)*.035
        add(s,base+k*beat/2,.3)
    for k in [0,2]:
        x=np.arange(int(rate*.2))/rate; phase=2*np.pi*(48*x+48*.025*(1-np.exp(-x/.025)))
        add(np.sin(phase)*np.exp(-x*25)*np.minimum(1,x/.004)*.18,base+k*beat)
    for k in [1,3]:
        x=np.arange(int(rate*.12))/rate;noise=rng.normal(size=len(x));noise=np.convolve(noise,np.ones(6)/6,'same')
        add((noise*.05+np.sin(2*np.pi*180*x)*.02)*np.exp(-x*30)*np.minimum(1,x/.003),base+k*beat,-.15)
# Circular gentle lowpass keeps the seam continuous; no sharp square-wave harmonics.
freq=np.fft.rfftfreq(n,1/rate); filt=1/np.sqrt(1+(freq/2800)**6)
for c in range(2):audio[:,c]=np.fft.irfft(np.fft.rfft(audio[:,c])*filt,n)
audio-=audio.mean(axis=0);audio*=.70/np.max(np.abs(audio))
with wave.open(str(out/'QuietCircuit.wav'),'wb') as w:w.setnchannels(2);w.setsampwidth(2);w.setframerate(rate);w.writeframes((audio*32767).astype('<i2').tobytes())
(out/'audio-analysis.json').write_text(json.dumps({'seconds':length,'bpm':100,'peak':float(abs(audio).max()),'rms':float(np.sqrt(np.mean(audio**2))),'loop_seam_delta':float(abs(audio[0]-audio[-1]).max()),'sample_rate':rate},indent=2))
