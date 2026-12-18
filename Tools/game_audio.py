"""Render the original Heroes by Fire score and sounds. No input audio.
Run from any directory with Python 3, NumPy and SciPy.
"""
from pathlib import Path
import wave
import numpy as np
from scipy.signal import butter, sosfilt

OUT = Path(__file__).resolve().parents[1] / 'Assets/Resources/Audio'
OUT.mkdir(exist_ok=True)
SR = 32000
rng = np.random.default_rng(7251)
tau = np.pi * 2


def clock(seconds):
    return np.arange(round(SR * seconds)) / SR


def hz(note):
    return 440 * 2 ** ((note - 69) / 12)


def noise(t, lo, hi):
    a = sosfilt(butter(3, [lo, hi], fs=SR, btype='bandpass', output='sos'),
                rng.standard_normal(len(t)))
    return a / a.std()


def env(t, rise, decay):
    return (1 - np.exp(-t/rise)) * np.exp(-t/decay) * np.minimum(1, (t[-1]-t)/.018)


def stroke(seconds, start, end, decay, grit=0):
    t = clock(seconds)
    phase = tau * np.cumsum(end + (start-end)*np.exp(-t/(decay*.47))) / SR
    return env(t,.001,decay) * (np.sin(phase) + .26*np.sin(phase*2) + grit*noise(t,420,5500))


def hiss(seconds, lo, hi, decay, rise=.002):
    t = clock(seconds)
    return noise(t,lo,hi) * env(t,rise,decay)


def tone(note, duration, voice='lute'):
    t = clock(duration)
    f = hz(note)
    p = tau*f*t
    if voice == 'lute':
        body = sum(np.sin(p*k*(1+.00016*k*k))*gain*np.exp(-t*k*1.6)
                   for k,gain in enumerate([0,1,.51,.27,.13,.12,.05]) if k)
        return (body+.14*noise(t,1400,5500)*np.exp(-t*76))*env(t,.003,.98)
    if voice == 'bell':
        return (np.sin(p)+.32*np.sin(2.007*p)+.13*np.sin(3.75*p))*env(t,.004,duration*.23)
    if voice == 'pipe':
        p += .22*np.sin(tau*4.7*t)*np.minimum(1,t*3)
        return (np.sin(p)+.2*np.sin(2*p)+.084*np.sin(3*p)+.028*noise(t,1250,3800))*env(t,.065,duration)*np.minimum(1,(t[-1]-t)/.13)
    # Two slightly detuned string or horn voices.
    horn = voice == 'horn'
    chord = sum((np.sin(k*p+0.17*k*np.sin(27*t))+np.sin(k*p*1.0037)) /
                (2*k**(1.15 if horn else 1.6)) for k in range(1,9))
    return chord * env(t,.042 if horn else .21,duration*1.3)*np.minimum(1,(t[-1]-t)/(.19 if horn else .42))


def put(track, at, part, gain=1):
    start = round(at*SR) % len(track)
    n = min(len(track)-start,len(part))
    track[start:start+n] += gain*part[:n]
    if n < len(part):
        track[:len(part)-n] += gain*part[n:]


def mix(seconds, *pieces):
    data = np.zeros(round(seconds*SR))
    for at, gain, part in pieces:
        assert at + len(part)/SR <= seconds+.00001
        put(data,at,part,gain)
    return data


def save(name, data, peak=.64, room=False):
    if room:
        for ms, gain in [(81,.14),(137,.10),(236,.075),(388,.05)]:
            data += gain*np.roll(data,round(ms*SR/1000))
    data = np.tanh(1.55*data/np.max(np.abs(data)))
    data *= peak/np.max(np.abs(data))
    with wave.open(str(OUT/(name+'.wav')), 'wb') as out:
        out.setparams((1,2,SR,len(data),'NONE','NONE'))
        out.writeframes(np.rint(data*32767).astype('<i2').tobytes())


def score():
    # Hearthward, in 6/8. All three stems share the same bar lines.
    beat = .375
    bars = [(38,45,53,57,62),(36,43,52,55,60),(41,48,57,60,65),(43,50,58,62,67),
            (38,45,53,57,62),(34,41,50,53,58),(36,43,52,55,60),(33,40,52,57,61),
            (38,45,53,57,62),(41,48,57,60,65),(43,50,58,62,67),(36,43,52,55,60),
            (34,41,50,53,58),(43,50,58,62,67),(33,40,52,57,61),(38,45,53,57,62)]
    # Tuples are melody note, offset and length in eighth notes.
    melody = [
        [(69,1,2),(72,3,1),(74,4,3)],[(67,2,2),(64,4,2)],
        [(65,0,3),(69,3,2),(72,5,1)],[(70,0,4)],
        [(69,0,2),(65,2,1),(62,3,3)],[(65,1,2),(70,3,3)],
        [(67,0,3),(64,4,1),(62,5,1)],[(61,0,4)],
        [(62,0,3),(65,3,1),(69,4,2)],[(72,0,3),(76,3,2),(74,5,1)],
        [(70,0,2),(67,2,1),(74,3,3)],[(72,0,4)],
        [(70,0,3),(65,3,2),(62,5,1)],[(67,0,2),(70,2,1),(69,3,2),(67,5,1)],
        [(64,0,2),(61,2,2),(69,4,2)],[(62,0,5)]]
    bed, drums, battle = np.zeros((3,round(SR*len(bars)*beat*6)))
    for m,ch in enumerate(bars):
        start = m*6*beat
        for j in (0,1,2):
            put(bed,start,tone(ch[j],beat*7.4,'bow'),[.44,.19,.105][j])
        for j,k in enumerate(([1,3,2,4,2,3],[1,2,4,3,2,4],[2,3,4,1,3,2])[m%3]):
            put(bed,start+j*beat,tone(ch[k],1.7),[.44,.27,.24,.34,.17,.16][j])
        for n,b,d in melody[m]:
            put(bed,start+b*beat,tone(n,d*beat+.13,'pipe'),.275)
        if m%4==3:
            put(bed,start+4*beat,tone(ch[3]+12,2,'bell'),.12)
        for j in [0,3,5] if m%2 else [0,3]:
            put(drums,start+beat*j,stroke(.65,180,72 if j==0 else 95,.17,.07),.64 if j==0 else .41)
        for j in [1,2,4,5]:
            put(drums,start+j*beat,hiss(.15,3300,8600,.035,.009),.11)
        for j in range(6):
            put(battle,start+j*beat,tone(ch[0 if j%3==0 else 1],.31,'horn'),.42)
        for j in [0,3]:
            put(battle,start+j*beat,tone(ch[2 if j==0 else 3],.98,'horn'),.24)
    save('Hearthward',bed,.56,True)
    save('March',drums,.53,True)
    save('Siege',battle,.45,True)


