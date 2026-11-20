# Revisione R2 – Viale Europa, incrocio, parco giochi, case a schiera, arredo, sfondo

Revisore: R2 (Opus), sola lettura. Confronto fatto guardando le foto `paese_export/foto/01`, `02`, `04`, `05`, `06` accanto agli screenshot
`confronto/gioco_00`, `01`, `02`, `05`, `05b`. Le cause sono state verificate nel codice e nei dati: `canolo_nuova.py`, `viale_europa_nuova.py`,
`laghetto_nuova.py`, `Canolo.cs`, `canolo_nuova.json`, i geojson OSM (riproiettati in coordinate Unity con `canolo_nuova.calcola()`),
`obj_v5/nuova/luoghi/luoghi.json` e `obj_v5/nuova/edifici/edifici.json`.

Coordinate Unity: x est, z nord. Viale Europa giocabile a z = -6, cordoli a z = -2,7 (nord) e -9,3 (sud), facciate a z = -0,45.
Competenze: **[VE]** = modello Python `viale_europa_nuova.py`/`laghetto_nuova.py`; **[LAY]** = layout `canolo_nuova.py` → `canolo_nuova.json`;
**[ED]** = edifici `canolo_nuova_edifici.py`; **[LU]** = luoghi `luoghi_nuova.py`; **[C#]** = integrazione `Canolo.cs`/`WorldBuilder.cs`/scena.

---

## A. Problemi CERTI (dal più grave)

### A1. Le «scritte sull'asfalto» sono l'overlay di Google Street View, non vernice vera  — gravità ALTA, correzione facile
- **Cosa si vede:** nel gioco ci sono quattro scritte a terra: `scritta_viale_europa` ×2 (con freccia), `scritte_incrocio` («VIALE EUROPA / ALESSANDRO MANZONI»,
  lettere a blocchi alte 2,4 m) su Via Manzoni e `piazzale_scritte` («BERNARDINO TELESIO / 4 NOVEMBRE») sul piazzale. A luce radente si leggono come un
  labirinto bianco (gioco_02, gioco_05). `scritte_incrocio` è larga circa 7,6 m su una strada di 5,6 m e finisce sull'erba (gioco_05).
- **Cosa dovrebbe essere:** nelle foto 01, 02, 04, 05 e 06 i nomi grigi in 3D con il contorno scuro, sdraiati lungo la strada («Viale Europa»,
  «Alessandro Manzoni», «Bernardino Telesio / 4 Novembre»), sono le **etichette delle vie di Street View**. Anche la freccia bianca dentro il disco è
  la **freccia di navigazione** di Street View. Sull'asfalto vero non c'è nessuna scritta. Il `paese_export/LEGGIMI.md` le ha prese per vernice.
- **Causa:** `canolo_nuova.py:360-363` (`metti('scritta_viale_europa'…)`, `scritte_incrocio`, `piazzale_scritte`). I modelli stanno in
  `viale_europa_nuova.py:415` e `laghetto_nuova.py:311-325`.
- **Correzione:** **[LAY]** togliere le quattro righe 360-363. **[VE]** togliere `scritta_viale_europa()` da `main()` e i due modelli da
  `laghetto_nuova.main()`. Al loro posto metterei solo la segnaletica che nelle foto si intravede davvero: una linea di margine bianca consumata a
  0,4 m dal cordolo nord (larga 0,12 m, alfa 0,5) e, allo sbocco di Via Manzoni, una linea di «dare precedenza» tratteggiata a z = -9,6, da x 0,2 a 3,4
  (tratti 0,5 m, vuoti 0,5 m, larghi 0,3 m). Sono decal piatti con texture che deve avere le mipmap (vedi A6). Va corretto anche il LEGGIMI
  (sezione «Viale Europa», prima riga; sezione «Laghetto», ultima riga).

### A2. Cedri giganti e bassi che coprono strada e marciapiede; mancano i pini della foto 01; alberi che entrano nel muretto e negli edifici  — ALTA
- **Cosa si vede (gioco_01, 02, 05, 05b):** «abeti a pagoda» fatti di lastre piatte e opache. La chioma parte a 4 m, larga quasi 18 m, e copre tutta
  la carreggiata (in gioco_05 è un soffitto verde scuro). Il tronco è largo 1,6-2 m.
- **Cosa dovrebbe essere:**
  - Foto 01: lungo il parco ci sono **pini alti 20-25 m**, con il tronco nudo per i primi 8-10 m e la chioma irregolare nel terzo superiore.
    È la stessa specie della pineta (pino laricio).
  - Foto 02 e 05: un **cedro** (deodara/atlantica) alto circa 18-20 m, largo 10-12 m, con i rami spioventi e radi (il cielo si vede attraverso)
    e il tronco largo circa 0,8 m. Sta nel giardinetto dall'altra parte di Via Manzoni (vedi B1), non dentro il parco.
- **Causa:** `viale_europa_nuova.py:281-317` `cedro()`.
  - `R = raggio*(1-f)**0.8 + 1.0`: con `raggio` 6,2 il primo piano ha R = 7,2 m e i cuscini arrivano a circa 0,62R + 0,6R ≈ 8,8 m dal tronco.
  - `base` = 3,8-4,0 (riga 409).
  - Tronco: `prisma(...,1.0,0.8)` e `rr=[0.8,…]`, raggio 0,8-1,0 m.
  - I cuscini sono spessi 0,7-0,95 m e pieni (`_pad`).
- **Posizioni** (`canolo_nuova.py:367-370`):
  - `cedro_0` (-3,6, -13): il tronco tocca il muretto di Via Manzoni (x = -1,95) e la chioma copre Viale Europa fino a z ≈ -4.
  - `cedro_1` (-28, -12,2) e (-13,5, -27), `cedro_0` (-12,5, -38): l'edificio OSM 30 occupa x -33..-15, z -62..-14. Il primo ha il tronco a 1,8 m
    dalla facciata e tutti e tre hanno la chioma dentro l'edificio.
- **Correzione:**
  - **[VE]** `cedro('cedro_0', 17, 19.0, 3.6, 10, base=6.0)` e `cedro('cedro_1', 29, 21.0, 3.4, 11, base=6.5, pendenza=0.9)`.
    Tronco: `prisma(0,0,0,0.5,0.55,0.45,8)` e `rr=[0.45,0.38,0.28,0.16,0.05]`.
    Cuscini più sottili e spioventi: `ry = 0.35+0.15*(1-f)`, `droop = 0.45`, e 2 cuscini in più per piano con un raggio di 0,4R.
    Così la chioma resta entro circa 4,5 m dal tronco.
  - **[LAY]** Togliere i quattro cedri dal parco. Mettere `cedro_0` a (18, -19) nel giardinetto (B1) e `cedro_1` a (-7, -17) all'angolo del parco
    (foto 04: il tronco grosso è all'angolo Manzoni/Europa).
  - Lungo il muretto del parco mettere 3 pini laricio, che sono già fatti: `nuova/pino_laricio_0..2` a (-9, -13,2), (-19, -13,0) e (-29, -13,4),
    scala 0,9-1,0, yaw casuale. Sono 516 triangoli l'uno, meno dei cedri (1212-1364).

### A3. Niente ombre, niente antialiasing, asfalto blu scuro e piatto  — ALTA (è la differenza più evidente in ogni screenshot)
- **Cosa si vede:** la scena è piatta, senza ombre portate sotto alberi, balconi, pensiline e grondaie. L'asfalto è grigio-blu uniforme (RGB 0,2/0,2/0,22).
  Le ringhiere sottili e le scritte sfarfallano.
- **Cosa dovrebbe essere:** foto in luce diffusa ma con ombre morbide. L'asfalto è grigio chiaro (circa #8a8a86), consumato, con crepe, rattoppi
  e tombini.
- **Cause:**
  - La luce direzionale nella scena ha `m_Shadows: m_Type: 0` (`Assets/Scenes/Game.unity`, circa riga 71670). `GameSceneMenu.cs:18-22` crea il sole
    senza `l.shadows`.
  - `PC_RPAsset.asset:28` `m_MSAA: 1`, quindi l'antialiasing è spento.
  - `VillageDressing.cs:12` `Asphalt = (.2,.2,.22)`.
  - Il Terrain ha `shadowCastingMode Off` (`Canolo.cs:359`). Questo va bene.
- **Correzione [C#]:**
  - In `GameSceneMenu` aggiungere `l.shadows = LightShadows.Soft; l.shadowStrength = .7f;` e correggere anche la luce della scena salvata.
  - In `PC_RPAsset` impostare `m_MSAA: 4`, `m_ShadowDistance: 70` (oggi 50) e 3 cascate.
  - Asfalto a `(.40,.40,.39)` con una texture tileable 4×4 m di crepe e rattoppi. Esiste già un materiale con texture per le strade? Altrimenti si
    passa per `WorldBuilder.Mat` con `_BaseMap`.
  - Di giorno nebbia lieve, densità circa 0,004 (le foto sono velate) e cielo meno saturo.

### A4. Fra marciapiede e facciate c'è una striscia d'erba (0,75 m)  — MEDIA-ALTA
- **Cosa si vede (gioco_01, 02, 05b):** marciapiede di 1,5 m, poi una striscia verde, poi lo zoccolo delle case.
- **Cosa dovrebbe essere (foto 01, 02, 05):** le piastrelle arrivano fino al muro, con i gradini delle porte appoggiati sopra.
- **Causa:** il cordolo nord sta a z = -2,7 e le facciate a z = -0,45, quindi ci sono 2,25 m. Il modulo visibile `cordolo_marciapiede`
  (`viale_europa_nuova.py:215-230`) è profondo solo 1,5 m, mentre il collider (`canolo_nuova.py:336`) copre già tutti i 2,25 m.
- **Correzione [VE]:** un modulo `cordolo_marciapiede_nord` profondo 2,3 m (cordolo 0,18 + 7 righe di piastrelle da 0,3 m). Il modulo da 1,5 m resta
  per il lato sud. **[LAY]** In `canolo_nuova.py:332` usare il modulo nord sul lato nord.

### A5. Il raccordo con il resto del paese si rompe a x -58 e x 62, e le vie laterali sono chiuse dal cordolo  — MEDIA-ALTA
- **Cosa si vede (gioco_00, 01, 02):**
  - Cordoli, marciapiedi e case finiscono di netto ai bordi della finestra giocabile. Oltre resta un nastro d'asfalto da 6,6 m senza cordoli,
    sull'erba.
  - Verso ovest la strada «sbatte» contro un blocco beige: è l'edificio OSM 39, una fila di case lunga 84 m (x -140..-55) che continua la schiera vera
    mentre la strada piega a sud (z da -6 a -10,5 fra x -64 e -90).
  - Le barriere invisibili a x -58 e 62 stanno in mezzo alla strada senza nulla che le giustifichi.
- **Causa:** `X_WIN = (-58, 62)` e `TAPER = 32` in `canolo_nuova.py:40-41`. Cordoli e muretto si fermano a `X_WIN` (righe 330-344).
  `Strade()` in `Canolo.cs:703` disegna solo nastri piatti.
- **Vie laterali chiuse:** il cordolo continuo e il muretto passano davanti a tre vie vere:
  - Via Volta, verso nord a x ≈ -44 (OSM (-44,1, -6,9)→(-43,7, 26,3));
  - una stradina verso nord a x ≈ -55,5;
  - Via Carducci, verso sud a x ≈ 46,5 (il varco del piazzale finisce a 46,2 e il cordolo sud riparte da 47).
- **Correzione:**
  - **[LAY]** Varchi nel cordolo come `gap` di Manzoni: nord x ∈ (-47, -41) e (-58, -53); sud x ∈ (44, 49,5).
  - **[LAY]** Prolungare i soli cordoli e marciapiedi visivi (senza collider) lungo la polilinea OSM di Viale Europa fino a ±40 m oltre `X_WIN`,
    con i moduli ruotati sulla tangente. In alternativa, **[C#]** due nastri rialzati di 0,15 m e larghi 1,5 m ai lati di Viale Europa dentro `R_ZONA`.
  - Mascherare le barriere: a x -58 e x 62 una transenna bianco-rossa anni 90 con lampeggiante giallo e un'utilitaria parcheggiata
    (`obj_v5/utilitaria.obj` esiste già). Funziona anche come tocco inquietante, «lavori» che nessuno fa mai.
  - Quando arrivano gli edifici di [ED], l'edificio 39 sarà la continuazione della schiera e il problema visivo si riduce.

### A6. Le stanze sotterranee di casa e bar sono scavate SOPRA Viale Europa vera (x 92-115)  — MEDIA-ALTA (blocca la posa dei luoghi)
- **Cosa si vede:** Viale Europa OSM passa per (90,6, -0,7)…(95,7, -0,3). `Pits[0] = (94..113, -8..13)` incava il terreno a -3 m con un raccordo di 25 m,
  e `Strade()` salta i segmenti entro 2 m dal pozzo (`Canolo.cs:744`). Il risultato è una strada interrotta e una conca larga 70 m.
  La chiesa Madonna della Neve (luoghi, in Unity x 111..139, z -37..-25) sta dentro il raccordo e risulterebbe inclinata e affondata di 1-2 m.
- **Causa:** `Canolo.cs:29-30` (`Rooms`, `Pits`), 238-239 (`Base`), 484 (niente edifici veri in `Rooms`).
- **Correzione [C#]:** spostare le stanze lontano da strade e luoghi, per esempio `Rooms = (600, -620, 730, -580)` con i pozzi corrispondenti,
  sotto terreno vuoto. Oppure tenerle a y = -40 senza incavare il Terrain e usare un Terrain hole solo sopra le porte. Vanno aggiornati
  `WorldBuilder.cs:225,257` (luci alle quote delle stanze) e le porte.

### A7. Lampioni tutti sullo stesso lato nelle foto, alternati nel gioco; forma un po' diversa  — MEDIA
- **Foto 01 e 02:** pali verde-petrolio alti circa 8 m, **tutti sul lato delle case** sul filo del cordolo, ogni 25-30 m. Il braccio è corto
  (circa 0,6 m), leggermente curvo, con una lampada piatta a «cobra».
- **Gioco:** `lampioni = [(-52,'N'),(-27,'S'),(-2,'N'),(24,'N'),(50,'S')]` (`canolo_nuova.py:355`), alternati. Il modello
  (`viale_europa_nuova.py:172-192`) è alto 7 m, con un collo di cigno da 1,45 m e un globo.
- **Correzione:**
  - **[LAY]** tutti a nord a x = -53, -28, -3, 22, 47 (passo 25), `Z_CN + 0.35`, yaw 0.
  - **[VE]** fusto fino a 7,4 m (`prisma(0,0,0.65,7.4,0.1,0.06)`), braccio con R = 0,5 e tratto dritto fino a z_py 0,75, cappello piatto
    0,5×0,22×0,08 m inclinato di 10°, vetro piatto sotto invece della sfera.
  - **[C#]** la luce in `Canolo.cs:922` va spostata a `(0, 7.2f, -0.75f)`.

### A8. Case a schiera: sequenza, civici duplicati, colori troppo saturi, balconi che sembrano pannelli neri  — MEDIA
- **Sequenza vera** (foto 01, 04, 05; i civici pari scendono andando verso est):
  - x ≈ 3: bottega rossa (28);
  - x ≈ 10: ocra con balcone curvo (26), già giusta;
  - x ≈ 16: gialla semplice (24);
  - x ≈ 22: ocra con balcone e tenda (22);
  - x ≈ 28: salmone-rosa (20);
  - a ovest: casa grigia ammuffita (giusta), poi una casa bianco-grigia con balcone e persiane verdi, poi una gialla con balcone (foto 04).
- **Gioco:** `SCHIERE_X` cicla i 4 modelli e i civici fissi `22/24/26/28` (`viale_europa_nuova.py:93-98`, `canolo_nuova.py:57, 352-353`):
  - a x 28,4 c'è una casa rossa con civico **28**, cioè un'altra bottega;
  - a x -10,4 c'è un altro «22».
- **Correzione:**
  - **[VE]** `casa_schiera(i, civico)` con tinta e civico separati. Generare le varianti nominate, per esempio `casa_schiera_0_24`, oppure togliere il civico
    dal modello e posarlo come piccolo modello `civico_NN` in **[LAY]**.
  - **[LAY]** est: 16,4 → gialla (tinta `#d8c27a`, civico 24), 22,4 → `CASE[0]` (22), 28,4 → `CASE[1]` (20), 34,4 → 18, 40,4 → 16, 52,6 → 12.
    Ovest: -10,4 → grigio-bianca `#bdb8ac` con persiane verdi (30), -16,4 → gialla (32), e via così.
- **Colori:** nelle foto sono sbiaditi e sporchi; nel gioco arancio e rosa sono vivi. Abbassare la saturazione di circa il 20% e virare verso il grigio.
  Per esempio ocra `#cdae6c` → `#c2aa78`, salmone `#d29582` → `#c49a8c`.
- **Balconi** (gioco_02, casa a destra): sembrano pannelli neri pieni. Le aste da 2,4 cm (`edifici_v5.py:194-196`), il ferro quasi nero `#2b2d2f`
  e l'MSAA spento producono aliasing. Nella foto si vede il muro attraverso.
  Correzione: MSAA (A3), ferro un po' più chiaro (`#3a3f3c`), passo 0,13.
- **Zoccolo:** nel gioco è in opus incertum a pietre grandi. Nelle foto è liscio, intonaco più scuro o lastre di pietra alte circa 0,5 m (foto 04).
  Bassa priorità.

### A9. Strada e incrocio: niente auto, niente cavi, tombini e rattoppi; striscia verde sull'asfalto  — BASSA-MEDIA
- **Foto 01 e 02:** auto parcheggiate sul lato case (Panda, Uno); cavi aerei che attraversano la strada; tombini; asfalto rattoppato.
  L'angolo a est di Manzoni ha un'aiuola con un cordolo basso arrotondato.
- **Gioco:** strada vuota e liscia. In gioco_01 c'è una linea verde diagonale sull'asfalto: è il Terrain che spunta fra due nastri o fra nastro e
  griglia del piazzale.
- **Correzione:**
  - **[LAY]** 2-3 `utilitaria` a z = -3,7 (corsia di sosta nord), a x 30, 41 e -22, con yaw 90 o 270.
  - **[C#]** cavi come linee sottili (tubi da 4 lati, raggio 1 cm) da un lampione alla facciata opposta, con una catenaria che cala di 0,5 m.
  - **[C#]** offset dei nastri da 0,03 a 0,05 dentro il `Plateau` (è piatto) e piazzale alla stessa quota del nastro di Viale Europa più 0,01.

### A10. Integrazione: `vegParts` mette in cache `null` (già segnalato da S7)  — MEDIA (fa sparire tutto senza log)
- **Causa:** `Canolo.cs:612-635`: dopo un modello non leggibile, il dizionario statico ricorda `null` per tutta la sessione dell'editor.
- **Correzione [C#]:** `vegParts.Clear(); sharedMats.Clear();` all'inizio di `Build`, e non salvare `null` (`if (list.Count == 0) return null;` senza assegnare).

### A11. Prestazioni  — BASSA (ora), MEDIA dopo la posa di edifici e luoghi
- I 343k triangoli sono dovuti soprattutto a:
  - 99 `cordolo_marciapiede` da circa 324 facce, cioè 24 piastrelle a blocchi per modulo: circa 32k;
  - 44 `muretto_ringhiera` da circa 444: circa 20k;
  - 11 schiere da circa 4,7k: circa 52k;
  - la pineta, 317 alberi.
- `Cell = 400` (`Canolo.cs:26`) mette tutta l'area giocabile in **una sola cella per materiale**: il frustum culling non serve e non ci sono LOD.
- **Correzione:**
  - **[C#]** cella da 50 m per i modelli di `nuova/` (chiave separata con `Cell2 = 50`).
  - **[C#]** con i 61 edifici [ED], usare `_l1` oltre 60 m dal rettangolo `Play`; ombre solo per il LOD0.
  - **[VE]** cordolo con piastrelle in texture invece che a blocchi: da circa 324 a circa 30 facce per modulo.
  - Va fatto prima di attivare le ombre (A3), che raddoppiano il costo dei triangoli che proiettano ombra.

---

## B. Problemi molto probabili da far confermare a Francesco (sono deduzioni dai dati)

### B1. Il lato sud a est di Via Manzoni non è un piazzale con il chiosco e la pineta: c'è un giardinetto e la casa-bar con la tettoia in tegole  — ALTA
Indizi:
1. Il punto OSM `amenity=bar` (Unity 33, -12) cade nell'edificio OSM 52 (x 24,6..43,7, z -23,9..-10,9), una sagoma da casa di 19×13 m a 1,6 m dal cordolo.
   `canolo_nuova.py:394` lo «sostituisce» con il chiosco.
2. Foto 02 (camera verso ovest, case a destra): a sinistra, a filo strada, c'è una **casa a due piani con la tettoia in tegole sul fronte**. Sotto
   sono seduti degli anziani con le sedie: è il bar del paese. Davanti c'è un prato con un albero capitozzato. Dietro c'è il cedro, e più in là il parco.
3. Foto 06: la minimappa dice «Laghetto», e via Bernardino Telesio in OSM comincia a (330, -45) in Unity. Il chiosco `bar;kiosk` OSM sta a
   (435..448, 17..23) e l'area picnic «Pineta Canolo Nuovo» a (417, -24): chiosco, fontana, tettoia in legno, pineta e scalinata stanno lì,
   **a circa 400 m a est**. Proprio il chiosco che `canolo_nuova.py` dichiara di ignorare (docstring, riga 20).
4. In OSM il bosco più vicino (poligono forest) ha z ≤ -413: dietro l'edificio 52 non c'è nessuna pineta.
5. Foto 05 e 01: all'angolo sud-est dell'incrocio con Manzoni c'è un **giardinetto**: prato con un cordolo di cemento basso a due gradoni
   (circa 0,35 m), una panchina sul prato rivolta alla strada, il cedro e alberelli giovani. Il parco con il muretto e la ringhiera sta
   dall'altra parte di Manzoni.

Correzione proposta:
- **[LAY]**
  - Togliere piazzale, chiosco, fontana, tettoia in legno, scalinata e pineta da x 10..46 (`canolo_nuova.py:49-51, 61, 316-318, 372-377, 380-389`).
  - Area x 6,6..24, z -10,8..-24: prato con il cordolo basso (modulo nuovo in [VE] da 2 m, 0,3×0,35 m, cemento `#9a978e` macchiato);
    `panchina` a (14, -13,5) yaw 180; `cedro_0` a (18, -19); un albero capitozzato a (23, -12,5) (modello nuovo in [LU]: tronco nodoso
    alto 3 m, 4-5 monconi, poche foglie).
  - Edificio 52: toglierlo da `sostituiti` e posarlo con il modello [ED].
  - `tettoia_tegole` a (34, -13,3) yaw 180, con il fronte aperto verso la strada e il muro di fondo contro la casa, invece di (-8, -33) nel parco.
  - La porta di gioco del bar va sulla casa 52, sotto la tettoia.
  - Cordolo e marciapiede sud continui da 6,6 a 62, con i varchi di A5.
- **[LU]/[LAY]** Chiosco, fontana, tettoia in legno, pineta, scalinata e scritte vere (nessuna, vedi A1) vanno al Laghetto, intorno a
  (330..450, -45..25) in Unity. È fuori dall'area giocabile ma visibile come sfondo; serve un secondo `Plateau` se si vuole renderlo giocabile.
- Impatto sul gioco: «di sera il bar» resterebbe davanti alla bottega (anzi, più vicino al vero); cambia solo l'edificio.
  **Serve l'OK di Francesco**, perché tocca le scelte di S3 sul laghetto.

### B2. Edificio OSM 30 «nel parco»
L'edificio sta a x -33..-15, z -62..-14 ed è vero: nella foto 01 dietro il parco ci sono lunghi blocchi a due piani con il tetto in coppi.
Nella foto, però, sembra a 15-20 m dal muretto, mentre nel gioco è a 3 m (z -14 contro il muretto a -10,95). Può darsi che dipenda dall'OSM o dalla
raddrizzatura (lì sposta circa 1 m). Da verificare con l'immagine satellitare. Se è davvero a 3 m, il parco giochi (x -13..-5) deve restare a
x > -13 e i pini di A2 vanno a x ≥ -14.

### B3. Parco giochi
Nella foto 01 e nella 05 (ultimo pannello) scivolo giallo, castello e tettuccio blu sono **sul prato del parco**, senza un recinto proprio, a circa
5-8 m dal muretto. Il modello ha un recinto 8×6 m con cancelletto (`viale_europa_nuova.py:326-330`). Suggerisco di togliere le 5 `ringhiera` del
recinto e di aggiungere un tettuccio blu 2×2 m sul castello. La posizione (-9, -18) va bene, ma è da confermare.

### B4. Raddrizzatura di Viale Europa
Lo scarto fra la strada OSM e z = -6 dentro la finestra è piccolo (z OSM da -4,7 a -6,9, quindi ≤ 1,3 m). La «strada che non combacia a z ≈ -14»
della vista dall'alto non viene da lì: è il nastro fuori finestra che piega a sud (-10,5 a x -90), più il Terrain grossolano. Il Terrain ha
4,9 m per campione e `heightmapPixelError 4` (`Canolo.cs:358`), e copre i nastri a +3 cm visti da lontano: gioco_00 è da 300 m.
A terra il difetto si vede meno. Per avere strade sempre visibili: `heightmapPixelError = 1` entro 150 m, oppure nastri a +0,08 fuori dal `Plateau`.

---

## C. Come posare i pezzi in arrivo

### C1. Edifici `canolo_nuova_edifici.py` → `obj_v5/nuova/edifici/edifici.json` (61 sagome, 290 file)
- Usare il campo pronto `unity: {x, z, yaw}`: `Put("nuova/edifici/" + id, new Vector3(x, y, z), Quaternion.Euler(0, yaw, 0), Vector3.one, lod == 0)`.
  **Non** usare `cx/cz/r`, che sono nel frame LEGGIMI.
  Nota: la docstring di `canolo_nuova_edifici.py:16` («posizione Unity = (cx + TX, quota, TZ - cz)») è vecchia e non tiene conto della rotazione di
  -137°. Va corretta perché non induca in errore.
- **Quota:** `y = media(Ground ai vertici pts trasformati e al centro)`, come `Modello()` in `Canolo.cs:546`. Le mura scendono solo a y = -1: se
  `media - min(Ground ai vertici) > 0,9` si vede il vuoto sul lato a valle. In quel caso usare `y = min + 0,9` e loggare l'id.
- **Esclusioni:**
  - saltare gli id in `canolo_nuova.json:sostituiti` (bottega, case della fila nord), tranne il 52 se si accetta B1;
  - per ogni `osm` posato, aggiungerlo a `replaced` così `Edificio()` non disegna anche il vecchio `v5/canolo/b<id>` o l'estrusione.
    Le file divise (`b<id>a`, `b<id>b`…) condividono `osm`.
- **LOD:** `_l1` oltre 60 m dal rettangolo `Play`, con ombre solo sul LOD0. Ingombri: `boxes.Add` con il bbox della sagoma, così gli alberi sparsi
  non ci crescono dentro.

### C2. Luoghi `luoghi_nuova.py` → `obj_v5/nuova/luoghi/luoghi.json`
- **Attenzione:** il json è scritto in **cp1252**, non in UTF-8: il byte 0xAB «…» in `area_picnic.nota` rompe `json.load(..., 'utf-8')` e in Unity
  diventa un carattere U+FFFD. Correzione **[LU]**: `open(..., 'w', encoding='utf-8')` (o `ensure_ascii=True`).
- **Frame:** il json è nel frame LEGGIMI (x est, z nord), **non** in Unity. Trasformazione, con le stesse costanti di `canolo_nuova.json`:
  `x_g = x_L + (16.159556 - LON0)·KX`, `z_g = -(z_L + (38.332 - LAT0)·KZ)` (canolo_geo), poi `ToU`. Yaw Unity = `yaw_json - rot` = `yaw_json + 137,12`.
- Meglio che sia **[LU]** a scrivere direttamente un campo `unity` come fa [ED]. Valori calcolati:

| oggetto | Unity (x, z) | yaw Unity | note |
|---|---|---|---|
| chiesa_madonna_della_neve | (124,4, -30,9) | 137,1 | dentro il raccordo del pozzo: prima A6 |
| panificio_pane_amore_fantasia | (119,1, -124,7) | 317,1 | |
| fontanella | (-224,6, -12,8) / (-222,7, -6,1) | 137,1 | Viale Europa a x -224 passa a circa z -11..-13: controllare che non stiano in carreggiata, eventualmente spostarle di 2 m sul ciglio |
| area_picnic | (416,8, -23,9) | 137,1 | al Laghetto (B1) |
| prato_bordo | (95,5, -85,3) | 137,1 | |
| castagno, pino_giovane, ulivo, castagno | (77,0, -60,7), (49,9, -64,5), (47,9, -71,1), (49,3, -79,3) | 157 / 247 / 27 / 77 | |

- Quota: `Ground` al pivot. Per la chiesa usare il minimo ai vertici (sagoma 28×12 m) e far scendere lo zoccolo di 1 m.
  `boxes.Add` per chiesa e panificio.

---

## D. Atmosfera anni 90 con un tocco inquietante (proposte rapide, a basso costo)
- Auto anni 90 parcheggiate (A9), cavi aerei, antenne TV sui tetti (foto 04), contatori e cassette postali. Ci sono già in parte (`casa_schiera`, contatore).
- Cielo di giorno coperto e velato come nelle foto, non azzurro pieno. Le transenne «lavori in corso» ai bordi della finestra giocabile (A5)
  chiudono il mondo in modo credibile e un po' sinistro.
- Una sola finestra accesa per casa di giorno (già fatto) va bene; di notte persiane quasi tutte chiuse e lampioni con un guasto ogni tanto
  (uno spento, uno che sfarfalla).

---

## Le 5 correzioni più importanti
1. **Togliere tutte le scritte a terra** (`canolo_nuova.py:360-363`): sono le etichette e la freccia di Street View, non vernice.
2. **Cedri**: raggio da 6,2 a 3,6, base da 4 a 6 m, tronco più sottile, cuscini sottili e spioventi; spostarli fuori dal parco e dall'edificio 30.
   Lungo il muretto vanno 3 pini laricio, come nella foto 01.
3. **Luce**: ombre morbide sul sole, MSAA 4x, asfalto più chiaro (0,40) e con texture, nebbia lieve di giorno.
4. **Lato sud a est di Manzoni** (da confermare con Francesco): giardinetto con il cedro e la panchina, poi la casa-bar OSM 52 con la tettoia in tegole
   a filo strada (34, -13,3). Chiosco, pineta e scritte Telesio vanno al Laghetto vero, circa 400 m a est.
5. **Raccordo**: marciapiede nord fino ai muri (2,3 m); varchi per le vie Volta, x -55 e Carducci; cordoli prolungati 40 m oltre la finestra e
   transenne alle barriere. Stanze sotterranee spostate lontano da Viale Europa e dalla chiesa (x 92-115 oggi è una conca).
