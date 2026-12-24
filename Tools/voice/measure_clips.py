#!/usr/bin/env python3
"""Measures every spoken clip: loudness (BS.1770, LUFS), true peak, noise between words, clipping, hum, brightness, silences.

usage: measure_clips.py [folder of Resources/Voice] [out.tsv]     needs ffmpeg, numpy and scipy
"""
import concurrent.futures as cf, os, subprocess, sys
import numpy as np
from scipy.signal import lfilter, resample_poly

SR = 48000
B1, A1 = [1.53512485958697, -2.69169618940638, 1.19839281085285], [1, -1.69065929318241, 0.73248077421585]
B2, A2 = [1, -2, 1], [1, -1.99004745483398, 0.99007225036621]


def read(path):
    p = subprocess.run(["ffmpeg", "-v", "error", "-i", path, "-f", "f32le", "-ac", "1", "-ar", str(SR), "-"], capture_output=True, check=True)
    return np.frombuffer(p.stdout, np.float32).astype(np.float64)


def lufs(x):
    y = lfilter(B2, A2, lfilter(B1, A1, x)); n, h = int(0.4 * SR), int(0.1 * SR)
    if len(y) < n: y = np.pad(y, (0, n - len(y)))
    e = np.concatenate([[0], np.cumsum(y * y)]); st = np.arange(0, len(y) - n + 1, h); p = (e[st + n] - e[st]) / n
    p = p[p > 10 ** ((-70 + 0.691) / 10)]
    if not len(p): return -70.0
    g = p[p > p.mean() * 0.1]; return -0.691 + 10 * np.log10(g.mean())


def measure(path):
    x = read(path); db = lambda v: 20 * np.log10(max(v, 1e-6)); n = int(0.02 * SR); f = x[: len(x) // n * n].reshape(-1, n); r = np.sqrt((f * f).mean(1) + 1e-14); loud = np.percentile(r, 95)
    talk = r > loud * 10 ** (-30 / 20); first, last = (np.argmax(talk), len(talk) - 1 - np.argmax(talk[::-1])) if talk.any() else (0, len(talk) - 1)
    inner = r[first:last + 1]; quiet = np.sort(inner)[: max(3, len(inner) // 20)]
    peak = np.abs(resample_poly(x, 4, 1)).max() if len(x) else 0
    clip = 0; near = np.abs(x) > 0.985
    if near.any(): d = np.diff(np.concatenate([[0], near.astype(int), [0]])); s, e = np.where(d == 1)[0], np.where(d == -1)[0]; clip = int(((e - s) >= 3).sum())
    voiced = f[r > loud * 0.25]; sp = (np.abs(np.fft.rfft(voiced * np.hanning(n), axis=1)) ** 2).mean(0) if len(voiced) else np.ones(n // 2 + 1); fr = np.fft.rfftfreq(n, 1 / SR); band = lambda a, b: 10 * np.log10(sp[(fr >= a) & (fr < b)].sum() + 1e-20)
    return dict(s=len(x) / SR, lufs=lufs(x), peak=db(peak), noise=db(quiet.mean()) - db(loud), clip=clip, lead=first * 0.02, tail=(len(r) - 1 - last) * 0.02, rumble=band(0, 90) - band(90, 8000), mud=band(180, 420) - band(1000, 4000), air=band(5000, 12000) - band(1000, 4000), dyn=db(r.max()) - db(np.sqrt((voiced ** 2).mean()) if len(voiced) else 1))


COLS = ["s", "lufs", "peak", "noise", "clip", "lead", "tail", "rumble", "mud", "air", "dyn"]
if __name__ == "__main__":
    root = sys.argv[1] if len(sys.argv) > 1 else "Assets/TheLastCounty/Resources/Voice"; files = sorted(os.path.join(d, f) for d, _, fs in os.walk(root) for f in fs if f.endswith(".ogg"))
    with cf.ProcessPoolExecutor() as ex: rows = list(ex.map(measure, files, chunksize=8))
    if len(sys.argv) > 2:
        with open(sys.argv[2], "w") as o:
            o.write("clip\t" + "\t".join(COLS) + "\n")
            for f, r in zip(files, rows): o.write(os.path.relpath(f, root) + "\t" + "\t".join("%.2f" % r[c] for c in COLS) + "\n")
    who = {}
    for f, r in zip(files, rows): who.setdefault(os.path.relpath(f, root).split(os.sep)[0], []).append(r)
    print("%-9s %4s " % ("voz", "n") + " ".join("%7s" % c for c in COLS[1:]) + "  lufs p5..p95")
    for k, v in sorted(who.items()): l = [r["lufs"] for r in v]; print("%-9s %4d " % (k, len(v)) + " ".join("%7.1f" % (sum(r["clip"] for r in v) if c == "clip" else np.median([r[c] for r in v])) for c in COLS[1:]) + "  %.1f..%.1f" % (np.percentile(l, 5), np.percentile(l, 95)))
    a = {c: np.array([r[c] for r in rows]) for c in COLS}; print("total %d clipes, %.0f min; LUFS %.1f (de %.1f a %.1f); pico acima de -1 dBTP: %d; com corte: %d" % (len(rows), a["s"].sum() / 60, np.median(a["lufs"]), a["lufs"].min(), a["lufs"].max(), (a["peak"] > -1).sum(), (a["clip"] > 0).sum()))
