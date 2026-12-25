"""Makes the street sounds in unity/Assets/Resources/Sounds.

    pip install numpy scipy        (and ffmpeg on the PATH)
    python3 tools/sounds/build.py  [names...]      e.g. build.py song_singeli konda

Two sounds are field recordings, downloaded into work/sounds the first time (credits in README.md). The songs are our own,
written below as notes. The konda's shouts are recordings of a person: put them in tools/sounds/konda as <name>.wav (or m4a,
mp3, ogg). The names the game knows are KONDA below; a name without a file is simply never shouted.

Each .bytes file: "DAR1", then as int32 samples a second, number of samples, and the value and step the first sample counts
from (so that a loop has no click), then IMA ADPCM, 4 bits a sample, low half first. Street.cs in the game reads it. Unity's own web sound format leaves a gap where a loop begins again; this does not.
"""
import os, subprocess, sys, urllib.request
import numpy as np
from scipy.signal import butter, sosfilt, sosfiltfilt, stft, istft, resample_poly

HERE = os.path.dirname(os.path.abspath(__file__)); ROOT = os.path.join(HERE, '../..')
OUT, WORK = os.path.join(ROOT, 'unity/Assets/Resources/Sounds'), os.path.join(ROOT, 'work/sounds')
SR = 24000
KONDA = 'posta kariakoo mbagala mbezi kimara ubungo mwenge tegeta kigamboni ukonga makumbusho twende shusha siti ingia'.split()
RECORDINGS = {
    'adhan': 'aporee_35648_40922/STE033Muezzinroostermorning.flac',
    'city': 'aporee_19557_22714/batakampala.mp3',
    'market': 'aporee_22440_26035/01NAIROBIstreetsrcd2010.mp3',
}

# ---- reading, cleaning, writing ----
STEP = [7, 8, 9, 10, 11, 12, 13, 14, 16, 17, 19, 21, 23, 25, 28, 31, 34, 37, 41, 45, 50, 55, 60, 66, 73, 80, 88, 97, 107, 118, 130, 143, 157, 173, 190,
        209, 230, 253, 279, 307, 337, 371, 408, 449, 494, 544, 598, 658, 724, 796, 876, 963, 1060, 1166, 1282, 1411, 1552, 1707, 1878, 2066, 2272, 2499,
        2749, 3024, 3327, 3660, 4026, 4428, 4871, 5358, 5894, 6484, 7132, 7845, 8630, 9493, 10442, 11487, 12635, 13899, 15289, 16818, 18500, 20350, 22385,
        24623, 27086, 29794, 32767]
MOVE = [-1, -1, -1, -1, 2, 4, 6, 8]


def pack(x, guess=0, k=0):
    """IMA ADPCM, from a value and a step. Also gives back what the game will hear, to measure the loss, and where it ended."""
    codes, heard = [], []
    for v in np.round(np.clip(x, -1, 1) * 32767).astype(int).tolist():
        s = STEP[k]; d = v - guess; c = 0
        if d < 0: c = 8; d = -d
        e = s >> 3
        for bit, part in ((4, s), (2, s >> 1), (1, s >> 2)):
            if d >= part: c |= bit; d -= part; e += part
        guess = max(-32768, min(32767, guess - e if c & 8 else guess + e)); k = max(0, min(88, k + MOVE[c & 7]))
        codes.append(c); heard.append(guess)
    codes += [0] * (len(codes) % 2); c = np.array(codes, np.uint8)
    return (c[::2] | c[1::2] << 4).tobytes(), np.array(heard) / 32768, guess, k


