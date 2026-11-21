# Revisione R2, secondo giro: Viale Europa, incrocio, parco, schiere, arredo, edifici S5, luoghi, Viale 4 Novembre, vista d'insieme

Revisore: R2 (Opus), sola lettura. Ho guardato `confronto/gioco_00, 01, 02, 04, 05, 05b, 06, 10, 11, 12, 13, 14`, le foto `paese_export/foto/01, 02, 04, 05`,
i riferimenti `immagini canolo/piccole/01..06`, i render Blender (`insieme_edifici_1/2`, `insieme_luoghi_1`, `insieme_nuova_1`, `chiesa_madonna_della_neve`,
`cedro_0`, `pino_laricio_1_front`). Ho verificato le cause in `canolo_nuova.py`, `viale_europa_nuova.py`, `arredo_nuova.py`, `Canolo.cs`, `WorldBuilder.cs`,
`canolo_nuova.json`, `edifici.json` e `PC_RPAsset/PC_Renderer`.

Coordinate Unity: x est, z nord. Orientamento rispetto al satellite (verificato con la bottega e la 13): **Unity +x = NO della foto, Unity +z = SO della foto**
(niente specchio). Quindi la Traversa di Viale Europa (in OSM «SP 85 Siderno - Canolo Nuovo», z 37..80) corre **dietro** la fila della bottega, e il bosco
grande che nel satellite sta a SO del paese in Unity sta a **nord** delle case.

