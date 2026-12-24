#!/usr/bin/env python3
"""1.0: evens out the recorded voices so that nobody sounds like another recording next to Harper. Harper himself is not touched.

One profile per voice, measured over all its clips (never clip by clip, or the same person would change timbre between lines):
rumble filter, light spectral noise reduction (only voices with noise between the words, 12 dB at the very most), a gentle
equaliser toward the cast's median balance (half the difference, 4 dB at most), 2:1 compression of the loudest syllables,
loudness at -18 LUFS and true peak under -1.5 dB. The length does not change: ids, subtitles and lips stay as they are.

Always works from the untreated clip kept in git at ORIGINAL, so running it twice is the same as once, and
  treat_clips.py --restore [voices]   puts the originals back
  treat_clips.py [--out DIR] [voices] treats (in place without --out);
  treat_clips.py --from HEAD VOICE    a voice recorded later, committed untreated first. Needs ffmpeg, numpy, scipy.
"""
import concurrent.futures as cf, io, os, subprocess, sys, tarfile, tempfile
import numpy as np
from scipy.ndimage import gaussian_filter1d, uniform_filter1d, maximum_filter1d
from scipy.signal import butter, firwin2, istft, lfilter, oaconvolve, resample_poly, sosfiltfilt, stft
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from measure_clips import SR, lufs, read

ORIGINAL = "2f4ee2b"                                   # the commit with the clips as mastered by dub.py
VOICE = "Assets/TheLastCounty/Resources/Voice"
KEEP = {"harper"}
TARGET, PEAK = -18.0, -1.5
FFT, HOP = 2048, 512
FR = np.fft.rfftfreq(FFT, 1 / SR)
BANDS = np.array([125, 200, 315, 500, 800, 1250, 2000, 3150, 5000, 8000, 11500.])


def spec(x): return stft(x, SR, "hann", FFT, FFT - HOP, boundary="zeros", padded=True)[2]


def profile(paths):
    """Average balance of the speech in third-octave-like bands, and the noise left in the pauses (per bin, and how far below the speech)."""
    talk, quiet, gaps = np.zeros(len(FR)), [], []
    for p in paths:
        Z = np.abs(spec(read(p))) ** 2; e = Z[(FR > 100) & (FR < 9000)].sum(0) + 1e-14; top = np.percentile(e, 95); talk += Z[:, e > top * 0.03].mean(1)
        on = np.where(e > top * 1e-3)[0]
        if len(on) < 10: continue
        inner = np.zeros(len(e), bool); inner[on[0] + 3:on[-1] - 3] = True; low = inner & (e < top * 10 ** -2.6) & (e > 1e-10)
        run = uniform_filter1d(low.astype(float), 5) > 0.99                                   # a real pause: five windows in a row
        if run.sum() >= 3: quiet.append(Z[:, run]); gaps.append(10 * np.log10(np.median(e[run]) / top))
    talk /= max(1, len(paths)); n = np.median(np.concatenate(quiet, 1), 1) if quiet else None
    b = np.array([10 * np.log10(talk[(FR >= f / 1.26) & (FR < f * 1.26)].mean() + 1e-20) for f in BANDS]); b -= b[(BANDS >= 300) & (BANDS <= 3200)].mean()
    return b, n, float(np.median(gaps)) if gaps else -99.0


def equaliser(own, want):
    g = np.clip((want - own) * 0.5, -4, 4); g[-1] = min(g[-1], g[-2], 2.5); g = np.convolve(np.pad(g, 1, "edge"), [0.2, 0.6, 0.2], "valid")
    f = np.concatenate([[0, 60], BANDS, [15000, SR / 2]]); d = np.concatenate([[g[0]] * 2, g, [g[-1]] * 2]); fine = np.linspace(0, SR / 2, 1025); at = np.interp(np.log2(fine + 30), np.log2(f + 30), d)
    return firwin2(2047, fine, 10 ** (at / 20), fs=SR), g


