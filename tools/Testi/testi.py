"""Tutti i testi del gioco in un documento Word, col contesto e le foto, e le correzioni riportate nel codice.
  python tools/Testi/testi.py estrai     scrive TESTI.docx (e testi.json, l'elenco degli originali); «estrai forza» lo riscrive comunque
  python tools/Testi/testi.py applica    legge TESTI.docx e mette nel codice le righe cambiate
  python tools/Testi/testi.py prova      controllo: estrarre e riapplicare non cambia niente
Serve python-docx. I contesti stanno in contesti.json (li tiene allineati «applica»), le foto in foto/.
"""
import json, re, sys
from collections import Counter
from pathlib import Path

RADICE = Path(__file__).resolve().parents[2]
SRC, DOC, ELENCO = RADICE / 'Assets/src', RADICE / 'TESTI.docx', RADICE / 'tools/Testi/testi.json'
CREDITI = RADICE / 'Assets/Resources/crediti.txt'
CONTESTI, FOTO = RADICE / 'tools/Testi/contesti.json', RADICE / 'tools/Testi/foto'
FUORI = re.compile(r'(^|/)(Editor/|World/(Canolo|Bosco|Sentiero|Lake|Under|Surface|Street|Village)|Verifica|Prove|ProvaAudio|_|CounterToolsProva)')
# in queste chiamate la stringa è un nome interno, non un testo
INTERNE = set('''GameObject Find FindShader Load LoadAll Debug Log LogWarning LogError MenuItem Header Tooltip ContextMenu Fai Una Ha Continuo Ui Stato
 Oggetto Model Metti Prova Part Joint Rect Box Block Punto Group Pt P B T Cosa Cornice GetInt SetInt GetFloat SetFloat HasKey DeleteKey GetString SetString
 SetColor SetFloatArray SetTexture GetTexture EnableKeyword IsKeywordEnabled Contains Add Remove StartsWith EndsWith IndexOf Split Posto Lunga Room MakeDoor
 Mesh Texture2D Material CreateFromOSFont CreateDynamicFontFromOSFont PropertyToID Inizia Quadro SendMessage Invoke Source GetComponent Raggruppa Cerca Tinta FromKitchen'''.split())
NO = re.compile(r'''Good morning|Left Click|Right Click|\[P\] Set|Courier|Liberation|Times New|^Carta della bottega$|^[pf]_\w+ |Mouse [XY]|My project|DefaultCompany|^Paesano_|NOCMEST|^Scritta sulle fronti$
|^(Neve|Particelle|Schermo|Motore|Botto|Clacson|Sopracciglio|Casco|Campana|Frigo|FrigoGelati|Cardigan|Manica|Avambraccio|Pantaloni|Gamba|Colletto|Polsino|Standard|Ballabile|Cartello|Pentola|PC|Mobile)$
|^(Nebbia radente|Panca del sagrato|Portone aperto|Riflesso dello specchio|Cartello della porta|Sedia di casa|Tema di Anna|Pagina del quaderno|Tela del prologo|Calore del quaderno)$|^[A-Z][a-z]* e? ?\w*_$'''.replace('\n', ''))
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
    noti = {(c['file'], c['grezzo'], c['k']) for c in json.loads(CONTESTI.read_text(encoding='utf-8'))}  # una frase corretta resta un testo
    for f in sorted(SRC.rglob('*.cs')):
        nome = f.relative_to(SRC).as_posix()
        if FUORI.search(nome): continue
        s = f.read_bytes().decode('utf-8-sig')
        for da, a, interp in stringhe(s):
            grezzo = s[da:a]
            parti = [grezzo] if interp else grezzo.split('|')
            for k, p in enumerate(parti):
                if (nome, grezzo, k) in noti or testo(p, chiamata(s[:da].rstrip('$@"')), nome):
                    yield nome, s, da, grezzo, k, p, ('|'.join(parti[:k]) if k == 1 and len(parti[0]) < 14 else ''), interp


