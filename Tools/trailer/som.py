#!/usr/bin/env python3
"""Som do trailer: música cortada no compasso, vozes do jogo, tiros gravados do jogo e efeitos sintetizados aqui.
Uso: som.py saida.wav [tiros.txt]     (tiros.txt: "cena segundo" por linha, tirado do registro da filmagem)
     som.py --trilha musica_original.mp3   refaz trilha.ogg a partir da faixa completa"""
import os, subprocess, sys
import numpy as np
from scipy.io import wavfile
from scipy.signal import butter, fftconvolve, sosfilt
import roteiro as R

AQUI = os.path.dirname(os.path.abspath(__file__)); RES = os.path.join(AQUI, '../../Assets/TheLastCounty/Resources'); SR = 48000; N = int(R.FIM * SR); rng = np.random.default_rng(9)


def le(arq, ini=0.0, dur=None):
    a = ['ffmpeg', '-v', 'error', '-ss', str(ini)] + (['-t', str(dur)] if dur else []) + ['-i', arq, '-f', 'f32le', '-ac', '2', '-ar', str(SR), '-']
    return np.frombuffer(subprocess.run(a, capture_output=True, check=True).stdout, '<f4').reshape(-1, 2).astype(float)


def trilha(orig):
    x = le(orig); k = int(.012 * SR); partes = []
    for i, (ini, n) in enumerate(R.MUSICA):
        a = int(ini * SR); p = x[max(0, a - k):a + int(n * R.C * SR)].copy(); p[:k] *= np.linspace(0, 1, k)[:, None]; partes.append((p, k))
    out = np.zeros((sum(int(n * R.C * SR) for _, n in R.MUSICA) + SR, 2)); pos = 0
    for (p, _), (_, n) in zip(partes, R.MUSICA):   # cada emenda cobre 12 ms do pedaço anterior
        a = max(0, pos - k); q = p if pos else p[k:]; out[a:a + k] *= np.linspace(1, 0, k)[:, None] if pos else 1; out[a:a + len(q)] += q; pos += int(n * R.C * SR)
    out = out[:pos]; f = int(2.5 * SR); out[-f:] *= np.linspace(1, 0, f)[:, None] ** 1.5; out[:SR] *= np.linspace(0, 1, SR)[:, None]; tmp = '/tmp/trilha.wav'; wavfile.write(tmp, SR, (np.clip(out * .8, -1, 1) * 32767).astype(np.int16))
    subprocess.run(['ffmpeg', '-v', 'error', '-y', '-i', tmp, '-c:a', 'libvorbis', '-q:a', '6', '-metadata', 'title=Black Drought (trecho editado)', '-metadata', 'artist=Zander Noriega', '-metadata', 'copyright=CC BY 3.0', os.path.join(AQUI, 'trilha.ogg')], check=True)


def filtro(x, lo=None, hi=None, o=2):
    s = butter(o, [lo, hi], 'band', fs=SR, output='sos') if lo and hi else butter(o, hi or lo, 'low' if hi else 'high', fs=SR, output='sos'); return sosfilt(s, x, axis=0)


def ruido(d): return rng.normal(0, 1, int(d * SR))
def tempo(d): return np.arange(int(d * SR)) / SR
def db(x): return 10 ** (x / 20)


def impacto(d=3.0, f=38):   # queda grave com estalo: o "bum" dos cortes grandes
    t = tempo(d); ph = 2 * np.pi * np.cumsum(f + 90 * np.exp(-t * 22)) / SR; return np.tanh(1.6 * np.sin(ph) * np.exp(-t * 1.7)) + .5 * filtro(ruido(d), hi=1400) * np.exp(-t * 16) + .12 * filtro(ruido(d), lo=300, hi=5000) * np.exp(-t * 3.2)


def subida(d):   # ruído que sobe e corta seco
    t = tempo(d); u = t / d; x = filtro(ruido(d), lo=300, hi=2500) * (1 - u) + filtro(ruido(d), lo=1500, hi=9000) * u; return x * u ** 3 + .35 * np.sin(2 * np.pi * np.cumsum(70 + 260 * u ** 2) / SR) * u ** 2.5


def sopro(d=.55): t = tempo(d); u = t / d; return filtro(ruido(d), lo=400, hi=4500) * np.exp(-((u - .55) / .2) ** 2)
def batida_card(): t = tempo(1.1); return np.sin(2 * np.pi * np.cumsum(52 + 80 * np.exp(-t * 40)) / SR) * np.exp(-t * 5) + .4 * filtro(ruido(1.1), lo=150, hi=3500) * np.exp(-t * 38)
def casco(): t = tempo(.16); return np.sin(2 * np.pi * np.cumsum(75 + 90 * np.exp(-t * 60)) / SR) * np.exp(-t * 32) + .35 * filtro(ruido(.16), lo=250, hi=2600) * np.exp(-t * 60)
def vento(d): t = tempo(d); x = filtro(ruido(d), lo=120, hi=700); return x * (.6 + .4 * np.sin(2 * np.pi * t * .13 + 1) * np.sin(2 * np.pi * t * .31))


