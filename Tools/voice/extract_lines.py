"""Inventory of the spoken lines in THE LAST COUNTY's C# sources.

Finds DialogueLine(speaker, "text") / L(speaker, "text") calls and Harper's Thought("text"), resolves speaker
constants to display names, and writes lines.json: [{id, speaker, token, text, file, kind}].
The runtime (Audio/Voice.cs) keys clips by the same FNV-1a hash of the final text, so a line is voiced whatever
code shows it. Lines built from variables at runtime cannot be found here and stay text-only.
"""
import re, os, sys, json
SRC = os.path.abspath(os.path.join(os.path.dirname(__file__), '../../Assets/TheLastCounty/Scripts'))
STR = r'"(?:[^"\\\n]|\\.)*"'
CONCAT = r'(?:%s)(?:\s*\+\s*(?:%s))*' % (STR, STR)
SPK = r'[A-Za-z_][\w.]*|%s' % STR
call = re.compile(r'(?:new\s+DialogueLine|(?<![\w.])L|(?<![\w.])DL|(?<![\w.])Line)\(\s*(%s)\s*,\s*(%s)\s*\)' % (SPK, CONCAT))
thought = re.compile(r'(?:Thought|LC\.Think|(?<![\w.])Think)\(\s*(%s)\s*[,)]' % CONCAT)
say = re.compile(r'(?:LC\.Say|(?<![\w.])Say)\(\s*(%s)\s*,\s*(%s)\s*[,)]' % (SPK, CONCAT))
constblk = re.compile(r'const\s+string\s+((?:\w+\s*=\s*(?:%s|[\w.]+)\s*,?\s*)+);' % STR)
pair = re.compile(r'(\w+)\s*=\s*(%s|[\w.]+)' % STR)
def consts_of(src):
    r = {}
    for b in constblk.finditer(src):
        for m in pair.finditer(b.group(1)): r[m.group(1)] = m.group(2)
    return r

def unq(lit):
    s = lit[1:-1]
    return re.sub(r'\\(.)', lambda m: {'n': '\n', 't': '\t', '"': '"', '\\': '\\', "'": "'"}.get(m.group(1), m.group(1)), s)
def cat(expr): return ''.join(unq(x) for x in re.findall(STR, expr))

def fnv(s):
    h = 2166136261
    for b in s.encode('utf-16-le'):
        pass
    # hash UTF-16 code units like C# string chars
    h = 2166136261
    for ch in s:
        for cu in (ch.encode('utf-16-le')[i:i+2] for i in range(0, len(ch.encode('utf-16-le')), 2)):
            h ^= int.from_bytes(cu, 'little'); h = (h * 16777619) & 0xffffffff
    return '%08x' % h

def main():
    global files, out, seen
    files = []
    for d, _, fs in os.walk(SRC):
        for f in fs:
            if f.endswith('.cs'): files.append(os.path.join(d, f))
    raw = {}
    for p in files: 
        for k, v in consts_of(open(p, encoding='utf-8').read()).items(): raw.setdefault(k, v)
    def resolve(v, local, depth=0):
        if v.startswith('"'): return unq(v)
        if depth > 4: return None
        k = v.split('.')[-1]
        nv = local.get(k) or raw.get(k)
        return resolve(nv, local, depth + 1) if nv else None
    consts = {}
    out, seen = [], set()
    for p in sorted(files):
        if '/Core/SmokeTest' in p: continue
        src = open(p, encoding='utf-8').read()
        rel = os.path.relpath(p, SRC)
        local = consts_of(src)
        for m in list(call.finditer(src)) + list(say.finditer(src)):
            tok = m.group(1); text = cat(m.group(2))
            if tok.startswith('"'): spk = unq(tok)
            else:
                spk = resolve(tok, local)
            if not text.strip(): continue
            key = fnv(text)
            if key in seen: continue
            seen.add(key)
            out.append(dict(id=key, speaker=spk, token=tok, text=text, file=rel, kind='dialogue'))
        for m in thought.finditer(src):
            text = cat(m.group(1))
            key = fnv(text)
            if key in seen or not text.strip(): continue
            seen.add(key)
            out.append(dict(id=key, speaker='Harper', token='Thought', text=text, file=rel, kind='thought'))
    # ambient chatter: string arrays in the town-life files; the speaker is the nearest person name before the array
    AMB = ('TownLife.cs', 'PeopleContent.cs', 'AshfordLife.cs', 'RoadEvents.cs', 'ExternalCast.cs', 'LivingEvents.cs')
    arr = re.compile(r'new(?:\s+string)?\s*\[\s*\]\s*\{((?:\s*%s\s*,?)+)\}' % STR)
    person = re.compile(r'^(?:Pastor |Sra?\. |Dona |Seu |Velho |Doutor |Dr\. )?[A-ZÁÉÍÓÚ][a-zà-ú]+(?: [A-ZÁÉÍÓÚ][a-zà-ú\']+){0,2}(?: \([^)]*\))?$')
    for p in sorted(files):
        if os.path.basename(p) not in AMB: continue
        src = open(p, encoding='utf-8').read(); rel = os.path.relpath(p, SRC)
        for m in arr.finditer(src):
            items = [unq(x) for x in re.findall(STR, m.group(1))]
            if not any(len(x) > 25 and ' ' in x for x in items): continue
            spk = None
            for lm in reversed(list(re.finditer(STR, src[max(0, m.start() - 4000):m.start()]))):
                v = unq(lm.group(0))
                if person.match(v) and v not in ('Ei', 'Bom dia') and len(v) < 40: spk = v; break
            for text in items:
                if len(text) < 6: continue
                key = fnv(text)
                if key in seen: continue
                seen.add(key)
                out.append(dict(id=key, speaker=spk, token='chatter', text=text, file=rel, kind='ambient'))
    json.dump(out, open(sys.argv[1] if len(sys.argv) > 1 else 'lines.json', 'w'), ensure_ascii=False, indent=1)
    from collections import Counter
    print(len(out), 'lines'); c = Counter((o['speaker'] or '?' + o['token']) for o in out)
    for k, v in c.most_common(): print(v, k)


if __name__ == '__main__':
    main()
