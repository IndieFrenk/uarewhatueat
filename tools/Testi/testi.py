"""Tutti i testi del gioco in un documento solo, e le correzioni riportate nel codice.
  python tools/Testi/testi.py estrai     scrive TESTI.md (e tools/Testi/testi.json, l'elenco degli originali)
  python tools/Testi/testi.py applica    legge TESTI.md e mette nel codice le righe cambiate
  python tools/Testi/testi.py prova      controllo: estrarre e riapplicare non cambia niente
"""
import json, re, sys
from pathlib import Path

RADICE = Path(__file__).resolve().parents[2]
SRC, DOC, ELENCO = RADICE / 'Assets/src', RADICE / 'TESTI.md', RADICE / 'tools/Testi/testi.json'
CREDITI = RADICE / 'Assets/Resources/crediti.txt'
FUORI = re.compile(r'(^|/)(Editor/|World/(Canolo|Bosco|Sentiero|Lake|Under|Surface|Street|Village)|Verifica|Prove|ProvaAudio|_|CounterToolsProva)')
# in queste chiamate la stringa è un nome interno, non un testo
INTERNE = set('''GameObject Find FindShader Load LoadAll Debug Log LogWarning LogError MenuItem Header Tooltip ContextMenu Fai Una Ha Continuo Ui Stato
 Oggetto Model Metti Prova Part Joint Rect Box Block Punto Group Pt P B T Cosa Cornice GetInt SetInt GetFloat SetFloat HasKey DeleteKey GetString SetString
 SetColor SetFloatArray SetTexture GetTexture EnableKeyword IsKeywordEnabled Contains Add Remove StartsWith EndsWith IndexOf Split Posto Lunga Room MakeDoor
 Mesh Texture2D Material CreateFromOSFont CreateDynamicFontFromOSFont PropertyToID Inizia Quadro SendMessage Invoke Source GetComponent Raggruppa Cerca Tinta FromKitchen'''.split())
NO = re.compile(r'''Good morning|Left Click|Right Click|\[P\] Set|Courier|Liberation|Times New|^Carta della bottega$|^[pf]_\w+ |Mouse [XY]|My project|DefaultCompany|^Paesano_|NOCMEST|^Scritta sulle fronti$
|^(Neve|Particelle|Schermo|Motore|Botto|Clacson|Sopracciglio|Casco|Campana|Frigo|FrigoGelati|Cardigan|Manica|Avambraccio|Pantaloni|Gamba|Colletto|Polsino|Standard|Ballabile|Cartello|Pentola|PC|Mobile)$
|^(Nebbia radente|Panca del sagrato|Portone aperto|Riflesso dello specchio|Cartello della porta|Sedia di casa|Tema di Anna|Pagina del quaderno|Tela del prologo|Calore del quaderno)$|^[A-Z][a-z]* e? ?\w*_$'''.replace('\n', ''))
AREE = [('Menu, opzioni e schermate', r'^UI/|^PriceUI|^TimeUI|^Interaction'), ('Prologo', r'Prologo'), ('Bottega e clienti', r'NPC|Counter|Banco|Truck|Vetrina|Shop|Shelf|Registro|Cassa|Catalog|Consegn'),
        ('Pensieri e quaderno', r'PrimoGiorno|Story/|StoryTexts|Indizi|Giornata\.cs|GameFlow'), ('Natale, Giulia e sere', r'Natale|Giulia|Daughter|Mirror'),
        ('Battute e discorsi dei paesani', r'Battute|Discorsi'), ('Paese, chiesa e botteghe', r'Bottegh|Chiesa|Village|Fede|Mezzi|Isolamento|Gita')]


def stringhe(s):
    """(inizio, fine, interpolata) del contenuto di ogni stringa, saltando commenti e caratteri; quelle dentro {…} vengono a parte."""
    out, n = [], len(s)

    def leggi(i, chiusa):
        while i < n:
            c = s[i]
            if chiusa and c == '}': return i
            if chiusa and c == '{': i = leggi(i + 1, True) + 1; continue
            if s.startswith('//', i): i = s.find('\n', i) if '\n' in s[i:] else n; continue
            if s.startswith('/*', i): i = s.index('*/', i) + 2; continue
            if c == "'":
                m = re.compile(r"'(\\.[^']*|[^'\\])'").match(s, i)
                i = m.end() if m else i + 1; continue
            m = re.compile(r'(\$@|@\$|\$|@)?"').match(s, i)
            if not m: i += 1; continue
            pre = m.group(1) or ''; i = da = m.end(); verb, interp = '@' in pre, '$' in pre
            while s[i] != '"' or verb and s.startswith('""', i):
                if s[i] == '"': i += 2
                elif s[i] == '\\' and not verb: i += 2
                elif interp and s[i] == '{':
                    i = i + 2 if s[i + 1] == '{' else leggi(i + 1, True) + 1
                else: i += 1
            out.append((da, i, interp)); i += 1
        return i
    leggi(0, False)
    return sorted(out)


