# Confronto gioco / foto vere – Canolo Nuova

Screenshot 1600x900 della scena `Assets/Scenes/Game.unity` (mondo cotto con «uarewhatueat/Cuoci il mondo nella scena»), rifatti dopo il rimodellamento v5 (Terrain «Rilievo» con TerrainLayer MicroVerse, case/chiesa/pineta nuove). Fatti con una camera temporanea in edit mode (Camera.Render su RenderTexture, URP), luce diurna della scena (sole 50°/330°, intensità 1, ombre morbide attive nella scena, senza nebbia). Occhi a 1,6 m sopra il suolo (SampleHeight del Terrain + raycast), FOV verticale indicato (orizzontale ~ 1,78x più largo). Coordinate di gioco: x est, z nord, y su; yaw 0 = guarda verso +z (nord, verso le case), 90 = +x (est), 180 = -z (sud), 270 = -x (ovest). Pitch positivo = guarda in su. Foto in `../paese_export/foto/` e `design/immagini canolo/piccole/`.

Geografia utile: bottega a x 0..6 (porta x=3, z=0), fila di case a z>0, Viale Europa lungo x a z≈-6, parco con giochi e cedri a sud-ovest (x<-1,8, z<-10), Via Manzoni scende da x≈3, piazzale + chiosco-bar (porta 23,5/-15) + pineta (x 11..40, z -96..-16) a sud-est. Chiesa Madonna della Neve a (124,4, -30,9), Via Quattro Novembre da (95,7, -0,3) a (334, 21) verso est. Casa e Bar sono stanze separate a x≈3100 e x≈3200.

## Screenshot

| File | Posizione (x, z; y = suolo + 1,6) | Direzione (yaw / pitch) / FOV | Foto corrispondente |
|---|---|---|---|
| `gioco_00_vista_dall_alto.png` | (2, -48), y 300 | ortografica dall'alto, nord in alto, size 75 (150 m in verticale) | nessuna (mappa dell'area) |
| `gioco_01_viale_europa_incrocio_parco_giochi.png` | (22, -5) | 270° / 0° / 60° | 01 Viale Europa 22 |
| `gioco_02_viale_europa_cedro_e_tettoia.png` | (8, -7,5) | 262° / 0° / 60° | 02 Viale Europa 8 |
| `gioco_03_bottega_facciata.png` | (3,2, -7,8) | 0° / +3° / 60° | 03 facciata Alimentari da Anna |
| `gioco_04_bottega_da_via_manzoni.png` | (5, -13) | 355° / +2° / 65° | 04 bottega da Via Manzoni |
| `gioco_05_viale_europa_marciapiede_e_giardino.png` | (4, -9,7) | 238° / -3° / 65° | 05 pannello destro |
| `gioco_05b_viale_europa_marciapiede_case.png` | (-18, -1,8) | 100° / +8° / 65° | 05 pannelli sinistro/centrale |
| `gioco_06_laghetto_chiosco_e_pineta.png` | (29,5, -5,5) | 180° / +5° / 70° | 06 chiosco-bar e pineta |
| `gioco_07_bottega_tre_quarti.png` | (16, y 3,5, -9) | verso (3, 3, 0) / 60° | nessuna |
| `gioco_08_chiosco_e_pineta.png` | (46, y 3, -4) | verso (33, 6, -24) / 60° | nessuna |
| `gioco_09_dentro_la_pineta.png` | (28, -45) (suolo ora a y 2,66) | 180° / 0° / 65° | nessuna |
| `gioco_10_chiesa.png` | (97,2, -1,6) (40 m davanti alla facciata) | verso il centro chiesa (124,4, -30,9) / 60° | 01 (chiesa) |
| `gioco_11_viale_4_novembre.png` | (108, 0,8) sulla carreggiata | 85° (lungo la Via Quattro Novembre verso est) / 0° / 65° | 03 (Viale 4 Novembre) |
| `gioco_12_viale_europa_2.png` | (14, -6,5) | 268° / 0° / 70° | 05 (2 Viale Europa) |
| `gioco_13_satellite.png` | (80, -50), y 600 | ortografica, size 300 (600 m in verticale), alto dello schermo = (0,67, -0,74) in (x, z): ruotata come la 01 | 01 (satellite) |
| `gioco_14_notte_bottega.png` | (3,2, -7,8) | 0° / +3° / 60°, di notte | atmosfera |
| `gioco_15_casa.png` | (3100,7, 0,4), stanza Casa | 40° / 0° / 70° | interno casa |
| `gioco_16_bar.png` | (3200,8, 0,4), stanza Bar | 38° / 0° / 70° | interno bar |

