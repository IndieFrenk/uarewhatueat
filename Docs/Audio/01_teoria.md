# Teoria audio: regole pratiche

Ricerca del 25/12/2026. **[nv]** = non verificato: conoscenza generale o scelta di progetto, non letta in una fonte aperta. I numeri [nv] sono punti di partenza da tarare a orecchio e con le misure. Le pagine di audiokinetic.com hanno risposto 403: di quelle valgono solo gli estratti mostrati dalla ricerca.

## 1. Psicoacustica

- Due suoni vicini in frequenza si mascherano: la mascheratura è massima a frequenze vicine e agisce anche nel tempo (prima e dopo). Ai suoni importanti dare una banda libera, non più volume.
- Il mascheramento verso l'alto è più forte di quello verso il basso: un rombo grave copre i medi, non il contrario. Passa-alto a 80–150 Hz su tutto ciò che non deve avere peso. [nv]
- I gravi richiedono molta più energia per sembrare forti quanto i medi (curve isofoniche, ISO 226 rivista nel 2003). Un bordone o un tuono letti «bassi» dal metro possono sparire su altoparlanti piccoli: aggiungere armoniche a 150–500 Hz [nv].
- L'orecchio è più sensibile a 2–5 kHz [nv]: riservarla a transienti di feedback (cassa, campanello, soldi), tenerla bassa nei loop lunghi.
- Fatica d'ascolto: evitare rumore continuo ricco di 2–8 kHz, risonanze strette e ripetizioni identiche; prevedere momenti di quiete. [nv]
- Ogni suono frequente (passi, scanner, sportelli): almeno 4 varianti, pitch ±5 %, volume ±2 dB, mai la stessa due volte di fila. Scomporre in strati randomizzati riduce la ripetizione (i valori sono [nv]).

