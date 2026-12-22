"""Second dubbing pass for THE LAST COUNTY with ElevenLabs (pilot first, then batches).

The clip ids do not change: every clip is still Resources/Voice/<preset>/<fnv(original text)>.ogg, so the Unity side
(Audio/Voice.cs, manifest.txt, subtitles, lip sync) stays exactly as it is. Delivery tags such as [sighs] go only into
the text sent to the API, never into the key or the subtitle.

API key: read from the environment variable ELEVENLABS_API_KEY, never from a file in the repository.

  python3 gen_eleven.py check                         # subscription, credits left, models (no generation)
  python3 gen_eleven.py library [--accent brazilian]  # lists shared pt voices into eleven_out/library.tsv
  python3 gen_eleven.py design --preset harper        # Voice Design: 3 previews of an original voice (eleven_out/design/)
  python3 gen_eleven.py save --preset harper --generated-id ID   # keeps one preview as a voice; id goes into eleven_cast.json
  python3 gen_eleven.py pilot [--dry-run]             # the 20-30 pilot lines, next to the current Kokoro take
  python3 gen_eleven.py batch [--presets a,b] [--limit N] [--budget CHARS] [--workers 3] [--dry-run]
  python3 gen_eleven.py apply [--presets a,b]         # copies approved clips from eleven_out/clips into Resources/Voice

Everything generated stays in Tools/voice/eleven_out/ (ignored by git) until `apply`. A ledger (eleven_out/ledger.tsv)
records every clip: key, preset, characters, status, attempts, error; a rerun only does what is missing or failed.
"""
import os, sys, re, json, time, base64, argparse, subprocess, tempfile, threading, urllib.request, urllib.error, shutil
from concurrent.futures import ThreadPoolExecutor
HERE = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, HERE)
from extract_lines import fnv
REPO = os.path.abspath(os.path.join(HERE, '../..'))
RES = os.path.join(REPO, 'Assets/TheLastCounty/Resources/Voice')
OUT = os.path.join(HERE, 'eleven_out')
API = 'https://api.elevenlabs.io'
CAST = json.load(open(os.path.join(HERE, 'eleven_cast.json'), encoding='utf-8'))

ap = argparse.ArgumentParser()
ap.add_argument('cmd', choices=['check', 'library', 'design', 'save', 'pilot', 'batch', 'apply'])
ap.add_argument('--preset'); ap.add_argument('--generated-id'); ap.add_argument('--presets', default='')
ap.add_argument('--accent', default='brazilian'); ap.add_argument('--model', default=CAST.get('model', 'eleven_v3'))
ap.add_argument('--limit', type=int, default=0); ap.add_argument('--budget', type=int, default=0)
ap.add_argument('--workers', type=int, default=3); ap.add_argument('--dry-run', action='store_true')
ap.add_argument('--force', action='store_true')
ap.add_argument('--reserve', type=int, default=300, help='credits left untouched; the batch stops before going below')
ap.add_argument('--priority', default='', help='file order for story lines, comma-separated name fragments (barks first)')
A = ap.parse_args()


def key():
    k = os.environ.get('ELEVENLABS_API_KEY', '')
    if not k: sys.exit('ELEVENLABS_API_KEY não está definida no ambiente.')
    return k


def call(method, path, body=None, raw=False, tries=5):
    """One API call with retries for 429/5xx/network errors. Returns bytes (raw) or parsed JSON."""
    data = json.dumps(body).encode() if body is not None else None
    for a in range(tries):
        req = urllib.request.Request(API + path, data=data, method=method,
                                     headers={'xi-api-key': key(), 'Content-Type': 'application/json', 'Accept': '*/*'})
        try:
            with urllib.request.urlopen(req, timeout=120) as r:
                b = r.read()
                return b if raw else json.loads(b or b'{}')
        except urllib.error.HTTPError as e:
            msg = e.read()[:400].decode('utf-8', 'replace')
            if e.code in (429, 500, 502, 503, 504) and a < tries - 1:
                time.sleep(min(60, 2 ** a * 3)); continue
            raise RuntimeError('HTTP %d %s' % (e.code, msg))
        except (urllib.error.URLError, TimeoutError) as e:
            if a < tries - 1: time.sleep(2 ** a * 3); continue
            raise RuntimeError(str(e))


