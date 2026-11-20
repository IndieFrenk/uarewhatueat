# Revisione R1: bottega, chiosco-bar e pineta, gioco contro foto

Revisore: R1 (Opus), in sola lettura. Ho guardato le foto 02, 03, 04 e 06 e gli screenshot gioco_00, 03, 04, 06, 07, 08 e 09. Ho incrociato con `bottega_nuova.py`, `laghetto_nuova.py`, `canolo_nuova.py`, `Canolo.cs`, `WorldBuilder.cs`, `canolo_nuova.json`, con la scena `Game.unity` (luce) e con i geojson OSM.
Coordinate di gioco: x est, z nord. Bottega: porta (3, -0,45). Chiosco: porta (37,5, -15).

Aree:
- **[PY-B]**: `bottega_nuova.py`
- **[PY-L]**: `laghetto_nuova.py`
- **[LAYOUT]**: `canolo_nuova.py`, cioè `canolo_nuova.json`
- **[C#]**: `Canolo.cs` / `WorldBuilder.cs` / scena

---

## A. Problemi certi, in ordine di gravità

### A1. Pineta: pali nudi invece di un bosco (grave, la vista principale del bar)
- **Nel gioco (06, 08, 09):** una selva di tronchi rosso-bruni lisci e grossi, alti fino a 30 m. Le chiome sono solo in cima (sopra 14-20 m), con il cielo che passa tra i fusti. In 09 i tronchi sono parallelepipedi a sezione quadrata con una texture a pois.
- **Nella foto 06:** al margine il verde parte da 3-5 m. È un muro scuro e continuo, i tronchi sono sottili, grigio-bruni, e si vedono solo nei varchi. Altezza intorno ai 20 m.
- **Cause:**
  - `laghetto_nuova.py:252`: `y0 = H - 0.33*H*0.98`. La chioma parte a 0,67 H per tutti gli alberi, compresi quelli di bordo.
  - `laghetto_nuova.py:251`: raggio del fusto 0,3 m (0,34 per H 25), cioè 0,6-0,7 m di diametro. Il colore `#5a4636` più la texture corteccia lo rendono rossastro.
  - `laghetto_nuova.py:329` e `canolo_nuova.py:387`: H 20/22,5/25 moltiplicato per una scala da 0,85 a 1,2 dà da 17 a 30 m.
  - `Canolo.cs:946`: oltre 16 m dal poligono "area" si posa `pino_laricio_lod`, che ha un fusto `prisma(...,4)` a 4 lati (`laghetto_nuova.py:269`). Da qui i tronchi quadrati di 09, e da 16 m si vedono anche dal piazzale.
- **Correzione [PY-L]:**
  - Aggiungere a `pino_laricio()` un parametro `base` (frazione di H da cui partono i rami). Creare 2 varianti di bordo `pino_laricio_bordo_0/1` con `base=0.2` e palchi ogni ~1,5 m (livelli = 10-12), con ciuffi bassi più larghi (R 2,0-2,4).
  - Nelle varianti interne usare `base=0.45`.
  - Fusto: `r0 = 0.2*(H/22)`, colore `#6b5f52`.
  - LOD: fusto a 6 lati e cono più basso (y0 ~ 0,45 H).
- **Correzione [LAYOUT]:**
  - Scala `rng.uniform(.9, 1.05)` e H 18/20/22, per un'altezza di 16-23 m.
  - Marcare come "bordo" (nuovo campo, oppure variante 3-4) gli alberi entro 4 m dal lato nord dei rettangoli PINETA e dal lato verso Via Manzoni.
- **Correzione [C#]:** in `Pineta()` usare la variante di bordo per `d < 6` e alzare la soglia del LOD a ~30 m.

### A2. Pino piantato in mezzo alla scalinata, che sale a un gradone e poi cade nel vuoto (grave: compenetrazione)
- **Nei dati (`canolo_nuova.json`):** l'albero `[14.22, -16.28]` sta dentro l'impronta della scalinata, che con pivot (14,5, -14,5) e yaw 180 occupa x 12,85..16,15 e z -14,3..-18,1. Il fusto attraversa i gradini. Altri pini cadono a ridosso: (14,27, -19,98) chiude la cima della scala, (16,93, -16,04) è a 0,8 m dallo steccato destro.
- **Causa:** `canolo_nuova.py:380-388`. La griglia della pineta riempie tutto il rettangolo `PINETA[0] = (11,-96,19,-16)` senza escludere gli oggetti del laghetto.
- **Altro problema:** la scalinata sale di 7 × 0,17 = 1,19 m fino a un pianerottolo pieno (`scalinata_steccato`, `laghetto_nuova.py:171-178`). Dietro il terreno è piatto: il rettangolo `Plateau` (-40,-22,46,14) di `Canolo.cs:29` sta a -0,15, quindi in cima c'è un gradino di 1,2 m nel vuoto. Nella foto 06 la scala sale su una scarpata erbosa e la pineta sta più in alto.
- **Correzione [LAYOUT]:** scartare gli alberi dentro questi rettangoli:
  - (12,3..16,7, -22..-13,5), scala più corridoio d'accesso di 1,5 m;
  - l'impronta del chiosco, della fontana e della tettoia allargata di 1,5 m.
- **Correzione [C#]:** in `Base()` (`Canolo.cs:234`) aggiungere una scarpata: per x 10..46 (raccordata in 2 m ai lati), `h += 1.2f * SmoothStep(0,1,(-15.5f - Z)/2.6f)` a ovest di x=19, e lo stesso con inizio a z=-20,5 dietro chiosco, fontana e tettoia, così non affondano. In alternativa, ridurre la scalinata a 3 gradini (`N=3`) e togliere il pianerottolo pieno.

### A3. Ordine di chiosco, fontana, tettoia e scalinata diverso dalla foto
- **Foto 06**, da sinistra a destra, guardando a sud dal piazzale: chiosco, steccato, prato, fontana, **scalinata**, strada in salita con lampione, **tettoia** oltre la strada. La tettoia è l'oggetto più a destra (più a ovest), separata dagli altri da una strada.
- **Nel gioco (`canolo_nuova.py:374-377`):** chiosco x 37,5, fontana 29,5, **tettoia 24,3**, **scalinata 14,5**. Tettoia e scalinata sono scambiate e manca la strada. Nello screenshot 06 la tettoia è attaccata alla fontana.
- **Correzione [LAYOUT]:** scalinata subito a destra (ovest) della fontana: x = fontana - 3,5. Tettoia a ovest della scalinata, oltre un varco di 6-7 m per la strada, con il fronte verso la strada (yaw 90 o 270, secondo il lato). Vedi B1 per la posizione assoluta, che conviene decidere prima.

### A4. Materiali procedurali lucidi: asfalto, piazzale e lettiera riflettono il cielo
- **Nel gioco (06, 09):** il suolo della pineta è grigio chiaro con un riflesso speculare, anche se il colore è `Litter` (0,2; 0,16; 0,1), cioè marrone scuro. L'asfalto del piazzale è grigio-blu uniforme e piatto.
- **Nella foto:** asfalto grigio opaco con rattoppi e buche, terra e aghi bruni sotto i pini.
- **Causa [C#]:** `WorldBuilder.cs:348` crea `new Material(URP/Lit) { color = c }` senza impostare `_Smoothness`, che quindi resta al default 0,5. A luce radente il suolo riflette il cielo. Riguarda `Grid()` (piazzale e lettiera, `Canolo.cs:833-849, 934`), le strade e le primitive.
- **Correzione:** in `Mat()` mettere `m.SetFloat("_Smoothness", 0.08f)` e, se non è emissivo, anche `m.SetFloat("_SpecularHighlights", 0)` e `m.EnableKeyword("_SPECULARHIGHLIGHTS_OFF")`. Per la lettiera della pineta conviene anche una texture terra/aghi (c'è già `terra` in `obj_v3/texture`) al posto del colore piatto.

### A5. Sole senza ombre: veranda, pensilina, balconi e chiosco sembrano incollati alla facciata
- **Causa:** nella scena `Game.unity` la Directional Light ha `m_Shadows: m_Type: 0` (riga ~71671) e nessuno script la attiva (`Atmosphere.cs` tocca solo la nebbia). In più i pini si posano con `shadow=false` (`Canolo.cs:947`, `Put(...)` senza il parametro).
- **Effetto:** la veranda della bottega sporge davvero di 0,55 m (`bottega_nuova.py:333`), ma vista di fronte (03) sembra una finestra piatta. La pensilina non fa ombra sulla porta e la pineta non è scura dentro: la foto 06 è buia sotto le chiome.
- **Correzione [C#]/scena:**
  - Sole con `LightShadows.Soft`, impostato in `WorldBuilder` o nella scena.
  - Nell'asset URP: shadow distance 60-80 m, 2 cascate.
  - `Put(name, …, shadow: true)` per i pini a d < 30.
  - Costo stimato: modesto (~100 mila triangoli di pini in shadow pass).

### A6. Scritte del piazzale capovolte per chi guarda il chiosco
- **Nel gioco (06):** "TELESIO" e "4 NOVEMBRE" si leggono capovolte dal piazzale. Le lettere a quadretti (passo 0,12 m) danno moiré e aliasing a luce radente.
- **Nella foto 06:** la scritta si legge da chi sta sul piazzale e corre nel verso della strada che sale a destra.
- **Causa [LAYOUT]:** `canolo_nuova.py:363` posa con yaw 0. Il modello (`laghetto_nuova.py:311`) si legge "con +z in alto", cioè da sud.
- **Correzione:**
  - yaw 180. Ancora meglio: allinearla alla strada in salita (B1), ruotata come nella foto, a ~2 m dal bordo destro del piazzale.
  - Aliasing: MSAA 4x nell'asset URP, oppure tratti più larghi in `riga_scritta(…, wd=0.16, hd=0.4)`.
  - Le altre scritte con alpha (`scritta_*`, `Canolo.cs:600`) vogliono texture con mipmap e alpha-to-coverage.

### A7. Mancano gli steccati a croce lungo il piazzale e il prato
- **Foto 06:** steccati a croce di Sant'Andrea lunghi:
  - sul piazzale, davanti e a destra del chiosco (in diagonale);
  - a sinistra del chiosco;
  - lungo tutto il ciglio della scarpata, dalla fontana alla strada.
- **Nel gioco:** steccati solo sui fianchi della scalinata (08).
- **Correzione [PY-L]+[LAYOUT]:**
  - In `laghetto_nuova.py` estrarre da `scalinata_steccato()` un modulo `steccato_croce` da 2 m (pali 0,12, altezza 1,05, due croci per campata).
  - In `canolo_nuova.py`, file da posare:
    - z = -14,3 da x 16 a 27 (ciglio, seguendo il terreno con `t=1`);
    - una campata diagonale da (27, -14) a (31, -12,5) davanti al chiosco;
    - x 43..46 a z -14,3.

### A8. Il chiosco sta sul prato, non sull'asfalto
- **Nel gioco (06, 08):** tra il piazzale, che finisce a z = -13,9, e il fronte del chiosco (-15) c'è una striscia d'erba di 1,1 m. Il chiosco poggia sul verde.
- **Nella foto 06:** il chiosco esce dall'asfalto, con le auto parcheggiate a 2 m dal banco.
- **Causa [LAYOUT]:** `Z_PIAZZALE = -13.9` (`canolo_nuova.py:49`) contro `CHIOSCO_Z = -15.0` (`:51`).
- **Correzione:** `Z_PIAZZALE = -15.3` per il tratto x 30..46, poligono a L, oppure portare il chiosco a z = -14,0. Le barriere vanno spostate di conseguenza: `area`, ultimi vertici.

### A9. Facciata della bottega: pensilina stretta, insegna «Salumi» piccola, sedie che non sono monoblocco
Ho confrontato la foto 03 e lo screenshot 03 a parità di inquadratura. Scala della foto: facciata 6,8 m = 725 px.

**Pensilina (`bottega_nuova.py:322-329`)**
- Nella foto è larga ~3,1 m: va da 0,45 m oltre lo spigolo sinistro, sopra la casa grigia, fino a ~2,7 m dallo spigolo. Ha la fascia in legno marrone sottile (~10 cm) e due mensole curve grosse in legno.
- Nel gioco è larga 1,95 m (`px0, px1 = 0.25, 2.2`), con una fascia quasi nera alta 28 cm (`caja(..., 2.38, ..., 2.66, ...)`, MARRONE `#3a261c`) e mensole a tubo sottile r 0,035 che sembrano ganci neri.
- **Correzione:**
  - `px0, px1 = -0.85, 2.3`;
  - fascia da 2.52 a 2.64 in legno `#5a3a22`;
  - `catena(..., r=0.07)` color legno, oppure mensola sagomata con `estrudi` (profilo a quarto di cerchio 0,9 × 0,5, spessore 0,08).
  - Le tegole viste da sotto: aggiungere un intradosso in legno chiaro (`#7a5a38`), così non si vede nero.

**Insegna «SALUMI E FORMAGGI» (`:306`)**
- Nella foto misura ~1,0 × 1,15 m, tra 1,5 e 2,7 m d'altezza. Nel gioco ~0,72 m di larghezza e caratteri minuscoli.
- **Correzione:** `larg 1.0`, glifo `h ≈ 0.11`, `y_top 2.75`, cx 6.0.

**Sedie (`sedia()`, `:191-210`)**
- Lo schienale è fatto di 5 stecche separate da vuoti (ciclo `for i in range(5)`, `:206`) e nello screenshot 03 sembrano sedie da osteria a pioli.
- Il monoblocco anni 90 della foto ha schienale pieno, con 3-4 asole strette.
- **Correzione:** un solo `obliquo` da -0,21 a 0,21 e 3 asole scure di 0,02 × 0,18. Gambe a sezione piena svasata (`tubo` r 0,035→0,045).

**Vetrina e porta**
- Il materiale `vetro` (`geo.MATERIALI`: texture `vetro`, smoothness 0,85) dà chiazze azzurre (03, 04).
- **Correzione:** per i vetri della bottega usare `liscio` `#1d2528` più la riflessione dell'ambiente, oppure una texture vetro meno contrastata.
- La tendina di pizzo sulla porta, citata nel commento di `:310`, non è modellata. Aggiungere un pannello `tessuto` `#e9e4d6` di 0,5 × 2,0 sul lato sinistro del varco.

**Veranda (`:332-351`)**
- La geometria è giusta: sporge di 0,55 m e ha il telaio marrone.
- Visti di fronte senza ombre, la base metallica scura (`:335`, `metallo #4a4540` a y 3,8) sembra una mensola sospesa e il parapetto rosso si confonde con il muro.
- **Correzione:** base in `pietra`/`intonaco` bianco `#e6dfd0` spessa 8 cm, come il bordo chiaro della foto. Telai portati a 0,12 m. Con le ombre (A5) la sporgenza diventa leggibile.

### A10. Zoccolo della casa ocra in pietra a opus incertum invece che a lastre
- **Nel gioco (03, 04, 07):** pietre poligonali grigie, che danno nell'occhio.
- **Nella foto (03, 04):** lastre rettangolari di marmo chiaro (travertino) alte ~0,95 m, con giunti verticali.
- **Causa [PY-B]:** `bottega_nuova.py:420` usa il materiale `pietra` (texture a pietre irregolari).
- **Correzione:** materiale `piastrelle_muro` o `liscio` `#d8d2c2`, con giunti verticali ogni 0,6 m resi con listelli `#b8b2a0` da 1 cm.
- La stessa texture compare nella fontana (A11) e nella base della tettoia: va bene per il muretto a secco, non per le lastre.

### A11. Fontana troppo grande e "a pozzo"
- **Nel gioco (06, 08):** un'edicola di 2,9 × 2,0 m alta 2,8 m in pietra irregolare, alta quanto il chiosco.
- **Nella foto 06:** una fontanella bassa (~1,6-1,8 m al colmo, larga ~1,5 m) in muratura intonacata grigia, con tettuccio a due falde in cemento. Davanti c'è un piccolo cippo chiaro con una testa rossa.
- **Causa [PY-L]:** `fontana_tettoia()` (`laghetto_nuova.py:110`), dimensioni e materiale `pietra`.
- **Correzione:** scala 0,65 (larghezza 1,9, colmo 1,85), materiale `cemento` `#a8a49a` con colature. Aggiungere un cippo `prisma` r 0,12 alto 0,9, `#d8d4c8` con cappello `#b03a2a`, a 1,2 m davanti a destra.

### A12. Cache dei modelli che si "avvelena" (integrazione, già vista da S7 e confermata)
- **Causa:** `Canolo.cs:634` mette in cache `null` in `vegParts` quando la mesh non è leggibile, e `Build()` (`:123`) non svuota `vegParts`. Un secondo «Cuoci il mondo» non posa più nulla e non lo dice.
- **Correzione [C#]:** `vegParts.Clear(); sharedMats.Clear();` in `Build()` accanto agli altri `Clear()`, e non memorizzare il risultato quando è `null`.

---

## B. Problemi dubbi (da confermare con Francesco o con il satellite)

### B1. Il bar non è «quasi di fronte» alla bottega
- **Nel gioco (gioco_00):** il chiosco è 34,5 m a est e 14,5 m a sud della porta della bottega, a 37 m e a ~67° dall'asse dello sguardo di chi esce. Il punto OSM `amenity=bar` (32,86, -11,86 in Unity) è già 30 m a est. In più `canolo_nuova.py:51` sposta il chiosco di +4,6 m in x e -3,1 m in z, quindi ancora più lontano.
- **Dati OSM (frame del LEGGIMI):** il bar sta 29,5 m prima dell'innesto di Via Manzoni lungo Viale Europa, a 8,5 m dall'asse, sullo stesso lato di Manzoni. Il geojson è coerente con il gioco, ma contraddice la nota di Francesco. I punti `amenity` di OSM sono spesso imprecisi.
- **Indizi dalla foto 06 a favore di Francesco:** la strada che sale a destra del chiosco con il lampione, il grande albero scuro tipo cedro e la tettoia oltre la strada su base in muratura assomigliano all'imbocco di Via Manzoni visto da Viale Europa: muretto e verde sul lato ovest di Manzoni, cedro in (-3,6, -13) (foto 04). Con il layout attuale non c'è nessuna strada tra la scalinata e la tettoia. L'unica strada OSM che scende a sud vicino al chiosco è Via Carducci, che però sta a x 46,5, a est: nella vista 06 resterebbe a sinistra, non a destra.
- **Proposta, se Francesco conferma:**
  - Chiosco con la porta a ~(22, -15), fronte a nord.
  - Fontana a ~(15, -15,6), scalinata a ~(11,5, -14,5).
  - Via Manzoni (x 3..6) come la "strada in salita".
  - Tettoia sul lato ovest di Manzoni a ~(-3, -16), fronte verso est (yaw 270), accanto al cedro.
  - PINETA che parte da x 8.
  - Così dalla porta della bottega il bar è a ~23 m, ~40° fuori asse, visibile attraverso la strada.
  - Se invece vale OSM, almeno togliere lo spostamento extra (CHIOSCO_X ≈ 33) e sistemare A3.

### B2. Porta del negozio spostata rispetto alla foto
- **Nella foto 03:** l'ingresso è largo ~2 m, a 3,2..5,2 m dallo spigolo sinistro, centrato sotto l'insegna. Non c'è una vetrina separata: a sinistra un'anta vetrata con la tendina, a destra il cartello Salumi, i vasi e la fioriera rossa.
- **Nel modello:** porta a 2,5..3,57 e vetrina a 4,0..5,6 (vincolo del guscio di `WorldBuilder`: porta in x 3).
- Lo lascerei così per il gameplay, ma si può spostare la vetrina a sinistra della porta, ~1,5..2,4. La fioriera in muratura rossa a destra (`:367`) c'è ed è giusta.

### B3. Chiosco: pendenza e manto del tetto
- **Nella foto:** tetto molto basso (~10°), con gronde larghe ~0,8 m su tutti i lati. Il manto, da lontano, sembra lamiera rossa liscia più che coppi.
- **Nel modello (`laghetto_nuova.py:93`):** ~17,5°. Il LEGGIMI dice coppi.
- Proposta: `H + 0.55` invece di `H + 0.85`. Il resto (tenda a strisce verde/panna, banco, magazzino in legno a destra, orientamento non specchiato) torna.
- Nella foto il fronte è quasi tutto banco e la porta non si vede: la porta serve al gioco, va bene.

### B4. Tettoia in legno
- La forma (base in muratura, pali, coppi, cancello) torna con la foto 06.
- Nella foto la base è più bassa e grezza (~0,6 m) e il tetto ha gronde più larghe.
- Il pino che, secondo le note di S7, "sporge fino a terra a ridosso della tettoia" (06, 08) dai dati risulta a ≥ 4,8 m: è un effetto di prospettiva, non una compenetrazione.

### B5. Atmosfera anni 90
- **Telecamere con LED rosso** sulla bottega (`bottega_nuova.py`, sezione "dettagli: telecamere"): in un alimentari di montagna del '90 sono anacronistiche. Come tocco inquietante vanno bene solo se sono una scelta voluta (decide Francesco). Alternativa: una vecchia telecamera a scatola grigia senza LED, oppure niente.
- **Mancano le auto:** nella foto 06 e nella foto 02 ci sono una Fiat Uno e una Panda rosse parcheggiate, l'àncora d'epoca più forte della scena. Proposta: 1-2 utilitarie low-poly anni 80-90 (Panda/Uno, bianca e rossa sbiadita) sul piazzale a (18, -12) e (24, -12,5), più una Ape 50 davanti alla bottega.
- **Usura:** asfalto senza rattoppi, chiosco quasi pulito. Aggiungere decal o quad scuri di rattoppo sul piazzale e ruggine sulla tenda.
- **Tocco inquietante:** con le chiome basse al margine (A1) e le ombre (A5), la pineta diventa un muro scuro alle spalle del bar. Oggi invece è "luminosa".

### B6. Cedri dietro la tettoia
- Nella vista 08 i cedri (`cedro_0/1`) sembrano abeti a pagoda, con uno stile diverso dai pini. Riguarda soprattutto Viale Europa (note di S7), ma entra nell'inquadratura del bar.

### B7. Edifici OSM generici
- Grandi blocchi a 3 piani alle spalle del chiosco (06, 08 a sinistra, 09 sul fondo) rompono la scala del paesino. Non è nel perimetro di questa revisione: lo segnalo per S7.

---

## C. Cose che tornano
- Bottega rossa tra la casa grigia (sinistra) e quella ocra (destra), nessun modello specchiato. Proporzioni della facciata giuste: 6,8 m, marcapiano a 3,2 m, gronda a 6,6 m. Veranda larga il 51% della facciata, come in foto.
- Insegna principale con il testo giusto, numero civico 28, pavimento rosa davanti, fioriera rossa, cartoni e vasi.
- Casa ocra con il balcone curvo in ferro e le persiane verdi, casa grigia ammuffita con il balcone a ringhiera dritta.
- Chiosco bianco con zoccolo sporco, tenda a strisce, tetto rosso, magazzino in legno a destra, bidone blu: il lato è corretto.
- Pineta dietro il chiosco, a ~2,6 m di passo con chiome che si toccano (dall'alto, 00).
- Prestazioni: niente di evidente. 317 pini (516 triangoli entro 16 m, 52 oltre), 343 mila triangoli di modelli v5 in totale, mesh fuse per materiale. Con le ombre (A5) restare sotto i ~30 m di distanza per le ombre dei pini.

---

## Le 5 correzioni più importanti
1. **Pineta (A1, [PY-L]+[LAYOUT]+[C#]):** chiome da 0,2 H negli alberi di bordo e da 0,45 H in quelli interni, fusti diametro 0,4 m grigio-bruni, altezza 16-23 m, LOD a 6 lati oltre i 30 m.
2. **Scalinata e pini (A2, [LAYOUT]+[C#]):** togliere i pini dentro e attorno alla scala, al chiosco, alla fontana e alla tettoia. Scarpata di +1,2 m verso la pineta in `Base()`.
3. **Disposizione del laghetto (A3+B1, [LAYOUT]):** ordine chiosco → fontana → scalinata → strada → tettoia come nella foto. Decidere con Francesco se avvicinare il bar alla bottega (proposta: porta ~(22, -15), Via Manzoni come strada in salita, tettoia sul lato ovest di Manzoni).
4. **Luce e materiali (A4+A5, [C#]):** `_Smoothness` 0,08 nei materiali procedurali e ombre del sole attive (Soft, 60-80 m), anche sui pini vicini.
5. **Facciata della bottega e piazzale (A9+A6+A8, [PY-B]+[LAYOUT]):**
   - pensilina larga 3,15 m con mensole vere;
   - insegna Salumi 1,0 × 1,15;
   - sedie monoblocco a schienale pieno;
   - scritte del piazzale ruotate di 180°;
   - piazzale fino al fronte del chiosco.