def buchi(t):
    """Le parti {…} di una stringa interpolata, con le graffe annidate."""
    out, i = [], 0
    while i < len(t):
        if t[i] == '{' and t[i:i + 2] != '{{':
            k, j = 1, i + 1
            while k: k += {'{': 1, '}': -1}.get(t[j], 0); j += 1
            out.append(t[i:j]); i = j
        else: i += 2 if t[i:i + 2] == '{{' else 1
    return out


def chiamata(prima):
    k = 0
    for i in range(len(prima) - 1, max(-1, len(prima) - 1500), -1):
        c = prima[i]
        if c in ')]}': k += 1
        elif c in '([{':
            if k: k -= 1
            elif c == '(': m = re.search(r'(\w+)\s*(<[^>]*>)?\s*$', prima[:i]); return m.group(1) if m else ''
            else: return '[' if c == '[' else ''
        elif c == ';' and not k: return ''
    return ''


def testo(t, dove, nome):
    if NO.search(t) or dove in INTERNE or dove == '[': return False
    if re.search(r'^(Models|Audio|musica|tavola|[a-z_]+)/|\.(png|obj|wav|txt)$|^#|^_|</?\w+>$', t) or not re.search(r'[A-Za-zÀ-ú]{2}', t): return False
    if re.search(r'[A-Za-zÀ-ú,.;:!?»…]\s+[«(]?[A-Za-zÀ-ú]', t): return True
    if re.search(r'World|Sagoma|VillageScenery|Suono|Musica|Mixer|Anchors|Aspetto|Corpo|Arto|PostFx|Atmosphere|Mist|Vetrina|Catalog', nome) or re.fullmatch('[A-Z_]{1,6}|Menlo|Consolas|Arial|Georgia|.*day|ShopItem|.*Agent.*|Zolla|Player', t): return False
    return bool(re.match(r'^[«(]?[A-ZÀ-Ú][\wà-ú\']+[.!?…»)]*$', t))


def pezzi():
    for f in sorted(SRC.rglob('*.cs')):
        nome = f.relative_to(SRC).as_posix()
        if FUORI.search(nome): continue
        s = f.read_bytes().decode('utf-8-sig')
        for da, a, interp in stringhe(s):
            grezzo = s[da:a]
            parti = [grezzo] if interp else grezzo.split('|')
            for k, p in enumerate(parti):
                if testo(p, chiamata(s[:da].rstrip('$@"')), nome):
                    yield nome, s, da, grezzo, k, p, ('|'.join(parti[:k]) if k == 1 and len(parti[0]) < 14 else ''), interp


def fuori(p, interp):  # dal codice al documento
    if interp:
        for i, b in enumerate(buchi(p)): p = p.replace(b, b if re.fullmatch(r'\{[\w.]+\}', b) else '{%d}' % (i + 1), 1)
    return p.replace('\\n', ' ↵ ').replace('\\"', '"')


def dentro(nuovo, vecchio, interp):  # dal documento al codice
    if '|' in nuovo and '|' not in vecchio: raise ValueError('la barra | non si può usare')
    nuovo = re.sub(r'(?<!\\)"', '\\\\"', re.sub(r' ?↵ ?', lambda _: '\\n', nuovo))
    if interp:
        for i, b in enumerate(buchi(vecchio)): nuovo = nuovo.replace('{%d}' % (i + 1), b)
        if sorted(buchi(nuovo)) != sorted(buchi(vecchio)): raise ValueError('le parti tra graffe non corrispondono')
    return nuovo


def area(nome): return next((t for t, r in AREE if re.search(r, nome)), 'Altro')


