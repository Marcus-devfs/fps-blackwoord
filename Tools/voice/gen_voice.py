"""Generates THE LAST COUNTY's Brazilian Portuguese voice clips with Kokoro-82M (Apache-2.0, local, offline).

  python3 gen_voice.py --model kokoro-v1.0.onnx --voices voices-v1.0.bin --lines lines.json [--only harper,ruth] [--force]

Story lines come from extract_lines.py (lines.json); ambient barks from Resources/Voice/barks.json.
Clips: Resources/Voice/<preset>/<fnv(text)>.ogg (Vorbis, mono 24 kHz). Manifest: Resources/Voice/manifest.txt.
Voices are blends of Kokoro's own speaker embeddings (no real person is imitated), pitch-shifted with rubberband.
"""
import os, sys, re, json, argparse, subprocess, tempfile, numpy as np
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from extract_lines import fnv
ROOT = os.path.abspath(os.path.join(os.path.dirname(__file__), '../../Assets/TheLastCounty/Resources/Voice'))
ap = argparse.ArgumentParser()
ap.add_argument('--model'); ap.add_argument('--voices'); ap.add_argument('--lines'); ap.add_argument('--only', default='')
ap.add_argument('--force', action='store_true'); ap.add_argument('--inventory', default='')
ap.add_argument('--keys', default='', help='file of "preset<TAB>key" lines: regenerate exactly these (forced)')
ap.add_argument('--pace', type=float, default=0.95, help='speed factor on top of each preset (1 = the first pass)')
A = ap.parse_args()

# ---- voice presets: (blend, speed, semitones) ----
P = {
 'harper': ({'pm_alex': .7, 'em_alex': .3}, .97, -1.0),
 'ruth':   ({'pf_dora': .75, 'ef_dora': .25}, .95, -1.5),
 'hank':   ({'pm_santa': .8, 'em_santa': .2}, .95, -3.0),
 'eli':    ({'pm_santa': .6, 'im_nicola': .4}, 1.03, .5),
 'crane':  ({'pm_santa': .5, 'im_nicola': .5}, .9, -2.5),
 'voss':   ({'pm_alex': .5, 'em_santa': .5}, .9, -3.5),
 'okafor': ({'if_sara': .5, 'pf_dora': .5}, 1.0, .5),
 'vernon': ({'pm_alex': .4, 'em_santa': .6}, .92, -2.8),
 'wes':    ({'pm_alex': .5, 'em_alex': .5}, 1.04, .8),
 'reyes':  ({'pm_alex': .6, 'em_santa': .4}, 1.0, 0.),
 'radio':  ({'pm_santa': .7, 'em_alex': .3}, 1.05, -1.0),
 'cm0': ({'pm_santa': .8, 'em_alex': .2}, 1.0, -.5),
 'cm1': ({'pm_alex': .8, 'im_nicola': .2}, 1.0, .7),
 'cm2': ({'em_santa': .55, 'pm_santa': .45}, .97, -2.0),
 'cm3': ({'im_nicola': .5, 'pm_alex': .5}, 1.02, -1.2),
 'cf0': ({'pf_dora': 1.}, 1.0, .8),
 'cf1': ({'pf_dora': .6, 'ef_dora': .4}, .98, -.3),
 'cf2': ({'pf_dora': .55, 'if_sara': .45}, 1.02, 1.5),
 'cr0': ({'em_santa': .6, 'pm_santa': .4}, 1.05, -2.5),
 'cr1': ({'pm_alex': .6, 'em_alex': .4}, 1.08, -1.5),
 'cr2': ({'pm_santa': .6, 'im_nicola': .4}, 1.05, -3.0),
 'po0': ({'pm_alex': .7, 'em_santa': .3}, 1.0, -1.8),
 'po1': ({'pm_santa': .6, 'em_alex': .4}, 1.0, -.8),
 'pof0': ({'pf_dora': .7, 'ef_dora': .3}, 1.0, -.8),
}
CIV_M, CIV_F = ['cm0', 'cm1', 'cm2', 'cm3'], ['cf0', 'cf1', 'cf2']
MAIN = {'Harper': 'harper', 'Xerife Ruth Calloway': 'ruth', 'Hank (barman)': 'hank', 'Eli Marsh (coveiro)': 'eli', 'Silas Crane': 'crane',
        'Malcolm Voss': 'voss', 'Grace Okafor': 'okafor', 'Vernon Blake': 'vernon', 'Wes Hadley': 'wes', 'Ajudante Tom Reyes': 'reyes',
        'Rádio da viatura': 'radio', 'Segurança': 'po1', 'Ajudante Luis Ortega': 'po0', 'Chefe Dale Mercer': 'cm2'}
