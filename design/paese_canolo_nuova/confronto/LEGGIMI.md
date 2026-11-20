# Confronto gioco / foto vere – Canolo Nuova

Screenshot 1600x900 della scena `Assets/Scenes/Game.unity` (mondo cotto con «uarewhatueat/Cuoci il mondo nella scena»), fatti con una camera temporanea in edit mode (Camera.Render su RenderTexture, URP), luce diurna della scena (sole 50°/330°, intensità 1, senza ombre, senza nebbia). Occhi a 1,6 m sopra il terreno, FOV verticale indicato (orizzontale ~ 1,78x più largo). Coordinate di gioco: x est, z nord, y su; yaw 0 = guarda verso +z (nord, verso le case), 90 = +x (est), 180 = -z (sud), 270 = -x (ovest). Foto in `../paese_export/foto/`.

Geografia utile: bottega a x 0..6 (porta x=3, z=0), fila di case a z>0, Viale Europa lungo x a z≈-6, parco con giochi e cedri a sud-ovest (x<-1,8, z<-10), Via Manzoni scende da x≈3, piazzale + chiosco-bar (porta 37,5/-15) + pineta (x 11..40, z -96..-16) a sud-est.

## Screenshot

| File | Posizione (x, y, z) | Direzione (yaw / pitch) / FOV | Foto corrispondente |
|---|---|---|---|
| `gioco_00_vista_dall_alto.png` | (2, 300, -48) | ortografica dall'alto, nord in alto, size 75 (150 m in verticale) | nessuna (mappa dell'area) |
| `gioco_01_viale_europa_incrocio_parco_giochi.png` | (22, 1,6, -5) | 270° (ovest) / 0° / 60° | 01 Viale Europa 22: case a destra, parco giochi e cedri a sinistra |
| `gioco_02_viale_europa_cedro_e_tettoia.png` | (8, 1,6, -7,5) | 262° / 0° / 60° | 02 Viale Europa 8: cedro e tettoia a sinistra, case a destra |
| `gioco_03_bottega_facciata.png` | (3,2, 1,6, -7,8) | 0° (nord) / +3° / 60° | 03 facciata Alimentari Stilo |
| `gioco_04_bottega_da_via_manzoni.png` | (5, 1,6, -13) | 355° / +2° / 65° | 04 bottega da Via Manzoni |
| `gioco_05_viale_europa_marciapiede_e_giardino.png` | (4, 1,6, -9,7) | 238° / -3° / 65° | 05 (pannello destro: panchina, muretto, giardino con cedro) |
| `gioco_05b_viale_europa_marciapiede_case.png` | (-18, 1,6, -1,8) | 100° / +8° / 65° | 05 (pannelli sinistro/centrale: marciapiede, civico, pensiline) |
| `gioco_06_laghetto_chiosco_e_pineta.png` | (29,5, 1,6, -5,5) | 180° (sud) / +5° / 70° | 06 chiosco-bar, fontana e pineta |
| `gioco_07_bottega_tre_quarti.png` | (16, 3,5, -9) | verso (3, 3, 0) (circa 305°) / 60° | nessuna (3/4 della bottega da est) |
| `gioco_08_chiosco_e_pineta.png` | (46, 3, -4) | verso (33, 6, -24) (circa 213°) / 60° | nessuna (3/4 del chiosco con la pineta) |
| `gioco_09_dentro_la_pineta.png` | (28, 3,05, -45) | 180° (sud) / 0° / 65° | nessuna (dentro la pineta; il suolo qui è a y=1,45) |

Nota: la 02 non inquadra la tettoia in tegole (sta a (-8, -33), dentro il parco, lontana dalla strada): nel gioco non è accanto alla carreggiata come nella foto.

## Console Unity

Letta prima di tutto: solo 8 avvisi «ImportFBX Warnings: Mesh 'default' has no normals. Recalculating normals.» (vecchi, import dei modelli).

