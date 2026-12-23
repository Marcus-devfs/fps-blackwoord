"""Full audit of what the county says: every spoken line in the C# sources, voiced or not. Generates nothing and calls no API.

  python3 audit_lines.py [--tsv docs/TECHNICAL/VOICE_AUDIT.tsv] [--summary]

extract_lines.py only sees lines written directly inside a call. This one also reads conditional lines (a ? "x" : "y"),
arrays of shouts and chatter, examine/locked thoughts and the replies of the deduction screens. One row per clip:
status (feito / pendente / variavel), category, voice, speaker, characters as billed (with direction tag), text.
A line said by several voices is one row per voice, marked "geral" in the column "uso".
"""
import os, re, sys, json, argparse, tempfile, subprocess, collections
HERE = os.path.dirname(os.path.abspath(__file__)); sys.path.insert(0, HERE)
import extract_lines as X
from extract_lines import fnv
REPO = os.path.abspath(os.path.join(HERE, '../..')); RES = os.path.join(REPO, 'Assets/TheLastCounty/Resources/Voice')
CAST = json.load(open(os.path.join(HERE, 'eleven_cast.json'), encoding='utf-8'))
ap = argparse.ArgumentParser(); ap.add_argument('--tsv', default=''); ap.add_argument('--summary', action='store_true')
CIV_M, CIV_F = ['cm0', 'cm1', 'cm2', 'cm3'], ['cf0', 'cf1', 'cf2']

src_gv = open(os.path.join(HERE, 'gen_voice.py'), encoding='utf-8').read()
MAIN = eval(re.search(r"^MAIN = (\{.*?\})", src_gv, re.S | re.M).group(1)); FEMALE = eval(re.search(r"^FEMALE = (\(.*?\))", src_gv, re.S | re.M).group(1))
FEM_NEW = ('Alma', 'Tess', 'Edith', 'Mabel', 'Loretta', 'Opal', 'Penny', 'Paula', 'Tina', 'Gina', 'Cora', 'Helen')
def female(n): return any(n.startswith(f) or ' ' + f in n for f in FEMALE + FEM_NEW)
def preset(n):
    if n in MAIN: return MAIN[n]
    pool = CIV_F if female(n) else CIV_M
    return pool[int(fnv(n), 16) % len(pool)]

def api_text(t):
    t = re.sub(r'<[^>]+>', '', t); t = re.sub(r'\$\s?(\d[\d.,]*)', r'\1 dólares', t); t = re.sub(r'\*[^*]*\*', '', t).replace('\n', ' ')
    t = re.sub(r'\s+', ' ', t).strip()
    return t[1:-1].strip() if t.startswith('(') and t.endswith(')') else t
def tag(t, kind, cat):
    for k, v in CAST['direction'].items():
        if cat.startswith(k): return v
    if kind == 'thought' or (t.startswith('(') and t.endswith(')')): return CAST['direction_default'].get('thought', '')
    return CAST['direction_default'].get('exclaim', '') if t.rstrip().endswith('!') else ''
def billed(t, kind, cat): g = tag(t, kind, cat); return len((g + ' ' + api_text(t)).strip())

def literals(src):
    """Every string of a C# file: (start, end, text, built from variables, enclosing calls [(name, position)])."""
    i, n, st, out = 0, len(src), [], []
    while i < n:
        c = src[i]
        if src.startswith('//', i): i = src.find('\n', i); i = n if i < 0 else i; continue
        if src.startswith('/*', i): i = src.find('*/', i) + 2; continue
        if c == "'":
            m = re.compile(r"'(?:\\.[^']*|[^'\\])'").match(src, i); i = m.end() if m else i + 1; continue
        if c == '"' or (c in '$@' and re.match(r'[$@]{1,2}"', src[i:i + 3])):
            pre = ''
            while src[i] != '"': pre += src[i]; i += 1
            s = i; i += 1; b = ''
            while i < n:
                if '@' in pre:
                    if src[i] == '"':
                        if src[i + 1] == '"': b += '"'; i += 2; continue
                        break
                elif src[i] == '\\': b += {'n': '\n', 't': '\t'}.get(src[i + 1], src[i + 1]); i += 2; continue
                elif src[i] == '"': break
                b += src[i]; i += 1
            i += 1; out.append([s, i, b, '$' in pre, [x for x in st if x[0]]]); continue
        if c in '([{':
            m = re.search(r'([\w.]+)\s*$', src[max(0, i - 60):i]) if c == '(' else None; st.append((m.group(1) if m else '', i))
        elif c in ')]}' and st: st.pop()
        i += 1
    res, k = [], 0
    while k < len(out):
        s, e, t, dyn, ch = out[k]
        while k + 1 < len(out) and re.fullmatch(r'\s*\+\s*', src[e:out[k + 1][0]]): k += 1; e = out[k][1]; t += out[k][2]; dyn |= out[k][3]
        dyn |= bool(re.match(r'\s*\+', src[e:e + 6]) or re.search(r'\+\s*$', src[max(0, s - 6):s]))
        res.append((s, e, t, dyn, ch)); k += 1
    return res

