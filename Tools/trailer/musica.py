#!/usr/bin/env python3
"""Trilha do trailer de abertura: composta e sintetizada aqui, sem amostras de terceiros (nada a licenciar).
Uso: musica.py saida.wav   (67,5 s, 96 bpm: cada compasso dura 2,5 s, e as cenas cortam no compasso)"""
import sys
import numpy as np
from scipy.signal import butter, sosfilt, fftconvolve
from scipy.io import wavfile

SR, BAR, BEAT, BARS = 44100, 2.5, 0.625, 27
N = int((BARS * BAR + 0.5) * SR)
rng = np.random.default_rng(7)
dry, wet = np.zeros((N, 2)), np.zeros((N, 2))
hz = lambda m: 440.0 * 2 ** ((m - 69) / 12)


def put(x, t, gain=1.0, pan=0.0, send=0.3):
    i = int(t * SR)
    if i >= N: return
    x = x[:N - i] * gain
    st = np.stack([x * np.cos((pan + 1) * np.pi / 4), x * np.sin((pan + 1) * np.pi / 4)], 1)
    dry[i:i + len(x)] += st; wet[i:i + len(x)] += st * send


def filt(x, lo=None, hi=None):
    if lo and hi: s = butter(2, [lo, hi], 'band', fs=SR, output='sos')
    elif hi: s = butter(2, hi, 'low', fs=SR, output='sos')
    else: s = butter(2, lo, 'high', fs=SR, output='sos')
    return sosfilt(s, x)


cache = {}
def pluck(m, dur=2.4, bright=0.5):
    """Corda de violão (Karplus-Strong), afinada por interpolação."""
    k = (m, dur, bright)
    if k in cache: return cache[k]
    period = SR / hz(m) - 0.5; p = int(period); frac = period - p; n = int(dur * SR)
    ex = filt(rng.uniform(-1, 1, p + 2), hi=1500 + 6500 * bright); y = np.zeros(n); y[:p + 2] = ex[:p + 2]
    decay = 0.9965 if m < 55 else 0.9945
    for i in range(p + 2, n, p):   # em blocos de um período: cada bloco só depende do anterior
        j = np.arange(i, min(i + p, n)); a = (1 - frac) * y[j - p] + frac * y[j - p - 1]; b = (1 - frac) * y[j - p - 1] + frac * y[np.maximum(j - p - 2, 0)]
        y[j] = decay * 0.5 * (a + b)
    y = filt(y, lo=70); y /= np.abs(y).max() + 1e-9; y[-2000:] *= np.linspace(1, 0, 2000); cache[k] = y
    return y


def boom(dur=2.2, f=46, hard=0.4):
    t = np.arange(int(dur * SR)) / SR; ph = 2 * np.pi * np.cumsum(f + 60 * np.exp(-t * 28)) / SR
    return np.sin(ph) * np.exp(-t * 2.6) + hard * filt(rng.normal(0, 1, len(t)), hi=900) * np.exp(-t * 22)


def shaker(): t = np.arange(int(.09 * SR)) / SR; return filt(rng.normal(0, 1, len(t)), lo=5500) * np.exp(-t * 55)
def stomp(): t = np.arange(int(.4 * SR)) / SR; return np.sin(2 * np.pi * np.cumsum(58 + 70 * np.exp(-t * 45)) / SR) * np.exp(-t * 11) + .25 * filt(rng.normal(0, 1, len(t)), lo=200, hi=2500) * np.exp(-t * 45)
def clap(): t = np.arange(int(.25 * SR)) / SR; return filt(rng.normal(0, 1, len(t)), lo=900, hi=3800) * (np.exp(-t * 32) + .5 * np.exp(-np.abs(t - .018) * 160))


def pad(ms, dur, hi=900):
    t = np.arange(int(dur * SR)) / SR; x = np.zeros(len(t))
    for m in ms:
        for det in (-.06, .05): x += 2 * ((hz(m + det) * t + rng.random()) % 1) - 1
    env = np.minimum(1, t / (dur * .35)) * np.minimum(1, (dur - t) / (dur * .3)); return filt(x, hi=hi) * env / len(ms)