FEMALE = ('Ruth', 'Dorothy', 'Grace', 'Rosa', 'Ellen', 'June', 'Nina', 'Mae', 'Martha', 'Lucy', 'Nora', 'Irene', 'Joyce', 'Nell', 'Ellie', 'Sra.',
          'Dona', 'Ada', 'Abernathy', 'Clara', 'Betty', 'Peggy', 'Ruby', 'Hazel', 'Edna', 'Lou ', 'Marge', 'Agnes', 'Iris', 'Vera', 'Della')
def female(name): return any(name.startswith(f) or (' ' + f) in name for f in FEMALE)
def preset_for(name):
    """Same rule as Voice.PresetFor in C#: main cast by name, others hashed into the civilian palette."""
    if name in MAIN: return MAIN[name]
    pool = CIV_F if female(name) else CIV_M
    return pool[int(fnv(name), 16) % len(pool)]

# ---- text for the synthesizer only (the subtitles keep the original) ----
SAY = [(r'\bHarper\b', 'Rárper'), (r'\bRuth\b', 'Rúti'), (r'\bCalloway\b', 'Kélouei'), (r'\bReyes\b', 'Reies'), (r'\bHank\b', 'Rênk'),
       (r'\bCaleb\b', 'Kêileb'), (r'\bEli\b', 'Íli'), (r'\bVoss\b', 'Vóss'), (r'\bWade\b', 'Uêid'), (r'\bBud\b', 'Bâd'), (r'\bMercer\b', 'Mérsser'),
       (r'\bDoyle\b', 'Dóiol'), (r'\bDanny\b', 'Déni'), (r'\bLyle\b', 'Láiol'), (r'\bDawes\b', 'Dóz'), (r'\bTolliver\b', 'Tóliver'),
       (r'\bCrane\b', 'Crêin'), (r'\bSilas\b', 'Sáilas'), (r'\bWalter\b', 'Uólter'), (r'\bWalt\b', 'Uólt'), (r'\bMoore\b', 'Múr'),
       (r'\bMillbrook\b', 'Miubrúk'), (r'\bWhitaker\b', 'Uítaker'), (r'\bJune\b', 'Djun'), (r'\bEarl\b', 'Érl'), (r'\bJoe\b', 'Djô'),
       (r'\bMae\b', 'Mêi'), (r'\bReed\b', 'Rid'), (r'\bFrank\b', 'Frénk'), (r'\bGrace\b', 'Grêis'), (r'\bMalcolm\b', 'Méucom'),
       (r'\bDale\b', 'Dêiol'), (r'\bHenry\b', 'Rénri'), (r'\bGus\b', 'Gâs'), (r'\bPike\b', 'Páik'), (r'\bHarlan\b', 'Rárlan'),
       (r'\bPaul\b', 'Pól'), (r'\bHollis\b', 'Rólis'), (r'\bDorothy\b', 'Dórothi'), (r'\bRay\b', 'Rêi'), (r'\bPruitt\b', 'Prúit'),
       (r'\bHale\b', 'Rêiol'), (r'\bWes\b', 'Uéss'), (r'\bHadley\b', 'Rédlei'), (r'\bMiller\b', 'Míler'), (r'\bVernon\b', 'Vérnon'),
       (r'\bBlake\b', 'Blêik'), (r'\bOkafor\b', 'Okáfor'), (r'\bAshford\b', 'Échford'), (r'\bTommy\b', 'Tômi'), (r'\bJimmy\b', 'Djími'),
       (r'\bNora\b', 'Nóra'), (r'\bOtis\b', 'Ôtis'), (r'\bAmos\b', 'Êimos'), (r'\bCody\b', 'Côdi'), (r'\bColter\b', 'Côlter'),
       (r'\bAbernathy\b', 'Abernáti'), (r'\bGene\b', 'Djin'), (r'\bSal\b', 'Sél'), (r'\bBrandt\b', 'Brént'), (r'\bRoss\b', 'Róss'),
       (r'\bKeller\b', 'Kéler'), (r'\bVic\b', 'Víc'), (r'\bMarlow\b', 'Márlou'), (r'\bTom\b', 'Tóm'), (r'\bDaniel\b', 'Dêniel'),
       # added after the ElevenLabs pilot review: English stress the phonemizer got wrong (checked phoneme by phoneme)
       (r'\bBlackwood\b', 'Blécuud'), (r'\bCarter\b', 'Cárter'), (r'\bHarold\b', 'Rárold'), (r'\bHollister\b', 'Rólister'),
       (r'\bParrish\b', 'Périch'), (r'\bDutch\b', 'Dátch'), (r'\bCopper\b', 'Cóper'), (r'\bKettle\b', 'Kétol'),
       (r'\bHollow\b', 'Rólou'), (r'\bMarsh\b', 'Márch'), (r'\bTennessee\b', 'Tenessí'), (r'\bAbner\b', 'Ébner'),
       (r'\bMartha\b', 'Márta'), (r'\bMabel\b', 'Mêibel'), (r'\bJosiah\b', 'Djossáia'), (r'\bBriggs\b', 'Brígs'),
       (r'\bDunn\b', 'Dân'), (r'\bAsh\b', 'Éch'), (r'\bElm\b', 'Élm'), (r'\bLane\b', 'Lêin'), (r'\bRoscoe\b', 'Róscou'),
       (r'\bJoyce\b', 'Djóis'), (r'\bWilly\b', 'Uíli'), (r'\bAda\b', 'Êida'), (r'\bKerr\b', 'Kér'), (r'\bLucy\b', 'Lúci'),
       (r'\bShift\b', 'Chíft'), (r'\bFord\b', 'Fórd'), (r'\bEllen\b', 'Élen'), (r'\bCreek\b', 'Crík')]