def fuori(p, interp):  # dal codice al documento
    if interp:
        for i, b in enumerate(buchi(p)): p = p.replace(b, b if re.fullmatch(r'\{\w+\}', b) else '{%d}' % (i + 1), 1)
    return p.replace('\\n', ' ↵ ').replace('\\"', '"')


def nudo(t): return re.sub(r'^[ ↵]+|[ ↵]+$', '', t)  # gli a capo in testa e in coda non si mostrano: li rimette «applica»


def dentro(nuovo, vecchio, interp):  # dal documento al codice
    if '|' in nuovo and '|' not in vecchio: raise ValueError('la barra | non si può usare')
    nuovo = re.sub(r'(?<!\\)"', '\\\\"', re.sub(r' ?↵ ?', lambda _: '\\n', nuovo))
    if interp:
        for i, b in enumerate(buchi(vecchio)): nuovo = nuovo.replace('{%d}' % (i + 1), b)
        if sorted(buchi(nuovo)) != sorted(buchi(vecchio)): raise ValueError('le parti tra graffe non corrispondono')
    return nuovo


# ---------------------------------------------------------------- dove si vede ogni testo
CHI = dict(parroco='Don Mario', barista='Tonino', macellaio='Rocco', fioraia='Assunta', oste='Peppe', vecchia='Nonna Caterina', vittorio='Vittorio', lucia='Lucia',
           salvatore='Salvatore', concetta='Concetta', mimmo='Mimmo', rosa='Rosa', figlia='Giulia', Cliente='Un cliente qualsiasi', Tutti='Chiunque', scambi='Due paesani tra loro',
           cospirazionista='Vittorio', maestra='Lucia', profeta_elia='Elia', profeta_nives='Nives', agente1='Primo agente', agente2='Secondo agente', agente3='Terzo agente')
QUANDO = dict(S='Saluto, quando vi incontrate.', G='In bottega, se il prezzo gli pare buono.', C='In bottega, se il prezzo gli pare caro.', V='In bottega, davanti a uno scaffale vuoto.',
              A='In bottega, se aspetta troppo in fila.', R='Alla cassa, quando il resto è giusto.', P='Alla cassa, se gli dai meno resto del dovuto.', T='Alla cassa, se gli dai troppo resto.',
              D='Quando in paese è sparito qualcuno.', O='In giro per il paese, a qualsiasi ora.')
TONI = dict(R='lo rassicuri', D='gli metti un dubbio', C='lo mandi verso la chiesa', S='lo spingi verso i forestieri', V='parli di cibo vero', T='stai zitto')
SE = {'s2': 'dal 19 dicembre', 's2-3': 'dal 19 al 22 dicembre', 's3': 'dal 21 dicembre', 's4': 'dal 23 dicembre', 't+': 'se è vicino alla setta', 't-': 'se è vicino alla chiesa',
      'f+': 'se si fida di te', 'f-': 'se non si fida di te', 'p': 'se qualcuno è già sparito', 'q': 'se le strade sono chiuse', 'poi': 'subito dopo il discorso precedente',
      'a0': 'primo passo dell\'alleanza', 'a1': 'secondo passo dell\'alleanza', 'a2': 'terzo passo dell\'alleanza', 'a3': 'quarto passo dell\'alleanza'}