def treat(x, noise, depth, eq):
    n = len(x); x = sosfiltfilt(butter(2, 72, "highpass", fs=SR, output="sos"), x)
    if noise is not None and depth > 0:
        Z = spec(x); P = np.abs(Z) ** 2; floor = 10 ** (-depth / 20); over = gaussian_filter1d(noise, 2) * 2.2
        g = np.sqrt(np.clip(1 - over[:, None] / (P + 1e-16), 0, 1)); g = np.maximum(gaussian_filter1d(g, 1.6, axis=0), 0); g = np.maximum(uniform_filter1d(g, 5, axis=1), 0.92 * maximum_filter1d(g, 3, axis=1) * (g > 0.5))
        x = istft(Z * (floor + (1 - floor) * g), SR, "hann", FFT, FFT - HOP)[1][:n]; x = np.pad(x, (0, n - len(x)))
    x = oaconvolve(x, eq)[1023:1023 + n]
    x *= 10 ** ((TARGET - lufs(x)) / 20)
    lv = np.sqrt(uniform_filter1d(x * x, int(0.012 * SR)) + 1e-12); over = np.maximum(0, 20 * np.log10(lv) + 16)           # 2:1 above -16 dBFS
    gr = maximum_filter1d(over * 0.5, int(0.01 * SR)); gr = lfilter([1 - np.exp(-1 / (0.09 * SR))], [1, -np.exp(-1 / (0.09 * SR))], gr[::-1])[::-1]; x *= 10 ** (-np.minimum(gr, 5) / 20)
    for _ in range(2):
        x *= 10 ** (min(6, TARGET - lufs(x)) / 20); up = np.abs(resample_poly(x, 4, 1))[: n * 4].reshape(-1, 4).max(1); lim = 10 ** (PEAK / 20) * 0.98
        need = np.minimum(1, lim / np.maximum(up, 1e-9)); w = int(0.004 * SR); need = -maximum_filter1d(-need, 2 * w + 1); x *= uniform_filter1d(need, 2 * w - 1)
    return x


def write(x, dest):
    os.makedirs(os.path.dirname(dest), exist_ok=True)
    subprocess.run(["ffmpeg", "-v", "error", "-y", "-f", "f32le", "-ar", str(SR), "-ac", "1", "-i", "-", "-ar", "32000", "-c:a", "libvorbis", "-q:a", "5", dest], input=x.astype(np.float32).tobytes(), check=True)


def job(a):
    src, dest, noise, depth, eq = a; x = read(src); write(treat(x, noise, depth, eq), dest)


def main():
    if "--restore" in sys.argv:
        only = [a for a in sys.argv[1:] if not a.startswith("-")]; old = set(subprocess.run(["git", "ls-tree", "-r", "--name-only", ORIGINAL, "--", VOICE], check=True, capture_output=True, text=True).stdout.split())
        files = sorted(p for p in old if p.endswith(".ogg") and os.path.exists(p) and (not only or p.split("/")[-2] in only))   # lines cut since then stay out
        if files: subprocess.run(["git", "checkout", ORIGINAL, "--"] + files, check=True)
        print(len(files), "clipes originais de volta"); return
    a = sys.argv[1:]; out = VOICE; ref = ORIGINAL
    if "--from" in a: i = a.index("--from"); ref = a[i + 1]; del a[i:i + 2]          # new recordings, already committed as they came
    if "--out" in a: i = a.index("--out"); out = a[i + 1]; del a[i:i + 2]
    tmp = tempfile.mkdtemp(prefix="vozes_"); tar = subprocess.run(["git", "archive", ref, VOICE], capture_output=True, check=True).stdout; tarfile.open(fileobj=io.BytesIO(tar)).extractall(tmp, filter="data"); src = os.path.join(tmp, VOICE)
    voices = sorted(v for v in os.listdir(src) if os.path.isdir(os.path.join(src, v))); clips = {v: sorted(os.path.join(src, v, f) for f in os.listdir(os.path.join(src, v)) if f.endswith(".ogg")) for v in voices}
    with cf.ProcessPoolExecutor() as ex:
        prof = dict(zip(voices, ex.map(profile, [clips[v] for v in voices]))); want = np.median([prof[v][0] for v in voices], 0); jobs = []
        for v in voices:
            if v in KEEP or (a and v not in a): continue
            b, n, gap = prof[v]; eq, g = equaliser(b, want); depth = 0 if n is None else float(np.clip((gap + 56) * 0.8, 0, 12))
            print("%-8s %3d clipes  ruído nas pausas %5.1f dB  redução %4.1f dB  EQ " % (v, len(clips[v]), gap, depth) + " ".join("%+.1f" % q for q in g))
            jobs += [(p, os.path.join(out, os.path.relpath(p, src)), n, depth, eq) for p in clips[v]]
        list(ex.map(job, jobs, chunksize=6))
    subprocess.run(["rm", "-r", tmp]); print(len(jobs), "clipes tratados em", out)


if __name__ == "__main__": main()