def save(name, x, rate, loud, sr=SR):
    """loud: how loud the busy parts are, in dB below full."""
    g = np.gcd(rate, sr); loop = name in ('city', 'market') or name.startswith('song_')
    if loop: n = len(x); x = resample_poly(np.concatenate([x[-sr // 2:], x, x[:sr // 2]]), rate // g, sr // g); x = x[rate // 2:rate // 2 + n * rate // sr]
    else: x = resample_poly(x, rate // g, sr // g)
    f = np.sqrt(np.convolve(x ** 2, np.ones(rate // 10) / (rate // 10), 'same')); x = x * 10 ** (loud / 20) / np.percentile(f, 90)
    x = np.where(np.abs(x) > 0.7, np.sign(x) * (0.7 + 0.28 * np.tanh((np.abs(x) - 0.7) / 0.28)), x)
    guess, k = pack(x)[2:] if loop else (0, 0); data, heard = pack(x, guess, k)[:2]; os.makedirs(OUT, exist_ok=True)
    with open(os.path.join(OUT, name + '.bytes'), 'wb') as f: f.write(b'DAR1' + np.array([rate, len(x), guess, k], '<i4').tobytes() + data)
    print(f'{name:18} {len(x) / rate:5.1f} s  {len(data) / 1024:5.0f} KB  noise {10 * np.log10(np.mean((heard - x) ** 2) / np.mean(x ** 2)):.0f} dB')


def read(path, start=0, seconds=9999):
    raw = subprocess.run(['ffmpeg', '-v', 'error', '-ss', str(start), '-t', str(seconds), '-i', path, '-ac', '1', '-ar', str(SR), '-f', 'f32le', '-'], capture_output=True, check=True).stdout
    return np.frombuffer(raw, np.float32).astype(float)


def recording(name, start, seconds):
    path = os.path.join(WORK, os.path.basename(RECORDINGS[name]))
    if not os.path.exists(path): os.makedirs(WORK, exist_ok=True); print('downloading', name); urllib.request.urlretrieve('https://archive.org/download/' + RECORDINGS[name], path + '.part'); os.replace(path + '.part', path)
    return read(path, start, seconds)


def band(x, lo, hi, order=4): return sosfiltfilt(butter(order, [lo, hi], 'band', fs=SR, output='sos'), x)


def clean(x, floor=0.12, over=2.2):
    """Takes the steady hiss and hum out: whatever is not clearly above the quietest fifth of its own pitch."""
    _, _, S = stft(x, SR, nperseg=1024, noverlap=768); A = np.abs(S); quiet = np.percentile(A, 20, axis=1, keepdims=True); keep = np.clip(1 - (over * quiet / np.maximum(A, 1e-9)) ** 2, floor, 1)
    keep = (np.roll(keep, 1, 1) + keep + np.roll(keep, -1, 1)) / 3; return istft(S * keep, SR, nperseg=1024, noverlap=768)[1][:len(x)]


def ring(x, blend):
    """Makes a loop: the end fades into the beginning."""
    n = int(blend * SR); t = np.linspace(0, np.pi / 2, n); y = x[:-n].copy(); y[:n] = y[:n] * np.sin(t) + x[-n:] * np.cos(t); return y


def adhan():
    x = clean(band(recording('adhan', 1.9, 31.6), 330, 3600)); f = SR; x[:f] *= np.linspace(0, 1, f); x[-2 * f:] *= np.linspace(1, 0, 2 * f); save('adhan', x, 12000, -14)


def city(): save('city', ring(band(recording('city', 24, 17), 60, 2600), 2), 8000, -14)


def market(): save('market', ring(clean(band(recording('market', 57, 23), 260, 4600), 0.35, 1.5), 1.5), 12000, -14)


# ---- songs, as they come out of a small speaker at a shop door ----
class Song:
    def __init__(s, bpm, beats): s.beat = 60 / bpm; s.n = int(round(beats * s.beat * SR)); s.y = np.zeros(s.n); s.rng = np.random.default_rng(3)
    def put(s, at, x, vol):
        i = int(round(at * s.beat * SR)) + np.arange(len(x)); np.add.at(s.y, i % s.n, x * vol)  # what rings on past the end sounds under the beginning
    def pluck(s, note, beats, vol, at, bright=0.5):
        """A guitar string."""
        f = 440 * 2 ** ((note - 69) / 12); p = int(SR / f - 0.5); n = int(beats * s.beat * SR); tone = s.rng.uniform(-1, 1, p); tone = tone * bright + np.roll(tone, 1) * (1 - bright); out = np.empty(n + p)
        k = 0
        while k < n: out[k:k + p] = tone; tone = 0.996 * (0.5 * tone + 0.5 * np.roll(tone, 1)); k += p
        s.put(at, out[:n] * np.minimum(1, np.linspace(6, 0, n)), vol)
    def tone(s, note, beats, vol, at, parts=(1, .5, .33, .25), decay=3, slide=0):
        n = int(beats * s.beat * SR); t = np.arange(n) / SR; f = 440 * 2 ** ((note - 69) / 12) * (1 + slide * np.exp(-t * 30)); ph = 2 * np.pi * np.cumsum(f) / SR
        s.put(at, sum(a * np.sin(ph * (k + 1)) for k, a in enumerate(parts)) * np.exp(-t * decay) * np.minimum(1, t * 300) * np.minimum(1, (n / SR - t) * 80), vol)
    def kick(s, at, vol=1): s.tone(33, 60 / 60 * .22 / s.beat, vol, at, (1,), 14, 2.2)
    def noise(s, at, vol, lo, hi, decay, long=.2): n = int(long * SR); s.put(at, sosfilt(butter(2, [lo, hi], 'band', fs=SR, output='sos'), s.rng.uniform(-1, 1, n)) * np.exp(-np.arange(n) / SR * decay), vol)
    def clap(s, at, vol): s.noise(at, vol, 900, 4500, 28)
    def hat(s, at, vol): s.noise(at, vol, 5000, 9500, 70, .08)
    def done(s, name, rate=12000):
        y = np.concatenate([s.y] * 3); y = band(y, 170, 4800, 2); y = np.tanh(y / np.sqrt(np.mean(y ** 2)) * 0.5)  # a small box, turned up too far
        for d, a in ((.021, .3), (.037, .22), (.058, .15)): y = y + a * np.roll(y, int(d * SR))  # the wall behind it
        save(name, y[s.n:2 * s.n], rate, -13)


def song_singeli():
    s = Song(208, 32); low = [45, 45, 48, 43]; riff = [69, 72, 76, 74, 72, 74, 69, 67, 69, 72, 79, 76, 74, 72, 74, 76]
    for b in range(32):
        s.kick(b); s.clap(b + .5, .5); s.clap(b + .75 if b % 2 else b + .25, .28); s.hat(b + .25, .3); s.hat(b + .75, .3); r = low[b // 8]; s.tone(r, .4, .5, b, decay=6); s.tone(r + (7 if b % 4 == 3 else 0), .4, .4, b + .5, decay=6)
        for h in range(2):
            k = riff[(b * 2 + h) % 16] + (0, 0, 3, -2)[b // 8]; s.tone(k, .5, .34, b + h / 2, (1, .7, .5, .4, .3, .2), 7)
        if b % 8 == 7:
            for h in range(4): s.tone(81 - h * 2, .25, .3, b + h / 4, (1, .2), 10, .3)
    s.done('song_singeli', 16000)


def song_bongoflava():
    s = Song(100, 32); chords = [(57, 60, 64), (53, 57, 60), (48, 55, 64), (55, 59, 62)]; tune = [(0, 76, 1), (1, 74, .5), (1.5, 72, 1), (3, 69, 1), (4, 72, .75), (4.75, 74, .75), (5.5, 76, 1.5), (8, 79, 1), (9, 76, .5), (9.5, 74, 1), (11, 72, 1), (12, 74, .75), (12.75, 71, .75), (13.5, 67, 2)]
    for bar in range(8):
        b = bar * 4; c = chords[bar % 4]
        for q in (0, 1.5, 3): s.kick(b + q, .9)
        for q in (.75, 1.5, 2.75, 3.5): s.clap(b + q, .32)
        for q in range(8): s.hat(b + q / 2 + .02 * (q % 2), .22)
        for q, k in ((0, 0), (.75, 0), (1.5, 2), (2.5, 0), (3.25, 1)): s.tone(c[k] - 12, .6, .55, b + q, decay=4)
        for q in (.5, 1.25, 2.5, 3.25):
            for k in c: s.pluck(k + 12, .5, .2, b + q)
    for turn in (0, 16):
        for at, k, long in tune: s.tone(k, long, .42, turn + at, (1, .1, .35, .04, .1), 3.5)
    s.done('song_bongoflava')


def song_dansi():
    s = Song(126, 32); roots = [(60, 64, 67), (65, 69, 72), (67, 71, 74), (65, 69, 72)]
    for bar in range(8):
        b = bar * 4; c = roots[bar % 4]
        for q in range(4): s.kick(b + q, .6); s.hat(b + q + .5, .35); s.noise(b + q + .25, .15, 3000, 8000, 60, .06); s.noise(b + q + .75, .15, 3000, 8000, 60, .06)
        for q in (1, 2.75): s.clap(b + q, .25)
        for q, k in ((0, 0), (1, 1), (1.5, 2), (2.5, 2), (3, 1)): s.tone(c[k] - 24, .7, .6, b + q, decay=3)
        for h, k in enumerate((0, 2, 1, 2, 0, 1, 2, 1, 0, 2, 1, 2, 2, 1, 0, 1)): s.pluck(c[k] + 12, .6, .5, b + h / 4, .8)   # the first guitar rolls
        for h, k in ((.5, 2), (1.25, 1), (1.75, 0), (2.5, 1), (3.25, 2), (3.75, 1)): s.pluck(c[k], .8, .42, b + h, .6)           # the second answers
    s.done('song_dansi')


def konda():
    folder = os.path.join(HERE, 'konda'); found = {os.path.splitext(f)[0].lower(): os.path.join(folder, f) for f in os.listdir(folder)}
    for name in KONDA:
        if name not in found: continue
        x = band(read(found[name]), 180, 7000, 2); f = np.sqrt(np.convolve(x ** 2, np.ones(480) / 480, 'same')); loud = np.flatnonzero(f > f.max() * .06); x = x[max(0, loud[0] - 960):loud[-1] + 2400]; x[-1200:] *= np.linspace(1, 0, 1200); save('konda_' + name, x, 16000, -12)


if __name__ == '__main__':
    for job in sys.argv[1:] or 'adhan city market song_singeli song_bongoflava song_dansi konda'.split(): globals()[job]()
