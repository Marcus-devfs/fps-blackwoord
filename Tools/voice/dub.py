"""Final dubbing of THE LAST COUNTY with ElevenLabs on a paid plan (commercial licence): one plan, one ledger.

  python3 dub.py plan                                  # writes dub_plan.tsv: every clip, its voice and its direction (free)
  python3 dub.py record [--voices harper,ruth] [--blocks 1,2] [--budget CREDITS] [--limit N] [--dry-run]
  python3 dub.py apply                                 # recorded clips into Resources/Voice, manifest.txt, VOICE_STATUS.md (free)

The plan comes from audit_lines.collect() (every spoken line of the C# sources), then:
  * lines without a named speaker get one (motorist, victim, resident), so that no woman speaks with a man's voice;
  * lines many people can say are recorded with one male and one female voice (greetings: every civilian voice once);
  * characters with their own voice are in eleven_cast.json ("people"); the others share the civilian palette by name.
Clips keep their id: Resources/Voice/<voice>/<fnv(text)>.ogg. What the API reads (numbers spelled out, delivery tags) never
changes the subtitle. API key from ELEVENLABS_API_KEY. The ledger (dub_ledger.tsv) keeps the real cost of each
clip, read from the Character-Cost header; a rerun only records what is missing.
"""
import os, sys, re, json, time, argparse, subprocess, tempfile, threading, urllib.request, urllib.error, collections, shutil
from concurrent.futures import ThreadPoolExecutor
HERE = os.path.dirname(os.path.abspath(__file__)); sys.path.insert(0, HERE)
from extract_lines import fnv
REPO = os.path.abspath(os.path.join(HERE, '../..')); RES = os.path.join(REPO, 'Assets/TheLastCounty/Resources/Voice')
OUT = os.path.join(HERE, 'eleven_out'); CLIPS = os.path.join(OUT, 'paid'); PLAN = os.path.join(HERE, 'dub_plan.tsv'); LEDGER = os.path.join(HERE, 'dub_ledger.tsv')
CAST = json.load(open(os.path.join(HERE, 'eleven_cast.json'), encoding='utf-8'))
CIV_M, CIV_F, CRIM, POLICE = ['cm0', 'cm1', 'cm2', 'cm3'], ['cf0', 'cf1', 'cf2'], ['cr0', 'cr1', 'cr2'], ['po0', 'po1', 'pof0']
PEOPLE = CAST['people']                       # name -> voice, for everyone whose voice is not the plain hash of the name
WOMEN = [k for k, v in CAST['voices'].items() if v.get('sex') == 'f']

# ---------------------------------------------------------------- who says the lines that carry no name
OWNERS = [(r'^(Graças a Deus alguém parou! O motor|Se passar pela oficina do Dutch)', 'Marla Jensen'), (r'^(Tudo bem, policial|O Dutch já mandou)', 'Wade Pruitt'),
          (r'^(Vou para Ashford\. Mas|Dizem que esse vale)', 'Eli Sato'), (r'^(Desculpa a bagunça|Se for passar, vai devagar)', 'Jodie Miller'),
          (r'^(O estepe está bom|Se tiver força no braço)', 'Diane Kessler'), (r'^Ele freou do nada', 'Glen Marsh'), (r'^Fala para ele que seta', 'Doug Fenner'),
          (r'^(A trava da porta abriu|Já tirei metade)', 'Arlo Finn'), (r'^(Farol queimado|Se vir uma van sem placa)', 'Agente Colby'), (r'^Era só um farol', 'Vic Tremont'),
          (r'^(Obrigado de novo|Torci o pé|Se tiver alguma coisa para enfaixar|Estou andando desde|Você não teria alguma)', 'Tom Becker'),
          (r'^(Meu cachorro correu|Se vir um vira-lata|"Se eu achar o Biscoito)', 'Nora Pike'), (r'^"Deus lhe pague\. Já consigo', 'Tom Becker'),
          (r'^(Boa tarde\. Está caçando|Fala, investigador\. Dia bom)', 'Wes Hadley'),
          (r'^(Carne chega|Se quiser costela)', 'Frank Delaney'), (r'^(Tô reformando a varanda|Prego, serrote)', 'Roy Tanner'), (r'^(O café do Copper|Anoto os pedidos)', 'Owen Park'),
          (r'^(O cinema fechou, mas|Movimento estranho)', 'Andre Wallace'), (r'^(Fórum só abre|O juiz Pike chega)', 'Loretta Banks'), (r'^(Estou de passagem|Vim fotografar)', 'Claire Dunmore'),
          (r'^(Correspondência pra|Conheço cada caixa)', 'Mel Tucker'), (r'^(O seu Walt me paga|Cerca caída é o que)', 'Hector Ruiz'), (r'^(A Mae não para|Se for falar com a Mae)', 'Carol Brennan'),
          (r'^Perdi a chave! Já estou', 'Homem de casaco escuro'), (r'^Pega ladrão', 'Cora Bissett'), (r'^Está certo, investigador\. Mas ele', 'Leon Vickers'),
          (r'^Ellie: "', 'Ellie Mae (andarilha)'), (r'^Pra viagem ou', 'Irene Haskell'), (r'^Fiado não', 'Nell Carver'), (r'^Pão de ontem', 'Peggy Lane'), (r'^O Sal cuida do bar', 'Owen Park')]