def grilos(d):
    t = tempo(d); x = np.zeros(len(t))
    for f, r, p in ((4150, 2.1, 0), (4480, 1.7, .4), (3920, 2.6, .8)): x += np.sin(2 * np.pi * f * t) * (np.sin(2 * np.pi * 28 * t) > 0) * (np.sin(2 * np.pi * (r * t / 2 + p)) > .35)
    return filtro(x, lo=3000) * .33


def fogo(d):
    t = tempo(d); x = filtro(ruido(d), hi=500) * (.8 + .2 * np.sin(9 * t)); est = np.zeros(len(t)); i = rng.integers(0, len(t), int(d * 22)); est[i] = rng.uniform(.3, 1, len(i)); return x + 4 * filtro(np.convolve(est, np.exp(-np.arange(400) / 60), 'same'), lo=1200)


def motor(d): t = tempo(d); f = 62 + 26 * t / d + 3 * np.sin(5 * t); ph = np.cumsum(f) / SR; return np.tanh(2.2 * sum(np.sin(2 * np.pi * k * ph) / k for k in (1, 2, 3, 5))) * .5 + filtro(ruido(d), lo=300, hi=2200) * .35


def main():
    if sys.argv[1] == '--trilha': return trilha(sys.argv[2])
    voz, fx, eco = np.zeros((N, 2)), np.zeros((N, 2)), np.zeros((N, 2))

    def poe(bus, x, t, g=0.0, pan=0.0, env=0.0):
        i = int(t * SR); x = np.asarray(x, float); x = np.stack([x * np.cos((pan + 1) * np.pi / 4), x * np.sin((pan + 1) * np.pi / 4)], 1) * 1.41 if x.ndim == 1 else x
        if i < 0: x = x[-i:]; i = 0
        x = x[:max(0, N - i)] * db(g); bus[i:i + len(x)] += x
        if env: eco[i:i + len(x)] += x * env

    def rampa(x, a=.05, b=.05): a, b = int(a * SR), int(b * SR); x = x.copy(); x[:a] *= np.linspace(0, 1, a).reshape(-1, *[1] * (x.ndim - 1)); x[-b:] *= np.linspace(1, 0, b).reshape(-1, *[1] * (x.ndim - 1)); return x

    for t, arq, a, b, g, fora in R.FALAS:
        x = rampa(le(os.path.join(RES, 'Voice', arq + '.ogg'), a, b - a), .015, .04); x = filtro(x, lo=75); x /= np.sqrt((x[np.abs(x).max(1) > .02] ** 2).mean()) / .098; poe(voz, x, t, g, 0, .16 if fora else .05)
    # ambiente
    poe(fx, rampa(vento(9.2), 1.2, 1.5), 0, -21); poe(fx, rampa(grilos(9), .8, 2), 0, -36, .3); poe(fx, rampa(vento(6), 1, 1), R.CENAS[5][0] - .5, -23); poe(fx, rampa(vento(7), .5, .8), R.VAZIO, -24); poe(fx, rampa(grilos(7), .5, .8), R.VAZIO, -38, -.3)
    # impactos e subidas
    for t, g in ((.05, -9), (R.CENAS[7][0], -5), (R.QUEDA1, -4), (R.VAZIO, -8), (R.QUEDA2, -4), (R.FINAL, -5), (R.TITULO, -1), (R.CENAS[-1][0], -12)): poe(fx, impacto(), t, g, 0, .5)
    for t, d in ((R.QUEDA1 - R.M, 2.2), (R.QUEDA2 - R.M, 1.8), (R.TITULO, 3.2)): poe(fx, rampa(subida(d), .01, .008), t - d, -13, 0, .2)
    # por cena
    tiros = {}; arq = sys.argv[2] if len(sys.argv) > 2 else os.path.join(AQUI, 'tiros.txt')
    if os.path.exists(arq):
        for l in open(arq):
            if l.strip(): c, s = l.split(); tiros.setdefault(c, []).append(float(s))
    pasta = os.path.join(RES, 'Audio', 'Weapons', 'Rifle'); rifles = [le(os.path.join(pasta, f)) for f in sorted(os.listdir(pasta)) if f.endswith('.ogg')]; rifles = [r for r in rifles if np.abs(r).max() > .3] or rifles; nt = 0
    for t, cena, ini, dur in R.CENAS:
        if cena is None: continue
        if cena[0] == '#': poe(fx, batida_card(), t, -5, 0, .35); poe(fx, sopro(), t - .32, -20, .2, .2)
        for s in tiros.get(cena, []):
            if ini - .02 <= s < ini + dur - .05: poe(fx, rifles[nt % len(rifles)], t + s - ini, -3 if cena != 'tiros_costas' else -5, 0, .22); nt += 1
        if cena.startswith('cavalo') and cena != 'cavalo_empina':
            b = 0.0
            while b < dur + .2: [poe(fx, casco(), t + b + k, -7 - 2 * j, (-.25, .25, 0)[j]) for j, k in enumerate((0, .11, .22))]; b += .47
        if cena == 'perseguicao': poe(fx, rampa(motor(dur + .3), .08, .3), t - .05, -13, .15)
        if cena == 'incendio': poe(fx, rampa(fogo(dur), .05, .1), t, -14)
        if cena in ('vale_amanhecer', 'pesca', 'ashford', 'assalto', 'harper_costas', 'noite_cidade'): poe(fx, sopro(.5), t - .27, -24, -.2)
    n = int(3.2 * SR); tt = np.arange(n) / SR; rir = np.stack([filtro(rng.normal(0, 1, n), lo=200, hi=5500) * np.exp(-tt * 2.1) for _ in (0, 1)], 1); rev = np.stack([fftconvolve(eco[:, c], rir[:, c])[:N] for c in (0, 1)], 1); rev *= .32 / (np.abs(rir).sum(0).mean() / 40)
    mus = np.zeros((N, 2)); m = le(os.path.join(AQUI, 'trilha.ogg'))[:N]; mus[:len(m)] = m; T = np.arange(N) / SR; alto = np.where((T >= R.QUEDA1) & (T < R.VAZIO) | (T >= R.QUEDA2) & (T < R.TITULO + 12), db(-1.2), db(.5)); alto = np.convolve(alto, np.ones(480) / 480, 'same')
    e = np.sqrt(np.convolve((voz ** 2).mean(1), np.ones(4800) / 4800, 'same')); baixa = 1 - .62 * np.clip(e / .05, 0, 1); k = np.ones(int(.22 * SR)); baixa = np.convolve(np.pad(baixa, len(k), 'edge'), k / len(k), 'same')[len(k):-len(k)]
    corte = np.ones(N); i, j = int((R.QUEDA2 - R.M) * SR), int(R.QUEDA2 * SR); corte[i:j] = .12; i, j = int((R.QUEDA1 - R.M) * SR), int(R.QUEDA1 * SR); corte[i:j] = .15; corte = np.convolve(corte, np.ones(960) / 960, 'same')   # o silêncio antes da pancada
    mus *= (alto * baixa * corte)[:, None]; out = mus + voz + fx * db(-1) + rev
    if '--medir' in sys.argv:
        q = lambda x, a, b: 20 * np.log10(np.sqrt((x[int(a * SR):int(b * SR)] ** 2).mean()) + 1e-6)
        for t, arq, a, b, _, _ in R.FALAS: print('%6.2f %-18s voz %.1f  musica %.1f  efeitos %.1f' % (t, arq, q(voz, t, t + b - a), q(mus, t, t + b - a), q(fx + rev, t, t + b - a)))
        print('por trecho:', [(round(a, 1), round(q(out, a, b), 1)) for a, b in ((0, 10), (10, R.QUEDA1 - 1), (R.QUEDA1 - .8, R.QUEDA1), (R.QUEDA1, R.VAZIO), (R.VAZIO, R.QUEDA2 - 1), (R.QUEDA2, R.FINAL), (R.FINAL, R.TITULO), (R.TITULO, R.TITULO + 5), (R.TITULO + 5, R.FIM))])
    out = np.tanh(out * 1.05) / np.tanh(1.05); out[-int(1.2 * SR):] *= np.linspace(1, 0, int(1.2 * SR))[:, None]
    tmp = sys.argv[1] + '.pre.wav'; wavfile.write(tmp, SR, (np.clip(out * .8, -1, 1) * 32767).astype(np.int16)); subprocess.run(['ffmpeg', '-v', 'error', '-y', '-i', tmp, '-af', 'volume=1.5dB,alimiter=limit=0.87:attack=3:release=80:level=disabled', '-ar', str(SR), sys.argv[1]], check=True); os.remove(tmp); print('som: %.1f s, %d tiros' % (N / SR, nt))


if __name__ == '__main__': main()