def tts_text(t):
    t = re.sub(r'<[^>]+>', '', t)
    t = re.sub(r'\$\s?(\d[\d.,]*)', r'\1 dólares', t)
    t = re.sub(r'\bSra\.', 'senhora', t); t = re.sub(r'\bSr\.', 'senhor', t)      # were spelled out letter by letter
    t = re.sub(r'(?<![\w.])\.(\d+)', r'ponto \1', t)                              # calibre .45
    t = t.replace('—', ', ').replace('–', ', ').replace('"', '').replace('“', '').replace('”', '').replace('\n', ' ')
    t = re.sub(r'\*[^*]*\*', '', t)            # stage directions
    for a, b in SAY: t = re.sub(a, b, t)
    return re.sub(r'\s+', ' ', t).strip()

from kokoro_onnx import Kokoro
K = Kokoro(A.model, A.voices)
def style(mix):
    return sum(K.get_voice_style(v) * w for v, w in mix.items()) / sum(mix.values())
styles = {k: style(v[0]) for k, v in P.items()}

def trim(s, sr, tail=.12):
    a = np.abs(s); thr = max(1e-3, a.max() * 0.02); nz = np.where(a > thr)[0]
    return s[max(0, nz[0] - int(sr * .03)):min(len(s), nz[-1] + int(sr * tail))] if len(nz) else s

# a real pause after each sentence and each hesitation, the way an actor breathes (Kokoro alone runs them together)
GAP = {'...': .40, '…': .40, '.': .28, '?': .24, '!': .16}
def segments(t):
    parts = [p for p in re.split(r'(?<=[.!?…])\s+', t) if p.strip()]
    return [(p, 0. if i == len(parts) - 1 else GAP['...'] if p.endswith(('...', '…')) else GAP.get(p[-1], .2))
            for i, p in enumerate(parts)]

def synth(text, preset, path):
    mix, speed, semi = P[preset]
    out, sr = [], 24000
    t = tts_text(text)
    short = len(t) < 45        # shouts and quick replies stay as in the first pass: one piece, the preset's speed
    for seg, gap in ([(t, 0.)] if short else segments(t)):
        s, sr = K.create(seg, voice=styles[preset], speed=speed * (1. if short else A.pace), lang='pt-br')
        out.append(trim(np.asarray(s, np.float32), sr, .06 if gap else .12))
        if gap: out.append(np.zeros(int(sr * gap), np.float32))
    s = np.concatenate(out)
    rms = np.sqrt(np.mean(s ** 2)) + 1e-9; s = s * (0.1 / rms)          # ~-20 dBFS
    s = np.concatenate([np.zeros(int(sr * .04), np.float32), s, np.zeros(int(sr * .08), np.float32)])
    with tempfile.NamedTemporaryFile(suffix='.raw', delete=False) as f: f.write(s.astype('<f4').tobytes()); raw = f.name
    af = 'highpass=f=75,acompressor=threshold=-18dB:ratio=2.5:attack=4:release=90,alimiter=limit=0.89'
    if abs(semi) > .05: af = 'rubberband=pitch=%.4f:formant=preserved,' % (2 ** (semi / 12.)) + af
    os.makedirs(os.path.dirname(path), exist_ok=True)
    subprocess.run(['ffmpeg', '-v', 'error', '-y', '-f', 'f32le', '-ar', str(sr), '-ac', '1', '-i', raw, '-af', af,
                    '-ar', '24000', '-ac', '1', '-c:a', 'libvorbis', '-q:a', '3', path], check=True)
    os.unlink(raw)