# lines more than one person can say: (pattern, voices of each line in turn)
MF = lambda i: [CIV_M[i % 4], CIV_F[i % 3]]
SHARED = [(r'^(Obrigado, investigador\. De verdade|Você viu tudo e não fez|Por favor\.\.\. faça|Você salvou o meu dia|Obrigado\.\.\. Eu não ia esquecer|Briga de bar|O meu carro!|Levaram tudo|Obrigado\. Eu me viro)', lambda i: ['cm1', 'cf2']),
          (r'^(Ei, investigador! Ouvi|Foi você que parou|Contaram no bar)', MF), (r'^Investigador! Aqui você é sempre', lambda i: ['cm1', 'cf0', 'cf1']), (r'^Bomba é self', lambda i: ['cm1', 'cm2']), (r'^Hambúrguer na chapa', lambda i: ['cf0', 'cm3']), (r'^Boa tarde\.$', MF)]
SKIP = [r'^\[R\]', r'^[a-zà-ú :.]', r'^\. ', r' $']           # interface text and pieces of sentences built at run time
GREET = 'World/CountyLife.cs'

HOURS = 'zero uma duas três quatro cinco seis sete oito nove dez onze doze treze catorze quinze dezesseis dezessete dezoito dezenove vinte vinte-e-uma vinte-e-duas vinte-e-três'.split()
UNITS = 'zero um dois três quatro cinco seis sete oito nove dez onze doze treze catorze quinze dezesseis dezessete dezoito dezenove'.split(); TENS = 'vinte trinta quarenta cinquenta'.split()
def small(n): n = int(n); return UNITS[n] if n < 20 else TENS[n // 10 - 2] + (' e ' + UNITS[n % 10] if n % 10 else '')
def hour(m):
    h, mi = int(m.group(1)), m.group(2); w = 'meia-noite' if h == 0 else HOURS[h].replace('-', ' ')
    return w + (' e ' + small(mi) if mi and int(mi) else '' if h == 0 else ' horas')
def api_text(t, voice, tag):
    """What the synthesizer reads: no markup, times and calibres spelled out, thanks in the speaker's gender."""
    t = re.sub(r'<[^>]+>', '', t); t = re.sub(r'\*[^*]*\*', '', t).replace('\n', ' '); t = re.sub(r'^Ellie: ', '', t)
    t = re.sub(r'\$\s?(\d[\d.,]*)', r'\1 dólares', t); t = re.sub(r'\b(\d{1,2})h(\d\d)?\b', hour, t)
    t = t.replace('.30-06', 'trinta zero seis').replace('.38', 'trinta e oito').replace('.45', 'quarenta e cinco').replace('munição .30', 'munição ponto trinta').replace('Munição .30', 'Munição ponto trinta')
    t = t.replace('Dep. 3', 'Depósito 3').replace('nº', 'número').replace('Sra.', 'Senhora').replace('Sr.', 'Senhor')
    if voice in WOMEN: t = re.sub(r'\b([Oo])brigado\b', r'\1brigada', t)
    for a, b in CAST.get('say', {}).items(): t = re.sub(r'\b%s\b' % re.escape(a), b, t)
    t = re.sub(r'\s+', ' ', t).strip()
    if t[:1] + t[-1:] in ('()', '""') and t.count('"') in (0, 2): t = t[1:-1].strip()
    return (tag + ' ' + t).strip()
PILOT = {fnv(e['text']): e.get('tags', '') for e in json.load(open(os.path.join(HERE, 'eleven_pilot.json'), encoding='utf-8'))}   # directions already approved by ear
def tag_of(t, kind, cat):
    if fnv(t) in PILOT: return PILOT[fnv(t)]
    for k, v in CAST['direction'].items():
        if cat.startswith(k): return v
    return CAST['direction_default'].get('thought', '') if kind == 'thought' or t.startswith('(') and t.endswith(')') else ''

def voice_of(name, female):
    if name in PEOPLE: return PEOPLE[name]
    pool = CIV_F if female(name) else CIV_M
    return pool[int(fnv(name), 16) % len(pool)]

BLOCK = {'Harper (diálogos)': 1, 'Pensamentos do protagonista': 1, 'Ruth': 2, 'Personagens principais': 2, 'Campanha (demais personagens)': 3, 'Combate': 4, 'Criminosos': 4, 'Policiais': 4, 'Facções': 4,
         'Comerciantes': 5, 'Eventos dinâmicos': 5, 'Moradores': 6, 'Reações': 6, 'Conversas ambientais': 6}
def plan():
    sys.argv = sys.argv[:1]; import audit_lines as Q
    rows, seen, count = [], set(), collections.Counter()
    def add(r, voices, who, cat=None):
        for v in voices:
            if (v, r['id']) in seen: continue
            seen.add((v, r['id'])); tx = api_text(r['text'], v, tag_of(r['text'], r['kind'], r['dir']))
            c = cat or r['cat']; rows.append([str(BLOCK[c]), r['id'], v, who, c, r['file'], str(len(tx)), tx, r['text'].replace('\n', '\\n')])
    first = {}                                       # shared lines: once per text, not once per audited voice
    for r in Q.collect():
        t = r['text']
        if r['status'] == 'variavel' or any(re.search(p, t) for p in SKIP) and r['kind'] != 'bark' and not t.startswith('('): continue
        if r['use'] == 'geral':
            if r['id'] in first: continue
            first[r['id']] = 1
            if r['file'] == GREET: i = count['g']; count['g'] += 1; add(r, [['cm0', 'cm3', 'cf0'], ['cm1', 'cf1'], ['cm2', 'cf2']][i % 3], '(saudação)'); continue
            g = r['dir'].split('/')[0]; i = count[r['dir']]; count[r['dir']] += 1
            if g in ('crim', 'police'): pool = CRIM if g == 'crim' else POLICE; add(r, [pool[i % 3], pool[(i + 1) % 3]], '(' + g + ')')
            else: add(r, MF(i), '(' + g + ')')
            continue
        sh = next(((k, f) for k, (p, f) in enumerate(SHARED) if re.search(p, t)), None)
        if sh: i = count[sh[0]]; count[sh[0]] += 1; add(r, sh[1](i), '(qualquer um)', 'Eventos dinâmicos' if r['cat'] == 'Comerciantes' and 'Living' in r['file'] else None); continue
        who = next((n for p, n in OWNERS if re.search(p, t)), None) or r['speaker']
        if who == '(morador de Blackwood)': i = count['rb']; count['rb'] += 1; add(r, ['cm1'] if 'minha mulher' in t else ['cm1', ['cf0', 'cf1'][i % 2]], who); continue
        if who == '(morador de Ashford)': i = count['ra']; count['ra'] += 1; add(r, ['cf' + str(i % 3)] if 'minha vizinha' in t and 0 else MF(i), who); continue
        if who == '(morador)': i = count['mv']; count['mv'] += 1; add(r, MF(i), who); continue
        if who == '(bandido)': add(r, ['cr2'], who); continue
        if who.startswith('('): v = {'(harper)': 'harper', '(wes)': 'wes'}.get(who) or sys.exit('sem dono: %s %s' % (who, t))
        else: v = 'harper' if who == 'Harper' else voice_of(who, Q.female)
        add(r, [v], who, 'Eventos dinâmicos' if who == 'Ellie Mae (andarilha)' else None)
    rows.sort(key=lambda r: (int(r[0]), r[2] != 'harper', r[4], r[2]))
    with open(PLAN, 'w', encoding='utf-8') as f:
        f.write('bloco\tid\tvoz\tquem\tcategoria\tarquivo\tcaracteres\ttexto_api\ttexto\n')
        for r in rows: f.write('\t'.join(x.replace('\t', ' ') for x in r) + '\n')
    return rows
def load(): return [l.split('\t') for l in open(PLAN, encoding='utf-8').read().split('\n')[1:] if l]
def ledger():
    L = {}
    if os.path.exists(LEDGER):
        for l in open(LEDGER, encoding='utf-8').read().split('\n')[1:]:
            f = l.split('\t')
            if len(f) >= 6: L[(f[0], f[1])] = f            # voice, id, chars, credits, seconds, status[, error]
    return L

def key(): return os.environ.get('ELEVENLABS_API_KEY') or sys.exit('ELEVENLABS_API_KEY não está definida no ambiente.')
def tts(voice, text):
    v = CAST['voices'][voice]
    body = {'text': text, 'model_id': v.get('model', CAST['model']), 'language_code': 'pt', 'voice_settings': {'stability': v.get('stability', .5), 'similarity_boost': v.get('similarity', .8), 'style': v.get('style', .35), 'use_speaker_boost': True}}
    for a in range(6):
        req = urllib.request.Request('https://api.elevenlabs.io/v1/text-to-speech/%s?output_format=mp3_44100_128' % v['voice_id'], data=json.dumps(body).encode(), headers={'xi-api-key': key(), 'Content-Type': 'application/json'})
        try:
            with urllib.request.urlopen(req, timeout=120) as r: return r.read(), int(r.headers.get('Character-Cost') or 0)
        except urllib.error.HTTPError as e:
            msg = e.read()[:300].decode('utf-8', 'replace')
            if e.code == 429 or e.code >= 500: time.sleep(min(45, 3 * 2 ** a)); continue
            raise RuntimeError('HTTP %d %s' % (e.code, msg))
        # a dropped connection is not retried here: the clip may have been charged. It is marked and recorded on the next run
    raise RuntimeError('sem resposta depois de 6 tentativas')
def master(mp3, dest, pitch=1.):
    """Edges trimmed, dialogue loudness, mono 32 kHz Vorbis: the same treatment as the approved pilot. Returns seconds."""
    os.makedirs(os.path.dirname(dest), exist_ok=True)
    af = ('silenceremove=start_periods=1:start_threshold=-50dB:start_silence=0.03,areverse,silenceremove=start_periods=1:start_threshold=-50dB:start_silence=0.12,areverse,highpass=f=70,' + ('rubberband=pitch=%.3f,' % pitch if pitch != 1 else '') + 'loudnorm=I=-18:TP=-1.5:LRA=11')
    subprocess.run(['ffmpeg', '-v', 'error', '-y', '-i', mp3, '-af', af, '-ar', '32000', '-ac', '1', '-c:a', 'libvorbis', '-q:a', '4', dest], check=True)
    return float(subprocess.run(['ffprobe', '-v', 'error', '-show_entries', 'format=duration', '-of', 'csv=p=0', dest], capture_output=True, text=True).stdout)

def record(A):
    L = ledger(); only = set(filter(None, A.voices.split(','))); blocks = set(filter(None, A.blocks.split(',')))
    todo = [r for r in load() if (not only or r[2] in only) and (not blocks or r[0] in blocks) and L.get((r[2], r[1]), [''] * 6)[5] != 'ok']
    if A.ids: want = set(A.ids.split(',')); todo = [r for r in load() if r[2] + '/' + r[1] in want and (A.force or L.get((r[2], r[1]), [''] * 6)[5] != 'ok')]
    if A.limit: todo = todo[:A.limit]
    n = sum(int(r[6]) for r in todo); print(len(todo), 'falas,', n, 'caracteres, ~%d créditos' % (n * .4))
    none = sorted({r[2] for r in todo if not CAST['voices'].get(r[2], {}).get('voice_id')})
    if none: sys.exit('vozes ainda sem escolha: ' + ', '.join(none))
    if A.dry_run or not todo: return
    if not A.budget: sys.exit('diga o limite de créditos com --budget')
    lock = threading.Lock(); st = dict(spent=0, reserved=0, ok=0, bad=0, stop=0)
    def save():
        with open(LEDGER, 'w', encoding='utf-8') as f:
            f.write('voz\tid\tcaracteres\tcreditos\tsegundos\testado\terro\n')
            for x in L.values(): f.write('\t'.join(x) + '\n')
    def one(r):
        need = int(r[6]) * .45 + 1
        with lock:
            if st['spent'] + st['reserved'] + need > A.budget or st['bad'] >= 8: st['stop'] += 1; return
            st['reserved'] += need
        cost, sec, state, err = 0, 0., 'ok', ''
        try:
            mp3, cost = tts(r[2], r[7]); raw = os.path.join(CLIPS, 'mp3', r[2], r[1] + '.mp3'); os.makedirs(os.path.dirname(raw), exist_ok=True)
            open(raw, 'wb').write(mp3); sec = master(raw, os.path.join(CLIPS, 'ogg', r[2], r[1] + '.ogg'), CAST['voices'][r[2]].get('pitch', 1.))
        except Exception as e: state, err = 'falha', re.sub(r'\s+', ' ', str(e))[:240]
        with lock:
            st['reserved'] -= need; st['spent'] += cost; st['ok' if state == 'ok' else 'bad'] += 1; L[(r[2], r[1])] = [r[2], r[1], r[6], str(cost), '%.2f' % sec, state, err]; save()
            if state != 'ok' or st['ok'] % 25 == 0: print(st['ok'], 'ok', st['bad'], 'falhas', st['spent'], 'créditos', err, flush=True)
    os.makedirs(OUT, exist_ok=True)
    with ThreadPoolExecutor(3) as ex: list(ex.map(one, todo))
    print('fim:', st)

def apply():
    """Paid clips into the game; a line keeps its old clip only until its paid take exists. Rewrites manifest.txt."""
    P = load(); L = ledger(); n = 0
    for r in P:
        src = os.path.join(CLIPS, 'ogg', r[2], r[1] + '.ogg')
        dest = os.path.join(RES, r[2], r[1] + '.ogg')
        # a clip already in the game may be the treated one (treat_clips.py): only what is missing goes in
        if L.get((r[2], r[1]), [''] * 6)[5] == 'ok' and os.path.exists(src) and not os.path.exists(dest): os.makedirs(os.path.join(RES, r[2]), exist_ok=True); shutil.copy(src, dest); n += 1
    have = lambda r: os.path.exists(os.path.join(RES, r[2], r[1] + '.ogg'))
    keep = {(r[2], r[1]) for r in P}; stale = [os.path.join(RES, d, f) for d in os.listdir(RES) if os.path.isdir(os.path.join(RES, d)) for f in os.listdir(os.path.join(RES, d)) if f.endswith('.ogg') and (d, f[:-4]) not in keep]
    for p in stale: os.remove(p); os.path.exists(p + '.meta') and os.remove(p + '.meta')
    lines = collections.OrderedDict(); names = dict(PEOPLE)
    for r in P:
        if r[5] != 'barks.json' and have(r): lines.setdefault(r[1], []).append(r[2])
        if not r[3].startswith('('): names.setdefault(r[3], r[2])
    B = json.load(open(os.path.join(RES, 'barks.json'), encoding='utf-8'))
    with open(os.path.join(RES, 'manifest.txt'), 'w', encoding='utf-8') as f:
        for k, v in (('civ_m', CIV_M), ('civ_f', CIV_F), ('crim', CRIM), ('police', POLICE), ('women', WOMEN)): f.write('P\t%s\t%s\n' % (k, ','.join(v)))
        for k, v in sorted(lines.items()): f.write('L\t%s\t%s\n' % (k, ','.join(v)))
        for k, v in sorted(names.items()): f.write('S\t%s\t%s\n' % (k, v))
        for g in ('civ', 'crim', 'police', 'harper', 'wes'):
            for cat, arr in B[g].items():
                for t in arr: f.write('B\t%s\t%s\t%s\n' % (g, cat, t))
        for c in B['conv']: f.write('C\t%s\t%s\n' % (c['when'], '|'.join(c['lines'])))
    paid = lambda r: L.get((r[2], r[1]), [''] * 6)[5] == 'ok'; by = collections.OrderedDict()
    for r in P: x = by.setdefault((r[0], r[4]), [0] * 5); x[0] += 1; x[1] += paid(r); x[2] += have(r) and not paid(r); x[3] += not have(r); x[4] += int(r[6]) * (not have(r))
    with open(os.path.join(REPO, 'docs/TECHNICAL/VOICE_STATUS.md'), 'w', encoding='utf-8') as f:
        f.write('# Estado da dublagem\n\nGerado por `Tools/voice/dub.py apply`. Todas as falas, com texto e voz: `Tools/voice/dub_plan.tsv`. Elenco: `Tools/voice/eleven_cast.json`.\n\n**Pago** = gravado com o plano Starter (licença comercial). **Antigo** = take do plano Free, sem licença comercial: sai do jogo quando a versão paga entra.\n\n')
        f.write('| bloco | categoria | clipes | pago | antigo | falta | caracteres que faltam |\n|---|---|---|---|---|---|---|\n')
        for (b, c), x in by.items(): f.write('| %s | %s | %s |\n' % (b, c, ' | '.join(map(str, x))))
        f.write('| | **Total** | %s |\n' % ' | '.join(str(sum(x[i] for x in by.values())) for i in range(5)))
        miss = collections.Counter(r[2] for r in P if not have(r) and r[2] not in CIV_M + CIV_F + CRIM + POLICE); chars = collections.Counter()
        for r in P:
            if not have(r): chars[r[2]] += int(r[6])
        f.write('\n## Personagens com voz própria que ainda têm falas sem áudio\n\n| voz | falas | caracteres | créditos (0,4 por caractere) |\n|---|---|---|---|\n')
        for v, k in miss.most_common(): f.write('| %s | %d | %d | %d |\n' % (v, k, chars[v], round(chars[v] * 0.4)))
        f.write('\n## Tratamento dos áudios\n\nVolume, ruído, timbre e picos foram nivelados com os do Harper por `Tools/voice/treat_clips.py` (nada foi regravado; `--restore` devolve os originais). Medidas e método: `AUDIO_SOURCES.md`.\n')
    print('clipes pagos no jogo:', n, '| antigos retirados sem fala correspondente:', len(stale), '| falas no manifesto:', len(lines))

if __name__ == '__main__':
    ap = argparse.ArgumentParser(); ap.add_argument('cmd', choices=['plan', 'record', 'apply']); ap.add_argument('--voices', default=''); ap.add_argument('--blocks', default=''); ap.add_argument('--ids', default='', help='voice/id,voice/id'); ap.add_argument('--force', action='store_true')
    ap.add_argument('--budget', type=float, default=0); ap.add_argument('--limit', type=int, default=0); ap.add_argument('--dry-run', action='store_true'); A = ap.parse_args()
    if A.cmd == 'plan':
        R = plan(); by = collections.OrderedDict()
        for r in R: x = by.setdefault(r[0], [0, 0]); x[0] += 1; x[1] += int(r[6])
        print(by, 'total', len(R), sum(int(r[6]) for r in R)); print(collections.Counter({v: sum(int(r[6]) for r in R if r[2] == v) for v in {r[2] for r in R}}))
    elif A.cmd == 'record': record(A)
    else: apply()