MISSION = 'Missions/'
def who_and_kind(rel, src, s, e, t, chain, consts):
    """Speaker and kind of a line the old extractor misses; None if it is interface, document or log."""
    call = chain[-1][0] if chain else ''; pos = chain[-1][1] if chain else 0
    pre = src[max(0, s - 60):s]
    def arg0():
        a = src[pos + 1:src.find(',', pos)].strip()
        return X.unq(a) if a.startswith('"') else consts(a)
    if call in ('DialogueLine', 'L', 'DL', 'Line'):
        if s < src.find(',', pos): return None
        return arg0() or '(morador)', 'dialogue'
    if call in ('LC.Say', 'Say'):
        if s < src.find(',', pos): return None
        return arg0() or '(vítima)', 'dialogue'
    if call == 'LC.Choose': return None
    if call in ('Fight', 'Resist') or rel == 'Life/LivingHoldups.cs' and not call: return 'Policial Tanner' if call == 'Resist' or 'Policial ferido' in t else 'Capanga', 'dialogue'
    if call in ('.Thought', 'LC.Think', 'Think', 'Done', 'ExamineSpot.Create', 'Clue', 'Place') or call.endswith('.Thought'):
        if call == 'Place' and len(t) < 45: return None
        if call == 'ExamineSpot.Create' and len(t) < 30: return None
        if rel == 'World/RoadEvents.cs' and t.startswith('"'): return '(motorista)', 'dialogue'
        return 'Harper', 'thought'
    if re.search(r'(thought|lockedMsg|failMessage|lockedMessage)\s*=\s*(string\.\w+\(\w+\) \? )?$', pre) and 'baú é de' not in t and 'bolsa não tem' not in t: return 'Harper', 'thought'
    if rel == 'Life/Activities.cs' and call in ('Add', 'Pair', 'Angler', 'Who'):
        lits = [X.unq(x) for x in re.findall(X.STR, src[pos:src.find(';', pos)])]; names = [x for x in lits if re.match(r"^(?:[A-ZÀ-Ú][\w'.]+(?: [A-Z][\w'.]+){1,2}|Rapaz de boné|Homem de casaco escuro)$", x)]
        if not names or t in names or t.startswith('rua_'): return None
        if call == 'Pair' and len(names) > 1 and lits.index(t) == len(lits) - 1: return names[1], 'ambient'
        return names[0], 'ambient'
    if rel == 'Life/PlacesContent.cs' and 'greeting' in pre or rel == 'Life/Places.cs' and 'embrulho' in t: return '(balcão)', 'ambient'
    if rel == 'Player/Shops.cs' and t.startswith('Investigador!'): return '(balcão)', 'ambient'
    if rel == 'Life/LifeDirector.cs' and re.search(r'^(Boa tarde, inv|Hora do almoço|O caminhão da Voss)', t): return '(morador)', 'ambient'
    if rel == 'World/AshfordLife.cs' and not call and t != 'Bom dia, investigador.': return '(morador de Ashford)', 'ambient'
    if rel == 'World/TownLife.cs' and not call: return '(morador de Blackwood)', 'ambient'
    if rel == 'World/CountyLife.cs' and not call and 'Clyde diz' not in t: return '(qualquer morador)', 'reputation'
    if rel == 'World/RoadEvents.cs' and not call and t.startswith(('Boa tarde. Está', 'Fala, inv')): return '(caçador)', 'ambient'
    m = re.match(r'^(Ruth|Okafor|Pike): ', t)
    if m and rel.startswith(MISSION): return {'Ruth': 'Xerife Ruth Calloway', 'Okafor': 'Grace Okafor', 'Pike': 'Juiz Harlan Pike'}[m.group(1)], 'deduction'
    if rel == 'Missions/Chapter3Missions.cs' and 'wrongReplies' in src[max(0, s - 260):s] and not call and len(t) > 25: return 'Harper', 'thought'
    return None