jobs, manifest, inv = [], {'lines': {}, 'speakers': {}, 'presets': sorted(P), 'civ_m': CIV_M, 'civ_f': CIV_F,
                           'crim': ['cr0', 'cr1', 'cr2'], 'police': ['po0', 'po1', 'pof0']}, []
for l in json.load(open(A.lines)):
    if not l['speaker'] or l['speaker'] in ('Ocorrencias', 'Balcão'): inv.append((l, None, 'sem falante identificado')); continue
    pr = preset_for(l['speaker']); manifest['speakers'][l['speaker']] = pr
    manifest['lines'][l['id']] = pr; jobs.append((l['text'], pr)); inv.append((l, pr, 'gerado'))
B = json.load(open(ROOT + '/barks.json'))
def bark(group, presets):
    for cat, arr in group.items():
        for t in arr:
            for p in presets: jobs.append((t, p))
bark(B['civ'], CIV_M + CIV_F)
for c in B['conv']:
    for t in c['lines']:
        for p in CIV_M + CIV_F: jobs.append((t, p))
bark(B['crim'], manifest['crim']); bark(B['police'], manifest['police'])
bark(B['harper'], ['harper']); bark(B['wes'], ['wes'])
only = set(x for x in A.only.split(',') if x)
keys = set(tuple(l.split('\t')) for l in open(A.keys, encoding='utf-8').read().splitlines() if l) if A.keys else None
done = 0
for i, (t, p) in enumerate(jobs):
    if only and p not in only: continue
    if keys is not None and (p, fnv(t)) not in keys: continue
    path = '%s/%s/%s.ogg' % (ROOT, p, fnv(t))
    if os.path.exists(path) and not A.force and keys is None: continue
    try: synth(t, p, path); done += 1
    except Exception as e: print('FAIL', p, t[:50], e, flush=True)
    if done % 50 == 0: print(done, '/', len(jobs), flush=True)
# runtime manifest (plain text, read by Audio/Voice.cs): L id preset · S speaker preset · B group cat text · C when line|line…
with open(ROOT + '/manifest.txt', 'w', encoding='utf-8') as f:
    for k in ('civ_m', 'civ_f', 'crim', 'police'): f.write('P\t%s\t%s\n' % (k, ','.join(manifest[k])))
    for k, v in sorted(manifest['lines'].items()):
        if os.path.exists('%s/%s/%s.ogg' % (ROOT, v, k)): f.write('L\t%s\t%s\n' % (k, v))
    for k, v in sorted(manifest['speakers'].items()): f.write('S\t%s\t%s\n' % (k, v))
    for g in ('civ', 'crim', 'police', 'harper', 'wes'):
        for cat, arr in B[g].items():
            for t in arr: f.write('B\t%s\t%s\t%s\n' % (g, cat, t))
    for c in B['conv']: f.write('C\t%s\t%s\n' % (c['when'], '|'.join(c['lines'])))
if A.inventory:
    with open(A.inventory, 'w') as f:
        f.write('# Inventário de falas dubladas\n\nGerado por `Tools/voice/gen_voice.py`. Arquivo: `Resources/Voice/<voz>/<id>.ogg`.\n\n')
        f.write('| id | personagem | voz | tipo | contexto (arquivo) | estado | texto |\n|---|---|---|---|---|---|---|\n')
        for l, pr, st in inv:
            f.write('| %s | %s | %s | %s | %s | %s | %s |\n' % (l['id'], l['speaker'] or '?', pr or '-', l['kind'], l['file'], st, l['text'].replace('|', '/').replace('\n', ' ')))
print('generated', done, 'jobs', len(jobs))