Aree: **[PY]** = modello o layout Python (`canolo_nuova.py`, `viale_europa_nuova.py`, `arredo_nuova.py`, `luoghi_nuova.py`, `canolo_nuova_edifici.py`);
**[C#]** = integrazione (`Canolo.cs`, `WorldBuilder.cs`, `GlobalConfig.cs`, impostazioni URP).

Nota: chiesa (x 124) e Viale 4 Novembre (x 96..334) stanno **fuori dall'area giocabile** (barriera a x 62). Il giocatore li vede solo come sfondo,
in fondo al viale. Per questo li metto sotto i problemi di Viale Europa.

---

## 1. Punti del giro 1

| # | Punto | Stato | Cosa resta |
|---|---|---|---|
| A1 | Scritte di Street View a terra | **RISOLTO** | Tolte dal layout (`laghetto_nuova.py:33 RITIRATI`), non si vedono più in nessuno screenshot. I modelli `scritte_incrocio`/`piazzale_scritte` compaiono ancora nel contact sheet `insieme_nuova_1.png`: se gli obj sono ancora in `Resources/Models/v5/nuova/`, vanno cancellati, così nessuno li riposa. |
| A2 | Cedri giganti, pini mancanti, alberi dentro gli edifici | **PARZIALE** | Dimensioni e posizioni a posto: `cedro_0` all'angolo (-5,8, -14,2), 3 `pino_laricio` lungo il muretto, nessuno dentro l'edificio 30. Però la **forma** è sbagliata: sia il cedro sia il pino laricio sono «abeti a pagoda» conici (vedi N5). Colpa anche mia: nel giro 1 avevo chiesto raggio 3,6, ma per un cedro è troppo stretto. |
| A3 | Ombre, MSAA, asfalto | **PARZIALE** | Ombre morbide sì (gioco_05b), MSAA 4, ShadowDistance 70, asfalto più chiaro e con texture. Ma l'asfalto è una grana di ghiaia uniforme e bluastra, senza crepe, rattoppi, tombini né la linea bianca di margine (foto 01, 05). Il cielo è azzurro saturo, mentre nelle foto è velato (vedi N9). |
| A4 | Striscia d'erba fra marciapiede e facciate | **RISOLTO** | `cordolo_marciapiede_largo` sul lato nord: le piastrelle arrivano al muro (gioco_01, 05b). |
| A5 | Raccordo a x -58/62, vie laterali chiuse | **PARZIALE** | Varchi Volta, stradina e Carducci (`GAP_N/GAP_S`), transenne e cordoli prolungati: tutto fatto. C'è però un bug nel prolungamento: oltre la fine della polilinea i cordoli cadono sul prato (N3). |
| A6 | Stanze sotterranee sopra Viale Europa | **RISOLTO** | Casa e bar sono stanze a x ≈ 3100/3200, fuori dal Terrain. |
| A7 | Lampioni sul lato case, forma | **RISOLTO** (modello e posizioni) | 5 lampioni a nord, passo 25 m, fusto 7,4 m con testa piatta. Di notte però non illuminano: nuovo problema N2. |
| A8 | Sequenza case, civici, colori, balconi | **PARZIALE** | Verso est 24/22/20/18/16 è giusta. A ovest `SCHIERE_I = [4,5,1,2,3]` ripete i civici **18, 16, 24, 22, 20**: in gioco_04 un «18» sta a sinistra della bottega, dove andrebbe il 30. I colori in `CASE` sono stati desaturati, ma in gioco la casa ocra della bottega (`casa_ocra`, modello S2) resta arancio acceso. Balconi a posto. |
| A9 | Auto, cavi, tombini, linea verde a terra | **PARZIALE** | 4 utilitarie posate. Mancano i cavi aerei e i tombini. La linea verde/gialla a terra c'è ancora: ho trovato la causa (N1). |
| A10 | Cache `null` di `vegParts` | **RISOLTO** | `Canolo.cs:126` svuota le cache; `:713` non salva più `null`. |
| A11 | Prestazioni | **PARZIALE** | Celle da 50 m vicino all'area (`CellNear`) e LOD1 per gli edifici oltre 60 m: fatto. Ma ci sono 2936 MeshRenderer e 1365 nel frustum al chiosco, perché ogni tinta dell'obj è un materiale diverso: la fusione per (materiale, cella) non riduce le draw call (N10). |
| B1 | Lato sud a est di Manzoni: giardinetto e casa-bar con tettoia | **NON APPLICATO (decisione di Francesco)** | Il chiosco resta di fronte alla bottega (`canolo_nuova.py:51`). Solo la `tettoia_tegole` è stata spostata a filo strada (34, -13,3). Va bene, ma resta un padiglione isolato invece della tettoia addossata a una casa a 2 piani (foto 02). |
| B2 | Edificio 30 vicino al parco | **RISOLTO** | I pini stanno a x ≥ -13,6, fuori dalla sagoma. |
| B3 | Parco giochi senza recinto, tettuccio blu | **NO** | `viale_europa_nuova.py:445-450`: il recinto 8×6 con cancelletto c'è ancora (`insieme_nuova_1.png`). |
| B4 | Strade coperte dal Terrain da lontano | **RISOLTO** | `heightmapPixelError = 1` (`Canolo.cs:444`). |
| C1 | Posa degli edifici S5 | **RISOLTO** | `EdificiNuovi()`: campo `unity`, quota min + 0,9, `replaced`, LOD1, `boxes`. 72 modelli posati. |
| C2 | Posa dei luoghi, cp1252 | **RISOLTO** (letto come cp1252) | Il json resta in cp1252 (`canolo_nuova.py:153-159` fa il giro largo). La correzione vera in `luoghi_nuova.main()` (`encoding='utf-8'`) non è ancora fatta. Bassa priorità. |

---

## 2. Problemi NUOVI, dal più grave

### N1. Linea verde/gialla a terra: è una fessura fra il nastro di Viale Europa e la griglia del piazzale (z = -9,3)  — ALTA, correzione da una riga
- **Cosa si vede:** gioco_01, 06 e 12 mostrano una linea tratteggiata verde-gialla sull'asfalto. In gioco_06 (camera a z -5,5, pitch +5°, FOV 70) la linea
  sta a circa 4 m dalla camera, cioè a **z ≈ -9,4**. Nelle altre due fuga parallela al viale, sul lato sud.
- **Causa:** il bordo sud del nastro di Viale Europa sta esattamente a `Z_CS = -9,3` (`Canolo.cs:830`, `w/2 = 3,3`). Il piazzale parte esattamente dallo
  stesso z (`canolo_nuova.py:336`, `Canolo.cs:936-941`, `Grid(..., .05f)`). I due bordi combaciano senza sovrapporsi, i vertici sono campionati in punti
  diversi (ogni 4 m) e il Terrain d'erba, 5 cm sotto, filtra nella fessura (con MSAA si vede a puntini).
- **Correzione [PY]:** `canolo_nuova.py:336` → il piazzale entra di 0,5 m sotto la strada: `piazzale = [(X_PIAZZALE[0], Z_CS + 0.5), (X_PIAZZALE[1], Z_CS + 0.5), …]`.
  **[C#]** `Canolo.cs:940`: `Grid(Asphalt(), …, .04f)`, cioè 1 cm sotto il nastro (`off` = .05), così niente z-fighting nella fascia sovrapposta.
  Stesso controllo per l'innesto di Via Manzoni (`gap` 0,2..6,6).

### N2. Di notte i lampioni non illuminano e la lampada non brilla  — ALTA (atmosfera)
- **Cosa si vede (gioco_14):** il lampione a sinistra della bottega non fa nessuna chiazza di luce sul marciapiede. L'unica luce è la porta della bottega.
- **Causa:**
  - `Canolo.cs:1029` crea una point light a 7,2 m con `streetLampIntensity = 3` (`GlobalConfig.cs:192`) e range 11.
  - In URP l'attenuazione a 7,2 m vale circa 3/7,2² ≈ 0,06, e la coda del range (7,2/11) la riduce ancora di un terzo: a terra arriva circa 0,04, cioè niente.
  - Il vetro della lampada (`viale_europa_nuova.py:304`, `m.add('vetro', '#fff1c4', …)`) non è emissivo: manca `e=1`, quindi non prende il suffisso `_e` di
    `ObjMaterialFix.cs:27`.
- **Correzione:**
  - **[C#]** Usare una spot rivolta in basso al posto della point:
    `type = Spot`, `spotAngle = 110`, `innerSpotAngle = 60`, `range = 14`, `intensity = 25`, rotazione `Quaternion.Euler(90,0,0)`, colore (1, .82, .55),
    perché il sodio anni 90 è più arancio. `streetLampIntensity` va portata a 25.
  - **[C#]** Sfarfallio su un lampione: il secondo, a x -26, con `Mathf.PerlinNoise(t*3, 0) < .15 → intensity 0`. È il «tocco» proposto nel giro 1, e costa 5 righe.
  - **[PY]** `viale_europa_nuova.py:304`: `m.add('vetro', '#fff1c4', …, e=1)`, oppure il nome con `_e` come per le finestre. Così la testa del lampione si
    vede accesa anche da lontano.
  - **[C#]** Le finestre accese delle schiere (`viale_europa_nuova.py:188`, `e=1`) e degli edifici S5 (`canolo_nuova_edifici.py:458`, una ogni 6) sono
    emissive **sempre**, anche di giorno, e non passano da `EmissionController`. I materiali `_e` caricati da `Canolo.Put` vanno registrati in
    `WorldBuilder.emissiveMats`, così si accendono solo di sera. In gioco_14 le case vicine alla bottega hanno tutte le finestre spente: almeno 2-3 finestre
    accese, calde, al primo piano lungo il viale.

### N3. Cordoli prolungati che cadono sul prato oltre x 95,7 (davanti alla chiesa)  — MEDIA-ALTA (si vede dalla barriera est)
- **Cosa si vede (gioco_10):** un modulo di cordolo con marciapiede sta isolato in mezzo al prato, di traverso.
- **Causa:** `canolo_nuova.py:375-380`, `asse_a(x)`. La polilinea di Viale Europa in `strade_out` finisce a x = 95,69 (z -0,29). Per x > 95,69 la funzione
  restituisce il ripiego `return Z_EUROPA, 0.0`. Il ciclo `412-419` arriva fino a x = 62 + 1 + 2·19 = 101, quindi i moduli a x 97, 99 e 101 finiscono a
  z -2,7 e -9,3 con yaw 0, cioè 3-9 m fuori dalla strada, che lì ha già piegato a z ≈ 0. Verificato in `canolo_nuova.json`: (97, -2,7), (97, -9,3) … (101, -9,3).
- **Correzione [PY]:** in `asse_a` restituire `None` fuori dall'intervallo. Nel ciclo: `if r is None: break`. Il passo va fatto anche in lunghezza d'arco e non in
  x (con la curva a x 64-95 i moduli si aprono già a ventaglio: da (61,0, -2,7) a (62,98, -2,65), poi salti da 2 m su una tangente che ruota di 15°).

### N4. La siepe di tuie e il muretto a secco della foto 03 sono finiti su Via Manzoni e nel parco: chiudono la vista del parco giochi  — MEDIA-ALTA
- **Cosa si vede (gioco_02, 05, 12):** una parete verde alta 2 m dietro la ringhiera del parco nasconde scivolo e prato. Nella foto 01, 04 e 05 (pannello di
  destra), dall'incrocio il parco è **aperto**: muretto basso, ringhiera e, dietro, lo scivolo giallo ben visibile. La foto 04 mostra il lato ovest di Manzoni:
  muretto, ringhiera, il tronco del cedro e nessuna siepe.
- **Causa:** `canolo_nuova.py:450-451` (siepe a x -3,1, z -13,5..-40,5) e `452-455` (`muretto_secco_basso` a x 7,4). Il commento cita la «foto 03»,
  ma la 03 è **Viale 4 Novembre**, non Via Manzoni.
- **Correzione [PY]:** togliere le righe 450-455 e spostare siepe e muretto su Viale 4 Novembre (N6).
  Anche la **recinzione a nido d'ape** (`434-443`, x -27,5..-12,5 nel muretto del parco) è fuori posto. La foto 05 è il **civico 2**, all'estremo est del viale
  (i civici pari scendono verso est: 28 bottega, 26, 24…), con un incrocio e i cassonetti contro una casa. Va sul lato sud fra Via Carducci e la barriera
  (x 49,5..61, z -10,95). Lì nel muretto del parco torna la `muretto_ringhiera`.

### N5. Cedri e pini laricio hanno la sagoma di abeti alpini: tutto il paese sembra una pineta di abeti rossi  — MEDIA-ALTA (si vede in ogni screenshot)
- **Cosa si vede:** gioco_01, 02, 05, 05b e 06 mostrano coni a pagoda di lastre esagonali, regolari, scuri. Nelle foto:
  - il **cedro** (foto 02, 05, rif. 05) è largo almeno quanto è alto nella parte bassa, con palchi **orizzontali, piatti e asimmetrici**, cima arrotondata,
    cielo che passa fra un palco e l'altro;
  - il **pino laricio** (rif. 02, 03, 04, 06) ha un fusto nudo e dritto per 2/3 dell'altezza e una chioma **irregolare, a ombrello**, rada, con rami che salgono.
    Non è un cono.
- **Causa:**
  - `viale_europa_nuova.py:395-425` `cedro()`: `R = raggio*(1-f)**0.8 + 0.4` con raggio 3,6 e cuscini al raggio 0,45R: piramide stretta.
  - `laghetto_nuova.py:505` `pino_laricio()`: palchi a stella ripetuti fino in cima (`pino_laricio_1_front.png`).
  - Gli `abete_a/b` sparsi di `Canolo.cs:1143-1144` hanno la stessa sagoma.
- **Correzione [PY]:**
  - Cedro: raggio 5,0, `piani` 6, `ry = 0.25`, cuscini schiacciati (rx = rz = 0,6R, ry 0,25), centri a 0,55R su **2-3 direzioni preferite** per piano
    (asimmetria) e `droop` 0,3 solo sulle punte. Cima: 2 cuscini arrotondati invece della punta conica. Base 4,5 m.
  - Pino laricio: niente palchi sotto `0.62*H`. Chioma fatta di 4-6 «nuvole» (`_pad`) piatte (ry 0,6-0,9 m, rx 1,5-2,5 m) disposte a ombrello fra 0,62H e H,
    più 3-4 rami obliqui (`tubo`) dal fusto alle nuvole. Niente punta. Il fusto bruno-grigio va già bene.
  - Gli abeti sparsi (`Canolo.cs:1143`) a castagni e pini nella fascia vicina al paese; l'abete solo oltre 500 m.

### N6. Viale 4 Novembre: niente cordoli, siepe, muretto, steccato, pineta né lampioni; asfalto stretto (5,2 m) sul prato  — MEDIA (sfondo, ma è il fondale del viale)
- **Cosa si vede (gioco_11):** un nastro d'asfalto sul prato, un abete isolato, due edifici generici. Nel rif. 03 e 04:
  - carreggiata di circa 6,5 m, marciapiedi in cemento di 1,5 m con cordolo **su entrambi i lati**;
  - sul **lato verso gli isolati**: muretto a secco alto circa 1,2 m e, sopra, una siepe di tuie alta 2,5 m, con le case dietro;
  - sul **lato verso la Traversa**: tuie sparse, steccato a croce in legno e pineta di laricio alta e rada;
  - lampioni grigi alti (8-9 m) da un solo lato, ogni circa 35 m.
- **Causa:** `canolo_nuova.py` non posa niente lungo `Via Quattro Novembre` (c'è solo `WIDTH = 5.2`, riga 46).
- **Correzione [PY]**, nuovo blocco dopo la riga 455, sulla polilinea `Via Quattro Novembre` di `strade_out` (da (95,7, -0,3) a (334, 21)), con campioni ogni 2 m
  in lunghezza d'arco:
  - `WIDTH['Via Quattro Novembre'] = 6.4`;
  - `cordolo_marciapiede` a ±3,2 (yaw sulla tangente, `t=1`, senza collider);
  - per sapere qual è il lato degli isolati: `min(dist_poly_chiuso(p ± n*8, e) for e in edifici_u)`, cioè il lato più vicino agli edifici;
  - lato isolati: `muretto_secco_basso` a 4,2 m dall'asse ogni 2 m e `siepe_tuia` a 4,4 m ogni 3 m (la siepe va alzata con `dy` 0,6 sopra il muretto);
  - lato Traversa: `steccato_croce` a 5,5 m ogni 2,5 m, 1 tuia isolata ogni circa 9 m e una fascia di pineta (`riempi`) da 8 a 30 m dall'asse;
  - `palo_luce_cemento`, oppure il lampione verde con il fusto grigio `#8a8c8a`, ogni 35 m sul lato Traversa, con `luce=1`.

### N7. Il bosco che circonda il paese manca dove serve e c'è dove non deve  — MEDIA (vista d'insieme, sfondo dal viale)
- **Satellite (rif. 01):** il paese è chiuso da una pineta continua a **SO**, oltre la Traversa (in Unity: a **nord** della fila della bottega, oltre z ≈ 80), e a
  **N** oltre Via Campanella. Il centro (Via Leopardi, Fermi, Galilei, F.lli Bandiera) ha giardini e alberi radi.
- **Gioco (gioco_13):** oltre la Traversa c'è un prato verde uniforme a macchie (gli `Alberi()` sparsi a Perlin). La terza `FASCE` (`canolo_nuova.py:66`,
  rettangolo (-200, -330, 200, -170)) cade invece in Unity a **sud**, cioè a NE nella foto. Ricalcolata sullo schermo della 13, copre sia la pineta vera a nord
  (il triangolo in alto) sia **i cortili degli isolati del centro** (le macchie scure a destra, x 1050-1370, y 290-530 della 13), dove nel satellite ci sono
  case e orti.
- **Correzione [PY]**, in `riempi`, un filtro per la fascia:
  - fascia N: tenere solo i punti con `x - z > 340`, cioè oltre la linea di Via Campanella (che in Unity va da (131, -229) a (266, -133) e ha x - z ≈ 360-400),
    allargando il rettangolo a (-100, -520, 420, -140);
  - nuova fascia SO: rettangolo (-260, 60, 340, 280), punti a più di 10 m dalla polilinea della SP 85 e sul lato lontano dalle case, passo 4,6, densità 0,9.
    Si vede **sopra i tetti** dalla bottega, come nella foto 04 (pini dietro le case a sinistra), e chiude l'orizzonte: «il paese nel bosco» è l'inquietudine
    giusta, a costo zero.
  - **[C#]** `Canolo.cs:1125`: dimezzare le macchie sparse a Perlin (soglia da .62 a .72). Nel satellite i prati sono campi e orti, non pois di alberi.

### N8. Chiesa: niente piazzale, facciata diversa da quella vera  — MEDIA (si vede in fondo al viale e sarà un luogo della trama)
- **Rif. 06 (46 Viale Europa) e satellite («Chiesa Parrocchiale San Nicola»):** davanti e di fianco alla chiesa c'è un **grande piazzale pavimentato** a masselli
  chiari (circa 45×35 m), separato dal viale da **paracarri cilindrici** con fascia rossa e catena. La facciata ha **fasce orizzontali** di pietra grigia e
  mattone, un rosone, un **pronao ad arco** e un campanile **snello a sinistra**, basso (circa 14 m), con la cella aperta e il tettuccio. A sinistra c'è una
  canonica beige a 2 piani; a destra un edificio lungo con il portico ad archi.
- **Gioco (gioco_10, `chiesa_madonna_della_neve.png`):** chiesa intonacata grigio-bianca con campanile alto **a destra** e orologio, su un prato piatto. Il modello
  è curato (l'orologio fermo alle 3:33 è un bel tocco), ma è un'altra chiesa.
- **Correzione:**
  - **[PY]** `luoghi_nuova.py:180-338`, `chiesa_locale()`: facciata e fianchi a fasce, alternando `pietra #9d968a` alta 0,35 m e `mattone #a86a4e` alta 0,12 m;
    portico ad arco (5×3 m) davanti al portale; campanile spostato all'angolo **sinistro** della facciata, altezza totale 14 m, cella aperta su 4 lati.
    L'orologio fermo si può tenere.
  - **[PY]** `canolo_nuova.py:567-575`: dopo la chiesa posare un `piazzale_chiesa`, cioè una griglia a masselli `#b9b6ae` come quella del piazzale ma con un
    materiale suo, rettangolo 45×35 m orientato come la chiesa, sul lato verso Viale Europa, più 12-14 `paracarro` (modello nuovo in `arredo_nuova.py`:
    cilindro r 0,18 h 0,7, fascia rossa, cappello a cupola) ogni 3 m sul bordo strada, con la catena (`tubo` r 0,01 con un abbassamento di 0,15 m).
  - **[C#]** Il piazzale è una `Grid()` come `Piazzale()` con un rettangolo letto da json (`piazzali: [...]`).

### N9. Atmosfera di giorno: cielo azzurro pieno, niente foschia, asfalto «ghiaia»  — MEDIA
- **Cosa si vede:** tutte le foto sono di aprile, cielo bianco-grigio coperto, luce diffusa, colori spenti. Nel gioco il cielo è blu saturo (gioco_01, 11) e la
  grana dell'asfalto da vicino sembra ghiaia (pietrine da 2-3 cm, tono blu).
- **Correzione [C#]:**
  - skybox con esposizione 0,8 e tinta `(0.78, 0.8, 0.82)`; sole più morbido (intensità 0,85, ombre con strength 0,6);
  - nebbia del giorno attiva anche nel mondo cotto (`fogDensityMin = 0.004` c'è, ma negli screenshot è spenta: va verificato che `Atmosphere` la imposti
    all'avvio);
  - `AsphaltTex()`: tiling da 8 a 3 m, tinta `(.48,.48,.46)`, più 6-8 decal di rattoppi scuri e 3 tombini sul viale. La linea bianca di margine consumata
    sul lato sud (foto 01, 05) va 0,3 m dentro il cordolo, larga 0,12, alfa 0,5.
- Piastrelle del marciapiede: nel gioco sono rosa-beige pulite, nelle foto grigio cemento macchiato. **[PY]** `cordolo_marciapiede*`: tinta `#9a978e`.

### N10. Troppi materiali: 2936 renderer, 1365 nel frustum al chiosco  — MEDIA (prima di allargare l'area)
- **Causa:** `geo.py:105`: ogni tinta diventa un materiale (`<mat>_<tinta>`) e `Canolo.Put` fonde per (materiale, cella, ombra). Con centinaia di tinte,
  ogni cella da 50 m produce decine di renderer.
- **Correzione [PY]+[C#]:** colore per vertice (gli obj supportano `v x y z r g b`; Unity non lo legge, quindi serve un piccolo importer che riempia
  `mesh.colors`) e **un materiale per tipo** (intonaco, metallo, legno, aghi…) con uno shader URP Lit che moltiplica per il colore del vertice. In alternativa,
  più semplice: una texture palette 256×1 per tipo e UV sul texel della tinta. Si scende a circa 10-15 materiali, cioè a circa 200 renderer.

### N11. Cassonetti: non sono 1,5 volte troppo grandi, sono messi su un'isola in mezzo all'incrocio  — BASSA-MEDIA
- Ho misurato l'obj: `cassonetto_*` = 1,40 × 1,20 × 1,46 m, quindi giusto per un 1100 l (alto 1,2, forse un po' basso: il vero è circa 1,45).
  L'impressione di S7 viene dalla posizione: `canolo_nuova.py:466-467` li mette a (8,4/9,8, -10,3). Lì, fra il varco di Manzoni (6,6) e il piazzale (9,8),
  restano due moduli di marciapiede isolati (x 7 e 9) che fanno da «isola». Il cassonetto grigio sporge sull'asfalto con le ruote (gioco_12) e la camera è
  a 4-6 m.
- **Correzione [PY]:**
  - togliere i moduli a x 7 e 9 (`gap = (0.2, 9.8)` a sud);
  - spostare la coppia contro un muro, come nella foto 05: angolo di Via Carducci (x 43,2 / 44,6, z -10,6, yaw 0) e la coppia ovest (`-40,2`, `-51,8`)
    accanto ai varchi di Volta e della stradina, a filo del muro (z -1,2), non a metà marciapiede;
  - in `_cassonetto` altezza del corpo da 1,0 a 1,2 (`tronco(..., 0.14, 1.2, ...)`).

### N12. Parco: c'è un padiglione che nelle foto non esiste  — BASSA-MEDIA
- `canolo_nuova.py:477` `tettoia_legno` a (-4,2, -28,5). È la tettoia della foto 06 / rif. 02, che sta all'incrocio Telesio-4 Novembre, all'ingresso della pineta
  del laghetto. In gioco_01, 02 e 05 domina il parco. **[PY]** Toglierla dal parco. Al suo posto, per la foto 05 (pannello di destra), metterei il cordolo
  basso a due gradoni (modulo nuovo 2 m, 0,3×0,35, cemento macchiato) lungo il marciapiede. Con B3 (parco giochi senza recinto e con il tettuccio blu) il
  parco diventa quello della foto 01.

### N13. Edifici S5: buoni da vicino, ma pareti con texture a «fiori» ripetuti e LOD1 piatto  — BASSA
- `insieme_edifici_1/2`: sagome, coppi, comignoli, varianti «incompiuto» con tetto piano e solaio grezzo. Sono **molto credibili per la Calabria anni 90**.
- In gioco_10 e 11 l'intonaco grigio ha un motivo a macchie ripetuto ogni circa 2 m, ben leggibile sulle pareti lunghe. Le finestre del LOD1 sono quadrati
  scuri senza persiane. **[PY]** `canolo_nuova_edifici.py`: texture d'intonaco con tiling ×2,5 e contrasto dimezzato. Nel LOD1, al posto del quadrato nero,
  un quadro con le persiane (verde/marrone) chiuse: costa uguale e da lontano «legge» paese abitato con le imposte serrate (inquietante).
- Nel rif. 05 le case grigie a est hanno **balconi a ringhiera curva in cemento** (balaustrini a «S»). Le schiere 18 e 16 hanno un balcone dritto: si può
  aggiungere una `balaustra` di 12 balaustrini (`tubo` a S, 6 lati) al balcone della 18.

### N14. Civici e varianti a ovest della bottega  — BASSA (il giocatore li vede ogni giorno)
- `canolo_nuova.py:58`: `SCHIERE_I` a ovest `[4,5,1,2,3]` riusa i modelli con i civici 18, 16, 24, 22, 20. Verso ovest i civici **salgono**: 30, 32, 34, 36, 38.
- **Correzione [PY]:** `casa_schiera(i, civico)` con civico separato dalla tinta, come proposto nel giro 1 (A8). Varianti `casa_schiera_4_30`,
  `casa_schiera_5_32`, `casa_schiera_1_34`… oppure il civico come piccolo modello posato dal layout.

---

## 3. Le 5 correzioni più importanti

1. **Lampioni accesi di notte** (N2): spot verso il basso, intensità 25, range 14, vetro emissivo, un lampione che sfarfalla, finestre `_e` controllate da
   `EmissionController`. Oggi la notte, il cuore horror, è piatta. `Canolo.cs:1029`, `GlobalConfig.cs:192`, `viale_europa_nuova.py:304`.
2. **Linea verde a terra** (N1): il piazzale entra di 0,5 m sotto il nastro di Viale Europa, 1 cm più in basso. `canolo_nuova.py:336`, `Canolo.cs:940`.
3. **Parco aperto e arredo al posto giusto** (N4, N12, B3): via siepe e muretto a secco da Via Manzoni, via la tettoia di legno e il recinto del parco
   giochi; nido d'ape all'estremo est (civico 2); cassonetti contro i muri (N11). `canolo_nuova.py:434-455, 466-467, 477`.
4. **Alberi con la sagoma giusta e bosco dove sta davvero** (N5, N7): cedro largo a palchi piatti, pino laricio con il fusto nudo e la chioma a ombrello;
   pineta continua oltre la Traversa (in Unity a nord delle case) e a nord di Via Campanella, niente pini nei cortili del centro.
   `viale_europa_nuova.py:395`, `laghetto_nuova.py:505`, `canolo_nuova.py:65-66`.
5. **Fondale di Viale Europa a est** (N3, N6, N8): bug del prolungamento dei cordoli (`asse_a`, `canolo_nuova.py:375-419`), Viale 4 Novembre con cordoli,
   muretto, siepe, steccato e lampioni, piazzale della chiesa con i paracarri e facciata a fasce con il campanile a sinistra.