SHOP = ('Irene Haskell', 'Dorothy Hollis (mercearia)', 'Sal Romano', 'Peggy Lane', 'Joyce Mabry', 'Dutch Kessler', 'Gus Pell', 'Henry Tan', 'Danny Tan', 'Frank Lane', 'Nell Carver', 'Walt Simmons (vendedor)', '(balcão)', 'Balcão', 'Bookie')
POLICE = ('Policial Tanner', 'Policial Ruiz', 'Rádio da viatura', 'Segurança')
LEAD = ('Malcolm Voss', 'Grace Okafor', 'Eli Marsh (coveiro)', 'Vernon Blake', 'Hank (barman)', 'Wes Hadley', 'Silas Crane', 'Ajudante Tom Reyes', 'Chefe Dale Mercer', 'Ajudante Luis Ortega', 'Wade Colter', 'Bud Carter', 'Rosa Delgado', 'Ray Tolliver (mecânico)', 'Karl Brandt')
def category(rel, spk, kind, t):
    if spk == 'Harper': return 'Pensamentos do protagonista' if kind == 'thought' else 'Harper (diálogos)'
    if spk and 'Ruth' in spk: return 'Ruth'
    if spk in LEAD: return 'Personagens principais'
    if spk in POLICE: return 'Policiais'
    if spk == 'Capanga': return 'Criminosos'
    if rel == 'Life/LivingEvents.cs' and re.search(r'não se viu|não avisamos|entregar uma carta', t): return 'Facções'
    if kind == 'reputation': return 'Reações'
    if spk in SHOP: return 'Comerciantes'
    if rel.startswith(MISSION): return 'Campanha (demais personagens)'
    if rel in ('World/RoadEvents.cs', 'Life/LivingEvents.cs', 'Life/LivingHoldups.cs', 'World/CountyLife.cs') or rel == 'Life/Activities.cs' and re.search(r'bolsa|chave|girando|Eu não fiz|entre mim|conserto|me deve', t): return 'Eventos dinâmicos'
    return 'Moradores'
BARK = {'civ/aim': 'Reações', 'civ/aim_tough': 'Reações', 'civ/shot': 'Reações', 'civ': 'Conversas ambientais', 'conv': 'Conversas ambientais', 'crim': 'Combate', 'police/arrive': 'Policiais', 'police': 'Combate',
        'harper/hurt': 'Combate', 'harper/lowhp': 'Combate', 'harper/kill': 'Combate', 'harper': 'Pensamentos do protagonista', 'wes/combat': 'Combate', 'wes/kill': 'Combate', 'wes': 'Personagens principais'}