LUOGHI = dict(bar='al bar', chiesa='in chiesa o sul sagrato', casa='a casa', orto='nell\'orto', panchina='su una panchina', chiosco='al chiosco', trattoria='alla trattoria')
CAPITOLI = [
    ('Menu e schermo', [('menu', 'Menu e pausa', 'Prima di giocare, e quando premi Esc.'), ('opzioni', 'Opzioni', 'Le quattro schede: Audio, Schermo, Comandi, Gioco.'),
                        ('tasti', 'I tasti', 'Da Opzioni > Comandi > Cambia i tasti.'), ('schermo', 'Scritte fisse mentre giochi', 'Orologio, data, avvisi e aiuti.')]),
    ('Prologo', [('prologo1', '1. La serranda (1984)', 'Anna apre la bottega per la prima volta.'), ('prologo2', '2. Il sugo bruciato', 'In cucina, Anna ai fornelli.'), ('prologo3', '3. Il ballo', 'In bottega, dopo la chiusura.'),
                 ('prologo4', '4. La culla (1988)', 'È nata Giulia.'), ('prologo5', '5. Il pane (1992)', 'Giulia piccola impasta e si accorge del segno.'), ('prologo6', '6. Natale 1994', 'Le ricette, poi la passeggiata nella neve.'),
                 ('prologo7', '7. Gli spariti (marzo 1995)', 'Anna tiene il conto di chi non si trova più.'), ('prologo8', '8. La malattia (autunno 1995)', 'Anna sta male.'), ('prologo9', '9. Il terzo piatto', 'In casa sono rimasti in due.'),
                 ('prologo10', '10. Dicembre 1996', 'La cena, il bacio, lo specchio e la data.')]),
    ('Il primo giorno', [('primogiorno', 'La guida del primo giorno', 'Lunedì 16 dicembre: sono i pensieri del padre che ti dicono cosa fare. Escono in basso.')]),
    ('Casa e Giulia', [('casa', 'In casa', 'Oggetti e porte di casa.'), ('giulia', 'Giulia durante il giorno', 'Quando le parli, colazione, scuola, compiti.'), ('specchio', 'Lo specchio', 'Nel bagno.'), ('tv', 'La televisione', 'Telegiornale e televideo.'),
                       ('cucina', 'Cucinare', 'Il quaderno delle ricette di Anna e le ricette da fare insieme.'), ('sere', 'Le sere con Giulia', 'Quello che potete fare insieme dopo la chiusura.')]),
    ('La bottega', [('bottega', 'Clienti e cassa', 'Mentre servi.'), ('banco', 'Il banco del taglio', 'Salumi e formaggi a peso.'), ('scaffali', 'Scaffali, prodotti e prezzi', 'Nomi, etichette, prezzatrice.'),
                    ('registro', 'Registro e ordini', 'I conti e il listino del camion.'), ('consegne', 'Le consegne', 'Dal secondo giorno, per chi non può uscire.')]),
    ('Quaderno, pensieri e fatti del giorno', [('quaderno', 'Il quaderno', 'Si apre con J.'), ('giornata', 'Risvegli, avvisi e notte', 'Escono da soli col passare della giornata.'), ('storia', 'Lettere, manifesti e altoparlante', 'Cose da leggere o da sentire.')]),
    ('Il paese', [('paese', 'Strade, porte e mezzi', 'Cartelli, porte, vespa e ape, posti di blocco.'), ('botteghe', 'Le altre botteghe', 'Forno, macelleria, fioraia, sede dei forestieri.'), ('trattoria', 'La trattoria di Peppe', 'La lavagna e gli ordini.'),
                  ('bar', 'Il bar di Tonino', 'La sera, dopo la chiusura.'), ('chiesa', 'La chiesa', 'Messa, offerte, confessione, libro dei morti.')]),
    ('Natale e finale', [('novena', 'La Novena', 'Ogni sera in chiesa.'), ('finesettimana', 'Il sabato nel bosco', 'La gita con Giulia.'), ('pranzo', 'Il pranzo di Natale', '25 dicembre.'), ('passeggiata', 'La passeggiata di Natale', 'Dopo il pranzo.'), ('finale', 'I finali', 'Cambiano secondo come hai giocato.')]),
    ('Nomi delle persone', [('persone', 'Nomi e mestieri', 'Escono sopra le risposte e nel quaderno.')]),
    ('Altro', [('altro', 'Altre scritte', '')])]
GENTE = 'figlia vecchia parroco barista macellaio fioraia oste rosa concetta salvatore mimmo lucia vittorio profeta_elia profeta_nives agente1 agente2 agente3 Cliente Tutti scambi'.split()