Fonti: [mascheramento temporale](https://en.wikipedia.org/wiki/Temporal_masking) · [mascheramento, Siemens](https://community.sw.siemens.com/articles/en_US/Knowledge/masking) · [percezione del volume, Indiana University](https://cmtext.indiana.edu/acoustics/chapter1_loudness.php) · [varianti e strati, A Sound Effect](https://www.asoundeffect.com/game-audio-immersion/)

## 2. Sound design

### Struttura e strati
- Ogni impatto = transiente (0–15 ms, rumore a banda larga) + corpo (15–150 ms, modi risonanti: dice il materiale) + coda (smorzamento e stanza). Sintetizzare i tre separati. [nv]
- Strati: massimo 3, ciascuno con la sua banda (grave = peso, medio = materiale, acuto = dettaglio). [nv]
- Foley: conta il gesto più dell'oggetto; scomporre l'azione (maniglia, anta, battuta) e randomizzare i pezzi.
- Attacco sotto 2 ms = click duro; 5–20 ms = morbido. Fade di 3–5 ms a inizio e fine di ogni file per evitare click. [nv]

### Sintesi modale (materiali rigidi)
- Un colpo è una somma di sinusoidi smorzate: a·exp(−t·f/d)·sin(2πft). Il modo a frequenza f scende a 1/e in **d/f secondi**; quindi T60 ≈ 6,9·d/f. I modi acuti muoiono prima.
- d = 1/(π·tanφ) è il parametro del materiale, indipendente dalla forma (ipotesi del modello).
- **Lo smorzamento conta più della frequenza** nel riconoscere il materiale. Nei test (modi da 100 a 1000 Hz, d da 3 a 300): d basso → gomma, legno; d alto → vetro, acciaio. A frequenza alta si sente più «vetro», meno «gomma».
- Oggetto più grande = modi più bassi e coda più lunga (stesso d). Punto di colpo diverso = stesse frequenze, ampiezze diverse: è il modo più economico per fare varianti.

Fonti: [Klatzky, Pai, Krotkov 2000](https://www.cs.ubc.ca/labs/lci/papers/docs2000/pai-KlaPai00.pdf) · [smorzamento e materiale, McGill/JASA](https://mcgill.ca/mpcl/files/mpcl/smc_2010_jasa.pdf)

### Ricette per materiale (valori di partenza, tutti [nv] salvo l'ordine degli smorzamenti)

| Materiale | d indicativo | Modi (Hz) e rapporti | Rumore / transiente | T60 tipico |
|---|---|---|---|---|
| Legno (banco, scaffale, porta) | 8–30 | 150–900; 1 : 2,3 : 4,1 (inarmonici, pochi) | rumore passa-basso 3 kHz, 5 ms | 0,08–0,35 s |
| Vetro (bottiglia, bicchiere, vetrina) | 150–300 | 900–6000; 1 : 2,7 : 5,2 | click brillante >4 kHz, 2 ms | 0,4–1,5 s |
| Metallo (cassa, barattolo, campanello) | 100–300 (lamiera sottile 40–80) | 300–8000; molti modi inarmonici, coppie scostate 0,5–2 % per i battimenti | click 3–8 kHz | 0,2–3 s |
| Carta, cartone, sacchetto | non modale | nessun modo netto; cartone: un «tonfo» a 150–400 | raffica di 20–80 grani da 1–5 ms, passa-banda 2–9 kHz, densità irregolare | 0,1–0,5 s |
| Neve (passo) | non modale | tonfo 80–200 sotto il tallone | 2 gruppi (tallone, punta) di grani a 1–6 kHz per 150–300 ms; squittio tonale 600–1500 Hz solo con gelo forte | 0,3 s |
| Pietra, mattonella | 5–20 | 400–3000, densi e deboli | transiente netto a banda larga, coda data dalla stanza | 0,03–0,15 s |
| Stoffa (grembiule, cappotto) | non modale | nessuno | rumore rosa passa-banda 300 Hz–3 kHz, inviluppo lento (attacco 20–60 ms) | 0,15–0,4 s |

- Neve: più è fredda più è croccante e squittisce (verso −10 °C); vicino a 0 °C è ovattata e acquosa. Fonti: [temperatura e neve](https://www.inkl.com/news/does-the-temperature-affect-the-sound-of-snow-underfoot), [Acoustic Atlas](https://www.lib.montana.edu/acoustic-atlas/acoustic-atlas-blog/posts/squeaky-snow.html).
- Passi e neve: la sintesi granulare va bene per la tessitura, meno per il colpo: aggiungere sempre uno strato d'impatto. Fonte: [tesi sui passi granulari](https://caigpritchardsa.myblog.arts.ac.uk/?p=128).
- Vento: rumore filtrato con passa-banda che si muove lentamente; per l'ululato banda stretta risonante 300–900 Hz [nv]. Raffiche sparse a tempi e posizioni casuali invece di un loop unico. Fonti: [Farnell, Designing Sound, patch](https://mitp-content-server.mit.edu/books/content/sectbyfn/books_pres_0/8375/designing_sound.zip/practical18.html), [Night in the Woods, GDC 2018](https://www.thumbsticks.com/gdc-18-sound-design-night-in-the-woods/).

## 3. Spazio

- Ogni suono del mondo ha Spatial Blend = 1; interfaccia, musica e pensieri = 0. Sorgenti 3D mono: in 3D i canali vengono comunque sommati.
- Dentro Min Distance il volume è massimo. Rolloff logaritmico: cala subito e non sparisce; lineare: arriva a zero a Max Distance. Per suoni che devono tacere oltre una stanza usare lineare o curva Custom.
- Valori di partenza [nv]: voce/nuvoletta min 1,5 m, max 12 m; oggetti di bottega min 1, max 10; campana min 20, max 600; motore Ape/Vespa min 3, max 60.
- Lontananza = meno volume + meno acuti + più riverbero relativo. Oltre 20 m passa-basso verso 4 kHz; oltre 80 m verso 1,5 kHz. [nv]
- Occlusione (muro, porta chiusa): il motore non la calcola da solo, serve un raycast nostro; applicare −6…−12 dB e passa-basso 800–2000 Hz con transizione 100–200 ms [nv]. Ostruzione (ostacolo parziale): filtrare il diretto, lasciare il riverbero [nv].
- Riverbero (T60) [nv]: bottega piena di merce 0,4–0,6 s; cucina 0,6–0,9 s; chiesa 2,5–4 s; strada innevata quasi secco (la neve assorbe), al più un'eco lontana di valle 200–600 ms.
- Doppler 0 per tutto tranne i veicoli (0,5–1). [nv]

Fonti: [Unity 6, Audio Source](https://docs.unity3d.com/6000.0/Documentation/Manual/AudioSource-reference.html) · [Audiokinetic, distanza e riflessioni](https://blog.audiokinetic.com/a-wwise-approach-to-spatial-audio-part-1) · [Audiokinetic, transmission loss](https://www.audiokinetic.com/en/blog/transmission-loss-practical-application-in-unreal/) · [Audiokinetic Q&A, occlusione](https://audiokinetic.com/qa/155/occlusion-and-obstruction)

## 4. Atmosfera

- Mai silenzio digitale: il vuoto totale sembra un guasto e toglie tensione. «Silenzio» = fondo a circa −50 LUFS (valore [nv]) con un solo dettaglio (frigo, orologio, vento).
- La paura nasce dal contrasto: togliere uno strato familiare (il frigo si ferma, la campana non suona) vale più di aggiungerne uno. [nv per l'esempio]
- L'ambiguità inquieta: suoni che possono essere innocui o no (un passo sopra, una sedia trascinata), rari e non ripetibili a comando.
- Semi-silenzio e bordoni gravi sono strumenti di tensione collaudati; le affermazioni fisiologiche sugli infrasuoni sono deboli e le casse non li riproducono: non usarli.
- Diegetico = ha una fonte nel mondo (radio, zampognaro, campana): va spazializzato. Non diegetico = punteggiatura emotiva. Il passaggio dall'uno all'altro (la melodia della radio che diventa colonna sonora) è un effetto da spendere poche volte. [nv]

Fonti: [silenzio e orrore](https://www.wayline.io/blog/silence-is-scary-sound-design-horror-games) · [W. Phillips, semi-silenzio](https://gamedeveloper.com/audio/composing-video-game-music-to-build-suspense-part-5-semi-silence) · [W. Phillips, bordoni](https://gamedeveloper.com/audio/composing-video-game-music-to-build-suspense-part-4-drones-of-dread)

## 5. Musica

- Modi [nv]: dorico = popolare, malinconico ma caldo (giorno); eolio = lutto (sera); frigio = minaccia, rito (setta); misolidio = festa rustica, affine al suono di zampogna.
- Armonia sopra un bordone fisso tonica+quinta: melodia per gradi congiunti, ambito di un'ottava. La tensione si fa con note contro il bordone (♭2, ♯4), non con accordi nuovi. [nv]
- Ritmo [nv]: novena/pastorale 6/8 lento (punto = 50–60); tarantella 6/8 veloce (punto = 120–150); setta = pulsazione regolare senza slancio, 60 bpm.
- Timbro: legno, ance, corde pizzicate, voce a bocca chiusa; pad sintetici solo dove qualcosa non è naturale (coerente con il tema industriale/naturale). [nv]
- Leitmotiv: 3–6 note riconoscibili, legati a persone o luoghi e trasformati col racconto (registro, modo, strumento). Proposta [nv]: Giulia, casa, setta.
- Musica a strati verticali: stem della stessa lunghezza e tempo, avviati insieme con `AudioSource.PlayScheduled` e mossi solo di volume (dissolvenze 1–4 s). Cambio di brano = ri-sequenziamento orizzontale a fine frase. [nv per le durate e l'API]
- La musica non deve suonare sempre: brani di 60–120 s con pause lunghe di solo ambiente (1–4 min). [nv]

Fonti: [tecniche di musica dinamica (tesi)](https://etheses.whiterose.ac.uk/27365/1/Chapters/Chapter%203/Chapter%203.html) · [funzioni del leitmotiv, DiGRA](https://dl.digra.org/index.php/dl/article/view/1820) · [leitmotiv anche per i luoghi](https://scholar.valpo.edu/cus/1254)

## 6. Mix

- Gerarchia: 1) voci e suoni di trama, 2) feedback del giocatore (cassa, prendi/posa), 3) eventi del mondo, 4) ambiente, 5) musica. [nv per l'ordine]
- Gruppi mixer [nv]: Master → Musica, Ambiente, Effetti, Voci, Interfaccia. Uguali ai canali di `Suono.cs` se coincidono.
- Ducking: un Send dal gruppo Voci verso un Duck Volume su Musica e Ambiente; abbassare di 4–8 dB, attacco ~100 ms, rilascio 300–800 ms. Un esempio di tutorial usa soglia −40 dB, rapporto 300 %, attacco 100 ms, rilascio 200 ms.
- Snapshot per gli stati (bottega, sera, chiesa, notte/minaccia, pausa), transizione 1–3 s [nv].
- Togliere solo ciò che è davvero in conflitto con la voce, non tutto il paesaggio.
- Dinamica: gioco quieto, i picchi si conservano per pochi momenti. Niente limiter spinto. [nv]

### Obiettivi di loudness (scelti)
| Misura (ITU-R BS.1770) | Obiettivo |
|---|---|
| Integrato del mix, registrando 20–30 min di gioco tipico | **−23 LUFS ±2** |
| True peak del master | **≤ −1 dBTP** |
| File sorgente: picco | ≤ −3 dBTP [nv] |
| Musica da sola, in gioco [nv] | −28…−24 LUFS |
| Ambienti [nv] | −35…−28 LUFS |
| Voci / mormorii [nv] | −23…−20 LUFS a breve termine |

Non esiste uno standard PC. La scelta sta nella fascia console (−24 ±2 LUFS, picco −1 dBTP secondo IESD; l'ITU riporta −24 ±2 console e −18 ±2 portatili) e coincide con il vecchio −23 ±2 attribuito a Sony ASWG-R001. Per il mobile IESD indica −16 ±2: non è il nostro caso.

Fonti: [IESD Mix Ref Levels](https://www.audiogang.org/wp-content/uploads/2015/04/IESD-Mix-Ref-Levels-v03.02.pdf) · [ITU-R BS.2434](https://www.itu.int/dms_pub/itu-r/opb/rep/R-REP-BS.2434-2018-PDF-E.pdf) · [ASWG citata in slide](https://www2.slideshare.net/GameConnection/mixing-for-games-levels-and-more-jocelyn-daoust) · [Unity, mixer, send e snapshot](https://docs.unity3d.com/6000.0/Documentation/Manual/AudioMixerInspectors.html) · [Audiokinetic, mix chirurgico dei dialoghi](https://www.audiokinetic.com/en/blog/surgical-dialogue-mix) · [Audiokinetic, HDR](https://www.audiokinetic.com/en/blog/wwise-hdr-overview-and-best-practices-for-game-mixing)

## 7. Impostazioni Unity 6

- Sorgenti in WAV 16 bit 44,1 o 48 kHz; la compressione la fa l'importatore. [nv]
- Effetti corti: **PCM** + Decompress On Load. Rumorosi e frequenti (passi, impatti): **ADPCM** (3,5 volte più piccolo di PCM, poca CPU). Medi e musica: **Vorbis** (cursore Quality).
- Decompress On Load è il predefinito; per Vorbis occupa circa 10 volte più RAM che compresso: non usarlo sui file grandi.
- Musica e ambienti lunghi: **Streaming** (circa 200 KB di sovraccarico per clip; ogni istanza decodifica per conto suo). Gli stem sincroni: Compressed In Memory o Streaming con `PlayScheduled` [nv], da provare.
- Force To Mono per tutto ciò che è 3D (il mono esce più piano: Normalize è attivo di default).
- Load In Background per i file grandi; Preload Audio Data attivo per gli effetti, così non c'è ritardo alla prima riproduzione.
- Voci: Max Real Voices 32, Max Virtual Voices 512 di default; oltre le reali i suoni diventano virtuali in base a Priority e volume. Priorità (0 = massima) [nv]: musica/voci 0–32, giocatore 64, mondo 128, ambiente lontano 200.
- Limite di copie contemporanee per suono (es. passi clienti ≤ 4) da fare nel codice [nv].
- Varianti: Unity 6 ha l'Audio Random Container come risorsa di un Audio Source; in alternativa un array nel codice.

Fonti: [Unity 6, Audio Clip import](https://docs.unity.com/en-us/engine/6000.0/manual/audio/reference/class-audio-clip) · [Audio Manager](https://docs.unity3d.com/6000.0/Documentation/Manual/class-AudioManager.html) · [Audio Source](https://docs.unity3d.com/6000.0/Documentation/Manual/AudioSource-reference.html)