def ambience():
    t = clock(16)
    wind = noise(t,100,510)*(.4+.12*np.sin(tau*t/4)+.2*np.sin(tau*t/16))
    wind += noise(t,680,1500)*(.13+.09*np.sin(tau*t/8))
    forest = .13*noise(t,1700,4700)
    fire = .17*noise(t,100,840)+.08*noise(t,2000,7600)
    for arr in (wind,forest,fire):
        arr *= np.minimum(1,np.minimum(t,t[-1]-t)/.12)
    for _ in range(105):
        put(fire,rng.uniform(0,16),stroke(.082,rng.uniform(800,2600),340,.009,1.4),rng.uniform(.14,.96))
    for at in [1,4.7,8.1,12.5,14.6]:
        for j in range(3):
            put(forest,at+j*.112,stroke(.105,3020+j*81,3860,.044),.19)
    for at in [3.4,10.3]:
        put(forest,at,stroke(.44,690,498,.16),.38)
        put(forest,at+.54,stroke(.35,520,462,.14),.25)
    save('Fire',fire,.5)
    save('Forest',forest,.29)
    save('Wind',wind,.33)


def cues():
    def phrase(name, notes, gap, length, voice='bell'):
        save(name,mix(length+gap*len(notes),*((i*gap,1,tone(note,length,voice))
                    for i,note in enumerate(notes))))
    save('Click',stroke(.095,1120,620,.019,.09),.42)
    save('Order',stroke(.15,630,320,.035,.23))
    save('Chop',mix(.32,(0,.24,hiss(.14,800,2900,.046,.02)),(.07,1,stroke(.24,472,169,.058,.6)),(.085,.43,stroke(.21,960,672,.041))))
    save('Step',mix(.19,(0,1,stroke(.18,191,82,.044)),(.02,.42,hiss(.16,540,2100,.045))))
    save('Delivery',mix(.47,(0,1,stroke(.19,418,153,.04,.22)),(.085,.83,stroke(.17,426,212,.036,.18)),(.12,.65,tone(76,.35,'bell'))))
    save('Sword',mix(.62,(0,.55,hiss(.15,900,5200,.057,.039)),(.064,.5,hiss(.13,780,8800,.021)),(.065,.55,stroke(.46,1802,1700,.072)),(.066,.31,stroke(.52,2914,2850,.094))))
    save('Arrow',mix(.38,(0,.72,stroke(.16,480,198,.042,.31)),(.015,.39,hiss(.32,1650,6300,.103,.022)),(.02,.33,stroke(.27,2040,720,.105))))
    save('Explosion',mix(1.15,(0,1,hiss(1.1,42,590,.26)),(0,.77,hiss(.66,860,5600,.072)),(0,1.7,stroke(.91,207,48,.19))))
    save('Refuel',mix(.91,(0,.9,hiss(.86,180,1430,.24,.087)),(.055,.55,hiss(.47,2100,6900,.15,.105)),(.17,.53,tone(74,.74,'bell'))))
    save('Build',mix(.69,(0,1,stroke(.18,490,211,.05,.21)),(.125,.8,stroke(.18,520,242,.06,.26)),(.19,.55,tone(81,.49,'bell'))))
    save('BossAttack',mix(.84,(0,.72,hiss(.77,90,900,.23,.05)),(0,1,stroke(.8,134,428,.29,.07)),(.1,.54,stroke(.62,240,610,.23))))
    phrase('BossArrival',[38,45,41],.295,1.15,'horn')
    phrase('BossDefeat',[50,45,38],.17,.83,'horn')
    phrase('Recruit',[62,69],.11,.42,'lute')
    phrase('Upgrade',[62,65,69,74],.09,.56)
    phrase('GuideDone',[69,74,81],.12,.64)
    phrase('LowFuel',[64,58],.23,.41,'horn')
    for name,notes in [('Victory',[62,65,69,74,77,81]),('Defeat',[62,57,53,52,50])]:
        parts=[]
        for j,note in enumerate(notes):
            parts.extend([(j*.24,.6,tone(note,1.32,'bell' if name=='Victory' else 'lute')),
                          (j*.24,.58,tone(note-12,1.95,'bow'))])
        save(name,mix(3.6,*parts),.63)


if __name__ == '__main__':
    score()
    ambience()
    cues()