def battuta(s, da, grezzo, k):
    prima = s[:da]; scambi = prima.rfind('Scambio[] Scambi')
    if scambi > 0:
        m = re.search(r'S\((\d+), "(\w*)", "(\w*)",(?:(?!\bS\().)*$', prima[scambi:], re.S)
        n = len(re.findall(r'"(?:\\.|[^"\\])*"', prima[scambi:][m.start():])) - 2  # i due nomi non contano
        a, b = (CHI.get(m[2], 'il primo'), CHI.get(m[3], 'il secondo')) if m[2] else ('il primo', 'il secondo')
        chi = f'{a} e {b}' if m[2] else 'Due paesani qualsiasi'
        return 'scambi', f'{chi}, per strada{dal(int(m[1]))}. Parla {(a, b)[n % 2]}{" (inizio)" if n == 0 else ""}.'
    chi = re.findall(r'\["?(\w+)"?\]\s*=', prima)[-1]
    cod = grezzo.split('|')[0]; stelle = cod.count('*'); cod = cod.strip('*'); tag = cod[2:]
    d = QUANDO.get(cod) or (f'Quando lo trovi {LUOGHI.get(tag, tag)}.' if cod[0] == 'L' else f'In giro, di {tag}.')
    if chi == 'figlia' or chi in ('fioraia', 'vecchia', 'lucia', 'concetta', 'rosa'): d = d.replace('gli pare', 'le pare').replace('gli dai', 'le dai').replace('lo trovi', 'la trovi')
    return chi, d[:-1] + dal((1, 5, 10)[stelle]) + '.' + (' {0} = chi è sparito per ultimo.' if '{0}' in grezzo else '')


def dal(giorno): return '' if giorno <= 1 else f', dal {15 + giorno} dicembre'


def discorso(s, da, grezzo, k):
    testa = re.findall(r'new\[\] \{ "(\w+)\|(\w+)\|([^|"]*)\|\w*"', s[:da])[-1]
    nome = CHI.get(testa[1], testa[1]); se = ', '.join(SE[c] for c in testa[2].split())
    if '|' not in grezzo: return testa[1], f'{nome} attacca discorso' + (f' ({se}).' if se else '.'), True
    tono = grezzo[0]; cosa = TONI[tono]
    if testa[1] in ('fioraia', 'vecchia', 'lucia', 'concetta', 'rosa', 'figlia', 'profeta_nives', 'maestra'): cosa = cosa.replace('lo ', 'la ').replace('gli ', 'le ')
    return testa[1], (f'Risposta che puoi scegliere: {cosa}.' if k == 1 else f'{nome}, se hai scelto la risposta qui sopra.'), False


# ---------------------------------------------------------------- il documento
def raccogli():
    """voci (numerate) e sezioni {id: [(numero, inizio di un dialogo)]}."""
    ctx = {(c['file'], c['grezzo'], c['k']): c for c in json.loads(CONTESTI.read_text(encoding='utf-8'))}
    voci, sez, visti = [], {}, set()
    for nome, s, da, grezzo, k, p, tag, interp in pezzi():
        chiave = (nome, grezzo, k)
        if chiave in visti: continue
        visti.add(chiave); capo = False; o = len(voci)
        if nome.endswith('Core/Battute.cs') or nome == 'Core/Battute.cs': dove, d = battuta(s, da, grezzo, k); dove = 'b:' + dove
        elif nome == 'Core/DiscorsiDati.cs': dove, d, capo = discorso(s, da, grezzo, k); dove = 'd:' + dict(cospirazionista='vittorio', maestra='lucia').get(dove, dove)
        else:
            c = ctx.get(chiave) or dict(s='altro', d='(contesto da scrivere)', o=0); dove, d, o = c['s'], c['d'], c['o']
        voci.append(dict(file=nome, grezzo=grezzo, k=k, interp=interp, mostrato=fuori(p, interp), d=d))
        sez.setdefault(dove, []).append((o, len(voci), capo))
    for riga in CREDITI.read_text(encoding='utf-8').splitlines():
        if not riga.strip() or riga.startswith('//') or riga.strip() == '{mappa}': continue
        voci.append(dict(file='crediti', grezzo=riga, k=0, interp=False, mostrato=riga.lstrip('# '), d='Titoletto.' if riga.startswith('#') else 'Riga dei titoli di coda.'))
        sez.setdefault('crediti', []).append((len(voci), len(voci), False))
    return voci, {k: [(n, c) for _, n, c in sorted(v)] for k, v in sez.items()}


