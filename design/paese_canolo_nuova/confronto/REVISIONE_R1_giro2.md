# Revisione R1, secondo giro: bottega, chiosco-bar, laghetto, pineta, interni

Revisore: R1 (Opus), sola lettura. Ho guardato le foto 03, 04 e 06 (più la 02 per la tettoia), le immagini nuove `immagini canolo/piccole/01`, gli screenshot gioco_00, 03, 04, 06, 07, 08, 09, 13, 14, 15 e 16 e i render Blender (chiosco_bar ×4, fontana, scalinata, tettoia_tegole, pini). Ho incrociato tutto con `Canolo.cs`, `WorldBuilder.cs`, `canolo_nuova.py`, `laghetto_nuova.py`, `canolo_nuova.json`, gli obj/mtl di `Resources/Models/v5/nuova` e i `PC_RPAsset`/`PC_Renderer`.
Coordinate: x est, z nord. Bottega: porta (3, -0,45). Chiosco: porta (23,5, -15), yaw 180.

Aree:
- **[PY-L]**: `laghetto_nuova.py`
- **[PY-B]**: `bottega_nuova.py`
- **[LAY]**: `canolo_nuova.py`, cioè `canolo_nuova.json`
- **[C#]**: `Canolo.cs` / `WorldBuilder.cs` / impostazioni URP

---

## 1. Punti del giro 1

| # | Punto | Stato | Note |
|---|---|---|---|
| A1 | Pineta a pali nudi | **PARZIALE** | Fatto: varianti di bordo con chioma da 0,2 H, interni da 0,45 H, fusto Ø 0,4 grigio-bruno, scala 0,9-1,05, LOD a 6 lati oltre 30 m, ombre sui pini vicini. In 06 il margine ora è un muro scuro continuo. Resta un problema: la sagoma è da **abete natalizio** (palchi regolari a stella, cono che si stringe, punta a spillo), non da laricio. Vedi N2. |
| A2 | Pino dentro la scalinata, gradino nel vuoto | **RISOLTO** | Nessun albero a z > -26 tra x 9 e 45 (`canolo_nuova.json`). Il pino più vicino a scala, fontana e chiosco sta a 11-13 m. La scarpata di +1,2 m è in `Canolo.cs:242-249` e torna con i 7 gradini (1,2 m). |
| A3 | Ordine chiosco, fontana, scalinata, strada, tettoia | **RISOLTO** | Da est a ovest: chiosco (23,5), fontana (16,4), scalinata (11,9), Via Manzoni, tettoia in legno oltre la strada (-4,2, -28,5, yaw 270). Ma si è aggiunta la `tettoia_tegole` sul piazzale (N3), e lo spazio tra chiosco e fontana è troppo stretto (N4). |
| A4 | Materiali lucidi | **RISOLTO** | `WorldBuilder.cs:353-354`: smoothness 0,08 e niente speculare. I suoli derivano da `Mat()` (`Canolo.cs:357`). |
| A5 | Sole senza ombre | **RISOLTO** | Ombre morbide nella scena e `PC_RPAsset` a 70 m con 3 cascate. Pini vicini con `shadow=true` (`Canolo.cs:1060-1061`). Veranda e pensilina ora si leggono (03, 07). |
| A6 | Scritte capovolte sul piazzale | **RISOLTO (tolte)** | Errore mio del giro 1: «Telesio Bernardino / 4 Novembre» nella foto 06 è l'etichetta di Google Maps, non vernice. Toglierle era giusto. |
| A7 | Steccati a croce | **PARZIALE** | C'è il modulo `steccato_croce`, con una fila sul ciglio a z -22,2 (x 15,3..42,8) e x 38,8..46,3 a z -16,6. Manca la campata in diagonale sul piazzale fra chiosco e fontana: nella foto 06 è l'elemento più vicino alla camera. Vedi N4. |
| A8 | Chiosco sul prato | **RISOLTO** | `Z_PIAZZALE = -15.3` (`canolo_nuova.py:49`). |
| A9 | Facciata della bottega | **QUASI RISOLTO** | Pensilina larga in tegole con mensole curve, insegna Salumi 1 × 1,15, sedie monoblocco a schienale pieno, tendina sulla porta, base della veranda chiara: tutto torna con la foto 03. Resta la vetrina della porta con chiazze bianco-azzurre (texture `vetro`, 03 e 14), da passare a `liscio #1d2528` come la porta del chiosco. |
| A10 | Zoccolo della casa ocra | **RISOLTO** | Lastre chiare con giunti (03, 04, 07). |
| A11 | Fontana a pozzo | **RISOLTO** | Larghezza 1,9 m, colmo 1,85, in cemento, con il cippo rosso. Il cippo però è incollato alla vasca (render `fontana_tettoia_tq`): nella foto è un paletto separato, 1 m davanti a destra. Dettaglio minore. |
| A12 | Cache che si avvelena | **RISOLTO** | `Canolo.cs:126` svuota `vegParts`, `sharedMats` e `missing`. `:713` non salva i `null`. |
| B1 | Bar «di fronte» alla bottega | **RISOLTO** | Decisione di Francesco: porta a (23,5, -15), a 25 m dalla porta della bottega. |
| B3 | Tetto del chiosco | **RISOLTO** | Colmo a H + 0,6 (~11,5°) e gronde di 0,85 m (`laghetto_nuova.py:126-127`). |
| B4 | Tettoia in legno | **RISOLTO** | Sul lato ovest di Via Manzoni, con il varco nel muretto. |
| B5 | Anni 90: telecamere e auto | **RISOLTO** | Telecamere tolte (`bottega_nuova.py:359`), Panda e Uno sul piazzale e sul viale. L'asfalto però sembra ghiaia (N10). |
| — | «Prestazioni: niente di evidente» | **SBAGLIATO** | Nel giro 1 avevo sottostimato. Vedi N1. |

---

## 2. Problemi nuovi, in ordine di gravità

### N1. Prestazioni: la combinazione funziona, ma ogni colore è un materiale a sé (ALTA) [C#] (+[PY-L] facoltativo)
**Cosa succede davvero**
- **«0 mesh combinate» non è vero, è un errore del log.**
  - `Canolo.cs:152` stampa `meshes.Count` dopo `Flush(g)` (`:148`).
  - `Flush()` svuota sia `placed` (`:497`) sia `meshes` (`:517`), quindi il conteggio è sempre 0.
  - In realtà `Put()` e `TryModel()` accumulano in `placed` per (materiale, cella 50 m, ombra), e `Flush()` (`:484-496`) fa un `CombineMeshes` per ogni chiave.
- **Il numero di renderer viene da quante chiavi ci sono, cioè dai materiali.**
  - `sharedMats` unisce per nome del materiale (`:672`, `:709`), e i nomi sono «texture_colore» (`aghi_26422a`, `metallo_3a3d40`...).
  - In `Models/v5/nuova` ci sono **354 materiali distinti**, 883 in tutto `v5`.
  - Modelli dell'area: `chiosco_bar` **101** materiali, `bottega_esterno` 41, `bottega_arredo` 28, `casa_ocra` 28, ogni pino 6 (5 verdi casuali per ciuffo, `laghetto_nuova.py:521,524`).
- **La cella al chiosco è sovraffollata.**
  - Le case della fila nord hanno il pivot a z = -0,45. Bottega, case, chiosco, piazzale, auto e il nord della pineta finiscono quindi tutti nella stessa cella (0, -1) di `CellOf()` (`:742`).
  - Lì ci sono qualche centinaio di materiali, cioè altrettanti renderer.
  - Da qui i 1365 renderer nel frustum. I 475 mila triangoli sono la somma delle celle intere toccate dal frustum: un limite superiore, non un dato misurato.
  - Con 3 cascate d'ombra, ogni renderer che proietta ombre si ridisegna fino a 3 volte (`Arredo` posa tutto con `shadow=true`, `:1018`).

**Correzione**
1. **Log** (`Canolo.cs`). In `Flush()` contare `int nComb = placed.Count + meshes.Count` prima dei `Clear()`, restituirlo e stamparlo al posto di `meshes.Count`. Aggiungere i triangoli per cella, così S7 vede subito le celle pesanti.
2. **Fondere i materiali quasi uguali, solo in C# e senza riesportare.**
   - Chiave di `sharedMats` = texture + colore quantizzato, al posto del nome:
     ```csharp
     static string MatKey(Material m) { var t = m.mainTexture; var c = m.color;
         return (t ? t.name : "-") + "_" + Mathf.RoundToInt(c.r*12) + Mathf.RoundToInt(c.g*12) + Mathf.RoundToInt(c.b*12) + (m.IsKeywordEnabled("_EMISSION") ? "e" : ""); }
     ```
   - Usarla in `:672` e `:709`.
   - I 5 verdi degli aghi diventano 1-2, i 10 «metallo_scuri» 2-3. Stima: renderer da ÷3 a ÷4.
3. **Soluzione piena, consigliata in seguito: colore nel vertice.**
   - In `Veg()` copiare ogni submesh con `colors = Kd`, poi mettere in cache per texture.
   - Un solo Shader Graph «Lit × vertex color» per tutto `v5`.
   - Risultato: ~40 materiali in tutto il gioco, cioè ≤ 40 renderer per cella.
4. **Pini.** `Canolo.cs:1054`: oggi `near = d < 30` mette a LOD0, con ombra, quasi tutti i 179 pini del blocco (il corridoio di Via Manzoni arriva fino a z -42). Correzione:
   - LOD0 solo per i pini di bordo con d < 30 e per gli interni con d < 12;
   - gli altri a `_lod`;
   - `shadow` solo per d < 20.
   - Gli interni stanno dietro il muro dei pini di bordo e non si vedono.
5. **Ombre.**
   - `PC_RPAsset`: 2 cascate invece di 3, distanza 60 m.
   - `Put(…, shadow:false)` per i modelli sotto 1 m: cordoli (già esclusi), steccati, cassonetti, auto lontane.

### N2. Pini con sagoma da abete natalizio (ALTA, è la vista principale del bar) [PY-L]
- **Nel gioco (06, 08, render `pino_laricio_*`):** palchi a stella regolari ogni 1,4 m, un cono che si stringe fino a una punta a spillo, chiome «a pagoda».
- **Nella foto 06:** il laricio ha il fusto dritto e una chioma **colonnare irregolare**, fatta di ciuffi a gruppi, larga quasi uguale per tutta l'altezza, con la cima arrotondata.
- **Cause:**
  - `laghetto_nuova.py:520`: `R = (0.9 + 0.7*f)*kR` con `f` che va da 1 a 0,15, quindi un cono.
  - `:465`: le punte corte a 0,35-0,5 R danno la stella.
  - `:514-516`: livelli equidistanti.
  - `:525`: cima con `rise = 1.5`, cioè lo spillo.
- **Correzione:**
  - `R = (1.25 + 0.25*f)*kR`, raggio quasi costante;
  - punte corte a `R*uniform(0.7, 0.9)`;
  - quota del palco con `+ rng.uniform(-0.5, 0.5)` e il 20% dei ciuffi laterali saltati (`if rng.random() < .2: continue`), per avere dei vuoti;
  - `L` per singolo ciuffo `*uniform(0.7, 1.3)`;
  - cima `ciuffo(…, R=1.1, rise=0.4)`.
  - LOD (`:536`): due prismi quasi cilindrici (r 2,0/1,7) invece di tre coni.
  - Il conto dei triangoli non cambia.
- **Corteccia (09):** la texture `corteccia` dà una fila di pois scuri. Serve una texture a placche verticali grigie, oppure `liscio #6b5f52`.

### N3. `tettoia_tegole` sul piazzale: un capanno che nella foto non c'è e copre il bar (MEDIA-ALTA) [LAY]
- **Nei dati:** `canolo_nuova.py:486` la posa a (34, -13,3), su x 30,3..37,7 e z -10,5..-16,1. È sull'asfalto, staccata da qualunque casa: R2 l'aveva pensata contro la casa-bar OSM 52, ma quella casa è tra i `sostituiti` (`rect_sost`, `:341`).
- **Effetti:**
  - Nella foto 06, a sinistra del chiosco ci sono solo parcheggio e steccati.
  - Nel gioco (06) è un cubo rosa grande quanto il chiosco. Da est (08) nasconde il bar.
  - Il suo `blocco` toglie al giocatore metà del piazzale.
- **Correzione:** togliere la riga `:486`. Il piazzale a est torna parcheggio, come nella foto. Se Francesco la vuole (foto 02), va **appoggiata a una casa**: per esempio contro una casa a schiera sul lato sud, con il suo muro di fondo, e mai sul piazzale.

### N4. Chiosco e fontana quasi a contatto; manca la campata diagonale (MEDIA) [LAY]
- **Nei dati:** il fianco ovest del chiosco (con il magazzino) arriva a x ≈ 18,4 (`blocco` 10,5 m a -0,16), la fontana parte da 17,5. Restano 0,9 m.
- **Nella foto 06:** tra il magazzino e la fontana ci sono **~6 m di prato**, con un vialetto, un paletto e lo steccato in diagonale che scende sul piazzale. La scalinata sta ~3,5 m a destra della fontana, e questo è giusto.
- **Causa:** `canolo_nuova.py:490-491` (fontana = chiosco - 7,1).
- **Correzione**, senza togliere il bar dal «di fronte»:
  - `CHIOSCO_X = 27.0` (25 m dalla bottega, sempre di fronte);
  - fontana a `CHIOSCO_X - 11.0` (16,0), scalinata a `CHIOSCO_X - 15.5` (11,5);
  - spostare la soglia della scarpata in `Canolo.cs:244` da 13,6 a 13,3;
  - aggiungere due campate in diagonale: `metti('steccato_croce', 19.0, -14.6, 25, t=1)` e `(21.3, -13.6, 25)`, dal ciglio verso il piazzale come nella foto.
  - Ricontrollare `area` e `piazzale`: non cambiano.

### N5. Interno del bar più grande e diverso dall'esterno (MEDIA) [C#]+[PY interni]
- **Esterno:** il chiosco, senza magazzino, misura 7,6 × 4,2 m (`laghetto_nuova.py:119`). Il fronte è per metà il banco di mescita aperto sotto la tenda, con la porta a 4,6 m dallo spigolo sinistro.
- **Interno:** la stanza Bar è 10 × 7 m (`WorldBuilder.cs:247`, 70 m² contro 32), con la porta al centro, un bancone sul fondo, 4 tavolini e il flipper. Non c'è il vano del banco con la tenda né la vista sul piazzale.
- **Correzione:**
  - `Room(p, 200, 0, 207.6f, 4.2f, 2.9f, 204.6f, …)`, porta a 4,6 m dal muro ovest;
  - bancone lungo il muro sud a sinistra della porta, con il vano del banco (x 200,6..203,7, davanzale 1,05) aperto o vetrato verso il piazzale;
  - 2 tavolini dentro e 4 sedie fuori (quelle del modello).
  - In `bar_interno` muri color `#d9d5c7` come l'esterno, oppure lasciare il giallo ma togliere il soffitto piano a travi: il chiosco ha il tetto a falde basse.
  - `WorldAnchors.BarSeats` da riallineare.

### N6. Linea d'erba continua tra Viale Europa e piazzale (MEDIA, si vede in ogni vista del bar) [LAY]/[C#]
- **Nel gioco (06, a y≈780, e 08):** una linea verde-gialla a z ≈ -9,3.
- **Causa:**
  - Il piazzale parte esattamente dal bordo della strada, `piazzale = [(…, Z_CS) …]` in `canolo_nuova.py:336`.
  - La strada (campioni ogni 4 m, `Canolo.cs:826`) e la griglia del piazzale (celle da 3,6 m, `:926-932`) hanno vertici diversi lungo lo stesso bordo: si apre una crepa e passa il Terrain.
  - In più, Viale Europa (rank 0) sta a +0,05 come il piazzale (`:825` contro `:940`): dove si sovrapporranno ci sarà z-fighting.
- **Correzione:**
  - In `Piazzale()` far partire la griglia da `a.y + 0.5f` (0,5 m sotto la strada) con `dy = .035f`;
  - oppure nel json `(X_PIAZZALE[0], Z_CS + 0.5)`.

### N7. Lampioni quasi spenti di notte (MEDIA-BASSA, gioco_14) [C#]
- **Causa:** `GlobalConfig.cs:192` `streetLampIntensity = 3` con range 11 e lampada a 7,2 m (`Canolo.cs:1029`). A terra arriva ~3/7,4² ≈ 0,05, contro uno 0,39 della luna. Il renderer è Forward+ (`PC_Renderer` `m_RenderingMode: 2`), quindi non è un limite di luci per oggetto.
- **Correzione:**
  - `streetLampIntensity ≈ 30`, `range 16`;
  - oppure una SpotLight verso il basso (angolo 110°, intensità 20) e il vetro del lampione emissivo.
  - È l'àncora di atmosfera della notte davanti alla bottega.

### N8. Lettiera della pineta bucata dal Terrain (BASSA, 09) [C#]
- **Causa:** `Canolo.cs:1041` usa una griglia a celle di 4 m, alta solo +0,04, sulla scarpata (che è curva). Il Terrain, più fitto, affiora a triangoli.
- **Correzione:** dipingere la lettiera come TerrainLayer «Wood Chips 02» nel rettangolo PINETA, usando l'alphamap del Terrain già creato in `Terreno()`, e togliere la griglia. Una draw call in meno e niente crepe. Ripiego: `cell = 2f`, `dy = .1f`.

### N9. Fascia di 5-6 m senza alberi tra il ciglio e la pineta (BASSA) [LAY]
- **Nel gioco (08):** i primi pini sono a z ≈ -27,4, lo steccato a -22,2 e il chiosco finisce a -21. Nella foto 06 i pini stanno subito dietro il chiosco e lo steccato.
- **Causa:** `canolo_nuova.py:493-495`. Gli steccati hanno `foot=`, quindi finiscono in `esclusi`, e per i pini di bordo vale `d < 4.5` → scarto (`:538`).
- **Correzione:**
  - togliere `foot` agli `steccato_croce` (bastano 1,5 m: un test a parte con `dist < 1.5`);
  - lasciare 4,5 m solo per chiosco, fontana e scalinata.
  - Risultato: pini da z ≈ -24.

### N10. Rifiniture visive (BASSA)
- **Asfalto del piazzale e del viale** (03, 06, 08): sembra ghiaia grossa e chiara.
  - Causa: `Canolo.cs:367`, «Asphalt 01» con tile di 8 m e tinta 0,62.
  - Correzione: tinta (.45,.45,.44), tile 5, oppure la texture procedurale `AsphaltTex()` con i rattoppi, più vicina alla foto.
- **Muri del chiosco verdognoli** (06), mentre nella foto sono bianchi sporchi.
  - Causa: `laghetto_nuova.py:123,130-131`, materiale `muffa`.
  - Correzione: `intonaco #e6e3da` per i muri, tenendo `muffa`/`crosta` solo per le colature già presenti.
- **Insegna «BAR»:** nel render frontale le macchie della texture `insegna` coprono la B, che si legge «CAR» (in 06 «BÀR»).
  - Correzione: `insegna` → `liscio #cfc6aa` sotto il testo, oppure il testo a z -0,02 sopra le macchie.
- **Vetrina della bottega:** vedi A9.

### N11. Screenshot di verifica non più allineati (BASSA, ma blocca la verifica) [doc S7]
- La camera di gioco_06, a (29,5, -5,5) con yaw 180, oggi inquadra x 18..41: **fontana e scalinata non compaiono in nessuno screenshot**, quindi N4 non si può verificare a occhio.
- Proposta per la vista corrispondente alla foto 06: camera a (18, -4), yaw 195, FOV 70. Inquadra il chiosco a sinistra e la tettoia in legno a destra.
- 09: spostare la camera di 1 m, perché un tronco è tagliato dal near plane.

---

## 3. Cose che tornano
- **Chiosco «complesso come le case»:** 10 mila triangoli, contro i 9 mila della bottega e i 3,3 mila della casa ocra.
  - Banco con bottiglie e macchina del caffè, tenda sciupata, porta rientrata con maniglioni, lampada, insegna, targa GELATI, bandierina, bacheca, frigo dei gelati, ghiaccio, magazzino in legno con porta in lamiera, retro con finestre e porticina, comignolo e antenna.
  - Orientamento come nella foto: banco a est, magazzino a ovest.
- **Bottega (03, 04, 07):** fedele alla foto, nessuno specchiamento, proporzioni giuste.
- **Interno casa (15):** adatto agli anni 90 (cucina, tavolo, lettino della figlia, letto, TV a tubo). Le macchie di sole sono normali, con le ombre accese.
- **Ordine del laghetto e scarpata:** giusti. Niente compenetrazioni tra pini e oggetti.

---

## Le 5 correzioni più importanti
1. **N1 Prestazioni [C#]:**
   - correggere il log di `Flush()`: la combinazione funziona, il «0» è falso;
   - fondere i materiali per texture + colore quantizzato (`MatKey` in `Canolo.cs:672,709`), poi il colore nei vertici con un solo Shader Graph;
   - pini interni a LOD oltre 12 m e ombre solo entro 20 m (`:1054-1061`);
   - 2 cascate d'ombra.
2. **N2 Sagoma del laricio [PY-L]:** chioma colonnare irregolare al posto del cono a stella (`laghetto_nuova.py:465,514-525,536`).
3. **N3 + N4 Laghetto [LAY]:**
   - togliere la `tettoia_tegole` dal piazzale (`canolo_nuova.py:486`);
   - aprire ~5 m di prato fra chiosco e fontana (`CHIOSCO_X 27`, fontana -11, scalinata -15,5) con la campata di steccato in diagonale.
4. **N6 + N9 Raccordi [LAY]/[C#]:** piazzale 0,5 m sotto Viale Europa (niente linea d'erba né z-fighting) e pini da z -24, subito dietro chiosco e steccato.
5. **N5 + N7 Bar e notte [C#]:** stanza del bar alle misure del chiosco (7,6 × 4,2) con il vano del banco verso il piazzale; lampioni a ~30 di intensità, range 16.