# ---- what to say: the same clip set as gen_voice.py, read back from the runtime manifest ----
def jobs():
    """[(text, preset, kind, category)], deduplicated by (preset, key). Story text comes from a fresh extraction."""
    man = open(os.path.join(RES, 'manifest.txt'), encoding='utf-8').read().splitlines()
    spk, pal, barks, convs, ids = {}, {}, [], [], set()
    for ln in man:
        f = ln.split('\t')
        if f[0] == 'S': spk[f[1]] = f[2]
        elif f[0] == 'P': pal[f[1]] = f[2].split(',')
        elif f[0] == 'L': ids.add((f[2], f[1]))
        elif f[0] == 'B': barks.append((f[1], f[2], f[3]))
        elif f[0] == 'C': convs.append((f[1], f[2].split('|')))
    tmp = os.path.join(tempfile.mkdtemp(), 'lines.json')
    subprocess.run([sys.executable, os.path.join(HERE, 'extract_lines.py'), tmp], check=True, stdout=subprocess.DEVNULL)
    out, seen = [], set()
    def add(t, p, kind, cat):
        k = (p, fnv(t))
        if k not in seen: seen.add(k); out.append((t, p, kind, cat))
    for l in json.load(open(tmp, encoding='utf-8')):
        p = spk.get(l['speaker'] or '')
        if p and (p, fnv(l['text'])) in ids: add(l['text'], p, l['kind'], 'file:' + l.get('file', ''))
    groups = {'civ': pal['civ_m'] + pal['civ_f'], 'crim': pal['crim'], 'police': pal['police'], 'harper': ['harper'], 'wes': ['wes']}
    for g, cat, t in barks:
        for p in groups[g]: add(t, p, 'bark', g + '/' + cat)
    for when, lines in convs:
        for t in lines:
            for p in groups['civ']: add(t, p, 'bark', 'conv/' + when)
    return out


def api_text(t, tags=''):
    """Text for the synthesizer: rich text and stage directions out, money spelled, optional respelling and tags."""
    t = re.sub(r'<[^>]+>', '', t)
    t = re.sub(r'\$\s?(\d[\d.,]*)', r'\1 dólares', t)
    t = re.sub(r'\*[^*]*\*', '', t).replace('\n', ' ')
    for a, b in CAST.get('say', {}).items(): t = re.sub(r'\b%s\b' % re.escape(a), b, t)
    t = re.sub(r'\s+', ' ', t).strip()
    if t.startswith('(') and t.endswith(')'): t = t[1:-1].strip()      # inner thought written in brackets on screen
    return (tags + ' ' + t).strip() if tags else t


def auto_tags(t, kind, cat):
    """A light direction for lines without a hand-written one (tags are English, as v3 expects)."""
    for k, v in CAST.get('direction', {}).items():
        if cat.startswith(k): return v
    if kind == 'thought' or (t.startswith('(') and t.endswith(')')): return CAST['direction_default'].get('thought', '')
    if t.rstrip().endswith('!'): return CAST['direction_default'].get('exclaim', '')
    return ''


def synth(text, preset, dest, tags=''):
    v = CAST['voices'].get(preset, {})
    vid = v.get('voice_id', '')
    if not vid: raise RuntimeError('voz sem voice_id em eleven_cast.json: ' + preset)
    body = {'text': api_text(text, tags), 'model_id': A.model, 'language_code': 'pt',
            'voice_settings': {'stability': v.get('stability', 0.5), 'similarity_boost': v.get('similarity', 0.75),
                               'style': v.get('style', 0.3), 'use_speaker_boost': True}}
    try: mp3 = call('POST', '/v1/text-to-speech/%s?output_format=mp3_44100_128' % vid, body, raw=True)
    except RuntimeError as e:
        if 'language_code' not in str(e): raise
        body.pop('language_code'); mp3 = call('POST', '/v1/text-to-speech/%s?output_format=mp3_44100_128' % vid, body, raw=True)
    os.makedirs(os.path.dirname(dest), exist_ok=True)
    with tempfile.NamedTemporaryFile(suffix='.mp3', delete=False) as f: f.write(mp3); src = f.name
    # trim the edges, -18 LUFS dialogue loudness, mono 32 kHz Vorbis (same folder layout and name as the Kokoro clips)
    af = ('silenceremove=start_periods=1:start_threshold=-50dB:start_silence=0.03,areverse,'
          'silenceremove=start_periods=1:start_threshold=-50dB:start_silence=0.12,areverse,'
          'highpass=f=70,loudnorm=I=-18:TP=-1.5:LRA=11')
    subprocess.run(['ffmpeg', '-v', 'error', '-y', '-i', src, '-af', af, '-ar', '32000', '-ac', '1',
                    '-c:a', 'libvorbis', '-q:a', '4', dest], check=True)
    os.unlink(src)
    return len(body['text'])