def collect():
    tmp = os.path.join(tempfile.mkdtemp(), 'l.json'); subprocess.run([sys.executable, os.path.join(HERE, 'extract_lines.py'), tmp], check=True, stdout=subprocess.DEVNULL)
    man = [l.split('\t') for l in open(os.path.join(RES, 'manifest.txt'), encoding='utf-8').read().splitlines()]
    known = {f[1]: f[2] for f in man if f[0] == 'L'}; pal = {f[1]: f[2].split(',') for f in man if f[0] == 'P'}
    rows, seen = [], set()
    def add(t, v, spk, kind, cat, rel, origin, use='única', var=False, barkcat=''):
        t = re.sub(r'^(Ruth|Okafor|Pike): ', '', t) if kind == 'deduction' else t; k = (v, fnv(t))
        if k in seen: return
        seen.add(k); done = os.path.exists(os.path.join(RES, v, fnv(t) + '.ogg'))
        rows.append(dict(status='feito' if done else 'variavel' if var else 'pendente', cat=cat, voice=v, speaker=spk, id=fnv(t), origin=origin, use=use, file=rel, chars=billed(t, kind, barkcat), raw=len(t), text=t, kind=kind, dir=barkcat))
    story = set()
    for l in json.load(open(tmp, encoding='utf-8')):
        s, t, rel, kind = l['speaker'] or '', l['text'], l['file'], l['kind']; story.add(l['id'])
        if rel == 'World/RoadEvents.cs' and re.match(r'^(Uma? |Cerca caída em)', t): s, kind = 'Harper', 'thought'
        if s in ('', 'Ocorrencias'): s = '(motorista)' if rel == 'World/RoadEvents.cs' else '(bandido)' if re.search(r'não se viu|não avisamos|uma carta', t) else '(morador)'
        v = known.get(l['id']) or ('cr0' if s == '(bandido)' else preset(s)); add(t, v, s, kind, category(rel, s, kind, t), rel, 'inventário' if l['id'] in known else 'fora do inventário')
    files = [os.path.join(d, f) for d, _, fs in os.walk(X.SRC) for f in fs if f.endswith('.cs') and not f.startswith('SmokeTest')]
    raw = {}
    for p in files:
        for k, v in X.consts_of(open(p, encoding='utf-8').read()).items(): raw.setdefault(k, v)
    for p in sorted(files):
        src = open(p, encoding='utf-8').read(); rel = os.path.relpath(p, X.SRC); loc = X.consts_of(src)
        def consts(tok, d=0):
            k = tok.split('.')[-1]; v = loc.get(k) or raw.get(k)
            return None if not v or d > 4 else X.unq(v) if v.startswith('"') else consts(v, d + 1)
        for s, e, t, dyn, ch in literals(src):
            if len(t) < 6 or fnv(t) in story or not re.search(r'[a-zà-ú]', t) or not (re.search(r'[.!?…"]\s*$', t) or dyn and ' ' in t): continue
            if not ch and rel.startswith('Core/'): continue
            r = who_and_kind(rel, src, s, e, t, ch, consts)
            if not r: continue
            spk, kind = r
            if kind == 'reputation':
                for v in CIV_M + CIV_F: add(t, v, spk, kind, 'Reações', rel, 'fora do inventário', 'geral')
                continue
            add(t, preset(spk), spk, kind, category(rel, spk, kind, t), rel, 'fora do inventário', var=dyn)
    B = json.load(open(os.path.join(RES, 'barks.json'), encoding='utf-8')); groups = {'civ': pal['civ_m'] + pal['civ_f'], 'crim': pal['crim'], 'police': pal['police'], 'harper': ['harper'], 'wes': ['wes']}
    for g, cats in ((g, B[g]) for g in groups):
        for c, arr in cats.items():
            for t in arr:
                for v in groups[g]: add(t, v, '(' + g + ')', 'bark', BARK.get(g + '/' + c, BARK[g]), 'barks.json', 'inventário', 'geral' if len(groups[g]) > 1 else 'única', barkcat=g + '/' + c)
    for c in B['conv']:
        for t in c['lines']:
            for v in groups['civ']: add(t, v, '(civ)', 'bark', BARK['conv'], 'barks.json', 'inventário', 'geral', barkcat='conv/' + c['when'])
    return rows

if __name__ == '__main__':
    A = ap.parse_args(); R = collect()
    tot = lambda f: (sum(1 for r in R if f(r)), sum(r['chars'] for r in R if f(r)))
    print('total', tot(lambda r: True)); print('feito', tot(lambda r: r['status'] == 'feito')); print('pendente', tot(lambda r: r['status'] == 'pendente')); print('com variável', tot(lambda r: r['status'] == 'variavel'))
    print('pendente do inventário', tot(lambda r: r['status'] == 'pendente' and r['origin'] == 'inventário')); print('pendente fora do inventário', tot(lambda r: r['status'] == 'pendente' and r['origin'] != 'inventário'))
    print('falas gerais pendentes', tot(lambda r: r['status'] == 'pendente' and r['use'] == 'geral'), 'textos', len({r['id'] for r in R if r['use'] == 'geral'}))
    c = collections.OrderedDict()
    for r in R: x = c.setdefault(r['cat'], [0] * 6); i = {'feito': 0, 'pendente': 2, 'variavel': 4}[r['status']]; x[i] += 1; x[i + 1] += r['chars']
    for k, v in sorted(c.items()): print('| %s | %s |' % (k, ' | '.join(map(str, v))))
    if A.tsv:
        with open(A.tsv, 'w', encoding='utf-8') as f:
            f.write('status\tcategoria\tvoz\tpersonagem\tid\torigem\tuso\tcaracteres\tarquivo\ttexto\n')
            for r in sorted(R, key=lambda r: (r['cat'], r['status'], r['voice'], r['file'])): f.write('\t'.join(str(r[k]) for k in ('status', 'cat', 'voice', 'speaker', 'id', 'origin', 'use', 'chars', 'file')) + '\t' + r['text'].replace('\t', ' ').replace('\n', ' / ') + '\n')