def documento(voci, sez):
    from docx import Document
    from docx.enum.text import WD_ALIGN_PARAGRAPH
    from docx.oxml import parse_xml, OxmlElement
    from docx.oxml.ns import nsdecls, qn
    from docx.shared import Cm, Pt, RGBColor
    from xml.sax.saxutils import escape
    doc = Document(); pag = doc.sections[0]
    pag.page_width, pag.page_height = Cm(21), Cm(29.7)
    pag.left_margin = pag.right_margin = Cm(1.8); pag.top_margin = pag.bottom_margin = Cm(1.8)
    st = doc.styles; st['Normal'].font.name = 'Calibri'; st['Normal'].font.size = Pt(11); st['Normal'].paragraph_format.space_after = Pt(6)
    for n, dim, prima in (('Title', 28, 0), ('Heading 1', 22, 0), ('Heading 2', 15, 16)):
        x = st[n]; x.font.name = 'Georgia'; x.font.size = Pt(dim); x.font.bold = True; x.font.color.rgb = RGBColor(0x6E, 0x22, 0x1C)
        x.paragraph_format.space_before = Pt(prima); x.paragraph_format.space_after = Pt(6); x.paragraph_format.keep_with_next = True
        rf = x.element.get_or_add_rPr().get_or_add_rFonts()
        for a in list(rf.attrib):
            if 'Theme' in a: del rf.attrib[a]
        rf.set(qn('w:hAnsi'), 'Georgia')
    st['Heading 1'].paragraph_format.page_break_before = True
    largo = (1.25, 5.65, 10.5); tw = [int(c * 567) for c in largo]

    def cella(w, testo, pr='', fondo=''):
        corpo = '<w:br/>'.join(f'<w:t xml:space="preserve">{escape(r)}</w:t>' for r in testo.split(' ↵ '))
        return (f'<w:tc><w:tcPr><w:tcW w:w="{w}" w:type="dxa"/>{fondo}</w:tcPr><w:p><w:pPr><w:spacing w:before="50" w:after="50"/></w:pPr>'
                f'<w:r><w:rPr>{pr}</w:rPr>{corpo}</w:r></w:p></w:tc>')
    grigio = '<w:color w:val="595959"/><w:sz w:val="18"/>'

    def tabella(righe):
        sf = lambda c: f'<w:shd w:val="clear" w:color="auto" w:fill="{c}"/>'
        x = [f'<w:tbl {nsdecls("w")}><w:tblPr><w:tblW w:w="{sum(tw)}" w:type="dxa"/><w:tblBorders>'
             + ''.join(f'<w:{l} w:val="single" w:sz="4" w:space="0" w:color="C9C0B4"/>' for l in ('top', 'left', 'bottom', 'right', 'insideH', 'insideV'))
             + '</w:tblBorders><w:tblLayout w:type="fixed"/></w:tblPr><w:tblGrid>' + ''.join(f'<w:gridCol w:w="{w}"/>' for w in tw) + '</w:tblGrid>',
             '<w:tr><w:trPr><w:cantSplit/><w:tblHeader/></w:trPr>' + ''.join(cella(w, t, '<w:b/><w:sz w:val="18"/>', sf('E9DFCF')) for w, t in zip(tw, ('N.', 'Dove e quando', 'Testo da correggere'))) + '</w:tr>']
        for n, capo in righe:
            v = voci[n - 1]; f = sf('F6F0E6') if capo else ''
            x.append('<w:tr><w:trPr><w:cantSplit/></w:trPr>' + cella(tw[0], str(n), grigio, f) + cella(tw[1], v['d'], grigio, f) + cella(tw[2], nudo(v['mostrato']), '<w:sz w:val="22"/>', f) + '</w:tr>')
        doc._body._element.insert_element_before(parse_xml(''.join(x) + '</w:tbl>'), 'w:sectPr')
        doc.add_paragraph().paragraph_format.space_after = Pt(4)

    def foto(ident):
        for riga in didascalie:
            sid, nome, cm, testo = riga
            if sid != ident: continue
            p = doc.add_paragraph(); p.alignment = WD_ALIGN_PARAGRAPH.CENTER; p.paragraph_format.keep_with_next = True; p.paragraph_format.space_after = Pt(2)
            im = p.add_run().add_picture(str(FOTO / nome), width=Cm(cm)); im._inline.docPr.set('descr', testo)
            q = doc.add_paragraph(); q.alignment = WD_ALIGN_PARAGRAPH.CENTER; q.paragraph_format.keep_with_next = ident != 'voci'
            r = q.add_run(testo); r.italic = True; r.font.size = Pt(9.5); r.font.color.rgb = RGBColor(0x59, 0x59, 0x59)
    didascalie = [(a, b, float(c), d) for a, b, c, d in (r.split('\t') for r in (FOTO / 'didascalie.tsv').read_text(encoding='utf-8').splitlines() if r.strip())]

    doc.add_paragraph('Tutti i testi del gioco', style='Title')
    doc.add_paragraph('YOU ARE WHAT YOU EAT. Ogni scritta ha accanto dove e quando esce. Le foto fanno vedere il posto o la schermata.')
    for t in ('Correggi solo la colonna di destra, «Testo da correggere». Poi salva, chiudi Word e dimmi «applica i testi».',
              'Non cambiare il numero a sinistra: serve a rimettere la frase al suo posto.',
              'Per andare a capo premi Invio, come sempre.',
              'Le parti tra graffe, come {0} o {nome}, le riempie il gioco con un nome o un prezzo: spostale pure, ma non cancellarle.',
              'I segni <i> e </i> vogliono dire «corsivo da qui a qui»: lasciali.',
              'Per togliere una frase scrivi TOGLI al suo posto.',
              'Se vuoi dirmi qualcosa su una frase, usa un commento di Word: leggo anche quelli.'):
        doc.add_paragraph(t, style='List Bullet')
    p = doc.add_paragraph(); r = p.add_run('Indice'); r.bold = True; r.font.size = Pt(14)
    p = doc.add_paragraph()
    for tipo, testo in (('begin', ''), ('', 'TOC \\o "1-2" \\h \\z \\u'), ('separate', ''), ('t', 'Clic destro qui e «Aggiorna campo» per vedere l\'indice.'), ('end', '')):
        r = p.add_run()
        if tipo == 't': r.text = testo
        elif tipo: e = OxmlElement('w:fldChar'); e.set(qn('w:fldCharType'), tipo); r._r.append(e)
        else: e = OxmlElement('w:instrText'); e.set(qn('xml:space'), 'preserve'); e.text = testo; r._r.append(e)
    for titolo, parti in CAPITOLI:
        parti = [x for x in parti if x[0] in sez]
        if not parti: continue
        doc.add_heading(titolo, 1)
        for ident, nome, intro in parti:
            doc.add_heading(nome, 2)
            if intro: doc.add_paragraph(intro).paragraph_format.keep_with_next = True
            foto(ident); tabella(sez[ident])
    doc.add_heading('Le voci dei paesani', 1)
    doc.add_paragraph('Per ogni persona ci sono prima le battute, che escono da sole nei fumetti, poi i discorsi, dove scegli tu la risposta. Le righe più scure aprono un discorso nuovo; sotto trovi ogni tua risposta e subito dopo la reazione.')
    foto('voci')
    for chi in GENTE:
        b, d = sez.get('b:' + chi), sez.get('d:' + chi)
        if not b and not d: continue
        doc.add_heading(CHI[chi], 2); foto('p:' + chi)
        for che, righe in (('Battute', b), ('Discorsi a scelta', d)):
            if not righe: continue
            p = doc.add_paragraph(); p.add_run(che).bold = True; p.paragraph_format.keep_with_next = True
            tabella(righe)
    doc.add_heading('Titoli di coda', 1); foto('crediti'); tabella(sez['crediti'])
    # numero di pagina
    p = pag.footer.paragraphs[0]; p.alignment = WD_ALIGN_PARAGRAPH.CENTER
    p._p.append(parse_xml(f'<w:fldSimple {nsdecls("w")} w:instr="PAGE"><w:r><w:t>1</w:t></w:r></w:fldSimple>'))
    doc.core_properties.title = 'Tutti i testi del gioco'; doc.core_properties.author = ''; doc.core_properties.language = 'it-IT'
    for x in st.element.iter(qn('w:lang')): x.set(qn('w:val'), 'it-IT')
    doc.save(DOC)