def save_cast():
    with open(os.path.join(HERE, 'eleven_cast.json'), 'w', encoding='utf-8') as f:
        json.dump(CAST, f, ensure_ascii=False, indent=1); f.write('\n')


if A.cmd == 'check':
    s = call('GET', '/v1/user/subscription')
    print('plano:', s.get('tier'), '| caracteres usados:', s.get('character_count'), 'de', s.get('character_limit'),
          '| renova em:', time.strftime('%Y-%m-%d', time.gmtime(s.get('next_character_count_reset_unix', 0))))
    for m in call('GET', '/v1/models'):
        langs = [l.get('language_id') for l in m.get('languages', [])]
        if 'pt' in langs or 'por' in langs:
            print(' modelo', m['model_id'], '| custo/char', m.get('token_cost_factor', m.get('character_cost_multiplier', '?')),
                  '| máx. chars', m.get('maximum_text_length_per_request', '?'))
    need = sum(len(api_text(t)) for t, *_ in jobs())
    print('caracteres de todas as falas (sem tags):', need)

elif A.cmd == 'library':
    os.makedirs(OUT, exist_ok=True)
    rows, page = [], 0
    while page < 5:
        r = call('GET', '/v1/shared-voices?page_size=100&language=pt&accent=%s&page=%d' % (A.accent, page))
        for v in r.get('voices', []):
            rows.append([v.get('voice_id'), v.get('name'), v.get('gender'), v.get('age'), v.get('accent'), v.get('descriptive'),
                         v.get('use_case'), str(v.get('usage_character_count_1y', '')), v.get('preview_url')])
        if not r.get('has_more'): break
        page += 1
    with open(os.path.join(OUT, 'library.tsv'), 'w', encoding='utf-8') as f:
        f.write('voice_id\tnome\tgênero\tidade\tsotaque\tdescrição\tuso\tchars_1a\tprévia\n')
        for row in rows: f.write('\t'.join(str(x or '') for x in row) + '\n')
    print(len(rows), 'vozes em', os.path.join(OUT, 'library.tsv'))

elif A.cmd == 'design':
    v = CAST['voices'][A.preset]
    r = call('POST', '/v1/text-to-voice/design', {'voice_description': v['design'], 'model_id': CAST.get('design_model', 'eleven_ttv_v3'),
                                                   'text': v.get('design_text') or CAST['design_text']})
    d = os.path.join(OUT, 'design', A.preset); os.makedirs(d, exist_ok=True)
    for i, pv in enumerate(r.get('previews', [])):
        open(os.path.join(d, '%d_%s.mp3' % (i, pv['generated_voice_id'])), 'wb').write(base64.b64decode(pv['audio_base_64']))
        print(A.preset, i, pv['generated_voice_id'])

elif A.cmd == 'save':
    v = CAST['voices'][A.preset]
    r = call('POST', '/v1/text-to-voice', {'voice_name': 'TLC ' + A.preset, 'voice_description': v['design'][:1000],
                                           'generated_voice_id': A.generated_id})
    v['voice_id'] = r['voice_id']; v['source'] = 'Voice Design'; save_cast()
    print(A.preset, '->', r['voice_id'])

elif A.cmd == 'pilot':
    P = json.load(open(os.path.join(HERE, 'eleven_pilot.json'), encoding='utf-8'))
    d = os.path.join(OUT, 'pilot'); os.makedirs(d, exist_ok=True)
    total = 0
    rows = []
    for i, e in enumerate(P, 1):
        k = fnv(e['text']); old = os.path.join(RES, e['preset'], k + '.ogg')
        n = len(api_text(e['text'], e.get('tags', ''))); total += n
        name = '%02d_%s_%s' % (i, e['preset'], k)
        rows.append((name, e, os.path.exists(old)))
        if A.dry_run: continue
        if os.path.exists(old): shutil.copy(old, os.path.join(d, name + '_kokoro.ogg'))
        dest = os.path.join(d, name + '_eleven.ogg')
        if os.path.exists(dest) and not A.force: continue
        try: synth(e['text'], e['preset'], dest, e.get('tags', ''))
        except Exception as ex: print('FALHA', name, ex)
    with open(os.path.join(d, 'PILOTO.md'), 'w', encoding='utf-8') as f:
        f.write('# Piloto ElevenLabs (%s)\n\n| arquivo | voz | contexto | direção | Kokoro existe | texto |\n|---|---|---|---|---|---|\n' % A.model)
        for name, e, ok in rows:
            f.write('| %s | %s | %s | %s | %s | %s |\n' % (name, e['preset'], e.get('note', ''), e.get('tags', ''), 'sim' if ok else 'NÃO', e['text']))
    print(len(P), 'falas,', total, 'caracteres', '(simulação)' if A.dry_run else '')