def estrai():
    voci, gruppi, visti = [], {}, {}
    for nome, s, da, grezzo, k, p, tag, interp in pezzi():
        chiave = (nome, grezzo, k)
        if chiave in visti: continue
        visti[chiave] = 1
        m = re.findall(r'\["(\w+)"\]\s*=', s[:da])
        voci.append(dict(file=nome, grezzo=grezzo, k=k, interp=interp, mostrato=fuori(p, interp)))
        gruppi.setdefault(area(nome), {}).setdefault((nome, m[-1] if m and 'Battute' in nome else ''), []).append((len(voci), tag))
    righe = ['# Tutti i testi del gioco', '',
             'Correggi direttamente la frase dopo il numero e salva. Poi dimmi «applica i testi»: le righe cambiate entrano nel gioco da sole.', '',
             '- Non toccare il numero tra parentesi quadre.', '- `↵` vuol dire «a capo». Puoi spostarlo, toglierlo o metterne altri.',
             '- Le parti tra graffe, come `{0}` o `{nome}`, sono riempite dal gioco (un nome, un prezzo): lasciale dove la frase le vuole.',
             '- Per togliere una frase scrivi `TOGLI` al suo posto: ci penso io.',
             '- Tra parentesi tonde in corsivo c\'è il momento in cui esce la battuta (sotto, la legenda).', '',
             'Legenda delle battute: S saluto, G prezzo buono, C prezzo caro, V scaffale vuoto, A troppa attesa, R resto giusto, P resto mancante, T resto in più, L:luogo quando è lì, O:ora a quell\'ora, D parla di chi è sparito; un asterisco = dai giorni di mezzo, due = verso la fine. Nei discorsi: V, R, D, S, T, C sono i toni della tua risposta.', '']
    for titolo in [t for t, _ in AREE] + ['Altro']:
        if titolo not in gruppi: continue
        righe += [f'## {titolo}', '']
        for (nome, chi), v in gruppi[titolo].items():
            righe += [f'### {Path(nome).stem}' + (f': {chi}' if chi else ''), '']
            for i, tag in v: righe += [f'[{i}] ' + (f'*({tag})* ' if tag else '') + voci[i - 1]['mostrato'], '']
    righe += ['## Titoli di coda', '', 'Stanno in `Assets/Resources/crediti.txt`, già pronto da correggere.', '']
    DOC.write_text('\n'.join(righe), encoding='utf-8', newline='\n')
    ELENCO.write_text(json.dumps(voci, ensure_ascii=False, indent=0), encoding='utf-8', newline='\n')
    print(len(voci), 'testi in', DOC.name)


def applica(scrivi=True):
    voci = json.loads(ELENCO.read_text(encoding='utf-8'))
    cambi, guai, togli = {}, [], []
    for riga in DOC.read_text(encoding='utf-8').splitlines():
        m = re.match(r'\[(\d+)\] (?:\*\([^)]*\)\* )?(.*?)\s*$', riga)
        if not m: continue
        v = voci[int(m[1]) - 1]
        if m[2] == v['mostrato'].strip() or m[2] == re.sub(r'^\*\([^)]*\)\* ', '', v['mostrato']).strip(): continue
        if m[2] == 'TOGLI': togli.append(int(m[1])); continue
        cambi.setdefault((v['file'], v['grezzo']), []).append((int(m[1]), v, m[2]))
    fatti = 0
    for (nome, grezzo), lista in cambi.items():
        parti = [grezzo] if lista[0][1]['interp'] else grezzo.split('|')
        try:
            for i, v, t in lista:
                p = parti[v['k']]; spazi = re.match(r'(\s*).*?(\s*)$', p, re.S)
                parti[v['k']] = spazi[1] + dentro(t, p, v['interp']) + spazi[2]
        except ValueError as e: guai.append(f'[{i}] {e}'); continue
        f = SRC / nome; b = f.read_bytes().decode('utf-8')
        if f'"{grezzo}"' not in b: guai.append(f'[{lista[0][0]}] non lo trovo più in {nome}'); continue
        if scrivi: f.write_bytes(b.replace(f'"{grezzo}"', '"' + '|'.join(parti) + '"').encode('utf-8'))
        fatti += len(lista)
    print(fatti, 'testi cambiati.'); [print('DA GUARDARE', g) for g in guai]
    if togli: print('DA TOGLIERE A MANO:', togli)
    return fatti, guai


def prova():
    voci = json.loads(ELENCO.read_text(encoding='utf-8'))
    for v in voci:
        p = v['grezzo'] if v['interp'] else v['grezzo'].split('|')[v['k']]
        assert dentro(v['mostrato'], p, v['interp']) == p, (v['file'], p)
    assert applica(False) == (0, []); print('a posto')


if __name__ == '__main__': dict(estrai=estrai, applica=applica, prova=prova)[sys.argv[1]]()