def estrai():
    if DOC.exists() and ELENCO.exists() and 'forza' not in sys.argv:
        fatti, guai = applica(False)
        if fatti or guai: sys.exit('TESTI.docx ha correzioni non ancora applicate: prima «applica». Se restano solo frasi da togliere o note già viste: «estrai forza».')
    voci, sez = raccogli()
    note = {i for c in CAPITOLI for i, *_ in c[1]} | {'crediti', 'interno'} | {x + c for c in GENTE for x in ('b:', 'd:')}
    assert set(sez) <= note, set(sez) - note
    documento(voci, sez)
    ELENCO.write_text(json.dumps(voci, ensure_ascii=False, indent=0), encoding='utf-8', newline='\n')
    print(sum(len(v) for k, v in sez.items() if k != 'interno'), 'testi in', DOC.name, '-', len(sez.get('interno', [])), 'lasciati fuori perché non si vedono mai')


def leggi():
    """{numero: (contesto, testo)} dal documento, con le revisioni di Word accettate; e i commenti."""
    import zipfile
    from lxml import etree
    W = '{http://schemas.openxmlformats.org/wordprocessingml/2006/main}'

    def scritto(nodo):
        par = []
        for p in nodo.iter(W + 'p'):
            par.append(''.join(e.text or '' if e.tag == W + 't' else '\n' if e.tag in (W + 'br', W + 'cr') else ' ' if e.tag == W + 'tab' and e.getparent().tag == W + 'r' else '' for e in p.iter()))
        return '\n'.join(par).replace('\xa0', ' ').rstrip('\n').replace('\n', ' ↵ ')
    righe, note = {}, []
    with zipfile.ZipFile(DOC) as z:
        for tr in etree.fromstring(z.read('word/document.xml')).iter(W + 'tr'):
            tc = tr.findall(W + 'tc')
            if len(tc) != 3 or not scritto(tc[0]).strip().isdigit(): continue
            righe[int(scritto(tc[0]))] = (scritto(tc[1]), scritto(tc[2]))
            for c in tr.iter(W + 'commentReference'): note.append((c.get(W + 'id'), scritto(tc[0]).strip()))
        if 'word/comments.xml' in z.namelist():
            testi = {c.get(W + 'id'): scritto(c) for c in etree.fromstring(z.read('word/comments.xml')).iter(W + 'comment')}
            note = [f'[{n}] {testi.pop(i, "")}' for i, n in note]; note += [f'(fuori tabella) {t}' for t in testi.values()]
    return righe, note