Note: la chiesa è in `canolo_nuova.json` a (124,4, -30,9) yaw 137,1, facciata verso (-0,68, +0,73), cioè verso la fine della Via Quattro Novembre. Per la 13 il mondo è ruotato di ~138° rispetto alla foto (nel gioco +x corrisponde al NO della foto). Notte (14): parametri notte di GlobalConfig applicati a mano e poi ripristinati (sole 0,2/0,2/0,4 intensità 0,39, nebbia esponenziale quadratica densità 0,043, ambiente 0,45, cielo 0,25x), perché in edit mode `Atmosphere` non gira.

## Console Unity

- Refresh e reimport di `Assets/Resources/Models/v5/nuova` (ricorsivo, ForceUpdate): 195 modelli, tutti `isReadable: 1`, normali importate dall'obj (importNormals = Import). Compilazione ok. Unici messaggi: 2x «ImportFBX Warnings: Mesh 'default' has no normals. Recalculating normals.» (vecchi fbx).
- «Cuoci il mondo nella scena»: 0 errori, 0 warning (nessun «modello non posabile»). Riga di Canolo: `Canolo: 89 edifici (89 modelli v5, 72 nuovi), 3024 alberi, 607122 triangoli di modelli v5 (vegetazione, case, arredo, pineta), 0 mesh combinate` e `Mondo cotto in Assets/Scenes/Game.unity (2840 oggetti generati in Assets/Scenes/Game_Mondo.asset)`. Scena salvata; Game_Mondo.asset ora 81,6 MB (era 60,6).
- Console a fine sessione (dopo screenshot, notte, interni): 0 errori, 0 warning. Nessun errore di shader HDRP da Forst (il pack non è usato). `MicroVerse-Extras` presente: Terrain «Rilievo» con 3 TerrainLayer.
- Il commit include anche le modifiche automatiche di Unity a `ProjectSettings/QualitySettings.asset` (serializedVersion 5, meshLodThreshold) e i .meta nuovi (latifoglia_spoglia_0/1, pino_laricio_bordo_0/1).

## Statistiche indicative

`UnityStats` non si aggiorna con `Camera.Render` in edit mode (restava fisso a 92k triangoli / 516 draw call, non attendibile). I numeri sotto sono la somma dei triangoli delle mesh dei MeshRenderer dentro il frustum (1,6 m, senza occlusion culling; nessun LODGroup in scena): limite superiore di ciò che va alla GPU. Totale scena: 2936 MeshRenderer, 607k triangoli di modelli v5. Draw call e batches reali non misurati (servono play mode + Stats).

| Punto | Direzione | MeshRenderer nel frustum | Triangoli |
|---|---|---|---|
| Davanti alla bottega (3,2, -7,8) | nord, FOV 60 | 327 | 183k |
| Al chiosco (26, -7) | sud, FOV 70 | 1365 | 475k |
| Guardando la pineta (28, -18) | sud, FOV 70 | 1180 | 436k |
| Viale Europa aperto (80, -10) | 100°, FOV 70 | 526 | 134k |

La pineta è il punto più pesante (oltre 1000 renderer separati, nessun batching né LOD).

## Problemi evidenti notati

- Nessun modello specchiato né galleggiante nelle viste fatte; chiesa (10) e bottega (03, 12) sono ben posate e leggibili (campanile, orologio, facciata verso la fine di Via 4 Novembre).
- Linea sottile verde/gialla continua a terra, visibile in 06 e 12 (probabile bordo dell'area giocabile): da nascondere.
- 09 (pineta): tronchi nudi a sezione quasi quadrata e chiome sopra; un triangolo di prato affiora a terra tra i tronchi; un tronco in primo piano è tagliato dal near plane.
- 11 (Via 4 Novembre): nella foto la strada è fiancheggiata da siepe, muretto di pietra, pineta e staccionata; nel gioco solo prato, un abete singolo e due edifici generici OSM. Asfalto liscio e senza cordoli.
- 10 (chiesa): ottimo modello, ma sta in un prato piatto senza il piazzale/gradini della foto; l'edificio OSM grigio a sinistra è anonimo (texture a macchie).
- 12 (Viale Europa 2): i due bidoni (grigio e verde) all'incrocio sono sproporzionati (circa 1,5x troppo grandi); abeti molto alti.
- 13 (satellite): prato verde uniforme con ombre scure a macchie del Terrain fuori dal paese; pineta nord più densa e uniforme che in foto 01; il laghetto (in alto a sinistra) non ha riscontro nella foto.
- 14 (notte): leggibile ma senza lampioni accesi né finestre luminose (solo la porta della bottega); atmosfera piatta, nebbia a 8 m quasi invisibile.
- 15/16 (interni): ok; macchie di sole sulle pareti/pavimento (il sole globale con ombre morbide entra dalle finestre).
- Cedri, scritte a terra, edifici OSM generici, pavimentazioni piatte: come nel confronto precedente, non rivalutati in dettaglio (vedi 02, 04, 05, 07).