Primo «Cuoci il mondo»: 27 warning `Canolo: modello non posabile (mesh non leggibile? reimporta la cartella Resources/Models/v5): nuova/<modello>` per tutti i modelli della cartella `Assets/Resources/Models/v5/nuova` (cordolo_marciapiede, muretto_ringhiera, casa_grigia, casa_ocra, casa_schiera_0..3, lampione_verde, cartello_precedenza, scritta_viale_europa, scritte_incrocio, piazzale_scritte, parco_giochi, tettoia_tegole, cedro_0/1, panchina, chiosco_bar, fontana_tettoia, tettoia_legno, scalinata_steccato, pino_laricio_lod/0/1/2). Causa: i .meta dei modelli hanno `isReadable: 0` (ObjMaterialFix lo mette a true solo in OnPreprocessModel, ma l'asset non era stato reimportato dopo la creazione dei .meta). Dopo il primo errore Canolo.cs mette in cache `null` per modello in un dizionario statico (`vegParts`), per cui anche un secondo «Cuoci» nella stessa sessione dell'editor non posa nulla e non logga nulla.

Rimedio usato: reimport forzato (ForceUpdate) di `Assets/Resources/Models/v5/nuova` (mesh leggibili), ricarica dei domini (`EditorUtility.RequestScriptReload`), nuovo «Cuoci il mondo»: 0 errori, 0 warning. Riga di riepilogo: `Canolo: 142 edifici (142 modelli v5), 1595 alberi, 343668 triangoli di modelli v5 (vegetazione, case, arredo, pineta), 0 mesh combinate` e `Mondo cotto in Assets/Scenes/Game.unity (741 oggetti generati in Assets/Scenes/Game_Mondo.asset)`. Scena salvata. Console dopo gli screenshot: 0 errori, 0 warning.

Il reimport ha riscritto i .meta dei modelli `nuova` con `isReadable: 1` (inclusi nel commit). Da sistemare (codice, non fatto qui): non mettere in cache `null` in `Canolo.Veg` (o svuotare `vegParts` all'inizio di Build).

## Problemi evidenti notati

- Nessun modello specchiato (case grigia a sinistra, ocra a destra della bottega come nelle foto 03/04) né galleggiante.
- Scritte a terra (`scritte_incrocio`, `piazzale_scritte`, `scritta_viale_europa`): a luce radente (foto 04/05/06 da terra) sono illeggibili, a strisce/moiré (taglio alpha senza mipmap/filtro) e leggibili solo dall'alto o da nord (da Viale Europa verso sud sono capovolte).
- Cedri (`cedro_0/1`): chioma molto grande e bassa (base ~3 m, raggio ~8 m), copre la carreggiata e la visuale in 02, 04, 05, 07; nella foto la chioma comincia più in alto e il cedro è slanciato. Il cedro a (-3,6, -13) ha il tronco che compenetra l'angolo di muretto/ringhiera del parco (05).
- Pineta: tronchi molto alti, nudi e a sezione quasi quadrata (visibili da dentro, 09), suolo grigio liscio con riflesso (nessuna lettiera/terra), nessun sottobosco; nella foto 06 le chiome sono più basse e fitte (terzo superiore), tronchi tondi. Dal piazzale si vedono tronchi spogli sporgere fino a terra a ridosso della tettoia in legno.
- Edifici generici OSM (parallelepipedi a tetto rosso con texture a macchie bianche, senza finestre vere) dietro il parco e ai lati: grossi blocchi chiari sullo sfondo di 01, 02, 05, 06 e 08; un grosso edificio OSM sta nel parco dietro i giochi (x -33..-15, z -13..-63).
- Vista dall'alto: Viale Europa giocabile (x -58..62, z=-6) finisce di colpo ai bordi e non combacia con la strada OSM che prosegue più a sud (z≈-14); il piazzale e Via Manzoni sono larghi come le strade vere ma senza cordoli.
- Bottega: la veranda vetrata della foto (aggetto marrone) è una finestra piatta; i tavolini/sedie di plastica sono bianchi lisci molto geometrici; vetri della porta e vetrina con texture a chiazze bluastre.
- Illuminazione: scena senza ombre, pavimentazioni e asfalto molto piatti e scuri rispetto alle foto (asfalto grigio-blu uniforme, senza crepe/rattoppi).
- Il parco giochi e la tettoia in tegole stanno al centro del parco, non a ridosso della strada come in foto 02.