def applica(scrivi=True):
    voci = json.loads(ELENCO.read_text(encoding='utf-8')); righe, note = leggi()
    cambi, guai, togli = {}, [], []
    for n, (d, t) in righe.items():
        v = voci[n - 1]
        if d.strip() != v['d'].strip(): note.append(f'[{n}] nel contesto: {d}')
        if nudo(t) == nudo(v['mostrato']): continue
        for a, b in (('’', "'"), ('‘', "'"), ('“', '"'), ('”', '"')):  # Word cambia da solo le virgolette
            if a not in v['mostrato']: t = t.replace(a, b)
        if nudo(t) == nudo(v['mostrato']): continue
        if t.strip() in ('TOGLI', ''): togli.append(n); continue
        cambi.setdefault((v['file'], v['grezzo']), []).append((n, v, nudo(t)))
    fatti, ctx = 0, json.loads(CONTESTI.read_text(encoding='utf-8'))
    for (nome, grezzo), lista in cambi.items():
        if nome == 'crediti':
            t = lista[0][2]; b = CREDITI.read_bytes().decode('utf-8'); nuova = ('# ' if grezzo.startswith('#') else '') + t.replace(' ↵ ', '\n')
            if not re.search('(?m)^' + re.escape(grezzo) + r'\r?$', b): guai.append(f'[{lista[0][0]}] non lo trovo più nei crediti'); continue
            if scrivi: CREDITI.write_bytes(re.sub('(?m)^' + re.escape(grezzo) + r'(?=\r?$)', lambda _: nuova, b, count=1).encode('utf-8'))
            if scrivi: lista[0][1].update(grezzo=nuova.split('\n')[0], mostrato=t)
            fatti += 1; continue
        parti = [grezzo] if lista[0][1]['interp'] else grezzo.split('|')
        try:
            for i, v, t in lista:
                p = parti[v['k']]; spazi = re.match(r'((?:\s|\\n)*).*?((?:\s|\\n)*)$', p, re.S)
                parti[v['k']] = spazi[1] + dentro(t, p, v['interp']) + spazi[2]
        except ValueError as e: guai.append(f'[{i}] {e}'); continue
        if not lista[0][1]['interp'] and any(Counter(re.findall(r'\{\w+\}', t)) != Counter(re.findall(r'\{\w+\}', v['mostrato'])) for _, v, t in lista):
            guai.append(f'[{lista[0][0]}] le parti tra graffe non corrispondono'); continue
        f = SRC / nome; b = f.read_bytes().decode('utf-8')
        if f'"{grezzo}"' not in b: guai.append(f'[{lista[0][0]}] non lo trovo più in {nome}'); continue
        if scrivi:
            f.write_bytes(b.replace(f'"{grezzo}"', '"' + '|'.join(parti) + '"').encode('utf-8'))
            for c in ctx:
                if (c['file'], c['grezzo']) == (nome, grezzo): c['grezzo'] = '|'.join(parti)
            for v in voci:
                if (v['file'], v['grezzo']) == (nome, grezzo): v['grezzo'] = '|'.join(parti); v['mostrato'] = fuori(parti[v['k']], v['interp'])
        fatti += len(lista)
    if scrivi and fatti:
        for dove, cosa in ((CONTESTI, ctx), (ELENCO, voci)): dove.write_text(json.dumps(cosa, ensure_ascii=False, indent=0), encoding='utf-8', newline='\n')
    print(fatti, 'testi cambiati.'); [print('DA GUARDARE', g) for g in guai]; [print('NOTA', x) for x in note]
    if togli: print('DA TOGLIERE A MANO:', togli)
    return fatti + len(togli) + len(note), guai


def prova():
    voci = json.loads(ELENCO.read_text(encoding='utf-8'))
    for v in voci:
        if v['file'] == 'crediti': continue
        p = v['grezzo'] if v['interp'] else v['grezzo'].split('|')[v['k']]
        assert dentro(v['mostrato'], p, v['interp']) == p, (v['file'], p)
    assert applica(False) == (0, []); print('a posto')


if __name__ == '__main__':
    sys.stdout.reconfigure(encoding='utf-8')
    dict(estrai=estrai, applica=applica, prova=prova)[sys.argv[1]]()
