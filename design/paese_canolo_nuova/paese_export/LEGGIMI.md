# Canolo Nuova – riferimenti per la ricostruzione in Unity

Riquadro: nord 38.334387, sud 38.327850, ovest 16.155535, est 16.163544.
Centro indicato da te (origine consigliata per Unity): 38.332000 N, 16.159556 E.

## Contenuto
- `foto/` – 6 schermate di Street View (apr 2024) scattate da te, rinominate:
  1. `01_viale_europa_22_incrocio_parco_giochi` – Viale Europa verso sud-est, incrocio con il parco giochi
  2. `02_viale_europa_8_cedro_e_tettoia` – cedro, tettoia in tegole, auto parcheggiate
  3. `03_bottega_alimentari_stilo_facciata` – facciata della bottega (n. 28)
  4. `04_bottega_da_via_manzoni` – la bottega vista da Via Manzoni
  5. `05_viale_europa_22_marciapiede_e_giardino` – dettagli di marciapiede, muro, panchina e verde
  6. `06_laghetto_bar_chiosco_e_pineta` – chiosco-bar, fontana e margine della pineta al Laghetto
- `dati_osm/` – dati di OpenStreetMap ridotti alla zona che ti interessa (GeoJSON, coordinate lon/lat WGS84):
  - `r_strade_di_interesse.geojson` – Viale Europa, Via Manzoni, Via Telesio Bernardino / Quattro Novembre (asse stradale, ~2,3 km sommando i tratti)
  - `r_strade_vicine.geojson` – strade entro 45 m dalle precedenti
  - `r_edifici_vicini.geojson` – 61 impronte di edifici entro 45 m (su 126 nel riquadro)
  - `r_verde_e_luoghi.geojson` – bosco (1 poligono), 4 alberi singoli, 4 prati, bar/chiosco, fontane, panificio, chiesa, area picnic «Pineta Canolo Nuovo»

## Limiti dei dati
- OSM non ha altezze né numero di piani per nessuno dei 126 edifici: vanno stimati dalle foto.
- Il bosco è un solo poligono e gli alberi mappati sono 4: la densità della pineta si ricava dalla foto 06, non da OSM.
- Mapillary non ha nessuna foto in quest'area (controllato fino a ~4 km), per questo si usano le tue schermate.

## Da mettere in Unity: lon/lat → metri
Con origine (lat0, lon0) = (38.332000, 16.159556):
`x = (lon - lon0) * 111320 * cos(lat0 in radianti)`  (est)
`z = (lat - lat0) * 110574`                           (nord)

## Osservazioni dalle foto (stime a vista, non misure)
**Viale Europa**
- Carreggiata in asfalto con una corsia per senso e sosta su un lato, larga circa 6–7 m. Scritta bianca «Viale Europa» con freccia dipinta sull'asfalto; cartello di dare precedenza all'incrocio vicino al parco giochi.
- Cordolo in pietra scura; marciapiede stretto (~1,5 m) in piastrelle quadrate grigie sul lato case; sul lato del parco giochi un muretto a secco in pietra con ringhiera in ferro verde.
- Pali dell'illuminazione in acciaio verde-petrolio con un solo braccio curvo, circa ogni 25–30 m.
- File di case a schiera di 2 piani (circa 7–8 m al colmo), intonaco giallo ocra, salmone, grigio e rosso, tetti in coppi di terracotta con grondaie sporgenti, balconi con ringhiere in ferro, persiane verdi o marrone scuro, piccole pensiline in coppi con mensole in legno, numeri civici sulle porte.
- Alberi: grandi cedri e pini accanto al parco giochi e alla tettoia (foto 01, 02, 05).

**Bottega (Alimentari da Anna, n. 28)**
- Facciata rosso mattone con veranda vetrata a telaio marrone al piano superiore, pensilina in coppi sulla porta laterale, insegne in legno «Alimentari… Prodotti tipici» e «Salumi e formaggi», sedie e tavolini di plastica bianca, vasi di fiori e cartoni davanti all'ingresso.
- Case vicine: a destra ocra con balcone in ferro battuto curvo e persiane verdi, a sinistra grigia e ammuffita.

**Laghetto: chiosco-bar e pineta (foto 06)**
- Chiosco a un solo piano con pareti bianche, tetto a falde in coppi rossi, tenda a strisce sul banco; accanto una fontana in pietra con tettoia e, a destra, una tettoia in legno con base in muratura.
- Pineta fitta: tronchi dritti e molto ravvicinati (a occhio 2–3 m tra l'uno e l'altro), rami solo nel terzo superiore, chiome che si toccano, altezza stimata 20–25 m, quasi nessun sottobosco; erba solo sul margine, con una scalinata e steccati in legno a croce all'ingresso. Probabilmente pino laricio, da verificare.
- Piazzale in asfalto davanti, con le scritte di strada «Bernardino Telesio» e «4 Novembre» dipinte.

## Nota sulle foto
Le immagini sono schermate di Google Street View: tienile come riferimento per modellare e per scegliere colori e proporzioni, ma per texture o materiali da distribuire nel gioco usa foto tue.