elif A.cmd in ('batch', 'apply'):
    only = set(x for x in A.presets.split(',') if x)
    J = [j for j in jobs() if not only or j[1] in only]
    ledger_p = os.path.join(OUT, 'ledger.tsv'); os.makedirs(OUT, exist_ok=True)
    ledger = {}
    if os.path.exists(ledger_p):
        for ln in open(ledger_p, encoding='utf-8').read().splitlines()[1:]:
            f = ln.split('\t'); ledger[(f[1], f[0])] = f
    if A.cmd == 'apply':
        # the pilot takes and every batch clip marked ok replace the Kokoro clip of the same id; the rest stays Kokoro
        src_of = {}
        for i, e in enumerate(json.load(open(os.path.join(HERE, 'eleven_pilot.json'), encoding='utf-8')), 1):
            f = os.path.join(OUT, 'pilot', '%02d_%s_%s_eleven.ogg' % (i, e['preset'], fnv(e['text'])))
            if os.path.exists(f): src_of[(e['preset'], fnv(e['text']))] = f
        for (p, k), row in ledger.items():
            f = os.path.join(OUT, 'clips', p, k + '.ogg')
            if row[3] == 'ok' and os.path.exists(f): src_of[(p, k)] = f
        n = 0
        for t, p, *_ in J:
            f = src_of.get((p, fnv(t)))
            if f: os.makedirs(os.path.join(RES, p), exist_ok=True); shutil.copy(f, os.path.join(RES, p, fnv(t) + '.ogg')); n += 1
        print('ElevenLabs em Resources/Voice:', n, 'de', len(J))
        # 22/12/2026: the Kokoro takes sounded robotic next to ElevenLabs, so they leave the game (the line stays as a
        # subtitle) and are kept out of the build in Tools/voice/kokoro_provisional/, same layout, should they be wanted again
        KEEP = os.path.join(HERE, 'kokoro_provisional'); moved = 0
        for p in sorted(os.listdir(RES)):
            d = os.path.join(RES, p)
            if not os.path.isdir(d): continue
            for fn in sorted(os.listdir(d)):
                if not fn.endswith('.ogg') or (p, fn[:-4]) in src_of: continue
                os.makedirs(os.path.join(KEEP, p), exist_ok=True)
                for ext in ('', '.meta'):
                    if os.path.exists(os.path.join(d, fn + ext)): shutil.move(os.path.join(d, fn + ext), os.path.join(KEEP, p, fn + ext))
                moved += 1
        print('Kokoro retirado do jogo (guardado em Tools/voice/kokoro_provisional):', moved)
        # status list: which clip is final-quality and which is still the provisional Kokoro take
        speaker = {}
        for ln in open(os.path.join(RES, 'manifest.txt'), encoding='utf-8').read().splitlines():
            f = ln.split('\t')
            if f[0] == 'S': speaker.setdefault(f[2], []).append(f[1])
        allJ = jobs(); el = [j for j in allJ if (j[1], fnv(j[0])) in src_of]
        by = {}
        for t, p, *_ in allJ: by.setdefault(p, [0, 0, 0])[0 if (p, fnv(t)) in src_of else 1] += 1; by[p][2] += len(t) if (p, fnv(t)) not in src_of else 0
        with open(os.path.join(REPO, 'docs/TECHNICAL/VOICE_STATUS.md'), 'w', encoding='utf-8') as f:
            f.write('# Estado da dublagem\n\nGerado por `Tools/voice/gen_eleven.py apply`. **ElevenLabs** = take definitivo de qualidade, '
                    'gerado no **plano Free** (sem licença comercial; exige crédito ao ElevenLabs): precisa ser regerado num plano pago '
                    'antes de qualquer uso comercial. **Sem voz** = a fala aparece só na legenda até ganhar o take ElevenLabs: o Kokoro provisório '
                    'soava robótico e saiu do jogo (22/12/2026); os arquivos ficam em `Tools/voice/kokoro_provisional/`, fora do build. '
                    'O id do arquivo é o mesmo nos dois casos.\n\n')
            f.write('ElevenLabs: %d de %d clipes. Faltam %d.\n\n| voz | personagens | ElevenLabs | sem voz (falta) | caracteres que faltam |\n|---|---|---|---|---|\n'
                    % (len(el), len(allJ), len(allJ) - len(el)))
            for p, (a_, b_, c_) in sorted(by.items(), key=lambda x: -x[1][0]):
                f.write('| %s | %s | %d | %d | %d |\n' % (p, ', '.join(speaker.get(p, [])[:4]) or '(falas ambientes)', a_, b_, c_))
            f.write('\n## Falas por clipe\n\n| voz | id | fonte | contexto | texto |\n|---|---|---|---|---|\n')
            for t, p, kind, cat in allJ:
                f.write('| %s | %s | %s | %s | %s |\n' % (p, fnv(t), 'ElevenLabs (Free)' if (p, fnv(t)) in src_of else 'sem voz (legenda)',
                                                     cat[5:] if cat.startswith('file:') else cat or kind, t.replace('|', '/').replace('\n', ' ')))
        sys.exit(0)
    pilot = set()
    for e in json.load(open(os.path.join(HERE, 'eleven_pilot.json'), encoding='utf-8')): pilot.add((e['preset'], fnv(e['text'])))
    todo = [j for j in J if (j[1], fnv(j[0])) not in pilot and (A.force or ledger.get((j[1], fnv(j[0])), [''] * 4)[3] != 'ok')]
    if A.priority:
        order = [x for x in A.priority.split(',') if x]
        def rank(j):
            if j[2] == 'bark': return -1
            f = j[3][5:] if j[3].startswith('file:') else ''
            return next((i for i, o in enumerate(order) if o in f), len(order))
        todo.sort(key=rank)          # stable: keeps the source order inside each block
    if A.limit: todo = todo[:A.limit]
    chars = sum(len(api_text(t, auto_tags(t, k, c))) for t, p, k, c in todo)
    print('falas:', len(J), '| a gerar:', len(todo), '| caracteres:', chars)
    if A.budget and chars > A.budget and not A.reserve: sys.exit('acima do orçamento (--budget %d); use --limit ou --presets' % A.budget)
    missing = sorted(set(p for _, p, *_ in todo if not CAST['voices'].get(p, {}).get('voice_id')))
    if missing: sys.exit('vozes sem voice_id: ' + ', '.join(missing))
    if A.dry_run: sys.exit(0)
    def credits_left():
        s = call('GET', '/v1/user/subscription'); return s.get('character_limit', 0) - s.get('character_count', 0)
    left0 = credits_left(); print('créditos restantes:', left0, '| reserva:', A.reserve)
    lock = threading.Lock(); done = [0, 0]; budget = {'left': left0, 'since': 0, 'stopped': 0}
    def work(j):
        t, p, kind, cat = j; k = fnv(t); err, n, st = '', 0, 'ok'
        prev = ledger.get((p, k), [k, p, '0', '', '0', ''])
        need = len(api_text(t, auto_tags(t, kind, cat)))
        with lock:
            # worst case one credit per character sent; re-read the real balance every 10 clips
            if budget['since'] >= 10: budget['left'] = credits_left(); budget['since'] = 0
            if budget['left'] - need < A.reserve: budget['stopped'] += 1; return
            budget['left'] -= need; budget['since'] += 1
        try: n = synth(t, p, os.path.join(OUT, 'clips', p, k + '.ogg'), auto_tags(t, kind, cat))
        except Exception as e: st, err = 'falha', str(e).replace('\t', ' ').replace('\n', ' ')[:300]
        with lock:
            ledger[(p, k)] = [k, p, str(n), st, str(int(prev[4] or 0) + 1), err]
            done[0 if st == 'ok' else 1] += 1
            if sum(done) % 25 == 0 or st != 'ok':
                print('ok', done[0], 'falhas', done[1], '/', len(todo), ('| ' + p + ' ' + err[:120]) if err else '', flush=True)
                with open(ledger_p, 'w', encoding='utf-8') as f:
                    f.write('key\tpreset\tchars\tstatus\ttentativas\terro\n')
                    for row in ledger.values(): f.write('\t'.join(row) + '\n')
    with ThreadPoolExecutor(max(1, A.workers)) as ex: list(ex.map(work, todo))
    with open(ledger_p, 'w', encoding='utf-8') as f:
        f.write('key\tpreset\tchars\tstatus\ttentativas\terro\n')
        for row in ledger.values(): f.write('\t'.join(row) + '\n')
    print('fim: ok', done[0], 'falhas', done[1], '| parados pela reserva', budget['stopped'], '| créditos restantes', credits_left(), '| ledger', ledger_p)