# lá menor: Am  F  C  G  (as quatro cordas graves dão a cor de faroeste)
CH = {'Am': (45, 52, 57, 60, 64), 'F': (41, 53, 57, 60, 65), 'C': (48, 52, 55, 60, 64), 'G': (43, 50, 55, 59, 62), 'Dm': (50, 53, 57, 62, 65), 'E': (40, 52, 56, 59, 64)}
prog = ['Am', 'Am', 'F', 'C', 'G', 'Am', 'F', 'Dm', 'E', 'Am', 'Am', 'F', 'G', 'Am', 'Dm', 'Am', 'E', 'Am', 'F', 'C', 'G', 'F', 'C', 'Dm', 'E', 'Am', 'Am']
level = [0, 1, 1, 1, 2, 2, 2, 1, 1, 1, 1, 3, 3, 4, 4, 5, 5, 6, 6, 1, 1, 2, 1, 1, 7, 7, 7]   # o que toca em cada compasso
mel = {3: [(0, 76), (2, 74)], 4: [(0, 71), (2, 74)], 5: [(0, 72), (1.5, 71), (2, 69)], 6: [(0, 69), (2, 65)], 11: [(0, 72), (2, 76)], 12: [(0, 74), (2, 71)],
       17: [(0, 76), (1, 76), (1.5, 79), (2, 76), (3, 74)], 18: [(0, 72), (1, 74), (2, 76), (3, 72)], 19: [(0, 76), (2, 72)], 20: [(0, 74), (2, 71)], 21: [(0, 72), (2, 69)], 22: [(0, 72), (2, 64)]}
for b in range(BARS):
    t0, c, lv = b * BAR, CH[prog[b]], level[b]
    if b < 24: put(pad(c[:3], BAR * 1.35, 500 if lv < 3 else 900), t0, .10 if lv in (0, 1) else .13, 0, .5)
    if 1 <= lv <= 2:                                                    # dedilhado lento
        for k, s in enumerate((0, 2, 3, 4, 3, 2) if lv == 1 else (0, 2, 3, 4, 3, 2, 4, 3)): put(pluck(c[s], 2.4, .35), t0 + k * BAR / (6 if lv == 1 else 8), .32 if s else .42, -.25 + .12 * s, .4)
    if lv in (3, 4, 5, 6):                                              # batida de estrada
        for k in range(8):
            if lv != 5: put(pluck(c[(0, 2, 3, 2, 1, 2, 4, 3)[k]], 1.2, .6), t0 + k * BEAT / 2, .30, (-.35, .35)[k % 2], .22)
            put(shaker(), t0 + k * BEAT / 2, .05 if k % 2 else .09, .4, .1)
        for k in (0, 2) if lv < 5 else (0, 1.5, 2, 3.5): put(stomp(), t0 + k * BEAT, .55 if lv < 5 else .7, 0, .12)
        if lv in (4, 5, 6): [put(clap(), t0 + k * BEAT, .16, .1, .35) for k in (1, 3)]
        if lv in (4, 5): [put(pluck(c[0] - 12 if c[0] > 44 else c[0], .5, .25), t0 + k * BEAT / 2, .4, 0, .08) for k in range(8)]   # baixo em colcheias: perigo
        if lv == 6:                                                     # galope: rasgueado em colcheia + duas semicolcheias
            for q in range(4):
                for off, g in ((0, .24), (.5, .15), (.75, .18)): [put(pluck(m, .7, .75), t0 + (q + off) * BEAT + i * .006, g * .6, .2 * (-1) ** i, .2) for i, m in enumerate(c[1:])]
    for beat, m in mel.get(b, ()): put(pluck(m, 2.6, .8), t0 + beat * BEAT, .34, .15, .6)
for bar, g in ((0, .5), (1, .45), (7, .5), (11, .6), (13, .75), (15, .8), (17, .75), (24, 1.0)): put(boom(), bar * BAR, g, 0, .3)
up = np.arange(int(1.2 * SR)) / (1.2 * SR); put(filt(rng.normal(0, 1, len(up)), lo=600, hi=5000) * up ** 3, 24 * BAR - 1.2, .16, 0, .4)   # sopro antes do título
for i, m in enumerate((33, 45, 52, 57, 60, 64, 69)): put(pluck(m, 6.5, .6), 24 * BAR + i * .05, .42, -.4 + .13 * i, .6)
put(pad((45, 52, 57), 7.0, 700), 24 * BAR, .16, 0, .5)
for k, m in enumerate((64, 69, 71, 72)): put(pluck(m, 4, .7), 25 * BAR + k * BEAT, .24, .2, .7)

n = int(2.6 * SR); t = np.arange(n) / SR
rev = np.stack([fftconvolve(wet[:, c], filt(rng.normal(0, 1, n), lo=180, hi=5200) * np.exp(-t * 2.4))[:N] for c in (0, 1)], 1); rev *= .9 * np.abs(wet).max() / (np.abs(rev).max() + 1e-9)
out = dry + rev; T = np.arange(N) / SR
out *= (np.minimum(1, T / .4) * np.clip((BARS * BAR - T) / 2.2, 0, 1))[:, None]
out = np.tanh(out / np.percentile(np.abs(out), 99.7) * .85); out *= .89 / np.abs(out).max()
wavfile.write(sys.argv[1], SR, (out[:int(BARS * BAR * SR)] * 32767).astype(np.int16))
